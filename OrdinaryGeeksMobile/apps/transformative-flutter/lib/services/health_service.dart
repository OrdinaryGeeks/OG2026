import 'dart:io';

import 'package:health/health.dart';

import '../models/exercise_entry.dart';
import 'database_service.dart';

/// Wraps the `health` package to read workout, heart rate, and step data
/// from:
///   * Apple HealthKit on iOS
///   * Health Connect on Android (Samsung Health auto-syncs to Health Connect
///     on modern Galaxy devices, so Samsung Watch data flows through here)
///
/// IMPORTANT: this service is best-effort. If permissions are denied or the
/// platform is not supported, calls return empty / no-op rather than throwing.
class HealthService {
  HealthService._();
  static final HealthService instance = HealthService._();

  final Health _health = Health();
  bool _configured = false;

  /// Data types we read for workouts / cardio.
  static const _readTypes = <HealthDataType>[
    HealthDataType.WORKOUT,
    HealthDataType.HEART_RATE,
    HealthDataType.STEPS,
    HealthDataType.DISTANCE_WALKING_RUNNING,
    HealthDataType.ACTIVE_ENERGY_BURNED,
  ];

  static List<HealthDataAccess> get _permissions =>
      List.filled(_readTypes.length, HealthDataAccess.READ);

  /// Whether health data is available on this platform at all.
  /// Returns false on desktop or web.
  bool get isPlatformSupported => Platform.isAndroid || Platform.isIOS;

  Future<void> _ensureConfigured() async {
    if (_configured) return;
    await _health.configure();
    _configured = true;
  }

  /// True if Health Connect is installed and ready to use (Android only).
  /// On iOS this returns true if HealthKit is available.
  Future<HealthSdkStatus> getSdkStatus() async {
    if (!isPlatformSupported) return HealthSdkStatus.unsupported;
    await _ensureConfigured();
    if (Platform.isAndroid) {
      try {
        final status = await _health.getHealthConnectSdkStatus();
        switch (status) {
          case HealthConnectSdkStatus.sdkAvailable:
            return HealthSdkStatus.available;
          case HealthConnectSdkStatus.sdkUnavailable:
            return HealthSdkStatus.notInstalled;
          case HealthConnectSdkStatus.sdkUnavailableProviderUpdateRequired:
            return HealthSdkStatus.updateRequired;
          default:
            return HealthSdkStatus.notInstalled;
        }
      } catch (_) {
        return HealthSdkStatus.notInstalled;
      }
    }
    // iOS — HealthKit is part of the OS so just return available
    return HealthSdkStatus.available;
  }

  /// Prompts the user for permission if not already granted.
  /// Returns true if all needed permissions are granted.
  Future<bool> requestAuthorization() async {
    if (!isPlatformSupported) return false;
    await _ensureConfigured();
    try {
      final granted = await _health.hasPermissions(
        _readTypes,
        permissions: _permissions,
      );
      if (granted == true) return true;
      final ok = await _health.requestAuthorization(
        _readTypes,
        permissions: _permissions,
      );
      return ok;
    } catch (_) {
      return false;
    }
  }

  /// Tries to launch the Health Connect installation flow on Android.
  /// No-op on iOS.
  Future<void> installHealthConnect() async {
    if (!Platform.isAndroid) return;
    try {
      await _health.installHealthConnect();
    } catch (_) {}
  }

  /// Pulls workouts from the wearable in the given date range. Each workout
  /// is mapped into an [ExerciseEntry] so it can be saved to the local DB
  /// alongside manually-entered exercises.
  ///
  /// [sessionId] groups everything imported in this sync into a single
  /// workout session.
  Future<List<ExerciseEntry>> fetchWorkouts({
    required DateTime from,
    required DateTime to,
    required String sessionId,
  }) async {
    if (!isPlatformSupported) return [];
    final ok = await requestAuthorization();
    if (!ok) return [];

    List<HealthDataPoint> points;
    try {
      points = await _health.getHealthDataFromTypes(
        types: const [HealthDataType.WORKOUT],
        startTime: from,
        endTime: to,
      );
    } catch (_) {
      return [];
    }
    final dedup = Health().removeDuplicates(points);

    final results = <ExerciseEntry>[];
    for (final p in dedup) {
      final value = p.value;
      if (value is! WorkoutHealthValue) continue;

      final activity = value.workoutActivityType.name;
      final isCardio = _isCardioActivity(value.workoutActivityType);
      final durationMin =
          p.dateTo.difference(p.dateFrom).inSeconds / 60.0;
      final dist = value.totalDistance == null
          ? null
          : (value.totalDistance!.toDouble() / 1000.0); // metres -> km
      final cal = value.totalEnergyBurned?.toInt();

      // Pull heart rate samples that fall inside this workout's window so we
      // can attach an avg/max to the exercise entry.
      final hr = await _heartRateForWindow(p.dateFrom, p.dateTo);

      results.add(ExerciseEntry(
        id: p.uuid,
        sessionId: sessionId,
        date: _fmtDate(p.dateFrom),
        workoutType: isCardio ? 'cardio' : 'weightlifting',
        name: _humanizeActivity(activity),
        duration: durationMin,
        distance: dist,
        caloriesBurned: cal,
        avgHeartRate: hr.$1,
        maxHeartRate: hr.$2,
        fromHealthSync: true,
      ));
    }
    return results;
  }

  /// (avg, max) heart rate during a window, or (null, null) if no samples.
  Future<(int?, int?)> _heartRateForWindow(
      DateTime start, DateTime end) async {
    try {
      final raw = await _health.getHealthDataFromTypes(
        types: const [HealthDataType.HEART_RATE],
        startTime: start,
        endTime: end,
      );
      if (raw.isEmpty) return (null, null);
      final values = raw
          .map((p) => p.value)
          .whereType<NumericHealthValue>()
          .map((v) => v.numericValue.toDouble())
          .where((v) => v > 0)
          .toList();
      if (values.isEmpty) return (null, null);
      final avg = (values.reduce((a, b) => a + b) / values.length).round();
      final max = values.reduce((a, b) => a > b ? a : b).round();
      return (avg, max);
    } catch (_) {
      return (null, null);
    }
  }

  /// Returns total step count and active calories for [date].
  Future<DailyHealthSummary> fetchDailySummary(DateTime date) async {
    if (!isPlatformSupported) return const DailyHealthSummary();
    final ok = await requestAuthorization();
    if (!ok) return const DailyHealthSummary();

    final start = DateTime(date.year, date.month, date.day);
    final end = start.add(const Duration(days: 1));

    int? steps;
    int? cal;
    double? distKm;
    try {
      steps = await _health.getTotalStepsInInterval(start, end);
    } catch (_) {}

    try {
      final calRaw = await _health.getHealthDataFromTypes(
        types: const [HealthDataType.ACTIVE_ENERGY_BURNED],
        startTime: start,
        endTime: end,
      );
      double total = 0;
      for (final p in calRaw) {
        final v = p.value;
        if (v is NumericHealthValue) {
          total += v.numericValue.toDouble();
        }
      }
      if (total > 0) cal = total.round();
    } catch (_) {}

    try {
      final distRaw = await _health.getHealthDataFromTypes(
        types: const [HealthDataType.DISTANCE_WALKING_RUNNING],
        startTime: start,
        endTime: end,
      );
      double total = 0;
      for (final p in distRaw) {
        final v = p.value;
        if (v is NumericHealthValue) {
          total += v.numericValue.toDouble();
        }
      }
      if (total > 0) distKm = total / 1000.0;
    } catch (_) {}

    return DailyHealthSummary(
      steps: steps,
      activeCalories: cal,
      distanceKm: distKm,
    );
  }

  /// Convenience: pull workouts since the last successful sync and persist
  /// any new ones into the local DB. Returns count of entries added.
  Future<int> syncWorkoutsSinceLastSync({
    required DatabaseService db,
    required String sessionId,
  }) async {
    final last = await db.getLastHealthSync('workouts');
    final from =
        last ?? DateTime.now().subtract(const Duration(days: 30));
    final to = DateTime.now();
    final entries = await fetchWorkouts(
      from: from,
      to: to,
      sessionId: sessionId,
    );
    int added = 0;
    for (final e in entries) {
      await db.insertExercise(e);
      added++;
    }
    if (added > 0 || last == null) {
      await db.setLastHealthSync('workouts', to);
    }
    return added;
  }

  // ── helpers ────────────────────────────────────────────────────────────────

  bool _isCardioActivity(HealthWorkoutActivityType t) {
    const cardio = {
      HealthWorkoutActivityType.RUNNING,
      HealthWorkoutActivityType.WALKING,
      HealthWorkoutActivityType.BIKING,
      HealthWorkoutActivityType.SWIMMING,
      HealthWorkoutActivityType.HIKING,
      HealthWorkoutActivityType.ROWING,
      HealthWorkoutActivityType.ELLIPTICAL,
      HealthWorkoutActivityType.STAIR_CLIMBING,
      HealthWorkoutActivityType.CARDIO_DANCE,
      HealthWorkoutActivityType.HIGH_INTENSITY_INTERVAL_TRAINING,
    };
    return cardio.contains(t);
  }

  String _humanizeActivity(String enumName) {
    final lower = enumName.toLowerCase().replaceAll('_', ' ');
    return lower
        .split(' ')
        .map((w) => w.isEmpty ? w : '${w[0].toUpperCase()}${w.substring(1)}')
        .join(' ');
  }

  String _fmtDate(DateTime d) =>
      '${d.year}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';
}

enum HealthSdkStatus {
  available,
  notInstalled,
  updateRequired,
  unsupported,
}

class DailyHealthSummary {
  final int? steps;
  final int? activeCalories;
  final double? distanceKm;
  const DailyHealthSummary({
    this.steps,
    this.activeCalories,
    this.distanceKm,
  });

  bool get isEmpty =>
      steps == null && activeCalories == null && distanceKm == null;
}
