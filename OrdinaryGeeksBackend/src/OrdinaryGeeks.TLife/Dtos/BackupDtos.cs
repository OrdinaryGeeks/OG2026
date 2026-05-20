namespace OrdinaryGeeks.TLife.Dtos;

/// <summary>
/// A complete backup of one user's data. Versioned so future imports can
/// migrate older payloads.
///
/// The format is intentionally a single self-describing JSON file so it
/// can be saved by the React app, downloaded by the Flutter app, and
/// restored on either platform interchangeably.
/// </summary>
public class FullBackup
{
    /// <summary>Schema version. Bump when the layout changes incompatibly.</summary>
    public int Version { get; set; } = 1;

    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;

    /// <summary>"server" or "flutter". Helps debugging.</summary>
    public string Source { get; set; } = "server";

    public BackupUserInfo? User { get; set; }

    public List<FoodItemDto> FoodItems { get; set; } = new();
    public List<WorkoutSessionDto> WorkoutSessions { get; set; } = new();
    public List<ExerciseEntryDto> Exercises { get; set; } = new();
    public List<MealEntryDto> Meals { get; set; } = new();
    public List<GroceryListDto> GroceryLists { get; set; } = new();

    /// <summary>The plan the user is enrolled in (if any) at export time.</summary>
    public Guid? ActiveMealPlanId { get; set; }
    public string? ActiveMealPlanStartDate { get; set; }
    public int? ActiveMealPlanTargetCalories { get; set; }
}

public class BackupUserInfo
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
}

/// <summary>
/// Result returned by <c>POST /api/backup/import</c>.
/// </summary>
public class ImportResult
{
    public int FoodItemsImported { get; set; }
    public int WorkoutSessionsImported { get; set; }
    public int ExercisesImported { get; set; }
    public int MealsImported { get; set; }
    public int Skipped { get; set; }
    public List<string> Warnings { get; set; } = new();
}

public class ImportOptions
{
    /// <summary>
    /// When true, existing rows with a matching ClientId are overwritten.
    /// When false (default) a duplicate is treated as already-present and
    /// skipped.
    /// </summary>
    public bool OverwriteExisting { get; set; } = true;

    /// <summary>
    /// When true, every existing row in the destination user's account is
    /// deleted before the import. Use with care — there's no undo.
    /// </summary>
    public bool ReplaceAll { get; set; } = false;
}
