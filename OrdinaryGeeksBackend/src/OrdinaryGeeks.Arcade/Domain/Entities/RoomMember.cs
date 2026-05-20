namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// One row per (room, player) — the per-room roster. Lets us answer
/// "who was in this room?" cheaply, which gates the chat
/// <c>game:{roomId}</c> channel and the leaderboard-submit validation
/// (a score can only be submitted by someone who was actually in the
/// room where it was earned).
///
/// <para>Composite primary key (RoomId, PlayerId). <c>LeftAt</c> is
/// nullable: a row with <c>LeftAt == null</c> means the player is still
/// in the room; we keep the row in place after they leave so historical
/// "was X in room Y?" queries still resolve.</para>
/// </summary>
public class RoomMember
{
    public Guid RoomId { get; set; }
    public Room? Room { get; set; }

    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }

    public DateTime JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
}
