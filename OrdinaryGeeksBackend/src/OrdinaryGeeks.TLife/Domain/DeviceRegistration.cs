namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// FCM device token registration for a TLife user. Mirrors the per-section
/// <c>DeviceRegistration</c> entities in Atelier and PriceProof — the push
/// pipeline needs a section-scoped lookup so a daily-summary push for TLife
/// goes only to that user's TLife-installed devices, not to all their FCM
/// tokens across the four apps.
///
/// <para>
/// One row per FCM token (unique index on <see cref="FcmToken"/>);
/// re-registering the same token updates <see cref="LastSeenAt"/> and
/// rebinds the <see cref="UserId"/> if the device signed into a new
/// account. Tokens are validated lazily by the push service — dead tokens
/// are dropped when FCM returns NOT_REGISTERED on send.
/// </para>
/// </summary>
public class DeviceRegistration
{
    public System.Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public string FcmToken { get; set; } = "";
    public string Platform { get; set; } = "";
    public System.DateTime CreatedAt { get; set; }
    public System.DateTime LastSeenAt { get; set; }
}
