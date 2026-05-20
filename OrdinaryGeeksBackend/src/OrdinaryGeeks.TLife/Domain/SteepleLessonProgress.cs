using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Per-(user, lesson) journal + completion row. The reflection text is
/// private to the user — never returned in feed/group endpoints. One
/// row per pair, enforced by a unique index; updates rewrite in place.
/// </summary>
public class SteepleLessonProgress
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public Guid LessonId { get; set; }

    /// <summary>Denormalized so reads of "my journal across this track" stay one query.</summary>
    public Guid TrackId { get; set; }

    /// <summary>User's private journal entry for this lesson's reflection prompt.</summary>
    [MaxLength(8000)]
    public string? Reflection { get; set; }

    public DateTime? CompletedAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
