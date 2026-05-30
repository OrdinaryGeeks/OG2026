using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Casino.Domain;
using OrdinaryGeeks.Casino.Models;
using OrdinaryGeeks.Casino.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.Casino;

/// <summary>
/// Read-only data-takeout for a casino-tracker user: every session
/// they've opened plus every event ever logged against those sessions.
/// The mobile "Download from cloud" flow saves the envelope to disk
/// so the user has a personal copy / device-migration artefact.
///
/// No POST counterpart: sessions are timestamped at start/close and a
/// bulk re-import would create stale duplicates rather than restore
/// meaningful state.
/// </summary>
[ApiController]
[Authorize]
[Route("api/casino/backup")]
public class BackupController : ControllerBase
{
    private readonly CasinoDbContext _db;

    public BackupController(CasinoDbContext db) => _db = db;

    public record CasinoBackupResponse(
        int Version,
        DateTime ExportedAt,
        string UserId,
        IReadOnlyList<SessionDetail> Sessions);

    [HttpGet]
    public async Task<ActionResult<CasinoBackupResponse>> Export(CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var sessions = await _db.Sessions.AsNoTracking()
            .Where(s => s.UserId == uid)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync(ct);

        var sessionIds = sessions.Select(s => s.Id).ToList();
        var events = sessionIds.Count == 0
            ? new List<SessionEvent>()
            : await _db.Events.AsNoTracking()
                .Where(e => sessionIds.Contains(e.SessionId))
                .OrderBy(e => e.At)
                .ToListAsync(ct);

        var eventsBySession = events
            .GroupBy(e => e.SessionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var details = sessions.Select(s =>
        {
            var sEvents = eventsBySession.TryGetValue(s.Id, out var list)
                ? list
                : new List<SessionEvent>();
            var net = (s.CashOut ?? 0) - s.BuyIn + sEvents.Sum(e => e.Amount);
            var duration = (int)((s.EndedAt ?? DateTime.UtcNow) - s.StartedAt).TotalMinutes;
            var summary = new SessionSummary(
                Id: s.Id,
                CasinoName: s.CasinoName,
                PrimaryGame: s.PrimaryGame,
                BuyIn: s.BuyIn,
                CashOut: s.CashOut,
                Net: net,
                PointsEarned: s.PointsEarned,
                StartedAt: s.StartedAt,
                EndedAt: s.EndedAt,
                DurationMinutes: Math.Max(0, duration),
                Status: s.Status.ToString(),
                EventCount: sEvents.Count);
            var eventDtos = sEvents.Select(e => new EventDto(
                Id: e.Id,
                SessionId: e.SessionId,
                Game: e.Game,
                Amount: e.Amount,
                Points: e.Points,
                Note: e.Note,
                At: e.At)).ToList();
            return new SessionDetail(summary, eventDtos);
        }).ToList();

        return new CasinoBackupResponse(
            Version: 1,
            ExportedAt: DateTime.UtcNow,
            UserId: uid,
            Sessions: details);
    }
}
