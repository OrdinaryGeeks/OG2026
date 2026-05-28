namespace OrdinaryGeeks.GroupNoteTake.Domain;

/// <summary>
/// "Hey you missed class - here's what changed about the homework" ping.
/// The change-type discriminator drives how clients format the headline,
/// e.g. "Due date moved" vs "Scope changed".
/// </summary>
public class AssignmentUpdate
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    public string AuthorId { get; set; } = string.Empty;
    public string AuthorDisplayName { get; set; } = string.Empty;

    public string ClassName { get; set; } = string.Empty;

    public string AssignmentName { get; set; } = string.Empty;

    /// <summary>"due_date" | "scope" | "other" - kept loose so clients can add new categories without a DB migration.</summary>
    public string ChangeType { get; set; } = "other";

    /// <summary>Free-text description of what changed.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Set when ChangeType == "due_date". The new due date.</summary>
    public DateTime? NewDueDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
