using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// FCM device token registration for the TLife section. Mirrors the
/// equivalent endpoints in Atelier and PriceProof — same shape, separate
/// table per section so a push targeting "TLife daily summary" can scope
/// to the user's TLife-installed devices without picking up tokens from
/// other apps the same user installed.
///
/// <para>
/// Identifies the caller via the standard <c>ClaimTypes.NameIdentifier</c>
/// claim (the Identity user id string) — TLife controllers don't use a
/// shared <c>CurrentUserAccessor</c> like Atelier does. Read inline.
/// </para>
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/devices")]
[Tags("TLife · Devices")]
public class DevicesController : ControllerBase
{
    private readonly TLifeDbContext _db;

    public DevicesController(TLifeDbContext db)
    {
        _db = db;
    }

    public sealed record RegisterDeviceRequest(string FcmToken, string Platform);

    /// <summary>Idempotent register-or-touch on the FcmToken unique index. If
    /// the token was last seen against a different UserId (e.g. the same
    /// physical phone signed into a new account), the row's UserId is
    /// rebound so pushes follow the new login.</summary>
    [HttpPost]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDeviceRequest req,
        CancellationToken ct)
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

    /// <summary>Removes the caller's registration for a given token (typical
    /// "log out on this device" flow). Returns 204 even if the row doesn't
    /// exist — idempotent so retries don't error.</summary>
    [HttpDelete]
    public async Task<IActionResult> Unregister(
        [FromQuery] string fcmToken,
        CancellationToken ct)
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
