using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;

namespace OrdinaryGeeks.Goals.Services;

/// <summary>
/// Wipes a user's Goals footprint when a platform admin deletes them: their
/// comments, update photos (with best-effort R2 deletes), updates,
/// participations, friendships (either side), device tokens, and any goals
/// they own (cascade clears those goals' participants/updates/photos/comments).
/// Photos under owned goals are reaped from R2 before the cascade drops the rows.
/// </summary>
public class GoalsUserDataPurger : IUserDataPurger
{
    private readonly GoalsDbContext _db;
    private readonly IObjectStorage _storage;

    public GoalsUserDataPurger(GoalsDbContext db, IObjectStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public string SectionName => "Goals";

    public async Task<UserDataPurgeReport> PurgeAsync(string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        // Gather every R2 key this user is responsible for: photos they
        // uploaded, plus photos hanging off goals they own (those rows
        // cascade-delete below, so collect their keys first).
        var ownedGoalIds = await _db.Goals.AsNoTracking()
            .Where(g => g.OwnerId == userId).Select(g => g.Id).ToListAsync(ct);

        var keys = await _db.UpdatePhotos.AsNoTracking()
            .Where(p => p.UserId == userId
                || _db.Updates.Any(u => u.Id == p.UpdateId && ownedGoalIds.Contains(u.GoalId)))
            .Select(p => p.ObjectKey)
            .ToListAsync(ct);

        foreach (var key in keys.Distinct())
        {
            try
            {
                await _storage.DeleteAsync(key, ct);
                report.ObjectsDeleted++;
            }
            catch (Exception ex)
            {
                report.Warnings.Add($"R2 {key}: {ex.Message}");
            }
        }

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("Comments", () => _db.Comments
                .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("UpdatePhotos", () => _db.UpdatePhotos
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("Updates", () => _db.Updates
                .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("Participants", () => _db.Participants
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("Friendships", () => _db.Friendships
                .Where(x => x.RequesterId == userId || x.AddresseeId == userId).ExecuteDeleteAsync(ct)),
            ("DeviceRegistrations", () => _db.DeviceRegistrations
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            // Owned goals cascade to their participants/updates/photos/comments
            // via the FKs configured in GoalsDbContext.OnModelCreating.
            ("Goals (owned)", () => _db.Goals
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
