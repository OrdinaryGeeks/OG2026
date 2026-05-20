namespace OrdinaryGeeks.Arcade.Options;

/// <summary>
/// Tuning knobs for ranked matchmaking. Bound from configuration section
/// <c>Arcade:Matchmaking</c> at startup; the matchmaker reads a copy at
/// each tick so a live config reload would take effect on the next pass.
///
/// <para>The Elo system uses a fixed bucket size (<see cref="EloBucketSize"/>)
/// to coarsen player scores. Two players are eligible to match when their
/// buckets differ by ≤ tolerance, where tolerance grows with time-in-queue:
/// <c>tolerance(seconds) = min(MaxBucketTolerance,
/// floor(seconds / ToleranceGrowthSeconds))</c>. A fresh queue entry only
/// matches its exact bucket; after <c>ToleranceGrowthSeconds × MaxBucketTolerance</c>
/// seconds it matches anyone. Unranked entries (<c>EloBucket == null</c>) skip
/// the Elo check entirely and pair freely within their (game, mode) bucket.</para>
/// </summary>
public sealed class MatchmakingOptions
{
    /// <summary>Starting Elo for a player without a ranked score row. 1200 is the canonical Elo midpoint.</summary>
    public int StartingElo { get; set; } = 1200;

    /// <summary>Elo points per bucket. 100 gives ~10 buckets across the canonical 600..1800 spread.</summary>
    public int EloBucketSize { get; set; } = 100;

    /// <summary>Seconds in queue before tolerance grows by one bucket. Lower = more lenient matching.</summary>
    public int ToleranceGrowthSeconds { get; set; } = 30;

    /// <summary>Cap on the bucket-distance tolerance. Past this, an entry matches anyone in its (game, mode).</summary>
    public int MaxBucketTolerance { get; set; } = 10;

    /// <summary>The leaderboard key whose Score column holds the player's ranked Elo.</summary>
    public string RankedLeaderboardKey { get; set; } = "elo";

    /// <summary>
    /// K-factor used by <c>EloWritebackWorker</c> when computing per-match
    /// Elo deltas. 32 is the chess-rating canonical for new players; lower
    /// stabilises high-Elo veterans, higher swings new accounts faster.
    /// </summary>
    public int EloK { get; set; } = 32;

    /// <summary>
    /// How often the Elo writeback worker scans for unprocessed closed
    /// ranked rooms. 5s is plenty — Elo updates aren't time-critical and
    /// each scan only touches recently-closed rooms.
    /// </summary>
    public int EloWritebackTickSeconds { get; set; } = 5;
}
