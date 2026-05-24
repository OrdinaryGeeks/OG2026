using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.Api.Services;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Api.Controllers.Shared;

[ApiController]
[Route("api/me")]
[Authorize]
[Tags("Shared · Me")]
public class MeController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SectionProfileService _sections;

    public MeController(UserManager<ApplicationUser> userManager, SectionProfileService sections)
    {
        _userManager = userManager;
        _sections = sections;
    }

    [HttpGet]
    public async Task<ActionResult<object>> Get(CancellationToken ct)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var roles = await _userManager.GetRolesAsync(user);
        var profiles = await _sections.BuildAsync(user.Id, ct);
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
            profiles,
        };
    }
}
