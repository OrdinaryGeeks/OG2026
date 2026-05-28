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
[Route("api/versusconnect/events")]
[Authorize]
[Tags("VersusConnect · Events")]
public class VersusConnectEventsController : ControllerBase
{
    private const int MaxNearbyResults = 200;
    private const double DefaultRadiusKm = 25;

    private readonly VersusConnectDbContext _db;
    private readonly PlayerProfileService _profiles;
    private readonly AvatarUrlResolver _avatars;

    public VersusConnectEventsController(
        VersusConnectDbContext db,
        PlayerProfileService profiles,
        AvatarUrlResolver avatars)
    {
        _db = db;
        _profiles = profiles;
        _avatars = avatars;
    }

    /// <summary>
    /// Events within <paramref name="radiusKm"/> of (<paramref name="latitude"/>,
    /// <paramref name="longitude"/>) starting in the next <paramref name="days"/>
    /// days. The DB does a bounding-box prefilter on the lat/lng index, then a
    /// haversine pass in memory narrows to the true circle and sorts by distance.
    /// </summary>
    [HttpGet("nearby")]
    public async Task<ActionResult<List<EventSummaryDto>>> Nearby(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] double radiusKm = DefaultRadiusKm,
        [FromQuery] int days = 14,
        [FromQuery] GameType? gameType = null,
        CancellationToken ct = default)
    {
        if (radiusKm <= 0 || radiusKm > 500) radiusKm = DefaultRadiusKm;
        if (days <= 0 || days > 90) days = 14;

        var (south, west, north, east) = GeoMath.BoundingBox(latitude, longitude, radiusKm);
        var horizon = DateTime.UtcNow.AddDays(days);
        var southM = (decimal)south;
        var westM = (decimal)west;
        var northM = (decimal)north;
        var eastM = (decimal)east;

        var rows = await _db.Events.AsNoTracking()
            .Where(e =>
                e.Status == EventStatus.Scheduled
                && e.StartsAt >= DateTime.UtcNow
                && e.StartsAt <= horizon
                && e.Latitude >= southM && e.Latitude <= northM
                && e.Longitude >= westM && e.Longitude <= eastM
                && (gameType == null || e.GameType == gameType.Value))
            .OrderBy(e => e.StartsAt)
            .Take(MaxNearbyResults)
            .ToListAsync(ct);

        var ranked = rows
            .Select(e => (Event: e, DistanceKm: GeoMath.Haversine(latitude, longitude, (double)e.Latitude, (double)e.Longitude)))
            .Where(x => x.DistanceKm <= radiusKm)
            .OrderBy(x => x.Event.StartsAt)
            .ToList();

        if (ranked.Count == 0) return Ok(new List<EventSummaryDto>());

        var hostIds = ranked.Select(x => x.Event.HostUserId).Distinct().ToList();
        var hosts = await _db.PlayerProfiles.AsNoTracking()
            .Where(p => hostIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId, ct);

        var eventIds = ranked.Select(x => x.Event.EventId).ToList();
        var counts = await FetchSignupCountsAsync(eventIds, ct);

        return Ok(ranked.Select(x => ToSummary(x.Event, x.DistanceKm, hosts, counts)).ToList());
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<EventSummaryDto>>> Mine(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var hosting = await _db.Events.AsNoTracking()
            .Where(e => e.HostUserId == userId && e.Status != EventStatus.Cancelled)
            .OrderBy(e => e.StartsAt)
            .ToListAsync(ct);

        var signedUp = await _db.Signups.AsNoTracking()
            .Where(s => s.UserId == userId && s.Status != SignupStatus.Withdrew)
            .Select(s => s.Event)
            .Where(e => e.Status != EventStatus.Cancelled)
            .ToListAsync(ct);

        var all = hosting.Concat(signedUp).DistinctBy(e => e.EventId)
            .OrderBy(e => e.StartsAt).ToList();
        if (all.Count == 0) return Ok(new List<EventSummaryDto>());

        var hostIds = all.Select(e => e.HostUserId).Distinct().ToList();
        var hosts = await _db.PlayerProfiles.AsNoTracking()
            .Where(p => hostIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId, ct);
        var counts = await FetchSignupCountsAsync(all.Select(e => e.EventId).ToList(), ct);

        return Ok(all.Select(e => ToSummary(e, 0, hosts, counts)).ToList());
    }

    [HttpGet("{eventId:long}")]
    public async Task<ActionResult<EventDetailDto>> Get(long eventId, CancellationToken ct)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.EventId == eventId, ct);
        if (ev is null) return NotFound();

        var signups = await _db.Signups.AsNoTracking()
            .Where(s => s.EventId == eventId && s.Status != SignupStatus.Withdrew)
            .OrderBy(s => s.CreatedAt)
            .ToListAsync(ct);

        var userIds = signups.Select(s => s.UserId).Append(ev.HostUserId).Distinct().ToList();
        var profiles = await _db.PlayerProfiles.AsNoTracking()
            .Where(p => userIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId, ct);

        var going = signups.Count(s => s.Status == SignupStatus.Going);
        var waitlist = signups.Count(s => s.Status == SignupStatus.Waitlist);

        var me = User.GetUserId();
        var mine = signups.FirstOrDefault(s => s.UserId == me);

        double? myEventRating = null;
        var existing = await _db.EventRatings.AsNoTracking()
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.RaterUserId == me, ct);
        if (existing != null) myEventRating = existing.Stars;

        var hostProfile = profiles.GetValueOrDefault(ev.HostUserId);
        var summary = new EventSummaryDto(
            ev.EventId, ev.Title, ev.GameType, ev.GameLabel, ev.Mode,
            ev.StartsAt, ev.EndsAt, ev.Latitude, ev.Longitude, ev.VenueName, ev.Address,
            0,
            ev.MaxPlayers, going, waitlist, ev.Status,
            ev.HostUserId, hostProfile?.DisplayName ?? "(unknown)",
            _avatars.Resolve(hostProfile?.AvatarObjectKey));

        var signupDtos = signups.Select(s =>
        {
            var p = profiles.GetValueOrDefault(s.UserId);
            return new SignupDto(
                s.EventSignupId, s.UserId,
                p?.DisplayName ?? "(unknown)",
                _avatars.Resolve(p?.AvatarObjectKey),
                s.Status, s.Note, s.CreatedAt);
        }).ToList();

        // You can rate the event once the start time has passed and you
        // were going (or marked as attended).
        var canRate = mine != null
            && (mine.Status == SignupStatus.Going || mine.Status == SignupStatus.Attended)
            && ev.StartsAt <= DateTime.UtcNow;

        return Ok(new EventDetailDto(summary, ev.Description, signupDtos,
            mine?.Status, canRate, myEventRating));
    }

    [HttpPost]
    public async Task<ActionResult<EventDetailDto>> Create([FromBody] CreateEventRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { message = "Title required." });
        if (req.StartsAt <= DateTime.UtcNow)
            return BadRequest(new { message = "StartsAt must be in the future." });
        if (req.EndsAt is { } end && end <= req.StartsAt)
            return BadRequest(new { message = "EndsAt must be after StartsAt." });
        if (req.Latitude is < -90 or > 90 || req.Longitude is < -180 or > 180)
            return BadRequest(new { message = "Latitude/Longitude out of range." });

        var userId = User.GetUserId();
        await _profiles.EnsureAsync(userId, ct);

        var ev = new Event
        {
            HostUserId = userId,
            Title = req.Title.Trim(),
            Description = req.Description?.Trim(),
            GameType = req.GameType,
            GameLabel = req.GameLabel?.Trim(),
            Mode = req.Mode,
            VenueName = req.VenueName?.Trim(),
            Address = req.Address?.Trim(),
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            StartsAt = req.StartsAt,
            EndsAt = req.EndsAt,
            MaxPlayers = req.MaxPlayers,
            MaxSignups = req.MaxSignups,
            Status = EventStatus.Scheduled,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct);

        // Host implicitly going so they show up in the attendee list and the
        // canRate gate works for them later.
        _db.Signups.Add(new EventSignup
        {
            EventId = ev.EventId,
            UserId = userId,
            Status = SignupStatus.Going,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);

        var detail = await Get(ev.EventId, ct);
        return CreatedAtAction(nameof(Get), new { eventId = ev.EventId },
            ((OkObjectResult)detail.Result!).Value);
    }

    [HttpPost("{eventId:long}/cancel")]
    public async Task<IActionResult> Cancel(long eventId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.EventId == eventId, ct);
        if (ev is null) return NotFound();
        if (ev.HostUserId != userId) return Forbid();
        if (ev.Status == EventStatus.Cancelled) return NoContent();

        ev.Status = EventStatus.Cancelled;
        ev.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<Dictionary<(long EventId, SignupStatus Status), int>> FetchSignupCountsAsync(
        IReadOnlyCollection<long> eventIds, CancellationToken ct)
    {
        if (eventIds.Count == 0) return new();
        var rows = await _db.Signups.AsNoTracking()
            .Where(s => eventIds.Contains(s.EventId))
            .GroupBy(s => new { s.EventId, s.Status })
            .Select(g => new { g.Key.EventId, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);
        return rows.ToDictionary(r => (r.EventId, r.Status), r => r.Count);
    }

    private EventSummaryDto ToSummary(
        Event e,
        double distanceKm,
        IDictionary<string, PlayerProfile> hosts,
        IReadOnlyDictionary<(long EventId, SignupStatus Status), int> counts)
    {
        hosts.TryGetValue(e.HostUserId, out var host);
        counts.TryGetValue((e.EventId, SignupStatus.Going), out var going);
        counts.TryGetValue((e.EventId, SignupStatus.Waitlist), out var waitlist);
        return new EventSummaryDto(
            e.EventId, e.Title, e.GameType, e.GameLabel, e.Mode,
            e.StartsAt, e.EndsAt, e.Latitude, e.Longitude, e.VenueName, e.Address,
            Math.Round(distanceKm, 2),
            e.MaxPlayers, going, waitlist, e.Status,
            e.HostUserId, host?.DisplayName ?? "(unknown)",
            _avatars.Resolve(host?.AvatarObjectKey));
    }
}
