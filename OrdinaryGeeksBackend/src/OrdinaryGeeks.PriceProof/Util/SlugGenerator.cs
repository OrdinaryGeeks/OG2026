using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace OrdinaryGeeks.PriceProof.Util;

public static class SlugGenerator
{
    /// <summary>
    /// Lowercase, hyphenated, ASCII-folded, max 200 chars. Includes a short
    /// hash suffix to reduce collision likelihood.
    /// </summary>
    public static string Generate(string text, long? disambiguator = null)
    {
        if (string.IsNullOrWhiteSpace(text)) text = "item";

        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        var folded = sb.ToString().Normalize(NormalizationForm.FormC);

        var slug = Regex.Replace(folded.ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
        if (slug.Length > 180) slug = slug[..180];
        if (string.IsNullOrEmpty(slug)) slug = "item";

        if (disambiguator.HasValue)
        {
            slug = $"{slug}-{disambiguator.Value:x}";
        }
        return slug;
    }
}
