using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Embeddable nutrition facts. Maps 1:1 with the Flutter app's
/// NutritionFacts class so JSON deserialisation is symmetric.
/// All values are per single serving.
/// </summary>
public class NutritionFacts
{
    public double? Calories { get; set; }

    // Fats
    public double? TotalFatG { get; set; }
    public double? SaturatedFatG { get; set; }
    public double? TransFatG { get; set; }
    public double? PolyFatG { get; set; }
    public double? MonoFatG { get; set; }

    public double? CholesterolMg { get; set; }
    public double? SodiumMg { get; set; }

    // Carbs
    public double? TotalCarbsG { get; set; }
    public double? FiberG { get; set; }
    public double? TotalSugarsG { get; set; }
    public double? AddedSugarsG { get; set; }

    public double? ProteinG { get; set; }

    // Vitamins (% of DV)
    public double? VitDPct { get; set; }
    public double? VitCPct { get; set; }
    public double? VitB6Pct { get; set; }
    public double? VitAPct { get; set; }
    public double? VitB12Pct { get; set; }
    public double? VitEPct { get; set; }
    public double? VitKPct { get; set; }

    // Minerals
    public double? CalciumMg { get; set; }
    public double? IronMg { get; set; }
    public double? PotassiumMg { get; set; }
    public double? MagnesiumMg { get; set; }
    public double? ZincMg { get; set; }
    public double? PhosphorusMg { get; set; }

    // Diet flags
    public bool GlutenFree { get; set; }
    public bool DairyFree { get; set; }
    public bool Vegan { get; set; }
    public bool Vegetarian { get; set; }
    public bool Organic { get; set; }

    [MaxLength(500)]
    public string CustomTags { get; set; } = string.Empty;
}
