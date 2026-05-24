namespace OrdinaryGeeks.Shared.Media;

/// <summary>
/// S3/R2-style object storage. One bucket, app-prefixed keys.
/// Implementations should be thread-safe — registered as singletons.
/// </summary>
public interface IObjectStorage
{
    /// <summary>
    /// Issue a short-lived presigned URL the client can PUT bytes to directly.
    /// The returned <see cref="PresignedUpload.Key"/> is the canonical object key
    /// the caller should persist and reference later.
    /// </summary>
    PresignedUpload CreateUploadUrl(string appPrefix, string userId, string contentType, string? extension = null, TimeSpan? lifetime = null);

    /// <summary>
    /// Issue a short-lived presigned GET URL for a private object.
    /// </summary>
    string CreateDownloadUrl(string key, TimeSpan? lifetime = null);

    /// <summary>
    /// Build the public (unsigned) URL for an object. Only valid when the
    /// bucket — or the specific object — is publicly readable.
    /// </summary>
    string PublicUrl(string key);

    Task DeleteAsync(string key, CancellationToken ct = default);

    /// <summary>
    /// Best-effort HEAD to confirm a client actually uploaded after we
    /// handed out a presigned URL. Returns null if the object is missing.
    /// </summary>
    Task<ObjectMetadata?> HeadAsync(string key, CancellationToken ct = default);

    /// <summary>Server-mediated upload. Use when the bytes have to pass
    /// through the API (e.g. for encryption-at-rest with a server-held
    /// key) and presigned PUT isn't appropriate.</summary>
    Task PutBytesAsync(string key, byte[] bytes, string contentType, CancellationToken ct = default);

    /// <summary>Server-mediated download. Pulls the whole object into memory —
    /// caller is responsible for size bounding.</summary>
    Task<byte[]> GetBytesAsync(string key, CancellationToken ct = default);
}

public sealed record PresignedUpload(string Key, string Url, string Method, DateTimeOffset ExpiresAt);

public sealed record ObjectMetadata(long SizeBytes, string? ContentType, DateTimeOffset? LastModified);
