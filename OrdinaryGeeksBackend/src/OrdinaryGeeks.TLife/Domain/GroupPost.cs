using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// A feed post inside an accountability group. Carries optional
/// quantitative snapshots (weight, mood) so members can share progress
/// without leaving the composer.
/// </summary>
public class GroupPost
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    [Required, MaxLength(450)]
    public string AuthorId { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? AuthorDisplayName { get; set; }

    [Required, MaxLength(4000)]
    public string Body { get; set; } = string.Empty;

    /// <summary>Optional self-reported weight at the time of posting.</summary>
    public decimal? WeightLbs { get; set; }

    /// <summary>Optional mood tag: "great" | "good" | "ok" | "low" | "struggling".</summary>
    [MaxLength(20)]
    public string? Mood { get; set; }

    /// <summary>Optional eating tag: "on-plan" | "off-plan" | "binged" | "fasting" | "macros-hit".</summary>
    [MaxLength(20)]
    public string? EatingTag { get; set; }

    public int CommentCount { get; set; }
    public int CheerCount { get; set; }

    public bool IsRemoved { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
