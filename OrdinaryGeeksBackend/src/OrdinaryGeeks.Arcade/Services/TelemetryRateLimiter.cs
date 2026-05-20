using System.Collections.Concurrent;

namespace OrdinaryGeeks.Arcade.Services;

/// <summary>
/// Bounded per-(player, kind) rate limit for telemetry submissions.
///
/// <para>In-memory bucket: each (player, kind) key holds the timestamps of
/// the last <c>WindowMaxEvents</c> accepted events. <see cref="TryAccept"/>
/// drops expired timestamps, checks the remaining count, and either records
/// a new one or rejects.</para>
///
/// <para>Singleton — fine while the API runs in a single process. If we
/// ever scale out, replace with a distributed limiter (Redis, etc.); the
/// interface stays the same.</para>
/// </summary>
public sealed class TelemetryRateLimiter
{
    public const int WindowMaxEvents = 60;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<(Guid PlayerId, string Kind), Queue<DateTime>> _buckets = new();

    public bool TryAccept(Guid playerId, string kind, DateTime now)
    {
        var key = (playerId, kind);
        var bucket = _buckets.GetOrAdd(key, _ => new Queue<DateTime>(WindowMaxEvents));

        // Per-bucket lock — fine-grained enough that contention is per
        // (player, kind), not global.
        lock (bucket)
        {
            var cutoff = now - Window;
            while (bucket.Count > 0 && bucket.Peek() < cutoff)
                bucket.Dequeue();

            if (bucket.Count >= WindowMaxEvents) return false;
            bucket.Enqueue(now);
        }
        return true;
    }
}
