using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Domain;
using OrdinaryGeeks.Goals.Dtos;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.Api.Controllers.Goals;

/// <summary>
/// Goals a user is working toward. All writes are POST (no bare PUT/DELETE) so
/// WinHost's IIS WebDAV module can't intercept them. A goal lists for the
/// caller only when they participate in it; group goals add an invite code so
/// friends can join.
/// </summary>
[ApiController]
[Authorize]
[Route("api/goals")]
[Tags("Goals · Goals")]
public class GoalsController : ControllerBase
{
    private readonly GoalsDbContext _db;
    private readonly AppDbContext _app;

    public GoalsController(GoalsDbContext db, AppDbContext app) { _db = db; _app = app; }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GoalDto>>> List(
        [FromQuery] string? status, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var myParts = await _db.Participants.AsNoTracking()
            .Where(p => p.UserId == userId).ToListAsync(ct);
        var ids = myParts.Select(p => p.GoalId).ToList();

        var q = _db.Goals.AsNoTracking().Where(g => ids.Contains(g.Id));
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(g => g.Status == status);
        var goals = await q.OrderByDescending(g => g.CreatedAt).ToListAsync(ct);

        var counts = await _db.Participants.AsNoTracking()
            .Where(p => ids.Contains(p.GoalId))
            .GroupBy(p => p.GoalId)
            .Select(x => new { x.Key, C = x.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.C, ct);

        return goals
            .Select(g => g.ToDto(counts.GetValueOrDefault(g.Id),
                myParts.FirstOrDefault(p => p.GoalId == g.Id)?.Role))
            .ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GoalDto>> Get(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var g = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return NotFound();
        if (!await GoalsAccess.CanViewGoalAsync(_db, g, userId, ct)) return Forbid();

        var role = await _db.Participants.AsNoTracking()
            .Where(p => p.GoalId == id && p.UserId == userId)
            .Select(p => p.Role).FirstOrDefaultAsync(ct);
        var count = await _db.Participants.CountAsync(p => p.GoalId == id, ct);
        return g.ToDto(count, role);
    }

    [HttpPost]
    public async Task<ActionResult<GoalDto>> Create([FromBody] CreateGoalRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { message = "Title is required." });
        var visibility = req.Visibility is "private" or "friends" ? req.Visibility : "friends";

        var goal = new Goal
        {
            OwnerId = userId,
            Title = req.Title.Trim(),
            Description = (req.Description ?? "").Trim(),
            Category = (req.Category ?? "").Trim(),
            Status = "active",
            IsGroup = req.IsGroup,
            Visibility = visibility,
            InviteCode = req.IsGroup ? GoalsAccess.MintInviteCode() : null,
            TargetDate = req.TargetDate,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Goals.Add(goal);
        _db.Participants.Add(new GoalParticipant
        {
            GoalId = goal.Id,
            UserId = userId,
            Role = "owner",
            JoinedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
        return goal.ToDto(1, "owner");
    }

    [HttpPost("{id:guid}/update")]
    public async Task<ActionResult<GoalDto>> Edit(Guid id, [FromBody] UpdateGoalRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var goal = await _db.Goals.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (goal is null) return NotFound();
        if (goal.OwnerId != userId) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { message = "Title is required." });

        goal.Title = req.Title.Trim();
        goal.Description = (req.Description ?? "").Trim();
        goal.Category = (req.Category ?? "").Trim();
        if (req.Visibility is "private" or "friends") goal.Visibility = req.Visibility;
        goal.TargetDate = req.TargetDate;
        await _db.SaveChangesAsync(ct);
        var count = await _db.Participants.CountAsync(p => p.GoalId == id, ct);
        return goal.ToDto(count, "owner");
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<GoalDto>> Complete(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var goal = await _db.Goals.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (goal is null) return NotFound();
        if (goal.OwnerId != userId) return Forbid();
        goal.Status = "completed";
        goal.CompletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        var count = await _db.Participants.CountAsync(p => p.GoalId == id, ct);
        return goal.ToDto(count, "owner");
    }

    [HttpPost("{id:guid}/delete")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var goal = await _db.Goals.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (goal is null) return NotFound();
        if (goal.OwnerId != userId) return Forbid();
        // Cascade clears participants/updates/photos/comments. R2 objects for
        // this goal's photos are reaped lazily by the purger / a future sweep.
        _db.Goals.Remove(goal);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/participants")]
    public async Task<ActionResult<IEnumerable<ParticipantDto>>> Participants(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var goal = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);
        if (goal is null) return NotFound();
        if (!await GoalsAccess.CanViewGoalAsync(_db, goal, userId, ct)) return Forbid();

        var rows = await _db.Participants.AsNoTracking()
            .Where(p => p.GoalId == id)
            .OrderBy(p => p.Role).ThenBy(p => p.JoinedAt)
            .ToListAsync(ct);
        var users = await GoalsAccess.LookupUsersAsync(_app, rows.Select(r => r.UserId), ct);
        return rows.Select(r => new ParticipantDto(
            r.Id, r.GoalId, r.UserId,
            users.GetValueOrDefault(r.UserId)?.DisplayName,
            r.Role, r.JoinedAt)).ToList();
    }

    [HttpPost("join")]
    public async Task<ActionResult<GoalDto>> Join([FromBody] JoinGoalRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(req.InviteCode))
            return BadRequest(new { message = "InviteCode is required." });

        var goal = await _db.Goals.FirstOrDefaultAsync(g => g.InviteCode == req.InviteCode, ct);
        if (goal is null) return NotFound(new { message = "Invite code not recognized." });

        var existing = await _db.Participants
            .FirstOrDefaultAsync(p => p.GoalId == goal.Id && p.UserId == userId, ct);
        if (existing is null)
        {
            _db.Participants.Add(new GoalParticipant
            {
                GoalId = goal.Id,
                UserId = userId,
                Role = "member",
                JoinedAt = DateTime.UtcNow,
            });
            await _db.SaveChangesAsync(ct);
        }
        var count = await _db.Participants.CountAsync(p => p.GoalId == goal.Id, ct);
        return goal.ToDto(count, existing?.Role ?? "member");
    }

    /// <summary>Invite an accepted friend straight into a group goal. The
    /// target must already be the caller's friend — this is the social path;
    /// strangers use the invite code.</summary>
    [HttpPost("{id:guid}/invite")]
    public async Task<IActionResult> Invite(Guid id, [FromBody] InviteFriendRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(req.UserId))
            return BadRequest(new { message = "UserId is required." });
        var goal = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);
        if (goal is null) return NotFound();
        if (!goal.IsGroup) return BadRequest(new { message = "Goal is not a group goal." });
        if (!await GoalsAccess.IsParticipantAsync(_db, id, userId, ct)) return Forbid();
        if (!await GoalsAccess.AreFriendsAsync(_db, userId, req.UserId, ct))
            return BadRequest(new { message = "You can only invite your friends." });

        var already = await _db.Participants
            .AnyAsync(p => p.GoalId == id && p.UserId == req.UserId, ct);
        if (!already)
        {
            _db.Participants.Add(new GoalParticipant
            {
                GoalId = id,
                UserId = req.UserId,
                Role = "member",
                JoinedAt = DateTime.UtcNow,
            });
            await _db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    [HttpPost("{id:guid}/rotate-invite")]
    public async Task<ActionResult<GoalDto>> RotateInvite(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var goal = await _db.Goals.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (goal is null) return NotFound();
        if (goal.OwnerId != userId) return Forbid();
        if (!goal.IsGroup) return BadRequest(new { message = "Goal is not a group goal." });
        goal.InviteCode = GoalsAccess.MintInviteCode();
        await _db.SaveChangesAsync(ct);
        var count = await _db.Participants.CountAsync(p => p.GoalId == id, ct);
        return goal.ToDto(count, "owner");
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> Leave(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var goal = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);
        if (goal is null) return NotFound();
        if (goal.OwnerId == userId)
            return BadRequest(new { message = "Owner can't leave their own goal. Delete it instead." });
        var row = await _db.Participants
            .FirstOrDefaultAsync(p => p.GoalId == id && p.UserId == userId, ct);
        if (row is not null)
        {
            _db.Participants.Remove(row);
            await _db.SaveChangesAsync(ct);
        }
        return NoContent();
    }
}
