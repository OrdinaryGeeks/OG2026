namespace OrdinaryGeeks.Goals.Domain;

/// <summary>
/// A user's membership in a goal. The owner always has an "owner" row seeded
/// on create; everyone else who joins a group goal is a "member". One row per
/// (goal, user) — the unique index stops a double-add when a user re-accepts
/// an invite.
/// </summary>
public class GoalParticipant
{
    public Guid Id { get; set; }
    public Guid GoalId { get; set; }
    public string UserId { get; set; } = "";

    // "owner" | "member"
    public string Role { get; set; } = "member";
    public DateTime JoinedAt { get; set; }

    public Goal? Goal { get; set; }
}
