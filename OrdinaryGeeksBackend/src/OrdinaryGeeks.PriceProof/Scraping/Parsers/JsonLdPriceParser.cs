using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using OrdinaryGeeks.PriceProof.Scraping;

namespace OrdinaryGeeks.PriceProof.Scraping.Parsers;

/// <summary>
/// Parses Schema.org Product JSON-LD blocks. This is what most major retailers
/// publish for Google Shopping indexing, so it's the most reliable strategy.
/// </summary>
public class JsonLdPriceParser : IPriceParser
{
    public string Name => "JsonLd";

    private static readonly Regex ScriptTag = new(
        "<script[^>]*type=[\"']application/ld\\+json[\"'][^>]*>(.*?)</script>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public ScrapeOutcome TryParse(string html, string? cssSelectorHint = null)
    {
        var matches = ScriptTag.Matches(html);
        if (matches.Count == 0)
            return new ScrapeOutcome(false, FailureReason: "No JSON-LD blocks found");

        foreach (Match m in matches)
        {
            var json = m.Groups[1].Value.Trim();
            if (string.IsNullOrEmpty(json)) continue;

            try
            {
                using var doc = JsonDocument.Parse(SanitizeJson(json));
                var outcome = TraverseForProduct(doc.RootElement);
                if (outcome != null) return outcome;
            }
            catch
            {
                // skip malformed blocks
            }
        }
        return new ScrapeOutcome(false, FailureReason: "No Product JSON-LD with usable price");
    }

    private static string SanitizeJson(string raw)
    {
        // Some retailers emit HTML entities or trailing commas; do minimal fixups
        return raw.Replace("&quot;", "\"").Trim();
    }

    private static ScrapeOutcome? TraverseForProduct(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var el in root.EnumerateArray())
            {
                var hit = TraverseForProduct(el);
                if (hit != null) return hit;
            }
            return null;
        }
        if (root.ValueKind != JsonValueKind.Object) return null;

        // @graph wrappers
        if (root.TryGetProperty("@graph", out var graph))
        {
            var hit = TraverseForProduct(graph);
            if (hit != null) return hit;
        }

        if (!IsType(root, "Product")) return null;

        string? title = TryString(root, "name");
        string? image = TryString(root, "image");

        if (!root.TryGetProperty("offers", out var offers)) return null;

        var offer = offers.ValueKind == JsonValueKind.Array
            ? offers.EnumerateArray().FirstOrDefault()
            : offers;
        if (offer.ValueKind != JsonValueKind.Object) return null;

        // AggregateOffer: prefer lowPrice
        decimal? price = null, original = null;
        string? currency = TryString(offer, "priceCurrency");
        if (TryDecimal(offer, "lowPrice") is decimal low) price = low;
        else if (TryDecimal(offer, "price") is decimal p) price = p;

        if (TryDecimal(offer, "highPrice") is decimal high) original = high;

        if (price == null) return null;

        bool isSale = original.HasValue && original.Value > price.Value;
        return new ScrapeOutcome(
            Success: true,
            Price: price,
            Currency: NormalizeCurrency(currency),
            OriginalPrice: isSale ? original : null,
            IsAdvertisedSale: isSale,
            Title: title,
            ImageUrl: image
        );
    }

    private static bool IsType(JsonElement obj, string typeName)
    {
        if (!obj.TryGetProperty("@type", out var t)) return false;
        if (t.ValueKind == JsonValueKind.String)
            return string.Equals(t.GetString(), typeName, StringComparison.OrdinalIgnoreCase);
        if (t.ValueKind == JsonValueKind.Array)
            return t.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String &&
                string.Equals(x.GetString(), typeName, StringComparison.OrdinalIgnoreCase));
        return false;
    }

    private static string? TryString(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out var v)) return null;
        if (v.ValueKind == JsonValueKind.String) return v.GetString();
        if (v.ValueKind == JsonValueKind.Array)
        {
            var first = v.EnumerateArray().FirstOrDefault();
            if (first.ValueKind == JsonValueKind.String) return first.GetString();
            if (first.ValueKind == JsonValueKind.Object && first.TryGetProperty("url", out var url))
                return url.GetString();
        }
        if (v.ValueKind == JsonValueKind.Object && v.TryGetProperty("url", out var u))
            return u.GetString();
        return null;
    }

    private static decimal? TryDecimal(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.Number => v.GetDecimal(),
            JsonValueKind.String => decimal.TryParse(v.GetString(), NumberStyles.Any,
                CultureInfo.InvariantCulture, out var d) ? d : null,
            _ => null
        };
    }

    private static string? NormalizeCurrency(string? input)
    {
        if (string.IsNullOrEmpty(input)) return null;
        return input.Trim().ToUpperInvariant() switch
        {
            "USD" or "$" => "USD",
            "EUR" or "€" => "EUR",
            "GBP" or "£" => "GBP",
            _ => input.Length == 3 ? input.ToUpperInvariant() : null
        };
    }
}
