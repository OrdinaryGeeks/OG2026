using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace OrdinaryGeeks.Shared.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Returns the authenticated user's stable identifier (the Identity GUID).
    /// JWTs issued in this project carry it as both <c>sub</c> and <c>NameIdentifier</c>;
    /// we prefer <c>sub</c> and fall back to <c>NameIdentifier</c> for parity with
    /// any non-JWT pathway.
    /// </summary>
    public static string GetUserId(this ClaimsPrincipal principal)
    {
        var id = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User ID claim missing.");
        return id;
    }
}
