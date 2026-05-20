using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Notifications;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.PriceProof.BackgroundJobs;

public class WatchAlertOptions
{
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(5);
    public int BatchSize { get; set; } = 200;

    /// <summary>
    /// Minimum gap between consecutive alerts to the same user about the same
    /// item, regardless of event type. Prevents spam when prices flicker.
    /// </summary>
    public TimeSpan PerWatchCooldown { get; set; } = TimeSpan.FromHours(6);

    public decimal GenuineDealThresholdPct { get; set; } = 15m;
    public string PublicBaseUrl { get; set; } = "https://priceproof.example";
}

/// <summary>
/// Polls for new price entries that affect watched items and fans out push
/// notifications. Uses a cursor (the max processed PriceEntryId) to avoid
/// rescanning the same data.
/// </summary>
public class WatchAlertService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly WatchAlertOptions _opts;
    private readonly ILogger<WatchAlertService> _log;
    private long _cursor;

    public WatchAlertService(IServiceProvider services, WatchAlertOptions opts, ILogger<WatchAlertService> log)
    {
        _services = services;
        _opts = opts;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Initialize cursor to current max so we don't notify retroactively on startup
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
        catch (OperationCanceledException) { return; }

        using (var scope = _services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PriceProofDbContext>();
            _cursor = await db.PriceEntries.MaxAsync(p => (long?)p.PriceEntryId, stoppingToken) ?? 0L;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessOnceAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "WatchAlertService iteration failed");
            }
            try { await Task.Delay(_opts.Interval, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task ProcessOnceAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PriceProofDbContext>();
        var push = scope.ServiceProvider.GetRequiredService<IPushSender>();

        // 1. New active price entries since last cursor
        var newEntries = await db.PriceEntries
            .Where(p => p.PriceEntryId > _cursor
                        && p.Status == PriceEntryStatus.Active
                        && !p.OutlierFlag)
            .OrderBy(p => p.PriceEntryId)
            .Take(_opts.BatchSize)
            .ToListAsync(ct);

        if (newEntries.Count == 0) return;

        var maxId = newEntries.Max(p => p.PriceEntryId);

        // Group entries by item so we evaluate each item once per cycle
        var byItem = newEntries.GroupBy(p => p.ItemId);

        foreach (var grp in byItem)
        {
            ct.ThrowIfCancellationRequested();

            var itemId = grp.Key;
            var watches = await db.Watchlists
                .Where(w => w.ItemId == itemId)
                .ToListAsync(ct);
            if (watches.Count == 0) continue;

            var item = await db.Items
                .Include(i => i.Analysis)
                .FirstOrDefaultAsync(i => i.ItemId == itemId, ct);
            if (item == null) continue;

            var analysis = item.Analysis;

            // Look at the *latest* entry in this batch for this item — we don't
            // want to fire multiple alerts when several arrive in the same cycle.
            var latest = grp.OrderByDescending(p => p.ObservedAt).First();

            foreach (var watch in watches)
            {
                ct.ThrowIfCancellationRequested();

                // Cooldown
                if (watch.LastAlertedAt.HasValue &&
                    DateTime.UtcNow - watch.LastAlertedAt.Value < _opts.PerWatchCooldown)
                {
                    continue;
                }

                var alert = EvaluateWatch(watch, item, analysis, latest);
                if (alert == null) continue;

                await DispatchAlertAsync(db, push, watch, item, alert, ct);
            }
        }

        _cursor = maxId;
        _log.LogDebug("WatchAlertService: processed up to PriceEntryId={Cursor}", _cursor);
    }

    private AlertCandidate? EvaluateWatch(
        Watchlist watch,
        Item item,
        ItemPriceAnalysis? analysis,
        PriceEntry latest)
    {
        // Target price hit
        if (watch.TargetPrice.HasValue && latest.Price <= watch.TargetPrice.Value)
        {
            return new AlertCandidate(
                NotificationEventType.TargetHit,
                $"{item.CanonicalName}: target price hit",
                $"Now {latest.Price:C} (your target was {watch.TargetPrice.Value:C})."
            );
        }

        // Genuine deal — meaningfully below median
        if (watch.AlertOnGenuineDeal && analysis?.Median90DayPrice is decimal median && median > 0)
        {
            var discountPct = (median - latest.Price) / median * 100m;
            if (discountPct >= _opts.GenuineDealThresholdPct)
            {
                return new AlertCandidate(
                    NotificationEventType.GenuineDeal,
                    $"Real deal on {item.CanonicalName}",
                    $"{latest.Price:C} now — {discountPct:F0}% below the typical {median:C}."
                );
            }
        }

        // Real low — beats prior all-time low
        if (watch.AlertOnAnyRealLow && analysis?.AllTimeLowPrice is decimal allTimeLow
            && latest.Price < allTimeLow)
        {
            return new AlertCandidate(
                NotificationEventType.RealLow,
                $"New all-time low on {item.CanonicalName}",
                $"Dropped to {latest.Price:C} (previous low was {allTimeLow:C})."
            );
        }

        // Fake sale callout
        if (watch.AlertOnFakeSale && latest.IsAdvertisedSale
            && analysis?.Median90DayPrice is decimal m && m > 0
            && latest.Price >= m * 0.97m) // claimed sale but <3% below median
        {
            return new AlertCandidate(
                NotificationEventType.FakeSale,
                $"Fake sale alert: {item.CanonicalName}",
                $"Marked as a sale at {latest.Price:C}, but that's near the typical {m:C}."
            );
        }

        return null;
    }

    private async Task DispatchAlertAsync(
        PriceProofDbContext db,
        IPushSender push,
        Watchlist watch,
        Item item,
        AlertCandidate alert,
        CancellationToken ct)
    {
        var devices = await db.NotificationDevices
            .Where(d => d.UserId == watch.UserId && d.Enabled)
            .ToListAsync(ct);

        PushResult result = new(0, 0, new());
        if (devices.Count > 0)
        {
            var payload = new PushPayload(
                alert.Title,
                alert.Body,
                $"{_opts.PublicBaseUrl}/items/{item.Slug}",
                new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["slug"] = item.Slug,
                    ["eventType"] = alert.EventType.ToString()
                }
            );
            result = await push.SendAsync(devices.Select(d => d.PushToken).ToList(), payload, ct);

            // Disable any tokens FCM said were dead
            if (result.InvalidTokens.Count > 0)
            {
                var dead = devices.Where(d => result.InvalidTokens.Contains(d.PushToken)).ToList();
                foreach (var d in dead) d.Enabled = false;
            }
        }

        // Always log the event (even with no devices), so we have an in-app inbox
        db.NotificationEvents.Add(new NotificationEvent
        {
            UserId = watch.UserId,
            ItemId = item.ItemId,
            WatchlistId = watch.WatchlistId,
            EventType = alert.EventType.ToString(),
            Title = alert.Title,
            Body = alert.Body,
            DeepLinkSlug = item.Slug,
            DeliveredCount = result.Delivered,
            FailedCount = result.Failed,
            SentAt = DateTime.UtcNow
        });
        watch.LastAlertedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private record AlertCandidate(NotificationEventType EventType, string Title, string Body);
}
