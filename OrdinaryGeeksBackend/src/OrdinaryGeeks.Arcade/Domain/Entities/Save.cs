using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class Save : EntityBase
{
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }

    public Guid GameId { get; set; }
    public Game? Game { get; set; }

    /// <summary>1..5 typically. LRU rotation: writing slot N replaces the existing slot-N save.</summary>
    public int SlotId { get; set; }

    /// <summary>NULL = singleplayer save. Non-null = MP-room-bound save.</summary>
    public Guid? RoomId { get; set; }

    public required string SnapshotJson { get; set; }
    public string? ScreenshotRef { get; set; }
    public string? Label { get; set; }
}
