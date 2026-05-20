namespace OrdinaryGeeks.Shared.Auth;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ordinarygeeks";
    public string Audience { get; set; } = "ordinarygeeks";
    public string SigningKey { get; set; } = "";
    public int AccessTokenLifetimeMinutes { get; set; } = 60;
}
