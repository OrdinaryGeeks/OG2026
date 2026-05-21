using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace OrdinaryGeeks.DbMigrator;

/// <summary>
/// Converts a raw USDA FoodData Central Branded Foods CSV bundle into the
/// vendored, curated CSV consumed by <see cref="SeedUsdaCommand"/> and the
/// <c>seed-usda</c> admin endpoint.
///
/// <para>
/// The raw bundle (downloaded from https://fdc.nal.usda.gov/fdc-datasets/)
/// is ~1.5 GB unzipped and has the nutrient values normalized into a
/// separate <c>food_nutrient.csv</c> with tens of millions of rows. We
/// stream that file row-by-row, project only the ~26 nutrient IDs that map
/// to <c>NutritionFacts</c>, dedupe by <c>(name, brand)</c> keeping the most
/// complete entry, and cap the output to <c>--max</c> rows (default 20,000).
/// </para>
///
/// <para>
/// Usage: <c>prepare-usda --input &lt;dir&gt; --output &lt;path&gt; [--max N]</c>.
/// <c>&lt;dir&gt;</c> must contain <c>food.csv</c>, <c>branded_food.csv</c>,
/// <c>food_nutrient.csv</c>, and <c>nutrient.csv</c> (USDA's own filenames).
/// </para>
/// </summary>
internal sealed class PrepareUsdaCommand
{
    private readonly ILogger _log;

    public PrepareUsdaCommand(ILogger log) { _log = log; }

    public async Task<int> RunAsync(string[] args)
    {
        var (inputDir, outputPath, maxRows) = ParseArgs(args);
        if (inputDir == null)
        {
            Console.Error.WriteLine(
                "prepare-usda: --input <dir> is required. " +
                "Point it at an unzipped USDA Branded Foods CSV bundle " +
                "(containing food.csv, branded_food.csv, food_nutrient.csv, nutrient.csv).");
            return 64;
        }
        outputPath ??= Path.Combine("OrdinaryGeeksBackend", "data", "usda",
            "branded_foods_curated.csv");
        outputPath = Path.GetFullPath(outputPath);

        var foodCsv = RequireFile(inputDir, "food.csv");
        var brandedCsv = RequireFile(inputDir, "branded_food.csv");
        var foodNutrientCsv = RequireFile(inputDir, "food_nutrient.csv");
        var nutrientCsv = RequireFile(inputDir, "nutrient.csv");

        _log.LogInformation("prepare-usda: input={Input} output={Output} max={Max}",
            inputDir, outputPath, maxRows);

        var descriptions = await LoadBrandedDescriptionsAsync(foodCsv);
        _log.LogInformation("prepare-usda: {Count} food rows read from food.csv",
            descriptions.Count);
        if (descriptions.Count == 0)
            throw new InvalidDataException(
                $"food.csv at '{foodCsv}' yielded zero usable rows. Check that the file " +
                "has 'fdc_id' and 'description' columns and isn't empty.");

        var rows = await LoadBrandedFoodsAsync(brandedCsv, descriptions);
        _log.LogInformation("prepare-usda: {Count} rows joined with branded_food.csv",
            rows.Count);
        if (rows.Count == 0)
            throw new InvalidDataException(
                $"branded_food.csv at '{brandedCsv}' shared no fdc_id values with food.csv. " +
                "Make sure both files come from the same USDA dataset download.");

        var nutrientUnits = await LoadNutrientUnitsAsync(nutrientCsv);
        await StreamFoodNutrientsAsync(foodNutrientCsv, rows, nutrientUnits);
        _log.LogInformation("prepare-usda: nutrient values applied");

        var curated = Dedupe(rows.Values);
        _log.LogInformation("prepare-usda: {Count} unique (name, brand) entries after dedup",
            curated.Count);

        if (curated.Count > maxRows)
        {
            curated = curated.Take(maxRows).ToList();
            _log.LogInformation("prepare-usda: capped to {Max} rows", maxRows);
        }

        await WriteCuratedCsvAsync(outputPath, curated);
        _log.LogInformation("prepare-usda: wrote {Count} rows to {Output}",
            curated.Count, outputPath);
        return 0;
    }

    // ── Argument parsing ───────────────────────────────────────────────────

    private static (string? input, string? output, int max) ParseArgs(string[] args)
    {
        string? input = null;
        string? output = null;
        var max = 20_000;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--input" when i + 1 < args.Length:
                    input = Path.GetFullPath(args[++i]); break;
                case "--output" when i + 1 < args.Length:
                    output = args[++i]; break;
                case "--max" when i + 1 < args.Length:
                    if (int.TryParse(args[++i], out var n) && n > 0) max = n;
                    break;
            }
        }
        return (input, output, max);
    }

    private static string RequireFile(string dir, string name)
    {
        var path = Path.Combine(dir, name);
        if (!File.Exists(path))
            throw new FileNotFoundException(
                $"Expected USDA file '{name}' in '{dir}'. " +
                "Download the Branded Foods CSV bundle from " +
                "https://fdc.nal.usda.gov/fdc-datasets/ and unzip it before running.",
                path);
        return path;
    }

    // ── USDA file readers ──────────────────────────────────────────────────

    /// <summary>
    /// food.csv columns (header order varies by vintage, so we read by name):
    /// <c>fdc_id,data_type,description[,...]</c>. We keep every row — the join
    /// with branded_food.csv in the next step naturally restricts the set to
    /// branded foods, so filtering on <c>data_type</c> here is redundant and
    /// historically brittle (the branded-only download in some vintages omits
    /// the column or uses a different value, which silently drops every row).
    /// </summary>
    private static async Task<Dictionary<int, string>> LoadBrandedDescriptionsAsync(string path)
    {
        var result = new Dictionary<int, string>(capacity: 400_000);
        await using var fs = File.OpenRead(path);
        using var reader = new StreamReader(fs);
        var idx = ReadHeader(reader, "fdc_id", "description");
        var descCol = idx["description"];
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            // Descriptions occasionally span multiple lines when a long
            // product name is quoted with an embedded newline.
            while (HasUnbalancedQuotes(line!) && reader.Peek() != -1)
                line += "\n" + reader.ReadLine();

            var f = SplitCsv(line);
            if (f.Count <= descCol) continue;
            if (!int.TryParse(f[idx["fdc_id"]], out var fdcId)) continue;

            var desc = f[descCol].Trim();
            if (desc.Length == 0) continue;
            result[fdcId] = desc;
        }
        return result;
    }

    /// <summary>
    /// branded_food.csv has serving + brand. We keep rows whose fdc_id we
    /// already loaded as branded_food in <c>food.csv</c>. Brand is the
    /// first non-empty of <c>brand_owner</c> / <c>brand_name</c>.
    /// </summary>
    private static async Task<Dictionary<int, BrandedRow>> LoadBrandedFoodsAsync(
        string path, Dictionary<int, string> descriptions)
    {
        var result = new Dictionary<int, BrandedRow>(capacity: descriptions.Count);
        await using var fs = File.OpenRead(path);
        using var reader = new StreamReader(fs);
        var idx = ReadHeader(reader,
            "fdc_id", "brand_owner", "brand_name",
            "serving_size", "serving_size_unit");
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            // brand_food rows can contain newlines inside ingredient lists.
            while (HasUnbalancedQuotes(line!) && reader.Peek() != -1)
                line += "\n" + reader.ReadLine();

            var f = SplitCsv(line);
            if (f.Count <= idx["serving_size_unit"]) continue;
            if (!int.TryParse(f[idx["fdc_id"]], out var fdcId)) continue;
            if (!descriptions.TryGetValue(fdcId, out var desc)) continue;

            var brandOwner = f[idx["brand_owner"]].Trim();
            var brandName = f[idx["brand_name"]].Trim();
            var brand = !string.IsNullOrEmpty(brandOwner) ? brandOwner : brandName;
            var serving = ParseDouble(f[idx["serving_size"]]) ?? 1;
            var unit = f[idx["serving_size_unit"]].Trim();
            if (string.IsNullOrEmpty(unit)) unit = "serving";

            result[fdcId] = new BrandedRow
            {
                FdcId = fdcId,
                Name = desc,
                Brand = brand,
                ServingSize = serving,
                ServingUnit = unit,
            };
        }
        return result;
    }

    /// <summary>
    /// nutrient.csv → nutrient_id → unit_name. Only used to handle the
    /// vitamin-D IU-vs-μg unit drift when converting raw amount to % DV.
    /// </summary>
    private static async Task<Dictionary<int, string>> LoadNutrientUnitsAsync(string path)
    {
        var result = new Dictionary<int, string>();
        await using var fs = File.OpenRead(path);
        using var reader = new StreamReader(fs);
        var idx = ReadHeader(reader, "id", "unit_name");
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            var f = SplitCsv(line);
            if (f.Count <= idx["unit_name"]) continue;
            if (!int.TryParse(f[idx["id"]], out var id)) continue;
            result[id] = f[idx["unit_name"]].Trim().ToUpperInvariant();
        }
        return result;
    }

    /// <summary>
    /// Streams <c>food_nutrient.csv</c> (multi-GB) row by row. For each row
    /// whose <c>fdc_id</c> is in our branded-food set AND whose
    /// <c>nutrient_id</c> matches one of the ~26 we care about, applies the
    /// amount to the corresponding <c>NutritionFacts</c> field (with unit
    /// conversion to % DV for vitamins).
    /// </summary>
    private static async Task StreamFoodNutrientsAsync(
        string path,
        Dictionary<int, BrandedRow> rows,
        Dictionary<int, string> nutrientUnits)
    {
        await using var fs = File.OpenRead(path);
        using var reader = new StreamReader(fs, bufferSize: 1 << 20);
        var idx = ReadHeader(reader, "fdc_id", "nutrient_id", "amount");
        var processed = 0L;
        var applied = 0L;
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (++processed % 1_000_000 == 0)
                Console.WriteLine($"  food_nutrient: {processed:N0} rows scanned, {applied:N0} applied");

            var f = SplitCsvFast(line, idx["fdc_id"], idx["nutrient_id"], idx["amount"]);
            if (f == null) continue;
            if (!int.TryParse(f.Value.fdc, out var fdcId)) continue;
            if (!rows.TryGetValue(fdcId, out var row)) continue;
            if (!int.TryParse(f.Value.nut, out var nutrientId)) continue;
            var amt = ParseDouble(f.Value.amt);
            if (amt == null) continue;

            ApplyNutrient(row, nutrientId, amt.Value, nutrientUnits);
            applied++;
        }
        Console.WriteLine($"  food_nutrient: {processed:N0} rows scanned (done), {applied:N0} applied");
        if (applied == 0)
            throw new InvalidDataException(
                "food_nutrient.csv contributed zero nutrient values. fdc_id values in this " +
                "file did not match any rows from branded_food.csv — usually means the files " +
                "are from different USDA dataset downloads.");
    }

    private static void ApplyNutrient(
        BrandedRow row,
        int id,
        double amount,
        Dictionary<int, string> units)
    {
        switch (id)
        {
            case 1008: row.Calories = amount; break;
            case 1003: row.ProteinG = amount; break;
            case 1004: row.TotalFatG = amount; break;
            case 1005: row.TotalCarbsG = amount; break;
            case 1079: row.FiberG = amount; break;
            case 2000: row.TotalSugarsG = amount; break;
            case 1235: row.AddedSugarsG = amount; break;
            case 1258: row.SaturatedFatG = amount; break;
            case 1257: row.TransFatG = amount; break;
            case 1292: row.MonoFatG = amount; break;
            case 1293: row.PolyFatG = amount; break;
            case 1253: row.CholesterolMg = amount; break;
            case 1093: row.SodiumMg = amount; break;
            case 1087: row.CalciumMg = amount; break;
            case 1089: row.IronMg = amount; break;
            case 1092: row.PotassiumMg = amount; break;
            case 1090: row.MagnesiumMg = amount; break;
            case 1095: row.ZincMg = amount; break;
            case 1091: row.PhosphorusMg = amount; break;
            case 1110:
                // USDA reports vit D in IU on legacy rows, μg on newer ones.
                // DV = 20 μg = 800 IU. Pick the divisor by the unit table.
                row.VitDPct = units.TryGetValue(id, out var u) && u == "IU"
                    ? amount / 8.0          // (amount / 800) * 100
                    : amount * 5.0;         // (amount / 20)  * 100
                break;
            case 1162: row.VitCPct = amount / 0.9; break;       // 90 mg DV
            case 1175: row.VitB6Pct = amount / 0.017; break;    // 1.7 mg DV
            case 1106: row.VitAPct = amount / 9.0; break;       // 900 μg RAE DV
            case 1178: row.VitB12Pct = amount / 0.024; break;   // 2.4 μg DV
            case 1109: row.VitEPct = amount / 0.15; break;      // 15 mg DV
            case 1185: row.VitKPct = amount / 1.2; break;       // 120 μg DV
        }
    }

    // ── Output ─────────────────────────────────────────────────────────────

    private static List<BrandedRow> Dedupe(IEnumerable<BrandedRow> rows)
    {
        // Group by (lower(name), lower(brand)) and keep the row with the
        // most non-null nutrient fields — that's the most useful entry of
        // any duplicate cluster.
        var grouped = rows
            .Where(r => !string.IsNullOrWhiteSpace(r.Name)
                        && r.PopulatedCount > 0)
            .GroupBy(r => $"{r.Name.Trim().ToLowerInvariant()}||{r.Brand.Trim().ToLowerInvariant()}")
            .Select(g => g.OrderByDescending(r => r.PopulatedCount).First())
            .OrderByDescending(r => r.PopulatedCount)
            .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return grouped;
    }

    private static async Task WriteCuratedCsvAsync(string path, List<BrandedRow> rows)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var fs = File.Create(path);
        await using var writer = new StreamWriter(fs, new UTF8Encoding(false));

        await writer.WriteLineAsync(string.Join(",",
            "fdc_id", "name", "brand", "serving_size", "serving_unit",
            "calories",
            "total_fat_g", "saturated_fat_g", "trans_fat_g", "poly_fat_g", "mono_fat_g",
            "cholesterol_mg", "sodium_mg",
            "total_carbs_g", "fiber_g", "total_sugars_g", "added_sugars_g", "protein_g",
            "vit_d_pct", "vit_c_pct", "vit_b6_pct", "vit_a_pct",
            "vit_b12_pct", "vit_e_pct", "vit_k_pct",
            "calcium_mg", "iron_mg", "potassium_mg", "magnesium_mg",
            "zinc_mg", "phosphorus_mg"));

        var sb = new StringBuilder(512);
        foreach (var r in rows)
        {
            sb.Clear();
            sb.Append(r.FdcId).Append(',');
            AppendQuoted(sb, r.Name); sb.Append(',');
            AppendQuoted(sb, r.Brand); sb.Append(',');
            AppendNum(sb, r.ServingSize); sb.Append(',');
            AppendQuoted(sb, r.ServingUnit); sb.Append(',');
            AppendNullable(sb, r.Calories); sb.Append(',');
            AppendNullable(sb, r.TotalFatG); sb.Append(',');
            AppendNullable(sb, r.SaturatedFatG); sb.Append(',');
            AppendNullable(sb, r.TransFatG); sb.Append(',');
            AppendNullable(sb, r.PolyFatG); sb.Append(',');
            AppendNullable(sb, r.MonoFatG); sb.Append(',');
            AppendNullable(sb, r.CholesterolMg); sb.Append(',');
            AppendNullable(sb, r.SodiumMg); sb.Append(',');
            AppendNullable(sb, r.TotalCarbsG); sb.Append(',');
            AppendNullable(sb, r.FiberG); sb.Append(',');
            AppendNullable(sb, r.TotalSugarsG); sb.Append(',');
            AppendNullable(sb, r.AddedSugarsG); sb.Append(',');
            AppendNullable(sb, r.ProteinG); sb.Append(',');
            AppendNullable(sb, r.VitDPct); sb.Append(',');
            AppendNullable(sb, r.VitCPct); sb.Append(',');
            AppendNullable(sb, r.VitB6Pct); sb.Append(',');
            AppendNullable(sb, r.VitAPct); sb.Append(',');
            AppendNullable(sb, r.VitB12Pct); sb.Append(',');
            AppendNullable(sb, r.VitEPct); sb.Append(',');
            AppendNullable(sb, r.VitKPct); sb.Append(',');
            AppendNullable(sb, r.CalciumMg); sb.Append(',');
            AppendNullable(sb, r.IronMg); sb.Append(',');
            AppendNullable(sb, r.PotassiumMg); sb.Append(',');
            AppendNullable(sb, r.MagnesiumMg); sb.Append(',');
            AppendNullable(sb, r.ZincMg); sb.Append(',');
            AppendNullable(sb, r.PhosphorusMg);
            await writer.WriteLineAsync(sb.ToString());
        }
    }

    private static void AppendQuoted(StringBuilder sb, string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        var needsQuotes = s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
        if (!needsQuotes) { sb.Append(s); return; }
        sb.Append('"');
        foreach (var c in s)
        {
            if (c == '"') sb.Append('"').Append('"');
            else sb.Append(c);
        }
        sb.Append('"');
    }

    private static void AppendNum(StringBuilder sb, double v) =>
        sb.Append(v.ToString("0.####", CultureInfo.InvariantCulture));

    private static void AppendNullable(StringBuilder sb, double? v)
    {
        if (v.HasValue) AppendNum(sb, v.Value);
    }

    // ── Shared CSV primitives ──────────────────────────────────────────────

    private static Dictionary<string, int> ReadHeader(
        TextReader reader, params string[] required)
    {
        var line = reader.ReadLine() ?? throw new InvalidDataException("empty CSV");
        var cols = SplitCsv(line);
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < cols.Count; i++) map[cols[i].Trim()] = i;
        foreach (var r in required)
        {
            if (!map.ContainsKey(r))
                throw new InvalidDataException($"USDA CSV missing column '{r}'.");
        }
        return map;
    }

    /// <summary>
    /// Tight three-field projection for the hot streaming loop. Avoids
    /// building a <c>List&lt;string&gt;</c> for every row of
    /// <c>food_nutrient.csv</c>. USDA quotes every value in this file
    /// (<c>"2715335","1003","3.0",...</c>), so we strip surrounding quotes
    /// before returning — without this, <c>int.TryParse</c> failed on every
    /// row and zero nutrient values made it through.
    /// </summary>
    private static (string fdc, string nut, string amt)? SplitCsvFast(
        string line, int fdcIdx, int nutIdx, int amtIdx)
    {
        var maxIdx = Math.Max(fdcIdx, Math.Max(nutIdx, amtIdx));
        string? fdc = null, nut = null, amt = null;
        var col = 0;
        var start = 0;
        var inQuotes = false;
        for (var i = 0; i <= line.Length; i++)
        {
            var c = i < line.Length ? line[i] : ',';
            if (inQuotes && c == '"') { inQuotes = false; continue; }
            if (!inQuotes && c == '"') { inQuotes = true; continue; }
            if (!inQuotes && c == ',')
            {
                if (col == fdcIdx) fdc = Unquote(line, start, i);
                else if (col == nutIdx) nut = Unquote(line, start, i);
                else if (col == amtIdx) amt = Unquote(line, start, i);
                start = i + 1;
                col++;
                if (col > maxIdx) break;
            }
        }
        if (fdc == null || nut == null || amt == null) return null;
        return (fdc, nut, amt);
    }

    /// <summary>
    /// Returns <c>line[start..end]</c> with one leading and one trailing
    /// double-quote removed if present. Cheaper than building a substring
    /// and calling <c>Trim('"')</c> on the hot path.
    /// </summary>
    private static string Unquote(string line, int start, int end)
    {
        if (end > start && line[start] == '"') start++;
        if (end > start && line[end - 1] == '"') end--;
        return line.Substring(start, end - start);
    }

    private static List<string> SplitCsv(string line)
    {
        var result = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else field.Append(c);
            }
            else
            {
                if (c == ',') { result.Add(field.ToString()); field.Clear(); }
                else if (c == '"' && field.Length == 0) inQuotes = true;
                else field.Append(c);
            }
        }
        result.Add(field.ToString());
        return result;
    }

    private static bool HasUnbalancedQuotes(string s)
    {
        var count = 0;
        foreach (var c in s) if (c == '"') count++;
        return count % 2 != 0;
    }

    private static double? ParseDouble(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
            ? v
            : null;
    }

    private sealed class BrandedRow
    {
        public int FdcId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public double ServingSize { get; set; } = 1;
        public string ServingUnit { get; set; } = "serving";

        public double? Calories { get; set; }
        public double? TotalFatG { get; set; }
        public double? SaturatedFatG { get; set; }
        public double? TransFatG { get; set; }
        public double? PolyFatG { get; set; }
        public double? MonoFatG { get; set; }
        public double? CholesterolMg { get; set; }
        public double? SodiumMg { get; set; }
        public double? TotalCarbsG { get; set; }
        public double? FiberG { get; set; }
        public double? TotalSugarsG { get; set; }
        public double? AddedSugarsG { get; set; }
        public double? ProteinG { get; set; }
        public double? VitDPct { get; set; }
        public double? VitCPct { get; set; }
        public double? VitB6Pct { get; set; }
        public double? VitAPct { get; set; }
        public double? VitB12Pct { get; set; }
        public double? VitEPct { get; set; }
        public double? VitKPct { get; set; }
        public double? CalciumMg { get; set; }
        public double? IronMg { get; set; }
        public double? PotassiumMg { get; set; }
        public double? MagnesiumMg { get; set; }
        public double? ZincMg { get; set; }
        public double? PhosphorusMg { get; set; }

        public int PopulatedCount =>
            (Calories.HasValue ? 1 : 0) +
            (TotalFatG.HasValue ? 1 : 0) + (SaturatedFatG.HasValue ? 1 : 0) +
            (TransFatG.HasValue ? 1 : 0) + (PolyFatG.HasValue ? 1 : 0) +
            (MonoFatG.HasValue ? 1 : 0) + (CholesterolMg.HasValue ? 1 : 0) +
            (SodiumMg.HasValue ? 1 : 0) + (TotalCarbsG.HasValue ? 1 : 0) +
            (FiberG.HasValue ? 1 : 0) + (TotalSugarsG.HasValue ? 1 : 0) +
            (AddedSugarsG.HasValue ? 1 : 0) + (ProteinG.HasValue ? 1 : 0) +
            (VitDPct.HasValue ? 1 : 0) + (VitCPct.HasValue ? 1 : 0) +
            (VitB6Pct.HasValue ? 1 : 0) + (VitAPct.HasValue ? 1 : 0) +
            (VitB12Pct.HasValue ? 1 : 0) + (VitEPct.HasValue ? 1 : 0) +
            (VitKPct.HasValue ? 1 : 0) +
            (CalciumMg.HasValue ? 1 : 0) + (IronMg.HasValue ? 1 : 0) +
            (PotassiumMg.HasValue ? 1 : 0) + (MagnesiumMg.HasValue ? 1 : 0) +
            (ZincMg.HasValue ? 1 : 0) + (PhosphorusMg.HasValue ? 1 : 0);
    }
}
