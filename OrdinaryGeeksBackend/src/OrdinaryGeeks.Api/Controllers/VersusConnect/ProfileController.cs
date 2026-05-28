using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.VersusConnect.Domain;
using OrdinaryGeeks.VersusConnect.Dtos;
using OrdinaryGeeks.VersusConnect.Persistence;
using OrdinaryGeeks.VersusConnect.Services;

namespace OrdinaryGeeks.Api.Controllers.VersusConnect;

[ApiController]
[Route("api/versusconnect/profile")]
[Authorize]
[Tags("VersusConnect · Profile")]
public class VersusConnectProfileController : ControllerBase
{
    private readonly VersusConnectDbContext _db;
    private readonly PlayerProfileService _profiles;
    private readonly AvatarUrlResolver _avatars;

    public VersusConnectProfileController(
        VersusConnectDbContext db,
        PlayerProfileService profiles,
        AvatarUrlResolver avatars)
    {
        _db = db;
        _profiles = profiles;
        _avatars = avatars;
    }

    [HttpGet("me")]
    public async Task<ActionResult<PlayerProfileDto>> GetMe(CancellationToken ct)
    {
        var profile = await _profiles.EnsureAsync(User.GetUserId(), ct);
        return Ok(await BuildDtoAsync(profile, ct));
    }

    [HttpPut("me")]
    public async Task<ActionResult<PlayerProfileDto>> UpdateMe([FromBody] UpdateProfileRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.DisplayName))
            return BadRequest(new { message = "DisplayName is required." });

        var profile = await _profiles.EnsureAsync(User.GetUserId(), ct);
        profile.DisplayName = req.DisplayName.Trim();
        profile.Bio = req.Bio?.Trim();
        profile.HomeLatitude = req.HomeLatitude;
        profile.HomeLongitude = req.HomeLongitude;
        profile.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(await BuildDtoAsync(profile, ct));
    }

    [HttpPut("me/avatar")]
    public async Task<ActionResult<PlayerProfileDto>> SetAvatar([FromBody] SetAvatarRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ObjectKey))
            return BadRequest(new { message = "ObjectKey is required." });

        var profile = await _profiles.EnsureAsync(User.GetUserId(), ct);
        profile.AvatarObjectKey = req.ObjectKey;
        profile.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(await BuildDtoAsync(profile, ct));
    }

    [HttpGet("{userId}")]
    public async Task<ActionResult<PlayerProfileDto>> Get(string userId, CancellationToken ct)
    {
        var profile = await _db.PlayerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (profile is null) return NotFound();
        return Ok(await BuildDtoAsync(profile, ct));
    }

    private async Task<PlayerProfileDto> BuildDtoAsync(PlayerProfile p, CancellationToken ct)
    {
        var rep = await _db.PlayerReputations.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == p.UserId, ct);
        return new PlayerProfileDto(
            p.UserId,
            p.DisplayName,
            p.Bio,
            _avatars.Resolve(p.AvatarObjectKey),
            p.HomeLatitude,
            p.HomeLongitude,
            rep?.AvgReliability ?? 0,
            rep?.AvgFun ?? 0,
            rep?.RatingCount ?? 0,
            rep?.EventsHosted ?? 0,
            rep?.EventsAttended ?? 0);
    }
}
