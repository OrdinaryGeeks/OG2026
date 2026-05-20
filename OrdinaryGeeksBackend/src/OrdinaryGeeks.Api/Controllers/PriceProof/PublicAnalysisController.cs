using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

/// <summary>
/// Public, unauthenticated endpoints for reading item history. Used by both
/// the public web pages and any external integrations.
/// </summary>
[ApiController]
[Route("api/priceproof/public")]
public class PublicAnalysisController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    public PublicAnalysisController(PriceProofDbContext db) { _db = db; }

    [HttpGet("items/{slug}")]
    [ResponseCache(Duration = 900, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetItemBundle(string slug)
    {
        var item = await _db.Items
            .Include(i => i.Analysis)
            .FirstOrDefaultAsync(i => i.Slug == slug && i.IsPublic);
        if (item == null) return NotFound();

        // Last 365 days of accepted price entries with retailer info
        var cutoff = DateTime.UtcNow.AddDays(-365);
        var entries = await _db.PriceEntries
            .Where(p => p.ItemId == item.ItemId
                        && p.Status == PriceEntryStatus.Active
                        && !p.OutlierFlag
                        && p.ObservedAt >= cutoff)
            .Include(p => p.Source).ThenInclude(s => s.Retailer)
            .OrderBy(p => p.ObservedAt)
            .Select(p => new
            {
                p.PriceEntryId,
                p.Price,
                p.Currency,
                p.OriginalPrice,
                p.IsAdvertisedSale,
                p.SaleLabel,
                p.ObservedAt,
                PhotoUrl = p.PhotoIsPublic ? p.PhotoUrl : null,
                Retailer = p.Source.Retailer.Name,
                p.Source.SourceType,
                p.Source.City,
                p.Source.Region
            })
            .ToListAsync();

        // Latest fake-sale flags for narrative
        var recentFlags = await _db.FakeSaleFlags
            .Where(f => f.ItemId == item.ItemId)
            .OrderByDescending(f => f.DetectedAt)
            .Take(10)
            .ToListAsync();

        return Ok(new
        {
            item.ItemId,
            item.Slug,
            item.CanonicalName,
            item.Brand,
            item.Category,
            item.Description,
            item.DefaultImageUrl,
            Analysis = item.Analysis,
            Entries = entries,
            RecentFlags = recentFlags
        });
    }

    [HttpGet("items")]
    [ResponseCache(Duration = 600, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> ListItems(
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery] int take = 30,
        [FromQuery] int skip = 0)
    {
        take = Math.Clamp(take, 1, 100);
        skip = Math.Max(0, skip);

        var query = _db.Items.AsQueryable().Where(i => i.IsPublic);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(i => EF.Functions.Like(i.CanonicalName, $"%{q}%"));
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(i => i.Category == category);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(i => i.CreatedAt)
            .Skip(skip).Take(take)
            .Include(i => i.Analysis)
            .Select(i => new
            {
                i.ItemId,
                i.Slug,
                i.CanonicalName,
                i.Brand,
                i.Category,
                i.DefaultImageUrl,
                i.Analysis!.Median90DayPrice,
                i.Analysis.CurrentLowestPrice,
                i.Analysis.LastObservedAt,
                i.Analysis.TotalEntries
            })
            .ToListAsync();

        return Ok(new { total, items });
    }
}
