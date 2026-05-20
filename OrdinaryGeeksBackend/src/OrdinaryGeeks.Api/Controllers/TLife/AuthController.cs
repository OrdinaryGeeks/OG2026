using Microsoft.AspNetCore.Authorization;
using OrdinaryGeeks.Shared.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.Api.Controllers.TLife;

[ApiController]
[Route("api/tlife/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userMgr;
    private readonly SignInManager<ApplicationUser> _signInMgr;
    private readonly JwtTokenService _jwt;

    public AuthController(
        UserManager<ApplicationUser> userMgr,
        SignInManager<ApplicationUser> signInMgr,
        JwtTokenService jwt)
    {
        _userMgr = userMgr;
        _signInMgr = signInMgr;
        _jwt = jwt;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        var existing = await _userMgr.FindByEmailAsync(req.Email);
        if (existing != null)
            return Conflict(new { error = "Email already registered." });

        var user = new ApplicationUser
        {
            UserName = req.Email,
            Email = req.Email,
            DisplayName = req.DisplayName,
        };
        var result = await _userMgr.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            return BadRequest(new
            {
                error = "Registration failed.",
                details = result.Errors.Select(e => e.Description),
            });

        await _userMgr.AddToRoleAsync(user, IdentitySeeder.UserRole);

        var (token, expires) = await _jwt.CreateAsync(user);
        return Ok(new AuthResponse
        {
            Token = token,
            ExpiresAt = expires,
            UserId = user.Id,
            Email = user.Email!,
            DisplayName = user.DisplayName,
            IsAdmin = false,
        });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var user = await _userMgr.FindByEmailAsync(req.Email);
        if (user == null)
            return Unauthorized(new { error = "Invalid credentials." });

        // CheckPasswordSignInAsync respects lockout settings.
        var result = await _signInMgr.CheckPasswordSignInAsync(
            user, req.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return Unauthorized(new { error = "Invalid credentials." });

        var (token, expires) = await _jwt.CreateAsync(user);
        var roles = await _userMgr.GetRolesAsync(user);
        return Ok(new AuthResponse
        {
            Token = token,
            ExpiresAt = expires,
            UserId = user.Id,
            Email = user.Email!,
            DisplayName = user.DisplayName,
            IsAdmin = roles.Contains(IdentitySeeder.AdminRole),
        });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthResponse>> Me()
    {
        var user = await _userMgr.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var roles = await _userMgr.GetRolesAsync(user);
        return Ok(new AuthResponse
        {
            Token = string.Empty, // not re-issued here
            ExpiresAt = DateTime.MinValue,
            UserId = user.Id,
            Email = user.Email!,
            DisplayName = user.DisplayName,
            IsAdmin = roles.Contains(IdentitySeeder.AdminRole),
        });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req)
    {
        var user = await _userMgr.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var result = await _userMgr.ChangePasswordAsync(
            user, req.CurrentPassword, req.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new
            {
                error = "Password change failed.",
                details = result.Errors.Select(e => e.Description),
            });
        return NoContent();
    }
}
