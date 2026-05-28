using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.Wardrobe.Persistence;

namespace OrdinaryGeeks.Wardrobe.Services;

/// <summary>
/// Wipes a user's wardrobe footprint when a platform admin deletes the
/// account. Two tables: <c>GarmentPhotos</c> (with R2-backed JPEG/PNG
/// bytes) and <c>WardrobeBackups</c> (the JSON blob the mobile app
/// uploads).
/// </summary>
public class WardrobeUserDataPurger : IUserDataPurger
{
    private readonly WardrobeDbContext _db;
    private readonly IObjectStorage _storage;

    public WardrobeUserDataPurger(WardrobeDbContext db, IObjectStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public string SectionName => "Wardrobe";

    public async Task<UserDataPurgeReport> PurgeAsync(
        string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        var photoKeys = await _db.GarmentPhotos.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.ObjectKey)
            .ToListAsync(ct);
        foreach (var key in photoKeys)
        {
            try
            {
                await _storage.DeleteAsync(key, ct);
                report.ObjectsDeleted++;
            }
            catch (Exception ex)
            {
                report.Warnings.Add($"R2 delete failed for {key}: {ex.Message}");
            }
        }

        try
        {
            var n = await _db.GarmentPhotos
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
            if (n > 0) report.ByTable["GarmentPhotos"] = n;
            report.RowsDeleted += n;
        }
        catch (Exception ex)
        {
            report.Warnings.Add($"GarmentPhotos: {ex.Message}");
        }

        try
        {
            var n = await _db.WardrobeBackups
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
            if (n > 0) report.ByTable["WardrobeBackups"] = n;
            report.RowsDeleted += n;
        }
        catch (Exception ex)
        {
            report.Warnings.Add($"WardrobeBackups: {ex.Message}");
        }

        return report;
    }
}
