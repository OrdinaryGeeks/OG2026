using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Read access for browsing meal plans, plus enroll/unenroll and a
/// "generate grocery list from this plan" action. Admin-only routes for
/// creating and editing plans live here under <c>/admin</c>.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/meal-plans")]
public class MealPlansController : ControllerBase
{
    private readonly TLifeDbContext _db;

    public MealPlansController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    // ── Browse ────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MealPlanSummaryDto>>> GetAll(
        [FromQuery] string? goal = null)
    {
        var q = _db.MealPlans
            .Include(p => p.Days)
            .AsNoTracking()
            .Where(p => p.IsPublished);
        if (!string.IsNullOrEmpty(goal))
            q = q.Where(p => p.Goal == goal);
        var rows = await q.OrderBy(p => p.Goal).ThenBy(p => p.Name).ToListAsync();
        return Ok(rows.Select(MealPlanSummaryDto.From));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MealPlanDetailDto>> GetById(Guid id)
    {
        var plan = await _db.MealPlans
            .Include(p => p.Days)
                .ThenInclude(d => d.Items)
                .ThenInclude(i => i.GlobalFoodItem)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.IsPublished);
        if (plan == null) return NotFound();
        return Ok(MealPlanDetailDto.FromFull(plan));
    }

    /// <summary>
    /// Returns the foods listed as acceptable substitutions for one
    /// meal-plan item, so the UI can offer "Swap to:" choices.
    /// </summary>
    [HttpGet("items/{itemId:guid}/substitutions")]
    public async Task<ActionResult<IEnumerable<FoodItemDto>>> GetSubstitutions(
        Guid itemId)
    {
        var item = await _db.MealPlanItems.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == itemId);
        if (item == null) return NotFound();
        if (string.IsNullOrEmpty(item.SubstituteFoodIds))
            return Ok(Array.Empty<FoodItemDto>());

        var ids = item.SubstituteFoodIds.Split(',')
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .ToList();
        var foods = await _db.GlobalFoodItems
            .AsNoTracking()
            .Where(f => ids.Contains(f.Id) && f.IsPublished)
            .ToListAsync();
        return Ok(foods.Select(FoodItemDto.FromGlobal));
    }

    // ── Enrollment ────────────────────────────────────────────────────────

    [HttpGet("enrollment")]
    public async Task<ActionResult<UserMealPlan?>> GetMyEnrollment()
    {
        var row = await _db.UserMealPlans
            .Include(x => x.MealPlan)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == Uid && x.IsActive);
        return Ok(row);
    }

    [HttpPost("enroll")]
    public async Task<ActionResult<UserMealPlan>> Enroll(
        EnrollMealPlanRequest req)
    {
        var plan = await _db.MealPlans.FindAsync(req.MealPlanId);
        if (plan == null) return NotFound(new { error = "Plan not found." });

        // Deactivate any previous enrollment first.
        var prior = await _db.UserMealPlans
            .Where(x => x.UserId == Uid && x.IsActive).ToListAsync();
        foreach (var p in prior) p.IsActive = false;

        var row = new UserMealPlan
        {
            UserId = Uid,
            MealPlanId = req.MealPlanId,
            StartDate = req.StartDate,
            TargetCalories = req.TargetCalories ?? plan.TargetCalories,
            IsActive = true,
        };
        _db.UserMealPlans.Add(row);
        await _db.SaveChangesAsync();
        return Ok(row);
    }

    [HttpPost("unenroll")]
    public async Task<IActionResult> Unenroll()
    {
        var rows = await _db.UserMealPlans
            .Where(x => x.UserId == Uid && x.IsActive).ToListAsync();
        foreach (var r in rows) r.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Grocery list ──────────────────────────────────────────────────────

    /// <summary>
    /// Walks every item in every day of a plan, aggregates by
    /// (Name, Unit, Category), and either previews the resulting list
    /// or saves it as a fresh <see cref="GroceryList"/>.
    /// </summary>
    [HttpPost("grocery-list")]
    public async Task<ActionResult<GroceryListDto>> GenerateGroceryList(
        GenerateGroceryListRequest req)
    {
        var plan = await _db.MealPlans
            .Include(p => p.Days).ThenInclude(d => d.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == req.MealPlanId);
        if (plan == null) return NotFound(new { error = "Plan not found." });

        // Aggregate by (normalised name, unit, category).
        var agg = new Dictionary<string, GroceryListItem>();
        foreach (var d in plan.Days)
        {
            foreach (var i in d.Items)
            {
                var key = $"{i.Name.Trim().ToLowerInvariant()}|"
                    + $"{i.Unit.Trim().ToLowerInvariant()}|"
                    + $"{i.GroceryCategory}";
                if (!agg.TryGetValue(key, out var row))
                {
                    row = new GroceryListItem
                    {
                        Name = i.Name,
                        Unit = i.Unit,
                        Category = i.GroceryCategory,
                        GlobalFoodItemId = i.GlobalFoodItemId,
                        Quantity = 0,
                    };
                    agg[key] = row;
                }
                row.Quantity += i.Quantity;
            }
        }

        var list = new GroceryList
        {
            UserId = Uid,
            MealPlanId = plan.Id,
            Name = req.Name ?? $"Groceries for {plan.Name}",
        };
        var orderedItems = agg.Values
            .OrderBy(x => x.Category)
            .ThenBy(x => x.Name)
            .ToList();
        for (int idx = 0; idx < orderedItems.Count; idx++)
            orderedItems[idx].SortOrder = idx;

        if (!req.Save)
        {
            // Preview only — set in-memory list, don't persist.
            list.Items = orderedItems;
            return Ok(GroceryListDto.From(list));
        }

        // Persist as a real grocery list.
        _db.GroceryLists.Add(list);
        await _db.SaveChangesAsync();
        foreach (var it in orderedItems)
        {
            it.GroceryListId = list.Id;
            _db.GroceryListItems.Add(it);
        }
        await _db.SaveChangesAsync();

        list.Items = orderedItems;
        return Ok(GroceryListDto.From(list));
    }

    [HttpGet("/api/tlife/grocery-lists")]
    public async Task<ActionResult<IEnumerable<GroceryListDto>>>
        GetMyGroceryLists()
    {
        var rows = await _db.GroceryLists
            .Include(x => x.Items)
            .AsNoTracking()
            .Where(x => x.UserId == Uid)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
        return Ok(rows.Select(GroceryListDto.From));
    }

    [HttpGet("/api/tlife/grocery-lists/{id:guid}")]
    public async Task<ActionResult<GroceryListDto>> GetGroceryList(Guid id)
    {
        var row = await _db.GroceryLists
            .Include(x => x.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        if (row == null) return NotFound();
        return Ok(GroceryListDto.From(row));
    }

    [HttpPatch("/api/tlife/grocery-lists/{listId:guid}/items/{itemId:guid}")]
    public async Task<ActionResult<GroceryListItemDto>> UpdateGroceryItem(
        Guid listId, Guid itemId, UpdateGroceryItemRequest req)
    {
        var item = await _db.GroceryListItems
            .Include(x => x.GroceryList)
            .FirstOrDefaultAsync(x => x.Id == itemId
                && x.GroceryListId == listId
                && x.GroceryList!.UserId == Uid);
        if (item == null) return NotFound();
        if (req.Purchased.HasValue) item.Purchased = req.Purchased.Value;
        if (req.Notes != null) item.Notes = req.Notes;
        if (req.Quantity.HasValue) item.Quantity = req.Quantity.Value;
        if (req.Unit != null) item.Unit = req.Unit;
        if (item.GroceryList != null)
            item.GroceryList.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(GroceryListItemDto.From(item));
    }

    [HttpDelete("/api/tlife/grocery-lists/{id:guid}")]
    public async Task<IActionResult> DeleteGroceryList(Guid id)
    {
        var row = await _db.GroceryLists
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        if (row == null) return NotFound();
        _db.GroceryLists.Remove(row);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Admin: create / edit plans ────────────────────────────────────────

    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [HttpPost("admin")]
    public async Task<ActionResult<MealPlanDetailDto>> AdminCreate(
        CreateMealPlanRequest req)
    {
        var plan = new MealPlan
        {
            Name = req.Name,
            Goal = req.Goal,
            Description = req.Description,
            TargetCalories = req.TargetCalories,
            TargetProteinG = req.TargetProteinG,
            TargetCarbsG = req.TargetCarbsG,
            TargetFatG = req.TargetFatG,
            DurationDays = req.DurationDays,
            IsPublished = req.IsPublished,
            CuratedByUserId = Uid,
        };
        BuildDays(plan, req.Days);
        _db.MealPlans.Add(plan);
        await _db.SaveChangesAsync();
        return Ok(MealPlanDetailDto.FromFull(plan));
    }

    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [HttpPut("admin/{id:guid}")]
    public async Task<ActionResult<MealPlanDetailDto>> AdminUpdate(
        Guid id, CreateMealPlanRequest req)
    {
        var plan = await _db.MealPlans
            .Include(p => p.Days).ThenInclude(d => d.Items)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (plan == null) return NotFound();

        plan.Name = req.Name;
        plan.Goal = req.Goal;
        plan.Description = req.Description;
        plan.TargetCalories = req.TargetCalories;
        plan.TargetProteinG = req.TargetProteinG;
        plan.TargetCarbsG = req.TargetCarbsG;
        plan.TargetFatG = req.TargetFatG;
        plan.DurationDays = req.DurationDays;
        plan.IsPublished = req.IsPublished;
        plan.Version += 1;
        plan.UpdatedAt = DateTime.UtcNow;

        // Wipe and rebuild day/items rather than diffing.
        _db.MealPlanItems.RemoveRange(plan.Days.SelectMany(d => d.Items));
        _db.MealPlanDays.RemoveRange(plan.Days);
        plan.Days.Clear();
        BuildDays(plan, req.Days);
        await _db.SaveChangesAsync();

        // Reload to attach nutrition.
        plan = await _db.MealPlans
            .Include(p => p.Days).ThenInclude(d => d.Items)
            .ThenInclude(i => i.GlobalFoodItem)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        return Ok(MealPlanDetailDto.FromFull(plan!));
    }

    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [HttpDelete("admin/{id:guid}")]
    public async Task<IActionResult> AdminDelete(Guid id)
    {
        var plan = await _db.MealPlans.FindAsync(id);
        if (plan == null) return NotFound();
        _db.MealPlans.Remove(plan);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static void BuildDays(MealPlan plan,
        IEnumerable<CreateMealPlanDayRequest> days)
    {
        foreach (var d in days)
        {
            var day = new MealPlanDay
            {
                DayNumber = d.DayNumber,
                Label = d.Label,
            };
            foreach (var it in d.Items)
            {
                day.Items.Add(new MealPlanItem
                {
                    MealSlot = it.MealSlot,
                    SortOrder = it.SortOrder,
                    GlobalFoodItemId = it.GlobalFoodItemId,
                    Name = it.Name,
                    Quantity = it.Quantity,
                    Unit = it.Unit,
                    GroceryCategory = it.GroceryCategory,
                    PreparationNote = it.PreparationNote,
                    SubstituteFoodIds = string.Join(",",
                        it.SubstituteFoodIds.Select(g => g.ToString())),
                    SubstitutionNote = it.SubstitutionNote,
                });
            }
            plan.Days.Add(day);
        }
    }
}
