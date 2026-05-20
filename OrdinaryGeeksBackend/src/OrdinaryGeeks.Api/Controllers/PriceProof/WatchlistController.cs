using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

[ApiController]
[Route("api/priceproof/watchlist")]
[Authorize]
public class WatchlistController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    public WatchlistController(PriceProofDbContext db) { _db = db; }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var userId = User.GetUserId();
        var entries = await _db.Watchlists
            .Where(w => w.UserId == userId)
            .Join(_db.Items, w => w.ItemId, i => i.ItemId, (w, i) => new
            {
                w.WatchlistId,
                w.ItemId,
                Slug = i.Slug,
                Name = i.CanonicalName,
                Brand = i.Brand,
                Image = i.DefaultImageUrl,
                w.TargetPrice,
                w.AlertOnAnyRealLow,
                w.AlertOnGenuineDeal,
                w.AlertOnFakeSale,
                CurrentLowest = i.Analysis!.CurrentLowestPrice,
                Median90 = i.Analysis.Median90DayPrice,
                w.LastAlertedAt
            })
            .OrderByDescending(w => w.WatchlistId)
            .ToListAsync();
        return Ok(entries);
    }

    [HttpPost]
    public async Task<IActionResult> Add([FromBody] AddWatchlistRequest req)
    {
        var userId = User.GetUserId();

        var existing = await _db.Watchlists
            .FirstOrDefaultAsync(w => w.UserId == userId && w.ItemId == req.ItemId);
        if (existing != null)
        {
            // Idempotent — update preferences if supplied
            existing.TargetPrice = req.TargetPrice ?? existing.TargetPrice;
            existing.AlertOnAnyRealLow = req.AlertOnAnyRealLow ?? existing.AlertOnAnyRealLow;
            existing.AlertOnGenuineDeal = req.AlertOnGenuineDeal ?? existing.AlertOnGenuineDeal;
            existing.AlertOnFakeSale = req.AlertOnFakeSale ?? existing.AlertOnFakeSale;
            existing.Currency = req.Currency ?? existing.Currency;
            existing.Notes = req.Notes ?? existing.Notes;
            await _db.SaveChangesAsync();
            return Ok(new { watchlistId = existing.WatchlistId, updated = true });
        }

        if (!await _db.Items.AnyAsync(i => i.ItemId == req.ItemId))
            return NotFound(new { message = "Item not found." });

        var w = new Watchlist
        {
            UserId = userId,
            ItemId = req.ItemId,
            TargetPrice = req.TargetPrice,
            AlertOnAnyRealLow = req.AlertOnAnyRealLow ?? true,
            AlertOnGenuineDeal = req.AlertOnGenuineDeal ?? true,
            AlertOnFakeSale = req.AlertOnFakeSale ?? false,
            Currency = req.Currency ?? "USD",
            Notes = req.Notes
        };
        _db.Watchlists.Add(w);
        await _db.SaveChangesAsync();
        return Created($"/api/watchlist/{w.WatchlistId}", new { watchlistId = w.WatchlistId });
    }

    [HttpDelete("{watchlistId:long}")]
    public async Task<IActionResult> Remove(long watchlistId)
    {
        var userId = User.GetUserId();
        var w = await _db.Watchlists.FindAsync(watchlistId);
        if (w == null || w.UserId != userId) return NotFound();
        _db.Watchlists.Remove(w);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public record AddWatchlistRequest(
    long ItemId,
    decimal? TargetPrice,
    bool? AlertOnAnyRealLow,
    bool? AlertOnGenuineDeal,
    bool? AlertOnFakeSale,
    string? Currency,
    string? Notes
);
