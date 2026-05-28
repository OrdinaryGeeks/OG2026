using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.ShuffleUp.Persistence;

namespace OrdinaryGeeks.ShuffleUp.Services;

/// <summary>Removes a user's ShuffleUp footprint (chip wallet + hand history) when
/// a platform admin deletes the account. No object storage to clean up. Idempotent.</summary>
public class ShuffleUpUserDataPurger : IUserDataPurger
{
    private readonly ShuffleUpDbContext _db;

    public ShuffleUpUserDataPurger(ShuffleUpDbContext db) => _db = db;

    public string SectionName => "ShuffleUp";

    public async Task<UserDataPurgeReport> PurgeAsync(string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("HandResults", () => _db.HandResults.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("SpadesGameResults", () => _db.SpadesGameResults.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("HeartsGameResults", () => _db.HeartsGameResults.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("GinRummyGameResults", () => _db.GinRummyGameResults.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("PokerGameResults", () => _db.PokerGameResults.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("Wallets", () => _db.Wallets.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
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
