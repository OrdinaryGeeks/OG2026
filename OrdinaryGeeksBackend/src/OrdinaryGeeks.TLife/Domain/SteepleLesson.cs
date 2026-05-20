using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One day of a Steeple track. Carries a primary-source reading (e.g.
/// a scripture passage), a brief contextual framing, and a reflection
/// prompt that opens into the user's private journal.
/// </summary>
public class SteepleLesson
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TrackId { get; set; }
    public SteepleTrack? Track { get; set; }

    /// <summary>1-indexed day within the track.</summary>
    public int DayNumber { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>e.g. "Matthew 5:3-12", "Quran 1:1-7", "Bhagavad Gita 2:47", "Dhammapada 1:1-2".</summary>
    [MaxLength(120)]
    public string SourceReference { get; set; } = string.Empty;

    /// <summary>
    /// The actual primary-text passage, verbatim from the public-domain
    /// translation cited on the parent track.
    /// </summary>
    [Required, MaxLength(8000)]
    public string SourceText { get; set; } = string.Empty;

    /// <summary>
    /// One short paragraph of context — what the passage is, when it
    /// was written, why it matters to practitioners. Kept tight and
    /// factual; interpretive depth is left to the reflection prompt
    /// and to the reader's own teacher.
    /// </summary>
    [MaxLength(2000)]
    public string Context { get; set; } = string.Empty;

    /// <summary>
    /// The open-ended question that invites the user into the journal.
    /// Designed to be answerable from any belief stance — atheist,
    /// agnostic, devout, curious.
    /// </summary>
    [Required, MaxLength(1000)]
    public string ReflectionPrompt { get; set; } = string.Empty;

    /// <summary>Optional concrete practice for the day ("today, before a meal, take three breaths…").</summary>
    [MaxLength(500)]
    public string? Practice { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
