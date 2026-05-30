namespace OrdinaryGeeks.Goals.Domain;

/// <summary>
/// A goal a user is working toward. Personal by default; when
/// <see cref="IsGroup"/> is true it gains an <see cref="InviteCode"/> and can
/// have other participants joined via that code or invited directly.
/// </summary>
public class Goal
{
    public Guid Id { get; set; }
    public string OwnerId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";

    // "active" | "completed" | "archived"
    public string Status { get; set; } = "active";

    public bool IsGroup { get; set; }

    // "private" — only participants ever see it (and its posts).
    // "friends" — the owner's accepted friends also see its posts in the feed.
    public string Visibility { get; set; } = "friends";

    // Only set for group goals; the lookup key a friend uses to join.
    public string? InviteCode { get; set; }

    public DateTime? TargetDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
