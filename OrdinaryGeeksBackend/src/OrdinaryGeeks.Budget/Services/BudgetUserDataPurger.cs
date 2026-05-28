using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Budget.Persistence;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Budget.Services;

/// <summary>
/// Wipes every Budget row owned by a given user. Invoked by the platform
/// admin <c>/api/admin/users</c> delete flow. Must be idempotent and
/// best-effort — see architecture doc §3 "Platform Admin &amp; IUserDataPurger".
///
/// Because Budget data is stored as opaque doubly-encrypted blobs, this purger
/// cannot enumerate "how many incomes / bills / expenses were deleted" — it
/// reports counts of the encrypted artifacts removed (snapshot rows + capture
/// rows). The admin surface gets the row counts, not the contents.
/// </summary>
public class BudgetUserDataPurger : IUserDataPurger
{
    private readonly BudgetDbContext _db;
    private readonly ILogger<BudgetUserDataPurger> _log;

    public string SectionName => "Budget";

    public BudgetUserDataPurger(BudgetDbContext db, ILogger<BudgetUserDataPurger> log)
    {
        _db = db;
        _log = log;
    }

    public async Task<UserDataPurgeReport> PurgeAsync(string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        if (string.IsNullOrWhiteSpace(userId))
            return report;

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("Snapshots", () => _db.Snapshots
                .Where(s => s.UserId == userId).ExecuteDeleteAsync(ct)),
            ("Captures", () => _db.Captures
                .Where(c => c.UserId == userId).ExecuteDeleteAsync(ct)),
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
                _log.LogWarning(ex, "BudgetUserDataPurger: failure deleting {Table} for user {UserId}", name, userId);
                report.Warnings.Add($"{name}: {ex.Message}");
            }
        }

        return report;
    }
}
