using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.VersusConnect.Domain;
using OrdinaryGeeks.VersusConnect.Persistence;

namespace OrdinaryGeeks.VersusConnect.Services;

/// <summary>
/// Recomputes a player's aggregate scoreboard from their raw ratings and
/// event participation. Called after each new <see cref="PlayerRating"/>
/// is written and after an event is completed (which is when no-shows
/// become final).
///
/// <para>This is cheap and synchronous on purpose — VersusConnect doesn't
/// have enough volume yet to need a background sweeper. If it grows, the
/// recompute can move behind a queue without changing the call sites.</para>
/// </summary>
public interface IReputationService
{
    Task RecomputeAsync(string userId, CancellationToken ct);
}

public class ReputationService : IReputationService
{
    private readonly VersusConnectDbContext _db;
    public ReputationService(VersusConnectDbContext db) { _db = db; }

    public async Task RecomputeAsync(string userId, CancellationToken ct)
    {
        var ratings = await _db.PlayerRatings
            .Where(x => x.RatedUserId == userId)
            .Select(x => new { x.Reliability, x.Fun })
            .ToListAsync(ct);

        var hosted = await _db.Events
            .CountAsync(x => x.HostUserId == userId && x.Status != EventStatus.Cancelled, ct);

        var attended = await _db.Signups
            .CountAsync(x => x.UserId == userId
                && (x.Status == SignupStatus.Attended || x.Status == SignupStatus.Going), ct);

        var noShows = await _db.Signups
            .CountAsync(x => x.UserId == userId && x.Status == SignupStatus.NoShow, ct);

        var row = await _db.PlayerReputations.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (row is null)
        {
            row = new PlayerReputation { UserId = userId };
            _db.PlayerReputations.Add(row);
        }

        row.RatingCount = ratings.Count;
        row.AvgReliability = ratings.Count == 0 ? 0 : ratings.Average(r => (double)r.Reliability);
        row.AvgFun = ratings.Count == 0 ? 0 : ratings.Average(r => (double)r.Fun);
        row.EventsHosted = hosted;
        row.EventsAttended = attended;
        row.NoShowCount = noShows;
        row.LastUpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
    }
}
