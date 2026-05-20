using System.Globalization;
using System.Text.RegularExpressions;
using OrdinaryGeeks.PriceProof.Scraping;

namespace OrdinaryGeeks.PriceProof.Scraping.Parsers;

/// <summary>
/// Falls back to og:price:amount + og:price:currency meta tags. Less reliable
/// than JSON-LD but used by retailers who haven't bothered with schema.org.
/// </summary>
public class OpenGraphPriceParser : IPriceParser
{
    public string Name => "OpenGraph";

    private static readonly Regex MetaTag = new(
        "<meta[^>]+(?:property|name)=[\"']([^\"']+)[\"'][^>]+content=[\"']([^\"']+)[\"']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public ScrapeOutcome TryParse(string html, string? cssSelectorHint = null)
    {
        decimal? amount = null;
        string? currency = null;
        string? title = null, image = null;

        foreach (Match m in MetaTag.Matches(html))
        {
            var key = m.Groups[1].Value.Trim().ToLowerInvariant();
            var val = m.Groups[2].Value.Trim();
            switch (key)
            {
                case "og:price:amount":
                case "product:price:amount":
                    if (decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                        amount = d;
                    break;
                case "og:price:currency":
                case "product:price:currency":
                    currency = val.ToUpperInvariant();
                    break;
                case "og:title":
                    title = val;
                    break;
                case "og:image":
                    image = val;
                    break;
            }
        }

        if (amount == null)
            return new ScrapeOutcome(false, FailureReason: "No og:price:amount meta tag");

        return new ScrapeOutcome(
            Success: true, Price: amount, Currency: currency ?? "USD",
            Title: title, ImageUrl: image);
    }
}

/// <summary>
/// itemprop="price" / itemprop="priceCurrency" microdata.
/// </summary>
public class MicrodataPriceParser : IPriceParser
{
    public string Name => "Microdata";

    private static readonly Regex PriceProp = new(
        "<[a-z]+[^>]*itemprop=[\"']price[\"'][^>]*(?:content|value)=[\"']([^\"']+)[\"']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CurrencyProp = new(
        "<[a-z]+[^>]*itemprop=[\"']priceCurrency[\"'][^>]*content=[\"']([^\"']+)[\"']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public ScrapeOutcome TryParse(string html, string? cssSelectorHint = null)
    {
        var priceMatch = PriceProp.Match(html);
        if (!priceMatch.Success)
            return new ScrapeOutcome(false, FailureReason: "No itemprop=price element");

        if (!decimal.TryParse(priceMatch.Groups[1].Value, NumberStyles.Any,
            CultureInfo.InvariantCulture, out var price))
            return new ScrapeOutcome(false, FailureReason: "Microdata price unparseable");

        var currencyMatch = CurrencyProp.Match(html);
        var currency = currencyMatch.Success ? currencyMatch.Groups[1].Value.ToUpperInvariant() : "USD";

        return new ScrapeOutcome(true, Price: price, Currency: currency);
    }
}
