namespace OrdinaryGeeks.CanvasVoices.Domain;

/// <summary>
/// FCM device-token registration scoped to the CanvasVoices section.
/// Mirrors the per-section <c>DeviceRegistration</c> in Atelier, PriceProof,
/// and TLife so the push pipeline can target only the user's
/// CanvasVoices-installed devices (e.g. "your event proposal was approved"
/// shouldn't land on their fitness phone).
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
