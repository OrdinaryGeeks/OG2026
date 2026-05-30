using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Domain;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.Goals;

/// <summary>
/// FCM device-token registration for the Goals section. Mirrors the sibling
/// sections so a future push (e.g. "a friend commented on your goal") can
/// target only the user's Goals-installed devices. No sending is wired yet —
/// these endpoints + the table exist so it's a config change later.
/// </summary>
[ApiController]
[Authorize]
[Route("api/goals/devices")]
[Tags("Goals · Devices")]
public class DevicesController : ControllerBase
{
    private readonly GoalsDbContext _db;

    public DevicesController(GoalsDbContext db) { _db = db; }

    public sealed record RegisterDeviceRequest(string FcmToken, string Platform);

    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(req.FcmToken))
            return BadRequest(new { message = "FcmToken is required." });
        if (string.IsNullOrWhiteSpace(req.Platform))
            return BadRequest(new { message = "Platform is required." });

        var existing = await _db.DeviceRegistrations
            .FirstOrDefaultAsync(d => d.FcmToken == req.FcmToken, ct);
        var now = DateTime.UtcNow;
        if (existing is not null)
        {
            existing.UserId = userId;
            existing.Platform = req.Platform;
            existing.LastSeenAt = now;
        }
        else
        {
            _db.DeviceRegistrations.Add(new DeviceRegistration
            {
                UserId = userId,
                FcmToken = req.FcmToken,
                Platform = req.Platform,
                CreatedAt = now,
                LastSeenAt = now,
            });
        }
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> Unregister([FromQuery] string fcmToken, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(fcmToken)) return NoContent();

        var row = await _db.DeviceRegistrations
            .FirstOrDefaultAsync(d => d.FcmToken == fcmToken && d.UserId == userId, ct);
        if (row is not null)
        {
            _db.DeviceRegistrations.Remove(row);
            await _db.SaveChangesAsync(ct);
        }
        return NoContent();
    }
}
