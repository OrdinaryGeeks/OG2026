using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.Api.Services;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Api.Controllers.Shared;

[ApiController]
[Route("api/me/sections")]
[Authorize]
[Tags("Shared · Me")]
public class MeSectionsController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SectionProfileService _sections;

    public MeSectionsController(UserManager<ApplicationUser> userManager, SectionProfileService sections)
    {
        _userManager = userManager;
        _sections = sections;
    }

    public record EnableResponse(string Section, object? Profile);

    [HttpPost("{section}")]
    public async Task<ActionResult<EnableResponse>> Enable(string section, CancellationToken ct)
    {
        if (!SectionProfileService.IsValid(section))
            return BadRequest(new { message = $"Unknown section '{section}'." });

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var profile = await _sections.EnableAsync(user.Id, user.DisplayName ?? user.UserName ?? "Player", section, ct);
        return new EnableResponse(section, profile);
    }
}
