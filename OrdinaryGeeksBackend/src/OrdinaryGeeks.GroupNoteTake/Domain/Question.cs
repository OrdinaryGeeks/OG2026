namespace OrdinaryGeeks.GroupNoteTake.Domain;

/// <summary>
/// Free-form question posted to a group. Other members can leave a
/// <see cref="QuestionReply"/>. There is no "accepted answer" concept in
/// the MVP - the thread is just a flat list of replies ordered by time.
/// </summary>
public class Question
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroupId { get; set; }

    public string AuthorId { get; set; } = string.Empty;
    public string AuthorDisplayName { get; set; } = string.Empty;

    public string? ClassName { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
