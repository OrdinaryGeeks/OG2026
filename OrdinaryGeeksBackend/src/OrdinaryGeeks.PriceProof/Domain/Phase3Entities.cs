namespace OrdinaryGeeks.PriceProof.Domain;

public class Watchlist
{
    public long WatchlistId { get; set; }
    public string UserId { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal? TargetPrice { get; set; }
    public bool AlertOnAnyRealLow { get; set; } = true;
    public bool AlertOnGenuineDeal { get; set; } = true;
    public bool AlertOnFakeSale { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastAlertedAt { get; set; }
}

public class NotificationDevice
{
    public long DeviceId { get; set; }
    public string UserId { get; set; } = null!;
    public DevicePlatform Platform { get; set; }
    public string PushToken { get; set; } = null!;
    public string? DeviceLabel { get; set; }
    public string? AppVersion { get; set; }
    public DateTime LastSeenAt { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class NotificationEvent
{
    public long NotificationId { get; set; }
    public string UserId { get; set; } = null!;
    public long? ItemId { get; set; }
    public long? WatchlistId { get; set; }
    public string EventType { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Body { get; set; } = null!;
    public string? DeepLinkSlug { get; set; }
    public int DeliveredCount { get; set; }
    public int FailedCount { get; set; }
    public DateTime SentAt { get; set; }
}

public class ScrapeTarget
{
    public long ScrapeTargetId { get; set; }
    public string CreatedByUserId { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long SourceId { get; set; }
    public Source Source { get; set; } = null!;
    public string Url { get; set; } = null!;
    public bool Enabled { get; set; } = true;
    public int IntervalMinutes { get; set; } = 360;
    public DateTime NextRunAt { get; set; }
    public DateTime? LastRunAt { get; set; }
    public string? LastStatus { get; set; }
    public int ConsecutiveFailures { get; set; }
    public string ParserStrategy { get; set; } = "JsonLd";
    public string? PriceSelector { get; set; }
    public DateTime CreatedAt { get; set; }
}
