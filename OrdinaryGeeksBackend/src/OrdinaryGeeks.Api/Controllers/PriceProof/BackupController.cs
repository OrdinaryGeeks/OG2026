using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

/// <summary>
/// Read-only data-takeout for a price-tracker user: every submission
/// they've ever made (across all items), as a single JSON envelope. The
/// mobile "Download from cloud" flow saves it to disk so the user has
/// a personal copy / device-migration artefact.
///
/// No POST counterpart: price entries are timestamped observations and
/// a bulk re-import would create stale duplicates with no way to verify
/// authenticity.
/// </summary>
[ApiController]
[Authorize]
[Route("api/priceproof/backup")]
public class BackupController : ControllerBase
{
    private readonly PriceProofDbContext _db;

    public BackupController(PriceProofDbContext db) => _db = db;

    public record PriceProofBackupResponse(
        int Version,
        DateTime ExportedAt,
        string UserId,
        IReadOnlyList<MySubmissionsController.MyPriceEntry> Submissions);

    [HttpGet]
    public async Task<ActionResult<PriceProofBackupResponse>> Export(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.PriceEntries
            .AsNoTracking()
            .Where(p => p.SubmittedByUserId == userId)
            .OrderByDescending(p => p.ObservedAt)
            .Join(_db.Items.AsNoTracking(), p => p.ItemId, i => i.ItemId,
                (p, i) => new MySubmissionsController.MyPriceEntry(
                    p.PriceEntryId, p.ItemId, i.CanonicalName, i.Slug,
                    p.Price, p.Currency, p.OriginalPrice, p.IsAdvertisedSale, p.SaleLabel,
                    p.ObservedAt, p.PhotoIsPublic ? p.PhotoUrl : null, p.PhotoIsPublic, p.Status))
            .ToListAsync(ct);

        return new PriceProofBackupResponse(
            Version: 1,
            ExportedAt: DateTime.UtcNow,
            UserId: userId,
            Submissions: rows);
    }
}
