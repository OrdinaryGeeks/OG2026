namespace OrdinaryGeeks.Goals.Domain;

/// <summary>
/// A post on a goal — a progress update. Authored by any participant. Can
/// carry zero or more <see cref="GoalUpdatePhoto"/> children and accrue
/// <see cref="GoalComment"/>s.
/// </summary>
public class GoalUpdate
{
    public Guid Id { get; set; }
    public Guid GoalId { get; set; }
    public string AuthorId { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    public Goal? Goal { get; set; }
}
