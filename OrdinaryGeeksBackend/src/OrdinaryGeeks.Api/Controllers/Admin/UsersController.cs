using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Persistence;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.Api.Controllers.Admin;

/// <summary>
/// Platform-wide user management. Admins can list every signed-up user,
/// promote/demote the Admin role, and delete accounts. Intentionally does
/// NOT expose any endpoint that returns user-owned content (photos,
/// documents, encrypted blobs) — the per-section controllers already
/// enforce ownership for that data and we add nothing here that would
/// short-circuit those checks.
///
/// <para>Delete behavior: every registered <see cref="IUserDataPurger"/>
/// runs first (each section's purger wipes that section's user-keyed
/// rows and R2/object-storage blobs), then the Identity row is deleted.
/// The response surfaces a per-section count so the admin sees exactly
/// what got reaped.</para>
/// </summary>
[ApiController]
[Authorize(Roles = IdentitySeeder.AdminRole)]
[Route("api/admin/users")]
public class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userMgr;
    private readonly AppDbContext _db;
    private readonly IEnumerable<IUserDataPurger> _purgers;
    private readonly ILogger<UsersController> _log;

    public UsersController(
        UserManager<ApplicationUser> userMgr,
        AppDbContext db,
        IEnumerable<IUserDataPurger> purgers,
        ILogger<UsersController> log)
    {
        _userMgr = userMgr;
        _db = db;
        _purgers = purgers;
        _log = log;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    public record AdminUserRow(
        string Id,
        string Email,
        string? DisplayName,
        DateTime CreatedAt,
        DateTime? LastLoginAt,
        bool IsAdmin,
        bool IsCurrentUser,
        IReadOnlyList<string> Roles,
        IReadOnlyList<string> Sections);

    public record AdminUsersResponse(
        int TotalAdmins,
        IReadOnlyList<AdminUserRow> Users);

    /// <summary>List every user. Always returns the same payload regardless
    /// of caller — paging/filtering happens client-side in the React grid
    /// because admin user counts are small (hundreds, not millions).</summary>
    [HttpGet]
    public async Task<ActionResult<AdminUsersResponse>> List(
        CancellationToken ct)
    {
        var users = await _userMgr.Users.AsNoTracking().ToListAsync(ct);

        // One UserSections lookup keyed by userId so we don't N+1 the DB.
        var sectionsByUser = await _db.UserSections.AsNoTracking()
            .GroupBy(s => s.UserId)
            .ToDictionaryAsync(
                g => g.Key,
                g => g.Select(s => s.Section).ToList(),
                ct);

        var rows = new List<AdminUserRow>(users.Count);
        var adminCount = 0;
        foreach (var u in users)
        {
            var roles = await _userMgr.GetRolesAsync(u);
            var isAdmin = roles.Contains(IdentitySeeder.AdminRole);
            if (isAdmin) adminCount++;
            rows.Add(new AdminUserRow(
                Id: u.Id,
                Email: u.Email ?? string.Empty,
                DisplayName: u.DisplayName,
                CreatedAt: u.CreatedAt,
                LastLoginAt: u.LastLoginAt,
                IsAdmin: isAdmin,
                IsCurrentUser: u.Id == CurrentUserId,
                Roles: roles.ToList(),
                Sections: sectionsByUser.TryGetValue(u.Id, out var s)
                    ? s
                    : new List<string>()));
        }

        return Ok(new AdminUsersResponse(
            TotalAdmins: adminCount,
            Users: rows.OrderBy(r => r.Email).ToList()));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<AdminUserRow>> GetOne(
        string id, CancellationToken ct)
    {
        var u = await _userMgr.FindByIdAsync(id);
        if (u == null) return NotFound();
        var roles = await _userMgr.GetRolesAsync(u);
        var sections = await _db.UserSections.AsNoTracking()
            .Where(s => s.UserId == id)
            .Select(s => s.Section)
            .ToListAsync(ct);
        return Ok(new AdminUserRow(
            Id: u.Id,
            Email: u.Email ?? string.Empty,
            DisplayName: u.DisplayName,
            CreatedAt: u.CreatedAt,
            LastLoginAt: u.LastLoginAt,
            IsAdmin: roles.Contains(IdentitySeeder.AdminRole),
            IsCurrentUser: u.Id == CurrentUserId,
            Roles: roles.ToList(),
            Sections: sections));
    }

    [HttpPost("{id}/promote")]
    public async Task<IActionResult> Promote(string id)
    {
        var u = await _userMgr.FindByIdAsync(id);
        if (u == null) return NotFound();
        if (await _userMgr.IsInRoleAsync(u, IdentitySeeder.AdminRole))
            return NoContent();
        var r = await _userMgr.AddToRoleAsync(u, IdentitySeeder.AdminRole);
        if (!r.Succeeded) return Problem(string.Join("; ",
            r.Errors.Select(e => e.Description)));
        return NoContent();
    }

    [HttpPost("{id}/demote")]
    public async Task<IActionResult> Demote(string id)
    {
        if (id == CurrentUserId)
            return BadRequest(new { message =
                "You can't demote yourself. Have another admin do it." });

        var u = await _userMgr.FindByIdAsync(id);
        if (u == null) return NotFound();
        if (!await _userMgr.IsInRoleAsync(u, IdentitySeeder.AdminRole))
            return NoContent();

        // Refuse to leave the platform with zero admins.
        var admins = await _userMgr.GetUsersInRoleAsync(IdentitySeeder.AdminRole);
        if (admins.Count <= 1)
            return BadRequest(new { message =
                "Can't demote the last admin. Promote someone else first." });

        var r = await _userMgr.RemoveFromRoleAsync(u, IdentitySeeder.AdminRole);
        if (!r.Succeeded) return Problem(string.Join("; ",
            r.Errors.Select(e => e.Description)));
        return NoContent();
    }

    public record DeleteUserResult(
        IReadOnlyList<UserDataPurgeReport> SectionReports,
        int TotalRowsDeleted,
        int TotalObjectsDeleted);

    [HttpDelete("{id}")]
    public async Task<ActionResult<DeleteUserResult>> Delete(
        string id, CancellationToken ct)
    {
        if (id == CurrentUserId)
            return BadRequest(new { message =
                "You can't delete your own account from here." });

        var u = await _userMgr.FindByIdAsync(id);
        if (u == null) return NotFound();

        // If this is an admin, refuse to leave the platform with zero.
        if (await _userMgr.IsInRoleAsync(u, IdentitySeeder.AdminRole))
        {
            var admins = await _userMgr.GetUsersInRoleAsync(IdentitySeeder.AdminRole);
            if (admins.Count <= 1)
                return BadRequest(new { message =
                    "Can't delete the last admin. Promote someone else first." });
        }

        // Run each section's purger before deleting the Identity row, so
        // section-keyed rows go away in the right order. Each purger is
        // expected to swallow its own per-table failures (logged as
        // warnings on the returned report) — a single section's stale
        // row shouldn't block the rest of the cleanup.
        var reports = new List<UserDataPurgeReport>();
        foreach (var purger in _purgers)
        {
            try
            {
                var r = await purger.PurgeAsync(id, ct);
                reports.Add(r);
                if (r.Warnings.Count > 0)
                {
                    _log.LogWarning(
                        "User-purge warnings for {Section}/{UserId}: {Warnings}",
                        purger.SectionName, id, string.Join("; ", r.Warnings));
                }
            }
            catch (Exception ex)
            {
                // Catastrophic failure inside a purger — record it and
                // keep going. The admin will see this in the response
                // and can re-run later if needed.
                _log.LogError(ex,
                    "User-purge failed for {Section}/{UserId}",
                    purger.SectionName, id);
                reports.Add(new UserDataPurgeReport
                {
                    SectionName = purger.SectionName,
                    Warnings = { $"Purger crashed: {ex.Message}" },
                });
            }
        }

        // UserManager.DeleteAsync removes AspNetUsers + FK-cascaded
        // rows (IdentityUserRoles, claims, logins, tokens). UserSections
        // we wipe explicitly because its composite key (UserId, Section)
        // isn't always FK'd back to AspNetUsers in older migrations.
        var ownedSections = _db.UserSections.Where(s => s.UserId == id);
        _db.UserSections.RemoveRange(ownedSections);
        await _db.SaveChangesAsync(ct);

        var r2 = await _userMgr.DeleteAsync(u);
        if (!r2.Succeeded) return Problem(string.Join("; ",
            r2.Errors.Select(e => e.Description)));

        return Ok(new DeleteUserResult(
            SectionReports: reports,
            TotalRowsDeleted: reports.Sum(r => r.RowsDeleted),
            TotalObjectsDeleted: reports.Sum(r => r.ObjectsDeleted)));
    }
}
