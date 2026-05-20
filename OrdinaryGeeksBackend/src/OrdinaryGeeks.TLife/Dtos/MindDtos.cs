using System.ComponentModel.DataAnnotations;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Dtos;

public record MindWordListDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    string Category,
    int WordCount)
{
    public static MindWordListDto From(MindWordList l) =>
        new(l.Id, l.Slug, l.Name, l.Description, l.Category,
            l.Words.Split(',', StringSplitOptions.RemoveEmptyEntries).Length);
}

public record WordSearchPuzzleDto(
    Guid Id,
    Guid WordListId,
    string ListName,
    int Size,
    char[][] Grid,
    IList<string> Words);

public record WordScramblePuzzleDto(
    Guid Id,
    Guid WordListId,
    string ListName,
    IList<ScrambledWordDto> Words);

public record ScrambledWordDto(string Scrambled, int Length);

public record BrainTeaserSummaryDto(
    Guid Id,
    string Category,
    string Question,
    int Difficulty,
    bool HasHint)
{
    public static BrainTeaserSummaryDto From(MindBrainTeaser t) =>
        new(t.Id, t.Category, t.Question, t.Difficulty, !string.IsNullOrEmpty(t.Hint));
}

public record BrainTeaserDetailDto(
    Guid Id,
    string Category,
    string Question,
    int Difficulty,
    string? Hint,
    string? Answer)
{
    /// <summary>Hint and answer are only filled in when the client asked.</summary>
    public static BrainTeaserDetailDto From(MindBrainTeaser t, bool revealHint, bool revealAnswer) =>
        new(t.Id, t.Category, t.Question, t.Difficulty,
            revealHint ? t.Hint : null,
            revealAnswer ? t.Answer : null);
}

public class CompleteWordPuzzleRequest
{
    public int? DurationMs { get; set; }
}

public class ScrambleAnswerRequest
{
    /// <summary>Caller submits their guesses in the same order they got the scrambled words.</summary>
    public IList<string> Answers { get; set; } = new List<string>();
    public int? DurationMs { get; set; }
}

public record ScrambleResultDto(
    int Correct,
    int Total,
    IList<string> CorrectAnswers);

public class TeaserAttemptRequest
{
    public bool RevealedAnswer { get; set; }
    public bool GotIt { get; set; }
    public int? DurationMs { get; set; }
}

public record MindStatsDto(
    int WordSearchesCompleted,
    int WordScramblesCompleted,
    int BrainTeasersAttempted,
    int BrainTeasersGotIt,
    int CurrentStreakDays,
    DateTime? LastPlayedAt);
