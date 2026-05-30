using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

/// <summary>
/// Read-only data-takeout for the signed-in client. Returns every booking
/// the user has made (across all vendors) plus every review they've
/// authored, as a single JSON envelope.
///
/// This is the mobile "Download from cloud" target — the client app
/// already fetches live data for the bookings screen, so the download
/// flow saves the envelope to disk for the user's own records / for
/// device migration, not for re-populating an in-app read cache.
///
/// There's deliberately no POST counterpart: bookings can't be created
/// in bulk arbitrarily (they're against real vendor availability), and
/// reviews are gated on a completed booking. Re-import would be a no-op.
/// </summary>
[ApiController]
[Authorize]
[Route("api/atelier/backup")]
[Tags("Atelier · Backup")]
public class BackupController : ControllerBase
{
    private readonly AtelierDbContext _db;
    private readonly CurrentUserAccessor _user;

    public BackupController(AtelierDbContext db, CurrentUserAccessor user)
    {
        _db = db;
        _user = user;
    }

    public record AtelierBackupResponse(
        int Version,
        DateTime ExportedAt,
        string UserId,
        IReadOnlyList<BookingDto> Bookings,
        IReadOnlyList<ReviewDto> Reviews);

    [HttpGet]
    public async Task<ActionResult<AtelierBackupResponse>> Export(CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();

        var bookings = await _db.Bookings
            .Include(b => b.Vendor)
            .Include(b => b.Service)
            .AsNoTracking()
            .Where(b => b.ClientId == userId)
            .OrderByDescending(b => b.StartsAt)
            .ToListAsync(ct);

        var reviews = await _db.Reviews
            .AsNoTracking()
            .Where(r => r.ClientId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        return new AtelierBackupResponse(
            Version: 1,
            ExportedAt: DateTime.UtcNow,
            UserId: userId,
            Bookings: bookings.Select(b => b.ToDto()).ToList(),
            Reviews: reviews.Select(r => r.ToDto()).ToList());
    }
}
