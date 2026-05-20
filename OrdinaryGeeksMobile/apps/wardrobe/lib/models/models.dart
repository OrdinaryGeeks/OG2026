import 'dart:convert';

// ─── Color Tag ───
class ColorTag {
  final int r, g, b;
  final String? label;
  ColorTag({required this.r, required this.g, required this.b, this.label});

  Map<String, dynamic> toMap() => {'r': r, 'g': g, 'b': b, 'label': label};
  factory ColorTag.fromMap(Map<String, dynamic> m) =>
      ColorTag(r: m['r'], g: m['g'], b: m['b'], label: m['label']);

  bool matchesRange(int tr, int tg, int tb, int rangeR, int rangeG, int rangeB) {
    return (r - tr).abs() <= rangeR &&
        (g - tg).abs() <= rangeG &&
        (b - tb).abs() <= rangeB;
  }
}

// ─── Body Slots ───
enum BodySlot {
  head,
  neck,
  chest,
  stomach,
  leftUpperArm,
  rightUpperArm,
  leftLowerArm,
  rightLowerArm,
  leftWrist,
  rightWrist,
  pelvis,
  leftUpperLeg,
  rightUpperLeg,
  leftLowerLeg,
  rightLowerLeg,
  leftFoot,
  rightFoot,
  ears,
}

const Map<String, List<BodySlot>> bodySlotPresets = {
  'upperBody': [
    BodySlot.chest,
    BodySlot.stomach,
    BodySlot.leftUpperArm,
    BodySlot.rightUpperArm,
  ],
  'upperBodyLongSleeve': [
    BodySlot.chest,
    BodySlot.stomach,
    BodySlot.leftUpperArm,
    BodySlot.rightUpperArm,
    BodySlot.leftLowerArm,
    BodySlot.rightLowerArm,
  ],
  'lowerBody': [
    BodySlot.pelvis,
    BodySlot.leftUpperLeg,
    BodySlot.rightUpperLeg,
    BodySlot.leftLowerLeg,
    BodySlot.rightLowerLeg,
  ],
  'lowerBodyShorts': [
    BodySlot.pelvis,
    BodySlot.leftUpperLeg,
    BodySlot.rightUpperLeg,
  ],
  'fullBody': [
    BodySlot.chest,
    BodySlot.stomach,
    BodySlot.leftUpperArm,
    BodySlot.rightUpperArm,
    BodySlot.pelvis,
    BodySlot.leftUpperLeg,
    BodySlot.rightUpperLeg,
    BodySlot.leftLowerLeg,
    BodySlot.rightLowerLeg,
  ],
  'feet': [BodySlot.leftFoot, BodySlot.rightFoot],
  'head': [BodySlot.head],
  'neck': [BodySlot.neck],
  'wrists': [BodySlot.leftWrist, BodySlot.rightWrist],
  'ears': [BodySlot.ears],
};

// ─── Clothing Category & Type ───
class ClothingSubType {
  final String name;
  final List<BodySlot> slots;
  ClothingSubType(this.name, this.slots);
}

class ClothingCategory {
  final String name;
  final List<ClothingSubType> subTypes;
  ClothingCategory(this.name, this.subTypes);
}

final List<ClothingCategory> defaultClothingCategories = [
  ClothingCategory('Shirt - Short Sleeve', [
    ClothingSubType('Button Down', bodySlotPresets['upperBody']!),
    ClothingSubType('Casual', bodySlotPresets['upperBody']!),
    ClothingSubType('Dress', bodySlotPresets['upperBody']!),
    ClothingSubType('Undershirt', bodySlotPresets['upperBody']!),
    ClothingSubType('Comfortable', bodySlotPresets['upperBody']!),
  ]),
  ClothingCategory('Shirt - Long Sleeve', [
    ClothingSubType('Button Down', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Turtle Neck', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Sweater', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Dress', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Casual', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Undershirt', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Comfortable', bodySlotPresets['upperBodyLongSleeve']!),
  ]),
  ClothingCategory('Suit Coat', [
    ClothingSubType('Suit Coat', bodySlotPresets['upperBodyLongSleeve']!),
  ]),
  ClothingCategory('Coat / Jacket', [
    ClothingSubType('Dress', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Casual', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Weather', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Hoodie', bodySlotPresets['upperBodyLongSleeve']!),
    ClothingSubType('Windbreaker', bodySlotPresets['upperBodyLongSleeve']!),
  ]),
  ClothingCategory('Pants', [
    ClothingSubType('Dress', bodySlotPresets['lowerBody']!),
    ClothingSubType('Jeans', bodySlotPresets['lowerBody']!),
    ClothingSubType('Casual', bodySlotPresets['lowerBody']!),
    ClothingSubType('Business', bodySlotPresets['lowerBody']!),
    ClothingSubType('Sweat', bodySlotPresets['lowerBody']!),
  ]),
  ClothingCategory('Dress', [
    ClothingSubType('Casual', bodySlotPresets['fullBody']!),
    ClothingSubType('Business', bodySlotPresets['fullBody']!),
    ClothingSubType('Leisure', bodySlotPresets['fullBody']!),
  ]),
  ClothingCategory('Skirt', [
    ClothingSubType('Casual', bodySlotPresets['lowerBody']!),
    ClothingSubType('Business', bodySlotPresets['lowerBody']!),
    ClothingSubType('Leisure', bodySlotPresets['lowerBody']!),
  ]),
  ClothingCategory('Shorts', [
    ClothingSubType('Sweat', bodySlotPresets['lowerBodyShorts']!),
    ClothingSubType('Dress', bodySlotPresets['lowerBodyShorts']!),
    ClothingSubType('Casual', bodySlotPresets['lowerBodyShorts']!),
    ClothingSubType('Business', bodySlotPresets['lowerBodyShorts']!),
    ClothingSubType('Leisure', bodySlotPresets['lowerBodyShorts']!),
    ClothingSubType('Jeans', bodySlotPresets['lowerBodyShorts']!),
  ]),
  ClothingCategory('Shoes', [
    ClothingSubType('Boots', bodySlotPresets['feet']!),
    ClothingSubType('Dress', bodySlotPresets['feet']!),
    ClothingSubType('Casual', bodySlotPresets['feet']!),
    ClothingSubType('Basketball', bodySlotPresets['feet']!),
    ClothingSubType('Spikes', bodySlotPresets['feet']!),
    ClothingSubType('Tennis', bodySlotPresets['feet']!),
  ]),
  ClothingCategory('Socks', [
    ClothingSubType('Dress', bodySlotPresets['feet']!),
    ClothingSubType('Casual', bodySlotPresets['feet']!),
    ClothingSubType('Sports', bodySlotPresets['feet']!),
  ]),
  ClothingCategory('Stockings', [
    ClothingSubType('Dress', [
      ...bodySlotPresets['lowerBody']!,
      ...bodySlotPresets['feet']!,
    ]),
    ClothingSubType('Casual', [
      ...bodySlotPresets['lowerBody']!,
      ...bodySlotPresets['feet']!,
    ]),
    ClothingSubType('Sports', [
      ...bodySlotPresets['lowerBody']!,
      ...bodySlotPresets['feet']!,
    ]),
  ]),
  ClothingCategory('Headwear', [
    ClothingSubType('Hat', bodySlotPresets['head']!),
    ClothingSubType('Cap', bodySlotPresets['head']!),
    ClothingSubType('Beanie', bodySlotPresets['head']!),
  ]),
  ClothingCategory('Neckwear', [
    ClothingSubType('Tie', bodySlotPresets['neck']!),
    ClothingSubType('Scarf', bodySlotPresets['neck']!),
    ClothingSubType('Necklace', bodySlotPresets['neck']!),
  ]),
  ClothingCategory('Watch', [
    ClothingSubType('Watch', bodySlotPresets['wrists']!),
  ]),
  ClothingCategory('Jewelry', [
    ClothingSubType('Bracelet', bodySlotPresets['wrists']!),
    ClothingSubType('Earrings', bodySlotPresets['ears']!),
    ClothingSubType('Ring', bodySlotPresets['wrists']!),
  ]),
];

// ─── Clothing Item ───
class ClothingItem {
  final String id;
  final String imagePath;
  final String categoryName;
  final String subTypeName;
  final List<BodySlot> bodySlots;
  final List<ColorTag> colorTags;
  final List<String> tags; // user-defined tags like "club", "school", etc.
  final DateTime dateAdded;

  ClothingItem({
    required this.id,
    required this.imagePath,
    required this.categoryName,
    required this.subTypeName,
    required this.bodySlots,
    required this.colorTags,
    required this.tags,
    required this.dateAdded,
  });

  Map<String, dynamic> toMap() => {
        'id': id,
        'imagePath': imagePath,
        'categoryName': categoryName,
        'subTypeName': subTypeName,
        'bodySlots': bodySlots.map((s) => s.name).toList(),
        'colorTags': colorTags.map((c) => c.toMap()).toList(),
        'tags': tags,
        'dateAdded': dateAdded.toIso8601String(),
      };

  factory ClothingItem.fromMap(Map<String, dynamic> m) => ClothingItem(
        id: m['id'],
        imagePath: m['imagePath'],
        categoryName: m['categoryName'],
        subTypeName: m['subTypeName'],
        bodySlots: (m['bodySlots'] as List)
            .map((s) => BodySlot.values.firstWhere((e) => e.name == s))
            .toList(),
        colorTags:
            (m['colorTags'] as List).map((c) => ColorTag.fromMap(c)).toList(),
        tags: List<String>.from(m['tags']),
        dateAdded: DateTime.parse(m['dateAdded']),
      );

  String toJson() => jsonEncode(toMap());
  factory ClothingItem.fromJson(String s) =>
      ClothingItem.fromMap(jsonDecode(s));

  /// Determines the "zone" for mirror display
  String get mirrorZone {
    final cats = categoryName.toLowerCase();
    if (cats.contains('shirt') || cats == 'suit coat') return 'top';
    if (cats.contains('coat') || cats.contains('jacket')) return 'outerwear';
    if (cats == 'pants' || cats == 'skirt' || cats == 'shorts' ||
        cats == 'stockings') return 'bottom';
    if (cats == 'dress') return 'fullbody';
    if (cats == 'shoes') return 'shoes';
    if (cats == 'socks') return 'socks';
    if (cats == 'headwear') return 'head';
    if (cats == 'neckwear') return 'neck';
    if (cats == 'watch' || cats == 'jewelry') {
      if (subTypeName == 'Earrings') return 'ears';
      return 'wrist';
    }
    return 'other';
  }

  bool get isUndershirt =>
      subTypeName.toLowerCase().contains('undershirt');
}

// ─── Saved Outfit ───
class MirrorSlotConfig {
  final String clothingId;
  final int selectedColorIndex; // which color tag to show in swatch mode
  final bool useImage; // true = show image, false = show color swatch

  MirrorSlotConfig({
    required this.clothingId,
    this.selectedColorIndex = 0,
    this.useImage = true,
  });

  Map<String, dynamic> toMap() => {
        'clothingId': clothingId,
        'selectedColorIndex': selectedColorIndex,
        'useImage': useImage,
      };

  factory MirrorSlotConfig.fromMap(Map<String, dynamic> m) => MirrorSlotConfig(
        clothingId: m['clothingId'],
        selectedColorIndex: m['selectedColorIndex'] ?? 0,
        useImage: m['useImage'] ?? true,
      );
}

class SavedOutfit {
  final String id;
  final String name;
  final DateTime date;
  final List<MirrorSlotConfig> slots;
  final bool showSocks;

  SavedOutfit({
    required this.id,
    required this.name,
    required this.date,
    required this.slots,
    this.showSocks = true,
  });

  Map<String, dynamic> toMap() => {
        'id': id,
        'name': name,
        'date': date.toIso8601String(),
        'slots': slots.map((s) => s.toMap()).toList(),
        'showSocks': showSocks,
      };

  factory SavedOutfit.fromMap(Map<String, dynamic> m) => SavedOutfit(
        id: m['id'],
        name: m['name'],
        date: DateTime.parse(m['date']),
        slots:
            (m['slots'] as List).map((s) => MirrorSlotConfig.fromMap(s)).toList(),
        showSocks: m['showSocks'] ?? true,
      );

  String toJson() => jsonEncode(toMap());
  factory SavedOutfit.fromJson(String s) =>
      SavedOutfit.fromMap(jsonDecode(s));
}

// ─── Custom Clothing Type (user-added) ───
class CustomClothingType {
  final String categoryName;
  final String subTypeName;
  final List<BodySlot> slots;

  CustomClothingType({
    required this.categoryName,
    required this.subTypeName,
    required this.slots,
  });

  Map<String, dynamic> toMap() => {
        'categoryName': categoryName,
        'subTypeName': subTypeName,
        'slots': slots.map((s) => s.name).toList(),
      };

  factory CustomClothingType.fromMap(Map<String, dynamic> m) =>
      CustomClothingType(
        categoryName: m['categoryName'],
        subTypeName: m['subTypeName'],
        slots: (m['slots'] as List)
            .map((s) => BodySlot.values.firstWhere((e) => e.name == s))
            .toList(),
      );
}
