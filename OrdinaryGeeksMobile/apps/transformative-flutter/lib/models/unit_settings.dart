/// Holds global unit preferences for the app.
class UnitSettings {
  final String weightUnit;   // 'kg' or 'lbs'
  final String distanceUnit; // 'km' or 'mi'
  final String drinkUnit;    // 'fl oz', 'litre', 'gal'
  final String foodUnit;     // 'oz', 'g'
  // Custom extras the user can add
  final List<String> customWeightUnits;
  final List<String> customDistanceUnits;
  final List<String> customDrinkUnits;
  final List<String> customFoodUnits;

  const UnitSettings({
    this.weightUnit = 'lbs',
    this.distanceUnit = 'mi',
    this.drinkUnit = 'fl oz',
    this.foodUnit = 'oz',
    this.customWeightUnits = const [],
    this.customDistanceUnits = const [],
    this.customDrinkUnits = const [],
    this.customFoodUnits = const [],
  });

  List<String> get allWeightUnits => ['kg', 'lbs', ...customWeightUnits];
  List<String> get allDistanceUnits => ['mi', 'km', 'ft', ...customDistanceUnits];
  List<String> get allDrinkUnits => ['fl oz', 'litre', 'gal', ...customDrinkUnits];
  List<String> get allFoodUnits => ['oz', 'g', ...customFoodUnits];

  UnitSettings copyWith({
    String? weightUnit,
    String? distanceUnit,
    String? drinkUnit,
    String? foodUnit,
    List<String>? customWeightUnits,
    List<String>? customDistanceUnits,
    List<String>? customDrinkUnits,
    List<String>? customFoodUnits,
  }) =>
      UnitSettings(
        weightUnit: weightUnit ?? this.weightUnit,
        distanceUnit: distanceUnit ?? this.distanceUnit,
        drinkUnit: drinkUnit ?? this.drinkUnit,
        foodUnit: foodUnit ?? this.foodUnit,
        customWeightUnits: customWeightUnits ?? this.customWeightUnits,
        customDistanceUnits: customDistanceUnits ?? this.customDistanceUnits,
        customDrinkUnits: customDrinkUnits ?? this.customDrinkUnits,
        customFoodUnits: customFoodUnits ?? this.customFoodUnits,
      );

  Map<String, dynamic> toMap() => {
        'weight_unit': weightUnit,
        'distance_unit': distanceUnit,
        'drink_unit': drinkUnit,
        'food_unit': foodUnit,
        'custom_weight': customWeightUnits.join('|'),
        'custom_distance': customDistanceUnits.join('|'),
        'custom_drink': customDrinkUnits.join('|'),
        'custom_food': customFoodUnits.join('|'),
      };

  factory UnitSettings.fromMap(Map<String, dynamic> map) => UnitSettings(
        weightUnit: map['weight_unit'] as String? ?? 'lbs',
        distanceUnit: map['distance_unit'] as String? ?? 'mi',
        drinkUnit: map['drink_unit'] as String? ?? 'fl oz',
        foodUnit: map['food_unit'] as String? ?? 'oz',
        customWeightUnits: _split(map['custom_weight']),
        customDistanceUnits: _split(map['custom_distance']),
        customDrinkUnits: _split(map['custom_drink']),
        customFoodUnits: _split(map['custom_food']),
      );

  static List<String> _split(dynamic v) =>
      v == null || (v as String).isEmpty ? [] : v.split('|');
}
