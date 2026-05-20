using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Per-(user, puzzle) snapshot of an in-progress crossword. The
/// player's client debounces saves while they type; the row is
/// deleted when the user solves the puzzle (or clears the grid).
/// At most one draft per pair, enforced by a unique index.
/// </summary>
public class CrosswordDraft
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public Guid PuzzleId { get; set; }

    /// <summary>
    /// JSON-serialised <c>string[][]</c> matching the puzzle's grid
    /// layout. Empty cells are empty strings. Letter cells hold a single
    /// uppercase character. Stored as JSON so the column shape doesn't
    /// have to know the grid size up front.
    /// </summary>
    [Required]
    public string CellsJson { get; set; } = "[]";

    /// <summary>
    /// Number of progressive-hint reveals the user has consumed on this
    /// puzzle. Each hint adds <c>HintPenaltySeconds</c> to the final
    /// recorded duration when the puzzle is solved. Lives on the draft
    /// so it survives across sessions and resets naturally when the
    /// draft is cleared or the puzzle is solved.
    /// </summary>
    public int HintsUsed { get; set; }

    /// <summary>
    /// JSON-serialised list of <c>"row,col"</c> strings — every cell the
    /// player has ever asked the server to reveal. Drives the
    /// distinctive styling that lets the player see at a glance which
    /// letters they paid for. Not used for scoring; <see cref="HintsUsed"/>
    /// alone drives the penalty.
    /// </summary>
    [Required]
    public string RevealedCellsJson { get; set; } = "[]";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
