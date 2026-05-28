using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Persistence;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.PriceProof.Services;

/// <summary>
/// Wipes a user's PriceProof footprint when a platform admin deletes the
/// account. Removes the user's submissions, watchlist, notifications, and
/// reputation row. Items the user created (which are public crowdsourced
/// records) and their associated price history are left in place — those
/// are community goods, not user-owned data.
///
/// <para>PriceEntries submitted by the user ARE deleted. This intentionally
/// shifts the item's price history; an alternative would be to keep them
/// but null out <c>SubmittedByUserId</c>. We hard-delete to match the
/// general "the user is gone" expectation; ScrapeTargets and Items the
/// user created stay because they reference no user identity that another
/// reader would care about.</para>
/// </summary>
public class PriceProofUserDataPurger : IUserDataPurger
{
    private readonly PriceProofDbContext _db;

    public PriceProofUserDataPurger(PriceProofDbContext db)
    {
        _db = db;
    }

    public string SectionName => "PriceProof";

    public async Task<UserDataPurgeReport> PurgeAsync(
        string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("Watchlists", () => _db.Watchlists
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("NotificationDevices", () => _db.NotificationDevices
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("NotificationEvents", () => _db.NotificationEvents
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("PriceEntryReports", () => _db.PriceEntryReports
                .Where(x => x.ReportedByUserId == userId).ExecuteDeleteAsync(ct)),
            ("UserReputations", () => _db.UserReputations
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            // FakeSaleFlags reference price entries, not users directly.
            // Drop the user's price entries last so the flags (which CASCADE
            // off PriceEntryId in the SQL FK) clean up with them.
            ("PriceEntries", () => _db.PriceEntries
                .Where(x => x.SubmittedByUserId == userId).ExecuteDeleteAsync(ct)),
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
