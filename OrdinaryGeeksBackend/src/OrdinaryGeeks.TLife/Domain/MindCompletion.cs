using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One row per finished puzzle / brain-teaser. Powers streaks, history,
/// and "play again" suggestions. Word-search and word-scramble
/// completions store the originating <see cref="MindWordList"/> in
/// <see cref="SourceId"/>; brain-teaser completions store the
/// <see cref="MindBrainTeaser"/> id.
/// </summary>
public class MindCompletion
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>"word-search" | "word-scramble" | "brain-teaser".</summary>
    [Required, MaxLength(20)]
    public string GameType { get; set; } = string.Empty;

    public Guid SourceId { get; set; }

    /// <summary>Milliseconds from puzzle generation to completion. Optional.</summary>
    public int? DurationMs { get; set; }

    /// <summary>
    /// For brain-teasers: did the user reveal the answer before solving?
    /// For word puzzles: did the user use a hint (currently unused but
    /// reserved so the schema doesn't need a migration when we add one).
    /// </summary>
    public bool RevealedAnswer { get; set; }

    /// <summary>For brain-teasers: did the user mark "got it" or not?</summary>
    public bool GotIt { get; set; } = true;

    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}
