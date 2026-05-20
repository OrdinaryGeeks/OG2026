using OrdinaryGeeks.Arcade.Dtos;
using OrdinaryGeeks.Arcade.Auth;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Arcade.Services.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

[ApiController]
[Route("api/arcade/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ArcadeDbContext _db;
    private readonly ITokenIssuer _tokens;
    private readonly ILogger<AuthController> _logger;
    private readonly IHostEnvironment _env;

    public AuthController(
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn,
        ArcadeDbContext db,
        ITokenIssuer tokens,
        ILogger<AuthController> logger,
        IHostEnvironment env)
    {
        _users = users;
        _signIn = signIn;
        _db = db;
        _tokens = tokens;
        _logger = logger;
        _env = env;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password) || string.IsNullOrWhiteSpace(req.DisplayName))
            return Problems.Validation("body", "email, password, and displayName are required.");

        if (await _db.PlayerProfiles.AnyAsync(p => p.DisplayName == req.DisplayName, ct))
            return Problems.Conflict("Display name already taken.");

        var user = new ApplicationUser { UserName = req.Email, Email = req.Email };
        var createResult = await _users.CreateAsync(user, req.Password);
        if (!createResult.Succeeded)
            return Problems.Validation(createResult.Errors.Select(e =>
                new ValidationFailure("body", $"{e.Code}: {e.Description}")));

        // Bootstrap pattern: if no admin exists yet, this registration becomes
        // the admin. This is the only path that creates the FIRST admin —
        // afterward, admins are created out-of-band (e.g. by another admin
        // toggling IsAdmin in the DB or through a future admin-only endpoint).
        // The check is over PlayerProfiles, not Users — a user without a
        // profile shouldn't count as "already admin."
        var existingAdmin = await _db.PlayerProfiles.AnyAsync(p => p.IsAdmin, ct);
        var profile = new PlayerProfile
        {
            UserId = user.Id,
            DisplayName = req.DisplayName,
            IsAdmin = !existingAdmin,
        };
        _db.PlayerProfiles.Add(profile);
        await _db.SaveChangesAsync(ct);

        if (profile.IsAdmin)
        {
            // Surface this in logs — first-user-is-admin should be visible at
            // setup time so operators don't accidentally treat a malicious
            // first registrant as the rightful admin.
            _logger.LogWarning(
                "First user registered: {Email} ({DisplayName}) was promoted to admin (no prior admin existed).",
                req.Email, req.DisplayName);
        }

        return CreatedAtAction(nameof(Me), new { }, new { playerId = profile.Id, displayName = profile.DisplayName, isAdmin = profile.IsAdmin });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var user = await _users.FindByEmailAsync(req.Email);
        if (user is null) return Problems.Unauthorized("Invalid credentials.");

        var ok = await _users.CheckPasswordAsync(user, req.Password);
        if (!ok) return Problems.Unauthorized("Invalid credentials.");

        var profile = await _db.PlayerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == user.Id, ct);
        if (profile is null) return Problems.Unauthorized("No profile linked to this user.");

        var (token, expires) = _tokens.IssueSessionToken(user, profile);

        // Mint and persist a refresh token alongside. We store ONLY the hash —
        // a DB read can't be replayed against /auth/refresh because the raw
        // token never touches storage.
        var (rawRefresh, refreshExpires) = _tokens.IssueRefreshToken();
        var row = new RefreshToken
        {
            TokenHash = _tokens.HashRefreshToken(rawRefresh),
            PlayerId = profile.Id,
            ExpiresAt = refreshExpires,
        };
        _db.RefreshTokens.Add(row);
        await _db.SaveChangesAsync(ct);

        return Ok(new LoginResponse(token, expires, profile.Id, profile.IsAdmin, rawRefresh, refreshExpires));
    }

    /// <summary>
    /// Exchanges a valid refresh token for a fresh (access, refresh) pair and
    /// rotates the old refresh token. Detects refresh-token reuse: if the
    /// caller presents a token that's already been rotated, every descendant
    /// in the chain is revoked (an attacker stole the chain at some point).
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Refresh([FromBody] RefreshRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.RefreshToken))
            return Problems.Validation("refreshToken", "Required.");

        var hash = _tokens.HashRefreshToken(req.RefreshToken);
        var row = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (row is null) return Problems.Unauthorized("Unknown refresh token.");

        var now = DateTime.UtcNow;
        if (row.ExpiresAt <= now) return Problems.Unauthorized("Refresh token expired.");

        if (row.RevokedAt is not null)
        {
            // REUSE DETECTION. The legitimate client should never present a
            // revoked token: it gets a new one on every refresh, so the only
            // way the old one is back is theft. Defensive response: revoke
            // every descendant in the chain so the attacker can't keep walking.
            await RevokeChainAsync(row, ct);
            return Problems.Unauthorized("Refresh token already used. Chain revoked for safety.");
        }

        // Rotate. Mint a brand-new refresh + access pair.
        var profile = await _db.PlayerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == row.PlayerId, ct);
        if (profile is null) return Problems.Unauthorized("Profile no longer exists.");
        var user = await _users.FindByIdAsync(profile.UserId);
        if (user is null) return Problems.Unauthorized("Player no longer exists.");

        var (newAccess, newAccessExpires) = _tokens.IssueSessionToken(user, profile);
        var (newRaw, newRefreshExpires) = _tokens.IssueRefreshToken();
        var newHash = _tokens.HashRefreshToken(newRaw);

        var newRow = new RefreshToken
        {
            TokenHash = newHash,
            PlayerId = profile.Id,
            ExpiresAt = newRefreshExpires,
        };
        _db.RefreshTokens.Add(newRow);

        // Mark the old row as rotated, pointing at its replacement.
        row.RevokedAt = now;
        row.ReplacedByHash = newHash;

        await _db.SaveChangesAsync(ct);

        return Ok(new LoginResponse(
            newAccess, newAccessExpires, profile.Id, profile.IsAdmin, newRaw, newRefreshExpires));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        // Revoke EVERY active refresh token for this player. JWTs themselves
        // are stateless and remain valid until expiry, but the inability to
        // refresh them caps the worst-case session at AccessTokenLifetimeMinutes.
        var playerId = User.GetPlayerId();
        if (playerId is not null)
        {
            var now = DateTime.UtcNow;
            var active = await _db.RefreshTokens
                .Where(t => t.PlayerId == playerId && t.RevokedAt == null)
                .ToListAsync(ct);
            foreach (var t in active) t.RevokedAt = now;
            if (active.Count > 0) await _db.SaveChangesAsync(ct);
        }

        // Cookie sign-out for admin browser sessions:
        await _signIn.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<MeResponse>> Me(CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();
        var profile = await _db.PlayerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId, ct);
        if (profile is null) return Problems.NotFound("Player");
        return Ok(new MeResponse(profile.Id, profile.DisplayName, profile.IsAdmin, profile.AvatarRef));
    }

    /// <summary>
    /// DEV-ONLY escape hatch for cases where you registered before the
    /// first-user-is-admin logic existed (or where you accidentally registered
    /// a second user thinking it would also be admin). Sets IsAdmin=true on
    /// the calling user's profile.
    ///
    /// <para>
    /// 404s outside of <c>Development</c>. There is no production path to this
    /// endpoint — production admin promotion is intentionally a manual DB op
    /// or a future admin-only endpoint, not something an unauthenticated
    /// (or even authenticated) caller can self-trigger.
    /// </para>
    /// </summary>
    [HttpPost("dev-promote-self-to-admin")]
    [Authorize]
    public async Task<IActionResult> DevPromoteSelfToAdmin(CancellationToken ct)
    {
        if (!_env.IsDevelopment())
        {
            return NotFound();
        }
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();
        var profile = await _db.PlayerProfiles.FirstOrDefaultAsync(p => p.Id == playerId, ct);
        if (profile is null) return Problems.NotFound("Player");
        profile.IsAdmin = true;
        await _db.SaveChangesAsync(ct);
        _logger.LogWarning(
            "DEV-ONLY: player {PlayerId} ({DisplayName}) self-promoted to admin via /api/v1/auth/dev-promote-self-to-admin.",
            profile.Id, profile.DisplayName);
        return Ok(new { playerId = profile.Id, isAdmin = true });
    }

    /// <summary>
    /// When a revoked-by-rotation token is presented, walk the
    /// <see cref="RefreshToken.ReplacedByHash"/> chain forward and revoke
    /// every descendant. The legitimate client will be forced to log in
    /// again, but an attacker who stole the chain mid-session can't keep
    /// refreshing.
    /// </summary>
    private async Task RevokeChainAsync(RefreshToken start, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var current = start;
        var visited = new HashSet<Guid> { current.Id };
        // Cap the walk so a corrupted chain (impossible under normal use, but
        // defensive) can't loop forever.
        for (int hops = 0; hops < 64; hops++)
        {
            var nextHash = current.ReplacedByHash;
            if (string.IsNullOrEmpty(nextHash)) break;
            var next = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == nextHash, ct);
            if (next is null) break;
            if (!visited.Add(next.Id)) break;     // cycle guard
            if (next.RevokedAt is null) next.RevokedAt = now;
            current = next;
        }
        await _db.SaveChangesAsync(ct);
    }
}
