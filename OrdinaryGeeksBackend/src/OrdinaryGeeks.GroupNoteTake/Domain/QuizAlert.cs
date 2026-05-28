namespace OrdinaryGeeks.GroupNoteTake.Domain;

/// <summary>
/// "Heads up - surprise quiz tomorrow" style ping posted by a member. Surfaces
/// to the whole group in a dedicated feed and (in prod) fans out as a push
/// notification to every group member's registered devices.
/// </summary>
public class QuizAlert
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    public string AuthorId { get; set; } = string.Empty;
    public string AuthorDisplayName { get; set; } = string.Empty;

    /// <summary>e.g. "AP Chem" - shown as the headline label.</summary>
    public string ClassName { get; set; } = string.Empty;

    /// <summary>Free-text "covers chapters 4-6" detail.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>When the quiz is expected. Nullable - sometimes the author only knows "today" or "this week".</summary>
    public DateTime? ExpectedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
