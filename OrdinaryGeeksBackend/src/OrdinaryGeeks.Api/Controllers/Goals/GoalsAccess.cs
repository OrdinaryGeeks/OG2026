using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Domain;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.Api.Controllers.Goals;

/// <summary>
/// Shared access checks and user-lookup helpers for the Goals controllers.
/// Visibility rule: you can read a goal (and its posts) if you participate in
/// it, or if it isn't private and you're an accepted friend of the owner.
/// </summary>
internal static class GoalsAccess
{
    public static Task<bool> IsParticipantAsync(GoalsDbContext db, Guid goalId, string userId, CancellationToken ct)
        => db.Participants.AsNoTracking().AnyAsync(p => p.GoalId == goalId && p.UserId == userId, ct);

    public static Task<bool> AreFriendsAsync(GoalsDbContext db, string a, string b, CancellationToken ct)
        => db.Friendships.AsNoTracking().AnyAsync(f => f.Status == "accepted" &&
            ((f.RequesterId == a && f.AddresseeId == b) || (f.RequesterId == b && f.AddresseeId == a)), ct);

    public static async Task<bool> CanViewGoalAsync(GoalsDbContext db, Goal goal, string userId, CancellationToken ct)
    {
        if (await IsParticipantAsync(db, goal.Id, userId, ct)) return true;
        if (goal.Visibility != "private" && await AreFriendsAsync(db, goal.OwnerId, userId, ct)) return true;
        return false;
    }

    /// <summary>Batch-resolve Identity users by id for display-name/email
    /// rendering. Lives in <c>dbo</c>, owned by AppDbContext — the section
    /// DbContext can't see it, so controllers inject AppDbContext too.</summary>
    public static async Task<Dictionary<string, ApplicationUser>> LookupUsersAsync(
        AppDbContext app, IEnumerable<string> ids, CancellationToken ct)
    {
        var set = ids.Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
        if (set.Count == 0) return new();
        return await app.Users.AsNoTracking()
            .Where(u => set.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, ct);
    }

    public static string MintInviteCode()
    {
        // 22-char URL-safe base64 ≈ 128 bits of entropy, padding stripped.
        var bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
