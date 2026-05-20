using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

[ApiController]
[Route("api/priceproof/devices")]
[Authorize]
public class DevicesController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    public DevicesController(PriceProofDbContext db) { _db = db; }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest req)
    {
        var userId = User.GetUserId();
        var existing = await _db.NotificationDevices.FirstOrDefaultAsync(d => d.PushToken == req.PushToken);

        if (existing != null)
        {
            // Re-bind to current user; common when a phone changes accounts
            existing.UserId = userId;
            existing.Platform = req.Platform;
            existing.DeviceLabel = req.DeviceLabel;
            existing.AppVersion = req.AppVersion;
            existing.LastSeenAt = DateTime.UtcNow;
            existing.Enabled = true;
            await _db.SaveChangesAsync();
            return Ok(new { deviceId = existing.DeviceId, updated = true });
        }

        var d = new NotificationDevice
        {
            UserId = userId,
            Platform = req.Platform,
            PushToken = req.PushToken,
            DeviceLabel = req.DeviceLabel,
            AppVersion = req.AppVersion,
            LastSeenAt = DateTime.UtcNow,
            Enabled = true
        };
        _db.NotificationDevices.Add(d);
        await _db.SaveChangesAsync();
        return Created($"/api/devices/{d.DeviceId}", new { deviceId = d.DeviceId });
    }

    [HttpDelete("{deviceId:long}")]
    public async Task<IActionResult> Unregister(long deviceId)
    {
        var userId = User.GetUserId();
        var d = await _db.NotificationDevices.FindAsync(deviceId);
        if (d == null || d.UserId != userId) return NotFound();
        d.Enabled = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public record RegisterDeviceRequest(
    DevicePlatform Platform,
    string PushToken,
    string? DeviceLabel,
    string? AppVersion
);
