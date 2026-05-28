using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.VersusConnect.Persistence;

namespace OrdinaryGeeks.VersusConnect.Services;

/// <summary>
/// Wipes a user's VersusConnect footprint when a platform admin deletes
/// the account. Removes the user's profile row, ratings they wrote,
/// signups, friendships, push devices, and their avatar in R2.
///
/// <para>Events hosted by the deleted user are kept but the host id is
/// not nulled — instead, the host's profile row is gone, so the SectionProfile
/// resolver returns "(deleted player)" naturally. The signed-up attendees
/// still see what they joined. Cancelling the events on purge would be
/// surprising to attendees who may still want the meetup.</para>
/// </summary>
public class VersusConnectUserDataPurger : IUserDataPurger
{
    private readonly VersusConnectDbContext _db;
    private readonly IObjectStorage _storage;

    public VersusConnectUserDataPurger(VersusConnectDbContext db, IObjectStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public string SectionName => "VersusConnect";

    public async Task<UserDataPurgeReport> PurgeAsync(string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        // Avatar first so a later DB failure doesn't leave a dangling row
        // pointing at an R2 key we already deleted.
        var profile = await _db.PlayerProfiles.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (profile?.AvatarObjectKey is { } key)
        {
            try
            {
                await _storage.DeleteAsync(key, ct);
                report.ObjectsDeleted++;
            }
            catch (Exception ex)
            {
                report.Warnings.Add($"avatar {key}: {ex.Message}");
            }
        }

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("Signups", () => _db.Signups.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("PlayerRatings_Authored", () => _db.PlayerRatings.Where(x => x.RaterUserId == userId).ExecuteDeleteAsync(ct)),
            ("PlayerRatings_About", () => _db.PlayerRatings.Where(x => x.RatedUserId == userId).ExecuteDeleteAsync(ct)),
            ("EventRatings", () => _db.EventRatings.Where(x => x.RaterUserId == userId).ExecuteDeleteAsync(ct)),
            ("Friendships", () => _db.Friendships
                .Where(x => x.RequesterUserId == userId || x.AddresseeUserId == userId).ExecuteDeleteAsync(ct)),
            ("PushDevices", () => _db.PushDevices.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("PlayerReputations", () => _db.PlayerReputations.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("PlayerProfiles", () => _db.PlayerProfiles.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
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
