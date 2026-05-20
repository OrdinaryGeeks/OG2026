using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Manages a signed-in user's personal food library and exposes the
/// global (admin-curated) list to read-only consumers.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/foods")]
public class FoodsController : ControllerBase
{
    private readonly TLifeDbContext _db;

    public FoodsController(TLifeDbContext db) => _db = db;

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    // ── User's private food items ──────────────────────────────────────────

    /// <summary>List my food items, optionally filtered by name/brand.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResponse<FoodItemDto>>> GetMine(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        [FromQuery] DateTime? updatedSince = null)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 1;
        if (pageSize > 500) pageSize = 500;

        var uid = CurrentUserId;
        var query = _db.UserFoodItems
            .AsNoTracking()
            .Where(x => x.UserId == uid);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var like = $"%{q}%";
            query = query.Where(x =>
                EF.Functions.Like(x.Name, like) ||
                EF.Functions.Like(x.Brand, like));
        }

        if (updatedSince.HasValue)
            query = query.Where(x => x.UpdatedAt > updatedSince.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new PagedResponse<FoodItemDto>
        {
            Items = items.Select(FoodItemDto.FromUser).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize,
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FoodItemDto>> GetById(Guid id)
    {
        var uid = CurrentUserId;
        var item = await _db.UserFoodItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (item == null) return NotFound();
        return Ok(FoodItemDto.FromUser(item));
    }

    [HttpPost]
    public async Task<ActionResult<FoodItemDto>> Create(
        CreateFoodItemRequest req)
    {
        var uid = CurrentUserId;

        // If the client sends a stable ClientId we already have, treat this
        // as an upsert so the Flutter app can sync without duplicating rows.
        UserFoodItem? existing = null;
        if (!string.IsNullOrEmpty(req.ClientId))
        {
            existing = await _db.UserFoodItems.FirstOrDefaultAsync(
                x => x.UserId == uid && x.ClientId == req.ClientId);
        }

        if (existing != null)
        {
            existing.Name = req.Name;
            existing.Brand = req.Brand;
            existing.ServingSize = req.ServingSize;
            existing.ServingUnit = req.ServingUnit;
            existing.Nutrition = req.Nutrition;
            existing.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return Ok(FoodItemDto.FromUser(existing));
        }

        var newItem = new UserFoodItem
        {
            UserId = uid,
            Name = req.Name,
            Brand = req.Brand,
            ServingSize = req.ServingSize,
            ServingUnit = req.ServingUnit,
            ClientId = req.ClientId,
            Nutrition = req.Nutrition,
        };
        _db.UserFoodItems.Add(newItem);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = newItem.Id },
            FoodItemDto.FromUser(newItem));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FoodItemDto>> Update(
        Guid id, CreateFoodItemRequest req)
    {
        var uid = CurrentUserId;
        var item = await _db.UserFoodItems
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (item == null) return NotFound();

        item.Name = req.Name;
        item.Brand = req.Brand;
        item.ServingSize = req.ServingSize;
        item.ServingUnit = req.ServingUnit;
        item.Nutrition = req.Nutrition;
        item.ClientId = req.ClientId ?? item.ClientId;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(FoodItemDto.FromUser(item));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var uid = CurrentUserId;
        var item = await _db.UserFoodItems
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (item == null) return NotFound();
        _db.UserFoodItems.Remove(item);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Bulk upload from the Flutter client. Client sends every local food
    /// keyed by ClientId; the server upserts each one. Useful for first-time
    /// sync after registering.
    /// </summary>
    [HttpPost("bulk")]
    public async Task<ActionResult<IEnumerable<FoodItemDto>>> BulkUpsert(
        [FromBody] List<CreateFoodItemRequest> items)
    {
        var uid = CurrentUserId;
        if (items.Count == 0) return Ok(Array.Empty<FoodItemDto>());

        // Pull existing rows for any ClientIds in this batch.
        var clientIds = items
            .Where(x => !string.IsNullOrEmpty(x.ClientId))
            .Select(x => x.ClientId!)
            .ToList();
        var existing = await _db.UserFoodItems
            .Where(x => x.UserId == uid && clientIds.Contains(x.ClientId!))
            .ToDictionaryAsync(x => x.ClientId!, x => x);

        var output = new List<UserFoodItem>(items.Count);
        foreach (var req in items)
        {
            UserFoodItem? row = null;
            if (!string.IsNullOrEmpty(req.ClientId))
                existing.TryGetValue(req.ClientId, out row);

            if (row == null)
            {
                row = new UserFoodItem
                {
                    UserId = uid,
                    ClientId = req.ClientId,
                };
                _db.UserFoodItems.Add(row);
            }
            row.Name = req.Name;
            row.Brand = req.Brand;
            row.ServingSize = req.ServingSize;
            row.ServingUnit = req.ServingUnit;
            row.Nutrition = req.Nutrition;
            row.UpdatedAt = DateTime.UtcNow;
            output.Add(row);
        }
        await _db.SaveChangesAsync();
        return Ok(output.Select(FoodItemDto.FromUser).ToList());
    }

    // ── Global (admin-curated) food list ───────────────────────────────────

    /// <summary>
    /// Read-only global food list (admin-curated). Any signed-in user may
    /// fetch this list. Use it to populate "search the cloud" autocomplete
    /// without polluting the user's personal library.
    /// </summary>
    [HttpGet("global")]
    public async Task<ActionResult<PagedResponse<FoodItemDto>>> GetGlobal(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        [FromQuery] DateTime? updatedSince = null)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 1;
        if (pageSize > 500) pageSize = 500;

        var query = _db.GlobalFoodItems
            .AsNoTracking()
            .Where(x => x.IsPublished);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var like = $"%{q}%";
            query = query.Where(x =>
                EF.Functions.Like(x.Name, like) ||
                EF.Functions.Like(x.Brand, like));
        }

        if (updatedSince.HasValue)
            query = query.Where(x => x.UpdatedAt > updatedSince.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new PagedResponse<FoodItemDto>
        {
            Items = items.Select(FoodItemDto.FromGlobal).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize,
        });
    }

    [HttpGet("global/{id:guid}")]
    public async Task<ActionResult<FoodItemDto>> GetGlobalById(Guid id)
    {
        var item = await _db.GlobalFoodItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (item == null) return NotFound();
        return Ok(FoodItemDto.FromGlobal(item));
    }
}
