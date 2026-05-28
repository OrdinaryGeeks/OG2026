using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GroupNoteTake.Domain;
using OrdinaryGeeks.GroupNoteTake.Persistence;
using OrdinaryGeeks.GroupNoteTake.Services;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.GroupNoteTake;

/// <summary>
/// CRUD over study groups + the join-by-code flow. A user's display name is
/// pulled from their JWT (the <c>name</c> claim) so client requests don't
/// have to send it.
/// </summary>
[ApiController]
[Authorize]
[Route("api/groupnotetake/groups")]
public class GroupsController : ControllerBase
{
    private readonly GroupNoteTakeDbContext _db;
    private readonly GroupAccessService _access;

    public GroupsController(GroupNoteTakeDbContext db, GroupAccessService access)
    {
        _db = db;
        _access = access;
    }

    public record GroupDto(Guid Id, string Name, string JoinCode, string Role, int MemberCount, DateTime CreatedAt);
    public record MemberDto(string UserId, string DisplayName, string Role, DateTime JoinedAt);
    public record CreateGroupRequest(string Name);
    public record JoinGroupRequest(string JoinCode);

    /// <summary>Groups the caller belongs to. Newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> ListMine(CancellationToken ct)
    {
        var uid = User.GetUserId();

        var rows = await (from m in _db.Memberships.AsNoTracking()
                          join g in _db.Groups.AsNoTracking() on m.GroupId equals g.Id
                          where m.UserId == uid
                          orderby g.CreatedAt descending
                          select new { g.Id, g.Name, g.JoinCode, m.Role, g.CreatedAt })
                         .ToListAsync(ct);

        // Member counts in one round-trip rather than N+1.
        var ids = rows.Select(r => r.Id).ToList();
        var counts = await _db.Memberships.AsNoTracking()
            .Where(m => ids.Contains(m.GroupId))
            .GroupBy(m => m.GroupId)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GroupId, x => x.Count, ct);

        var dtos = rows.Select(r => new GroupDto(
            r.Id, r.Name, r.JoinCode, r.Role,
            counts.GetValueOrDefault(r.Id, 0), r.CreatedAt));

        return Ok(dtos);
    }

    [HttpGet("{groupId:guid}/members")]
    public async Task<IActionResult> Members(Guid groupId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (!await _access.IsMemberAsync(groupId, uid, ct)) return Forbid();

        var members = await _db.Memberships.AsNoTracking()
            .Where(m => m.GroupId == groupId)
            .OrderBy(m => m.JoinedAt)
            .Select(m => new MemberDto(m.UserId, m.DisplayName, m.Role, m.JoinedAt))
            .ToListAsync(ct);

        return Ok(members);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGroupRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { error = "Name is required." });

        var uid = User.GetUserId();
        var displayName = User.Identity?.Name ?? "Anonymous";

        // Retry a couple times on (vanishingly rare) join-code collision.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            var code = GroupAccessService.NewJoinCode();
            var group = new StudyGroup
            {
                Name = req.Name.Trim(),
                JoinCode = code,
                CreatedByUserId = uid,
            };
            _db.Groups.Add(group);
            _db.Memberships.Add(new StudyGroupMembership
            {
                GroupId = group.Id,
                UserId = uid,
                DisplayName = displayName,
                Role = "owner",
            });

            try
            {
                await _db.SaveChangesAsync(ct);
                return Ok(new GroupDto(group.Id, group.Name, group.JoinCode, "owner", 1, group.CreatedAt));
            }
            catch (DbUpdateException) when (attempt < 4)
            {
                // Unique-index violation on JoinCode - reset and retry.
                _db.ChangeTracker.Clear();
            }
        }

        return StatusCode(500, new { error = "Could not allocate a unique join code." });
    }

    [HttpPost("join")]
    public async Task<IActionResult> Join([FromBody] JoinGroupRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.JoinCode))
            return BadRequest(new { error = "JoinCode is required." });

        var uid = User.GetUserId();
        var displayName = User.Identity?.Name ?? "Anonymous";

        var group = await _db.Groups
            .FirstOrDefaultAsync(g => g.JoinCode == req.JoinCode.ToUpperInvariant(), ct);
        if (group is null) return NotFound(new { error = "Unknown join code." });

        var already = await _db.Memberships
            .AnyAsync(m => m.GroupId == group.Id && m.UserId == uid, ct);
        if (!already)
        {
            _db.Memberships.Add(new StudyGroupMembership
            {
                GroupId = group.Id,
                UserId = uid,
                DisplayName = displayName,
                Role = "member",
            });
            await _db.SaveChangesAsync(ct);
        }

        var count = await _db.Memberships.CountAsync(m => m.GroupId == group.Id, ct);
        var role = already ? (await _db.Memberships
            .Where(m => m.GroupId == group.Id && m.UserId == uid)
            .Select(m => m.Role).FirstAsync(ct)) : "member";

        return Ok(new GroupDto(group.Id, group.Name, group.JoinCode, role, count, group.CreatedAt));
    }

    /// <summary>
    /// Leave a group. The owner cannot leave; they must delete the group instead
    /// (a future "transfer ownership" endpoint can lift this restriction).
    /// POST rather than DELETE to dodge IIS WebDAV's bare-DELETE interception
    /// (architecture doc §6).
    /// </summary>
    [HttpPost("{groupId:guid}/leave")]
    public async Task<IActionResult> Leave(Guid groupId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        var mem = await _db.Memberships
            .FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == uid, ct);
        if (mem is null) return NotFound();
        if (mem.Role == "owner") return BadRequest(new { error = "Owner cannot leave; delete the group." });

        _db.Memberships.Remove(mem);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Delete a group (owner only). Cascades to memberships + all artifacts.
    /// POST + sub-segment ("delete") to avoid bare DELETE on the resource path.
    /// </summary>
    [HttpPost("{groupId:guid}/delete")]
    public async Task<IActionResult> Delete(Guid groupId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        var mem = await _access.GetMembershipAsync(groupId, uid, ct);
        if (mem is null) return NotFound();
        if (mem.Role != "owner") return Forbid();

        // EF Core does not generate cascade deletes here because there are no
        // FK relationships defined (we key by id only). Explicit deletes:
        await _db.Memberships        .Where(x => x.GroupId == groupId).ExecuteDeleteAsync(ct);
        await _db.Notes              .Where(x => x.GroupId == groupId).ExecuteDeleteAsync(ct);
        var qIds = await _db.Questions.Where(x => x.GroupId == groupId).Select(x => x.Id).ToListAsync(ct);
        if (qIds.Count > 0)
            await _db.QuestionReplies.Where(x => qIds.Contains(x.QuestionId)).ExecuteDeleteAsync(ct);
        await _db.Questions          .Where(x => x.GroupId == groupId).ExecuteDeleteAsync(ct);
        await _db.QuizAlerts         .Where(x => x.GroupId == groupId).ExecuteDeleteAsync(ct);
        await _db.AssignmentUpdates  .Where(x => x.GroupId == groupId).ExecuteDeleteAsync(ct);
        await _db.Groups             .Where(x => x.Id == groupId)     .ExecuteDeleteAsync(ct);

        return NoContent();
    }
}
