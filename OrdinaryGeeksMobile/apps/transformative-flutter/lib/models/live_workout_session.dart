/// Mirrors the backend [LiveExerciseSegmentDto] — one exercise inside an
/// in-progress workout. The session's cumulative-calorie counter is snapshotted
/// at start/end so the per-exercise calorie burn is just the delta.
class LiveExerciseSegment {
  final String id;
  final String exerciseName;
  final DateTime startedAt;
  final DateTime? endedAt;
  final int caloriesAtStart;
  final int? caloriesAtEnd;
  final int? caloriesBurned;
  final int? avgHeartRate;
  final int? maxHeartRate;

  const LiveExerciseSegment({
    required this.id,
    required this.exerciseName,
    required this.startedAt,
    required this.endedAt,
    required this.caloriesAtStart,
    required this.caloriesAtEnd,
    required this.caloriesBurned,
    required this.avgHeartRate,
    required this.maxHeartRate,
  });

  bool get isActive => endedAt == null;

  factory LiveExerciseSegment.fromJson(Map<String, dynamic> j) =>
      LiveExerciseSegment(
        id: j['id'] as String,
        exerciseName: j['exerciseName'] as String,
        startedAt: DateTime.parse(j['startedAt'] as String),
        endedAt: j['endedAt'] == null
            ? null
            : DateTime.parse(j['endedAt'] as String),
        caloriesAtStart: (j['caloriesAtStart'] as num?)?.toInt() ?? 0,
        caloriesAtEnd: (j['caloriesAtEnd'] as num?)?.toInt(),
        caloriesBurned: (j['caloriesBurned'] as num?)?.toInt(),
        avgHeartRate: (j['avgHeartRate'] as num?)?.toInt(),
        maxHeartRate: (j['maxHeartRate'] as num?)?.toInt(),
      );
}

/// Mirrors the backend [LiveWorkoutSessionDto] — the in-progress workout a
/// paired Galaxy Watch is streaming into TLife.
class LiveWorkoutSession {
  final String id;
  final String exerciseName;
  final String workoutType; // "cardio" or "strength"
  final DateTime startedAt;
  final DateTime? endedAt;
  final int lastCalories;
  final int? lastHeartRate;
  final int? avgHeartRate;
  final int? maxHeartRate;
  final double? distanceMeters;
  final DateTime? lastSampleAt;
  final List<LiveExerciseSegment> segments;

  const LiveWorkoutSession({
    required this.id,
    required this.exerciseName,
    required this.workoutType,
    required this.startedAt,
    required this.endedAt,
    required this.lastCalories,
    required this.lastHeartRate,
    required this.avgHeartRate,
    required this.maxHeartRate,
    required this.distanceMeters,
    required this.lastSampleAt,
    required this.segments,
  });

  bool get isActive => endedAt == null;
  bool get isCardio => workoutType == 'cardio';

  Duration get elapsed =>
      (endedAt ?? DateTime.now().toUtc()).difference(startedAt);

  LiveExerciseSegment? get activeSegment =>
      segments.where((s) => s.isActive).cast<LiveExerciseSegment?>().firstOrNull;

  factory LiveWorkoutSession.fromJson(Map<String, dynamic> j) =>
      LiveWorkoutSession(
        id: j['id'] as String,
        exerciseName: j['exerciseName'] as String,
        workoutType: (j['workoutType'] as String?) ?? 'strength',
        startedAt: DateTime.parse(j['startedAt'] as String),
        endedAt: j['endedAt'] == null
            ? null
            : DateTime.parse(j['endedAt'] as String),
        lastCalories: (j['lastCalories'] as num?)?.toInt() ?? 0,
        lastHeartRate: (j['lastHeartRate'] as num?)?.toInt(),
        avgHeartRate: (j['avgHeartRate'] as num?)?.toInt(),
        maxHeartRate: (j['maxHeartRate'] as num?)?.toInt(),
        distanceMeters: (j['distanceMeters'] as num?)?.toDouble(),
        lastSampleAt: j['lastSampleAt'] == null
            ? null
            : DateTime.parse(j['lastSampleAt'] as String),
        segments: (j['segments'] as List<dynamic>?)
                ?.map((e) =>
                    LiveExerciseSegment.fromJson(e as Map<String, dynamic>))
                .toList() ??
            const [],
      );
}

extension _FirstOrNull<T> on Iterable<T> {
  T? get firstOrNull {
    final it = iterator;
    return it.moveNext() ? it.current : null;
  }
}
