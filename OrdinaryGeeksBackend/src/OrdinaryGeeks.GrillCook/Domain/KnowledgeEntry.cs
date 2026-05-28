namespace OrdinaryGeeks.GrillCook.Domain;

/// <summary>
/// A single "how to cook this" card. Stored once per (food, cut, method, source).
/// 
/// Source semantics:
///   System  — shipped with the app via seed data. UserId is null. Visible to all users.
///   User    — created by a specific user. UserId is required. Visible only to that user
///             until/unless we add sharing.
/// 
/// A user may "override" a system card by creating their own with the same
/// (food, cut, method) — the front-end prefers user cards when both exist.
/// </summary>
public class KnowledgeEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Null for system seed entries; the owning user for user-authored entries.</summary>
    public string? UserId { get; set; }

    public KnowledgeSource Source { get; set; } = KnowledgeSource.User;

    /// <summary>e.g. "Chicken", "Salmon", "Asparagus". Free text but normalized lowercase for search.</summary>
    public string Food { get; set; } = string.Empty;

    /// <summary>e.g. "Breast, boneless", "1.5\" steak", "Whole filet". Optional.</summary>
    public string? Cut { get; set; }

    public CookingMethod Method { get; set; }

    /// <summary>Cooking surface / ambient temperature in Fahrenheit. Optional for sous-vide etc.</summary>
    public int? TempF { get; set; }

    /// <summary>
    /// Cooking time in minutes. For "per inch of thickness" or "per pound" guidance
    /// this is the canonical value at <see cref="TimeUnit"/>; the caller scales.
    /// </summary>
    public int? TimeMinutes { get; set; }

    /// <summary>Free-text qualifier on TimeMinutes — e.g. "per inch", "per pound", "total".</summary>
    public string? TimeUnit { get; set; }

    /// <summary>Target internal food temperature in Fahrenheit (e.g. 165 for chicken).</summary>
    public int? InternalTargetF { get; set; }

    /// <summary>Free-text notes, tips, doneness cues, etc.</summary>
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Optimistic-concurrency rowversion. SQL Server fills this automatically.</summary>
    public byte[]? RowVersion { get; set; }
}

public enum KnowledgeSource
{
    System = 0,
    User   = 1,
}
