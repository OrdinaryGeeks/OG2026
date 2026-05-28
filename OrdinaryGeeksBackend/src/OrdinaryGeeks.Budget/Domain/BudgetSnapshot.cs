namespace OrdinaryGeeks.Budget.Domain;

/// <summary>
/// Stores the user's full Budget app state as a doubly-encrypted blob:
///   - Inner layer: client-side AES-GCM (key derived from user's password via PBKDF2).
///     Server NEVER has the key for this layer. Even a full DB dump + server key
///     cannot decrypt it without the user's password.
///   - Outer layer: server-side AES-GCM (with <see cref="Services.BudgetServerEncryption"/>) for
///     at-rest defense in depth. Server adds/removes this layer on save/load.
///
/// One row per user. The shared <c>ApplicationUser.Id</c> (an Identity string)
/// is the primary key.
/// </summary>
public class BudgetSnapshot
{
    /// <summary>Shared platform user id (ApplicationUser.Id). One snapshot per user.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Outer ciphertext (server-encrypted wrapper around the client-encrypted payload).</summary>
    public byte[] EncryptedBlob { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Schema version of the inner payload. Used so the client can run migrations
    /// when it pulls down older data.
    /// </summary>
    public int SchemaVersion { get; set; } = 1;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Monotonically increasing on each successful Save; used for optimistic concurrency.</summary>
    public int Revision { get; set; } = 0;
}
