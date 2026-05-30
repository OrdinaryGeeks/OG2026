namespace OrdinaryGeeks.Goals.Domain;

/// <summary>
/// A comment on a <see cref="GoalUpdate"/>. Anyone who can see the update
/// (a participant of the goal, or a friend when the goal is friends-visible)
/// can comment.
/// </summary>
public class GoalComment
{
    public Guid Id { get; set; }
    public Guid UpdateId { get; set; }
    public string AuthorId { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    public GoalUpdate? Update { get; set; }
}
