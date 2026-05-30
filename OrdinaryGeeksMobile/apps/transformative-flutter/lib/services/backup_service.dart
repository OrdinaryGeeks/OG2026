import 'dart:convert';

import 'package:http/http.dart' as http;

import '../models/exercise_entry.dart';
import '../models/food_item.dart';
import '../models/meal_entry.dart';
import '../models/nutrition_facts.dart';
import '../models/workout_session.dart';
import 'database_service.dart';

/// Format version of the backup JSON. Bump when the layout changes
/// incompatibly so importers can refuse old files.
const int kBackupVersion = 1;

/// Produces and consumes the same JSON shape used by the .NET API's
/// `/api/backup/export` endpoint. Lets the Flutter app exchange data
/// with the React web app or another phone losslessly.
class BackupService {
  BackupService._();
  static final BackupService instance = BackupService._();

  final _db = DatabaseService();

  // ── Export ──────────────────────────────────────────────────────────────

  /// Serialise the local database to a backup map. JSON-encode it for
  /// writing to a file.
  ///
  /// [foodOrigins] limits which foods are included by their [FoodOrigin].
  /// Defaults to local-only — the global library shouldn't be uploaded as
  /// personal foods, and 'cloud' foods are already on the server unchanged.
  /// [includeWorkouts]/[includeExercises]/[includeMeals] let the upload
  /// sheet uncheck whole categories.
  Future<Map<String, dynamic>> buildBackup({
    String? userEmail,
    String? userDisplayName,
    String? userId,
    Set<FoodOrigin> foodOrigins = const {FoodOrigin.local},
    bool includeWorkouts = true,
    bool includeExercises = true,
    bool includeMeals = true,
  }) async {
    final foods = foodOrigins.isEmpty
        ? const <FoodItem>[]
        : await _db.getFoodItemsByOrigin(foodOrigins);
    final allMeals = includeMeals
        ? await _db.getMealsForDateRange('0000-01-01', '9999-12-31')
        : const <MealEntry>[];
    final allExercises = includeExercises
        ? await _db.getExercisesForDateRange('0000-01-01', '9999-12-31')
        : const <ExerciseEntry>[];
    final uniqueSessions = <WorkoutSession>[];
    if (includeWorkouts) {
      // No range query in DatabaseService for sessions; iterate dates
      // surfaced by exercises and meals.
      final allDates = {
        ...allExercises.map((e) => e.date),
        ...allMeals.map((m) => m.date),
      };
      final allSessions = <WorkoutSession>[];
      for (final d in allDates) {
        allSessions.addAll(await _db.getSessionsForDate(d));
      }
      final seenIds = <String>{};
      for (final s in allSessions) {
        if (seenIds.add(s.id)) uniqueSessions.add(s);
      }
    }

    return {
      'version': kBackupVersion,
      'exportedAt': DateTime.now().toUtc().toIso8601String(),
      'source': 'flutter',
      if (userId != null || userEmail != null)
        'user': {
          if (userId != null) 'userId': userId,
          if (userEmail != null) 'email': userEmail,
          if (userDisplayName != null) 'displayName': userDisplayName,
        },
      'foodItems': foods.map(_foodToJson).toList(),
      'workoutSessions': uniqueSessions.map(_sessionToJson).toList(),
      'exercises': allExercises.map(_exerciseToJson).toList(),
      'meals': allMeals.map(_mealToJson).toList(),
    };
  }

  Future<String> buildBackupJson({
    String? userEmail,
    String? userDisplayName,
    String? userId,
  }) async {
    final m = await buildBackup(
      userEmail: userEmail,
      userDisplayName: userDisplayName,
      userId: userId,
    );
    const enc = JsonEncoder.withIndent('  ');
    return enc.convert(m);
  }

  /// Direct phone → server upload: builds the backup and POSTs it to
  /// `/api/tlife/backup/import` so the data shows up on the web app without
  /// the user having to save a file and re-upload it through a browser.
  ///
  /// [baseUrl] is the API origin (e.g. `https://...`); the path is appended.
  /// [token] is a bearer access token for the signed-in user.
  Future<UploadSummary> uploadToServer({
    required String baseUrl,
    required String token,
    String? userEmail,
    String? userDisplayName,
    String? userId,
    bool overwriteExisting = true,
    bool replaceAll = false,
    Set<FoodOrigin> foodOrigins = const {FoodOrigin.local},
    bool includeWorkouts = true,
    bool includeExercises = true,
    bool includeMeals = true,
  }) async {
    final body = await buildBackup(
      userEmail: userEmail,
      userDisplayName: userDisplayName,
      userId: userId,
      foodOrigins: foodOrigins,
      includeWorkouts: includeWorkouts,
      includeExercises: includeExercises,
      includeMeals: includeMeals,
    );

    final base = baseUrl.replaceFirst(RegExp(r'/+$'), '');
    final uri = Uri.parse('$base/api/tlife/backup/import').replace(
      queryParameters: {
        'overwriteExisting': overwriteExisting.toString(),
        'replaceAll': replaceAll.toString(),
      },
    );

    final res = await http.post(
      uri,
      headers: {
        'Content-Type': 'application/json',
        'Accept': 'application/json',
        'Authorization': 'Bearer $token',
      },
      body: jsonEncode(body),
    );
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Upload failed (${res.statusCode}): ${res.body}');
    }
    final j = jsonDecode(res.body) as Map<String, dynamic>;
    return UploadSummary.fromJson(j);
  }

  /// GET /api/tlife/backup/export and feed it straight into [importFromMap].
  /// Mirrors [uploadToServer] in the other direction.
  ///
  /// [replaceAll] wipes every local table first — appropriate for the
  /// "restore after re-install" flow. Leave false to merge cloud rows into
  /// the local DB.
  Future<ImportSummary> downloadFromServer({
    required String baseUrl,
    required String token,
    bool overwriteExisting = true,
    bool replaceAll = false,
  }) async {
    final base = baseUrl.replaceFirst(RegExp(r'/+$'), '');
    final uri = Uri.parse('$base/api/tlife/backup/export');
    final res = await http.get(uri, headers: {
      'Accept': 'application/json',
      'Authorization': 'Bearer $token',
    });
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Download failed (${res.statusCode}): ${res.body}');
    }
    return importFromJson(
      res.body,
      overwriteExisting: overwriteExisting,
      replaceAll: replaceAll,
    );
  }

  // ── Import ──────────────────────────────────────────────────────────────

  /// Imports a backup JSON string into the local database.
  /// [overwriteExisting]: when true (default), rows with the same id are
  /// overwritten. When false, duplicates are skipped.
  /// [replaceAll]: when true, every row in every local table is wiped
  /// before importing.
  Future<ImportSummary> importFromJson(
    String jsonString, {
    bool overwriteExisting = true,
    bool replaceAll = false,
  }) async {
    final raw = jsonDecode(jsonString);
    if (raw is! Map<String, dynamic>) {
      throw const FormatException('Backup is not a JSON object');
    }
    return importFromMap(
      raw,
      overwriteExisting: overwriteExisting,
      replaceAll: replaceAll,
    );
  }

  Future<ImportSummary> importFromMap(
    Map<String, dynamic> backup, {
    bool overwriteExisting = true,
    bool replaceAll = false,
  }) async {
    final summary = ImportSummary();
    final v = backup['version'];
    if (v is num && v.toInt() > kBackupVersion) {
      summary.warnings.add(
          'Backup version $v is newer than this app supports; some fields may be ignored.');
    }

    if (replaceAll) {
      await _db.wipeUserData();
      summary.warnings.add('Replaced all local data before import.');
    }

    // ── Foods ──
    final foods = (backup['foodItems'] as List<dynamic>?) ?? const [];
    for (final raw in foods) {
      final f = _foodFromJson(raw as Map<String, dynamic>);
      final existing = await _db.getFoodItemById(f.id);
      if (existing == null) {
        await _db.insertFoodItem(f);
        summary.foodItems++;
      } else if (overwriteExisting) {
        await _db.updateFoodItem(f);
        summary.foodItems++;
      } else {
        summary.skipped++;
      }
    }

    // ── Sessions ──
    final sessions =
        (backup['workoutSessions'] as List<dynamic>?) ?? const [];
    for (final raw in sessions) {
      final s = _sessionFromJson(raw as Map<String, dynamic>);
      // No "exists" lookup for sessions in DatabaseService; insert always
      // upserts via INSERT OR REPLACE.
      await _db.insertSession(s);
      summary.workoutSessions++;
    }

    // ── Exercises ──
    final exercises =
        (backup['exercises'] as List<dynamic>?) ?? const [];
    for (final raw in exercises) {
      final e = _exerciseFromJson(raw as Map<String, dynamic>);
      await _db.insertExercise(e);
      summary.exercises++;
    }

    // ── Meals ──
    final meals = (backup['meals'] as List<dynamic>?) ?? const [];
    for (final raw in meals) {
      final m = _mealFromJson(raw as Map<String, dynamic>);
      await _db.insertMeal(m);
      summary.meals++;
    }

    return summary;
  }

  // ── JSON encoders that match the API DTOs exactly ───────────────────────

  Map<String, dynamic> _foodToJson(FoodItem f) {
    return {
      'id': f.id,
      'clientId': f.id,
      'name': f.name,
      'brand': f.brand,
      'servingSize': f.servingSize,
      'servingUnit': f.servingUnit,
      'createdAt': f.createdAt.toUtc().toIso8601String(),
      'updatedAt': f.createdAt.toUtc().toIso8601String(),
      'isGlobal': false,
      'nutrition': _nutritionToJson(f.nutrition),
    };
  }

  FoodItem _foodFromJson(Map<String, dynamic> j) {
    return FoodItem(
      id: (j['clientId'] as String?) ?? (j['id'] as String),
      name: j['name'] as String? ?? '',
      brand: j['brand'] as String? ?? '',
      servingSize: (j['servingSize'] as num?)?.toDouble() ?? 1,
      servingUnit: j['servingUnit'] as String? ?? 'serving',
      createdAt: DateTime.tryParse(j['createdAt'] as String? ?? '')
              ?.toLocal() ??
          DateTime.now(),
      nutrition: _nutritionFromJson(
          (j['nutrition'] as Map<String, dynamic>?) ?? const {}),
    );
  }

  Map<String, dynamic> _sessionToJson(WorkoutSession s) => {
        'id': s.id,
        'clientId': s.id,
        'name': s.name,
        'date': s.date,
        'createdAt': DateTime.now().toUtc().toIso8601String(),
        'updatedAt': DateTime.now().toUtc().toIso8601String(),
        'exercises': const [],
      };

  WorkoutSession _sessionFromJson(Map<String, dynamic> j) => WorkoutSession(
        id: (j['clientId'] as String?) ?? (j['id'] as String),
        date: j['date'] as String,
        name: j['name'] as String? ?? '',
      );

  Map<String, dynamic> _exerciseToJson(ExerciseEntry e) => {
        'id': e.id,
        'clientId': e.id,
        'workoutSessionId': e.sessionId,
        'date': e.date,
        'workoutType': e.workoutType,
        'name': e.name,
        'bodyParts': e.bodyParts.join(','),
        'sets': e.sets,
        'reps': e.reps,
        'weight': e.weight,
        'setData': e.setData.isEmpty
            ? null
            : jsonEncode(e.setData.map((s) => s.toJson()).toList()),
        'duration': e.duration,
        'distance': e.distance,
        'caloriesBurned': e.caloriesBurned,
        'notes': e.notes,
        'photoPaths': e.photoPaths.isEmpty ? null : jsonEncode(e.photoPaths),
        'isOutdoorRun': e.isOutdoorRun,
        'gpsRoute': e.gpsRoute.isEmpty
            ? null
            : jsonEncode(e.gpsRoute.map((p) => p.toJson()).toList()),
        'formRating': e.formRating,
        'difficultyRating': e.difficultyRating,
        'speedRating': e.speedRating,
        'avgHeartRate': e.avgHeartRate,
        'maxHeartRate': e.maxHeartRate,
        'fromHealthSync': e.fromHealthSync,
        'createdAt': DateTime.now().toUtc().toIso8601String(),
        'updatedAt': DateTime.now().toUtc().toIso8601String(),
      };

  ExerciseEntry _exerciseFromJson(Map<String, dynamic> j) {
    final sd = j['setData'] as String?;
    final pp = j['photoPaths'] as String?;
    final gr = j['gpsRoute'] as String?;
    return ExerciseEntry(
      id: (j['clientId'] as String?) ?? (j['id'] as String),
      sessionId: j['workoutSessionId'] as String? ?? '',
      date: j['date'] as String? ?? '',
      workoutType: j['workoutType'] as String? ?? 'weightlifting',
      name: j['name'] as String? ?? '',
      bodyParts: (j['bodyParts'] as String?)?.isNotEmpty == true
          ? (j['bodyParts'] as String).split(',')
          : const [],
      sets: (j['sets'] as num?)?.toInt(),
      reps: (j['reps'] as num?)?.toInt(),
      weight: (j['weight'] as num?)?.toDouble(),
      setData: sd == null
          ? const []
          : (jsonDecode(sd) as List<dynamic>)
              .map((e) => SetEntry.fromJson(e as Map<String, dynamic>))
              .toList(),
      duration: (j['duration'] as num?)?.toDouble(),
      distance: (j['distance'] as num?)?.toDouble(),
      caloriesBurned: (j['caloriesBurned'] as num?)?.toInt(),
      notes: j['notes'] as String?,
      photoPaths: pp == null
          ? const []
          : List<String>.from(jsonDecode(pp) as List<dynamic>),
      isOutdoorRun: (j['isOutdoorRun'] as bool?) ?? false,
      gpsRoute: gr == null
          ? const []
          : (jsonDecode(gr) as List<dynamic>)
              .map((e) => GpsPoint.fromJson(e as Map<String, dynamic>))
              .toList(),
      formRating: (j['formRating'] as num?)?.toInt(),
      difficultyRating: (j['difficultyRating'] as num?)?.toInt(),
      speedRating: (j['speedRating'] as num?)?.toInt(),
      avgHeartRate: (j['avgHeartRate'] as num?)?.toInt(),
      maxHeartRate: (j['maxHeartRate'] as num?)?.toInt(),
      fromHealthSync: (j['fromHealthSync'] as bool?) ?? false,
    );
  }

  Map<String, dynamic> _mealToJson(MealEntry m) => {
        'id': m.id,
        'clientId': m.id,
        'date': m.date,
        'category': m.category,
        'type': m.type,
        'name': m.name,
        'size': m.size,
        'sizeUnit': m.sizeUnit,
        'calories': m.calories,
        'notes': m.notes,
        'timeEaten': m.timeEaten,
        'foodItemId': m.foodItemId,
        'servingsConsumed': m.servingsConsumed,
        'nutrition': _nutritionToJson(m.nutrition),
        'createdAt': DateTime.now().toUtc().toIso8601String(),
        'updatedAt': DateTime.now().toUtc().toIso8601String(),
      };

  MealEntry _mealFromJson(Map<String, dynamic> j) {
    return MealEntry(
      id: (j['clientId'] as String?) ?? (j['id'] as String),
      date: j['date'] as String? ?? '',
      category: j['category'] as String? ?? 'Other',
      type: j['type'] as String? ?? 'food',
      name: j['name'] as String? ?? '',
      size: j['size'] as String? ?? '',
      sizeUnit: j['sizeUnit'] as String? ?? '',
      calories: (j['calories'] as num?)?.toInt(),
      notes: j['notes'] as String?,
      timeEaten: j['timeEaten'] as String?,
      foodItemId: j['foodItemId'] as String?,
      servingsConsumed: (j['servingsConsumed'] as num?)?.toDouble(),
      nutrition: _nutritionFromJson(
          (j['nutrition'] as Map<String, dynamic>?) ?? const {}),
    );
  }

  Map<String, dynamic> _nutritionToJson(NutritionFacts n) => {
        'calories': n.calories,
        'totalFatG': n.totalFatG,
        'saturatedFatG': n.saturatedFatG,
        'transFatG': n.transFatG,
        'polyFatG': n.polyunsaturatedFatG,
        'monoFatG': n.monounsaturatedFatG,
        'cholesterolMg': n.cholesterolMg,
        'sodiumMg': n.sodiumMg,
        'totalCarbsG': n.totalCarbsG,
        'fiberG': n.dietaryFiberG,
        'totalSugarsG': n.totalSugarsG,
        'addedSugarsG': n.addedSugarsG,
        'proteinG': n.proteinG,
        'vitDPct': n.vitaminDPct,
        'vitCPct': n.vitaminCPct,
        'vitB6Pct': n.vitaminB6Pct,
        'vitAPct': n.vitaminAPct,
        'vitB12Pct': n.vitaminB12Pct,
        'vitEPct': n.vitaminEPct,
        'vitKPct': n.vitaminKPct,
        'calciumMg': n.calciumMg,
        'ironMg': n.ironMg,
        'potassiumMg': n.potassiumMg,
        'magnesiumMg': n.magnesiumMg,
        'zincMg': n.zincMg,
        'phosphorusMg': n.phosphorusMg,
        'glutenFree': n.glutenFree,
        'dairyFree': n.dairyFree,
        'vegan': n.vegan,
        'vegetarian': n.vegetarian,
        'organic': n.organic,
        'customTags': n.customTags.join('|'),
      };

  NutritionFacts _nutritionFromJson(Map<String, dynamic> j) {
    return NutritionFacts(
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
      vitaminDPct: (j['vitDPct'] as num?)?.toDouble(),
      vitaminCPct: (j['vitCPct'] as num?)?.toDouble(),
      vitaminB6Pct: (j['vitB6Pct'] as num?)?.toDouble(),
      vitaminAPct: (j['vitAPct'] as num?)?.toDouble(),
      vitaminB12Pct: (j['vitB12Pct'] as num?)?.toDouble(),
      vitaminEPct: (j['vitEPct'] as num?)?.toDouble(),
      vitaminKPct: (j['vitKPct'] as num?)?.toDouble(),
      calciumMg: (j['calciumMg'] as num?)?.toDouble(),
      ironMg: (j['ironMg'] as num?)?.toDouble(),
      potassiumMg: (j['potassiumMg'] as num?)?.toDouble(),
      magnesiumMg: (j['magnesiumMg'] as num?)?.toDouble(),
      zincMg: (j['zincMg'] as num?)?.toDouble(),
      phosphorusMg: (j['phosphorusMg'] as num?)?.toDouble(),
      glutenFree: (j['glutenFree'] as bool?) ?? false,
      dairyFree: (j['dairyFree'] as bool?) ?? false,
      vegan: (j['vegan'] as bool?) ?? false,
      vegetarian: (j['vegetarian'] as bool?) ?? false,
      organic: (j['organic'] as bool?) ?? false,
      customTags: NutritionFacts.customTagsFromWire(j['customTags']),
    );
  }
}

class ImportSummary {
  int foodItems = 0;
  int workoutSessions = 0;
  int exercises = 0;
  int meals = 0;
  int skipped = 0;
  final List<String> warnings = [];

  @override
  String toString() =>
      'foods=$foodItems sessions=$workoutSessions exercises=$exercises '
      'meals=$meals skipped=$skipped';
}

/// Server's response to `POST /api/tlife/backup/import`. Mirrors the
/// backend `ImportResult` DTO.
class UploadSummary {
  UploadSummary({
    required this.foodItemsImported,
    required this.workoutSessionsImported,
    required this.exercisesImported,
    required this.mealsImported,
    required this.skipped,
    required this.warnings,
  });

  final int foodItemsImported;
  final int workoutSessionsImported;
  final int exercisesImported;
  final int mealsImported;
  final int skipped;
  final List<String> warnings;

  int get totalImported =>
      foodItemsImported +
      workoutSessionsImported +
      exercisesImported +
      mealsImported;

  factory UploadSummary.fromJson(Map<String, dynamic> j) => UploadSummary(
        foodItemsImported: (j['foodItemsImported'] as num?)?.toInt() ?? 0,
        workoutSessionsImported:
            (j['workoutSessionsImported'] as num?)?.toInt() ?? 0,
        exercisesImported: (j['exercisesImported'] as num?)?.toInt() ?? 0,
        mealsImported: (j['mealsImported'] as num?)?.toInt() ?? 0,
        skipped: (j['skipped'] as num?)?.toInt() ?? 0,
        warnings: ((j['warnings'] as List<dynamic>?) ?? const [])
            .map((e) => e.toString())
            .toList(),
      );
}
