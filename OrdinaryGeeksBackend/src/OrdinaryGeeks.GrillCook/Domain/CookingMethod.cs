namespace OrdinaryGeeks.GrillCook.Domain;

/// <summary>
/// Cooking method for a knowledge entry. Stored as a string in the database
/// (via EF conversion) so the wire/storage format stays human-readable and
/// new methods can be added later without renumbering.
/// </summary>
public enum CookingMethod
{
    Grill,
    Oven,
    Stove,
    Pot,        // boiling, simmering, stewing
    SlowCooker,
    PressureCooker,
    AirFryer,
    Smoker,
    SousVide,
    Microwave,
    Other,
}

public static class CookingMethodExtensions
{
    /// <summary>Stable lowercase wire value (e.g. "slow-cooker"). Never localize.</summary>
    public static string ToWire(this CookingMethod m) => m switch
    {
        CookingMethod.Grill           => "grill",
        CookingMethod.Oven            => "oven",
        CookingMethod.Stove           => "stove",
        CookingMethod.Pot             => "pot",
        CookingMethod.SlowCooker      => "slow-cooker",
        CookingMethod.PressureCooker  => "pressure-cooker",
        CookingMethod.AirFryer        => "air-fryer",
        CookingMethod.Smoker          => "smoker",
        CookingMethod.SousVide        => "sous-vide",
        CookingMethod.Microwave       => "microwave",
        CookingMethod.Other           => "other",
        _ => "other",
    };

    public static CookingMethod FromWire(string? wire) => wire switch
    {
        "grill"            => CookingMethod.Grill,
        "oven"             => CookingMethod.Oven,
        "stove"            => CookingMethod.Stove,
        "pot"              => CookingMethod.Pot,
        "slow-cooker"      => CookingMethod.SlowCooker,
        "pressure-cooker"  => CookingMethod.PressureCooker,
        "air-fryer"        => CookingMethod.AirFryer,
        "smoker"           => CookingMethod.Smoker,
        "sous-vide"        => CookingMethod.SousVide,
        "microwave"        => CookingMethod.Microwave,
        _                  => CookingMethod.Other,
    };
}
