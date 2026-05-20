namespace OrdinaryGeeks.PriceProof.Scraping;

public record ScrapeOutcome(
    bool Success,
    decimal? Price = null,
    string? Currency = null,
    decimal? OriginalPrice = null,
    bool IsAdvertisedSale = false,
    string? Title = null,
    string? ImageUrl = null,
    string? FailureReason = null
);

/// <summary>
/// Parses a single retailer page HTML into a structured price observation.
/// Implementations should never throw; return ScrapeOutcome with FailureReason.
/// </summary>
public interface IPriceParser
{
    string Name { get; }
    ScrapeOutcome TryParse(string html, string? cssSelectorHint = null);
}
