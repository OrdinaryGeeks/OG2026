namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class MatchmakingQueueEntry
{
    public Guid Id { get; set; }
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }
    public Guid GameId { get; set; }
    public Game? Game { get; set; }
    public required string Mode { get; set; }
    public int? EloBucket { get; set; }
    public DateTime QueuedAt { get; set; }
    public Guid? RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Optional party group. When set, the matcher treats every queue entry
    /// sharing this party id as a single inseparable chunk — they go to the
    /// same room or none. Submitted by the party owner via the queue
    /// endpoint, which enqueues one row per current party member.
    /// </summary>
    public Guid? PartyId { get; set; }
    public PartyGroup? Party { get; set; }
}
