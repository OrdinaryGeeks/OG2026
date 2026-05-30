namespace OrdinaryGeeks.Goals.Domain;

/// <summary>
/// FCM device-token registration scoped to the Goals section. Mirrors the
/// per-section <c>DeviceRegistration</c> in CanvasVoices, Atelier, PriceProof,
/// and TLife. The endpoints exist (and the purger cleans these up) so push can
/// be turned on later without a schema change — no sending is wired yet.
/// </summary>
public class DeviceRegistration
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public string FcmToken { get; set; } = "";
    public string Platform { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
}
