using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace OrdinaryGeeks.Atelier.Services;

/// <summary>
/// Reads the current user's Identity id (string) from JWT claims.
/// Returns null when unauthenticated.
/// </summary>
public class CurrentUserAccessor
{
    private readonly IHttpContextAccessor _ctx;

    public CurrentUserAccessor(IHttpContextAccessor ctx)
    {
        _ctx = ctx;
    }

    public string? UserId =>
        _ctx.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    public bool TryGetUserId(out string userId)
    {
        userId = UserId ?? string.Empty;
        return !string.IsNullOrEmpty(userId);
    }
}
