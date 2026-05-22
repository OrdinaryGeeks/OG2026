using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

/// <summary>
/// Lists the currently authenticated user's own PriceProof submissions so
/// the website can show them on a "My Submissions" page.
/// </summary>
[ApiController]
[Authorize]
[Route("api/priceproof/me")]
public class MySubmissionsController : ControllerBase
{
    private readonly PriceProofDbContext _db;

    public MySubmissionsController(PriceProofDbContext db) { _db = db; }

    public record MyPriceEntry(
        long PriceEntryId,
        long ItemId,
        string ItemName,
        string ItemSlug,
        decimal Price,
        string Currency,
        decimal? OriginalPrice,
        bool IsAdvertisedSale,
        string? SaleLabel,
        DateTime ObservedAt,
        string? PhotoUrl,
        bool PhotoIsPublic,
        PriceEntryStatus Status);

    [HttpGet("submissions")]
    public async Task<ActionResult<IEnumerable<MyPriceEntry>>> ListMine([FromQuery] int take = 100, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);
        var userId = User.GetUserId();
        var rows = await _db.PriceEntries
            .AsNoTracking()
            .Where(p => p.SubmittedByUserId == userId)
            .OrderByDescending(p => p.ObservedAt)
            .Take(take)
            .Join(_db.Items.AsNoTracking(), p => p.ItemId, i => i.ItemId, (p, i) => new MyPriceEntry(
                p.PriceEntryId, p.ItemId, i.CanonicalName, i.Slug,
                p.Price, p.Currency, p.OriginalPrice, p.IsAdvertisedSale, p.SaleLabel,
                p.ObservedAt, p.PhotoIsPublic ? p.PhotoUrl : null, p.PhotoIsPublic, p.Status))
            .ToListAsync(ct);
        return Ok(rows);
    }
}
