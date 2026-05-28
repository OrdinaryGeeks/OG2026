using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.VersusConnect.Domain;
using OrdinaryGeeks.VersusConnect.Dtos;
using OrdinaryGeeks.VersusConnect.Persistence;

namespace OrdinaryGeeks.Api.Controllers.VersusConnect;

[ApiController]
[Route("api/versusconnect/devices")]
[Authorize]
[Tags("VersusConnect · Devices")]
public class VersusConnectDevicesController : ControllerBase
{
    private readonly VersusConnectDbContext _db;
    public VersusConnectDevicesController(VersusConnectDbContext db) { _db = db; }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.PushToken))
            return BadRequest(new { message = "PushToken required." });

        var userId = User.GetUserId();
        var existing = await _db.PushDevices.FirstOrDefaultAsync(d => d.PushToken == req.PushToken, ct);
        if (existing != null)
        {
            // Re-bind to current user; phones get handed off between accounts.
            existing.UserId = userId;
            existing.Platform = req.Platform;
            existing.DeviceLabel = req.DeviceLabel;
            existing.AppVersion = req.AppVersion;
            existing.LastSeenAt = DateTime.UtcNow;
            existing.Enabled = true;
            await _db.SaveChangesAsync(ct);
            return Ok(new { deviceId = existing.PushDeviceId, updated = true });
        }

        var d = new PushDevice
        {
            UserId = userId,
            Platform = req.Platform,
            PushToken = req.PushToken,
            DeviceLabel = req.DeviceLabel,
            AppVersion = req.AppVersion,
            Enabled = true,
            CreatedAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow,
        };
        _db.PushDevices.Add(d);
        await _db.SaveChangesAsync(ct);
        return Created($"/api/versusconnect/devices/{d.PushDeviceId}", new { deviceId = d.PushDeviceId });
    }

    [HttpDelete("{deviceId:long}")]
    public async Task<IActionResult> Unregister(long deviceId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var d = await _db.PushDevices.FirstOrDefaultAsync(x => x.PushDeviceId == deviceId, ct);
        if (d is null || d.UserId != userId) return NotFound();
        d.Enabled = false;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
