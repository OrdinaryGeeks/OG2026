using OrdinaryGeeks.PriceProof.Scraping.Parsers;

namespace OrdinaryGeeks.PriceProof.Scraping;

public class ParserRegistry
{
    private readonly Dictionary<string, IPriceParser> _byName;

    public ParserRegistry(IEnumerable<IPriceParser> parsers)
    {
        _byName = parsers.ToDictionary(p => p.Name, p => p, StringComparer.OrdinalIgnoreCase);
    }

    public IPriceParser? Get(string name) => _byName.TryGetValue(name, out var p) ? p : null;

    /// <summary>
    /// Try a preferred parser first, then the rest as fallback. Returns the
    /// first successful parse, or the most descriptive failure.
    /// </summary>
    public ScrapeOutcome ParseWithFallback(string html, string? preferred, string? cssSelector = null)
    {
        var ordered = new List<IPriceParser>();
        if (!string.IsNullOrEmpty(preferred) && _byName.TryGetValue(preferred, out var first))
            ordered.Add(first);
        ordered.AddRange(_byName.Values.Where(p => !ordered.Contains(p)));

        ScrapeOutcome? lastFailure = null;
        foreach (var parser in ordered)
        {
            var outcome = parser.TryParse(html, cssSelector);
            if (outcome.Success) return outcome;
            lastFailure = outcome;
        }
        return lastFailure ?? new ScrapeOutcome(false, FailureReason: "No parsers available");
    }
}
