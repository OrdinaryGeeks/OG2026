namespace OrdinaryGeeks.GrillCook.Domain;

/// <summary>
/// One cooking session. May be live (StartedAt set, EndedAt null) or completed.
/// 
/// Targets are user-chosen intent up front. "Actual" fields are measurements
/// taken during/after the cook. A nullable Actual* field means the user never
/// recorded that measurement (totally fine — these are aids, not requirements).
/// </summary>
public class CookSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    /// <summary>Optional link back to the knowledge card the user started from.</summary>
    public Guid? KnowledgeEntryId { get; set; }

    public string Food { get; set; } = string.Empty;
    public string? Cut { get; set; }
    public CookingMethod Method { get; set; }

    /// <summary>Snapshot of the knowledge-card target so historical sessions stay meaningful even if the card later changes.</summary>
    public int? TargetTimeMinutes { get; set; }
    public int? TargetTempF { get; set; }
    public int? TargetInternalF { get; set; }

    public int? ActualTimeMinutes { get; set; }
    public int? ActualTempF { get; set; }
    public int? ActualInternalF { get; set; }

    public string? Notes { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Null while the session is live. Set when the user marks it done.</summary>
    public DateTime? EndedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public byte[]? RowVersion { get; set; }
}
