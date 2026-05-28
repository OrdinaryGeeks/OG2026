// Domain models for the GrillCook mobile app.
//
// JSON shape MUST match:
//   - Backend: OrdinaryGeeks.GrillCook.Models.Dtos
//   - Web:     OrdinaryGeeksFrontend/src/sections/grillcook/types/models.ts
//
// Field names use lowerCamelCase on the wire (matches React).

// ── CookingMethod ────────────────────────────────────────────────────────────

enum CookingMethod {
  grill,
  oven,
  stove,
  pot,
  slowCooker,
  pressureCooker,
  airFryer,
  smoker,
  sousVide,
  microwave,
  other,
}

/// Stable lowercase-hyphen wire value. Never localize.
String cookingMethodToWire(CookingMethod m) {
  switch (m) {
    case CookingMethod.grill:           return 'grill';
    case CookingMethod.oven:            return 'oven';
    case CookingMethod.stove:           return 'stove';
    case CookingMethod.pot:             return 'pot';
    case CookingMethod.slowCooker:      return 'slow-cooker';
    case CookingMethod.pressureCooker:  return 'pressure-cooker';
    case CookingMethod.airFryer:        return 'air-fryer';
    case CookingMethod.smoker:          return 'smoker';
    case CookingMethod.sousVide:        return 'sous-vide';
    case CookingMethod.microwave:       return 'microwave';
    case CookingMethod.other:           return 'other';
  }
}

CookingMethod cookingMethodFromWire(String? wire) {
  switch (wire) {
    case 'grill':           return CookingMethod.grill;
    case 'oven':            return CookingMethod.oven;
    case 'stove':           return CookingMethod.stove;
    case 'pot':             return CookingMethod.pot;
    case 'slow-cooker':     return CookingMethod.slowCooker;
    case 'pressure-cooker': return CookingMethod.pressureCooker;
    case 'air-fryer':       return CookingMethod.airFryer;
    case 'smoker':          return CookingMethod.smoker;
    case 'sous-vide':       return CookingMethod.sousVide;
    case 'microwave':       return CookingMethod.microwave;
    default:                return CookingMethod.other;
  }
}

String methodLabel(CookingMethod m) {
  switch (m) {
    case CookingMethod.grill:          return 'Grill';
    case CookingMethod.oven:           return 'Oven';
    case CookingMethod.stove:          return 'Stovetop';
    case CookingMethod.pot:            return 'Pot / boiling';
    case CookingMethod.slowCooker:     return 'Slow cooker';
    case CookingMethod.pressureCooker: return 'Pressure cooker';
    case CookingMethod.airFryer:       return 'Air fryer';
    case CookingMethod.smoker:         return 'Smoker';
    case CookingMethod.sousVide:       return 'Sous vide';
    case CookingMethod.microwave:      return 'Microwave';
    case CookingMethod.other:          return 'Other';
  }
}

// ── KnowledgeEntry ───────────────────────────────────────────────────────────

enum KnowledgeSource { system, user }

KnowledgeSource _sourceFromWire(String? s) =>
  s == 'system' ? KnowledgeSource.system : KnowledgeSource.user;

class KnowledgeEntry {
  KnowledgeEntry({
    required this.id,
    required this.food,
    this.cut,
    required this.method,
    this.tempF,
    this.timeMinutes,
    this.timeUnit,
    this.internalTargetF,
    this.notes,
    required this.source,
    required this.createdAt,
    required this.updatedAt,
  });

  final String         id;
  final String         food;
  final String?        cut;
  final CookingMethod  method;
  final int?           tempF;
  final int?           timeMinutes;
  final String?        timeUnit;
  final int?           internalTargetF;
  final String?        notes;
  final KnowledgeSource source;
  final DateTime       createdAt;
  final DateTime       updatedAt;

  factory KnowledgeEntry.fromJson(Map<String, dynamic> j) => KnowledgeEntry(
    id:              (j['id'] ?? '').toString(),
    food:            (j['food'] ?? '').toString(),
    cut:             j['cut'] as String?,
    method:          cookingMethodFromWire(j['method'] as String?),
    tempF:           (j['tempF']           as num?)?.toInt(),
    timeMinutes:     (j['timeMinutes']     as num?)?.toInt(),
    timeUnit:        j['timeUnit'] as String?,
    internalTargetF: (j['internalTargetF'] as num?)?.toInt(),
    notes:           j['notes'] as String?,
    source:          _sourceFromWire(j['source'] as String?),
    createdAt:       DateTime.tryParse((j['createdAt'] ?? '').toString()) ?? DateTime.now().toUtc(),
    updatedAt:       DateTime.tryParse((j['updatedAt'] ?? '').toString()) ?? DateTime.now().toUtc(),
  );

  Map<String, dynamic> toJson() => {
    'id':              id,
    'food':            food,
    'cut':             cut,
    'method':          cookingMethodToWire(method),
    'tempF':           tempF,
    'timeMinutes':     timeMinutes,
    'timeUnit':        timeUnit,
    'internalTargetF': internalTargetF,
    'notes':           notes,
    'source':          source.name,
    'createdAt':       createdAt.toUtc().toIso8601String(),
    'updatedAt':       updatedAt.toUtc().toIso8601String(),
  };

  String get title => cut == null || cut!.isEmpty ? food : '$food — $cut';
}

// Create/update request payloads. The server assigns id + timestamps.
class KnowledgeWriteRequest {
  KnowledgeWriteRequest({
    required this.food,
    this.cut,
    required this.method,
    this.tempF,
    this.timeMinutes,
    this.timeUnit,
    this.internalTargetF,
    this.notes,
  });

  final String        food;
  final String?       cut;
  final CookingMethod method;
  final int?          tempF;
  final int?          timeMinutes;
  final String?       timeUnit;
  final int?          internalTargetF;
  final String?       notes;

  Map<String, dynamic> toJson() => {
    'food':            food,
    if (cut != null)             'cut':             cut,
    'method':          cookingMethodToWire(method),
    if (tempF != null)           'tempF':           tempF,
    if (timeMinutes != null)     'timeMinutes':     timeMinutes,
    if (timeUnit != null)        'timeUnit':        timeUnit,
    if (internalTargetF != null) 'internalTargetF': internalTargetF,
    if (notes != null)           'notes':           notes,
  };
}

// ── CookSession ──────────────────────────────────────────────────────────────

class CookSession {
  CookSession({
    required this.id,
    this.knowledgeEntryId,
    required this.food,
    this.cut,
    required this.method,
    this.targetTimeMinutes,
    this.targetTempF,
    this.targetInternalF,
    this.actualTimeMinutes,
    this.actualTempF,
    this.actualInternalF,
    this.notes,
    required this.startedAt,
    this.endedAt,
  });

  final String        id;
  final String?       knowledgeEntryId;
  final String        food;
  final String?       cut;
  final CookingMethod method;
  final int?          targetTimeMinutes;
  final int?          targetTempF;
  final int?          targetInternalF;
  final int?          actualTimeMinutes;
  final int?          actualTempF;
  final int?          actualInternalF;
  final String?       notes;
  final DateTime      startedAt;
  final DateTime?     endedAt;

  bool   get isActive => endedAt == null;
  String get title    => cut == null || cut!.isEmpty ? food : '$food — $cut';

  factory CookSession.fromJson(Map<String, dynamic> j) => CookSession(
    id:                (j['id'] ?? '').toString(),
    knowledgeEntryId:  j['knowledgeEntryId'] as String?,
    food:              (j['food'] ?? '').toString(),
    cut:               j['cut'] as String?,
    method:            cookingMethodFromWire(j['method'] as String?),
    targetTimeMinutes: (j['targetTimeMinutes'] as num?)?.toInt(),
    targetTempF:       (j['targetTempF']       as num?)?.toInt(),
    targetInternalF:   (j['targetInternalF']   as num?)?.toInt(),
    actualTimeMinutes: (j['actualTimeMinutes'] as num?)?.toInt(),
    actualTempF:       (j['actualTempF']       as num?)?.toInt(),
    actualInternalF:   (j['actualInternalF']   as num?)?.toInt(),
    notes:             j['notes'] as String?,
    startedAt:         DateTime.tryParse((j['startedAt'] ?? '').toString()) ?? DateTime.now().toUtc(),
    endedAt:           j['endedAt'] != null ? DateTime.tryParse(j['endedAt'].toString()) : null,
  );

  CookSession copyWith({
    String?         food,
    String?         cut,
    CookingMethod?  method,
    int?            targetTimeMinutes,
    int?            targetTempF,
    int?            targetInternalF,
    int?            actualTimeMinutes,
    int?            actualTempF,
    int?            actualInternalF,
    String?         notes,
    DateTime?       endedAt,
  }) => CookSession(
    id:                id,
    knowledgeEntryId:  knowledgeEntryId,
    food:              food              ?? this.food,
    cut:               cut               ?? this.cut,
    method:            method            ?? this.method,
    targetTimeMinutes: targetTimeMinutes ?? this.targetTimeMinutes,
    targetTempF:       targetTempF       ?? this.targetTempF,
    targetInternalF:   targetInternalF   ?? this.targetInternalF,
    actualTimeMinutes: actualTimeMinutes ?? this.actualTimeMinutes,
    actualTempF:       actualTempF       ?? this.actualTempF,
    actualInternalF:   actualInternalF   ?? this.actualInternalF,
    notes:             notes             ?? this.notes,
    startedAt:         startedAt,
    endedAt:           endedAt           ?? this.endedAt,
  );
}

class StartCookSessionRequest {
  StartCookSessionRequest({
    this.knowledgeEntryId,
    required this.food,
    this.cut,
    required this.method,
    this.targetTimeMinutes,
    this.targetTempF,
    this.targetInternalF,
    this.notes,
  });

  final String?       knowledgeEntryId;
  final String        food;
  final String?       cut;
  final CookingMethod method;
  final int?          targetTimeMinutes;
  final int?          targetTempF;
  final int?          targetInternalF;
  final String?       notes;

  Map<String, dynamic> toJson() => {
    if (knowledgeEntryId != null)   'knowledgeEntryId':  knowledgeEntryId,
    'food':              food,
    if (cut != null)                 'cut':               cut,
    'method':            cookingMethodToWire(method),
    if (targetTimeMinutes != null)   'targetTimeMinutes': targetTimeMinutes,
    if (targetTempF != null)         'targetTempF':       targetTempF,
    if (targetInternalF != null)     'targetInternalF':   targetInternalF,
    if (notes != null)               'notes':             notes,
  };
}

class UpdateCookSessionRequest {
  UpdateCookSessionRequest({
    this.food,
    this.cut,
    this.method,
    this.targetTimeMinutes,
    this.targetTempF,
    this.targetInternalF,
    this.actualTimeMinutes,
    this.actualTempF,
    this.actualInternalF,
    this.notes,
  });

  final String?        food;
  final String?        cut;
  final CookingMethod? method;
  final int?           targetTimeMinutes;
  final int?           targetTempF;
  final int?           targetInternalF;
  final int?           actualTimeMinutes;
  final int?           actualTempF;
  final int?           actualInternalF;
  final String?        notes;

  Map<String, dynamic> toJson() => {
    if (food != null)              'food':              food,
    if (cut != null)               'cut':               cut,
    if (method != null)            'method':            cookingMethodToWire(method!),
    if (targetTimeMinutes != null) 'targetTimeMinutes': targetTimeMinutes,
    if (targetTempF != null)       'targetTempF':       targetTempF,
    if (targetInternalF != null)   'targetInternalF':   targetInternalF,
    if (actualTimeMinutes != null) 'actualTimeMinutes': actualTimeMinutes,
    if (actualTempF != null)       'actualTempF':       actualTempF,
    if (actualInternalF != null)   'actualInternalF':   actualInternalF,
    if (notes != null)             'notes':             notes,
  };
}

class EndCookSessionRequest {
  EndCookSessionRequest({
    this.actualTimeMinutes,
    this.actualTempF,
    this.actualInternalF,
    this.notes,
  });

  final int?    actualTimeMinutes;
  final int?    actualTempF;
  final int?    actualInternalF;
  final String? notes;

  Map<String, dynamic> toJson() => {
    if (actualTimeMinutes != null) 'actualTimeMinutes': actualTimeMinutes,
    if (actualTempF != null)       'actualTempF':       actualTempF,
    if (actualInternalF != null)   'actualInternalF':   actualInternalF,
    if (notes != null)             'notes':             notes,
  };
}
