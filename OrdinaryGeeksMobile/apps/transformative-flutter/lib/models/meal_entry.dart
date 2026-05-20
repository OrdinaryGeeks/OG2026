import 'nutrition_facts.dart';

const mealCategories = ['Breakfast', 'Lunch', 'Dinner', 'Snack', 'Other'];

class MealEntry {
  final String id;
  final String date;
  final String category;
  final String type; // 'food' or 'drink'
  final String name;
  final String size;
  final String sizeUnit;
  final int? calories;
  final String? notes;
  final String? timeEaten; // 'HH:mm'
  // Link to food library item for auto-calculated nutrition
  final String? foodItemId;
  final double? servingsConsumed; // how many servings eaten
  // Actual consumed nutrition (may be auto-calculated or manually entered)
  final NutritionFacts nutrition;

  const MealEntry({
    required this.id,
    required this.date,
    required this.category,
    required this.type,
    required this.name,
    required this.size,
    this.sizeUnit = '',
    this.calories,
    this.notes,
    this.timeEaten,
    this.foodItemId,
    this.servingsConsumed,
    this.nutrition = const NutritionFacts(),
  });

  Map<String, dynamic> toMap() => {
        'id': id,
        'date': date,
        'category': category,
        'type': type,
        'name': name,
        'size': size,
        'size_unit': sizeUnit,
        'calories': calories,
        'notes': notes,
        'time_eaten': timeEaten,
        'food_item_id': foodItemId,
        'servings_consumed': servingsConsumed,
        ...{
          for (final e in nutrition.toMap().entries)
            'nutr_${e.key}': e.value
        },
      };

  factory MealEntry.fromMap(Map<String, dynamic> map) {
    // Extract nutrition sub-map (keys prefixed with 'nutr_')
    final nutritionMap = <String, dynamic>{};
    for (final e in map.entries) {
      if (e.key.startsWith('nutr_')) {
        nutritionMap[e.key.substring(5)] = e.value;
      }
    }
    return MealEntry(
      id: map['id'] as String,
      date: map['date'] as String,
      category: map['category'] as String? ?? 'Other',
      type: map['type'] as String,
      name: map['name'] as String,
      size: map['size'] as String,
      sizeUnit: map['size_unit'] as String? ?? '',
      calories: map['calories'] as int?,
      notes: map['notes'] as String?,
      timeEaten: map['time_eaten'] as String?,
      foodItemId: map['food_item_id'] as String?,
      servingsConsumed: (map['servings_consumed'] as num?)?.toDouble(),
      nutrition: nutritionMap.isEmpty
          ? const NutritionFacts()
          : NutritionFacts.fromMap(nutritionMap),
    );
  }

  MealEntry copyWith({
    String? id,
    String? date,
    String? category,
    String? type,
    String? name,
    String? size,
    String? sizeUnit,
    int? calories,
    String? notes,
    String? timeEaten,
    String? foodItemId,
    double? servingsConsumed,
    NutritionFacts? nutrition,
  }) =>
      MealEntry(
        id: id ?? this.id,
        date: date ?? this.date,
        category: category ?? this.category,
        type: type ?? this.type,
        name: name ?? this.name,
        size: size ?? this.size,
        sizeUnit: sizeUnit ?? this.sizeUnit,
        calories: calories ?? this.calories,
        notes: notes ?? this.notes,
        timeEaten: timeEaten ?? this.timeEaten,
        foodItemId: foodItemId ?? this.foodItemId,
        servingsConsumed: servingsConsumed ?? this.servingsConsumed,
        nutrition: nutrition ?? this.nutrition,
      );
}
