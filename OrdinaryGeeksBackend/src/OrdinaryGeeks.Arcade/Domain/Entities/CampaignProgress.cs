namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class CampaignProgress
{
    public Guid Id { get; set; }
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }
    public Guid GameId { get; set; }
    public Game? Game { get; set; }

    /// <summary>Envelope id (slug or guid), not a FK GUID — campaigns are JSON-defined.</summary>
    public required string CampaignId { get; set; }
    public required string ChapterId { get; set; }

    /// <summary>NULL = singleplayer; non-null = MP-coop room scoping.</summary>
    public Guid? RoomId { get; set; }
    public Room? Room { get; set; }

    public bool SeenByPlayer { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
