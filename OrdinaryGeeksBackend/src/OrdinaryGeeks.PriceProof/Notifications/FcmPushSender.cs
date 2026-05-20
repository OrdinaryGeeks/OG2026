using System.Net.Http.Headers;
using Microsoft.Extensions.Hosting;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.PriceProof.Notifications;

namespace OrdinaryGeeks.PriceProof.Notifications;

public class FcmSettings
{
    public string ProjectId { get; set; } = null!;
    /// <summary>
    /// Path to the service account JSON file with Firebase Admin permissions.
    /// </summary>
    public string ServiceAccountKeyPath { get; set; } = null!;
}

/// <summary>
/// Firebase Cloud Messaging HTTP v1 sender. Sends one request per token (FCM v1
/// doesn't have a multicast endpoint anymore; the cost is parallel HTTP calls).
/// For thousands of recipients, swap in the Firebase Admin SDK or add batching.
/// </summary>
public class FcmPushSender : IPushSender
{
    private readonly FcmSettings _settings;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IFcmTokenProvider _tokenProvider;
    private readonly ILogger<FcmPushSender> _log;

    public FcmPushSender(
        FcmSettings settings,
        IHttpClientFactory httpFactory,
        IFcmTokenProvider tokenProvider,
        ILogger<FcmPushSender> log)
    {
        _settings = settings;
        _httpFactory = httpFactory;
        _tokenProvider = tokenProvider;
        _log = log;
    }

    public async Task<PushResult> SendAsync(IReadOnlyList<string> tokens, PushPayload payload, CancellationToken ct = default)
    {
        if (tokens.Count == 0) return new PushResult(0, 0, new());

        var accessToken = await _tokenProvider.GetAccessTokenAsync(ct);
        var endpoint = $"https://fcm.googleapis.com/v1/projects/{_settings.ProjectId}/messages:send";

        int delivered = 0, failed = 0;
        var invalid = new List<string>();

        // Parallel with a reasonable cap so we don't open hundreds of sockets
        var semaphore = new SemaphoreSlim(20);
        await Task.WhenAll(tokens.Select(async token =>
        {
            await semaphore.WaitAsync(ct);
            try
            {
                var body = BuildBody(token, payload);
                using var client = _httpFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                var res = await client.PostAsJsonAsync(endpoint, body, ct);

                if (res.IsSuccessStatusCode)
                {
                    Interlocked.Increment(ref delivered);
                }
                else
                {
                    Interlocked.Increment(ref failed);
                    var content = await res.Content.ReadAsStringAsync(ct);
                    // FCM returns 404 / "UNREGISTERED" / "INVALID_ARGUMENT" for dead tokens
                    if ((int)res.StatusCode == 404
                        || content.Contains("UNREGISTERED")
                        || content.Contains("registration-token-not-registered"))
                    {
                        lock (invalid) invalid.Add(token);
                    }
                    _log.LogWarning("FCM send failed: {Status} {Body}", res.StatusCode, content);
                }
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref failed);
                _log.LogError(ex, "FCM send threw");
            }
            finally
            {
                semaphore.Release();
            }
        }));

        return new PushResult(delivered, failed, invalid);
    }

    private static object BuildBody(string token, PushPayload payload)
    {
        var data = new Dictionary<string, string>();
        if (payload.Data != null) foreach (var kv in payload.Data) data[kv.Key] = kv.Value;
        if (!string.IsNullOrEmpty(payload.DeepLinkUrl)) data["deepLink"] = payload.DeepLinkUrl;

        return new
        {
            message = new
            {
                token,
                notification = new { title = payload.Title, body = payload.Body },
                data = data.Count > 0 ? data : null,
                android = new { priority = "high" },
                apns = new { headers = new Dictionary<string, string> { ["apns-priority"] = "10" } }
            }
        };
    }
}

/// <summary>
/// Obtains a short-lived OAuth2 access token for FCM using a service account.
/// In production use Google.Apis.Auth; we keep it minimal here to avoid the
/// transitive dependency in this sample.
/// </summary>
public interface IFcmTokenProvider
{
    Task<string> GetAccessTokenAsync(CancellationToken ct = default);
}
