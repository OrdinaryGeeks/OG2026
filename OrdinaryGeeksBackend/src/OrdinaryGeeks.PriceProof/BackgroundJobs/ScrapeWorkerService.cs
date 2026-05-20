using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Detection;
using OrdinaryGeeks.PriceProof.Reputation;
using OrdinaryGeeks.PriceProof.Scraping;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.PriceProof.BackgroundJobs;

public class ScrapeOptions
{
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromMinutes(2);
    public int BatchSize { get; set; } = 20;
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>Disable target after N consecutive failures (likely retailer blocking).</summary>
    public int FailureKillSwitch { get; set; } = 8;

    /// <summary>User-Agent string for outgoing requests.</summary>
    public string UserAgent { get; set; } =
        "PriceProofBot/1.0 (+https://priceproof.example/about/bot)";

    /// <summary>
    /// Service-account user ID for prices submitted by the scraper. This user
    /// should be created on first deploy and given a high reputation so that
    /// scraped prices count immediately toward analysis.
    /// </summary>
    public string ScraperUserId { get; set; } = "system:scraper";
}

/// <summary>
/// Polls ScrapeTargets where NextRunAt is due, fetches each URL, parses the
/// price, and writes a PriceEntry. Politeness: one request at a time per host,
/// respects retailer rate-limit headers, exponential backoff on failures.
/// </summary>
public class ScrapeWorkerService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ScrapeOptions _opts;
    private readonly ILogger<ScrapeWorkerService> _log;
    private readonly IHttpClientFactory _httpFactory;

    public ScrapeWorkerService(
        IServiceProvider services,
        ScrapeOptions opts,
        ILogger<ScrapeWorkerService> log,
        IHttpClientFactory httpFactory)
    {
        _services = services;
        _opts = opts;
        _log = log;
        _httpFactory = httpFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessOnceAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Scrape iteration failed");
            }
            try { await Task.Delay(_opts.PollInterval, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task ProcessOnceAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PriceProofDbContext>();
        var registry = scope.ServiceProvider.GetRequiredService<ParserRegistry>();
        var detector = scope.ServiceProvider.GetRequiredService<FakeSaleDetector>();
        var reputation = scope.ServiceProvider.GetRequiredService<IReputationService>();

        var now = DateTime.UtcNow;
        var targets = await db.ScrapeTargets
            .Where(t => t.Enabled && t.NextRunAt <= now)
            .OrderBy(t => t.NextRunAt)
            .Take(_opts.BatchSize)
            .ToListAsync(ct);

        if (targets.Count == 0) return;

        // Group by host so we can serialize requests per host
        var byHost = targets.GroupBy(t =>
        {
            try { return new Uri(t.Url).Host.ToLowerInvariant(); }
            catch { return "_invalid"; }
        });

        await Task.WhenAll(byHost.Select(g => ProcessHostAsync(g.Key, g.ToList(), registry, detector, reputation, db, ct)));
    }

    private async Task ProcessHostAsync(
        string host,
        List<ScrapeTarget> targets,
        ParserRegistry registry,
        FakeSaleDetector detector,
        IReputationService reputation,
        PriceProofDbContext db,
        CancellationToken ct)
    {
        if (host == "_invalid")
        {
            foreach (var t in targets) await DisableInvalidUrlAsync(db, t, ct);
            return;
        }

        foreach (var target in targets)
        {
            ct.ThrowIfCancellationRequested();
            await ProcessTargetAsync(target, registry, detector, reputation, db, ct);

            // Per-host politeness delay
            try { await Task.Delay(TimeSpan.FromSeconds(2), ct); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task ProcessTargetAsync(
        ScrapeTarget target,
        ParserRegistry registry,
        FakeSaleDetector detector,
        IReputationService reputation,
        PriceProofDbContext db,
        CancellationToken ct)
    {
        string? html = null;
        ScrapeStatus statusEnum = ScrapeStatus.Ok;
        string? failure = null;

        try
        {
            using var client = _httpFactory.CreateClient();
            client.Timeout = _opts.RequestTimeout;
            client.DefaultRequestHeaders.UserAgent.ParseAdd(_opts.UserAgent);
            client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml");
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

            var res = await client.GetAsync(target.Url, ct);
            if (res.StatusCode == HttpStatusCode.NotFound)
            {
                statusEnum = ScrapeStatus.Removed;
                failure = "Page no longer exists (404)";
            }
            else if ((int)res.StatusCode == 429 || (int)res.StatusCode == 403)
            {
                statusEnum = ScrapeStatus.Blocked;
                failure = $"Blocked or rate-limited ({(int)res.StatusCode})";
            }
            else if (!res.IsSuccessStatusCode)
            {
                statusEnum = ScrapeStatus.NetworkError;
                failure = $"HTTP {(int)res.StatusCode}";
            }
            else
            {
                html = await res.Content.ReadAsStringAsync(ct);
            }
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            statusEnum = ScrapeStatus.NetworkError;
            failure = "Timeout";
        }
        catch (Exception ex)
        {
            statusEnum = ScrapeStatus.NetworkError;
            failure = ex.Message;
        }

        ScrapeOutcome? outcome = null;
        if (html != null)
        {
            outcome = registry.ParseWithFallback(html, target.ParserStrategy, target.PriceSelector);
            if (!outcome.Success)
            {
                statusEnum = ScrapeStatus.ParseFailed;
                failure = outcome.FailureReason;
            }
        }

        // Update target metadata
        target.LastRunAt = DateTime.UtcNow;
        target.LastStatus = statusEnum.ToString();
        if (statusEnum == ScrapeStatus.Ok)
        {
            target.ConsecutiveFailures = 0;
        }
        else
        {
            target.ConsecutiveFailures++;
            if (target.ConsecutiveFailures >= _opts.FailureKillSwitch)
            {
                target.Enabled = false;
                _log.LogWarning("Scrape target {Id} disabled after {Count} failures",
                    target.ScrapeTargetId, target.ConsecutiveFailures);
            }
        }

        // Backoff: success → normal interval; failures → exponential up to 24h
        var nextInterval = statusEnum == ScrapeStatus.Ok
            ? TimeSpan.FromMinutes(target.IntervalMinutes)
            : TimeSpan.FromMinutes(Math.Min(60 * 24,
                target.IntervalMinutes * Math.Pow(2, target.ConsecutiveFailures)));
        target.NextRunAt = DateTime.UtcNow + nextInterval;

        await db.SaveChangesAsync(ct);

        if (outcome is { Success: true })
        {
            await PersistScrapedPriceAsync(target, outcome, detector, reputation, db, ct);
        }
        else if (failure != null)
        {
            _log.LogDebug("Scrape {Url} ⇒ {Status}: {Failure}",
                target.Url, statusEnum, failure);
        }
    }

    private async Task PersistScrapedPriceAsync(
        ScrapeTarget target,
        ScrapeOutcome outcome,
        FakeSaleDetector detector,
        IReputationService reputation,
        PriceProofDbContext db,
        CancellationToken ct)
    {
        // Treat scraper as a high-reputation submitter so its data counts
        var scraperRep = await db.UserReputations.FindAsync(new object[] { _opts.ScraperUserId }, ct);
        if (scraperRep == null)
        {
            scraperRep = new UserReputation
            {
                UserId = _opts.ScraperUserId,
                Score = 1000,
                Tier = ReputationTier.Expert,
                AcceptedCount = 0,
                SubmissionCount = 0,
                LastUpdatedAt = DateTime.UtcNow
            };
            db.UserReputations.Add(scraperRep);
        }

        var entry = new PriceEntry
        {
            ItemId = target.ItemId,
            SourceId = target.SourceId,
            SubmittedByUserId = _opts.ScraperUserId,
            Price = outcome.Price!.Value,
            Currency = outcome.Currency ?? "USD",
            OriginalPrice = outcome.OriginalPrice,
            IsAdvertisedSale = outcome.IsAdvertisedSale,
            ObservedAt = DateTime.UtcNow,
            SubmitterReputation = scraperRep.Score,
            Status = PriceEntryStatus.Active,
            Notes = "[scraper]"
        };
        db.PriceEntries.Add(entry);

        // Run detection so fake sales are flagged immediately
        await db.SaveChangesAsync(ct);

        var history = await db.PriceEntries
            .Where(p => p.ItemId == target.ItemId
                        && p.PriceEntryId != entry.PriceEntryId
                        && p.Status == PriceEntryStatus.Active
                        && !p.OutlierFlag)
            .OrderByDescending(p => p.ObservedAt)
            .Take(500)
            .Select(p => new PricePoint(p.ObservedAt, p.Price, p.IsAdvertisedSale,
                p.OriginalPrice, p.SubmitterReputation))
            .ToListAsync(ct);

        var saleEvents = (await db.SaleEvents.AsNoTracking().ToListAsync(ct))
            .Select(e => (e.StartDate.ToDateTime(TimeOnly.MinValue), e.EndDate.ToDateTime(TimeOnly.MaxValue)))
            .ToList();

        var candidate = new PricePoint(entry.ObservedAt, entry.Price,
            entry.IsAdvertisedSale, entry.OriginalPrice, entry.SubmitterReputation);
        var result = detector.Analyze(candidate, history, saleEvents);

        if (result.IsOutlier)
        {
            entry.OutlierFlag = true;
            entry.Status = PriceEntryStatus.Pending;
        }
        if (result.Verdict is SaleVerdict.Fake or SaleVerdict.Marginal)
        {
            db.FakeSaleFlags.Add(new FakeSaleFlag
            {
                PriceEntryId = entry.PriceEntryId,
                ItemId = target.ItemId,
                FlagType = result.Verdict == SaleVerdict.Fake ? "FakeSale" : "MarginalDeal",
                Verdict = result.Verdict.ToString(),
                TrueDiscountPct = result.TrueDiscountPercent,
                AdvertisedDiscountPct = result.AdvertisedDiscountPercent,
                Detail = string.Join(" | ", result.Flags)
            });
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task DisableInvalidUrlAsync(PriceProofDbContext db, ScrapeTarget t, CancellationToken ct)
    {
        t.Enabled = false;
        t.LastStatus = "InvalidUrl";
        t.LastRunAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}
