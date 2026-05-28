using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.GroupNoteTake.Persistence;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.GroupNoteTake.Services;

/// <summary>
/// Wipes every GroupNoteTake row owned by a given user. Invoked by the
/// platform admin <c>/api/admin/users</c> delete flow. Idempotent +
/// best-effort per architecture doc §3.
///
/// <para>
/// Semantics:
/// <list type="bullet">
///   <item>Memberships, device registrations, notes/questions/replies/alerts/updates
///   authored by the user are deleted outright.</item>
///   <item>Groups the user CREATED are NOT cascade-deleted - other members may
///   still be using them. The group rows stay; their <c>CreatedByUserId</c>
///   becomes a dangling string. A future "transfer ownership" or
///   "promote first member" job can reclaim them.</item>
/// </list>
/// </para>
/// </summary>
public class GroupNoteTakeUserDataPurger : IUserDataPurger
{
    private readonly GroupNoteTakeDbContext _db;
    private readonly ILogger<GroupNoteTakeUserDataPurger> _log;

    public string SectionName => "GroupNoteTake";

    public GroupNoteTakeUserDataPurger(
        GroupNoteTakeDbContext db,
        ILogger<GroupNoteTakeUserDataPurger> log)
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
            ("Memberships",         () => _db.Memberships         .Where(x => x.UserId   == userId).ExecuteDeleteAsync(ct)),
            ("DeviceRegistrations", () => _db.DeviceRegistrations .Where(x => x.UserId   == userId).ExecuteDeleteAsync(ct)),
            ("QuestionReplies",     () => _db.QuestionReplies     .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("Questions",           () => _db.Questions           .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("Notes",               () => _db.Notes               .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("QuizAlerts",          () => _db.QuizAlerts          .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("AssignmentUpdates",   () => _db.AssignmentUpdates   .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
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
                _log.LogWarning(ex,
                    "GroupNoteTakeUserDataPurger: failure deleting {Table} for user {UserId}",
                    name, userId);
                report.Warnings.Add($"{name}: {ex.Message}");
            }
        }

        return report;
    }
}
