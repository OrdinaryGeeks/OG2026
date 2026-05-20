using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One chat-room message in an accountability group. Persisted so members
/// can scroll back history on reconnect (SignalR fan-out is best-effort).
/// </summary>
public class GroupChatMessage
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    [Required, MaxLength(450)]
    public string AuthorId { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? AuthorDisplayName { get; set; }

    [Required, MaxLength(2000)]
    public string Body { get; set; } = string.Empty;

    public bool IsRemoved { get; set; }

    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
