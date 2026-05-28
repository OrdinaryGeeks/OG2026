namespace OrdinaryGeeks.GroupNoteTake.Domain;

/// <summary>
/// FCM device token for a user. Push fan-out (quiz alerts, assignment
/// updates) reads this table per group: for each member, send to every
/// registered token. <c>FcmToken</c> is unique so a token only ever sends
/// once even if a user re-registered.
///
/// Same shape as the per-section device tables in TLife / Atelier /
/// PriceProof / CanvasVoices - architecture doc §3 FCM.
/// </summary>
public class DeviceRegistration
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public string FcmToken { get; set; } = string.Empty;

    /// <summary>"ios" | "android" | "web" - informational only.</summary>
    public string Platform { get; set; } = "android";

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}
