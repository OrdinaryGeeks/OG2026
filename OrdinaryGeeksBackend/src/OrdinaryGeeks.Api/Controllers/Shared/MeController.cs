using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Api.Controllers.Shared;

[ApiController]
[Route("api/me")]
[Authorize]
[Tags("Shared · Me")]
public class MeController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;

    public MeController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<object>> Get()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var roles = await _userManager.GetRolesAsync(user);
        return new
        {
            user = new
            {
                id = user.Id,
                email = user.Email,
                displayName = user.DisplayName,
                roles,
                createdAt = user.CreatedAt,
                lastLoginAt = user.LastLoginAt,
            },
            profiles = new Dictionary<string, object?>(),
        };
    }
}
