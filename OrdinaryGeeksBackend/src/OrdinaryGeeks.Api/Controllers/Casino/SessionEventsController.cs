using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Casino.Domain;
using OrdinaryGeeks.Casino.Models;
using OrdinaryGeeks.Casino.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.Casino;

/// <summary>
/// At-the-table win/loss/points outcomes for a session — the events the
/// phone/web "Table Mode" buttons emit. Every write re-checks that the parent
/// session belongs to the caller and is still open.
/// </summary>
[ApiController]
[Authorize]
[Route("api/casino/sessions/{sessionId:guid}/events")]
public class SessionEventsController : ControllerBase
{
    private readonly CasinoDbContext _db;

    public SessionEventsController(CasinoDbContext db) => _db = db;

    /// <summary>Records one outcome. Positive <c>Amount</c> = win, negative = loss.</summary>
    [HttpPost]
    public async Task<IActionResult> Add(Guid sessionId, [FromBody] AddEventRequest req, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(req.Game))
            return BadRequest(new { error = "Game is required." });

        var session = await _db.Sessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == uid, ct);
        if (session == null) return NotFound();
        if (session.Status == SessionStatus.Closed)
            return Conflict(new { error = "Cannot add events to a closed session." });

        var ev = new SessionEvent
        {
            Id        = Guid.NewGuid(),
            SessionId = sessionId,
            UserId    = uid,
            Game      = req.Game.Trim(),
            Amount    = req.Amount,
            Points    = req.Points,
            Note      = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim(),
            At        = (req.At ?? DateTime.UtcNow).ToUniversalTime(),
        };
        _db.Events.Add(ev);

        // Keep the session's running points total in step with its events.
        if (req.Points != 0)
            session.PointsEarned += req.Points;

        await _db.SaveChangesAsync(ct);

        return Ok(new EventDto(ev.Id, ev.SessionId, ev.Game, ev.Amount, ev.Points, ev.Note, ev.At));
    }

    /// <summary>Lists a session's events, oldest first.</summary>
    [HttpGet]
    public async Task<IActionResult> List(Guid sessionId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var owns = await _db.Sessions.AnyAsync(s => s.Id == sessionId && s.UserId == uid, ct);
        if (!owns) return NotFound();

        var events = await _db.Events.AsNoTracking()
            .Where(e => e.SessionId == sessionId)
            .OrderBy(e => e.At)
            .Select(e => new EventDto(e.Id, e.SessionId, e.Game, e.Amount, e.Points, e.Note, e.At))
            .ToListAsync(ct);

        return Ok(events);
    }

    /// <summary>Removes a mis-tapped event. Sub-segmented route, WebDAV-safe.</summary>
    [HttpDelete("{eventId:guid}")]
    public async Task<IActionResult> Delete(Guid sessionId, Guid eventId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var ev = await _db.Events
            .FirstOrDefaultAsync(e => e.Id == eventId && e.SessionId == sessionId && e.UserId == uid, ct);
        if (ev == null) return NotFound();

        // Roll back the points this event contributed to the session total.
        if (ev.Points != 0)
        {
            var session = await _db.Sessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == uid, ct);
            if (session != null) session.PointsEarned -= ev.Points;
        }

        _db.Events.Remove(ev);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}
