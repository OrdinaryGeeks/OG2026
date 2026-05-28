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
[Route("api/versusconnect/events/{eventId:long}/signups")]
[Authorize]
[Tags("VersusConnect · Signups")]
public class VersusConnectSignupsController : ControllerBase
{
    private readonly VersusConnectDbContext _db;
    private readonly PlayerProfileService _profiles;

    public VersusConnectSignupsController(VersusConnectDbContext db, PlayerProfileService profiles)
    {
        _db = db;
        _profiles = profiles;
    }

    /// <summary>
    /// Idempotent join. New signup row, or in-place status update if the
    /// caller already had one (covers re-joining after withdraw, switching
    /// Maybe→Going, etc.).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<SignupDto>> Join(long eventId, [FromBody] UpdateSignupRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.EventId == eventId, ct);
        if (ev is null) return NotFound();
        if (ev.Status != EventStatus.Scheduled)
            return BadRequest(new { message = "Event is not open for signups." });

        await _profiles.EnsureAsync(userId, ct);

        var existing = await _db.Signups.FirstOrDefaultAsync(s => s.EventId == eventId && s.UserId == userId, ct);
        var nextStatus = req.Status;

        // Auto-waitlist when full and the caller wants to be Going.
        if (nextStatus == SignupStatus.Going && ev.MaxPlayers is { } cap)
        {
            var goingNow = await _db.Signups.CountAsync(s =>
                s.EventId == eventId
                && s.Status == SignupStatus.Going
                && (existing == null || s.EventSignupId != existing.EventSignupId), ct);
            if (goingNow >= cap) nextStatus = SignupStatus.Waitlist;
        }

        if (existing is null)
        {
            existing = new EventSignup
            {
                EventId = eventId,
                UserId = userId,
                Status = nextStatus,
                Note = req.Note?.Trim(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            _db.Signups.Add(existing);
        }
        else
        {
            existing.Status = nextStatus;
            existing.Note = req.Note?.Trim();
            existing.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);

        return Ok(new SignupDto(existing.EventSignupId, userId,
            (await _db.PlayerProfiles.AsNoTracking().FirstAsync(p => p.UserId == userId, ct)).DisplayName,
            null,
            existing.Status, existing.Note, existing.CreatedAt));
    }

    [HttpDelete]
    public async Task<IActionResult> Withdraw(long eventId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var existing = await _db.Signups.FirstOrDefaultAsync(s => s.EventId == eventId && s.UserId == userId, ct);
        if (existing is null) return NotFound();
        existing.Status = SignupStatus.Withdrew;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Host marks attendance after the event. Drives the reliability
    /// scoreboard — players marked NoShow take a reputation hit.
    /// </summary>
    [HttpPost("{signupId:long}/attendance")]
    public async Task<IActionResult> MarkAttendance(long eventId, long signupId, [FromBody] MarkAttendanceRequest req,
        [FromServices] IReputationService reputation, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.EventId == eventId, ct);
        if (ev is null) return NotFound();
        if (ev.HostUserId != userId) return Forbid();

        var signup = await _db.Signups.FirstOrDefaultAsync(s => s.EventSignupId == signupId && s.EventId == eventId, ct);
        if (signup is null) return NotFound();

        signup.Status = req.Attended ? SignupStatus.Attended : SignupStatus.NoShow;
        signup.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        await reputation.RecomputeAsync(signup.UserId, ct);
        return NoContent();
    }

    public record MarkAttendanceRequest(bool Attended);
}
