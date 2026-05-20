using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using OrdinaryGeeks.PriceProof.Notifications;

namespace OrdinaryGeeks.PriceProof.Notifications;

/// <summary>
/// Service-account-based OAuth2 token provider for Google APIs. Builds a
/// signed JWT from the service account key, exchanges it for a 1-hour access
/// token, and caches the result.
/// </summary>
public class GoogleServiceAccountTokenProvider : IFcmTokenProvider
{
    private const string Scope = "https://www.googleapis.com/auth/firebase.messaging";
    private const string TokenUrl = "https://oauth2.googleapis.com/token";

    private readonly FcmSettings _settings;
    private readonly IHttpClientFactory _httpFactory;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _cachedToken;
    private DateTime _cachedTokenExpires = DateTime.MinValue;

    public GoogleServiceAccountTokenProvider(FcmSettings settings, IHttpClientFactory httpFactory)
    {
        _settings = settings;
        _httpFactory = httpFactory;
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (_cachedToken != null && DateTime.UtcNow < _cachedTokenExpires.AddMinutes(-1))
                return _cachedToken;

            var key = LoadKey();
            var jwt = BuildSignedAssertion(key);
            var client = _httpFactory.CreateClient();
            var form = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type", "urn:ietf:params:oauth:grant-type:jwt-bearer"),
                new KeyValuePair<string, string>("assertion", jwt)
            });
            var res = await client.PostAsync(TokenUrl, form, ct);
            res.EnsureSuccessStatusCode();
            var json = await res.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct)
                       ?? throw new InvalidOperationException("FCM token response was null.");
            _cachedToken = json.access_token!;
            _cachedTokenExpires = DateTime.UtcNow.AddSeconds(json.expires_in);
            return _cachedToken;
        }
        finally { _lock.Release(); }
    }

    private ServiceAccountKey LoadKey()
    {
        using var stream = File.OpenRead(_settings.ServiceAccountKeyPath);
        return JsonSerializer.Deserialize<ServiceAccountKey>(stream)
               ?? throw new InvalidOperationException("Failed to load FCM service account key.");
    }

    private static string BuildSignedAssertion(ServiceAccountKey key)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var claims = new Dictionary<string, object>
        {
            ["iss"] = key.client_email!,
            ["scope"] = Scope,
            ["aud"] = TokenUrl,
            ["iat"] = now,
            ["exp"] = now + 3600
        };

        var rsa = RSA.Create();
        rsa.ImportFromPem(key.private_key);
        var signingCreds = new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256);

        var handler = new JwtSecurityTokenHandler();
        var descriptor = new SecurityTokenDescriptor
        {
            Claims = claims,
            SigningCredentials = signingCreds
        };
        return handler.CreateEncodedJwt(descriptor);
    }

    private record ServiceAccountKey(
        string? client_email,
        string private_key,
        string? token_uri);

    private record TokenResponse(string? access_token, int expires_in, string? token_type);
}
