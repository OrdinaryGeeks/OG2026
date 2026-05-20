using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Admin-curated food entry visible to every authenticated user.
/// Created either by an admin directly via <c>POST /api/global-foods</c>
/// or by promoting a <see cref="UserFoodItem"/>.
/// </summary>
public class GlobalFoodItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Brand { get; set; } = string.Empty;

    public double ServingSize { get; set; } = 1;

    [MaxLength(50)]
    public string ServingUnit { get; set; } = "serving";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Optional pointer to the user-submitted item this was promoted from.
    /// Null when an admin created the global entry directly.
    /// </summary>
    public Guid? SourceUserFoodItemId { get; set; }

    /// <summary>
    /// Identity user id of the admin who curated this entry (audit only).
    /// </summary>
    [MaxLength(450)]
    public string? CuratedByUserId { get; set; }

    public NutritionFacts Nutrition { get; set; } = new();

    /// <summary>
    /// Lets admins hide a global food without deleting it. The /api/foods/global
    /// list filters out non-published entries by default.
    /// </summary>
    public bool IsPublished { get; set; } = true;
}
