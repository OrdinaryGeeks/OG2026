using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GroupNoteTake.Domain;
using OrdinaryGeeks.GroupNoteTake.Persistence;

namespace OrdinaryGeeks.GroupNoteTake.Services;

/// <summary>
/// One place that knows "is user X allowed to see / mutate group Y".
/// Controllers call this instead of duplicating the membership lookup
/// in every handler. Returns the membership row (with role) so callers
/// can decide if they need owner-level access (e.g. delete a group).
/// </summary>
public class GroupAccessService
{
    private readonly GroupNoteTakeDbContext _db;

    public GroupAccessService(GroupNoteTakeDbContext db) => _db = db;

    public Task<StudyGroupMembership?> GetMembershipAsync(
        Guid groupId, string userId, CancellationToken ct) =>
        _db.Memberships.AsNoTracking()
            .FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    /// <summary>True iff the user is in the group at all (any role).</summary>
    public async Task<bool> IsMemberAsync(Guid groupId, string userId, CancellationToken ct) =>
        (await GetMembershipAsync(groupId, userId, ct)) is not null;

    /// <summary>Groups the user belongs to, newest first - used by the list endpoint.</summary>
    public IQueryable<StudyGroup> QueryMyGroups(string userId) =>
        from m in _db.Memberships.AsNoTracking()
        join g in _db.Groups.AsNoTracking() on m.GroupId equals g.Id
        where m.UserId == userId
        orderby g.CreatedAt descending
        select g;

    /// <summary>
    /// Generates a join code with the requested character length using base32
    /// (Crockford-flavored, no easily-confused chars). Caller is responsible
    /// for retrying on the (very rare) unique-index collision.
    /// </summary>
    public static string NewJoinCode(int length = 8)
    {
        const string alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";
        var bytes = new byte[length];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        var sb = new System.Text.StringBuilder(length);
        for (int i = 0; i < length; i++)
            sb.Append(alphabet[bytes[i] % alphabet.Length]);
        return sb.ToString();
    }
}
