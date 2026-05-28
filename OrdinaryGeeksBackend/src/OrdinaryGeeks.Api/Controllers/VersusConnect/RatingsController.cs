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
[Route("api/versusconnect/ratings")]
[Authorize]
[Tags("VersusConnect · Ratings")]
public class VersusConnectRatingsController : ControllerBase
{
    private readonly VersusConnectDbContext _db;
    private readonly IReputationService _reputation;

    public VersusConnectRatingsController(VersusConnectDbContext db, IReputationService reputation)
    {
        _db = db;
        _reputation = reputation;
    }

    [HttpPost("events/{eventId:long}")]
    public async Task<IActionResult> RateEvent(long eventId, [FromBody] RateEventRequest req, CancellationToken ct)
    {
        if (req.Stars < 1 || req.Stars > 5)
            return BadRequest(new { message = "Stars must be 1..5." });

        var userId = User.GetUserId();
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.EventId == eventId, ct);
        if (ev is null) return NotFound();
        if (ev.StartsAt > DateTime.UtcNow)
            return BadRequest(new { message = "Rate the event after it starts." });

        // Caller must have actually been signed up to rate the event itself.
        var wasGoing = await _db.Signups.AnyAsync(s =>
            s.EventId == eventId && s.UserId == userId
            && (s.Status == SignupStatus.Going || s.Status == SignupStatus.Attended), ct);
        if (!wasGoing) return Forbid();

        var existing = await _db.EventRatings.FirstOrDefaultAsync(r =>
            r.EventId == eventId && r.RaterUserId == userId, ct);
        if (existing is null)
        {
            _db.EventRatings.Add(new EventRating
            {
                EventId = eventId,
                RaterUserId = userId,
                Stars = req.Stars,
                Comment = req.Comment?.Trim(),
                CreatedAt = DateTime.UtcNow,
            });
        }
        else
        {
            existing.Stars = req.Stars;
            existing.Comment = req.Comment?.Trim();
        }
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("events/{eventId:long}/players")]
    public async Task<IActionResult> RatePlayer(long eventId, [FromBody] RatePlayerRequest req, CancellationToken ct)
    {
        if (req.Reliability is < 1 or > 5 || req.Fun is < 1 or > 5)
            return BadRequest(new { message = "Reliability and Fun must be 1..5." });

        var userId = User.GetUserId();
        if (userId == req.RatedUserId)
            return BadRequest(new { message = "You can't rate yourself." });

        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.EventId == eventId, ct);
        if (ev is null) return NotFound();
        if (ev.StartsAt > DateTime.UtcNow)
            return BadRequest(new { message = "Rate players after the event starts." });

        var bothAttended = await _db.Signups.CountAsync(s =>
            s.EventId == eventId
            && (s.UserId == userId || s.UserId == req.RatedUserId)
            && (s.Status == SignupStatus.Going || s.Status == SignupStatus.Attended)) >= 2;
        // Hosts can also rate every attendee, even if their own signup row
        // was somehow missing (we add one on create, but defensive).
        if (!bothAttended && ev.HostUserId != userId) return Forbid();

        var existing = await _db.PlayerRatings.FirstOrDefaultAsync(r =>
            r.EventId == eventId && r.RaterUserId == userId && r.RatedUserId == req.RatedUserId, ct);
        if (existing is null)
        {
            _db.PlayerRatings.Add(new PlayerRating
            {
                EventId = eventId,
                RaterUserId = userId,
                RatedUserId = req.RatedUserId,
                Reliability = req.Reliability,
                Fun = req.Fun,
                Comment = req.Comment?.Trim(),
                CreatedAt = DateTime.UtcNow,
            });
        }
        else
        {
            existing.Reliability = req.Reliability;
            existing.Fun = req.Fun;
            existing.Comment = req.Comment?.Trim();
        }
        await _db.SaveChangesAsync(ct);

        await _reputation.RecomputeAsync(req.RatedUserId, ct);
        return NoContent();
    }
}
