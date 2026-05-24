using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.Api.Services;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Api.Controllers.Shared;

[ApiController]
[Route("api/auth")]
[Tags("Shared · Auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenService _tokenService;
    private readonly SectionProfileService _sections;

    public AuthController(UserManager<ApplicationUser> userManager, JwtTokenService tokenService, SectionProfileService sections)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _sections = sections;
    }

    public record RegisterRequest(string Email, string Password, string DisplayName, string[]? Sections);
    public record LoginRequest(string Email, string Password);
    public record AuthResponse(string AccessToken, DateTime ExpiresAt, object User, Dictionary<string, object?> Profiles);

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req, CancellationToken ct)
    {
        var existing = await _userManager.FindByEmailAsync(req.Email);
        if (existing is not null) return Conflict(new { message = "Email already registered." });

        var user = new ApplicationUser
        {
            UserName = req.Email,
            Email = req.Email,
            DisplayName = req.DisplayName,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow,
        };
        var result = await _userManager.CreateAsync(user, req.Password);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = string.Join("; ", result.Errors.Select(e => e.Description)) });
        }

        var profiles = new Dictionary<string, object?>();
        foreach (var section in (req.Sections ?? Array.Empty<string>())
            .Where(SectionProfileService.IsValid)
            .Distinct())
        {
            profiles[section] = await _sections.EnableAsync(user.Id, user.DisplayName ?? user.UserName ?? "Player", section, ct);
        }

        var token = await _tokenService.IssueAsync(user, ct);
        return new AuthResponse(token.AccessToken, token.ExpiresAt, ToDto(user, Array.Empty<string>()), profiles);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req, CancellationToken ct)
    {
        var user = await _userManager.FindByEmailAsync(req.Email);
        if (user is null) return Unauthorized(new { message = "Invalid credentials." });
        var ok = await _userManager.CheckPasswordAsync(user, req.Password);
        if (!ok) return Unauthorized(new { message = "Invalid credentials." });

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var profiles = await _sections.BuildAsync(user.Id, ct);
        var token = await _tokenService.IssueAsync(user, ct);
        return new AuthResponse(token.AccessToken, token.ExpiresAt, ToDto(user, roles), profiles);
    }

    private static object ToDto(ApplicationUser u, IList<string> roles) => new
    {
        id = u.Id,
        email = u.Email,
        displayName = u.DisplayName ?? "",
        roles = roles,
    };
}
