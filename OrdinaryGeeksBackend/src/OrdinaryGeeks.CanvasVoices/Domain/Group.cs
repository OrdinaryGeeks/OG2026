namespace OrdinaryGeeks.CanvasVoices.Domain;

/// <summary>
/// A canvas-voices group — typically a campaign, advocacy org, or research
/// cohort. The owner is always an admin; additional admins are managed
/// through <see cref="GroupMembership.Role"/>. Visibility is either
/// <c>public</c> (discoverable in the directory, anyone may join) or
/// <c>private</c> (joinable only via invite code).
/// </summary>
public class Group
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string Visibility { get; set; } = "private";
    // Opaque short token used for invite links. Always set so admins can
    // share a link even for public groups; rotates when an admin chooses
    // "revoke invite" so previously-shared links stop working.
    public string InviteCode { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
