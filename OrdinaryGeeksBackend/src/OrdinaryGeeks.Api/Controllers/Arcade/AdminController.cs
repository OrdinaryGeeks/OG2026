using OrdinaryGeeks.Arcade.Dtos;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Arcade.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

/// <summary>
/// Endpoints for managing other admins. The caller must already be an admin
/// (verified by loading the caller's <see cref="PlayerProfile"/> and checking
/// <see cref="PlayerProfile.IsAdmin"/> per request).
///
/// <para>
/// Bootstrap path: the very first registered user becomes admin automatically
/// (see <see cref="AuthController.Register"/>). After that, only existing
/// admins can grant or revoke admin status — except for the
/// <c>dev-promote-self-to-admin</c> escape hatch in <see cref="AuthController"/>,
/// which is gated to the Development environment.
/// </para>
/// </summary>
[ApiController]
[Route("api/arcade/v1/admin")]
[Authorize(Policy = "Admin")]
public class AdminController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    private readonly ILogger<AdminController> _logger;

    public AdminController(ArcadeDbContext db, ILogger<AdminController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // ---------------------------------------------------------------------
    // List / search players
    // ---------------------------------------------------------------------

    /// <summary>
    /// Lists players with their admin status, paged. Admins use this to find
    /// the player they want to promote/demote.
    /// </summary>
    /// <param name="search">
    /// Substring match against displayName or email (case-insensitive).
    /// Empty/null returns the most recent players.
    /// </param>
    /// <param name="adminOnly">
    /// When true, returns only players with <see cref="PlayerProfile.IsAdmin"/> set.
    /// Pushed to the backend (rather than client-side filtering) so paginated
    /// "show admins only" results aren't misleading — a client filter on the
    /// current page misses admins on later pages.
    /// </param>
    /// <param name="take">Page size, 1–100. Defaults to 25.</param>
    /// <param name="skip">Offset, 0+. Defaults to 0.</param>
    [HttpGet("players")]
    public async Task<ActionResult<AdminPagedList<AdminPlayerSummary>>> ListPlayers(
        [FromQuery] string? search,
        [FromQuery] bool adminOnly = false,
        [FromQuery] int take = 25,
        [FromQuery] int skip = 0,
        CancellationToken ct = default)
    {
        var (_, error) = await this.RequireAdminAsync(_db, ct);
        if (error is not null) return error;

        // Cap pagination so a malicious admin can't DoS by asking for a huge page.
        take = Math.Clamp(take, 1, 100);
        skip = Math.Max(0, skip);

        // We want the email from AspNetUsers alongside the profile fields. Join
        // through UserId. EF Core translates this to a SQL JOIN against
        // AspNetUsers; left-join because in theory a profile could exist
        // without a user (orphaned data — shouldn't happen but we tolerate it).
        var query =
            from p in _db.PlayerProfiles.AsNoTracking()
            join u in _db.Set<ApplicationUser>().AsNoTracking()
                on p.UserId equals u.Id into joined
            from u in joined.DefaultIfEmpty()
            select new { Profile = p, Email = u != null ? u.Email : null };

        if (adminOnly)
        {
            query = query.Where(x => x.Profile.IsAdmin);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            // EF.Functions.Like is case-insensitive on SQL Server with a
            // default collation. If your collation is binary, this becomes
            // case-sensitive — flag for ops.
            query = query.Where(x =>
                EF.Functions.Like(x.Profile.DisplayName, $"%{s}%") ||
                (x.Email != null && EF.Functions.Like(x.Email, $"%{s}%")));
        }

        // Count + page in two round-trips. Could be a single window-function
        // query, but admin list traffic is low and the clearer two-statement
        // shape is easier to debug. The Count runs against the same filtered
        // query so the total reflects the active search/adminOnly state.
        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(x => x.Profile.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        var items = rows.Select(x => new AdminPlayerSummary(
            x.Profile.Id,
            x.Profile.DisplayName,
            x.Email,
            x.Profile.IsAdmin,
            x.Profile.CreatedAt
        )).ToList();

        return Ok(new AdminPagedList<AdminPlayerSummary>(items, total));
    }

    // ---------------------------------------------------------------------
    // Promote
    // ---------------------------------------------------------------------

    [HttpPost("players/{playerId:guid}/promote")]
    public async Task<ActionResult<AdminPromotionResult>> Promote(Guid playerId, CancellationToken ct)
    {
        var (caller, error) = await this.RequireAdminAsync(_db, ct);
        if (error is not null) return error;

        var target = await _db.PlayerProfiles.FirstOrDefaultAsync(p => p.Id == playerId, ct);
        if (target is null) return Problems.NotFound("Player");

        if (target.IsAdmin)
        {
            // Idempotent: already an admin, nothing to do. 200 instead of 409
            // because a UI re-clicking the button shouldn't surface as an
            // error to the operator.
            return Ok(new AdminPromotionResult(target.Id, target.DisplayName, true));
        }

        target.IsAdmin = true;
        _db.AdminActions.Add(new AdminAction
        {
            ActorId = caller!.Id,
            ActorDisplayName = caller.DisplayName,
            TargetId = target.Id,
            TargetDisplayName = target.DisplayName,
            Action = "promoted",
            At = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);

        _logger.LogWarning(
            "Admin {CallerId} ({CallerName}) promoted {TargetId} ({TargetName}) to admin.",
            caller.Id, caller.DisplayName, target.Id, target.DisplayName);

        return Ok(new AdminPromotionResult(target.Id, target.DisplayName, true));
    }

    // ---------------------------------------------------------------------
    // Demote
    // ---------------------------------------------------------------------

    /// <summary>
    /// Removes admin status from a player. Refuses if the target is the LAST
    /// admin — otherwise the system would have zero admins and the only way
    /// to recover would be a manual SQL update or the dev-only
    /// <c>dev-promote-self-to-admin</c>.
    ///
    /// <para>
    /// Admins ARE allowed to demote themselves (i.e. step down), as long as
    /// they aren't the last one. This is intentional: an admin who realizes
    /// their account may be compromised should be able to revoke their own
    /// privileges immediately.
    /// </para>
    ///
    /// <para>
    /// Race condition: two admins simultaneously demoting the only two
    /// remaining admins could both pass the "is this the last admin?" check
    /// and both succeed, leaving zero admins. Wrapped in a serializable
    /// transaction to make the count + update atomic.
    /// </para>
    /// </summary>
    [HttpPost("players/{playerId:guid}/demote")]
    public async Task<ActionResult<AdminPromotionResult>> Demote(Guid playerId, CancellationToken ct)
    {
        var (caller, error) = await this.RequireAdminAsync(_db, ct);
        if (error is not null) return error;

        // Serializable so the "last-admin" check can't race.
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var target = await _db.PlayerProfiles.FirstOrDefaultAsync(p => p.Id == playerId, ct);
        if (target is null) return Problems.NotFound("Player");

        if (!target.IsAdmin)
        {
            // Idempotent — already not an admin.
            await tx.CommitAsync(ct);
            return Ok(new AdminPromotionResult(target.Id, target.DisplayName, false));
        }

        var totalAdmins = await _db.PlayerProfiles.CountAsync(p => p.IsAdmin, ct);
        if (totalAdmins <= 1)
        {
            return Problems.Conflict(
                "Cannot demote the last admin. Promote another player first, or use the dev-only escape hatch in Development.");
        }

        target.IsAdmin = false;

        // Force-revoke ALL of the target's active refresh tokens. Without
        // this, a demoted admin's refresh chain stays valid: they can call
        // /auth/refresh and rotate to a fresh access token, which would also
        // fail RequireAdminAsync's per-request check — but rotating the chain
        // pointlessly is sloppy, and a future change to admin-claim sourcing
        // could create a real privilege-retention bug. Revoking here is
        // belt-and-suspenders cheap.
        //
        // Done inside the transaction so demote-and-revoke is atomic. If the
        // SaveChanges below fails (concurrent update), the revocations roll
        // back too — meaning the target retains both admin status AND
        // session continuity. The next request can retry from clean state.
        var now = DateTime.UtcNow;
        var activeTokens = await _db.RefreshTokens
            .Where(t => t.PlayerId == target.Id && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var rt in activeTokens) rt.RevokedAt = now;

        _db.AdminActions.Add(new AdminAction
        {
            ActorId = caller!.Id,
            ActorDisplayName = caller.DisplayName,
            TargetId = target.Id,
            TargetDisplayName = target.DisplayName,
            Action = "demoted",
            At = now,
        });

        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another request modified the target row between our read and
            // save. The next request will re-evaluate against current state.
            return Problems.Conflict("Concurrent update on the target player; please retry.");
        }

        _logger.LogWarning(
            "Admin {CallerId} ({CallerName}) demoted {TargetId} ({TargetName})" +
            "{SelfNote}; revoked {TokenCount} refresh token{Plural}.",
            caller.Id, caller.DisplayName, target.Id, target.DisplayName,
            target.Id == caller.Id ? " (self-demotion)" : "",
            activeTokens.Count, activeTokens.Count == 1 ? "" : "s");

        return Ok(new AdminPromotionResult(target.Id, target.DisplayName, false));
    }

    // ---------------------------------------------------------------------
    // Audit
    // ---------------------------------------------------------------------

    /// <summary>
    /// Lists recent admin actions, newest first. Optional filter by target
    /// player id ("show me everything that happened to player X").
    /// </summary>
    /// <param name="targetId">If set, only actions on this target.</param>
    /// <param name="take">Page size, 1–100. Default 50.</param>
    /// <param name="skip">Offset, 0+. Default 0.</param>
    [HttpGet("audit")]
    public async Task<ActionResult<AdminPagedList<AdminAuditEntry>>> ListAudit(
        [FromQuery] Guid? targetId,
        [FromQuery] int take = 50,
        [FromQuery] int skip = 0,
        CancellationToken ct = default)
    {
        var (_, error) = await this.RequireAdminAsync(_db, ct);
        if (error is not null) return error;

        take = Math.Clamp(take, 1, 100);
        skip = Math.Max(0, skip);

        IQueryable<AdminAction> query = _db.AdminActions.AsNoTracking();
        if (targetId is { } tid) query = query.Where(a => a.TargetId == tid);

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(a => a.At)
            .Skip(skip)
            .Take(take)
            .Select(a => new AdminAuditEntry(
                a.Id, a.ActorId, a.ActorDisplayName,
                a.TargetId, a.TargetDisplayName,
                a.Action, a.At, a.Reason))
            .ToListAsync(ct);

        return Ok(new AdminPagedList<AdminAuditEntry>(rows, total));
    }
}
