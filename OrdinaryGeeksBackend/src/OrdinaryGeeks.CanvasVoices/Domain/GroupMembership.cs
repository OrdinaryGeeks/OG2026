namespace OrdinaryGeeks.CanvasVoices.Domain;

public class GroupMembership
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string UserId { get; set; } = "";
    // "admin" | "member" — admin can approve events, mint invites, manage
    // membership. Owner of the group always has admin role (seeded on
    // group create).
    public string Role { get; set; } = "member";
    public DateTime JoinedAt { get; set; }

    public Group? Group { get; set; }
}
