using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.CanvasVoices.Domain;
using OrdinaryGeeks.CanvasVoices.Dtos;
using OrdinaryGeeks.CanvasVoices.Persistence;

namespace OrdinaryGeeks.Api.Controllers.CanvasVoices;

[ApiController]
[Authorize]
[Route("api/canvasvoices/groups/{groupId:guid}/events")]
[Tags("CanvasVoices · Events")]
public class EventsController : ControllerBase
{
    private readonly CanvasVoicesDbContext _db;

    public EventsController(CanvasVoicesDbContext db) { _db = db; }

    /// <summary>Events visible to the caller. Members see approved-only by
    /// default; admins additionally see pending so they can review. Pass
    /// <c>status</c> to filter explicitly.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventDto>>> List(
        Guid groupId,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (!await IsMember(groupId, userId, ct)) return Forbid();
        var isAdmin = await IsAdmin(groupId, userId, ct);

        IQueryable<CanvasEvent> q = _db.Events.AsNoTracking()
            .Include(e => e.Location)
            .Where(e => e.GroupId == groupId);

        if (!string.IsNullOrEmpty(status))
        {
            q = q.Where(e => e.Status == status);
        }
        else if (!isAdmin)
        {
            // Members never see pending/rejected unless they ask
            // explicitly — keeps the feed clean of items the group
            // hasn't decided on yet.
            q = q.Where(e => e.Status == "approved");
        }

        var rows = await q.OrderByDescending(e => e.OccurredAt).ToListAsync(ct);
        return rows.Select(r => r.ToDto()).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<EventDto>> Propose(
        Guid groupId, [FromBody] ProposeEventRequest req, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (!await IsMember(groupId, userId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { message = "Title is required." });

        var loc = await _db.Locations.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == req.LocationId && l.GroupId == groupId, ct);
        if (loc is null) return BadRequest(new { message = "Location not found in this group." });

        var ev = new CanvasEvent
        {
            GroupId = groupId,
            LocationId = req.LocationId,
            Title = req.Title.Trim(),
            Description = (req.Description ?? "").Trim(),
            OccurredAt = DateTime.SpecifyKind(req.OccurredAt, DateTimeKind.Utc),
            Status = "pending",
            ProposedByUserId = userId,
            CreatedAt = DateTime.UtcNow,
        };
        // Admins proposing skip the approval queue — there's no reviewer
        // above them anyway. Matches the "members propose, admins
        // approve" rule's natural conclusion.
        if (await IsAdmin(groupId, userId, ct))
        {
            ev.Status = "approved";
            ev.DecidedByUserId = userId;
            ev.DecidedAt = DateTime.UtcNow;
        }
        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct);
        return ev.ToDto(loc.Name);
    }

    /// <summary>Admin decides on a pending event: <c>approve</c> or
    /// <c>reject</c>. Re-deciding an already-decided event is a 409 — the
    /// caller must propose a fresh one if they want to reopen.</summary>
    [HttpPost("{id:guid}/decide")]
    public async Task<ActionResult<EventDto>> Decide(
        Guid groupId, Guid id, [FromBody] DecideEventRequest req, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (!await IsAdmin(groupId, userId, ct)) return Forbid();
        if (req.Decision is not ("approve" or "reject"))
            return BadRequest(new { message = "Decision must be 'approve' or 'reject'." });

        var ev = await _db.Events.Include(e => e.Location)
            .FirstOrDefaultAsync(e => e.Id == id && e.GroupId == groupId, ct);
        if (ev is null) return NotFound();
        if (ev.Status != "pending")
            return Conflict(new { message = $"Event already {ev.Status}." });

        ev.Status = req.Decision == "approve" ? "approved" : "rejected";
        ev.DecidedByUserId = userId;
        ev.DecidedAt = DateTime.UtcNow;
        ev.DecisionNote = req.Note;
        await _db.SaveChangesAsync(ct);
        return ev.ToDto();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid groupId, Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id && e.GroupId == groupId, ct);
        if (ev is null) return NotFound();
        // The proposer can withdraw while pending; any admin can remove
        // at any state (e.g. retract a published event).
        var canDelete = (ev.ProposedByUserId == userId && ev.Status == "pending")
                     || await IsAdmin(groupId, userId, ct);
        if (!canDelete) return Forbid();
        _db.Events.Remove(ev);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private Task<bool> IsMember(Guid groupId, string userId, CancellationToken ct)
        => _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    private async Task<bool> IsAdmin(Guid groupId, string userId, CancellationToken ct)
    {
        var owner = await _db.Groups.AsNoTracking()
            .Where(g => g.Id == groupId).Select(g => g.OwnerId).FirstOrDefaultAsync(ct);
        if (owner == userId) return true;
        return await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId && m.Role == "admin", ct);
    }
}
