using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Dtos;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Persistence;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

[ApiController]
[Route("api/priceproof/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtTokenService _tokens;
    private readonly PriceProofDbContext _db;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        JwtTokenService tokens,
        PriceProofDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokens = tokens;
        _db = db;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest req)
    {
        var existing = await _userManager.FindByEmailAsync(req.Email);
        if (existing != null)
            return Conflict(new { message = "Email already registered." });

        var user = new ApplicationUser
        {
            UserName = req.Email,
            Email = req.Email,
            DisplayName = req.DisplayName,
            CreatedAt = DateTime.UtcNow
        };
        var result = await _userManager.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

        // Initialize reputation row
        _db.UserReputations.Add(new UserReputation
        {
            UserId = user.Id,
            Score = 0,
            Tier = ReputationTier.New,
            LastUpdatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var (token, expires) = _tokens.Issue(user);
        // ApplicationUser.DisplayName is nullable; AuthResponse.DisplayName is
        // non-nullable. Fall back to UserName (which we set to Email at register
        // time) so the response always carries a usable label.
        return Ok(new AuthResponse(token, expires, user.Id, user.DisplayName ?? user.UserName ?? string.Empty));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req)
    {
        var user = await _userManager.FindByEmailAsync(req.Email);
        if (user == null) return Unauthorized();

        var check = await _signInManager.CheckPasswordSignInAsync(user, req.Password, lockoutOnFailure: true);
        if (!check.Succeeded) return Unauthorized();

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var (token, expires) = _tokens.Issue(user);
        // ApplicationUser.DisplayName is nullable; AuthResponse.DisplayName is
        // non-nullable. Fall back to UserName (which we set to Email at register
        // time) so the response always carries a usable label.
        return Ok(new AuthResponse(token, expires, user.Id, user.DisplayName ?? user.UserName ?? string.Empty));
    }
}
