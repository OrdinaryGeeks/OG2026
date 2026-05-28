namespace OrdinaryGeeks.Shared.Identity;

/// <summary>
/// Contract each section implements so a platform admin's "delete user"
/// action can reach into the section's own DbContext / object storage and
/// remove that user's data. The admin controller resolves every registered
/// <see cref="IUserDataPurger"/> and runs them in turn before deleting the
/// Identity row.
///
/// <para>Implementers are responsible for:</para>
/// <list type="bullet">
///   <item>Deleting every row keyed on the user across the section's
///   schema (foreign keys like <c>UserId</c>, <c>OwnerId</c>,
///   <c>ClientId</c>, <c>AuthorId</c>, etc.).</item>
///   <item>Deleting any associated object-storage blobs (R2 photos,
///   encrypted documents) — best-effort; track failures in
///   <see cref="UserDataPurgeReport.Warnings"/> but don't throw.</item>
///   <item>Being idempotent: a second call for the same user should be a
///   no-op that returns zero counts.</item>
///   <item>Surviving an unknown user id — return zeros, no error.</item>
/// </list>
///
/// <para>Implementers MUST NOT throw on individual row failures —
/// surface them as warnings instead. The platform admin needs the
/// remaining cleanup to proceed so a single section's stale row doesn't
/// block deleting the whole user.</para>
/// </summary>
public interface IUserDataPurger
{
    /// <summary>Human-readable section name, e.g. "TLife", "Wardrobe".
    /// Surfaces in the admin response so the operator sees per-section
    /// counts.</summary>
    string SectionName { get; }

    Task<UserDataPurgeReport> PurgeAsync(string userId, CancellationToken ct);
}

public class UserDataPurgeReport
{
    public string SectionName { get; init; } = string.Empty;

    /// <summary>Total DB rows the purger deleted across every table.</summary>
    public int RowsDeleted { get; set; }

    /// <summary>R2/object-storage objects the purger deleted (or attempted
    /// to delete — see <see cref="Warnings"/> for failures).</summary>
    public int ObjectsDeleted { get; set; }

    /// <summary>Per-table counts, for the admin audit log. Key is the
    /// table name, value is rows removed.</summary>
    public Dictionary<string, int> ByTable { get; } = new();

    /// <summary>Non-fatal issues — typically R2 delete failures. The DB
    /// row is still removed; the object becomes an orphan in R2 that a
    /// future sweep job can reap.</summary>
    public List<string> Warnings { get; } = new();
}
