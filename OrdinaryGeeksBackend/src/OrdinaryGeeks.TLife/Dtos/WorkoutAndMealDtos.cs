using System.ComponentModel.DataAnnotations;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Dtos;

// ── Workouts / Exercises ───────────────────────────────────────────────────

public class WorkoutSessionDto
{
    public Guid Id { get; set; }
    public string? ClientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ExerciseEntryDto> Exercises { get; set; } = new();

    public static WorkoutSessionDto From(WorkoutSession s) => new()
    {
        Id = s.Id,
        ClientId = s.ClientId,
        Name = s.Name,
        Date = s.Date,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt,
        Exercises = s.Exercises.Select(ExerciseEntryDto.From).ToList(),
    };
}

public class ExerciseEntryDto
{
    public Guid Id { get; set; }
    public string? ClientId { get; set; }
    public Guid? WorkoutSessionId { get; set; }
    public string Date { get; set; } = string.Empty;
    public string WorkoutType { get; set; } = "weightlifting";
    public string Name { get; set; } = string.Empty;
    public string BodyParts { get; set; } = string.Empty;
    public int? Sets { get; set; }
    public int? Reps { get; set; }
    public double? Weight { get; set; }
    public string? SetData { get; set; }
    public double? Duration { get; set; }
    public double? Distance { get; set; }
    public int? CaloriesBurned { get; set; }
    public string? Notes { get; set; }
    public string? PhotoPaths { get; set; }
    public bool IsOutdoorRun { get; set; }
    public string? GpsRoute { get; set; }
    public int? FormRating { get; set; }
    public int? DifficultyRating { get; set; }
    public int? SpeedRating { get; set; }
    public int? AvgHeartRate { get; set; }
    public int? MaxHeartRate { get; set; }
    public bool FromHealthSync { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static ExerciseEntryDto From(ExerciseEntry e) => new()
    {
        Id = e.Id,
        ClientId = e.ClientId,
        WorkoutSessionId = e.WorkoutSessionId,
        Date = e.Date,
        WorkoutType = e.WorkoutType,
        Name = e.Name,
        BodyParts = e.BodyParts,
        Sets = e.Sets,
        Reps = e.Reps,
        Weight = e.Weight,
        SetData = e.SetData,
        Duration = e.Duration,
        Distance = e.Distance,
        CaloriesBurned = e.CaloriesBurned,
        Notes = e.Notes,
        PhotoPaths = e.PhotoPaths,
        IsOutdoorRun = e.IsOutdoorRun,
        GpsRoute = e.GpsRoute,
        FormRating = e.FormRating,
        DifficultyRating = e.DifficultyRating,
        SpeedRating = e.SpeedRating,
        AvgHeartRate = e.AvgHeartRate,
        MaxHeartRate = e.MaxHeartRate,
        FromHealthSync = e.FromHealthSync,
        CreatedAt = e.CreatedAt,
        UpdatedAt = e.UpdatedAt,
    };
}

public class CreateWorkoutSessionRequest
{
    [MaxLength(64)] public string? ClientId { get; set; }
    [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(10)] public string Date { get; set; } = string.Empty;
}

public class CreateExerciseRequest
{
    [MaxLength(64)] public string? ClientId { get; set; }
    public Guid? WorkoutSessionId { get; set; }
    [Required, MaxLength(10)] public string Date { get; set; } = string.Empty;
    [Required, MaxLength(40)] public string WorkoutType { get; set; } = "weightlifting";
    [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    [MaxLength(500)] public string BodyParts { get; set; } = string.Empty;
    public int? Sets { get; set; }
    public int? Reps { get; set; }
    public double? Weight { get; set; }
    public string? SetData { get; set; }
    public double? Duration { get; set; }
    public double? Distance { get; set; }
    public int? CaloriesBurned { get; set; }
    public string? Notes { get; set; }
    public string? PhotoPaths { get; set; }
    public bool IsOutdoorRun { get; set; }
    public string? GpsRoute { get; set; }
    public int? FormRating { get; set; }
    public int? DifficultyRating { get; set; }
    public int? SpeedRating { get; set; }
    public int? AvgHeartRate { get; set; }
    public int? MaxHeartRate { get; set; }
    public bool FromHealthSync { get; set; }
}

// ── Meals ──────────────────────────────────────────────────────────────────

public class MealEntryDto
{
    public Guid Id { get; set; }
    public string? ClientId { get; set; }
    public string Date { get; set; } = string.Empty;
    public string Category { get; set; } = "Other";
    public string Type { get; set; } = "food";
    public string Name { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public string SizeUnit { get; set; } = string.Empty;
    public int? Calories { get; set; }
    public string? Notes { get; set; }
    public string? TimeEaten { get; set; }
    public Guid? FoodItemId { get; set; }
    public double? ServingsConsumed { get; set; }
    public NutritionFacts Nutrition { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static MealEntryDto From(MealEntry m) => new()
    {
        Id = m.Id,
        ClientId = m.ClientId,
        Date = m.Date,
        Category = m.Category,
        Type = m.Type,
        Name = m.Name,
        Size = m.Size,
        SizeUnit = m.SizeUnit,
        Calories = m.Calories,
        Notes = m.Notes,
        TimeEaten = m.TimeEaten,
        FoodItemId = m.FoodItemId,
        ServingsConsumed = m.ServingsConsumed,
        Nutrition = m.Nutrition,
        CreatedAt = m.CreatedAt,
        UpdatedAt = m.UpdatedAt,
    };
}

public class CreateMealRequest
{
    [MaxLength(64)] public string? ClientId { get; set; }
    [Required, MaxLength(10)] public string Date { get; set; } = string.Empty;
    [MaxLength(50)] public string Category { get; set; } = "Other";
    [Required, MaxLength(20)] public string Type { get; set; } = "food";
    [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    [MaxLength(50)] public string Size { get; set; } = string.Empty;
    [MaxLength(20)] public string SizeUnit { get; set; } = string.Empty;
    public int? Calories { get; set; }
    public string? Notes { get; set; }
    public string? TimeEaten { get; set; }
    public Guid? FoodItemId { get; set; }
    public double? ServingsConsumed { get; set; }
    public NutritionFacts Nutrition { get; set; } = new();
}
