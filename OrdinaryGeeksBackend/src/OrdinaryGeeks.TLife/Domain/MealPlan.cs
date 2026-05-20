using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Admin-curated meal plan template. Visible to every user. Plans are
/// versioned so the admin can revise without breaking the people already
/// enrolled. The plan layout is a list of days, each day a list of items
/// (specific food + portion + meal slot).
/// </summary>
public class MealPlan
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>"bulk" | "cut" | "maintain" | "healthy" | "lose_slow" | "lose_fast" | ...</summary>
    [Required, MaxLength(40)]
    public string Goal { get; set; } = "maintain";

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Recommended daily target calories. Plans may scale items.</summary>
    public int TargetCalories { get; set; }

    /// <summary>Macro split, expressed as grams per day.</summary>
    public int? TargetProteinG { get; set; }
    public int? TargetCarbsG { get; set; }
    public int? TargetFatG { get; set; }

    /// <summary>Span of the plan in days (typically 7 for a weekly rotation).</summary>
    public int DurationDays { get; set; } = 7;

    public int Version { get; set; } = 1;

    [MaxLength(450)]
    public string? CuratedByUserId { get; set; }

    public bool IsPublished { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MealPlanDay> Days { get; set; } = new List<MealPlanDay>();
}

public class MealPlanDay
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MealPlanId { get; set; }
    public MealPlan? MealPlan { get; set; }

    /// <summary>1..DurationDays</summary>
    public int DayNumber { get; set; }

    [MaxLength(100)]
    public string Label { get; set; } = string.Empty; // e.g. "High-protein Monday"

    public ICollection<MealPlanItem> Items { get; set; } = new List<MealPlanItem>();
}

/// <summary>
/// One menu item on a particular day. Links to a curated
/// <see cref="GlobalFoodItem"/> so nutrition stays in sync if the admin
/// later corrects the label, AND carries snapshot fields so the meal
/// plan still reads if the global food is deleted.
/// </summary>
public class MealPlanItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MealPlanDayId { get; set; }
    public MealPlanDay? MealPlanDay { get; set; }

    /// <summary>"Breakfast" | "Lunch" | "Dinner" | "Snack" | "Pre-workout"…</summary>
    [Required, MaxLength(40)]
    public string MealSlot { get; set; } = "Meal";

    public int SortOrder { get; set; }

    /// <summary>Reference to the curated global food, when available.</summary>
    public Guid? GlobalFoodItemId { get; set; }
    public GlobalFoodItem? GlobalFoodItem { get; set; }

    /// <summary>Snapshot display name (used when no global linkage).</summary>
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>e.g. 1.5 (servings), 8 (oz)</summary>
    public double Quantity { get; set; } = 1;

    /// <summary>e.g. "serving" / "oz" / "g" / "cup"</summary>
    [MaxLength(50)]
    public string Unit { get; set; } = "serving";

    /// <summary>
    /// Comma-separated category for grocery list grouping:
    /// "Produce", "Meat &amp; Seafood", "Dairy", "Bakery", "Pantry",
    /// "Frozen", "Beverages", "Snacks".
    /// </summary>
    [MaxLength(60)]
    public string GroceryCategory { get; set; } = "Pantry";

    [MaxLength(500)]
    public string? PreparationNote { get; set; }

    /// <summary>
    /// Comma-separated list of global-food IDs that are acceptable
    /// 1-for-1 substitutes (kept simple to avoid a join table).
    /// </summary>
    [MaxLength(2000)]
    public string SubstituteFoodIds { get; set; } = string.Empty;

    /// <summary>Free-form substitution notes shown next to the item.</summary>
    [MaxLength(500)]
    public string? SubstitutionNote { get; set; }
}

/// <summary>
/// When a user enrolls in a meal plan it's pinned here so it survives
/// admin edits to the template. We keep a pointer back to the plan plus
/// a start date so day-1 maps to a real calendar date.
/// </summary>
public class UserMealPlan
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string UserId { get; set; } = string.Empty;

    public Guid MealPlanId { get; set; }
    public MealPlan? MealPlan { get; set; }

    [Required, MaxLength(10)]
    public string StartDate { get; set; } = string.Empty;

    /// <summary>User-tuned daily target (may differ from the plan default).</summary>
    public int? TargetCalories { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// A grocery list generated from a meal plan (or built by hand).
/// Items are aggregated by (name, unit), so "1 cup rice" on three days
/// becomes "3 cups rice" with the prep notes concatenated.
/// </summary>
public class GroceryList
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Plan the list was generated from, if any.</summary>
    public Guid? MealPlanId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<GroceryListItem> Items { get; set; } =
        new List<GroceryListItem>();
}

public class GroceryListItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroceryListId { get; set; }
    public GroceryList? GroceryList { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public double Quantity { get; set; }

    [MaxLength(50)]
    public string Unit { get; set; } = "serving";

    [MaxLength(60)]
    public string Category { get; set; } = "Pantry";

    public Guid? GlobalFoodItemId { get; set; }

    public bool Purchased { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int SortOrder { get; set; }
}
