using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Personal block list — feed and chat reads filter out content from
/// blocked authors. Symmetric in effect (blocker can't see blocked, and
/// vice versa) but stored one-directionally; the filter checks both
/// sides on read.
/// </summary>
public class UserBlock
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(450)]
    public string BlockerId { get; set; } = string.Empty;

    [Required, MaxLength(450)]
    public string BlockedId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
