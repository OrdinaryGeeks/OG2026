using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One of the four faith traditions the Steeple introduces:
/// Christianity, Islam, Hinduism, Buddhism. Each tradition is a
/// category that owns one or more curated <see cref="SteepleTrack"/>
/// curricula. Content is sourced from public-domain primary texts;
/// editorial framing is kept minimal and points the user to consult a
/// teacher within the tradition for deeper study.
/// </summary>
public class SteepleTradition
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Stable slug used in URLs (christianity | islam | hinduism | buddhism).</summary>
    [Required, MaxLength(40)]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    /// <summary>One-paragraph summary of the tradition's place in human history.</summary>
    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Hex color used to tint the tradition's section UI.</summary>
    [MaxLength(16)]
    public string Color { get; set; } = "#5C6BC0";

    /// <summary>
    /// Honest disclosure shown above every track: "this is a brief
    /// introduction, not a substitute for study with a teacher in this
    /// tradition." Stored on the tradition so the wording is editable
    /// without an app release.
    /// </summary>
    [Required, MaxLength(1000)]
    public string TeacherNote { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsPublished { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<SteepleTrack> Tracks { get; set; } = new List<SteepleTrack>();
}
