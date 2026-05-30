namespace OrdinaryGeeks.Goals.Domain;

/// <summary>
/// A directed friend request that becomes a mutual friendship once accepted.
/// <see cref="RequesterId"/> sent it; <see cref="AddresseeId"/> acts on it.
/// "My friends" = accepted rows where I am either side. The unique index on
/// (Requester, Addressee) stops duplicate outgoing requests; the controller
/// also collapses a reverse-direction request into an accept.
/// </summary>
public class Friendship
{
    public Guid Id { get; set; }
    public string RequesterId { get; set; } = "";
    public string AddresseeId { get; set; } = "";

    // "pending" | "accepted"
    public string Status { get; set; } = "pending";

    public DateTime CreatedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
}
