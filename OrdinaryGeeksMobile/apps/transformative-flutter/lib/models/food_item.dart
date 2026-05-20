import 'nutrition_facts.dart';

/// A reusable food item in the user's personal food library.
/// Stores per-serving nutrition so we can auto-calculate consumed amounts.
class FoodItem {
  final String id;
  final String name;
  final String brand; // optional
  final double servingSize;
  final String servingUnit; // e.g. 'g', 'oz', 'cup', 'piece'
  final NutritionFacts nutrition; // per [servingSize] [servingUnit]
  final DateTime createdAt;

  const FoodItem({
    required this.id,
    required this.name,
    this.brand = '',
    required this.servingSize,
    required this.servingUnit,
    required this.nutrition,
    required this.createdAt,
  });

  String get displayName => brand.isEmpty ? name : '$name ($brand)';

  Map<String, dynamic> toMap() => {
        'id': id,
        'name': name,
        'brand': brand,
        'serving_size': servingSize,
        'serving_unit': servingUnit,
        'created_at': createdAt.toIso8601String(),
        ...nutrition.toMap(),
      };

  factory FoodItem.fromMap(Map<String, dynamic> map) => FoodItem(
        id: map['id'] as String,
        name: map['name'] as String,
        brand: map['brand'] as String? ?? '',
        servingSize: (map['serving_size'] as num?)?.toDouble() ?? 1.0,
        servingUnit: map['serving_unit'] as String? ?? 'serving',
        nutrition: NutritionFacts.fromMap(map),
        createdAt: DateTime.tryParse(map['created_at'] as String? ?? '') ??
            DateTime.now(),
      );

  FoodItem copyWith({
    String? id,
    String? name,
    String? brand,
    double? servingSize,
    String? servingUnit,
    NutritionFacts? nutrition,
    DateTime? createdAt,
  }) =>
      FoodItem(
        id: id ?? this.id,
        name: name ?? this.name,
        brand: brand ?? this.brand,
        servingSize: servingSize ?? this.servingSize,
        servingUnit: servingUnit ?? this.servingUnit,
        nutrition: nutrition ?? this.nutrition,
        createdAt: createdAt ?? this.createdAt,
      );
}
