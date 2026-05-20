using System.ComponentModel.DataAnnotations;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Dtos;

// ── Browse / play ─────────────────────────────────────────────────────────

public record CrosswordPuzzleSummaryDto(
    Guid Id,
    string Name,
    string Description,
    string Category,
    int Difficulty,
    int GridSize,
    int EntryCount,
    DateTime CreatedAt,
    bool Completed,
    int? BestDurationMs)
{
    public static CrosswordPuzzleSummaryDto From(
        CrosswordPuzzle p, int entryCount, CrosswordCompletion? completion) =>
        new(p.Id, p.Name, p.Description, p.Category, p.Difficulty, p.GridSize,
            entryCount, p.CreatedAt,
            completion != null,
            completion?.BestDurationMs);
}

public record CrosswordClueDto(
    int Number,
    string Direction,
    string Clue,
    int Length,
    int StartRow,
    int StartCol);

public record CrosswordCellDto(
    int Row,
    int Col,
    /// <summary>Number printed in the cell's top-left corner, or null if none.</summary>
    int? Number);

public record CrosswordPlayDto(
    Guid Id,
    string Name,
    int GridSize,
    /// <summary>List of (row,col,number) for every letter cell. Cells not in this list are blocked.</summary>
    IList<CrosswordCellDto> Cells,
    IList<CrosswordClueDto> Clues);

public class CompleteCrosswordRequest
{
    /// <summary>
    /// Player's grid as a 2D char array. Empty cells should be the empty
    /// string or '.'. Server compares against the stored entries to
    /// determine completion.
    /// </summary>
    public IList<IList<string>> Cells { get; set; } = new List<IList<string>>();

    public int? DurationMs { get; set; }
}

public record CrosswordCompletionResultDto(
    bool Solved,
    int CorrectCells,
    int TotalCells,
    int? BestDurationMs,
    int HintsUsed,
    int PenaltyMs);

public class RequestHintRequest
{
    public int Row { get; set; }
    public int Col { get; set; }
}

public record HintResponseDto(
    int Row,
    int Col,
    string Letter,
    int HintsUsed,
    int PenaltyMsPerHint);

public class RequestHintWordRequest
{
    public int Number { get; set; }
    /// <summary>"across" | "down".</summary>
    public string Direction { get; set; } = "across";
}

public record RevealedCellDto(int Row, int Col, string Letter);

public record HintWordResponseDto(
    /// <summary>All cells in the word — pre-filled + newly revealed.</summary>
    IList<RevealedCellDto> Cells,
    /// <summary>Cells that were empty before this call and got revealed (count == HintsUsed delta).</summary>
    int NewlyRevealedCount,
    int HintsUsed,
    int PenaltyMsPerHint);

public record CrosswordDraftDto(
    Guid PuzzleId,
    IList<IList<string>> Cells,
    int HintsUsed,
    /// <summary>List of "row,col" strings — every cell the player asked the server to reveal.</summary>
    IList<string> RevealedCells,
    DateTime UpdatedAt);

public class SaveDraftRequest
{
    /// <summary>2D string array, same shape as <see cref="CompleteCrosswordRequest.Cells"/>.</summary>
    public IList<IList<string>> Cells { get; set; } = new List<IList<string>>();
}

// ── Admin builder ─────────────────────────────────────────────────────────

public class GenerateCrosswordRequest
{
    /// <summary>
    /// One pair per line. Format: <c>WORD: clue</c> (also accepts comma,
    /// pipe, or tab as the separator). Words are uppercased and stripped
    /// of non-letter characters before placement.
    /// </summary>
    [Required, MaxLength(20000)]
    public string Source { get; set; } = string.Empty;

    /// <summary>8..25. Defaults to 15.</summary>
    public int GridSize { get; set; } = 15;
}

public record GenerateCrosswordResultDto(
    int GridSize,
    IList<PlacedWordDto> Placed,
    IList<string> Dropped);

public record PlacedWordDto(
    string Answer,
    string Clue,
    int StartRow,
    int StartCol,
    string Direction,
    int Number);

public class SaveCrosswordRequest
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(60)]
    public string Category { get; set; } = "general";

    public int Difficulty { get; set; } = 2;

    public int GridSize { get; set; } = 15;

    public bool IsPublished { get; set; }

    /// <summary>The placed words, exactly as returned from the generator.</summary>
    [Required]
    public IList<PlacedWordDto> Entries { get; set; } = new List<PlacedWordDto>();
}
