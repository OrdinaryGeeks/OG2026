using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Domain;
using Google.Apis.Auth.OAuth2;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Atelier.Services;

public record PushPayload(
    string Title,
    string Body,
    Dictionary<string, string>? Data = null
);

public class PushOptions
{
    public string? ProjectId { get; set; }
    public string? ServiceAccountJsonPath { get; set; }
    /// <summary>
    /// When true, no real HTTP requests are sent — payloads are logged.
    /// Useful for local dev without a real Firebase project.
    /// </summary>
    public bool DryRun { get; set; } = true;
}

/// <summary>
/// Sends FCM messages to all devices registered for a user.
/// Uses the modern HTTP v1 API with a service-account-backed OAuth2 access token.
/// </summary>
public class PushService
{
    private readonly AtelierDbContext _db;
    private readonly PushOptions _opt;
    private readonly ILogger<PushService> _log;
    private readonly HttpClient _http;

    public PushService(
        AtelierDbContext db,
        PushOptions opt,
        ILogger<PushService> log,
        IHttpClientFactory factory)
    {
        _db = db;
        _opt = opt;
        _log = log;
        _http = factory.CreateClient("fcm");
    }

    public async Task SendToUserAsync(string userId, PushPayload payload, CancellationToken ct = default)
    {
        var devices = await _db.DeviceRegistrations
            .Where(d => d.UserId == userId)
            .ToListAsync(ct);

        if (devices.Count == 0)
        {
            _log.LogInformation("Push: user {UserId} has no devices.", userId);
            return;
        }

        if (_opt.DryRun || string.IsNullOrWhiteSpace(_opt.ProjectId))
        {
            foreach (var d in devices)
            {
                _log.LogInformation(
                    "Push (dry-run): {Platform} {Token} title='{Title}' body='{Body}'",
                    d.Platform,
                    Mask(d.FcmToken),
                    payload.Title,
                    payload.Body);
            }
            return;
        }

        string accessToken;
        try
        {
            accessToken = await GetAccessTokenAsync(ct);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Push: failed to obtain access token.");
            return;
        }

        var url = $"https://fcm.googleapis.com/v1/projects/{_opt.ProjectId}/messages:send";

        foreach (var device in devices)
        {
            var body = new
            {
                message = new
                {
                    token = device.FcmToken,
                    notification = new { title = payload.Title, body = payload.Body },
                    data = payload.Data ?? new Dictionary<string, string>(),
                }
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(body),
                    System.Text.Encoding.UTF8,
                    "application/json"),
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                using var resp = await _http.SendAsync(req, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    var content = await resp.Content.ReadAsStringAsync(ct);
                    _log.LogWarning(
                        "Push: FCM rejected device {Device}: {Status} {Body}",
                        Mask(device.FcmToken), (int)resp.StatusCode, content);

                    // 404 / UNREGISTERED → drop stale token.
                    if ((int)resp.StatusCode is 404 or 400 &&
                        content.Contains("UNREGISTERED", StringComparison.OrdinalIgnoreCase))
                    {
                        _db.DeviceRegistrations.Remove(device);
                        await _db.SaveChangesAsync(ct);
                    }
                }
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Push: network error sending to {Device}", Mask(device.FcmToken));
            }
        }
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_opt.ServiceAccountJsonPath))
            throw new InvalidOperationException("Push:ServiceAccountJsonPath not configured.");

        await using var stream = File.OpenRead(_opt.ServiceAccountJsonPath);
        var credential = GoogleCredential.FromStream(stream)
            .CreateScoped("https://www.googleapis.com/auth/firebase.messaging");
        return await credential.UnderlyingCredential.GetAccessTokenForRequestAsync(cancellationToken: ct);
    }

    private static string Mask(string token) =>
        token.Length <= 12 ? token : $"{token[..8]}…{token[^4..]}";
}
