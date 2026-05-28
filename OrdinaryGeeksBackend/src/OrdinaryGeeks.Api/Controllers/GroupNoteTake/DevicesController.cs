using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GroupNoteTake.Domain;
using OrdinaryGeeks.GroupNoteTake.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.GroupNoteTake;

/// <summary>
/// FCM device-token registration. Same shape as the sibling sections
/// (TLife / Atelier / PriceProof / CanvasVoices) per architecture doc §3.
/// </summary>
[ApiController]
[Authorize]
[Route("api/groupnotetake/devices")]
public class DevicesController : ControllerBase
{
    private readonly GroupNoteTakeDbContext _db;

    public DevicesController(GroupNoteTakeDbContext db) => _db = db;

    public record RegisterDeviceRequest(string FcmToken, string? Platform);
    public record UnregisterDeviceRequest(string FcmToken);

    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.FcmToken))
            return BadRequest(new { error = "FcmToken is required." });

        var uid = User.GetUserId();
        var token = req.FcmToken.Trim();
        var platform = string.IsNullOrWhiteSpace(req.Platform) ? "android" : req.Platform!.ToLowerInvariant();

        var existing = await _db.DeviceRegistrations
            .FirstOrDefaultAsync(d => d.FcmToken == token, ct);

        if (existing is null)
        {
            _db.DeviceRegistrations.Add(new DeviceRegistration
            {
                UserId = uid,
                FcmToken = token,
                Platform = platform,
            });
        }
        else
        {
            // Re-associate the token if it moved to a different user (sign-out + sign-in on same device).
            existing.UserId = uid;
            existing.Platform = platform;
            existing.RegisteredAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Drop a token. POST with sub-segment "unregister" rather than DELETE on
    /// the resource path so IIS WebDAV cannot intercept it (architecture §6).
    /// </summary>
    [HttpPost("unregister")]
    public async Task<IActionResult> Unregister([FromBody] UnregisterDeviceRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.FcmToken))
            return BadRequest(new { error = "FcmToken is required." });

        var uid = User.GetUserId();
        await _db.DeviceRegistrations
            .Where(d => d.FcmToken == req.FcmToken && d.UserId == uid)
            .ExecuteDeleteAsync(ct);

        return NoContent();
    }
}
