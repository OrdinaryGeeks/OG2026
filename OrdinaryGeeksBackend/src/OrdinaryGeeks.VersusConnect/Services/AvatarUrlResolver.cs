using OrdinaryGeeks.Shared.Media;

namespace OrdinaryGeeks.VersusConnect.Services;

/// <summary>
/// Resolves a stored R2 object key (avatar) into a URL the client can
/// fetch. Tries the unsigned public URL first; falls back to a signed
/// short-lived GET when no PublicBaseUrl is configured. Null in/null out.
///
/// <para>Centralised so every controller returns identical avatar URLs
/// (otherwise some endpoints would hand back public URLs and others
/// signed URLs, which complicates client caching).</para>
/// </summary>
public class AvatarUrlResolver
{
    private static readonly TimeSpan FallbackLifetime = TimeSpan.FromHours(6);

    private readonly IObjectStorage _storage;
    public AvatarUrlResolver(IObjectStorage storage) { _storage = storage; }

    public string? Resolve(string? objectKey)
    {
        if (string.IsNullOrWhiteSpace(objectKey)) return null;
        try
        {
            return _storage.PublicUrl(objectKey);
        }
        catch (InvalidOperationException)
        {
            return _storage.CreateDownloadUrl(objectKey, FallbackLifetime);
        }
    }
}
