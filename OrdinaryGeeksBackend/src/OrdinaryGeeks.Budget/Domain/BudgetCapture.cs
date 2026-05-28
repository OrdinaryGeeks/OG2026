namespace OrdinaryGeeks.Budget.Domain;

/// <summary>
/// A queued, client-encrypted snapshot uploaded from a mobile app
/// (see the architecture doc, §3 "Phone → Web sync"). The mobile app captures
/// state changes on disk as <c>&lt;id&gt;.json + &lt;id&gt;.json.tmp</c> files
/// and drains them oldest-first via <c>UploadButton</c>.
///
/// Each capture is the *entire* encrypted snapshot at the moment of capture
/// — last write wins. The web client periodically (or on demand) applies the
/// newest unapplied capture to its <see cref="BudgetSnapshot"/> by promoting
/// the capture's <see cref="EncryptedBlob"/> into the snapshot row.
///
/// Because the blob is client-encrypted with a password-derived key, the server
/// can't merge captures intelligently. The queue exists so that captures from a
/// flaky network connection don't get lost; ordering is by <see cref="CapturedAt"/>.
/// </summary>
public class BudgetCapture
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Shared platform user id (ApplicationUser.Id).</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Outer ciphertext (server-encrypted wrapper around client-encrypted payload).</summary>
    public byte[] EncryptedBlob { get; set; } = Array.Empty<byte>();

    public int SchemaVersion { get; set; } = 1;

    /// <summary>When the mobile app captured this snapshot (client clock, used for ordering).</summary>
    public DateTime CapturedAt { get; set; }

    /// <summary>When the server received the capture.</summary>
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Origin device hint, used for diagnostics. e.g. "ios-app", "android-app".</summary>
    public string? Source { get; set; }

    /// <summary>True once the capture has been promoted into the user's <see cref="BudgetSnapshot"/>.</summary>
    public bool Applied { get; set; } = false;

    public DateTime? AppliedAt { get; set; }
}
