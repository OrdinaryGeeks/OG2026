using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// A themed bundle of words — used to generate word-search and
/// word-scramble puzzles on demand. The same list can power both
/// modes; the server picks 6-10 words per puzzle depending on the
/// game type.
/// </summary>
public class MindWordList
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(80)]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>"fitness" | "mindfulness" | "nutrition" | "general" | …</summary>
    [MaxLength(40)]
    public string Category { get; set; } = "general";

    /// <summary>
    /// Comma-separated UPPERCASE words, no spaces. The seeder stores
    /// them this way so the generator can split on commas without
    /// further normalization.
    /// </summary>
    [Required, MaxLength(2000)]
    public string Words { get; set; } = string.Empty;

    public bool IsPublished { get; set; } = true;

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
