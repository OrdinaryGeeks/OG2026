using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Dtos;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Util;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

[ApiController]
[Route("api/priceproof/items")]
public class ItemsController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    public ItemsController(PriceProofDbContext db) { _db = db; }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ItemResponse>> Create([FromBody] CreateItemRequest req)
    {
        var userId = User.GetUserId();

        // Dedupe by barcode if provided
        if (!string.IsNullOrEmpty(req.Barcode))
        {
            var existing = await _db.Items.FirstOrDefaultAsync(i => i.Barcode == req.Barcode);
            if (existing != null) return Ok(ToResponse(existing));
        }

        var item = new Item
        {
            CanonicalName = req.CanonicalName,
            Brand = req.Brand,
            Category = req.Category,
            Barcode = req.Barcode,
            Sku = req.Sku,
            Description = req.Description,
            DefaultImageUrl = req.DefaultImageUrl,
            CreatedByUserId = userId,
            IsPublic = req.IsPublic,
            Slug = SlugGenerator.Generate(req.CanonicalName)
        };

        _db.Items.Add(item);
        await _db.SaveChangesAsync();

        // Append item id to slug to guarantee uniqueness
        item.Slug = SlugGenerator.Generate(req.CanonicalName, item.ItemId);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { itemId = item.ItemId }, ToResponse(item));
    }

    [HttpGet("{itemId:long}")]
    public async Task<ActionResult<ItemResponse>> GetById(long itemId)
    {
        var item = await _db.Items.FindAsync(itemId);
        return item == null ? NotFound() : Ok(ToResponse(item));
    }

    [HttpGet("by-slug/{slug}")]
    public async Task<ActionResult<ItemResponse>> GetBySlug(string slug)
    {
        var item = await _db.Items.FirstOrDefaultAsync(i => i.Slug == slug);
        return item == null ? NotFound() : Ok(ToResponse(item));
    }

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<ItemResponse>>> Search(
        [FromQuery] string? q,
        [FromQuery] string? barcode,
        [FromQuery] int take = 20)
    {
        take = Math.Clamp(take, 1, 100);
        var query = _db.Items.AsQueryable().Where(i => i.IsPublic);
        if (!string.IsNullOrWhiteSpace(barcode))
            query = query.Where(i => i.Barcode == barcode);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(i => EF.Functions.Like(i.CanonicalName, $"%{q}%"));

        var results = await query.OrderBy(i => i.CanonicalName).Take(take).ToListAsync();
        return Ok(results.Select(ToResponse));
    }

    private static ItemResponse ToResponse(Item i) => new(
        i.ItemId, i.Slug, i.CanonicalName, i.Brand, i.Category, i.Barcode, i.Sku,
        i.Description, i.DefaultImageUrl, i.IsPublic, i.CreatedAt);
}
