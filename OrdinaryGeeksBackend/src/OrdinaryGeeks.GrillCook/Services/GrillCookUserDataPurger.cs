using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GrillCook.Domain;
using OrdinaryGeeks.GrillCook.Persistence;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.GrillCook.Services;

/// <summary>
/// IUserDataPurger for the GrillCook section. Wired into the shared user-delete
/// pipeline so a "delete my account" request removes this section's rows too.
///
/// Deletes:
///   - All CookSessions for the user.
///   - All KnowledgeEntries the user authored (Source = User, UserId = X).
///
/// Does NOT touch:
///   - System seed entries (Source = System, UserId = null). They belong to no one.
/// </summary>
public class GrillCookUserDataPurger : IUserDataPurger
{
    private readonly GrillCookDbContext _db;

    public GrillCookUserDataPurger(GrillCookDbContext db) => _db = db;

    public string SectionName => "GrillCook";

    public async Task<UserDataPurgeReport> PurgeAsync(string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        if (string.IsNullOrWhiteSpace(userId))
            return report;

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("CookSessions", () => _db.CookSessions
                .Where(s => s.UserId == userId).ExecuteDeleteAsync(ct)),
            ("KnowledgeEntries", () => _db.KnowledgeEntries
                .Where(k => k.UserId == userId && k.Source == KnowledgeSource.User)
                .ExecuteDeleteAsync(ct)),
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
