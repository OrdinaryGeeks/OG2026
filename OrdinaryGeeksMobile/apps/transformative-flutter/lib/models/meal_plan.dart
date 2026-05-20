import 'nutrition_facts.dart';

/// Mirrors MealPlanSummaryDto on the .NET API.
class MealPlanSummary {
  final String id;
  final String name;
  final String goal;
  final String description;
  final int targetCalories;
  final int? targetProteinG;
  final int? targetCarbsG;
  final int? targetFatG;
  final int durationDays;
  final int dayCount;

  const MealPlanSummary({
    required this.id,
    required this.name,
    required this.goal,
    required this.description,
    required this.targetCalories,
    required this.targetProteinG,
    required this.targetCarbsG,
    required this.targetFatG,
    required this.durationDays,
    required this.dayCount,
  });

  factory MealPlanSummary.fromJson(Map<String, dynamic> j) => MealPlanSummary(
        id: j['id'] as String,
        name: j['name'] as String? ?? '',
        goal: j['goal'] as String? ?? 'maintain',
        description: j['description'] as String? ?? '',
        targetCalories: (j['targetCalories'] as num?)?.toInt() ?? 0,
        targetProteinG: (j['targetProteinG'] as num?)?.toInt(),
        targetCarbsG: (j['targetCarbsG'] as num?)?.toInt(),
        targetFatG: (j['targetFatG'] as num?)?.toInt(),
        durationDays: (j['durationDays'] as num?)?.toInt() ?? 7,
        dayCount: (j['dayCount'] as num?)?.toInt() ?? 0,
      );
}

class MealPlanItem {
  final String id;
  final String mealSlot;
  final int sortOrder;
  final String? globalFoodItemId;
  final String name;
  final double quantity;
  final String unit;
  final String groceryCategory;
  final String? preparationNote;
  final List<String> substituteFoodIds;
  final String? substitutionNote;
  final NutritionFacts? itemNutrition;

  const MealPlanItem({
    required this.id,
    required this.mealSlot,
    required this.sortOrder,
    required this.globalFoodItemId,
    required this.name,
    required this.quantity,
    required this.unit,
    required this.groceryCategory,
    required this.preparationNote,
    required this.substituteFoodIds,
    required this.substitutionNote,
    required this.itemNutrition,
  });

  factory MealPlanItem.fromJson(Map<String, dynamic> j) {
    final n = j['itemNutrition'] as Map<String, dynamic>?;
    return MealPlanItem(
      id: j['id'] as String,
      mealSlot: j['mealSlot'] as String? ?? 'Meal',
      sortOrder: (j['sortOrder'] as num?)?.toInt() ?? 0,
      globalFoodItemId: j['globalFoodItemId'] as String?,
      name: j['name'] as String? ?? '',
      quantity: (j['quantity'] as num?)?.toDouble() ?? 1,
      unit: j['unit'] as String? ?? 'serving',
      groceryCategory: j['groceryCategory'] as String? ?? 'Pantry',
      preparationNote: j['preparationNote'] as String?,
      substituteFoodIds: (j['substituteFoodIds'] as List<dynamic>?)
              ?.whereType<String>()
              .toList() ??
          const [],
      substitutionNote: j['substitutionNote'] as String?,
      itemNutrition: n == null ? null : _nutritionFromJson(n),
    );
  }
}

class MealPlanDay {
  final String id;
  final int dayNumber;
  final String label;
  final List<MealPlanItem> items;
  final double calories;
  final double proteinG;
  final double carbsG;
  final double fatG;

  const MealPlanDay({
    required this.id,
    required this.dayNumber,
    required this.label,
    required this.items,
    required this.calories,
    required this.proteinG,
    required this.carbsG,
    required this.fatG,
  });

  factory MealPlanDay.fromJson(Map<String, dynamic> j) {
    final totals = (j['totals'] as Map<String, dynamic>?) ?? const {};
    return MealPlanDay(
      id: j['id'] as String,
      dayNumber: (j['dayNumber'] as num?)?.toInt() ?? 1,
      label: j['label'] as String? ?? '',
      items: ((j['items'] as List<dynamic>?) ?? const [])
          .map((e) => MealPlanItem.fromJson(e as Map<String, dynamic>))
          .toList(),
      calories: (totals['calories'] as num?)?.toDouble() ?? 0,
      proteinG: (totals['proteinG'] as num?)?.toDouble() ?? 0,
      carbsG: (totals['carbsG'] as num?)?.toDouble() ?? 0,
      fatG: (totals['fatG'] as num?)?.toDouble() ?? 0,
    );
  }
}

class MealPlanDetail extends MealPlanSummary {
  final List<MealPlanDay> days;
  const MealPlanDetail({
    required super.id,
    required super.name,
    required super.goal,
    required super.description,
    required super.targetCalories,
    required super.targetProteinG,
    required super.targetCarbsG,
    required super.targetFatG,
    required super.durationDays,
    required super.dayCount,
    required this.days,
  });

  factory MealPlanDetail.fromJson(Map<String, dynamic> j) {
    final summary = MealPlanSummary.fromJson(j);
    return MealPlanDetail(
      id: summary.id,
      name: summary.name,
      goal: summary.goal,
      description: summary.description,
      targetCalories: summary.targetCalories,
      targetProteinG: summary.targetProteinG,
      targetCarbsG: summary.targetCarbsG,
      targetFatG: summary.targetFatG,
      durationDays: summary.durationDays,
      dayCount: summary.dayCount,
      days: ((j['days'] as List<dynamic>?) ?? const [])
          .map((e) => MealPlanDay.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

class GroceryListItem {
  final String id;
  final String name;
  final double quantity;
  final String unit;
  final String category;
  final String? globalFoodItemId;
  bool purchased;
  String? notes;
  final int sortOrder;

  GroceryListItem({
    required this.id,
    required this.name,
    required this.quantity,
    required this.unit,
    required this.category,
    required this.globalFoodItemId,
    required this.purchased,
    required this.notes,
    required this.sortOrder,
  });

  factory GroceryListItem.fromJson(Map<String, dynamic> j) => GroceryListItem(
        id: j['id'] as String,
        name: j['name'] as String? ?? '',
        quantity: (j['quantity'] as num?)?.toDouble() ?? 0,
        unit: j['unit'] as String? ?? '',
        category: j['category'] as String? ?? 'Pantry',
        globalFoodItemId: j['globalFoodItemId'] as String?,
        purchased: (j['purchased'] as bool?) ?? false,
        notes: j['notes'] as String?,
        sortOrder: (j['sortOrder'] as num?)?.toInt() ?? 0,
      );
}

class GroceryListData {
  final String id;
  final String name;
  final String? mealPlanId;
  final DateTime createdAt;
  final List<GroceryListItem> items;

  const GroceryListData({
    required this.id,
    required this.name,
    required this.mealPlanId,
    required this.createdAt,
    required this.items,
  });

  factory GroceryListData.fromJson(Map<String, dynamic> j) => GroceryListData(
        id: j['id'] as String,
        name: j['name'] as String? ?? '',
        mealPlanId: j['mealPlanId'] as String?,
        createdAt: DateTime.tryParse(j['createdAt'] as String? ?? '') ??
            DateTime.now(),
        items: ((j['items'] as List<dynamic>?) ?? const [])
            .map((e) => GroceryListItem.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

NutritionFacts _nutritionFromJson(Map<String, dynamic> j) => NutritionFacts(
      calories: (j['calories'] as num?)?.toDouble(),
      totalFatG: (j['totalFatG'] as num?)?.toDouble(),
      saturatedFatG: (j['saturatedFatG'] as num?)?.toDouble(),
      transFatG: (j['transFatG'] as num?)?.toDouble(),
      polyunsaturatedFatG: (j['polyFatG'] as num?)?.toDouble(),
      monounsaturatedFatG: (j['monoFatG'] as num?)?.toDouble(),
      cholesterolMg: (j['cholesterolMg'] as num?)?.toDouble(),
      sodiumMg: (j['sodiumMg'] as num?)?.toDouble(),
      totalCarbsG: (j['totalCarbsG'] as num?)?.toDouble(),
      dietaryFiberG: (j['fiberG'] as num?)?.toDouble(),
      totalSugarsG: (j['totalSugarsG'] as num?)?.toDouble(),
      addedSugarsG: (j['addedSugarsG'] as num?)?.toDouble(),
      proteinG: (j['proteinG'] as num?)?.toDouble(),
      glutenFree: (j['glutenFree'] as bool?) ?? false,
      dairyFree: (j['dairyFree'] as bool?) ?? false,
      vegan: (j['vegan'] as bool?) ?? false,
      vegetarian: (j['vegetarian'] as bool?) ?? false,
      organic: (j['organic'] as bool?) ?? false,
      customTags: ((j['customTags'] as List<dynamic>?) ?? const [])
          .map((e) => e.toString())
          .toList(),
    );
