namespace OrdinaryGeeks.CanvasVoices.Domain;

/// <summary>
/// Something that happened (or will happen) at a Location — a rally, a
/// canvass shift, a constituent meeting, a notable observation. Members
/// propose; admins approve or reject. Status transitions are one-way:
/// pending → approved/rejected. Re-proposing requires a new row so the
/// audit trail (proposer + decider + decision time) stays clean.
/// </summary>
public class CanvasEvent
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Guid LocationId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime OccurredAt { get; set; }
    // "pending" | "approved" | "rejected"
    public string Status { get; set; } = "pending";
    public string ProposedByUserId { get; set; } = "";
    public string? DecidedByUserId { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecisionNote { get; set; }
    public DateTime CreatedAt { get; set; }

    public Group? Group { get; set; }
    public Location? Location { get; set; }
}
