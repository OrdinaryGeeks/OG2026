using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One word placed on a crossword grid. The set of entries fully
/// describes the puzzle: starting cell (Row/Col), direction
/// ('across'|'down'), the answer (uppercase, no spaces), the player-
/// facing clue, and the small number printed in the corner of the
/// starting cell (standard crossword numbering — 1, 2, 3, … across
/// the grid, left-to-right top-to-bottom).
/// </summary>
public class CrosswordEntry
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PuzzleId { get; set; }
    public CrosswordPuzzle? Puzzle { get; set; }

    /// <summary>UPPERCASE, no spaces or punctuation.</summary>
    [Required, MaxLength(60)]
    public string Answer { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Clue { get; set; } = string.Empty;

    public int StartRow { get; set; }
    public int StartCol { get; set; }

    /// <summary>"across" | "down".</summary>
    [Required, MaxLength(10)]
    public string Direction { get; set; } = "across";

    /// <summary>The number printed in the start cell. Same number is shared by an across and a down entry that start at the same cell.</summary>
    public int Number { get; set; }
}
