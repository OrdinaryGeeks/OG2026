using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// Per-player per-game progression summary. Composite PK (PlayerId, GameId).
/// </summary>
public class PlayerGame : ISoftDeletable, ITimestamped, IConcurrent
{
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }

    public Guid GameId { get; set; }
    public Game? Game { get; set; }

    public int Level { get; set; } = 1;
    public long Xp { get; set; }
    public DateTime? LastPlayedAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
