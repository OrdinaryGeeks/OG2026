using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using OrdinaryGeeks.PriceProof.Notifications;

namespace OrdinaryGeeks.PriceProof.Notifications;

/// <summary>
/// Dev-only push sender that just logs. Returns success for every token.
/// Use this in dev or tests so you can exercise the notification pipeline
/// without configuring FCM.
/// </summary>
public class LoggingPushSender : IPushSender
{
    private readonly ILogger<LoggingPushSender> _log;
    public LoggingPushSender(ILogger<LoggingPushSender> log) { _log = log; }

    public Task<PushResult> SendAsync(IReadOnlyList<string> tokens, PushPayload payload, CancellationToken ct = default)
    {
        foreach (var t in tokens)
        {
            _log.LogInformation("PUSH [{Token}] {Title} | {Body} | link={Link}",
                t.Length > 16 ? t[..16] + "…" : t, payload.Title, payload.Body, payload.DeepLinkUrl);
        }
        return Task.FromResult(new PushResult(tokens.Count, 0, new List<string>()));
    }
}
