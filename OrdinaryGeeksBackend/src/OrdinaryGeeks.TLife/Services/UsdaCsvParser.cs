using System.Globalization;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;

namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Streams the curated USDA Branded Foods CSV (see
/// <c>data/usda/README.md</c> for the schema) into a sequence of
/// <see cref="CreateFoodItemRequest"/> values ready for the existing
/// bulk-import path. The format is intentionally narrow — one row per food,
/// columns map 1:1 to <see cref="NutritionFacts"/> fields — so we don't need
/// a CSV library or any USDA-side joins at runtime.
/// </summary>
public static class UsdaCsvParser
{
    private static readonly string[] ExpectedHeaders =
    {
        "fdc_id", "name", "brand", "serving_size", "serving_unit",
        "calories",
        "total_fat_g", "saturated_fat_g", "trans_fat_g", "poly_fat_g", "mono_fat_g",
        "cholesterol_mg", "sodium_mg",
        "total_carbs_g", "fiber_g", "total_sugars_g", "added_sugars_g", "protein_g",
        "vit_d_pct", "vit_c_pct", "vit_b6_pct", "vit_a_pct",
        "vit_b12_pct", "vit_e_pct", "vit_k_pct",
        "calcium_mg", "iron_mg", "potassium_mg", "magnesium_mg",
        "zinc_mg", "phosphorus_mg",
    };

    public static IEnumerable<CreateFoodItemRequest> Parse(TextReader reader)
    {
        var headerLine = reader.ReadLine();
        if (headerLine == null)
            yield break;

        var headers = SplitCsvLine(headerLine)
            .Select(h => h.Trim().ToLowerInvariant())
            .ToArray();
        var idx = BuildIndex(headers);

        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (line.Length == 0) continue;

            // A quoted field may legally contain a newline — keep reading
            // until quotes are balanced. Rare for USDA's data but cheap to handle.
            while (HasUnbalancedQuotes(line) && reader.Peek() != -1)
                line += "\n" + reader.ReadLine();

            var fields = SplitCsvLine(line);
            if (fields.Count < headers.Length) continue;

            var name = Field(fields, idx, "name");
            if (string.IsNullOrWhiteSpace(name)) continue;

            yield return new CreateFoodItemRequest
            {
                Name = Trim(name, 200),
                Brand = Trim(Field(fields, idx, "brand"), 200),
                ServingSize = ParseDouble(Field(fields, idx, "serving_size")) ?? 1,
                ServingUnit = Trim(
                    EmptyToDefault(Field(fields, idx, "serving_unit"), "serving"), 50),
                Nutrition = new NutritionFacts
                {
                    Calories = ParseDouble(Field(fields, idx, "calories")),
                    TotalFatG = ParseDouble(Field(fields, idx, "total_fat_g")),
                    SaturatedFatG = ParseDouble(Field(fields, idx, "saturated_fat_g")),
                    TransFatG = ParseDouble(Field(fields, idx, "trans_fat_g")),
                    PolyFatG = ParseDouble(Field(fields, idx, "poly_fat_g")),
                    MonoFatG = ParseDouble(Field(fields, idx, "mono_fat_g")),
                    CholesterolMg = ParseDouble(Field(fields, idx, "cholesterol_mg")),
                    SodiumMg = ParseDouble(Field(fields, idx, "sodium_mg")),
                    TotalCarbsG = ParseDouble(Field(fields, idx, "total_carbs_g")),
                    FiberG = ParseDouble(Field(fields, idx, "fiber_g")),
                    TotalSugarsG = ParseDouble(Field(fields, idx, "total_sugars_g")),
                    AddedSugarsG = ParseDouble(Field(fields, idx, "added_sugars_g")),
                    ProteinG = ParseDouble(Field(fields, idx, "protein_g")),
                    VitDPct = ParseDouble(Field(fields, idx, "vit_d_pct")),
                    VitCPct = ParseDouble(Field(fields, idx, "vit_c_pct")),
                    VitB6Pct = ParseDouble(Field(fields, idx, "vit_b6_pct")),
                    VitAPct = ParseDouble(Field(fields, idx, "vit_a_pct")),
                    VitB12Pct = ParseDouble(Field(fields, idx, "vit_b12_pct")),
                    VitEPct = ParseDouble(Field(fields, idx, "vit_e_pct")),
                    VitKPct = ParseDouble(Field(fields, idx, "vit_k_pct")),
                    CalciumMg = ParseDouble(Field(fields, idx, "calcium_mg")),
                    IronMg = ParseDouble(Field(fields, idx, "iron_mg")),
                    PotassiumMg = ParseDouble(Field(fields, idx, "potassium_mg")),
                    MagnesiumMg = ParseDouble(Field(fields, idx, "magnesium_mg")),
                    ZincMg = ParseDouble(Field(fields, idx, "zinc_mg")),
                    PhosphorusMg = ParseDouble(Field(fields, idx, "phosphorus_mg")),
                },
            };
        }
    }

    private static Dictionary<string, int> BuildIndex(string[] headers)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Length; i++)
            map[headers[i]] = i;

        // Fail loudly if a curated file is missing required columns —
        // silently returning null nutrition for a typo'd header would be
        // a nightmare to debug a year from now.
        foreach (var expected in ExpectedHeaders)
        {
            if (!map.ContainsKey(expected))
                throw new InvalidDataException(
                    $"Curated USDA CSV is missing column '{expected}'. " +
                    $"Re-run `dotnet run --project tools/OrdinaryGeeks.DbMigrator -- prepare-usda` to regenerate.");
        }
        return map;
    }

    private static string Field(IReadOnlyList<string> row, Dictionary<string, int> idx, string key) =>
        idx.TryGetValue(key, out var i) && i < row.Count ? row[i] : string.Empty;

    private static double? ParseDouble(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
            ? v
            : null;
    }

    private static string Trim(string s, int max)
    {
        s = s.Trim();
        return s.Length <= max ? s : s[..max];
    }

    private static string EmptyToDefault(string s, string fallback) =>
        string.IsNullOrWhiteSpace(s) ? fallback : s;

    private static bool HasUnbalancedQuotes(string s)
    {
        var count = 0;
        foreach (var c in s) if (c == '"') count++;
        return count % 2 != 0;
    }

    /// <summary>
    /// RFC-4180-ish split: fields separated by commas; fields wrapped in
    /// double-quotes may contain commas and escaped quotes (`""`). USDA
    /// data only needs this for product descriptions like
    /// `"NUTS, CASHEWS, SALTED"`.
    /// </summary>
    private static List<string> SplitCsvLine(string line)
    {
        var result = new List<string>();
        var field = new System.Text.StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else inQuotes = false;
                }
                else field.Append(c);
            }
            else
            {
                if (c == ',')
                {
                    result.Add(field.ToString());
                    field.Clear();
                }
                else if (c == '"' && field.Length == 0) inQuotes = true;
                else field.Append(c);
            }
        }
        result.Add(field.ToString());
        return result;
    }
}
