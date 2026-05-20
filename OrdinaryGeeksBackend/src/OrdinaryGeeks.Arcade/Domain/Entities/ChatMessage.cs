namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class ChatMessage
{
    public Guid Id { get; set; }

    /// <summary>
    /// 'general' | 'guild:{guildId}' | 'game:{roomId}' | 'friend:{canonicalPairId}'
    /// where canonicalPairId is the lower of the two player GUIDs.
    /// </summary>
    public required string Channel { get; set; }

    public Guid SenderId { get; set; }
    public PlayerProfile? Sender { get; set; }

    public required string Body { get; set; }
    public DateTime SentAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
