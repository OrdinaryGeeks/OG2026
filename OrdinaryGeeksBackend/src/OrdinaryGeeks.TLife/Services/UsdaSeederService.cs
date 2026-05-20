using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Reads the vendored USDA Branded Foods CSV
/// (<c>data/usda/branded_foods_curated.csv</c>) and upserts rows into
/// <see cref="GlobalFoodItem"/> using the same dedup-by-(Name,Brand) logic
/// as the existing admin bulk-import endpoint. Shared by the admin HTTP
/// endpoint and the <c>seed-usda</c> CLI command so they behave identically.
///
/// <para>
/// Idempotent: re-running rewrites nutrition/serving for matched rows and
/// inserts only previously-unseen names. Safe to invoke after a partial run.
/// </para>
/// </summary>
public class UsdaSeederService
{
    private readonly TLifeDbContext _db;
    private readonly ILogger<UsdaSeederService> _log;

    public UsdaSeederService(TLifeDbContext db, ILogger<UsdaSeederService> log)
    {
        _db = db;
        _log = log;
    }

    public async Task<BulkImportResult> RunAsync(
        string csvPath,
        string? curatedByUserId,
        CancellationToken ct = default)
    {
        if (!File.Exists(csvPath))
            throw new FileNotFoundException(
                $"Curated USDA CSV not found at '{csvPath}'. " +
                $"Run `prepare-usda` to generate it (see data/usda/README.md).",
                csvPath);

        _log.LogInformation("USDA seed: reading {Path}", csvPath);

        using var stream = File.OpenRead(csvPath);
        using var reader = new StreamReader(stream);
        var items = UsdaCsvParser.Parse(reader).ToList();
        _log.LogInformation("USDA seed: parsed {Count} rows", items.Count);

        if (items.Count == 0)
        {
            _log.LogWarning("USDA seed: CSV had no data rows — nothing to import.");
            return new BulkImportResult();
        }

        // Pull every existing global food once, keyed on (lower(Name),
        // lower(Brand)). The set is small relative to the import (~5-20k rows),
        // so a single in-memory snapshot beats a per-row roundtrip.
        var existing = await _db.GlobalFoodItems
            .ToDictionaryAsync(
                g => Key(g.Name, g.Brand),
                g => g,
                ct);

        var result = new BulkImportResult();
        var batch = 0;
        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            var key = Key(item.Name, item.Brand);
            if (existing.TryGetValue(key, out var row))
            {
                row.ServingSize = item.ServingSize;
                row.ServingUnit = item.ServingUnit;
                row.Nutrition = item.Nutrition;
                row.UpdatedAt = DateTime.UtcNow;
                result.Updated++;
            }
            else
            {
                var fresh = new GlobalFoodItem
                {
                    Name = item.Name,
                    Brand = item.Brand,
                    ServingSize = item.ServingSize,
                    ServingUnit = item.ServingUnit,
                    Nutrition = item.Nutrition,
                    CuratedByUserId = curatedByUserId,
                    IsPublished = true,
                };
                _db.GlobalFoodItems.Add(fresh);
                existing[key] = fresh;
                result.Created++;
            }

            // Flush in chunks so we don't hold ~20k tracked entities in
            // a single SaveChangesAsync call (which gets slow and chatty).
            if (++batch % 1000 == 0)
            {
                await _db.SaveChangesAsync(ct);
                _log.LogInformation(
                    "USDA seed: progress {Done}/{Total} (created={Created}, updated={Updated})",
                    batch, items.Count, result.Created, result.Updated);
            }
        }

        await _db.SaveChangesAsync(ct);
        _log.LogInformation(
            "USDA seed: done. created={Created}, updated={Updated}",
            result.Created, result.Updated);
        return result;
    }

    private static string Key(string name, string brand) =>
        $"{name.Trim().ToLowerInvariant()}||{brand.Trim().ToLowerInvariant()}";
}
