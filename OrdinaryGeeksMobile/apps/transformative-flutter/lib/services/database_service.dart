import 'dart:io';
import 'package:path/path.dart';
import 'package:path_provider/path_provider.dart';
import 'package:sqflite_common_ffi/sqflite_ffi.dart';
import '../models/exercise_entry.dart';
import '../models/food_item.dart';
import '../models/meal_entry.dart';
import '../models/nutrition_facts.dart';
import '../models/workout_session.dart';
import '../models/unit_settings.dart';

class DatabaseService {
  static Database? _database;

  Future<Database> get database async {
    _database ??= await _init();
    return _database!;
  }

  Future<Database> _init() async {
    final dir = await getApplicationDocumentsDirectory();
    final dbPath = join(dir.path, 'transformativelife.db');
    // v8: food provenance tracking (global/cloud/local) to avoid
    // re-uploading the downloaded global library as personal foods.
    const version = 8;
    final opts = OpenDatabaseOptions(
      version: version,
      onCreate: _onCreate,
      onUpgrade: _onUpgrade,
    );
    if (Platform.isWindows || Platform.isLinux || Platform.isMacOS) {
      return databaseFactoryFfi.openDatabase(dbPath, options: opts);
    }
    return openDatabase(dbPath,
        version: version, onCreate: _onCreate, onUpgrade: _onUpgrade);
  }

  static const String _nutritionCols = '''
    calories REAL,
    total_fat_g REAL, saturated_fat_g REAL, trans_fat_g REAL,
    poly_fat_g REAL, mono_fat_g REAL,
    cholesterol_mg REAL, sodium_mg REAL,
    total_carbs_g REAL, fiber_g REAL, total_sugars_g REAL, added_sugars_g REAL,
    protein_g REAL,
    vit_d_pct REAL, vit_c_pct REAL, vit_b6_pct REAL, vit_a_pct REAL,
    vit_b12_pct REAL, vit_e_pct REAL, vit_k_pct REAL,
    calcium_mg REAL, iron_mg REAL, potassium_mg REAL,
    magnesium_mg REAL, zinc_mg REAL, phosphorus_mg REAL,
    gluten_free INTEGER NOT NULL DEFAULT 0,
    dairy_free INTEGER NOT NULL DEFAULT 0,
    vegan INTEGER NOT NULL DEFAULT 0,
    vegetarian INTEGER NOT NULL DEFAULT 0,
    organic INTEGER NOT NULL DEFAULT 0,
    custom_tags TEXT NOT NULL DEFAULT \'\'
  ''';

  Future<void> _onCreate(Database db, int version) async {
    await db.execute('''
      CREATE TABLE workout_sessions (
        id TEXT PRIMARY KEY,
        date TEXT NOT NULL,
        name TEXT NOT NULL
      )
    ''');
    await db.execute('''
      CREATE TABLE exercises (
        id TEXT PRIMARY KEY,
        session_id TEXT NOT NULL DEFAULT '',
        date TEXT NOT NULL,
        workout_type TEXT NOT NULL,
        name TEXT NOT NULL,
        body_parts TEXT,
        sets INTEGER,
        reps INTEGER,
        weight REAL,
        set_data TEXT,
        duration REAL,
        distance REAL,
        calories_burned INTEGER,
        notes TEXT,
        photo_paths TEXT,
        is_outdoor_run INTEGER NOT NULL DEFAULT 0,
        gps_route TEXT,
        form_rating INTEGER,
        difficulty_rating INTEGER,
        speed_rating INTEGER,
        avg_heart_rate INTEGER,
        max_heart_rate INTEGER,
        from_health_sync INTEGER NOT NULL DEFAULT 0
      )
    ''');

    // Body parts associated with each exercise name (autofill memory)
    await db.execute('''
      CREATE TABLE exercise_body_parts (
        name TEXT PRIMARY KEY,
        body_parts TEXT NOT NULL DEFAULT '',
        last_updated TEXT NOT NULL
      )
    ''');

    // Track last successful health sync per data type
    await db.execute('''
      CREATE TABLE health_sync_log (
        data_type TEXT PRIMARY KEY,
        last_sync TEXT NOT NULL
      )
    ''');

    await db.execute(
        'CREATE INDEX idx_exercises_name ON exercises(name)');
    await db.execute(
        'CREATE INDEX idx_exercises_date ON exercises(date)');

    await db.execute('''
      CREATE TABLE food_items (
        id TEXT PRIMARY KEY,
        name TEXT NOT NULL,
        brand TEXT NOT NULL DEFAULT \'\',
        serving_size REAL NOT NULL DEFAULT 1,
        serving_unit TEXT NOT NULL DEFAULT \'serving\',
        created_at TEXT NOT NULL,
        origin TEXT NOT NULL DEFAULT \'local\',
        $_nutritionCols
      )
    ''');

    await db.execute('''
      CREATE TABLE meals (
        id TEXT PRIMARY KEY,
        date TEXT NOT NULL,
        category TEXT NOT NULL DEFAULT \'Other\',
        type TEXT NOT NULL,
        name TEXT NOT NULL,
        size TEXT NOT NULL,
        size_unit TEXT NOT NULL DEFAULT \'\',
        calories INTEGER,
        notes TEXT,
        time_eaten TEXT,
        food_item_id TEXT,
        servings_consumed REAL,
        nutr_calories REAL,
        nutr_total_fat_g REAL, nutr_saturated_fat_g REAL, nutr_trans_fat_g REAL,
        nutr_poly_fat_g REAL, nutr_mono_fat_g REAL,
        nutr_cholesterol_mg REAL, nutr_sodium_mg REAL,
        nutr_total_carbs_g REAL, nutr_fiber_g REAL,
        nutr_total_sugars_g REAL, nutr_added_sugars_g REAL,
        nutr_protein_g REAL,
        nutr_vit_d_pct REAL, nutr_vit_c_pct REAL, nutr_vit_b6_pct REAL,
        nutr_vit_a_pct REAL, nutr_vit_b12_pct REAL,
        nutr_vit_e_pct REAL, nutr_vit_k_pct REAL,
        nutr_calcium_mg REAL, nutr_iron_mg REAL, nutr_potassium_mg REAL,
        nutr_magnesium_mg REAL, nutr_zinc_mg REAL, nutr_phosphorus_mg REAL,
        nutr_gluten_free INTEGER NOT NULL DEFAULT 0,
        nutr_dairy_free INTEGER NOT NULL DEFAULT 0,
        nutr_vegan INTEGER NOT NULL DEFAULT 0,
        nutr_vegetarian INTEGER NOT NULL DEFAULT 0,
        nutr_organic INTEGER NOT NULL DEFAULT 0,
        nutr_custom_tags TEXT NOT NULL DEFAULT \'\'
      )
    ''');

    await db.execute('''
      CREATE TABLE unit_settings (
        id INTEGER PRIMARY KEY DEFAULT 1,
        weight_unit TEXT NOT NULL DEFAULT \'lbs\',
        distance_unit TEXT NOT NULL DEFAULT \'mi\',
        drink_unit TEXT NOT NULL DEFAULT \'fl oz\',
        food_unit TEXT NOT NULL DEFAULT \'oz\',
        custom_weight TEXT NOT NULL DEFAULT \'\',
        custom_distance TEXT NOT NULL DEFAULT \'\',
        custom_drink TEXT NOT NULL DEFAULT \'\',
        custom_food TEXT NOT NULL DEFAULT \'\'
      )
    ''');
    await db.insert('unit_settings', {'id': 1});
  }

  Future<void> _onUpgrade(Database db, int oldVersion, int newVersion) async {
    // Previous migrations (v1-v5) preserved for existing users
    if (oldVersion < 2) {
      try { await db.execute("CREATE TABLE IF NOT EXISTS workout_sessions (id TEXT PRIMARY KEY, date TEXT NOT NULL, name TEXT NOT NULL)"); } catch (_) {}
      try { await db.execute("ALTER TABLE exercises ADD COLUMN session_id TEXT NOT NULL DEFAULT ''"); } catch (_) {}
      try { await db.execute("ALTER TABLE meals ADD COLUMN category TEXT NOT NULL DEFAULT 'Other'"); } catch (_) {}
    }
    if (oldVersion < 3) {
      try { await db.execute("ALTER TABLE meals ADD COLUMN size_unit TEXT NOT NULL DEFAULT ''"); } catch (_) {}
      try { await db.execute("ALTER TABLE meals ADD COLUMN time_eaten TEXT"); } catch (_) {}
      try { await db.execute("ALTER TABLE exercises ADD COLUMN calories_burned INTEGER"); } catch (_) {}
      try {
        await db.execute('''CREATE TABLE IF NOT EXISTS unit_settings (
          id INTEGER PRIMARY KEY DEFAULT 1, weight_unit TEXT NOT NULL DEFAULT 'lbs',
          distance_unit TEXT NOT NULL DEFAULT 'mi', drink_unit TEXT NOT NULL DEFAULT 'fl oz',
          food_unit TEXT NOT NULL DEFAULT 'oz', custom_weight TEXT NOT NULL DEFAULT '',
          custom_distance TEXT NOT NULL DEFAULT '', custom_drink TEXT NOT NULL DEFAULT '',
          custom_food TEXT NOT NULL DEFAULT '')''');
        final rows = await db.query('unit_settings');
        if (rows.isEmpty) await db.insert('unit_settings', {'id': 1});
      } catch (_) {}
    }
    if (oldVersion < 5) {
      try {
        await db.execute('''
          CREATE TABLE IF NOT EXISTS food_items (
            id TEXT PRIMARY KEY, name TEXT NOT NULL, brand TEXT NOT NULL DEFAULT '',
            serving_size REAL NOT NULL DEFAULT 1, serving_unit TEXT NOT NULL DEFAULT 'serving',
            created_at TEXT NOT NULL,
            calories REAL, total_fat_g REAL, saturated_fat_g REAL, trans_fat_g REAL,
            poly_fat_g REAL, mono_fat_g REAL, cholesterol_mg REAL, sodium_mg REAL,
            total_carbs_g REAL, fiber_g REAL, total_sugars_g REAL, added_sugars_g REAL,
            protein_g REAL, vit_d_pct REAL, vit_c_pct REAL, vit_b6_pct REAL,
            vit_a_pct REAL, vit_b12_pct REAL, vit_e_pct REAL, vit_k_pct REAL,
            calcium_mg REAL, iron_mg REAL, potassium_mg REAL,
            magnesium_mg REAL, zinc_mg REAL, phosphorus_mg REAL,
            gluten_free INTEGER NOT NULL DEFAULT 0, dairy_free INTEGER NOT NULL DEFAULT 0,
            vegan INTEGER NOT NULL DEFAULT 0, vegetarian INTEGER NOT NULL DEFAULT 0,
            organic INTEGER NOT NULL DEFAULT 0, custom_tags TEXT NOT NULL DEFAULT '')
        ''');
      } catch (_) {}
      final nutritionMealCols = [
        'food_item_id TEXT', 'servings_consumed REAL',
        'nutr_calories REAL', 'nutr_total_fat_g REAL', 'nutr_saturated_fat_g REAL',
        'nutr_trans_fat_g REAL', 'nutr_poly_fat_g REAL', 'nutr_mono_fat_g REAL',
        'nutr_cholesterol_mg REAL', 'nutr_sodium_mg REAL', 'nutr_total_carbs_g REAL',
        'nutr_fiber_g REAL', 'nutr_total_sugars_g REAL', 'nutr_added_sugars_g REAL',
        'nutr_protein_g REAL', 'nutr_vit_d_pct REAL', 'nutr_vit_c_pct REAL',
        'nutr_vit_b6_pct REAL', 'nutr_vit_a_pct REAL', 'nutr_vit_b12_pct REAL',
        'nutr_vit_e_pct REAL', 'nutr_vit_k_pct REAL', 'nutr_calcium_mg REAL',
        'nutr_iron_mg REAL', 'nutr_potassium_mg REAL', 'nutr_magnesium_mg REAL',
        'nutr_zinc_mg REAL', 'nutr_phosphorus_mg REAL',
        "nutr_gluten_free INTEGER NOT NULL DEFAULT 0",
        "nutr_dairy_free INTEGER NOT NULL DEFAULT 0",
        "nutr_vegan INTEGER NOT NULL DEFAULT 0",
        "nutr_vegetarian INTEGER NOT NULL DEFAULT 0",
        "nutr_organic INTEGER NOT NULL DEFAULT 0",
        "nutr_custom_tags TEXT NOT NULL DEFAULT ''",
      ];
      for (final col in nutritionMealCols) {
        try { await db.execute('ALTER TABLE meals ADD COLUMN $col'); } catch (_) {}
      }
    }
    // v6: add per-set data, photos, and outdoor run columns to exercises
    if (oldVersion < 6) {
      for (final col in [
        'set_data TEXT',
        'photo_paths TEXT',
        'is_outdoor_run INTEGER NOT NULL DEFAULT 0',
        'gps_route TEXT',
      ]) {
        try { await db.execute('ALTER TABLE exercises ADD COLUMN $col'); } catch (_) {}
      }
    }
    // v7: ratings, heart rate, health sync, body-part memory
    if (oldVersion < 7) {
      for (final col in [
        'form_rating INTEGER',
        'difficulty_rating INTEGER',
        'speed_rating INTEGER',
        'avg_heart_rate INTEGER',
        'max_heart_rate INTEGER',
        'from_health_sync INTEGER NOT NULL DEFAULT 0',
      ]) {
        try { await db.execute('ALTER TABLE exercises ADD COLUMN $col'); } catch (_) {}
      }
      try {
        await db.execute('''
          CREATE TABLE IF NOT EXISTS exercise_body_parts (
            name TEXT PRIMARY KEY,
            body_parts TEXT NOT NULL DEFAULT '',
            last_updated TEXT NOT NULL
          )
        ''');
      } catch (_) {}
      try {
        await db.execute('''
          CREATE TABLE IF NOT EXISTS health_sync_log (
            data_type TEXT PRIMARY KEY,
            last_sync TEXT NOT NULL
          )
        ''');
      } catch (_) {}
      try {
        await db.execute(
            'CREATE INDEX IF NOT EXISTS idx_exercises_name ON exercises(name)');
      } catch (_) {}
      try {
        await db.execute(
            'CREATE INDEX IF NOT EXISTS idx_exercises_date ON exercises(date)');
      } catch (_) {}
      // Backfill: extract any existing exercise body_parts into the lookup table
      try {
        final rows = await db.rawQuery(
            "SELECT DISTINCT name, body_parts FROM exercises WHERE body_parts IS NOT NULL AND body_parts != ''");
        final now = DateTime.now().toIso8601String();
        for (final r in rows) {
          await db.insert(
              'exercise_body_parts',
              {
                'name': r['name'],
                'body_parts': r['body_parts'],
                'last_updated': now,
              },
              conflictAlgorithm: ConflictAlgorithm.replace);
        }
      } catch (_) {}
    }
    // v8: food provenance. Existing rows default to 'cloud' because before
    // this column existed we couldn't tell global vs personal — defaulting
    // to 'cloud' keeps them out of the default upload selection so the
    // sync button doesn't re-push the entire downloaded global library.
    if (oldVersion < 8) {
      try {
        await db.execute(
            "ALTER TABLE food_items ADD COLUMN origin TEXT NOT NULL DEFAULT 'cloud'");
      } catch (_) {}
    }
  }

  // ── Food Items ─────────────────────────────────────────────────────────────

  Future<void> insertFoodItem(FoodItem f) async {
    final db = await database;
    await db.insert('food_items', f.toMap(),
        conflictAlgorithm: ConflictAlgorithm.replace);
  }

  Future<List<FoodItem>> getAllFoodItems() async {
    final db = await database;
    final rows = await db.query('food_items', orderBy: 'name ASC');
    return rows.map(FoodItem.fromMap).toList();
  }

  Future<FoodItem?> getFoodItemById(String id) async {
    final db = await database;
    final rows =
        await db.query('food_items', where: 'id = ?', whereArgs: [id]);
    return rows.isEmpty ? null : FoodItem.fromMap(rows.first);
  }

  Future<List<FoodItem>> searchFoodItems(String query) async {
    final db = await database;
    final q = '%${query.toLowerCase()}%';
    final rows = await db.rawQuery(
        'SELECT * FROM food_items WHERE LOWER(name) LIKE ? OR LOWER(brand) LIKE ? ORDER BY name ASC',
        [q, q]);
    return rows.map(FoodItem.fromMap).toList();
  }

  Future<void> updateFoodItem(FoodItem f) async {
    final db = await database;
    await db.update('food_items', f.toMap(),
        where: 'id = ?', whereArgs: [f.id]);
  }

  Future<void> deleteFoodItem(String id) async {
    final db = await database;
    await db.delete('food_items', where: 'id = ?', whereArgs: [id]);
  }

  /// Returns just the foods whose [FoodItem.origin] is in [origins]. Used by
  /// the upload sheet to filter what gets pushed to the server.
  Future<List<FoodItem>> getFoodItemsByOrigin(Set<FoodOrigin> origins) async {
    if (origins.isEmpty) return const [];
    final db = await database;
    final marks = List.filled(origins.length, '?').join(',');
    final args = origins.map(foodOriginToString).toList();
    final rows = await db.rawQuery(
        'SELECT * FROM food_items WHERE origin IN ($marks) ORDER BY name ASC',
        args);
    return rows.map(FoodItem.fromMap).toList();
  }

  /// Counts per [FoodOrigin]. Missing keys mean zero.
  Future<Map<FoodOrigin, int>> countFoodItemsByOrigin() async {
    final db = await database;
    final rows = await db.rawQuery(
        'SELECT origin, COUNT(*) AS n FROM food_items GROUP BY origin');
    final out = <FoodOrigin, int>{
      FoodOrigin.local: 0,
      FoodOrigin.cloud: 0,
      FoodOrigin.global: 0,
    };
    for (final r in rows) {
      final o = foodOriginFromString(r['origin'] as String?);
      out[o] = (r['n'] as num).toInt();
    }
    return out;
  }

  /// Stamps [origin] on every food whose id appears in [ids]. Used both by
  /// downloads (to mark globals as 'global' and cloud-personals as 'cloud')
  /// and by the on-demand re-categorize action.
  Future<int> setFoodItemsOrigin(
      Iterable<String> ids, FoodOrigin origin) async {
    final list = ids.toList(growable: false);
    if (list.isEmpty) return 0;
    final db = await database;
    final originStr = foodOriginToString(origin);
    int updated = 0;
    // Chunk to keep the parameter count under SQLite's default 999 limit.
    const chunkSize = 500;
    for (var i = 0; i < list.length; i += chunkSize) {
      final end = i + chunkSize > list.length ? list.length : i + chunkSize;
      final chunk = list.sublist(i, end);
      final marks = List.filled(chunk.length, '?').join(',');
      updated += await db.rawUpdate(
          'UPDATE food_items SET origin = ? WHERE id IN ($marks)',
          [originStr, ...chunk]);
    }
    return updated;
  }

  // ── Unit Settings ──────────────────────────────────────────────────────────

  Future<UnitSettings> getUnitSettings() async {
    final db = await database;
    final rows =
        await db.query('unit_settings', where: 'id = ?', whereArgs: [1]);
    if (rows.isEmpty) return const UnitSettings();
    return UnitSettings.fromMap(rows.first);
  }

  Future<void> saveUnitSettings(UnitSettings s) async {
    final db = await database;
    final map = s.toMap();
    map['id'] = 1;
    await db.insert('unit_settings', map,
        conflictAlgorithm: ConflictAlgorithm.replace);
  }

  // ── Workout Sessions ───────────────────────────────────────────────────────

  Future<void> insertSession(WorkoutSession s) async {
    final db = await database;
    await db.insert('workout_sessions', s.toMap(),
        conflictAlgorithm: ConflictAlgorithm.replace);
  }

  Future<List<WorkoutSession>> getSessionsForDate(String date) async {
    final db = await database;
    final rows = await db
        .query('workout_sessions', where: 'date = ?', whereArgs: [date]);
    return rows.map(WorkoutSession.fromMap).toList();
  }

  Future<void> updateSession(WorkoutSession s) async {
    final db = await database;
    await db.update('workout_sessions', s.toMap(),
        where: 'id = ?', whereArgs: [s.id]);
  }

  Future<void> deleteSession(String id) async {
    final db = await database;
    await db.delete('exercises', where: 'session_id = ?', whereArgs: [id]);
    await db.delete('workout_sessions', where: 'id = ?', whereArgs: [id]);
  }

  // ── Exercises ──────────────────────────────────────────────────────────────

  Future<void> insertExercise(ExerciseEntry e) async {
    final db = await database;
    await db.insert('exercises', e.toMap(),
        conflictAlgorithm: ConflictAlgorithm.replace);
  }

  Future<List<ExerciseEntry>> getExercisesForDate(String date) async {
    final db = await database;
    final rows =
        await db.query('exercises', where: 'date = ?', whereArgs: [date]);
    return rows.map(ExerciseEntry.fromMap).toList();
  }

  Future<List<ExerciseEntry>> getExercisesForDateRange(
      String from, String to) async {
    final db = await database;
    final rows = await db.query('exercises',
        where: 'date >= ? AND date <= ?', whereArgs: [from, to]);
    return rows.map(ExerciseEntry.fromMap).toList();
  }

  Future<void> updateExercise(ExerciseEntry e) async {
    final db = await database;
    await db.update('exercises', e.toMap(),
        where: 'id = ?', whereArgs: [e.id]);
  }

  Future<void> deleteExercise(String id) async {
    final db = await database;
    await db.delete('exercises', where: 'id = ?', whereArgs: [id]);
  }

  Future<List<String>> getDistinctExerciseNames() async {
    final db = await database;
    final rows = await db.rawQuery(
        'SELECT DISTINCT name FROM exercises WHERE workout_type = ? AND name != ? ORDER BY name',
        ['weightlifting', '__session_photo__']);
    return rows.map((r) => r['name'] as String).toList();
  }

  /// Returns the most recent occurrence of an exercise by name (excluding [excludeId]).
  Future<ExerciseEntry?> getLastExerciseByName(String name,
      {String? excludeId}) async {
    final db = await database;
    final whereClauses = ['LOWER(name) = ?', 'name != ?'];
    final args = <Object?>[name.toLowerCase().trim(), '__session_photo__'];
    if (excludeId != null) {
      whereClauses.add('id != ?');
      args.add(excludeId);
    }
    final rows = await db.query(
      'exercises',
      where: whereClauses.join(' AND '),
      whereArgs: args,
      orderBy: 'date DESC, id DESC',
      limit: 1,
    );
    return rows.isEmpty ? null : ExerciseEntry.fromMap(rows.first);
  }

  /// Returns all occurrences of an exercise by name, newest first.
  Future<List<ExerciseEntry>> getExerciseHistoryByName(String name,
      {int limit = 20}) async {
    final db = await database;
    final rows = await db.query(
      'exercises',
      where: 'LOWER(name) = ? AND name != ?',
      whereArgs: [name.toLowerCase().trim(), '__session_photo__'],
      orderBy: 'date DESC, id DESC',
      limit: limit,
    );
    return rows.map(ExerciseEntry.fromMap).toList();
  }

  /// All workout sessions across all dates, newest first.
  Future<List<WorkoutSession>> getAllSessions({int? limit}) async {
    final db = await database;
    final rows = await db.query(
      'workout_sessions',
      orderBy: 'date DESC, id DESC',
      limit: limit,
    );
    return rows.map(WorkoutSession.fromMap).toList();
  }

  /// All exercises that belong to a given workout session.
  Future<List<ExerciseEntry>> getExercisesBySessionId(String sessionId) async {
    final db = await database;
    final rows = await db.query(
      'exercises',
      where: 'session_id = ?',
      whereArgs: [sessionId],
    );
    return rows.map(ExerciseEntry.fromMap).toList();
  }

  // ── Body part memory ──────────────────────────────────────────────────────

  /// Saves the body parts the user picked for a given exercise name.
  Future<void> rememberBodyPartsForExercise(
      String name, List<String> bodyParts) async {
    if (name.trim().isEmpty || bodyParts.isEmpty) return;
    final db = await database;
    await db.insert(
      'exercise_body_parts',
      {
        'name': name.toLowerCase().trim(),
        'body_parts': bodyParts.join(','),
        'last_updated': DateTime.now().toIso8601String(),
      },
      conflictAlgorithm: ConflictAlgorithm.replace,
    );
  }

  /// Returns saved body parts for an exercise name, or null if no memory exists.
  Future<List<String>?> getBodyPartsForExercise(String name) async {
    if (name.trim().isEmpty) return null;
    final db = await database;
    final rows = await db.query(
      'exercise_body_parts',
      where: 'name = ?',
      whereArgs: [name.toLowerCase().trim()],
      limit: 1,
    );
    if (rows.isEmpty) return null;
    final raw = rows.first['body_parts'] as String? ?? '';
    if (raw.isEmpty) return null;
    return raw.split(',');
  }

  // ── Health sync log ───────────────────────────────────────────────────────

  Future<DateTime?> getLastHealthSync(String dataType) async {
    final db = await database;
    final rows = await db.query('health_sync_log',
        where: 'data_type = ?', whereArgs: [dataType], limit: 1);
    if (rows.isEmpty) return null;
    return DateTime.tryParse(rows.first['last_sync'] as String);
  }

  Future<void> setLastHealthSync(String dataType, DateTime when) async {
    final db = await database;
    await db.insert(
      'health_sync_log',
      {'data_type': dataType, 'last_sync': when.toIso8601String()},
      conflictAlgorithm: ConflictAlgorithm.replace,
    );
  }

  /// Returns the set of dates (yyyy-MM-dd) that have any logged data.
  /// Used by the calendar view to highlight active days.
  Future<Set<String>> getActiveDatesInRange(String from, String to) async {
    final db = await database;
    final dates = <String>{};
    final exRows = await db.rawQuery(
        'SELECT DISTINCT date FROM exercises WHERE date >= ? AND date <= ?',
        [from, to]);
    for (final r in exRows) {
      dates.add(r['date'] as String);
    }
    final mealRows = await db.rawQuery(
        'SELECT DISTINCT date FROM meals WHERE date >= ? AND date <= ?',
        [from, to]);
    for (final r in mealRows) {
      dates.add(r['date'] as String);
    }
    return dates;
  }

  // ── Wipe (used by Replace All on backup restore) ──────────────────────────

  /// Deletes every user-owned row across all tables. Identity / settings
  /// tables (exercise_body_parts, health_sync_log) are left in place since
  /// they're metadata, not records the user explicitly created.
  Future<void> wipeUserData() async {
    final db = await database;
    await db.transaction((txn) async {
      await txn.delete('food_items');
      await txn.delete('workout_sessions');
      await txn.delete('exercises');
      await txn.delete('meals');
    });
  }

  // ── Meals ──────────────────────────────────────────────────────────────────

  Future<void> insertMeal(MealEntry m) async {
    final db = await database;
    await db.insert('meals', m.toMap(),
        conflictAlgorithm: ConflictAlgorithm.replace);
  }

  Future<List<MealEntry>> getMealsForDate(String date) async {
    final db = await database;
    final rows =
        await db.query('meals', where: 'date = ?', whereArgs: [date]);
    return rows.map(MealEntry.fromMap).toList();
  }

  Future<List<MealEntry>> getMealsForDateRange(String from, String to) async {
    final db = await database;
    final rows = await db.query('meals',
        where: 'date >= ? AND date <= ?', whereArgs: [from, to]);
    return rows.map(MealEntry.fromMap).toList();
  }

  Future<void> updateMeal(MealEntry m) async {
    final db = await database;
    await db.update('meals', m.toMap(), where: 'id = ?', whereArgs: [m.id]);
  }

  Future<void> deleteMeal(String id) async {
    final db = await database;
    await db.delete('meals', where: 'id = ?', whereArgs: [id]);
  }

  Future<List<String>> getDistinctMealNames() async {
    final db = await database;
    final rows =
        await db.rawQuery('SELECT DISTINCT name FROM meals ORDER BY name');
    return rows.map((r) => r['name'] as String).toList();
  }
}
