using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.Api.Controllers.TLife;

[ApiController]
[Authorize]
[Route("api/tlife/meals")]
public class MealsController : ControllerBase
{
    private readonly TLifeDbContext _db;
    public MealsController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MealEntryDto>>> Get(
        [FromQuery] string? from = null, [FromQuery] string? to = null)
    {
        var q = _db.Meals.AsNoTracking().Where(x => x.UserId == Uid);
        if (!string.IsNullOrEmpty(from))
            q = q.Where(x => string.Compare(x.Date, from) >= 0);
        if (!string.IsNullOrEmpty(to))
            q = q.Where(x => string.Compare(x.Date, to) <= 0);
        var rows = await q.OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAt).ToListAsync();
        return Ok(rows.Select(MealEntryDto.From));
    }

    [HttpPost]
    public async Task<ActionResult<MealEntryDto>> Create(CreateMealRequest req)
    {
        MealEntry? existing = null;
        if (!string.IsNullOrEmpty(req.ClientId))
        {
            existing = await _db.Meals.FirstOrDefaultAsync(x =>
                x.UserId == Uid && x.ClientId == req.ClientId);
        }
        if (existing != null)
        {
            Apply(existing, req);
            existing.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return Ok(MealEntryDto.From(existing));
        }
        var m = new MealEntry { UserId = Uid, ClientId = req.ClientId };
        Apply(m, req);
        _db.Meals.Add(m);
        await _db.SaveChangesAsync();
        return Ok(MealEntryDto.From(m));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MealEntryDto>> Update(
        Guid id, CreateMealRequest req)
    {
        var m = await _db.Meals.FirstOrDefaultAsync(x =>
            x.Id == id && x.UserId == Uid);
        if (m == null) return NotFound();
        Apply(m, req);
        m.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(MealEntryDto.From(m));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var m = await _db.Meals.FirstOrDefaultAsync(x =>
            x.Id == id && x.UserId == Uid);
        if (m == null) return NotFound();
        _db.Meals.Remove(m);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static void Apply(MealEntry m, CreateMealRequest r)
    {
        m.Date = r.Date;
        m.Category = r.Category;
        m.Type = r.Type;
        m.Name = r.Name;
        m.Size = r.Size;
        m.SizeUnit = r.SizeUnit;
        m.Calories = r.Calories;
        m.Notes = r.Notes;
        m.TimeEaten = r.TimeEaten;
        m.FoodItemId = r.FoodItemId;
        m.ServingsConsumed = r.ServingsConsumed;
        m.Nutrition = r.Nutrition;
    }
}
