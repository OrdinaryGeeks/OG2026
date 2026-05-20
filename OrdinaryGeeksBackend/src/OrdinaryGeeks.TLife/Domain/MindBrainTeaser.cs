using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One brain-teaser. Question shown immediately, hint and answer
/// revealed on demand. Difficulty is a 1-5 scale for filtering.
/// </summary>
public class MindBrainTeaser
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>"logic" | "lateral" | "riddle" | "math" | "trivia".</summary>
    [Required, MaxLength(20)]
    public string Category { get; set; } = "logic";

    [Required, MaxLength(2000)]
    public string Question { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Answer { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Hint { get; set; }

    /// <summary>1 (easy) to 5 (hard).</summary>
    public int Difficulty { get; set; } = 2;

    public bool IsPublished { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
