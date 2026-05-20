namespace OrdinaryGeeks.PriceProof.Notifications;

public record PushPayload(
    string Title,
    string Body,
    string? DeepLinkUrl = null,
    Dictionary<string, string>? Data = null
);

public record PushResult(int Delivered, int Failed, List<string> InvalidTokens);

/// <summary>
/// Sends push notifications to a batch of device tokens.
/// Implementations should return any invalid tokens so the caller can disable them.
/// </summary>
public interface IPushSender
{
    Task<PushResult> SendAsync(IReadOnlyList<string> tokens, PushPayload payload, CancellationToken ct = default);
}
