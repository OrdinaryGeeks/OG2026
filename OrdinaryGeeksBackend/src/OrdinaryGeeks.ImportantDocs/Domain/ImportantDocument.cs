namespace OrdinaryGeeks.ImportantDocs.Domain;

/// <summary>
/// A single uploaded artifact (receipt, contract, scan, etc.) belonging to
/// one user. The plaintext bytes never sit on disk — they're encrypted with
/// a per-document AES-GCM data-encryption key (DEK) before being shipped to
/// R2. The DEK itself is wrapped with either the user's per-document
/// password (PBKDF2 derived) or the server master key when no password
/// is set, so the database row carries everything needed to unwrap it
/// later given the right password (or, for unprotected docs, the master key).
///
/// "Business defense" / context is stored as freeform text — what the user
/// types when uploading: "client lunch with Acme", "NDA signed 2026-03",
/// etc. We don't structure it because v1 favours capture speed over filtering.
/// </summary>
public class ImportantDocument
{
    public long ImportantDocumentId { get; set; }

    /// <summary>ASP.NET Identity user GUID who owns this document.</summary>
    public string UserId { get; set; } = "";

    /// <summary>R2 object key holding the AES-GCM ciphertext.</summary>
    public string ObjectKey { get; set; } = "";

    /// <summary>Original file content type (e.g. image/jpeg, application/pdf).</summary>
    public string ContentType { get; set; } = "";

    /// <summary>Original (plaintext) file name as supplied by the client. Optional.</summary>
    public string? FileName { get; set; }

    /// <summary>Original plaintext size in bytes — used for UI hints; not authoritative.</summary>
    public long SizeBytes { get; set; }

    /// <summary>User-supplied description / business reason / context. Required.</summary>
    public string Description { get; set; } = "";

    /// <summary>True when the DEK is wrapped by a user-supplied password
    /// (per-doc password). False when wrapped by the server master key.</summary>
    public bool HasPassword { get; set; }

    /// <summary>PBKDF2 salt used to derive the KEK from the password. 16 bytes.
    /// Null when <see cref="HasPassword"/> is false — the master key path
    /// uses a fixed key, no salt needed.</summary>
    public byte[]? KdfSalt { get; set; }

    /// <summary>PBKDF2 iteration count used at wrap time. Stored so future
    /// migrations can lift the cost without breaking older docs.</summary>
    public int KdfIterations { get; set; }

    /// <summary>The AES-GCM-wrapped DEK. Includes the GCM auth tag.</summary>
    public byte[] WrappedDek { get; set; } = Array.Empty<byte>();

    /// <summary>12-byte nonce used to wrap the DEK. Unique per document.</summary>
    public byte[] WrapNonce { get; set; } = Array.Empty<byte>();

    /// <summary>12-byte nonce used to encrypt the document bytes. Unique per document.</summary>
    public byte[] ContentNonce { get; set; } = Array.Empty<byte>();

    /// <summary>PBKDF2(password, KdfSalt) projected into a verifier so the API can
    /// reject wrong passwords without doing the (expensive) DEK unwrap. Null
    /// when <see cref="HasPassword"/> is false.</summary>
    public byte[]? PasswordVerifier { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
