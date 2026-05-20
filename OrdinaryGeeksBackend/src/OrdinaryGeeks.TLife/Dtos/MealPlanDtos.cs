using System.ComponentModel.DataAnnotations;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Dtos;

public class MealPlanItemDto
{
    public Guid Id { get; set; }
    public string MealSlot { get; set; } = "Meal";
    public int SortOrder { get; set; }

    public Guid? GlobalFoodItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Quantity { get; set; }
    public string Unit { get; set; } = "serving";
    public string GroceryCategory { get; set; } = "Pantry";
    public string? PreparationNote { get; set; }

    public List<Guid> SubstituteFoodIds { get; set; } = new();
    public string? SubstitutionNote { get; set; }

    /// <summary>
    /// Server-calculated nutrition for this exact item (Quantity * food
    /// serving), so the UI can show "320 kcal · 24g P · 12g C · 18g F"
    /// next to each item without recomputing client-side.
    /// </summary>
    public NutritionFacts? ItemNutrition { get; set; }

    public static MealPlanItemDto From(MealPlanItem i)
    {
        var subs = string.IsNullOrEmpty(i.SubstituteFoodIds)
            ? new List<Guid>()
            : i.SubstituteFoodIds.Split(',')
                .Where(s => Guid.TryParse(s, out _))
                .Select(Guid.Parse)
                .ToList();
        return new MealPlanItemDto
        {
            Id = i.Id,
            MealSlot = i.MealSlot,
            SortOrder = i.SortOrder,
            GlobalFoodItemId = i.GlobalFoodItemId,
            Name = i.Name,
            Quantity = i.Quantity,
            Unit = i.Unit,
            GroceryCategory = i.GroceryCategory,
            PreparationNote = i.PreparationNote,
            SubstituteFoodIds = subs,
            SubstitutionNote = i.SubstitutionNote,
            ItemNutrition = ScaleNutrition(i),
        };
    }

    /// <summary>
    /// If the item is linked to a global food, multiplies its per-serving
    /// nutrition by Quantity. Returns null if no linkage (the UI then
    /// shows just the description).
    /// </summary>
    private static NutritionFacts? ScaleNutrition(MealPlanItem i)
    {
        if (i.GlobalFoodItem == null) return null;
        var n = i.GlobalFoodItem.Nutrition;
        var q = i.Quantity <= 0 ? 1 : i.Quantity;
        return new NutritionFacts
        {
            Calories = n.Calories * q,
            TotalFatG = n.TotalFatG * q,
            SaturatedFatG = n.SaturatedFatG * q,
            TransFatG = n.TransFatG * q,
            PolyFatG = n.PolyFatG * q,
            MonoFatG = n.MonoFatG * q,
            CholesterolMg = n.CholesterolMg * q,
            SodiumMg = n.SodiumMg * q,
            TotalCarbsG = n.TotalCarbsG * q,
            FiberG = n.FiberG * q,
            TotalSugarsG = n.TotalSugarsG * q,
            AddedSugarsG = n.AddedSugarsG * q,
            ProteinG = n.ProteinG * q,
            VitDPct = n.VitDPct * q,
            VitCPct = n.VitCPct * q,
            VitB6Pct = n.VitB6Pct * q,
            VitAPct = n.VitAPct * q,
            VitB12Pct = n.VitB12Pct * q,
            VitEPct = n.VitEPct * q,
            VitKPct = n.VitKPct * q,
            CalciumMg = n.CalciumMg * q,
            IronMg = n.IronMg * q,
            PotassiumMg = n.PotassiumMg * q,
            MagnesiumMg = n.MagnesiumMg * q,
            ZincMg = n.ZincMg * q,
            PhosphorusMg = n.PhosphorusMg * q,
            GlutenFree = n.GlutenFree,
            DairyFree = n.DairyFree,
            Vegan = n.Vegan,
            Vegetarian = n.Vegetarian,
            Organic = n.Organic,
            CustomTags = n.CustomTags,
        };
    }
}

public class MealPlanDayDto
{
    public Guid Id { get; set; }
    public int DayNumber { get; set; }
    public string Label { get; set; } = string.Empty;
    public List<MealPlanItemDto> Items { get; set; } = new();

    /// <summary>Sum across the day, computed by the API.</summary>
    public DayTotals Totals { get; set; } = new();

    public static MealPlanDayDto From(MealPlanDay d)
    {
        var items = d.Items
            .OrderBy(x => x.SortOrder)
            .Select(MealPlanItemDto.From)
            .ToList();
        var totals = new DayTotals();
        foreach (var i in items)
        {
            if (i.ItemNutrition == null) continue;
            totals.Calories += i.ItemNutrition.Calories ?? 0;
            totals.ProteinG += i.ItemNutrition.ProteinG ?? 0;
            totals.CarbsG += i.ItemNutrition.TotalCarbsG ?? 0;
            totals.FatG += i.ItemNutrition.TotalFatG ?? 0;
        }
        return new MealPlanDayDto
        {
            Id = d.Id,
            DayNumber = d.DayNumber,
            Label = d.Label,
            Items = items,
            Totals = totals,
        };
    }
}

public class DayTotals
{
    public double Calories { get; set; }
    public double ProteinG { get; set; }
    public double CarbsG { get; set; }
    public double FatG { get; set; }
}

public class MealPlanSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Goal { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int TargetCalories { get; set; }
    public int? TargetProteinG { get; set; }
    public int? TargetCarbsG { get; set; }
    public int? TargetFatG { get; set; }
    public int DurationDays { get; set; }
    public int Version { get; set; }
    public bool IsPublished { get; set; }
    public int DayCount { get; set; }

    public static MealPlanSummaryDto From(MealPlan p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Goal = p.Goal,
        Description = p.Description,
        TargetCalories = p.TargetCalories,
        TargetProteinG = p.TargetProteinG,
        TargetCarbsG = p.TargetCarbsG,
        TargetFatG = p.TargetFatG,
        DurationDays = p.DurationDays,
        Version = p.Version,
        IsPublished = p.IsPublished,
        DayCount = p.Days.Count,
    };
}

public class MealPlanDetailDto : MealPlanSummaryDto
{
    public List<MealPlanDayDto> Days { get; set; } = new();

    public static MealPlanDetailDto FromFull(MealPlan p)
    {
        var s = From(p);
        return new MealPlanDetailDto
        {
            Id = s.Id,
            Name = s.Name,
            Goal = s.Goal,
            Description = s.Description,
            TargetCalories = s.TargetCalories,
            TargetProteinG = s.TargetProteinG,
            TargetCarbsG = s.TargetCarbsG,
            TargetFatG = s.TargetFatG,
            DurationDays = s.DurationDays,
            Version = s.Version,
            IsPublished = s.IsPublished,
            DayCount = s.DayCount,
            Days = p.Days
                .OrderBy(d => d.DayNumber)
                .Select(MealPlanDayDto.From)
                .ToList(),
        };
    }
}

// ── Grocery list ────────────────────────────────────────────────────────────

public class GroceryListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string Category { get; set; } = "Pantry";
    public Guid? GlobalFoodItemId { get; set; }
    public bool Purchased { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }

    public static GroceryListItemDto From(GroceryListItem i) => new()
    {
        Id = i.Id,
        Name = i.Name,
        Quantity = i.Quantity,
        Unit = i.Unit,
        Category = i.Category,
        GlobalFoodItemId = i.GlobalFoodItemId,
        Purchased = i.Purchased,
        Notes = i.Notes,
        SortOrder = i.SortOrder,
    };
}

public class GroceryListDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid? MealPlanId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<GroceryListItemDto> Items { get; set; } = new();

    public static GroceryListDto From(GroceryList g) => new()
    {
        Id = g.Id,
        Name = g.Name,
        MealPlanId = g.MealPlanId,
        CreatedAt = g.CreatedAt,
        UpdatedAt = g.UpdatedAt,
        Items = g.Items
            .OrderBy(x => x.Category)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .Select(GroceryListItemDto.From)
            .ToList(),
    };
}

public class EnrollMealPlanRequest
{
    [Required]
    public Guid MealPlanId { get; set; }

    [Required, MaxLength(10)]
    public string StartDate { get; set; } = string.Empty;

    public int? TargetCalories { get; set; }
}

public class GenerateGroceryListRequest
{
    [Required]
    public Guid MealPlanId { get; set; }

    /// <summary>If true, create the list AND save it. Otherwise return a preview.</summary>
    public bool Save { get; set; } = true;

    [MaxLength(150)]
    public string? Name { get; set; }
}

public class UpdateGroceryItemRequest
{
    public bool? Purchased { get; set; }
    public string? Notes { get; set; }
    public double? Quantity { get; set; }
    public string? Unit { get; set; }
}

// ── Admin: create / edit meal plans ─────────────────────────────────────────

public class CreateMealPlanRequest
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Goal { get; set; } = "maintain";

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public int TargetCalories { get; set; }
    public int? TargetProteinG { get; set; }
    public int? TargetCarbsG { get; set; }
    public int? TargetFatG { get; set; }
    public int DurationDays { get; set; } = 7;
    public bool IsPublished { get; set; } = true;

    public List<CreateMealPlanDayRequest> Days { get; set; } = new();
}

public class CreateMealPlanDayRequest
{
    public int DayNumber { get; set; }
    public string Label { get; set; } = string.Empty;
    public List<CreateMealPlanItemRequest> Items { get; set; } = new();
}

public class CreateMealPlanItemRequest
{
    public string MealSlot { get; set; } = "Meal";
    public int SortOrder { get; set; }
    public Guid? GlobalFoodItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Quantity { get; set; } = 1;
    public string Unit { get; set; } = "serving";
    public string GroceryCategory { get; set; } = "Pantry";
    public string? PreparationNote { get; set; }
    public List<Guid> SubstituteFoodIds { get; set; } = new();
    public string? SubstitutionNote { get; set; }
}

// ── Bulk import of global foods (for the USDA seeder) ───────────────────────

public class BulkImportRequest
{
    public List<CreateFoodItemRequest> Items { get; set; } = new();

    /// <summary>If true, drop existing global foods with the same Name+Brand.</summary>
    public bool DedupeByNameBrand { get; set; } = true;
}

public class BulkImportResult
{
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
}
