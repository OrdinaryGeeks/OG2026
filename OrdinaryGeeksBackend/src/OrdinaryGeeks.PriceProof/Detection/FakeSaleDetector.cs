using OrdinaryGeeks.PriceProof.Reputation;

namespace OrdinaryGeeks.PriceProof.Detection;

public enum SaleVerdict
{
    Genuine,
    Marginal,
    Fake,
    Insufficient
}

/// <summary>
/// A single price observation used as input to the detector.
/// SubmitterReputation lets the detector weight or discount the point.
/// </summary>
public record PricePoint(
    DateTime ObservedAt,
    decimal Price,
    bool IsAdvertisedSale,
    decimal? OriginalPrice,
    int SubmitterReputation = 100
);

public record DetectionResult(
    SaleVerdict Verdict,
    decimal? TrueDiscountPercent,
    decimal? AdvertisedDiscountPercent,
    List<string> Flags,
    string Headline,
    bool IsOutlier
);

public class DetectorOptions
{
    public int MinHistoryDaysRequired { get; set; } = 14;
    public int MinDataPointsRequired { get; set; } = 5;
    public decimal GenuineDealThresholdPct { get; set; } = 10m;
    public decimal MarginalDealThresholdPct { get; set; } = 3m;
    public int PreSaleWindowDays { get; set; } = 28;
    public decimal SuspiciousHikePct { get; set; } = 5m;
    public int BaselineWindowDays { get; set; } = 90;
    public decimal OutlierStdDevs { get; set; } = 3m;
}

public class FakeSaleDetector
{
    private readonly DetectorOptions _opts;
    private readonly IReputationService _rep;

    public FakeSaleDetector(DetectorOptions opts, IReputationService rep)
    {
        _opts = opts;
        _rep = rep;
    }

    public DetectionResult Analyze(
        PricePoint candidate,
        IEnumerable<PricePoint> history,
        IEnumerable<(DateTime start, DateTime end)>? knownSaleEvents = null)
    {
        var flags = new List<string>();

        // Filter history to entries strictly before the candidate
        var historyList = history
            .Where(p => p.ObservedAt < candidate.ObservedAt)
            .OrderBy(p => p.ObservedAt)
            .ToList();

        // ----- Reputation-weighted baseline -----
        // We keep all history but down-weight low-reputation entries.
        var baselineCutoff = candidate.ObservedAt.AddDays(-_opts.BaselineWindowDays);
        var baseline = historyList.Where(p => p.ObservedAt >= baselineCutoff).ToList();
        if (baseline.Count < _opts.MinDataPointsRequired)
        {
            baseline = historyList.TakeLast(Math.Max(_opts.MinDataPointsRequired, 20)).ToList();
        }

        // Effective sample size after weighting
        var weightedSamples = baseline
            .Select(p => (Price: p.Price, Weight: _rep.GetSubmissionWeight(p.SubmitterReputation)))
            .Where(s => s.Weight > 0)
            .ToList();

        if (weightedSamples.Count < _opts.MinDataPointsRequired)
        {
            return new DetectionResult(
                SaleVerdict.Insufficient,
                null, null,
                new List<string> {
                    $"Insufficient trusted history: {weightedSamples.Count} weighted points " +
                    $"(need {_opts.MinDataPointsRequired})."
                },
                "Not enough trusted history yet to verify this deal.",
                IsOutlier: false
            );
        }

        if (historyList.Count > 0)
        {
            var oldest = historyList.First().ObservedAt;
            if ((candidate.ObservedAt - oldest).TotalDays < _opts.MinHistoryDaysRequired)
            {
                flags.Add($"Limited history (under {_opts.MinHistoryDaysRequired} days). Verdict is provisional.");
            }
        }

        var weightedMedian = WeightedMedian(weightedSamples);
        var weightedMean   = WeightedMean(weightedSamples);
        var weightedStdDev = WeightedStdDev(weightedSamples, weightedMean);
        var min = baseline.Min(p => p.Price);
        var max = baseline.Max(p => p.Price);

        // ----- Outlier check on the candidate itself -----
        bool isOutlier = false;
        if (weightedStdDev > 0 && Math.Abs(candidate.Price - weightedMean) > _opts.OutlierStdDevs * weightedStdDev)
        {
            isOutlier = true;
            flags.Add(
                $"Submitted price {candidate.Price:C} is more than {_opts.OutlierStdDevs}σ from the mean " +
                $"({weightedMean:C} ± {weightedStdDev:C}). Marked as outlier; not used in analysis.");
        }

        // ----- Check 1: True discount vs weighted median -----
        decimal? trueDiscountPct = weightedMedian > 0
            ? Math.Round((weightedMedian - candidate.Price) / weightedMedian * 100m, 2)
            : (decimal?)null;

        // ----- Check 2: Advertised discount honesty -----
        decimal? advertisedDiscountPct = null;
        if (candidate.OriginalPrice.HasValue && candidate.OriginalPrice.Value > 0)
        {
            advertisedDiscountPct = Math.Round(
                (candidate.OriginalPrice.Value - candidate.Price) / candidate.OriginalPrice.Value * 100m, 2);

            if (candidate.OriginalPrice.Value > max * 1.05m)
            {
                var inflation = ((candidate.OriginalPrice.Value / max) - 1) * 100m;
                flags.Add(
                    $"Advertised \"original\" price of {candidate.OriginalPrice.Value:C} is " +
                    $"{inflation:F0}% higher than any price actually charged in the last {_opts.BaselineWindowDays} days.");
            }
        }

        // ----- Check 3: Pre-sale hike detection -----
        if (candidate.IsAdvertisedSale)
        {
            var preCutoff   = candidate.ObservedAt.AddDays(-_opts.PreSaleWindowDays);
            var earlyCutoff = candidate.ObservedAt.AddDays(-_opts.PreSaleWindowDays * 2);

            var preWindow = historyList
                .Where(p => p.ObservedAt >= preCutoff && p.ObservedAt < candidate.ObservedAt
                            && _rep.CanSubmissionAffectAnalysis(p.SubmitterReputation))
                .ToList();
            var earlyWindow = historyList
                .Where(p => p.ObservedAt >= earlyCutoff && p.ObservedAt < preCutoff
                            && _rep.CanSubmissionAffectAnalysis(p.SubmitterReputation))
                .ToList();

            if (preWindow.Count >= 2 && earlyWindow.Count >= 2)
            {
                var preAvg = preWindow.Average(p => p.Price);
                var earlyAvg = earlyWindow.Average(p => p.Price);
                if (earlyAvg > 0)
                {
                    var hikePct = (preAvg - earlyAvg) / earlyAvg * 100m;
                    if (hikePct >= _opts.SuspiciousHikePct)
                    {
                        flags.Add(
                            $"Price was hiked {hikePct:F1}% in the {_opts.PreSaleWindowDays} days before " +
                            $"this \"sale\" (avg {earlyAvg:C} → {preAvg:C}). Classic fake-sale pattern.");
                    }
                }
            }
        }

        // ----- Check 4: Position vs recent prices -----
        if (candidate.Price >= weightedMedian)
        {
            flags.Add(
                $"Current price {candidate.Price:C} is at or above the {_opts.BaselineWindowDays}-day " +
                $"trusted median of {weightedMedian:C}. This is not a real discount.");
        }
        else if (candidate.Price <= min)
        {
            flags.Add($"Lowest trusted price seen in the last {_opts.BaselineWindowDays} days. Genuine deal.");
        }

        // ----- Check 5: Sale-event context -----
        if (knownSaleEvents != null && candidate.IsAdvertisedSale)
        {
            var matched = knownSaleEvents.FirstOrDefault(e =>
                candidate.ObservedAt.Date >= e.start.Date && candidate.ObservedAt.Date <= e.end.Date);
            if (matched != default && trueDiscountPct.HasValue && trueDiscountPct < _opts.GenuineDealThresholdPct)
            {
                flags.Add(
                    $"Marketed as a sale during a major sale event, but the true discount is only " +
                    $"{trueDiscountPct:F1}% off the typical price.");
            }
        }

        // ----- Verdict -----
        SaleVerdict verdict;
        string headline;

        if (isOutlier)
        {
            verdict = SaleVerdict.Insufficient;
            headline = "Submission flagged as outlier; awaiting confirmation.";
        }
        else if (!candidate.IsAdvertisedSale &&
                 (!trueDiscountPct.HasValue || trueDiscountPct < _opts.MarginalDealThresholdPct))
        {
            verdict = SaleVerdict.Genuine;
            headline = "Regular price — no sale claim to dispute.";
        }
        else if (trueDiscountPct.HasValue && trueDiscountPct >= _opts.GenuineDealThresholdPct)
        {
            verdict = SaleVerdict.Genuine;
            headline = $"Real deal: {trueDiscountPct:F0}% below typical price.";
        }
        else if (trueDiscountPct.HasValue && trueDiscountPct >= _opts.MarginalDealThresholdPct)
        {
            verdict = SaleVerdict.Marginal;
            headline = $"Marginal: only {trueDiscountPct:F0}% below typical price.";
        }
        else
        {
            verdict = SaleVerdict.Fake;
            var prefix = advertisedDiscountPct.HasValue ? $"Advertised {advertisedDiscountPct:F0}% off, but " : "";
            headline = $"{prefix}true discount is {trueDiscountPct ?? 0:F0}% — not a real sale.";
        }

        return new DetectionResult(verdict, trueDiscountPct, advertisedDiscountPct, flags, headline, isOutlier);
    }

    // ---------- Statistics helpers ----------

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
