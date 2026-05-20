namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// Append-only audit record for sensitive admin actions: promote, demote.
///
/// <para>
/// Display names are snapshotted at the time of the action so the audit
/// trail remains readable after the actor or target is renamed or deleted.
/// Foreign keys reference <see cref="PlayerProfile"/> for IDE navigability
/// but do not cascade — we want the audit history to survive even if the
/// referenced profile is hard-deleted (which would only happen via a manual
/// DBA intervention; soft delete preserves the row).
/// </para>
///
/// <para>
/// Indexed on <see cref="At"/> descending for the recent-history list view,
/// and on <see cref="TargetId"/> for "show me everything that happened to
/// this player" queries.
/// </para>
/// </summary>
public class AdminAction
{
    public Guid Id { get; set; }

    /// <summary>The admin who performed the action.</summary>
    public Guid ActorId { get; set; }
    public PlayerProfile? Actor { get; set; }

    /// <summary>Snapshot of the actor's display name at action time.</summary>
    public required string ActorDisplayName { get; set; }

    /// <summary>The player the action was performed on.</summary>
    public Guid TargetId { get; set; }
    public PlayerProfile? Target { get; set; }

    /// <summary>Snapshot of the target's display name at action time.</summary>
    public required string TargetDisplayName { get; set; }

    /// <summary>
    /// One of: <c>"promoted"</c>, <c>"demoted"</c>. Stored as a string rather
    /// than an enum so future actions (e.g. <c>"reset-password"</c>,
    /// <c>"banned"</c>) can be added without a migration.
    /// </summary>
    public required string Action { get; set; }

    public DateTime At { get; set; }

    /// <summary>
    /// Free-text reason supplied by the admin, if any. Optional; UIs may or
    /// may not collect this. Capped at 1024 chars to keep audit rows small.
    /// </summary>
    public string? Reason { get; set; }
}
