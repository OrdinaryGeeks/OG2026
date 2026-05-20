using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Reports submitted by members (post/comment/chat/user) and the
/// per-user block list. Reports are visible to the reported group's
/// owner (and any platform admin) for review.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/groups/{groupId:guid}/reports")]
public class GroupReportsController : ControllerBase
{
    private readonly TLifeDbContext _db;

    public GroupReportsController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    [HttpPost]
    public async Task<ActionResult<GroupReportDto>> Create(Guid groupId,
        [FromBody] CreateReportRequest body)
    {
        // Anyone with knowledge of the group can file a report — the owner
        // doesn't need to be queryable for non-members, but for v1 we
        // require membership so reports stay scoped to insiders.
        var isMember = await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == Uid);
        if (!isMember) return Forbid();

        if (!IsValidTargetType(body.TargetType))
            return BadRequest(new { error = "targetType must be 'post'|'comment'|'chat'|'user'" });

        if (body.TargetType == "user")
        {
            if (string.IsNullOrEmpty(body.TargetUserId))
                return BadRequest(new { error = "targetUserId is required for user reports" });
        }
        else if (body.TargetId is null)
        {
            return BadRequest(new { error = "targetId is required for non-user reports" });
        }

        var r = new GroupReport
        {
            GroupId = groupId,
            ReporterId = Uid,
            TargetType = body.TargetType,
            TargetId = body.TargetId,
            TargetUserId = body.TargetUserId,
            Reason = body.Reason,
            Notes = body.Notes,
        };
        _db.GroupReports.Add(r);
        await _db.SaveChangesAsync();
        return Ok(GroupReportDto.From(r));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GroupReportDto>>> ListOpen(Guid groupId)
    {
        var g = await _db.Groups.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == groupId);
        if (g is null) return NotFound();
        if (g.OwnerId != Uid) return Forbid();

        var rows = await _db.GroupReports.AsNoTracking()
            .Where(r => r.GroupId == groupId && r.Status == "open")
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
        return Ok(rows.Select(GroupReportDto.From));
    }

    [HttpPost("{reportId:guid}/resolve")]
    public async Task<IActionResult> Resolve(Guid groupId, Guid reportId,
        [FromQuery] string status = "actioned")
    {
        var g = await _db.Groups.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == groupId);
        if (g is null) return NotFound();
        if (g.OwnerId != Uid) return Forbid();

        if (status != "actioned" && status != "dismissed")
            return BadRequest(new { error = "status must be 'actioned' or 'dismissed'" });

        var r = await _db.GroupReports.FirstOrDefaultAsync(
            x => x.Id == reportId && x.GroupId == groupId);
        if (r is null) return NotFound();

        r.Status = status;
        r.ResolvedAt = DateTime.UtcNow;
        r.ResolvedByUserId = Uid;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static bool IsValidTargetType(string t) =>
        t == "post" || t == "comment" || t == "chat" || t == "user";
}

/// <summary>
/// Personal block list — applies across every accountability group the
/// caller is in. Reads in feed/chat controllers filter both directions.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/blocks")]
public class UserBlocksController : ControllerBase
{
    private readonly TLifeDbContext _db;

    public UserBlocksController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    [HttpGet]
    public async Task<ActionResult<IEnumerable<string>>> List()
    {
        var ids = await _db.UserBlocks.AsNoTracking()
            .Where(b => b.BlockerId == Uid)
            .Select(b => b.BlockedId)
            .ToListAsync();
        return Ok(ids);
    }

    [HttpPost]
    public async Task<IActionResult> Block([FromBody] BlockUserRequest body)
    {
        if (string.IsNullOrEmpty(body.UserId) || body.UserId == Uid)
            return BadRequest(new { error = "Invalid target." });

        var existing = await _db.UserBlocks
            .FirstOrDefaultAsync(b => b.BlockerId == Uid && b.BlockedId == body.UserId);
        if (existing != null) return NoContent();

        _db.UserBlocks.Add(new UserBlock { BlockerId = Uid, BlockedId = body.UserId });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> Unblock(string userId)
    {
        var row = await _db.UserBlocks
            .FirstOrDefaultAsync(b => b.BlockerId == Uid && b.BlockedId == userId);
        if (row is null) return NoContent();
        _db.UserBlocks.Remove(row);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
