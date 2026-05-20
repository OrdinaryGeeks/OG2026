namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// A long-lived token that lets a client mint fresh access tokens without
/// re-prompting for credentials. Stored ONLY as a SHA-256 hash so a DB leak
/// can't be replayed against the issuer.
///
/// <para>
/// Lifecycle:
///   1. Login mints (access, refresh). Refresh row created with TokenHash + IssuedAt + ExpiresAt.
///   2. Client uses refresh at /auth/refresh to mint a new pair. The old row is
///      rotated: its <see cref="ReplacedByHash"/> points at the new row's hash and
///      <see cref="RevokedAt"/> is set.
///   3. Logout sets <see cref="RevokedAt"/> on the active refresh.
///   4. Reuse of a revoked token (i.e. an attacker stole it before the legit
///      client rotated) is detected on the refresh endpoint — see comments there.
/// </para>
///
/// <para>
/// Indexed on TokenHash for the lookup in /auth/refresh, and on PlayerId so
/// a player's tokens can be enumerated for revocation-on-password-change later.
/// </para>
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; }

    /// <summary>
    /// SHA-256 of the raw refresh token, hex-lowercase. Indexed.
    /// We never persist the plaintext.
    /// </summary>
    public required string TokenHash { get; set; }

    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }

    public DateTime IssuedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    /// <summary>Set when the token is rotated or explicitly revoked. Null = still active.</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// When this token was rotated, the hash of the row that replaced it.
    /// Used to detect refresh-token reuse: if a request arrives bearing a
    /// token that's already revoked-by-rotation, we know the chain leaked
    /// and revoke every descendant.
    /// </summary>
    public string? ReplacedByHash { get; set; }
}
