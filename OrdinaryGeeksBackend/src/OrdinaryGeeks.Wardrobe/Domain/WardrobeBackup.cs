namespace OrdinaryGeeks.Wardrobe.Domain;

/// <summary>
/// A user's whole-wardrobe blob: clothing items, saved outfits, tags, and
/// custom clothing types serialised as JSON. One row per user — the phone
/// PUTs the full blob, the web GETs the latest one and hydrates its
/// in-memory store from it.
///
/// Stored as a single JSON column rather than typed tables because the
/// wardrobe web app already loads everything into memory (Zustand), and a
/// blob lets us evolve the mobile model without migrating the server. We
/// can split into structured tables later if we need server-side queries.
/// </summary>
public class WardrobeBackup
{
    public long WardrobeBackupId { get; set; }
    public string UserId { get; set; } = null!;

    /// <summary>The full backup JSON the phone uploaded. Schema is owned
    /// by the Flutter [WardrobeBackupService] and the web wardrobe store.</summary>
    public string Json { get; set; } = "{}";

    /// <summary>What the phone reports as its export schema version. Lets
    /// the web detect older blobs and tolerate missing fields.</summary>
    public int Version { get; set; } = 1;

    public DateTime UpdatedAt { get; set; }
}
