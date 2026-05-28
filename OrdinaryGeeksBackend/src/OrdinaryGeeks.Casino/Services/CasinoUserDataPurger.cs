using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Casino.Persistence;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Casino.Services;

/// <summary>
/// Wipes every Casino row owned by a given user. Invoked by the platform
/// admin <c>/api/admin/users</c> delete flow. Idempotent and best-effort —
/// see architecture doc §3 "Platform Admin &amp; IUserDataPurger".
///
/// Events are deleted before Sessions; the cascade FK would handle the
/// Session-keyed events, but we delete by <c>UserId</c> directly so the
/// purger is self-contained and idempotent for unknown users.
/// </summary>
public class CasinoUserDataPurger : IUserDataPurger
{
    private readonly CasinoDbContext _db;
    private readonly ILogger<CasinoUserDataPurger> _log;

    public string SectionName => "Casino";

    public CasinoUserDataPurger(CasinoDbContext db, ILogger<CasinoUserDataPurger> log)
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
            ("Events", () => _db.Events
                .Where(e => e.UserId == userId).ExecuteDeleteAsync(ct)),
            ("Sessions", () => _db.Sessions
                .Where(s => s.UserId == userId).ExecuteDeleteAsync(ct)),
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
                _log.LogWarning(ex, "CasinoUserDataPurger: failure deleting {Table} for user {UserId}", name, userId);
                report.Warnings.Add($"{name}: {ex.Message}");
            }
        }

        return report;
    }
}
