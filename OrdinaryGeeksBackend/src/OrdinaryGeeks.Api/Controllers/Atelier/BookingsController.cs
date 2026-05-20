using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Domain;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

[ApiController]
[Authorize]
[Route("api/atelier/bookings")]
[Tags("Atelier · Bookings")]
public class BookingsController : ControllerBase
{
    private readonly AtelierDbContext _db;
    private readonly CurrentUserAccessor _user;

    public BookingsController(AtelierDbContext db, CurrentUserAccessor user) { _db = db; _user = user; }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BookingDto>>> List(
        [FromQuery] string role = "client",
        [FromQuery] Guid? vendorId = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        IQueryable<Booking> q = _db.Bookings.Include(b => b.Vendor).Include(b => b.Service).AsNoTracking();

        if (role == "vendor")
        {
            // Show bookings against any vendor the caller owns. Optional
            // vendorId narrows to a single vendor — the vendor-owner UI uses
            // this when the user owns more than one shop.
            var ownedVendorIds = await _db.Vendors.AsNoTracking()
                .Where(v => v.OwnerId == userId)
                .Select(v => v.Id)
                .ToListAsync(ct);
            if (vendorId is { } vid)
            {
                // Reject vendorId for vendors the caller doesn't own; otherwise
                // a curious client could probe other vendors' booking lists by
                // varying the query param.
                if (!ownedVendorIds.Contains(vid)) return Forbid();
                q = q.Where(b => b.VendorId == vid);
            }
            else
            {
                q = q.Where(b => ownedVendorIds.Contains(b.VendorId));
            }
        }
        else
        {
            // Default to client-scoped to avoid accidental data exposure
            // when the role param is omitted or unknown.
            q = q.Where(b => b.ClientId == userId);
        }

        if (!string.IsNullOrEmpty(status)) q = q.Where(b => b.Status == status);

        var rows = await q.OrderByDescending(b => b.StartsAt).ToListAsync(ct);
        return rows.Select(b => b.ToDto()).ToList();
    }

    /// <summary>Vendor decides on a pending booking: confirm or decline. Only
    /// the vendor owner can call this. Optional <c>SuggestedStartsAt</c>
    /// counter-offer shifts the start (and recomputes the end from the
    /// service duration); the booking stays pending in that case so the
    /// client can accept the new time via a fresh create.</summary>
    [HttpPost("{id:guid}/decide")]
    public async Task<ActionResult<BookingDto>> Decide(
        Guid id,
        [FromBody] DecideBookingRequest req,
        CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        if (req.Decision is not ("confirm" or "decline"))
            return BadRequest(new { message = "Decision must be 'confirm' or 'decline'." });

        var booking = await _db.Bookings
            .Include(b => b.Vendor)
            .Include(b => b.Service)
            .FirstOrDefaultAsync(b => b.Id == id, ct);
        if (booking is null) return NotFound();
        if (booking.Vendor!.OwnerId != userId) return Forbid();
        if (booking.Status != "pending")
            return Conflict(new { message = $"Booking already {booking.Status}." });

        booking.VendorNote = req.VendorNote;
        if (req.Decision == "confirm")
        {
            // Counter-offers stay pending so the client must accept the new
            // time — we don't silently re-time a confirmed booking without
            // the client's explicit re-confirm.
            if (req.SuggestedStartsAt is { } newStart && newStart != booking.StartsAt)
            {
                var dur = booking.Service?.DurationMinutes ?? (int)(booking.EndsAt - booking.StartsAt).TotalMinutes;
                booking.StartsAt = DateTime.SpecifyKind(newStart, DateTimeKind.Utc);
                booking.EndsAt = booking.StartsAt.AddMinutes(dur);
                // Status remains 'pending' so the client sees the proposal.
            }
            else
            {
                booking.Status = "confirmed";
            }
        }
        else
        {
            booking.Status = "declined";
        }
        booking.DecidedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return booking.ToDto();
    }

    [HttpPost]
    public async Task<ActionResult<BookingDto>> Create([FromBody] CreateBookingRequest req, CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        var svc = await _db.Services.FirstOrDefaultAsync(s => s.Id == req.ServiceId, ct);
        if (svc is null) return BadRequest(new { message = "Service not found." });

        var booking = new Booking
        {
            ClientId = userId,
            VendorId = req.VendorId,
            ServiceId = req.ServiceId,
            StartsAt = req.StartsAt,
            EndsAt = req.StartsAt.AddMinutes(svc.DurationMinutes),
            ClientNote = req.ClientNote,
            Status = "pending",
            CreatedAt = DateTime.UtcNow,
        };
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync(ct);
        return booking.ToDto();
    }
}
