using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.CanvasVoices.Domain;
using OrdinaryGeeks.CanvasVoices.Persistence;

namespace OrdinaryGeeks.Api.Controllers.CanvasVoices;

/// <summary>
/// FCM device-token registration for the CanvasVoices section. Mirrors
/// the equivalent endpoints in Atelier, PriceProof, and TLife — same
/// shape, separate table per section so a push for "event proposal
/// approved" goes only to the user's CanvasVoices-installed devices.
/// </summary>
[ApiController]
[Authorize]
[Route("api/canvasvoices/devices")]
[Tags("CanvasVoices · Devices")]
public class DevicesController : ControllerBase
{
    private readonly CanvasVoicesDbContext _db;

    public DevicesController(CanvasVoicesDbContext db) { _db = db; }

    public sealed record RegisterDeviceRequest(string FcmToken, string Platform);

    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest req, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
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
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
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
