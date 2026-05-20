using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Pending request to join a privacy="request" group. Owners decide via
/// <c>POST /api/tlife/groups/{id}/requests/{requestId}/decision</c>.
/// </summary>
public class GroupJoinRequest
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Message { get; set; }

    /// <summary>"pending" | "approved" | "denied".</summary>
    [Required, MaxLength(20)]
    public string Status { get; set; } = "pending";

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }

    [MaxLength(450)]
    public string? DecidedByUserId { get; set; }
}
