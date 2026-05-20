using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

[ApiController]
[Route("api/priceproof/scrape-targets")]
[Authorize]
public class ScrapeTargetsController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    public ScrapeTargetsController(PriceProofDbContext db) { _db = db; }

    [HttpGet]
    public async Task<IActionResult> Mine()
    {
        var userId = User.GetUserId();
        var list = await _db.ScrapeTargets
            .Where(t => t.CreatedByUserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new
            {
                t.ScrapeTargetId, t.Url, t.ItemId, t.SourceId,
                t.Enabled, t.IntervalMinutes, t.NextRunAt, t.LastRunAt,
                t.LastStatus, t.ConsecutiveFailures, t.ParserStrategy
            })
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateScrapeTargetRequest req)
    {
        var userId = User.GetUserId();

        if (!await _db.Items.AnyAsync(i => i.ItemId == req.ItemId))
            return NotFound(new { message = "Item not found." });
        var source = await _db.Sources.FindAsync(req.SourceId);
        if (source == null) return NotFound(new { message = "Source not found." });
        if (source.SourceType != SourceType.Online || string.IsNullOrEmpty(source.Url))
            return BadRequest(new { message = "Source must be an online listing." });

        if (!Uri.TryCreate(req.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "http" && uri.Scheme != "https"))
            return BadRequest(new { message = "Invalid URL." });

        // Dedupe
        var existing = await _db.ScrapeTargets.FirstOrDefaultAsync(t =>
            t.ItemId == req.ItemId && t.SourceId == req.SourceId && t.Url == req.Url);
        if (existing != null)
        {
            existing.Enabled = true;
            existing.IntervalMinutes = req.IntervalMinutes ?? existing.IntervalMinutes;
            await _db.SaveChangesAsync();
            return Ok(new { scrapeTargetId = existing.ScrapeTargetId, updated = true });
        }

        var t = new ScrapeTarget
        {
            CreatedByUserId = userId,
            ItemId = req.ItemId,
            SourceId = req.SourceId,
            Url = req.Url,
            Enabled = true,
            IntervalMinutes = req.IntervalMinutes ?? 360,
            NextRunAt = DateTime.UtcNow.AddMinutes(2),
            ParserStrategy = req.ParserStrategy ?? "JsonLd",
            PriceSelector = req.PriceSelector
        };
        _db.ScrapeTargets.Add(t);
        await _db.SaveChangesAsync();
        return Created($"/api/scrape-targets/{t.ScrapeTargetId}",
            new { scrapeTargetId = t.ScrapeTargetId });
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Disable(long id)
    {
        var userId = User.GetUserId();
        var t = await _db.ScrapeTargets.FindAsync(id);
        if (t == null || t.CreatedByUserId != userId) return NotFound();
        t.Enabled = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public record CreateScrapeTargetRequest(
    long ItemId,
    long SourceId,
    string Url,
    int? IntervalMinutes,
    string? ParserStrategy,
    string? PriceSelector
);
