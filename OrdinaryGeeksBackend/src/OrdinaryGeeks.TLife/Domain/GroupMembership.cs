using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Membership row joining a user to an <see cref="AccountabilityGroup"/>.
/// Owners are tracked here too (Role = "owner") so all membership reads
/// flow through the same table.
/// </summary>
public class GroupMembership
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }
    public AccountabilityGroup? Group { get; set; }

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>"owner" | "moderator" | "member".</summary>
    [Required, MaxLength(20)]
    public string Role { get; set; } = "member";

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Optional snapshot of the user's display name at join time, so feeds render without an Identity join.</summary>
    [MaxLength(120)]
    public string? DisplayName { get; set; }
}
