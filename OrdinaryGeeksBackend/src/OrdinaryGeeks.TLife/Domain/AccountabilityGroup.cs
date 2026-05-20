using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// A group people join to keep each other accountable on their
/// transformation journey. Each group has an owner (the creator), a
/// privacy mode that controls how members join, and a feed + chat room.
/// </summary>
public class AccountabilityGroup
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>"open" (anyone joins immediately) | "request" (owner approves) | "secret" (invite only).</summary>
    [Required, MaxLength(20)]
    public string Privacy { get; set; } = "open";

    /// <summary>Identity user id of the group's creator/owner.</summary>
    [Required, MaxLength(450)]
    public string OwnerId { get; set; } = string.Empty;

    /// <summary>Free-form focus tag for discovery ("weight-loss" | "strength" | "mental-health" | ...).</summary>
    [MaxLength(60)]
    public string Focus { get; set; } = string.Empty;

    public int MemberCount { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<GroupMembership> Members { get; set; } = new List<GroupMembership>();
}
