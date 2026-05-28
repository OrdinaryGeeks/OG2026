namespace OrdinaryGeeks.GroupNoteTake.Domain;

/// <summary>
/// A shared note. The whole group can read it. Only the author can edit
/// or delete it (or a group owner — see <c>NotesController</c>).
/// </summary>
public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    public string AuthorId { get; set; } = string.Empty;
    public string AuthorDisplayName { get; set; } = string.Empty;

    /// <summary>Optional class/subject tag, e.g. "Calculus", "AP US History".</summary>
    public string? ClassName { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>Plain text or markdown - rendering is the client's call.</summary>
    public string Body { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
