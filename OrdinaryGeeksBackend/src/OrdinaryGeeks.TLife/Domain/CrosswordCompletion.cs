using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Per-(user, puzzle) completion record. One row per first completion;
/// subsequent re-plays update the same row (best time wins).
/// </summary>
public class CrosswordCompletion
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public Guid PuzzleId { get; set; }

    /// <summary>Best (lowest) duration so re-plays can improve.</summary>
    public int? BestDurationMs { get; set; }

    public int Attempts { get; set; } = 1;

    public DateTime FirstCompletedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastCompletedAt { get; set; } = DateTime.UtcNow;
}
