import 'dart:convert';

/// Represents one completed set with its own reps and optional weight.
class SetEntry {
  final int setNumber;
  final int reps;
  final double? weight;

  const SetEntry({
    required this.setNumber,
    required this.reps,
    this.weight,
  });

  Map<String, dynamic> toJson() => {
        'setNumber': setNumber,
        'reps': reps,
        'weight': weight,
      };

  factory SetEntry.fromJson(Map<String, dynamic> j) => SetEntry(
        setNumber: j['setNumber'] as int,
        reps: j['reps'] as int,
        weight: (j['weight'] as num?)?.toDouble(),
      );
}

/// A GPS coordinate + timestamp captured during an outdoor run.
class GpsPoint {
  final double lat;
  final double lng;
  final DateTime timestamp;
  final double? altitudeM;

  const GpsPoint({
    required this.lat,
    required this.lng,
    required this.timestamp,
    this.altitudeM,
  });

  Map<String, dynamic> toJson() => {
        'lat': lat,
        'lng': lng,
        'ts': timestamp.millisecondsSinceEpoch,
        'alt': altitudeM,
      };

  factory GpsPoint.fromJson(Map<String, dynamic> j) => GpsPoint(
        lat: (j['lat'] as num).toDouble(),
        lng: (j['lng'] as num).toDouble(),
        timestamp: DateTime.fromMillisecondsSinceEpoch(j['ts'] as int),
        altitudeM: (j['alt'] as num?)?.toDouble(),
      );
}

class ExerciseEntry {
  final String id;
  final String sessionId;
  final String date;
  final String workoutType; // 'cardio' or 'weightlifting'
  final String name;
  final List<String> bodyParts;

  // Legacy single-value fields (kept for DB back-compat)
  final int? sets;
  final int? reps;
  final double? weight;

  // Per-set data (replaces legacy sets/reps/weight for weightlifting)
  final List<SetEntry> setData;

  final double? duration; // minutes
  final double? distance;
  final int? caloriesBurned;
  final String? notes;

  // Workout photos (absolute file paths)
  final List<String> photoPaths;

  // Outdoor run fields
  final bool isOutdoorRun;
  final List<GpsPoint> gpsRoute;

  // Self-ratings on a 1-5 scale, captured after completing the exercise
  final int? formRating;
  final int? difficultyRating;
  final int? speedRating;

  // Heart rate data pulled from Samsung Health / Health Connect / HealthKit
  final int? avgHeartRate;
  final int? maxHeartRate;

  /// True if this entry was created/imported from a wearable rather than
  /// entered by hand.
  final bool fromHealthSync;

  const ExerciseEntry({
    required this.id,
    required this.sessionId,
    required this.date,
    required this.workoutType,
    required this.name,
    this.bodyParts = const [],
    this.sets,
    this.reps,
    this.weight,
    this.setData = const [],
    this.duration,
    this.distance,
    this.caloriesBurned,
    this.notes,
    this.photoPaths = const [],
    this.isOutdoorRun = false,
    this.gpsRoute = const [],
    this.formRating,
    this.difficultyRating,
    this.speedRating,
    this.avgHeartRate,
    this.maxHeartRate,
    this.fromHealthSync = false,
  });

  /// True if the user has rated this exercise on at least one dimension.
  bool get hasRating =>
      formRating != null || difficultyRating != null || speedRating != null;

  /// 1-5 average across whichever ratings exist, else null.
  double? get averageRating {
    final ratings = [
      formRating,
      difficultyRating,
      speedRating,
    ].whereType<int>().toList();
    if (ratings.isEmpty) return null;
    return ratings.fold<int>(0, (a, b) => a + b) / ratings.length;
  }

  /// Returns per-set breakdown, falling back to legacy single fields.
  List<SetEntry> get effectiveSets {
    if (setData.isNotEmpty) return setData;
    if (sets != null && reps != null) {
      return List.generate(
        sets!,
        (i) => SetEntry(setNumber: i + 1, reps: reps!, weight: weight),
      );
    }
    return [];
  }

  Map<String, dynamic> toMap() => {
        'id': id,
        'session_id': sessionId,
        'date': date,
        'workout_type': workoutType,
        'name': name,
        'body_parts': bodyParts.join(','),
        'sets': sets,
        'reps': reps,
        'weight': weight,
        'set_data': setData.isEmpty
            ? null
            : jsonEncode(setData.map((s) => s.toJson()).toList()),
        'duration': duration,
        'distance': distance,
        'calories_burned': caloriesBurned,
        'notes': notes,
        'photo_paths': photoPaths.isEmpty ? null : jsonEncode(photoPaths),
        'is_outdoor_run': isOutdoorRun ? 1 : 0,
        'gps_route': gpsRoute.isEmpty
            ? null
            : jsonEncode(gpsRoute.map((p) => p.toJson()).toList()),
        'form_rating': formRating,
        'difficulty_rating': difficultyRating,
        'speed_rating': speedRating,
        'avg_heart_rate': avgHeartRate,
        'max_heart_rate': maxHeartRate,
        'from_health_sync': fromHealthSync ? 1 : 0,
      };

  factory ExerciseEntry.fromMap(Map<String, dynamic> map) {
    List<SetEntry> parsedSets = [];
    final setDataRaw = map['set_data'] as String?;
    if (setDataRaw != null && setDataRaw.isNotEmpty) {
      try {
        final list = jsonDecode(setDataRaw) as List<dynamic>;
        parsedSets = list
            .map((e) => SetEntry.fromJson(e as Map<String, dynamic>))
            .toList();
      } catch (_) {}
    }

    List<String> photos = [];
    final photosRaw = map['photo_paths'] as String?;
    if (photosRaw != null && photosRaw.isNotEmpty) {
      try {
        photos = List<String>.from(jsonDecode(photosRaw) as List<dynamic>);
      } catch (_) {}
    }

    List<GpsPoint> route = [];
    final routeRaw = map['gps_route'] as String?;
    if (routeRaw != null && routeRaw.isNotEmpty) {
      try {
        final list = jsonDecode(routeRaw) as List<dynamic>;
        route = list
            .map((e) => GpsPoint.fromJson(e as Map<String, dynamic>))
            .toList();
      } catch (_) {}
    }

    return ExerciseEntry(
      id: map['id'] as String,
      sessionId: map['session_id'] as String? ?? '',
      date: map['date'] as String,
      workoutType: map['workout_type'] as String,
      name: map['name'] as String,
      bodyParts: (map['body_parts'] as String?)?.isNotEmpty == true
          ? (map['body_parts'] as String).split(',')
          : const [],
      sets: map['sets'] as int?,
      reps: map['reps'] as int?,
      weight: (map['weight'] as num?)?.toDouble(),
      setData: parsedSets,
      duration: (map['duration'] as num?)?.toDouble(),
      distance: (map['distance'] as num?)?.toDouble(),
      caloriesBurned: map['calories_burned'] as int?,
      notes: map['notes'] as String?,
      photoPaths: photos,
      isOutdoorRun: (map['is_outdoor_run'] as int? ?? 0) == 1,
      gpsRoute: route,
      formRating: map['form_rating'] as int?,
      difficultyRating: map['difficulty_rating'] as int?,
      speedRating: map['speed_rating'] as int?,
      avgHeartRate: map['avg_heart_rate'] as int?,
      maxHeartRate: map['max_heart_rate'] as int?,
      fromHealthSync: (map['from_health_sync'] as int? ?? 0) == 1,
    );
  }

  ExerciseEntry copyWith({
    List<SetEntry>? setData,
    List<String>? photoPaths,
    int? caloriesBurned,
    double? distance,
    double? duration,
    List<GpsPoint>? gpsRoute,
    bool? isOutdoorRun,
    int? formRating,
    int? difficultyRating,
    int? speedRating,
    int? avgHeartRate,
    int? maxHeartRate,
    bool? fromHealthSync,
    String? notes,
    List<String>? bodyParts,
  }) =>
      ExerciseEntry(
        id: id,
        sessionId: sessionId,
        date: date,
        workoutType: workoutType,
        name: name,
        bodyParts: bodyParts ?? this.bodyParts,
        sets: sets,
        reps: reps,
        weight: weight,
        setData: setData ?? this.setData,
        duration: duration ?? this.duration,
        distance: distance ?? this.distance,
        caloriesBurned: caloriesBurned ?? this.caloriesBurned,
        notes: notes ?? this.notes,
        photoPaths: photoPaths ?? this.photoPaths,
        isOutdoorRun: isOutdoorRun ?? this.isOutdoorRun,
        gpsRoute: gpsRoute ?? this.gpsRoute,
        formRating: formRating ?? this.formRating,
        difficultyRating: difficultyRating ?? this.difficultyRating,
        speedRating: speedRating ?? this.speedRating,
        avgHeartRate: avgHeartRate ?? this.avgHeartRate,
        maxHeartRate: maxHeartRate ?? this.maxHeartRate,
        fromHealthSync: fromHealthSync ?? this.fromHealthSync,
      );
}
