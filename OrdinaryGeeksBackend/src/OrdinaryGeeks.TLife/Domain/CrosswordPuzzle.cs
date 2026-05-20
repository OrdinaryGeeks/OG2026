using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// An admin-authored crossword. Built via the Crossword Builder: the
/// admin uploads word/clue pairs, the server's
/// <c>CrosswordGenerator</c> places them on a grid, and the resulting
/// layout is saved as <see cref="Entries"/>. The grid itself isn't
/// stored — it's derived from the entries at read time.
/// </summary>
public class CrosswordPuzzle
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Free-form tag for filtering ("fitness", "scripture", "mindfulness", …).</summary>
    [MaxLength(60)]
    public string Category { get; set; } = "general";

    /// <summary>1 (easy) to 5 (hard). Admin-chosen, displayed to players.</summary>
    public int Difficulty { get; set; } = 2;

    public int GridSize { get; set; } = 15;

    [Required, MaxLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;

    public bool IsPublished { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CrosswordEntry> Entries { get; set; } = new List<CrosswordEntry>();
}
