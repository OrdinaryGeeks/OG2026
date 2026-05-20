using System.IdentityModel.Tokens.Jwt;
using OrdinaryGeeks.Arcade.Auth;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Arcade.Auth;

public interface ITokenIssuer
{
    (string Token, DateTime ExpiresAt) IssueSessionToken(ApplicationUser user, PlayerProfile profile);
    (string Token, DateTime ExpiresAt) IssueRoomToken(Guid playerId, Guid roomId);
    (string RawToken, DateTime ExpiresAt) IssueRefreshToken();
    string HashRefreshToken(string rawToken);
}

public sealed class TokenIssuer : ITokenIssuer
{
    private readonly ArcadeAuthOptions _opts;
    private readonly SigningCredentials _creds;

    public TokenIssuer(IOptions<ArcadeAuthOptions> opts)
    {
        _opts = opts.Value;
        if (string.IsNullOrWhiteSpace(_opts.SigningKey) || Encoding.UTF8.GetByteCount(_opts.SigningKey) < 32)
            throw new InvalidOperationException(
                "Arcade:Auth:SigningKey must be at least 32 bytes (256 bits). " +
                "Generate one with: openssl rand -base64 48");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.SigningKey));
        _creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }

    public (string Token, DateTime ExpiresAt) IssueSessionToken(ApplicationUser user, PlayerProfile profile)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_opts.AccessTokenLifetimeMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("n")),
            new("playerId", profile.Id.ToString()),
            new("displayName", profile.DisplayName),
        };
        if (profile.IsAdmin) claims.Add(new Claim(ClaimTypes.Role, "admin"));

        var token = new JwtSecurityToken(
            issuer: _opts.Issuer,
            audience: _opts.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: _creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public (string Token, DateTime ExpiresAt) IssueRoomToken(Guid playerId, Guid roomId)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_opts.RoomTokenLifetimeMinutes);

        var claims = new List<Claim>
        {
            new("playerId", playerId.ToString()),
            new("roomId", roomId.ToString()),
            new("scope", "room"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("n")),
        };

        var token = new JwtSecurityToken(
            issuer: _opts.Issuer,
            audience: _opts.Audience + ".room",
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: _creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public (string RawToken, DateTime ExpiresAt) IssueRefreshToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        var raw = Base64UrlEncode(bytes);
        var expires = DateTime.UtcNow.AddDays(_opts.RefreshTokenLifetimeDays);
        return (raw, expires);
    }

    public string HashRefreshToken(string rawToken)
    {
        Span<byte> hash = stackalloc byte[32];
        System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(rawToken), hash);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string Base64UrlEncode(ReadOnlySpan<byte> bytes)
    {
        var s = Convert.ToBase64String(bytes);
        return s.TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
