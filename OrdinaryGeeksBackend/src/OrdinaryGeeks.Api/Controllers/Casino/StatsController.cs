using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Casino.Domain;
using OrdinaryGeeks.Casino.Models;
using OrdinaryGeeks.Casino.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.Casino;

/// <summary>
/// Aggregate stats for the dashboard: totals plus per-game and per-casino
/// breakdowns over an optional date window. Read-only — GET is unaffected by
/// the WebDAV note.
/// </summary>
[ApiController]
[Authorize]
[Route("api/casino/stats")]
public class StatsController : ControllerBase
{
    private readonly CasinoDbContext _db;

    public StatsController(CasinoDbContext db) => _db = db;

    /// <summary>Aggregates the user's sessions/events in the window (by start time / event time).</summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var fromUtc = from?.ToUniversalTime();
        var toUtc   = to?.ToUniversalTime();
        var now     = DateTime.UtcNow;

        var sessionQ = _db.Sessions.AsNoTracking().Where(s => s.UserId == uid);
        if (fromUtc.HasValue) sessionQ = sessionQ.Where(s => s.StartedAt >= fromUtc.Value);
        if (toUtc.HasValue) sessionQ = sessionQ.Where(s => s.StartedAt <= toUtc.Value);

        var sessions = await sessionQ
            .Select(s => new
            {
                s.CasinoName,
                s.BuyIn,
                s.CashOut,
                s.Status,
                s.StartedAt,
                s.EndedAt,
                s.PointsEarned,
                EventSum = s.Events.Sum(e => (decimal?)e.Amount) ?? 0m,
            })
            .ToListAsync(ct);

        var eventQ = _db.Events.AsNoTracking().Where(e => e.UserId == uid);
        if (fromUtc.HasValue) eventQ = eventQ.Where(e => e.At >= fromUtc.Value);
        if (toUtc.HasValue) eventQ = eventQ.Where(e => e.At <= toUtc.Value);

        var events = await eventQ
            .Select(e => new { e.Game, e.Amount, e.Points })
            .ToListAsync(ct);

        // Per-session net: closed = cash-out minus buy-in; open = running event total.
        decimal SessionNet(decimal buyIn, decimal? cashOut, decimal eventSum)
            => cashOut.HasValue ? cashOut.Value - buyIn : eventSum;

        var byCasino = sessions
            .GroupBy(s => s.CasinoName)
            .Select(g => new CasinoBreakdown(
                g.Key,
                g.Sum(s => SessionNet(s.BuyIn, s.CashOut, s.EventSum)),
                g.Count()))
            .OrderByDescending(c => c.Sessions)
            .ToList();

        var byGame = events
            .GroupBy(e => e.Game)
            .Select(g => new GameBreakdown(
                g.Key,
                g.Sum(e => e.Amount),
                g.Count(),
                g.Sum(e => e.Points)))
            .OrderByDescending(g => g.Count)
            .ToList();

        var response = new StatsResponse(
            SessionCount:     sessions.Count,
            OpenSessionCount: sessions.Count(s => s.Status == SessionStatus.Open),
            TotalBuyIn:       sessions.Sum(s => s.BuyIn),
            TotalCashOut:     sessions.Sum(s => s.CashOut ?? 0m),
            NetResult:        sessions.Sum(s => SessionNet(s.BuyIn, s.CashOut, s.EventSum)),
            TotalPoints:      sessions.Sum(s => s.PointsEarned),
            TotalTimeMinutes: (int)sessions.Sum(s => Math.Max(0, ((s.EndedAt ?? now) - s.StartedAt).TotalMinutes)),
            ByGame:           byGame,
            ByCasino:         byCasino);

        return Ok(response);
    }
}
