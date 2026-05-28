using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.CanvasVoices.Persistence;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.CanvasVoices.Services;

/// <summary>
/// Wipes a user's Canvas Voices footprint. Removes their check-ins,
/// memberships in any group, and any groups they own (cascade clears
/// the group's other memberships). Device registrations go too.
/// </summary>
public class CanvasVoicesUserDataPurger : IUserDataPurger
{
    private readonly CanvasVoicesDbContext _db;

    public CanvasVoicesUserDataPurger(CanvasVoicesDbContext db)
    {
        _db = db;
    }

    public string SectionName => "CanvasVoices";

    public async Task<UserDataPurgeReport> PurgeAsync(
        string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("CheckIns", () => _db.CheckIns
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("GroupMemberships", () => _db.GroupMemberships
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("DeviceRegistrations", () => _db.DeviceRegistrations
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            // Owned groups cascade to their memberships via the FK
            // configured in CanvasVoicesDbContext.OnModelCreating.
            ("Groups (owned)", () => _db.Groups
                .Where(x => x.OwnerId == userId).ExecuteDeleteAsync(ct)),
        };

        foreach (var (name, del) in tables)
        {
            try
            {
                var n = await del();
                if (n > 0) report.ByTable[name] = n;
                report.RowsDeleted += n;
            }
            catch (Exception ex)
            {
                report.Warnings.Add($"{name}: {ex.Message}");
            }
        }

        return report;
    }
}
