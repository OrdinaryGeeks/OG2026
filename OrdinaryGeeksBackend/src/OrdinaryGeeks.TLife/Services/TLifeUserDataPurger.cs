using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Wipes a user's TLife footprint when a platform admin deletes the
/// account. Covers every table in <see cref="TLifeDbContext"/> that keys
/// off the user (foods, workouts, meals, groups, mind/steeple/crossword
/// progress, progress photos, diary, device registrations).
///
/// <para>Groups owned by the user are deleted outright (cascade clears
/// their members + posts). Membership rows in OTHER users' groups are
/// only the rows that belong to the deleted user — the groups themselves
/// stay put. Same logic for steeple lessons, mind word lists, crossword
/// puzzles: those are admin-curated content and survive their author's
/// deletion (the <c>CreatedByUserId</c> column simply points to a stale
/// id afterwards).</para>
/// </summary>
public class TLifeUserDataPurger : IUserDataPurger
{
    private readonly TLifeDbContext _db;
    private readonly IObjectStorage _storage;

    public TLifeUserDataPurger(TLifeDbContext db, IObjectStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public string SectionName => "TLife";

    public async Task<UserDataPurgeReport> PurgeAsync(
        string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        // ── R2-backed: progress photos ──────────────────────────────────
        // Fetch the object keys before deleting the rows so we can clean
        // up R2 too. Best-effort on R2 — orphans are recoverable.
        var photoKeys = await _db.ProgressPhotos.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.ObjectKey)
            .ToListAsync(ct);
        foreach (var key in photoKeys)
        {
            try
            {
                await _storage.DeleteAsync(key, ct);
                report.ObjectsDeleted++;
            }
            catch (Exception ex)
            {
                report.Warnings.Add($"R2 delete failed for {key}: {ex.Message}");
            }
        }

        // ── Bulk DB deletes ─────────────────────────────────────────────
        // ExecuteDeleteAsync issues a single SQL DELETE per table — no
        // EF tracking, no N round-trips.

        var tables = new (string name, Func<Task<int>> del)[]
        {
            ("ProgressPhotos", () => _db.ProgressPhotos
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("DiaryEntries", () => _db.DiaryEntries
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("UserFoodItems", () => _db.UserFoodItems
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("Exercises", () => _db.Exercises
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("WorkoutSessions", () => _db.WorkoutSessions
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("LiveExerciseSegments", () => _db.LiveExerciseSegments
                .Where(s => _db.LiveWorkoutSessions
                    .Where(w => w.UserId == userId)
                    .Select(w => w.Id)
                    .Contains(s.LiveWorkoutSessionId))
                .ExecuteDeleteAsync(ct)),
            ("LiveWorkoutSessions", () => _db.LiveWorkoutSessions
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("Meals", () => _db.Meals
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("UserMealPlans", () => _db.UserMealPlans
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("GroceryLists", () => _db.GroceryLists
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("DeviceRegistrations", () => _db.DeviceRegistrations
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            // Accountability groups: drop ones the user owns; cascade
            // clears their members, posts, comments, cheers, chat msgs,
            // and join requests. Then drop the user's own memberships /
            // join requests / posts authored in other groups.
            ("AccountabilityGroups (owned)", () => _db.Groups
                .Where(x => x.OwnerId == userId).ExecuteDeleteAsync(ct)),
            ("GroupMemberships", () => _db.GroupMemberships
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("GroupJoinRequests", () => _db.GroupJoinRequests
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("GroupPosts (authored)", () => _db.GroupPosts
                .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("GroupPostComments", () => _db.GroupPostComments
                .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("GroupPostCheers", () => _db.GroupPostCheers
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("GroupChatMessages", () => _db.GroupChatMessages
                .Where(x => x.AuthorId == userId).ExecuteDeleteAsync(ct)),
            ("GroupReports (filed)", () => _db.GroupReports
                .Where(x => x.ReporterId == userId).ExecuteDeleteAsync(ct)),
            ("UserBlocks (by user)", () => _db.UserBlocks
                .Where(x => x.BlockerId == userId).ExecuteDeleteAsync(ct)),
            ("SteepleEnrollments", () => _db.SteepleEnrollments
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("SteepleLessonProgress", () => _db.SteepleLessonProgress
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("MindCompletions", () => _db.MindCompletions
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("CrosswordCompletions", () => _db.CrosswordCompletions
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
            ("CrosswordDrafts", () => _db.CrosswordDrafts
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct)),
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
