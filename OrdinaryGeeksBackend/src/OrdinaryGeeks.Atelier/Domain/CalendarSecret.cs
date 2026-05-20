namespace OrdinaryGeeks.Atelier.Domain;

/// <summary>
/// Per-user opaque token that authorizes anonymous reads of a calendar feed
/// URL — the kind of URL you paste into Apple/Google/Outlook Calendar.
///
/// <para>
/// We store the SHA-256 <em>hash</em> of the token, never the cleartext.
/// The cleartext is returned exactly once at mint time; if the user loses
/// it they rotate (which revokes the prior row). A DB leak therefore
/// doesn't expose subscribable URLs.
/// </para>
///
/// <para>
/// At most one active row per user — rotation revokes the prior. A second
/// row exists only briefly during rotation if we choose to keep history;
/// for now we hard-delete on revoke.
/// </para>
/// </summary>
public class CalendarSecret
{
    public Guid Id { get; set; }

    /// <summary>Identity user-id (AspNetUsers.Id string).</summary>
    public string UserId { get; set; } = "";

    /// <summary>
    /// SHA-256 hash of the cleartext token, lowercase hex (64 chars).
    /// Index target for the public feed-by-secret lookup.
    /// </summary>
    public string TokenHash { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When set, this row is logically revoked and feed-by-secret lookups
    /// must reject it. The default rotate flow hard-deletes rather than
    /// stamping this — kept here for a future "audit my old feed urls" view.
    /// </summary>
    public DateTime? RevokedAt { get; set; }
}
