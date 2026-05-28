using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Casino.Domain;
using OrdinaryGeeks.Casino.Models;
using OrdinaryGeeks.Casino.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.Casino;

/// <summary>
/// CRUD for casino sessions. A session tracks one visit: buy-in, cash-out,
/// casino, primary game, time, and points. Individual win/loss outcomes live
/// in <see cref="SessionEventsController"/> as child events.
///
/// Mutations use path-segmented POST (e.g. <c>/{id}/close</c>) rather than PUT
/// to avoid WinHost IIS WebDAV interception (architecture doc §6). DELETE is
/// only used on sub-segmented routes.
/// </summary>
[ApiController]
[Authorize]
[Route("api/casino/sessions")]
public class SessionsController : ControllerBase
{
    private readonly CasinoDbContext _db;

    public SessionsController(CasinoDbContext db) => _db = db;

    /// <summary>Starts a new (open) session.</summary>
    [HttpPost]
    public async Task<IActionResult> Start([FromBody] StartSessionRequest req, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(req.CasinoName))
            return BadRequest(new { error = "CasinoName is required." });
        if (req.BuyIn < 0)
            return BadRequest(new { error = "BuyIn must be zero or positive." });

        var session = new CasinoSession
        {
            Id          = Guid.NewGuid(),
            UserId      = uid,
            CasinoName  = req.CasinoName.Trim(),
            PrimaryGame = string.IsNullOrWhiteSpace(req.PrimaryGame) ? null : req.PrimaryGame.Trim(),
            BuyIn       = req.BuyIn,
            Notes       = string.IsNullOrWhiteSpace(req.Notes) ? null : req.Notes.Trim(),
            StartedAt   = (req.StartedAt ?? DateTime.UtcNow).ToUniversalTime(),
            Status      = SessionStatus.Open,
        };

        _db.Sessions.Add(session);
        await _db.SaveChangesAsync(ct);

        return Ok(ToSummary(session, eventSum: 0, eventCount: 0));
    }

    /// <summary>Lists the user's sessions, newest first. Optional status + date window.</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        limit = Math.Clamp(limit, 1, 200);

        var q = _db.Sessions.AsNoTracking().Where(s => s.UserId == uid);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<SessionStatus>(status, true, out var st))
            q = q.Where(s => s.Status == st);
        if (from.HasValue) q = q.Where(s => s.StartedAt >= from.Value.ToUniversalTime());
        if (to.HasValue) q = q.Where(s => s.StartedAt <= to.Value.ToUniversalTime());

        var rows = await q
            .OrderByDescending(s => s.StartedAt)
            .Take(limit)
            .Select(s => new
            {
                Session   = s,
                EventSum  = s.Events.Sum(e => (decimal?)e.Amount) ?? 0m,
                EventCount = s.Events.Count(),
            })
            .ToListAsync(ct);

        return Ok(rows.Select(r => ToSummary(r.Session, r.EventSum, r.EventCount)));
    }

    /// <summary>Returns one session with its full event timeline.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var session = await _db.Sessions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == uid, ct);
        if (session == null) return NotFound();

        var events = await _db.Events.AsNoTracking()
            .Where(e => e.SessionId == id)
            .OrderBy(e => e.At)
            .Select(e => new EventDto(e.Id, e.SessionId, e.Game, e.Amount, e.Points, e.Note, e.At))
            .ToListAsync(ct);

        var eventSum = events.Sum(e => e.Amount);
        return Ok(new SessionDetail(ToSummary(session, eventSum, events.Count), events));
    }

    /// <summary>Cashes out and closes a session. Path-segmented POST (not PUT) per WebDAV note.</summary>
    [HttpPost("{id:guid}/close")]
    public async Task<IActionResult> Close(Guid id, [FromBody] CloseSessionRequest req, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        if (req.CashOut < 0)
            return BadRequest(new { error = "CashOut must be zero or positive." });

        var session = await _db.Sessions.FirstOrDefaultAsync(s => s.Id == id && s.UserId == uid, ct);
        if (session == null) return NotFound();
        if (session.Status == SessionStatus.Closed)
            return Conflict(new { error = "Session is already closed." });

        session.CashOut = req.CashOut;
        session.EndedAt = (req.EndedAt ?? DateTime.UtcNow).ToUniversalTime();
        session.Status  = SessionStatus.Closed;

        await _db.SaveChangesAsync(ct);

        var eventSum = await _db.Events.Where(e => e.SessionId == id).SumAsync(e => (decimal?)e.Amount, ct) ?? 0m;
        var eventCount = await _db.Events.CountAsync(e => e.SessionId == id, ct);
        return Ok(ToSummary(session, eventSum, eventCount));
    }

    /// <summary>Deletes a session and (via cascade) its events. Sub-segmented route, WebDAV-safe.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var deleted = await _db.Sessions
            .Where(s => s.Id == id && s.UserId == uid)
            .ExecuteDeleteAsync(ct);

        return deleted == 0 ? NotFound() : NoContent();
    }

    private static SessionSummary ToSummary(CasinoSession s, decimal eventSum, int eventCount)
    {
        // Closed sessions know their real result (cash-out minus buy-in).
        // Open sessions estimate the running net from logged events.
        var net = s.CashOut.HasValue ? s.CashOut.Value - s.BuyIn : eventSum;
        var end = s.EndedAt ?? DateTime.UtcNow;
        var minutes = (int)Math.Max(0, (end - s.StartedAt).TotalMinutes);

        return new SessionSummary(
            s.Id, s.CasinoName, s.PrimaryGame, s.BuyIn, s.CashOut, net,
            s.PointsEarned, s.StartedAt, s.EndedAt, minutes, s.Status.ToString(), eventCount);
    }
}
