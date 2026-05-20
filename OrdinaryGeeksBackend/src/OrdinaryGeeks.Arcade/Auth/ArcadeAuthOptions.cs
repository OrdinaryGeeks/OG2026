namespace OrdinaryGeeks.Arcade.Auth;

/// <summary>
/// Arcade-specific auth knobs that extend the shared JWT issuer:
/// room-token lifetime (short-lived MP room JWTs) and refresh-token lifetime.
/// Bound from configuration: Arcade:Auth.
/// </summary>
public class ArcadeAuthOptions
{
    public const string SectionName = "Arcade:Auth";

    public string Issuer { get; set; } = "ordinarygeeks";
    public string Audience { get; set; } = "ordinarygeeks";
    public string SigningKey { get; set; } = "";
    public int AccessTokenLifetimeMinutes { get; set; } = 60;
    public int RoomTokenLifetimeMinutes { get; set; } = 240;
    public int RefreshTokenLifetimeDays { get; set; } = 30;
}
