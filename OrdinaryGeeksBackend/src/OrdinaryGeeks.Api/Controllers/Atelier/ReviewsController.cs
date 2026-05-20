using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Domain;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

/// <summary>
/// Reviews (1-5 stars + body) posted by clients after a booking completes.
/// One review per booking, enforced by the unique index on <c>BookingId</c>.
/// Public read (no auth) so vendor pages can show reviews to anyone; write
/// paths are client-owned.
///
/// <para>
/// On insert/update/delete we recompute the parent vendor's
/// <see cref="Vendor.Rating"/> and <see cref="Vendor.ReviewCount"/> in-line.
/// This is a small N (reviews per vendor) and a single SaveChanges, so we
/// trade the eventual-consistency of a background job for simpler semantics.
/// </para>
/// </summary>
[ApiController]
[Route("api/atelier/reviews")]
[Tags("Atelier · Reviews")]
public class ReviewsController : ControllerBase
{
    private readonly AtelierDbContext _db;
    private readonly CurrentUserAccessor _user;

    public ReviewsController(AtelierDbContext db, CurrentUserAccessor user)
    {
        _db = db;
        _user = user;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<ReviewDto>>> List(
        [FromQuery] Guid? vendorId,
        [FromQuery] Guid? bookingId,
        [FromQuery] int take = 50,
        [FromQuery] int skip = 0,
        CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 100);
        skip = Math.Max(0, skip);

        IQueryable<Review> q = _db.Reviews.AsNoTracking();
        if (vendorId is { } v) q = q.Where(r => r.VendorId == v);
        if (bookingId is { } b) q = q.Where(r => r.BookingId == b);

        var rows = await q
            .OrderByDescending(r => r.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
        return rows.Select(r => r.ToDto()).ToList();
    }

    /// <summary>Rating summary for a vendor (average + count). Pulled from
    /// the Vendor row, which is kept in sync by Create/Update/Delete on this
    /// controller — no extra aggregation query.</summary>
    [HttpGet("vendors/{vendorId:guid}/summary")]
    [AllowAnonymous]
    public async Task<ActionResult<VendorRatingSummary>> Summary(Guid vendorId, CancellationToken ct)
    {
        var v = await _db.Vendors.AsNoTracking()
            .Where(x => x.Id == vendorId)
            .Select(x => new { x.Rating, x.ReviewCount })
            .FirstOrDefaultAsync(ct);
        return v is null
            ? NotFound()
            : new VendorRatingSummary(v.Rating, v.ReviewCount);
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ReviewDto>> Create(
        [FromBody] CreateReviewRequest req,
        CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        if (req.Rating < 1 || req.Rating > 5)
            return BadRequest(new { message = "Rating must be 1-5." });

        var booking = await _db.Bookings.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == req.BookingId, ct);
        if (booking is null) return NotFound(new { message = "Booking not found." });
        if (booking.ClientId != userId) return Forbid();
        if (booking.Status != "confirmed")
            return Conflict(new { message = "Only confirmed bookings can be reviewed." });
        if (booking.EndsAt > DateTime.UtcNow)
            return Conflict(new { message = "Booking has not finished yet." });

        // Unique index on BookingId enforces one review per booking at the DB
        // layer; check here too for a clean 409 instead of an EF exception.
        var alreadyReviewed = await _db.Reviews.AnyAsync(r => r.BookingId == req.BookingId, ct);
        if (alreadyReviewed) return Conflict(new { message = "Booking has already been reviewed." });

        var review = new Review
        {
            BookingId = booking.Id,
            ClientId = userId,
            VendorId = booking.VendorId,
            Rating = (byte)req.Rating,
            Body = req.Body,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Reviews.Add(review);

        await RecomputeRatingAsync(booking.VendorId, ct);
        await _db.SaveChangesAsync(ct);
        return review.ToDto();
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<ReviewDto>> Update(
        Guid id,
        [FromBody] UpdateReviewRequest req,
        CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        if (req.Rating < 1 || req.Rating > 5)
            return BadRequest(new { message = "Rating must be 1-5." });

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (review is null) return NotFound();
        if (review.ClientId != userId) return Forbid();

        review.Rating = (byte)req.Rating;
        review.Body = req.Body;
        review.EditedAt = DateTime.UtcNow;

        await RecomputeRatingAsync(review.VendorId, ct);
        await _db.SaveChangesAsync(ct);
        return review.ToDto();
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (review is null) return NotFound();
        if (review.ClientId != userId) return Forbid();

        var vendorId = review.VendorId;
        _db.Reviews.Remove(review);
        await RecomputeRatingAsync(vendorId, ct, excludeReviewId: review.Id);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Recomputes <c>Vendor.Rating</c> + <c>Vendor.ReviewCount</c> from the
    /// remaining reviews. Pass <paramref name="excludeReviewId"/> when the
    /// caller has staged a delete that hasn't been saved yet so the count
    /// reflects post-save state.
    /// </summary>
    private async Task RecomputeRatingAsync(Guid vendorId, CancellationToken ct, Guid? excludeReviewId = null)
    {
        var q = _db.Reviews.AsNoTracking().Where(r => r.VendorId == vendorId);
        if (excludeReviewId is { } x) q = q.Where(r => r.Id != x);
        var stats = await q
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Sum = g.Sum(r => (int)r.Rating) })
            .FirstOrDefaultAsync(ct);

        var vendor = await _db.Vendors.FirstOrDefaultAsync(v => v.Id == vendorId, ct);
        if (vendor is null) return;
        if (stats is null || stats.Count == 0)
        {
            vendor.Rating = 0m;
            vendor.ReviewCount = 0;
        }
        else
        {
            vendor.Rating = Math.Round((decimal)stats.Sum / stats.Count, 1);
            vendor.ReviewCount = stats.Count;
        }
    }
}
