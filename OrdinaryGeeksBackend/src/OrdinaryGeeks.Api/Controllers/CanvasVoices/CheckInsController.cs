using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.CanvasVoices.Domain;
using OrdinaryGeeks.CanvasVoices.Dtos;
using OrdinaryGeeks.CanvasVoices.Persistence;

namespace OrdinaryGeeks.Api.Controllers.CanvasVoices;

[ApiController]
[Authorize]
[Route("api/canvasvoices/checkins")]
[Tags("CanvasVoices · CheckIns")]
public class CheckInsController : ControllerBase
{
    private const double NearbyRadiusMeters = 150;

    private readonly CanvasVoicesDbContext _db;

    public CheckInsController(CanvasVoicesDbContext db) { _db = db; }

    /// <summary>Caller's own check-ins, newest first. Optional
    /// <c>groupId</c> narrows to ones logged for a single group.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<CheckInDto>>> Mine(
        [FromQuery] Guid? groupId = null,
        [FromQuery] int take = 100,
        CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        IQueryable<CheckIn> q = _db.CheckIns.AsNoTracking()
            .Where(c => c.UserId == userId);
        if (groupId is { } gid) q = q.Where(c => c.GroupId == gid);
        var rows = await q.OrderByDescending(c => c.CapturedAt)
            .Take(Math.Clamp(take, 1, 500)).ToListAsync(ct);
        return rows.Select(r => r.ToDto()).ToList();
    }

    /// <summary>All members' check-ins inside a group — for the admin's
    /// "canvas activity" dashboard. Limited to admins because a member's
    /// movement history is sensitive even within a campaign.</summary>
    [HttpGet("group/{groupId:guid}")]
    public async Task<ActionResult<IEnumerable<CheckInDto>>> ListForGroup(
        Guid groupId,
        [FromQuery] DateTime? since = null,
        CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (!await IsAdmin(groupId, userId, ct)) return Forbid();

        IQueryable<CheckIn> q = _db.CheckIns.AsNoTracking()
            .Where(c => c.GroupId == groupId);
        if (since is { } s) q = q.Where(c => c.CapturedAt >= s);
        var rows = await q.OrderByDescending(c => c.CapturedAt).Take(1000).ToListAsync(ct);
        return rows.Select(r => r.ToDto()).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<CheckInDto>> Create([FromBody] CreateCheckInRequest req, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (req.Latitude is < -90 or > 90 || req.Longitude is < -180 or > 180)
            return BadRequest(new { message = "Latitude/Longitude out of range." });

        if (req.GroupId is { } gid && !await IsMember(gid, userId, ct))
            return Forbid();

        // Soft-link to a known Location if the ping is within
        // NearbyRadiusMeters. Bounding-box pre-filter keeps the per-ping
        // cost flat — the haversine in C# only sees a handful of rows
        // even for a big group.
        Guid? matchedLocation = req.LocationId;
        if (matchedLocation is null && req.GroupId is Guid g)
        {
            const double degLat = NearbyRadiusMeters / 111_000.0;
            var degLon = degLat / Math.Max(Math.Cos(req.Latitude * Math.PI / 180), 0.0001);
            var candidates = await _db.Locations.AsNoTracking()
                .Where(l => l.GroupId == g
                            && l.Latitude >= req.Latitude - degLat && l.Latitude <= req.Latitude + degLat
                            && l.Longitude >= req.Longitude - degLon && l.Longitude <= req.Longitude + degLon)
                .ToListAsync(ct);
            var hit = candidates
                .Select(l => new { l.Id, Dist = Haversine(req.Latitude, req.Longitude, l.Latitude, l.Longitude) })
                .Where(x => x.Dist <= NearbyRadiusMeters)
                .OrderBy(x => x.Dist)
                .FirstOrDefault();
            if (hit is not null) matchedLocation = hit.Id;
        }

        var row = new CheckIn
        {
            UserId = userId,
            GroupId = req.GroupId,
            LocationId = matchedLocation,
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            CapturedAt = req.CapturedAt.HasValue
                ? DateTime.SpecifyKind(req.CapturedAt.Value, DateTimeKind.Utc)
                : DateTime.UtcNow,
            Notes = (req.Notes ?? "").Trim(),
        };
        _db.CheckIns.Add(row);
        await _db.SaveChangesAsync(ct);
        return row.ToDto();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var row = await _db.CheckIns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (row is null) return NotFound();
        if (row.UserId != userId) return Forbid();
        _db.CheckIns.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private Task<bool> IsMember(Guid groupId, string userId, CancellationToken ct)
        => _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    private async Task<bool> IsAdmin(Guid groupId, string userId, CancellationToken ct)
    {
        var owner = await _db.Groups.AsNoTracking()
            .Where(g => g.Id == groupId).Select(g => g.OwnerId).FirstOrDefaultAsync(ct);
        if (owner == userId) return true;
        return await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId && m.Role == "admin", ct);
    }

    private static double Haversine(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6_371_000;
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180)
              * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * R * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
