namespace OrdinaryGeeks.GroupNoteTake.Domain;

/// <summary>
/// A class/cohort whose members share notes, questions, quiz alerts, and
/// assignment-change pings. Modeled after a real-life classroom or study
/// group: one creator, N joiners (via <see cref="StudyGroupMembership"/>),
/// and every collaborative artifact in the section is keyed on a
/// <c>GroupId</c>.
///
/// "StudyGroup" instead of just "Group" because EF Core sees <c>Group</c>
/// as a reserved word in some LINQ extensions and the disambiguation is
/// cheap.
/// </summary>
public class StudyGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Display name, e.g. "BIO-201 Spring '26" or "Mrs. Patel period 4".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Short opaque code (8-10 chars) members type into the mobile/web client to
    /// join the group. Unique. Cheaper UX than emailing invite links for the MVP.
    /// </summary>
    public string JoinCode { get; set; } = string.Empty;

    /// <summary>Identity user who created the group. Also implicitly an owner-role member.</summary>
    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
