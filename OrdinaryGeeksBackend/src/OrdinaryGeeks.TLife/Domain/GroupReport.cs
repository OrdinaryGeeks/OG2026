using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// User-submitted report on a post, comment, chat message, or member.
/// Sent to the group owner (and platform admin) for review. Resolution
/// is tracked inline so the same target isn't re-actioned twice.
/// </summary>
public class GroupReport
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    [Required, MaxLength(450)]
    public string ReporterId { get; set; } = string.Empty;

    /// <summary>"post" | "comment" | "chat" | "user".</summary>
    [Required, MaxLength(20)]
    public string TargetType { get; set; } = "post";

    /// <summary>Id of the target row. For "user" this is the AspNetUsers.Id string parsed as Guid is wrong — we store it as a separate field.</summary>
    public Guid? TargetId { get; set; }

    /// <summary>Used when TargetType == "user".</summary>
    [MaxLength(450)]
    public string? TargetUserId { get; set; }

    [Required, MaxLength(40)]
    public string Reason { get; set; } = "other";

    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>"open" | "actioned" | "dismissed".</summary>
    [Required, MaxLength(20)]
    public string Status { get; set; } = "open";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    [MaxLength(450)]
    public string? ResolvedByUserId { get; set; }
}
