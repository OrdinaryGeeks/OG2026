namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// Per-(Room, Player) score row. Written by the leaderboard submit
/// endpoint and read by <c>EloWritebackWorker</c> to compute the Elo
/// deltas owed to each player after a ranked match closes.
///
/// <para>The general <see cref="LeaderboardEntry"/> table is best-score-wins,
/// so it can't answer "what did each player score in this room?" — that
/// shape is what this entity owns. We keep both: the leaderboard surfaces
/// the player's record, the match result tells the Elo worker the truth
/// about a single sitting.</para>
/// </summary>
public class MatchResult
{
    public Guid RoomId { get; set; }
    public Room? Room { get; set; }
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }
    public long Score { get; set; }
    public DateTime SubmittedAt { get; set; }
}
