import 'nutrition_facts.dart';

/// Where a [FoodItem] in the local DB came from. Used to keep the global
/// nutrition library out of the user's "personal upload" by default — we
/// don't want a sync to push every one of the 20k+ globals back up to the
/// server as a personal copy.
enum FoodOrigin {
  /// Created on this device (or any device by this user). Safe to upload
  /// as a personal food.
  local,

  /// Downloaded from this user's personal cloud library
  /// (`/api/tlife/foods?mine=true`). Re-uploading is idempotent on the
  /// server, but redundant — only upload when the user explicitly opts in
  /// (e.g. they edited it locally).
  cloud,

  /// Downloaded from the global/admin-curated library
  /// (`/api/tlife/foods?global=true`). Should never be uploaded as a
  /// personal food.
  global,
}

FoodOrigin foodOriginFromString(String? s) {
  switch (s) {
    case 'global':
      return FoodOrigin.global;
    case 'local':
      return FoodOrigin.local;
    case 'cloud':
    default:
      // Default = cloud so freshly-migrated rows (which were
      // indistinguishably either global-library or personal-library
      // downloads) stay out of the default upload selection.
      return FoodOrigin.cloud;
  }
}

String foodOriginToString(FoodOrigin o) {
  switch (o) {
    case FoodOrigin.global:
      return 'global';
    case FoodOrigin.cloud:
      return 'cloud';
    case FoodOrigin.local:
      return 'local';
  }
}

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
  final FoodOrigin origin;

  const FoodItem({
    required this.id,
    required this.name,
    this.brand = '',
    required this.servingSize,
    required this.servingUnit,
    required this.nutrition,
    required this.createdAt,
    this.origin = FoodOrigin.local,
  });

  String get displayName => brand.isEmpty ? name : '$name ($brand)';

  Map<String, dynamic> toMap() => {
        'id': id,
        'name': name,
        'brand': brand,
        'serving_size': servingSize,
        'serving_unit': servingUnit,
        'created_at': createdAt.toIso8601String(),
        'origin': foodOriginToString(origin),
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
        origin: foodOriginFromString(map['origin'] as String?),
      );

  FoodItem copyWith({
    String? id,
    String? name,
    String? brand,
    double? servingSize,
    String? servingUnit,
    NutritionFacts? nutrition,
    DateTime? createdAt,
    FoodOrigin? origin,
  }) =>
      FoodItem(
        id: id ?? this.id,
        name: name ?? this.name,
        brand: brand ?? this.brand,
        servingSize: servingSize ?? this.servingSize,
        servingUnit: servingUnit ?? this.servingUnit,
        nutrition: nutrition ?? this.nutrition,
        createdAt: createdAt ?? this.createdAt,
        origin: origin ?? this.origin,
      );
}
