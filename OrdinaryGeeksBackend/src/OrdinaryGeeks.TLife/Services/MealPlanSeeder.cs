using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Installs admin-curated meal plan templates on first run. The plans
/// here are deliberately macro-targeted skeletons — once the user has
/// seeded the global food library with USDA Foundation Foods, the
/// admin UI can rebind each item to a real food id so caloric breakdowns
/// show up automatically.
/// </summary>
public static class MealPlanSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<TLifeDbContext>();
        var logger = services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("MealPlanSeeder");

        if (await db.MealPlans.AnyAsync())
        {
            logger.LogInformation("Meal plans already present; seeder skipped.");
            return;
        }

        var plans = new List<MealPlan>
        {
            BuildBulkPlan(),
            BuildCutPlan(),
            BuildMaintainPlan(),
            BuildHealthyPlan(),
            BuildLoseSlowPlan(),
            BuildLoseFastPlan(),
        };
        db.MealPlans.AddRange(plans);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {n} meal plans.", plans.Count);
    }

    // ── Plan templates ───────────────────────────────────────────────────

    private static MealPlan BuildBulkPlan() => new()
    {
        Name = "Lean Bulk — 7 day",
        Goal = "bulk",
        Description =
            "Calorie surplus geared toward gaining lean mass. Prioritises ~1g "
            + "protein per pound of body weight, slow-digesting carbs around "
            + "training, and a 300–500 cal/day surplus.",
        TargetCalories = 3200,
        TargetProteinG = 220,
        TargetCarbsG = 380,
        TargetFatG = 90,
        DurationDays = 7,
        IsPublished = true,
        Days = Enumerable.Range(1, 7).Select(BuildBulkDay).ToList(),
    };

    private static MealPlanDay BuildBulkDay(int day) => new()
    {
        DayNumber = day,
        Label = $"Day {day}: Power & recovery",
        Items = new List<MealPlanItem>
        {
            Item("Breakfast", 0, "Steel-cut oats", 1, "cup", "Pantry",
                "Cooked with milk for extra calories.",
                "Quinoa or brown rice cereal"),
            Item("Breakfast", 1, "Whole eggs", 3, "large", "Dairy",
                "Scrambled or boiled.",
                "Greek yogurt + protein powder"),
            Item("Breakfast", 2, "Banana", 1, "medium", "Produce", null,
                "Berries + honey"),
            Item("Snack", 3, "Almonds", 30, "g", "Pantry", null,
                "Walnuts or peanut butter"),
            Item("Lunch", 4, "Chicken breast", 8, "oz", "Meat & Seafood",
                "Grilled, lightly seasoned.",
                "Lean ground turkey or 93/7 ground beef"),
            Item("Lunch", 5, "Brown rice", 1.5, "cup", "Pantry", null,
                "Quinoa or sweet potato"),
            Item("Lunch", 6, "Mixed vegetables", 2, "cup", "Produce",
                "Steamed broccoli + carrots.", null),
            Item("Snack", 7, "Greek yogurt, plain", 1, "cup", "Dairy", null,
                "Cottage cheese"),
            Item("Snack", 8, "Berries", 0.5, "cup", "Produce", null, null),
            Item("Dinner", 9, "Salmon", 6, "oz", "Meat & Seafood",
                "Baked, with olive oil.",
                "Lean steak"),
            Item("Dinner", 10, "Sweet potato", 1, "large", "Produce", null,
                "Roasted potatoes"),
            Item("Dinner", 11, "Spinach salad", 2, "cup", "Produce",
                "With olive oil and lemon.", null),
        },
    };

    private static MealPlan BuildCutPlan() => new()
    {
        Name = "Cut — High Protein 7 day",
        Goal = "cut",
        Description =
            "Aggressive but sustainable fat-loss plan with very high protein "
            + "to protect muscle while in a deficit. Targets ~500 cal/day "
            + "below maintenance.",
        TargetCalories = 1900,
        TargetProteinG = 200,
        TargetCarbsG = 150,
        TargetFatG = 65,
        DurationDays = 7,
        IsPublished = true,
        Days = Enumerable.Range(1, 7).Select(BuildCutDay).ToList(),
    };

    private static MealPlanDay BuildCutDay(int day) => new()
    {
        DayNumber = day,
        Label = $"Day {day}: Lean & focused",
        Items = new List<MealPlanItem>
        {
            Item("Breakfast", 0, "Egg whites", 6, "large", "Dairy", null,
                "Whole eggs + 1 cup egg whites"),
            Item("Breakfast", 1, "Spinach", 1, "cup", "Produce",
                "Sautéed in cooking spray.", null),
            Item("Breakfast", 2, "Black coffee", 1, "cup", "Beverages", null,
                "Green tea"),
            Item("Snack", 3, "Cottage cheese, low-fat", 0.75, "cup", "Dairy",
                null, "Greek yogurt 0%"),
            Item("Lunch", 4, "Chicken breast", 6, "oz", "Meat & Seafood",
                "Grilled.", "White fish (cod, tilapia)"),
            Item("Lunch", 5, "Mixed greens", 3, "cup", "Produce",
                "With balsamic.", null),
            Item("Lunch", 6, "Cucumber + tomato", 1, "cup", "Produce", null,
                null),
            Item("Snack", 7, "Apple", 1, "medium", "Produce", null,
                "Pear or orange"),
            Item("Snack", 8, "Almonds", 15, "g", "Pantry", null, null),
            Item("Dinner", 9, "White fish (cod)", 6, "oz", "Meat & Seafood",
                "Baked with lemon.", "Shrimp or chicken breast"),
            Item("Dinner", 10, "Asparagus", 1.5, "cup", "Produce",
                "Roasted.", "Green beans or broccoli"),
            Item("Dinner", 11, "Quinoa", 0.5, "cup", "Pantry", null,
                "Brown rice"),
        },
    };

    private static MealPlan BuildMaintainPlan() => new()
    {
        Name = "Maintenance — Balanced 7 day",
        Goal = "maintain",
        Description =
            "Maintenance calories with a balanced macro split. Designed "
            + "for athletes between cut and bulk phases or anyone who's "
            + "happy with their current physique.",
        TargetCalories = 2500,
        TargetProteinG = 165,
        TargetCarbsG = 290,
        TargetFatG = 80,
        DurationDays = 7,
        IsPublished = true,
        Days = Enumerable.Range(1, 7).Select(BuildMaintainDay).ToList(),
    };

    private static MealPlanDay BuildMaintainDay(int day) => new()
    {
        DayNumber = day,
        Label = $"Day {day}: Steady fuel",
        Items = new List<MealPlanItem>
        {
            Item("Breakfast", 0, "Oatmeal", 0.75, "cup", "Pantry", null,
                "Whole-grain toast"),
            Item("Breakfast", 1, "Whole eggs", 2, "large", "Dairy", null,
                "Tofu scramble"),
            Item("Breakfast", 2, "Blueberries", 0.5, "cup", "Produce", null,
                null),
            Item("Snack", 3, "Greek yogurt", 1, "cup", "Dairy", null, null),
            Item("Lunch", 4, "Turkey breast", 5, "oz", "Meat & Seafood", null,
                "Chicken or tuna"),
            Item("Lunch", 5, "Whole-grain wrap", 1, "wrap", "Bakery", null,
                "Sourdough bread"),
            Item("Lunch", 6, "Mixed salad", 2, "cup", "Produce", null, null),
            Item("Snack", 7, "Mixed nuts", 20, "g", "Pantry", null, null),
            Item("Snack", 8, "Banana", 1, "medium", "Produce", null, null),
            Item("Dinner", 9, "Lean ground beef (93/7)", 5, "oz",
                "Meat & Seafood", null,
                "Bison or ground turkey"),
            Item("Dinner", 10, "Whole-wheat pasta", 1, "cup", "Pantry",
                "Cooked.", "Brown rice"),
            Item("Dinner", 11, "Marinara sauce", 0.5, "cup", "Pantry", null,
                null),
            Item("Dinner", 12, "Side salad", 1.5, "cup", "Produce", null, null),
        },
    };

    private static MealPlan BuildHealthyPlan() => new()
    {
        Name = "Healthy Eating — Mediterranean 7 day",
        Goal = "healthy",
        Description =
            "Not a weight-change plan — just a clean Mediterranean-style "
            + "rotation emphasising whole grains, leafy greens, olive oil, "
            + "fatty fish, and minimal processed sugar.",
        TargetCalories = 2200,
        TargetProteinG = 120,
        TargetCarbsG = 270,
        TargetFatG = 80,
        DurationDays = 7,
        IsPublished = true,
        Days = Enumerable.Range(1, 7).Select(BuildHealthyDay).ToList(),
    };

    private static MealPlanDay BuildHealthyDay(int day) => new()
    {
        DayNumber = day,
        Label = $"Day {day}: Mediterranean",
        Items = new List<MealPlanItem>
        {
            Item("Breakfast", 0, "Greek yogurt", 1, "cup", "Dairy", null, null),
            Item("Breakfast", 1, "Walnuts", 15, "g", "Pantry", null, "Almonds"),
            Item("Breakfast", 2, "Honey", 1, "tbsp", "Pantry", null, null),
            Item("Breakfast", 3, "Strawberries", 0.5, "cup", "Produce", null,
                null),
            Item("Lunch", 4, "Whole-grain pita", 1, "pita", "Bakery", null,
                null),
            Item("Lunch", 5, "Hummus", 0.5, "cup", "Dairy", null,
                "Greek tzatziki"),
            Item("Lunch", 6, "Falafel", 4, "pieces", "Frozen", null,
                "Grilled chicken strips"),
            Item("Lunch", 7, "Cucumber + tomato", 1.5, "cup", "Produce",
                "Chopped salad.", null),
            Item("Snack", 8, "Olives", 8, "olives", "Pantry", null, null),
            Item("Snack", 9, "Pear", 1, "medium", "Produce", null, null),
            Item("Dinner", 10, "Salmon", 5, "oz", "Meat & Seafood",
                "Roasted with olive oil + lemon.", null),
            Item("Dinner", 11, "Couscous", 0.75, "cup", "Pantry", null,
                "Quinoa or farro"),
            Item("Dinner", 12, "Roasted vegetables", 2, "cup", "Produce",
                "Zucchini, peppers, onion in olive oil.", null),
            Item("Dinner", 13, "Olive oil", 1, "tbsp", "Pantry", null, null),
        },
    };

    private static MealPlan BuildLoseSlowPlan() => new()
    {
        Name = "Fat Loss — Slow & Sustainable (~0.5 lb/week)",
        Goal = "lose_slow",
        Description =
            "Gentle calorie deficit (~250 cal/day below maintenance) so "
            + "you can lose body fat with minimal hunger and almost no "
            + "lifestyle disruption.",
        TargetCalories = 2200,
        TargetProteinG = 160,
        TargetCarbsG = 220,
        TargetFatG = 75,
        DurationDays = 7,
        IsPublished = true,
        Days = Enumerable.Range(1, 7).Select(BuildMaintainDay).ToList(),
    };

    private static MealPlan BuildLoseFastPlan() => new()
    {
        Name = "Fat Loss — Faster Cut (~1.5 lb/week)",
        Goal = "lose_fast",
        Description =
            "Steeper deficit (~750 cal/day below maintenance). Faster "
            + "results but more discipline required. Recommended max "
            + "duration: 8 weeks before a refeed week.",
        TargetCalories = 1700,
        TargetProteinG = 190,
        TargetCarbsG = 130,
        TargetFatG = 60,
        DurationDays = 7,
        IsPublished = true,
        Days = Enumerable.Range(1, 7).Select(BuildCutDay).ToList(),
    };

    // ── helper ────────────────────────────────────────────────────────────

    private static MealPlanItem Item(
        string slot, int order, string name, double qty, string unit,
        string category, string? note, string? substitutionNote) =>
        new()
        {
            MealSlot = slot,
            SortOrder = order,
            Name = name,
            Quantity = qty,
            Unit = unit,
            GroceryCategory = category,
            PreparationNote = note,
            SubstitutionNote = substitutionNote,
            SubstituteFoodIds = string.Empty,
        };
}
