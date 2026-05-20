using System.ComponentModel.DataAnnotations;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Dtos;

/// <summary>
/// Wire format for both global and personal food items. Mirrors the
/// Flutter app's <c>FoodItem</c> JSON exactly so payloads round-trip.
/// </summary>
public class FoodItemDto
{
    public Guid Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Brand { get; set; } = string.Empty;

    public double ServingSize { get; set; } = 1;

    [MaxLength(50)]
    public string ServingUnit { get; set; } = "serving";

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    [MaxLength(64)]
    public string? ClientId { get; set; }

    public NutritionFacts Nutrition { get; set; } = new();

    /// <summary>True if this DTO represents a globally-curated entry.</summary>
    public bool IsGlobal { get; set; }

    /// <summary>True for user-submitted entries already in the global list.</summary>
    public bool PromotedToGlobal { get; set; }

    public static FoodItemDto FromUser(UserFoodItem u) => new()
    {
        Id = u.Id,
        Name = u.Name,
        Brand = u.Brand,
        ServingSize = u.ServingSize,
        ServingUnit = u.ServingUnit,
        CreatedAt = u.CreatedAt,
        UpdatedAt = u.UpdatedAt,
        ClientId = u.ClientId,
        Nutrition = u.Nutrition,
        IsGlobal = false,
        PromotedToGlobal = u.PromotedToGlobal,
    };

    public static FoodItemDto FromGlobal(GlobalFoodItem g) => new()
    {
        Id = g.Id,
        Name = g.Name,
        Brand = g.Brand,
        ServingSize = g.ServingSize,
        ServingUnit = g.ServingUnit,
        CreatedAt = g.CreatedAt,
        UpdatedAt = g.UpdatedAt,
        Nutrition = g.Nutrition,
        IsGlobal = true,
        PromotedToGlobal = false,
    };
}

public class CreateFoodItemRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Brand { get; set; } = string.Empty;

    public double ServingSize { get; set; } = 1;

    [MaxLength(50)]
    public string ServingUnit { get; set; } = "serving";

    [MaxLength(64)]
    public string? ClientId { get; set; }

    public NutritionFacts Nutrition { get; set; } = new();
}

public class PagedResponse<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
