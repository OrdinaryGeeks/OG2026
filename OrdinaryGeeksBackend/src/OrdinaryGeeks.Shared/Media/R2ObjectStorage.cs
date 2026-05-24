using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace OrdinaryGeeks.Shared.Media;

public sealed class R2Options
{
    /// <summary>Cloudflare account ID — used to build the S3 endpoint.</summary>
    public string AccountId { get; set; } = "";
    public string AccessKeyId { get; set; } = "";
    public string SecretAccessKey { get; set; } = "";
    public string Bucket { get; set; } = "";

    /// <summary>Base URL that serves objects publicly. r2.dev URL or custom domain.
    /// Trailing slash is normalized away. Leave blank to disable public URL building.</summary>
    public string PublicBaseUrl { get; set; } = "";

    public int DefaultPresignSeconds { get; set; } = 300;   // 5 min for PUT
    public int DefaultDownloadSeconds { get; set; } = 900;  // 15 min for GET
}

/// <summary>
/// Cloudflare R2 implementation of <see cref="IObjectStorage"/>.
/// R2 speaks the S3 API, so we drive it with the AWS SDK pointed at the
/// account-scoped endpoint (https://&lt;accountId&gt;.r2.cloudflarestorage.com).
/// </summary>
public sealed class R2ObjectStorage : IObjectStorage
{
    private readonly R2Options _opt;
    private readonly IAmazonS3 _s3;

    public R2ObjectStorage(R2Options opt)
    {
        _opt = opt;
        var creds = new BasicAWSCredentials(opt.AccessKeyId, opt.SecretAccessKey);
        // NB: AWSSDK's RegionEndpoint and ServiceURL setters clear each other
        // as a side effect — setting RegionEndpoint (even to null) nulls out
        // ServiceURL. So we must NOT touch RegionEndpoint here.
        var cfg = new AmazonS3Config
        {
            ServiceURL = $"https://{opt.AccountId}.r2.cloudflarestorage.com",
            // R2 is a single region; the SDK needs *some* region set so its
            // SigV4 signer doesn't throw. "auto" is the documented value.
            AuthenticationRegion = "auto",
            ForcePathStyle = true,
        };
        _s3 = new AmazonS3Client(creds, cfg);
    }

    public PresignedUpload CreateUploadUrl(string appPrefix, string userId, string contentType, string? extension = null, TimeSpan? lifetime = null)
    {
        if (string.IsNullOrWhiteSpace(appPrefix)) throw new ArgumentException("appPrefix required", nameof(appPrefix));
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("userId required", nameof(userId));

        var ext = NormalizeExtension(extension, contentType);
        var key = $"{appPrefix.Trim('/')}/{SafeUserId(userId)}/{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}{ext}";

        var ttl = lifetime ?? TimeSpan.FromSeconds(_opt.DefaultPresignSeconds);
        var expires = DateTime.UtcNow.Add(ttl);
        var req = new GetPreSignedUrlRequest
        {
            BucketName = _opt.Bucket,
            Key = key,
            Verb = HttpVerb.PUT,
            Expires = expires,
            ContentType = contentType
        };
        var url = _s3.GetPreSignedURL(req);
        return new PresignedUpload(key, url, "PUT", new DateTimeOffset(expires, TimeSpan.Zero));
    }

    public string CreateDownloadUrl(string key, TimeSpan? lifetime = null)
    {
        var ttl = lifetime ?? TimeSpan.FromSeconds(_opt.DefaultDownloadSeconds);
        var req = new GetPreSignedUrlRequest
        {
            BucketName = _opt.Bucket,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.Add(ttl)
        };
        return _s3.GetPreSignedURL(req);
    }

    public string PublicUrl(string key)
    {
        if (string.IsNullOrWhiteSpace(_opt.PublicBaseUrl))
            throw new InvalidOperationException("R2:PublicBaseUrl not configured — bucket is not publicly served.");
        return $"{_opt.PublicBaseUrl.TrimEnd('/')}/{key}";
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        await _s3.DeleteObjectAsync(new DeleteObjectRequest { BucketName = _opt.Bucket, Key = key }, ct);
    }

    public async Task PutBytesAsync(string key, byte[] bytes, string contentType, CancellationToken ct = default)
    {
        using var ms = new MemoryStream(bytes);
        await _s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _opt.Bucket,
            Key = key,
            ContentType = contentType,
            InputStream = ms,
            AutoCloseStream = false,
            DisablePayloadSigning = true,
        }, ct);
    }

    public async Task<byte[]> GetBytesAsync(string key, CancellationToken ct = default)
    {
        using var resp = await _s3.GetObjectAsync(new GetObjectRequest
        {
            BucketName = _opt.Bucket,
            Key = key,
        }, ct);
        using var ms = new MemoryStream();
        await resp.ResponseStream.CopyToAsync(ms, ct);
        return ms.ToArray();
    }

    public async Task<ObjectMetadata?> HeadAsync(string key, CancellationToken ct = default)
    {
        try
        {
            var r = await _s3.GetObjectMetadataAsync(new GetObjectMetadataRequest { BucketName = _opt.Bucket, Key = key }, ct);
            return new ObjectMetadata(r.ContentLength, r.Headers.ContentType, r.LastModified);
        }
        catch (AmazonS3Exception e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private static string SafeUserId(string raw)
    {
        // ASP.NET Identity user IDs are GUIDs by default — safe characters.
        // Defensive: strip path separators so a hostile claim can't pivot prefix.
        var clean = new string(raw.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        return string.IsNullOrEmpty(clean) ? "unknown" : clean;
    }

    private static string NormalizeExtension(string? explicitExt, string contentType)
    {
        if (!string.IsNullOrWhiteSpace(explicitExt))
            return explicitExt.StartsWith('.') ? explicitExt : "." + explicitExt;
        return contentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png"  => ".png",
            "image/webp" => ".webp",
            "image/gif"  => ".gif",
            "image/heic" => ".heic",
            _ => ".bin"
        };
    }
}
