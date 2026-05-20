using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class LeaderboardEntry : EntityBase
{
    public Guid GameId { get; set; }
    public Game? Game { get; set; }

    public required string LeaderboardKey { get; set; }

    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }

    public long Score { get; set; }
    public int? EloRating { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string? MetadataJson { get; set; }
}
