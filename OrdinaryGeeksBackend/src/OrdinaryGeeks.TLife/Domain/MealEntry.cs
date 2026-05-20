using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// A meal logged on a particular date. May optionally link back to a
/// <see cref="UserFoodItem"/> in the user's food library to inherit its
/// nutrition. Carries its own embedded <see cref="NutritionFacts"/> so
/// the meal's nutrition is preserved even if the linked food is later
/// edited or deleted.
/// </summary>
public class MealEntry
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(64)]
    public string? ClientId { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    public string Date { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Category { get; set; } = "Other";

    /// <summary>"food" or "drink".</summary>
    [Required, MaxLength(20)]
    public string Type { get; set; } = "food";

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Size { get; set; } = string.Empty;

    [MaxLength(20)]
    public string SizeUnit { get; set; } = string.Empty;

    public int? Calories { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    [MaxLength(20)]
    public string? TimeEaten { get; set; }

    /// <summary>Pointer back to the food in the user's library, if any.</summary>
    public Guid? FoodItemId { get; set; }

    public double? ServingsConsumed { get; set; }

    public NutritionFacts Nutrition { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
