using System.Security.Claims;
using OrdinaryGeeks.Shared.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Admin-only endpoints for inspecting users and their food submissions,
/// and for promoting user-submitted items into the global library.
/// </summary>
[ApiController]
[Authorize(Roles = IdentitySeeder.AdminRole)]
[Route("api/tlife/admin")]
public class AdminController : ControllerBase
{
    private readonly TLifeDbContext _db;
    private readonly UserManager<ApplicationUser> _userMgr;
    private readonly UsdaSeederService _usdaSeeder;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        TLifeDbContext db,
        UserManager<ApplicationUser> userMgr,
        UsdaSeederService usdaSeeder,
        IWebHostEnvironment env)
    {
        _db = db;
        _userMgr = userMgr;
        _usdaSeeder = usdaSeeder;
        _env = env;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    // ── Users ───────────────────────────────────────────────────────────────

    public class UserSummary
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public DateTime CreatedAt { get; set; }
        public int FoodItemCount { get; set; }
        public bool IsAdmin { get; set; }
    }

    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserSummary>>> ListUsers()
    {
        var rawUsers = _userMgr.Users.ToList();
        var foodCounts = await _db.UserFoodItems
            .GroupBy(f => f.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);
        var users = rawUsers.Select(u => new
        {
            u.Id,
            u.Email,
            u.DisplayName,
            u.CreatedAt,
            FoodItemCount = foodCounts.TryGetValue(u.Id, out var c) ? c : 0,
        }).ToList();

        // Resolve admin role membership in one batch.
        var summaries = new List<UserSummary>(users.Count);
        foreach (var u in users)
        {
            var domainUser = await _userMgr.FindByIdAsync(u.Id);
            var isAdmin = domainUser != null
                && await _userMgr.IsInRoleAsync(
                    domainUser, IdentitySeeder.AdminRole);
            summaries.Add(new UserSummary
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                DisplayName = u.DisplayName,
                CreatedAt = u.CreatedAt,
                FoodItemCount = u.FoodItemCount,
                IsAdmin = isAdmin,
            });
        }
        return Ok(summaries);
    }

    /// <summary>
    /// View any user's private food items.
    /// </summary>
    [HttpGet("users/{userId}/foods")]
    public async Task<ActionResult<PagedResponse<FoodItemDto>>> GetUserFoods(
        string userId,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 1;
        if (pageSize > 500) pageSize = 500;

        var user = await _userMgr.FindByIdAsync(userId);
        if (user == null) return NotFound(new { error = "User not found." });

        var query = _db.UserFoodItems
            .AsNoTracking()
            .Where(x => x.UserId == userId);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var like = $"%{q}%";
            query = query.Where(x =>
                EF.Functions.Like(x.Name, like) ||
                EF.Functions.Like(x.Brand, like));
        }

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

    /// <summary>
    /// Promote a user-submitted food item into the curated global library.
    /// The original user's row stays put (we only set <c>PromotedToGlobal</c>
    /// so the admin can see it has already been pulled in). The created
    /// global row points back at the source via <c>SourceUserFoodItemId</c>.
    /// </summary>
    [HttpPost("promote/{userFoodId:guid}")]
    public async Task<ActionResult<FoodItemDto>> Promote(Guid userFoodId)
    {
        var src = await _db.UserFoodItems
            .FirstOrDefaultAsync(x => x.Id == userFoodId);
        if (src == null) return NotFound(new { error = "User food not found." });

        if (src.PromotedToGlobal && src.PromotedGlobalId.HasValue)
        {
            // Idempotent — if already promoted, return the existing global.
            var existing = await _db.GlobalFoodItems.FindAsync(
                src.PromotedGlobalId.Value);
            if (existing != null)
                return Ok(FoodItemDto.FromGlobal(existing));
        }

        // Deep-copy nutrition so subsequent edits to the user's entry don't
        // accidentally mutate the global (EF tracks references for owned).
        var globalRow = new GlobalFoodItem
        {
            Name = src.Name,
            Brand = src.Brand,
            ServingSize = src.ServingSize,
            ServingUnit = src.ServingUnit,
            SourceUserFoodItemId = src.Id,
            CuratedByUserId = CurrentUserId,
            IsPublished = true,
            Nutrition = CloneNutrition(src.Nutrition),
        };
        _db.GlobalFoodItems.Add(globalRow);

        src.PromotedToGlobal = true;
        // We need the global Id to wire it back; SaveChangesAsync assigns it.
        await _db.SaveChangesAsync();
        src.PromotedGlobalId = globalRow.Id;
        await _db.SaveChangesAsync();

        return Ok(FoodItemDto.FromGlobal(globalRow));
    }

    /// <summary>Create a global food item directly (no user source).</summary>
    [HttpPost("global-foods")]
    public async Task<ActionResult<FoodItemDto>> CreateGlobal(
        CreateFoodItemRequest req)
    {
        var row = new GlobalFoodItem
        {
            Name = req.Name,
            Brand = req.Brand,
            ServingSize = req.ServingSize,
            ServingUnit = req.ServingUnit,
            CuratedByUserId = CurrentUserId,
            Nutrition = req.Nutrition,
        };
        _db.GlobalFoodItems.Add(row);
        await _db.SaveChangesAsync();
        return Ok(FoodItemDto.FromGlobal(row));
    }

    [HttpPut("global-foods/{id:guid}")]
    public async Task<ActionResult<FoodItemDto>> UpdateGlobal(
        Guid id, CreateFoodItemRequest req)
    {
        var row = await _db.GlobalFoodItems.FindAsync(id);
        if (row == null) return NotFound();
        row.Name = req.Name;
        row.Brand = req.Brand;
        row.ServingSize = req.ServingSize;
        row.ServingUnit = req.ServingUnit;
        row.Nutrition = req.Nutrition;
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(FoodItemDto.FromGlobal(row));
    }

    [HttpDelete("global-foods/{id:guid}")]
    public async Task<IActionResult> DeleteGlobal(Guid id)
    {
        var row = await _db.GlobalFoodItems.FindAsync(id);
        if (row == null) return NotFound();
        _db.GlobalFoodItems.Remove(row);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("global-foods/{id:guid}/publish")]
    public async Task<IActionResult> SetPublished(
        Guid id, [FromQuery] bool published = true)
    {
        var row = await _db.GlobalFoodItems.FindAsync(id);
        if (row == null) return NotFound();
        row.IsPublished = published;
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Bulk-import global food items, used by the USDA Foundation Foods
    /// seeder. Posts containing 500-2000 items at a time are typical.
    /// </summary>
    [HttpPost("global-foods/bulk-import")]
    public async Task<ActionResult<BulkImportResult>> BulkImport(
        BulkImportRequest req)
    {
        var result = new BulkImportResult();
        if (req.Items.Count == 0) return Ok(result);

        // Pull existing rows for matching (Name+Brand) to dedupe.
        Dictionary<string, GlobalFoodItem> existing;
        if (req.DedupeByNameBrand)
        {
            existing = await _db.GlobalFoodItems
                .ToDictionaryAsync(
                    g => $"{g.Name}||{g.Brand}".ToLowerInvariant(),
                    g => g);
        }
        else existing = new Dictionary<string, GlobalFoodItem>();

        foreach (var item in req.Items)
        {
            var key = $"{item.Name}||{item.Brand}".ToLowerInvariant();
            if (req.DedupeByNameBrand && existing.TryGetValue(key, out var row))
            {
                // Update nutrition + serving info, keep id.
                row.ServingSize = item.ServingSize;
                row.ServingUnit = item.ServingUnit;
                row.Nutrition = item.Nutrition;
                row.UpdatedAt = DateTime.UtcNow;
                result.Updated++;
            }
            else
            {
                var fresh = new GlobalFoodItem
                {
                    Name = item.Name,
                    Brand = item.Brand,
                    ServingSize = item.ServingSize,
                    ServingUnit = item.ServingUnit,
                    Nutrition = item.Nutrition,
                    CuratedByUserId = CurrentUserId,
                    IsPublished = true,
                };
                _db.GlobalFoodItems.Add(fresh);
                if (req.DedupeByNameBrand) existing[key] = fresh;
                result.Created++;
            }
        }
        await _db.SaveChangesAsync();
        return Ok(result);
    }

    /// <summary>
    /// Loads the vendored USDA Branded Foods CSV
    /// (<c>data/usda/branded_foods_curated.csv</c>, copied to the API's
    /// content root at build time) and upserts each row into
    /// <see cref="GlobalFoodItem"/>. Long-running — first import of a
    /// ~20k-row CSV takes a couple of minutes.
    /// </summary>
    [HttpPost("global-foods/seed-usda")]
    public async Task<ActionResult<BulkImportResult>> SeedUsda(
        CancellationToken ct)
    {
        var csvPath = Path.Combine(_env.ContentRootPath,
            "data", "usda", "branded_foods_curated.csv");
        var result = await _usdaSeeder.RunAsync(csvPath, CurrentUserId, ct);
        return Ok(result);
    }

    private static NutritionFacts CloneNutrition(NutritionFacts src) => new()
    {
        Calories = src.Calories,
        TotalFatG = src.TotalFatG,
        SaturatedFatG = src.SaturatedFatG,
        TransFatG = src.TransFatG,
        PolyFatG = src.PolyFatG,
        MonoFatG = src.MonoFatG,
        CholesterolMg = src.CholesterolMg,
        SodiumMg = src.SodiumMg,
        TotalCarbsG = src.TotalCarbsG,
        FiberG = src.FiberG,
        TotalSugarsG = src.TotalSugarsG,
        AddedSugarsG = src.AddedSugarsG,
        ProteinG = src.ProteinG,
        VitDPct = src.VitDPct,
        VitCPct = src.VitCPct,
        VitB6Pct = src.VitB6Pct,
        VitAPct = src.VitAPct,
        VitB12Pct = src.VitB12Pct,
        VitEPct = src.VitEPct,
        VitKPct = src.VitKPct,
        CalciumMg = src.CalciumMg,
        IronMg = src.IronMg,
        PotassiumMg = src.PotassiumMg,
        MagnesiumMg = src.MagnesiumMg,
        ZincMg = src.ZincMg,
        PhosphorusMg = src.PhosphorusMg,
        GlutenFree = src.GlutenFree,
        DairyFree = src.DairyFree,
        Vegan = src.Vegan,
        Vegetarian = src.Vegetarian,
        Organic = src.Organic,
        CustomTags = src.CustomTags,
    };
}
