using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Options;
using OrdinaryGeeks.Arcade.Persistence;

namespace OrdinaryGeeks.Arcade.Services;

/// <summary>
/// Background worker that closes the ranked loop: after a ranked
/// <see cref="Room"/> is marked closed, walk its <see cref="MatchResult"/>
/// rows, compute per-player Elo deltas with the configured K-factor,
/// and write the new Elo back to the canonical leaderboard
/// (<c>LeaderboardEntry.LeaderboardKey == MatchmakingOptions.RankedLeaderboardKey</c>).
///
/// <para>Algorithm (pairwise Elo, normalized by pair count):</para>
/// <list type="number">
///   <item>Find rooms where <c>IsRanked</c>, <c>State == "closed"</c>,
///   <c>EloProcessedAt IS NULL</c>, and at least two <see cref="MatchResult"/>
///   rows exist. Skip rooms with fewer than two scores — we need a pair
///   to compute a delta.</item>
///   <item>For each room, read every player's current Elo from
///   <see cref="LeaderboardEntry"/>. Players who never submitted before
///   start at <see cref="MatchmakingOptions.StartingElo"/>.</item>
///   <item>For every pair <c>(i, j)</c>: compute the expected outcome
///   from the Elo difference, the actual outcome from the score
///   comparison (1 for win, 0.5 for tie, 0 for loss), and add
///   <c>K * (actual - expected) / (n - 1)</c> to player <c>i</c>'s delta.
///   Normalising by <c>(n - 1)</c> keeps the total swing bounded as the
///   room size grows.</item>
///   <item>Upsert each player's new Elo back into the leaderboard and
///   stamp <c>Room.EloProcessedAt</c> so the room is never reprocessed.</item>
/// </list>
///
/// <para>Tick cadence: every <see cref="MatchmakingOptions.EloWritebackTickSeconds"/>
/// seconds, or 5s when unset. Each tick processes up to <see cref="RoomsPerTick"/>
/// rooms — a sensible cap so a backlog can't starve the scheduler.</para>
/// </summary>
public sealed class EloWritebackWorker : BackgroundService
{
    /// <summary>
    /// Max rooms one tick will process. The bound exists so a long
    /// backlog (e.g. the worker was offline overnight) doesn't burn one
    /// transaction reading thousands of MatchResults at once.
    /// </summary>
    public const int RoomsPerTick = 50;

    private readonly IServiceScopeFactory _scopes;
    private readonly IOptionsMonitor<MatchmakingOptions> _opts;
    private readonly ILogger<EloWritebackWorker> _log;

    public EloWritebackWorker(
        IServiceScopeFactory scopes,
        IOptionsMonitor<MatchmakingOptions> opts,
        ILogger<EloWritebackWorker> log)
    {
        _scopes = scopes;
        _opts = opts;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _log.LogError(ex, "EloWritebackWorker tick failed.");
            }

            var tickSeconds = Math.Max(1, _opts.CurrentValue.EloWritebackTickSeconds);
            try { await Task.Delay(TimeSpan.FromSeconds(tickSeconds), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArcadeDbContext>();
        var opts = _opts.CurrentValue;

        // Candidate rooms: closed and ranked, never Elo-processed. We
        // also require ≥2 MatchResults so we don't spin on rooms that
        // ended without scores (e.g. host bailed before anyone reported).
        var rooms = await db.Rooms
            .Where(r => r.IsRanked
                     && r.State == "closed"
                     && r.EloProcessedAt == null
                     && db.MatchResults.Count(m => m.RoomId == r.Id) >= 2)
            .OrderBy(r => r.ClosedAt)
            .Take(RoomsPerTick)
            .ToListAsync(ct);

        if (rooms.Count == 0) return;

        var roomsProcessed = 0;
        foreach (var room in rooms)
        {
            var processed = await ProcessRoomAsync(db, opts, room, ct);
            if (processed) roomsProcessed += 1;
        }

        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
            if (roomsProcessed > 0)
                _log.LogDebug("EloWritebackWorker: processed {N} ranked room(s).", roomsProcessed);
        }
    }

    private async Task<bool> ProcessRoomAsync(
        ArcadeDbContext db, MatchmakingOptions opts, Room room, CancellationToken ct)
    {
        var results = await db.MatchResults
            .Where(m => m.RoomId == room.Id)
            .ToListAsync(ct);
        if (results.Count < 2) return false;

        var playerIds = results.Select(r => r.PlayerId).ToList();

        // Pull current Elo rows for every participant in one query —
        // missing rows mean the player is unplaced and uses StartingElo.
        var existing = await db.Leaderboards
            .Where(l => l.GameId == room.GameId
                     && l.LeaderboardKey == opts.RankedLeaderboardKey
                     && playerIds.Contains(l.PlayerId))
            .ToListAsync(ct);
        var existingByPlayer = existing.ToDictionary(l => l.PlayerId);

        var currentElo = playerIds.ToDictionary(
            pid => pid,
            pid => existingByPlayer.TryGetValue(pid, out var row)
                ? (int)row.Score
                : opts.StartingElo);

        // Pairwise Elo. The (n - 1) normaliser keeps the sum of deltas
        // bounded — without it, an 8-player room would swing scores 7x
        // wider than a 1v1.
        var deltas = playerIds.ToDictionary(pid => pid, _ => 0.0);
        var k = opts.EloK;
        var n = results.Count;
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < n; j++)
            {
                if (i == j) continue;
                var a = results[i];
                var b = results[j];
                var eloDiff = currentElo[b.PlayerId] - currentElo[a.PlayerId];
                var expected = 1.0 / (1.0 + Math.Pow(10.0, eloDiff / 400.0));
                double actual = a.Score > b.Score ? 1.0 : (a.Score == b.Score ? 0.5 : 0.0);
                deltas[a.PlayerId] += k * (actual - expected) / (n - 1);
            }
        }

        var now = DateTime.UtcNow;
        foreach (var pid in playerIds)
        {
            var newElo = (int)Math.Round(currentElo[pid] + deltas[pid]);
            if (existingByPlayer.TryGetValue(pid, out var row))
            {
                row.Score = newElo;
                row.EloRating = newElo;
                row.SubmittedAt = now;
            }
            else
            {
                db.Leaderboards.Add(new LeaderboardEntry
                {
                    GameId = room.GameId,
                    LeaderboardKey = opts.RankedLeaderboardKey,
                    PlayerId = pid,
                    Score = newElo,
                    EloRating = newElo,
                });
            }
        }
        room.EloProcessedAt = now;
        _log.LogInformation(
            "EloWritebackWorker: applied Elo deltas to {Count} players for room {RoomId} (game {GameId}).",
            playerIds.Count, room.Id, room.GameId);
        return true;
    }
}
