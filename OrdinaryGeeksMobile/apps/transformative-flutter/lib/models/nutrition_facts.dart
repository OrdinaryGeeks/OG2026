/// Full nutrition facts for a food item (per serving).
/// All values stored in standard units:
///   - weights: grams (g)
///   - vitamins as % Daily Value (0–100+)
///   - minerals as mg
class NutritionFacts {
  // Macros
  final double? calories;
  final double? totalFatG;
  final double? saturatedFatG;
  final double? transFatG;
  final double? polyunsaturatedFatG;
  final double? monounsaturatedFatG;
  final double? cholesterolMg;
  final double? sodiumMg;
  final double? totalCarbsG;
  final double? dietaryFiberG;
  final double? totalSugarsG;
  final double? addedSugarsG;
  final double? proteinG;

  // Vitamins (% DV)
  final double? vitaminDPct;
  final double? vitaminCPct;
  final double? vitaminB6Pct;
  final double? vitaminAPct;
  final double? vitaminB12Pct;
  final double? vitaminEPct;
  final double? vitaminKPct;

  // Minerals (mg unless noted)
  final double? calciumMg;
  final double? ironMg;
  final double? potassiumMg;
  final double? magnesiumMg;
  final double? zincMg;
  final double? phosphorusMg;

  // Flags / tags
  final bool glutenFree;
  final bool dairyFree;
  final bool vegan;
  final bool vegetarian;
  final bool organic;
  final List<String> customTags;

  const NutritionFacts({
    this.calories,
    this.totalFatG,
    this.saturatedFatG,
    this.transFatG,
    this.polyunsaturatedFatG,
    this.monounsaturatedFatG,
    this.cholesterolMg,
    this.sodiumMg,
    this.totalCarbsG,
    this.dietaryFiberG,
    this.totalSugarsG,
    this.addedSugarsG,
    this.proteinG,
    this.vitaminDPct,
    this.vitaminCPct,
    this.vitaminB6Pct,
    this.vitaminAPct,
    this.vitaminB12Pct,
    this.vitaminEPct,
    this.vitaminKPct,
    this.calciumMg,
    this.ironMg,
    this.potassiumMg,
    this.magnesiumMg,
    this.zincMg,
    this.phosphorusMg,
    this.glutenFree = false,
    this.dairyFree = false,
    this.vegan = false,
    this.vegetarian = false,
    this.organic = false,
    this.customTags = const [],
  });

  /// Scale all numeric values by [factor] (e.g. 1.5 servings eaten).
  NutritionFacts scale(double factor) => NutritionFacts(
        calories: _s(calories, factor),
        totalFatG: _s(totalFatG, factor),
        saturatedFatG: _s(saturatedFatG, factor),
        transFatG: _s(transFatG, factor),
        polyunsaturatedFatG: _s(polyunsaturatedFatG, factor),
        monounsaturatedFatG: _s(monounsaturatedFatG, factor),
        cholesterolMg: _s(cholesterolMg, factor),
        sodiumMg: _s(sodiumMg, factor),
        totalCarbsG: _s(totalCarbsG, factor),
        dietaryFiberG: _s(dietaryFiberG, factor),
        totalSugarsG: _s(totalSugarsG, factor),
        addedSugarsG: _s(addedSugarsG, factor),
        proteinG: _s(proteinG, factor),
        vitaminDPct: _s(vitaminDPct, factor),
        vitaminCPct: _s(vitaminCPct, factor),
        vitaminB6Pct: _s(vitaminB6Pct, factor),
        vitaminAPct: _s(vitaminAPct, factor),
        vitaminB12Pct: _s(vitaminB12Pct, factor),
        vitaminEPct: _s(vitaminEPct, factor),
        vitaminKPct: _s(vitaminKPct, factor),
        calciumMg: _s(calciumMg, factor),
        ironMg: _s(ironMg, factor),
        potassiumMg: _s(potassiumMg, factor),
        magnesiumMg: _s(magnesiumMg, factor),
        zincMg: _s(zincMg, factor),
        phosphorusMg: _s(phosphorusMg, factor),
        glutenFree: glutenFree,
        dairyFree: dairyFree,
        vegan: vegan,
        vegetarian: vegetarian,
        organic: organic,
        customTags: customTags,
      );

  /// Add two NutritionFacts together (for daily/weekly totals).
  NutritionFacts operator +(NutritionFacts o) => NutritionFacts(
        calories: _a(calories, o.calories),
        totalFatG: _a(totalFatG, o.totalFatG),
        saturatedFatG: _a(saturatedFatG, o.saturatedFatG),
        transFatG: _a(transFatG, o.transFatG),
        polyunsaturatedFatG: _a(polyunsaturatedFatG, o.polyunsaturatedFatG),
        monounsaturatedFatG: _a(monounsaturatedFatG, o.monounsaturatedFatG),
        cholesterolMg: _a(cholesterolMg, o.cholesterolMg),
        sodiumMg: _a(sodiumMg, o.sodiumMg),
        totalCarbsG: _a(totalCarbsG, o.totalCarbsG),
        dietaryFiberG: _a(dietaryFiberG, o.dietaryFiberG),
        totalSugarsG: _a(totalSugarsG, o.totalSugarsG),
        addedSugarsG: _a(addedSugarsG, o.addedSugarsG),
        proteinG: _a(proteinG, o.proteinG),
        vitaminDPct: _a(vitaminDPct, o.vitaminDPct),
        vitaminCPct: _a(vitaminCPct, o.vitaminCPct),
        vitaminB6Pct: _a(vitaminB6Pct, o.vitaminB6Pct),
        vitaminAPct: _a(vitaminAPct, o.vitaminAPct),
        vitaminB12Pct: _a(vitaminB12Pct, o.vitaminB12Pct),
        vitaminEPct: _a(vitaminEPct, o.vitaminEPct),
        vitaminKPct: _a(vitaminKPct, o.vitaminKPct),
        calciumMg: _a(calciumMg, o.calciumMg),
        ironMg: _a(ironMg, o.ironMg),
        potassiumMg: _a(potassiumMg, o.potassiumMg),
        magnesiumMg: _a(magnesiumMg, o.magnesiumMg),
        zincMg: _a(zincMg, o.zincMg),
        phosphorusMg: _a(phosphorusMg, o.phosphorusMg),
      );

  static double? _s(double? v, double f) => v == null ? null : v * f;
  static double? _a(double? a, double? b) =>
      (a == null && b == null) ? null : (a ?? 0) + (b ?? 0);

  Map<String, dynamic> toMap() => {
        'calories': calories,
        'total_fat_g': totalFatG,
        'saturated_fat_g': saturatedFatG,
        'trans_fat_g': transFatG,
        'poly_fat_g': polyunsaturatedFatG,
        'mono_fat_g': monounsaturatedFatG,
        'cholesterol_mg': cholesterolMg,
        'sodium_mg': sodiumMg,
        'total_carbs_g': totalCarbsG,
        'fiber_g': dietaryFiberG,
        'total_sugars_g': totalSugarsG,
        'added_sugars_g': addedSugarsG,
        'protein_g': proteinG,
        'vit_d_pct': vitaminDPct,
        'vit_c_pct': vitaminCPct,
        'vit_b6_pct': vitaminB6Pct,
        'vit_a_pct': vitaminAPct,
        'vit_b12_pct': vitaminB12Pct,
        'vit_e_pct': vitaminEPct,
        'vit_k_pct': vitaminKPct,
        'calcium_mg': calciumMg,
        'iron_mg': ironMg,
        'potassium_mg': potassiumMg,
        'magnesium_mg': magnesiumMg,
        'zinc_mg': zincMg,
        'phosphorus_mg': phosphorusMg,
        'gluten_free': glutenFree ? 1 : 0,
        'dairy_free': dairyFree ? 1 : 0,
        'vegan': vegan ? 1 : 0,
        'vegetarian': vegetarian ? 1 : 0,
        'organic': organic ? 1 : 0,
        'custom_tags': customTags.join('|'),
      };

  factory NutritionFacts.fromMap(Map<String, dynamic> m) => NutritionFacts(
        calories: _d(m['calories']),
        totalFatG: _d(m['total_fat_g']),
        saturatedFatG: _d(m['saturated_fat_g']),
        transFatG: _d(m['trans_fat_g']),
        polyunsaturatedFatG: _d(m['poly_fat_g']),
        monounsaturatedFatG: _d(m['mono_fat_g']),
        cholesterolMg: _d(m['cholesterol_mg']),
        sodiumMg: _d(m['sodium_mg']),
        totalCarbsG: _d(m['total_carbs_g']),
        dietaryFiberG: _d(m['fiber_g']),
        totalSugarsG: _d(m['total_sugars_g']),
        addedSugarsG: _d(m['added_sugars_g']),
        proteinG: _d(m['protein_g']),
        vitaminDPct: _d(m['vit_d_pct']),
        vitaminCPct: _d(m['vit_c_pct']),
        vitaminB6Pct: _d(m['vit_b6_pct']),
        vitaminAPct: _d(m['vit_a_pct']),
        vitaminB12Pct: _d(m['vit_b12_pct']),
        vitaminEPct: _d(m['vit_e_pct']),
        vitaminKPct: _d(m['vit_k_pct']),
        calciumMg: _d(m['calcium_mg']),
        ironMg: _d(m['iron_mg']),
        potassiumMg: _d(m['potassium_mg']),
        magnesiumMg: _d(m['magnesium_mg']),
        zincMg: _d(m['zinc_mg']),
        phosphorusMg: _d(m['phosphorus_mg']),
        glutenFree: (m['gluten_free'] as int? ?? 0) == 1,
        dairyFree: (m['dairy_free'] as int? ?? 0) == 1,
        vegan: (m['vegan'] as int? ?? 0) == 1,
        vegetarian: (m['vegetarian'] as int? ?? 0) == 1,
        organic: (m['organic'] as int? ?? 0) == 1,
        customTags: _tags(m['custom_tags']),
      );

  static double? _d(dynamic v) {
    if (v == null) return null;
    if (v is double) return v;
    if (v is int) return v.toDouble();
    return double.tryParse(v.toString());
  }

  static List<String> _tags(dynamic v) =>
      v == null || (v as String).isEmpty ? [] : v.split('|');

  /// Parses customTags from a wire payload (API or backup blob). The .NET
  /// backend stores tags as a single `|`-joined string, but older clients
  /// and some backup files use a JSON array — accept both.
  static List<String> customTagsFromWire(dynamic v) {
    if (v == null) return const [];
    if (v is List) {
      return v.map((e) => e.toString()).toList();
    }
    final s = v.toString().trim();
    if (s.isEmpty) return const [];
    return s
        .split('|')
        .map((e) => e.trim())
        .where((e) => e.isNotEmpty)
        .toList();
  }

  bool get isEmpty =>
      calories == null &&
      totalFatG == null &&
      proteinG == null &&
      totalCarbsG == null;
}

/// Daily Reference Values for % DV calculation display
class DailyValues {
  static const double totalFatG = 78;
  static const double saturatedFatG = 20;
  static const double cholesterolMg = 300;
  static const double sodiumMg = 2300;
  static const double totalCarbsG = 275;
  static const double dietaryFiberG = 28;
  static const double addedSugarsG = 50;
  static const double proteinG = 50;
  static const double calciumMg = 1300;
  static const double ironMg = 18;
  static const double potassiumMg = 4700;
  static const double vitaminDMcg = 20; // mcg
}
