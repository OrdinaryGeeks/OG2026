using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Atelier.Services;

/// <summary>
/// Wipes a user's Atelier footprint when a platform admin deletes the
/// account. Two dimensions to clean: the user-as-client (bookings,
/// subscriptions, reviews they wrote) and the user-as-vendor (any Vendor
/// row they own, which cascades to its services / schedule / time-off).
/// Refresh tokens and device registrations are dropped on both paths.
///
/// <para>Reviews <em>received</em> by other vendors that this user wrote
/// are deleted. Reviews of THIS user (as a vendor) — well, the vendor
/// row goes away, and the reviews FK to ServiceId cascades. So they're
/// covered.</para>
/// </summary>
public class AtelierUserDataPurger : IUserDataPurger
{
    private readonly AtelierDbContext _db;

    public AtelierUserDataPurger(AtelierDbContext db)
    {
        _db = db;
    }

    public string SectionName => "Atelier";

    public async Task<UserDataPurgeReport> PurgeAsync(
        string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("Reviews (authored)", () => _db.Reviews
                .Where(x => x.ClientId == userId).ExecuteDeleteAsync(ct)),
            ("Bookings", () => _db.Bookings
                .Where(x => x.ClientId == userId).ExecuteDeleteAsync(ct)),
            ("Subscriptions", () => _db.Subscriptions
                .Where(x => x.ClientId == userId).ExecuteDeleteAsync(ct)),
            ("CalendarSecrets", () => _db.CalendarSecrets
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("RefreshTokens", () => _db.RefreshTokens
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("DeviceRegistrations", () => _db.DeviceRegistrations
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            // Vendors the user owns. Services / schedule rules / time-off
            // cascade off VendorId (see Vendor.HasMany(s => s.Services)
            // OnDelete(Cascade) in AtelierDbContext); reviews referencing
            // those services follow.
            ("Vendors (owned)", () => _db.Vendors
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
