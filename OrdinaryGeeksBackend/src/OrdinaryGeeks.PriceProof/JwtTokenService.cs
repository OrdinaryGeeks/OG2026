using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.PriceProof.Auth;

public class JwtSettings
{
    public string Issuer { get; set; } = "priceproof";
    public string Audience { get; set; } = "priceproof-clients";
    public string SigningKey { get; set; } = null!;
    public int ExpiresMinutes { get; set; } = 60 * 24 * 7; // 1 week
}

public class JwtTokenService
{
    private readonly JwtSettings _settings;
    public JwtTokenService(JwtSettings settings) { _settings = settings; }

    public (string token, DateTime expiresAt) Issue(ApplicationUser user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new("displayName", user.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var expires = DateTime.UtcNow.AddMinutes(_settings.ExpiresMinutes);
        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this System.Security.Claims.ClaimsPrincipal principal)
    {
        var id = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User ID claim missing.");
        return id;
    }
}
