using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One curriculum inside a tradition — typically 7, 14, or 30 days of
/// daily readings. Users enroll in a track; lessons within unlock by
/// day from the enrollment's start date.
/// </summary>
public class SteepleTrack
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TraditionId { get; set; }
    public SteepleTradition? Tradition { get; set; }

    /// <summary>Stable slug, unique within a tradition.</summary>
    [Required, MaxLength(80)]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>"beginner" | "intermediate" | "advanced".</summary>
    [Required, MaxLength(20)]
    public string Level { get; set; } = "beginner";

    public int DurationDays { get; set; }

    /// <summary>
    /// Attribution for the source texts used in this track
    /// (translator, publication date, license). Public-domain seed
    /// tracks include the bibliographic source here.
    /// </summary>
    [MaxLength(500)]
    public string SourceAttribution { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsPublished { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<SteepleLesson> Lessons { get; set; } = new List<SteepleLesson>();
}
