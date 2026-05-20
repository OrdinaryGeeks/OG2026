using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using OrdinaryGeeks.Shared.Identity;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Issues signed JWTs for authenticated users. The shared secret comes from
/// <c>Jwt:Key</c> in configuration; rotate it whenever you suspect a leak,
/// which will instantly invalidate every outstanding token.
/// </summary>
public class JwtTokenService
{
    private readonly IConfiguration _config;
    private readonly UserManager<ApplicationUser> _userManager;

    public JwtTokenService(IConfiguration config,
        UserManager<ApplicationUser> userManager)
    {
        _config = config;
        _userManager = userManager;
    }

    public async Task<(string token, DateTime expiresAt)> CreateAsync(
        ApplicationUser user)
    {
        var jwt = _config.GetSection("Jwt");
        var secret = jwt["Key"]
            ?? throw new InvalidOperationException("Jwt:Key not configured");
        if (secret.Length < 32)
            throw new InvalidOperationException(
                "Jwt:Key must be at least 32 characters.");

        var days = int.TryParse(jwt["ExpirationDays"], out var d) ? d : 30;
        var expires = DateTime.UtcNow.AddDays(days);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, user.Id),
        };
        if (!string.IsNullOrEmpty(user.UserName))
            claims.Add(new Claim(ClaimTypes.Name, user.UserName));

        // Add role claims so [Authorize(Roles="Admin")] works
        foreach (var role in await _userManager.GetRolesAsync(user))
            claims.Add(new Claim(ClaimTypes.Role, role));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        return (tokenString, expires);
    }
}
