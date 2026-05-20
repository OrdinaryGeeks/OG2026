using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// A user's personal food entry. Only visible to the user that owns it
/// (and to admins). Can be promoted into a <see cref="GlobalFoodItem"/>
/// by an admin via <c>POST /api/admin/promote/{id}</c>.
/// </summary>
public class UserFoodItem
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
    /// Mirror of the local Flutter id so a downloaded item can be reconciled
    /// with the local SQLite row.
    /// </summary>
    [MaxLength(64)]
    public string? ClientId { get; set; }

    // Owner
    [Required]
    public string UserId { get; set; } = string.Empty;

    // Nutrition facts (owned/embedded by EF)
    public NutritionFacts Nutrition { get; set; } = new();

    /// <summary>
    /// True after an admin has promoted this item to the global list.
    /// Useful so we don't promote the same item twice.
    /// </summary>
    public bool PromotedToGlobal { get; set; }

    public Guid? PromotedGlobalId { get; set; }
}
