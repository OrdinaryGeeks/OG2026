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
[Route("api/canvasvoices/groups/{groupId:guid}/locations")]
[Tags("CanvasVoices · Locations")]
public class LocationsController : ControllerBase
{
    private readonly CanvasVoicesDbContext _db;

    public LocationsController(CanvasVoicesDbContext db) { _db = db; }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<LocationDto>>> List(Guid groupId, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (!await IsMember(groupId, userId, ct)) return Forbid();
        var rows = await _db.Locations.AsNoTracking()
            .Where(l => l.GroupId == groupId)
            .OrderBy(l => l.Name)
            .ToListAsync(ct);
        return rows.Select(r => r.ToDto()).ToList();
    }

    /// <summary>Any group member can pin a Location. Pins are write-once
    /// for now (no edit endpoint) — campaigns tend to want an audit
    /// trail of "who said this place existed." Add update later if a
    /// real correction-flow use case shows up.</summary>
    [HttpPost]
    public async Task<ActionResult<LocationDto>> Create(
        Guid groupId, [FromBody] CreateLocationRequest req, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (!await IsMember(groupId, userId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { message = "Name is required." });
        if (req.Latitude is < -90 or > 90 || req.Longitude is < -180 or > 180)
            return BadRequest(new { message = "Latitude/Longitude out of range." });

        var loc = new Location
        {
            GroupId = groupId,
            Name = req.Name.Trim(),
            Address = (req.Address ?? "").Trim(),
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            CreatedByUserId = userId,
            Notes = (req.Notes ?? "").Trim(),
            CreatedAt = DateTime.UtcNow,
        };
        _db.Locations.Add(loc);
        await _db.SaveChangesAsync(ct);
        return loc.ToDto();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid groupId, Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var loc = await _db.Locations.FirstOrDefaultAsync(l => l.Id == id && l.GroupId == groupId, ct);
        if (loc is null) return NotFound();
        // Either the member who pinned it (within their own contribution)
        // or any admin can remove it. Stops admins from being unable to
        // tidy up bad pins, and lets a contributor self-correct.
        if (loc.CreatedByUserId != userId && !await IsAdmin(groupId, userId, ct)) return Forbid();
        _db.Locations.Remove(loc);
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
}
