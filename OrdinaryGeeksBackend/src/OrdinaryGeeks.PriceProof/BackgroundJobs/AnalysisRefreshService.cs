using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Reputation;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.PriceProof.BackgroundJobs;

public class AnalysisRefreshOptions
{
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(15);
    public int BatchSize { get; set; } = 200;
    public int BaselineWindowDays { get; set; } = 90;
}

/// <summary>
/// Periodically recomputes per-item price analysis (median, mean, stddev,
/// all-time low/high, current lowest, last observed). This is what backs the
/// public history pages so they don't have to crunch raw entries on every
/// request.
/// </summary>
public class AnalysisRefreshService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly AnalysisRefreshOptions _opts;
    private readonly ILogger<AnalysisRefreshService> _log;

    public AnalysisRefreshService(
        IServiceProvider services,
        AnalysisRefreshOptions opts,
        ILogger<AnalysisRefreshService> log)
    {
        _services = services;
        _opts = opts;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait briefly so the host is fully up before first run
        try { await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RefreshAllAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Analysis refresh cycle failed");
            }

            try { await Task.Delay(_opts.Interval, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task RefreshAllAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PriceProofDbContext>();
        var rep = scope.ServiceProvider.GetRequiredService<IReputationService>();

        // Refresh items that have new entries since last analysis (or never analyzed)
        var staleItemIds = await db.Items
            .Where(i => !db.ItemPriceAnalyses.Any(a => a.ItemId == i.ItemId)
                || db.PriceEntries.Any(p =>
                    p.ItemId == i.ItemId &&
                    p.CreatedAt > db.ItemPriceAnalyses
                        .Where(a => a.ItemId == i.ItemId)
                        .Select(a => a.LastAnalyzedAt)
                        .FirstOrDefault()))
            .Select(i => i.ItemId)
            .Take(_opts.BatchSize)
            .ToListAsync(ct);

        if (staleItemIds.Count == 0)
        {
            _log.LogDebug("Analysis refresh: nothing to do");
            return;
        }

        _log.LogInformation("Analysis refresh: {Count} items", staleItemIds.Count);

        var cutoff = DateTime.UtcNow.AddDays(-_opts.BaselineWindowDays);

        foreach (var itemId in staleItemIds)
        {
            ct.ThrowIfCancellationRequested();
            await RefreshItemAsync(db, rep, itemId, cutoff, ct);
        }
    }

    private static async Task RefreshItemAsync(
        PriceProofDbContext db,
        IReputationService rep,
        long itemId,
        DateTime baselineCutoff,
        CancellationToken ct)
    {
        var entries = await db.PriceEntries
            .Where(p => p.ItemId == itemId
                        && p.Status == PriceEntryStatus.Active
                        && !p.OutlierFlag)
            .Select(p => new
            {
                p.Price,
                p.ObservedAt,
                p.SubmitterReputation
            })
            .ToListAsync(ct);

        if (entries.Count == 0) return;

        // Weight each entry by submitter reputation
        var weighted = entries
            .Select(e => (e.Price, Weight: rep.GetSubmissionWeight(e.SubmitterReputation), e.ObservedAt))
            .Where(s => s.Weight > 0)
            .ToList();

        var baseline = weighted.Where(w => w.ObservedAt >= baselineCutoff).ToList();
        if (baseline.Count == 0) baseline = weighted;

        decimal? median = null, mean = null, stdDev = null;
        if (baseline.Count > 0)
        {
            median = WeightedMedian(baseline.Select(b => (b.Price, b.Weight)).ToList());
            mean   = WeightedMean(baseline.Select(b => (b.Price, b.Weight)).ToList());
            stdDev = WeightedStdDev(baseline.Select(b => (b.Price, b.Weight)).ToList(), mean.Value);
        }

        // All-time stats use the unweighted set (factual record)
        var unweightedPrices = entries.Select(e => e.Price).ToList();
        var allTimeLow = unweightedPrices.Min();
        var allTimeHigh = unweightedPrices.Max();
        var lastObserved = entries.Max(e => e.ObservedAt);

        // Current lowest price across active sources in the last 7 days
        var currentCutoff = DateTime.UtcNow.AddDays(-7);
        var currentEntries = entries.Where(e => e.ObservedAt >= currentCutoff).ToList();
        decimal? currentLowest = currentEntries.Count > 0 ? currentEntries.Min(e => e.Price) : null;

        var analysis = await db.ItemPriceAnalyses.FindAsync(new object[] { itemId }, ct);
        if (analysis == null)
        {
            analysis = new ItemPriceAnalysis { ItemId = itemId };
            db.ItemPriceAnalyses.Add(analysis);
        }
        analysis.AllTimeLowPrice = allTimeLow;
        analysis.AllTimeHighPrice = allTimeHigh;
        analysis.Median90DayPrice = median;
        analysis.Mean90DayPrice = mean;
        analysis.StdDev90DayPrice = stdDev;
        analysis.CurrentLowestPrice = currentLowest;
        analysis.LastObservedAt = lastObserved;
        analysis.TotalEntries = entries.Count;
        analysis.LastAnalyzedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
    }

    private static decimal WeightedMedian(List<(decimal Price, decimal Weight)> samples)
    {
        var sorted = samples.OrderBy(s => s.Price).ToList();
        var totalWeight = sorted.Sum(s => s.Weight);
        var halfWeight = totalWeight / 2m;
        decimal cum = 0m;
        foreach (var (price, weight) in sorted)
        {
            cum += weight;
            if (cum >= halfWeight) return price;
        }
        return sorted.Last().Price;
    }

    private static decimal WeightedMean(List<(decimal Price, decimal Weight)> samples)
    {
        var totalWeight = samples.Sum(s => s.Weight);
        if (totalWeight == 0) return 0m;
        return samples.Sum(s => s.Price * s.Weight) / totalWeight;
    }

    private static decimal WeightedStdDev(List<(decimal Price, decimal Weight)> samples, decimal mean)
    {
        var totalWeight = samples.Sum(s => s.Weight);
        if (totalWeight == 0) return 0m;
        var variance = samples.Sum(s => s.Weight * (s.Price - mean) * (s.Price - mean)) / totalWeight;
        return (decimal)Math.Sqrt((double)variance);
    }
}
