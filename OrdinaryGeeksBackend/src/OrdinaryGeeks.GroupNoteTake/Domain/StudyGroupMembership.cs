namespace OrdinaryGeeks.GroupNoteTake.Domain;

/// <summary>
/// Join row linking an Identity user to a <see cref="StudyGroup"/>. One
/// row per (UserId, GroupId) pair. The creator of a group also gets a
/// membership row with <see cref="Role"/> = "owner" at create time, so
/// authorization checks only have to look at this table.
/// </summary>
public class StudyGroupMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    /// <summary>ApplicationUser.Id (nvarchar(450)).</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Display name captured at join time so list views don't need to join AspNetUsers.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>"owner" | "member". Authorization keys off this for destructive ops.</summary>
    public string Role { get; set; } = "member";

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
