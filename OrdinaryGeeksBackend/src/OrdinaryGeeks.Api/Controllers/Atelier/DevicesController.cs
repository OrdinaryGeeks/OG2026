using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Domain;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

/// <summary>
/// FCM device token registration so the push pipeline knows which device(s)
/// to target for a user. One row per FcmToken (unique index); re-posting the
/// same token bumps <c>LastSeenAt</c> rather than creating a duplicate.
///
/// <para>
/// We do NOT validate the token against Firebase here — the push service
/// drops dead tokens lazily when FCM returns NOT_REGISTERED on send.
/// </para>
/// </summary>
[ApiController]
[Authorize]
[Route("api/atelier/devices")]
[Tags("Atelier · Devices")]
public class DevicesController : ControllerBase
{
    private readonly AtelierDbContext _db;
    private readonly CurrentUserAccessor _user;

    public DevicesController(AtelierDbContext db, CurrentUserAccessor user)
    {
        _db = db;
        _user = user;
    }

    /// <summary>Idempotent register-or-touch on the FcmToken unique index. If
    /// the token was last seen against a different UserId (e.g. the same
    /// physical phone signed into a new account), the row's UserId is
    /// rebound so pushes follow the new login.</summary>
    [HttpPost]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDeviceRequest req,
        CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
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
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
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
