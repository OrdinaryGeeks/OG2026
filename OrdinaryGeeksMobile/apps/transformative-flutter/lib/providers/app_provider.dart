import 'package:flutter/foundation.dart';
import '../models/exercise_entry.dart';
import '../models/food_item.dart';
import '../models/meal_entry.dart';
import '../models/nutrition_facts.dart';
import '../models/workout_session.dart';
import '../models/unit_settings.dart';
import '../services/database_service.dart';

class AppProvider extends ChangeNotifier {
  final _db = DatabaseService();

  DateTime _selectedDate = DateTime.now();
  List<WorkoutSession> _sessions = [];
  List<ExerciseEntry> _exercises = [];
  List<MealEntry> _meals = [];
  List<FoodItem> _foodLibrary = [];
  UnitSettings _unitSettings = const UnitSettings();
  List<String> _mealNameSuggestions = [];
  List<String> _exerciseNameSuggestions = [];
  bool isLoading = false;

  DateTime get selectedDate => _selectedDate;
  List<WorkoutSession> get sessions => List.unmodifiable(_sessions);
  List<ExerciseEntry> get exercises => List.unmodifiable(_exercises);
  List<MealEntry> get meals => List.unmodifiable(_meals);
  List<FoodItem> get foodLibrary => List.unmodifiable(_foodLibrary);
  UnitSettings get unitSettings => _unitSettings;
  List<String> get mealNameSuggestions =>
      List.unmodifiable(_mealNameSuggestions);
  List<String> get exerciseNameSuggestions =>
      List.unmodifiable(_exerciseNameSuggestions);

  // ── Daily calorie helpers ──────────────────────────────────────────────────

  int get totalCaloriesEaten => _meals
      .where((m) => m.calories != null)
      .fold<int>(0, (s, m) => s + m.calories!);

  int get totalCaloriesBurned => _exercises
      .where((e) => e.caloriesBurned != null)
      .fold<int>(0, (s, e) => s + e.caloriesBurned!);

  int get netCalories => totalCaloriesEaten - totalCaloriesBurned;

  /// Aggregate all consumed nutrition for the day
  NutritionFacts get dailyNutrition {
    NutritionFacts total = const NutritionFacts();
    for (final m in _meals) {
      total = total + m.nutrition;
    }
    return total;
  }

  Future<void> initialize() async {
    _unitSettings = await _db.getUnitSettings();
    await _load(_selectedDate);
    _mealNameSuggestions = await _db.getDistinctMealNames();
    _exerciseNameSuggestions = await _db.getDistinctExerciseNames();
    _foodLibrary = await _db.getAllFoodItems();
  }

  Future<void> setSelectedDate(DateTime date) async {
    _selectedDate = date;
    await _load(date);
  }

  /// Full refresh from local DB — used after cloud sync brings new data in.
  /// Reloads day-scoped data plus the food library and meal-name suggestions
  /// so the meal-picker autocomplete and library sheet see the new rows
  /// without needing an app restart.
  Future<void> reload() async {
    await _load(_selectedDate);
    _foodLibrary = await _db.getAllFoodItems();
    _mealNameSuggestions = await _db.getDistinctMealNames();
    notifyListeners();
  }

  Future<void> _load(DateTime date) async {
    isLoading = true;
    notifyListeners();
    final d = fmtDate(date);
    _sessions = await _db.getSessionsForDate(d);
    _exercises = await _db.getExercisesForDate(d);
    _meals = await _db.getMealsForDate(d);
    isLoading = false;
    notifyListeners();
  }

  // ── Unit Settings ──────────────────────────────────────────────────────────

  Future<void> saveUnitSettings(UnitSettings s) async {
    _unitSettings = s;
    await _db.saveUnitSettings(s);
    notifyListeners();
  }

  // ── Food Library ───────────────────────────────────────────────────────────

  Future<void> addFoodItem(FoodItem f) async {
    await _db.insertFoodItem(f);
    _foodLibrary = await _db.getAllFoodItems();
    _mealNameSuggestions = await _db.getDistinctMealNames();
    notifyListeners();
  }

  Future<void> updateFoodItem(FoodItem f) async {
    await _db.updateFoodItem(f);
    _foodLibrary = await _db.getAllFoodItems();
    notifyListeners();
  }

  Future<void> deleteFoodItem(String id) async {
    await _db.deleteFoodItem(id);
    _foodLibrary = await _db.getAllFoodItems();
    notifyListeners();
  }

  Future<List<FoodItem>> searchFoodItems(String q) =>
      _db.searchFoodItems(q);

  FoodItem? getFoodItemByName(String name) {
    try {
      return _foodLibrary.firstWhere(
          (f) => f.name.toLowerCase() == name.toLowerCase());
    } catch (_) {
      return null;
    }
  }

  // ── Period Stats (generic) ─────────────────────────────────────────────────

  Future<List<DayStats>> getStatsForRange(DateTime from, DateTime to) async {
    // Single DB query for the entire range — much faster than day-by-day loops
    final fromStr = fmtDate(from);
    final toStr = fmtDate(to);
    final allMeals = await _db.getMealsForDateRange(fromStr, toStr);
    final allExercises = await _db.getExercisesForDateRange(fromStr, toStr);

    // Group by date string
    final mealsByDate = <String, List<MealEntry>>{};
    for (final m in allMeals) {
      mealsByDate.putIfAbsent(m.date, () => []).add(m);
    }
    final exercisesByDate = <String, List<ExerciseEntry>>{};
    for (final e in allExercises) {
      exercisesByDate.putIfAbsent(e.date, () => []).add(e);
    }

    // Build a DayStats for every calendar day in range
    final stats = <DayStats>[];
    var current = DateTime(from.year, from.month, from.day);
    final end = DateTime(to.year, to.month, to.day);
    while (!current.isAfter(end)) {
      final d = fmtDate(current);
      final meals = mealsByDate[d] ?? [];
      final exercises = exercisesByDate[d] ?? [];

      final caloriesIn = meals
          .where((m) => m.calories != null)
          .fold<int>(0, (s, m) => s + m.calories!);
      final caloriesBurned = exercises
          .where((e) => e.caloriesBurned != null)
          .fold<int>(0, (s, e) => s + e.caloriesBurned!);
      final distance = exercises
          .where((e) => e.distance != null)
          .fold<double>(0, (s, e) => s + e.distance!);

      NutritionFacts nutrition = const NutritionFacts();
      for (final m in meals) {
        nutrition = nutrition + m.nutrition;
      }

      stats.add(DayStats(
        date: current,
        caloriesIn: caloriesIn,
        caloriesBurned: caloriesBurned,
        distance: distance,
        hasWeightlifting:
            exercises.any((e) => e.workoutType == 'weightlifting'),
        hasCardio: exercises.any((e) => e.workoutType == 'cardio'),
        nutrition: nutrition,
      ));
      current = current.add(const Duration(days: 1));
    }
    return stats;
  }

  Future<List<DayStats>> getLast7DayStats() async {
    final today = DateTime.now();
    return getStatsForRange(
        today.subtract(const Duration(days: 6)), today);
  }

  // ── Sessions ───────────────────────────────────────────────────────────────

  Future<WorkoutSession> addSession(WorkoutSession s) async {
    await _db.insertSession(s);
    await _load(_selectedDate);
    return s;
  }

  Future<void> updateSession(WorkoutSession s) async {
    await _db.updateSession(s);
    await _load(_selectedDate);
  }

  Future<void> deleteSession(String id) async {
    await _db.deleteSession(id);
    await _load(_selectedDate);
  }

  // ── Exercises ──────────────────────────────────────────────────────────────

  Future<void> addExercise(ExerciseEntry e) async {
    await _db.insertExercise(e);
    // Remember body-part assignment so future entries with the same name
    // can pre-fill it.
    if (e.workoutType == 'weightlifting' &&
        e.bodyParts.isNotEmpty &&
        e.name != '__session_photo__') {
      await _db.rememberBodyPartsForExercise(e.name, e.bodyParts);
    }
    await _load(_selectedDate);
    _exerciseNameSuggestions = await _db.getDistinctExerciseNames();
    notifyListeners();
  }

  Future<void> updateExercise(ExerciseEntry e) async {
    await _db.updateExercise(e);
    if (e.workoutType == 'weightlifting' &&
        e.bodyParts.isNotEmpty &&
        e.name != '__session_photo__') {
      await _db.rememberBodyPartsForExercise(e.name, e.bodyParts);
    }
    await _load(_selectedDate);
  }

  /// Look up the most recent occurrence of a named exercise (for the "view
  /// last time I did this" UI on the add-exercise screen).
  Future<ExerciseEntry?> getLastExerciseByName(String name,
          {String? excludeId}) =>
      _db.getLastExerciseByName(name, excludeId: excludeId);

  /// Look up the full history (newest first) of a named exercise.
  Future<List<ExerciseEntry>> getExerciseHistoryByName(String name,
          {int limit = 20}) =>
      _db.getExerciseHistoryByName(name, limit: limit);

  /// Body parts the user previously assigned to this exercise name.
  Future<List<String>?> getRememberedBodyParts(String name) =>
      _db.getBodyPartsForExercise(name);

  /// All workout sessions across all dates (for the past-workouts screen).
  Future<List<WorkoutSession>> getAllSessions({int? limit}) =>
      _db.getAllSessions(limit: limit);

  /// All exercises in a session (used to render past workouts).
  Future<List<ExerciseEntry>> getExercisesForSession(String sessionId) =>
      _db.getExercisesBySessionId(sessionId);

  /// Set of yyyy-MM-dd strings that have any logged data in the range.
  Future<Set<String>> getActiveDatesInRange(DateTime from, DateTime to) =>
      _db.getActiveDatesInRange(fmtDate(from), fmtDate(to));

  Future<void> deleteExercise(String id) async {
    await _db.deleteExercise(id);
    await _load(_selectedDate);
  }

  // ── Meals ──────────────────────────────────────────────────────────────────

  Future<void> addMeal(MealEntry m) async {
    await _db.insertMeal(m);
    await _load(_selectedDate);
    _mealNameSuggestions = await _db.getDistinctMealNames();
    notifyListeners();
  }

  Future<void> updateMeal(MealEntry m) async {
    await _db.updateMeal(m);
    await _load(_selectedDate);
  }

  Future<void> deleteMeal(String id) async {
    await _db.deleteMeal(id);
    await _load(_selectedDate);
  }

  static String fmtDate(DateTime d) =>
      '${d.year}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';
}

// ── Stats data classes ─────────────────────────────────────────────────────────

class DayStats {
  final DateTime date;
  final int caloriesIn;
  final int caloriesBurned;
  final double distance;
  final bool hasWeightlifting;
  final bool hasCardio;
  final NutritionFacts nutrition;

  const DayStats({
    required this.date,
    required this.caloriesIn,
    required this.caloriesBurned,
    required this.distance,
    required this.hasWeightlifting,
    this.hasCardio = false,
    this.nutrition = const NutritionFacts(),
  });

  int get netCalories => caloriesIn - caloriesBurned;
}

class PeriodStats {
  final List<DayStats> days;
  final String label;

  const PeriodStats({required this.days, required this.label});

  int get totalCaloriesIn =>
      days.fold(0, (s, d) => s + d.caloriesIn);
  int get totalCaloriesBurned =>
      days.fold(0, (s, d) => s + d.caloriesBurned);
  int get totalNetCalories => totalCaloriesIn - totalCaloriesBurned;
  double get totalDistance =>
      days.fold(0.0, (s, d) => s + d.distance);
  int get weightliftingDays =>
      days.where((d) => d.hasWeightlifting).length;
  int get cardioDays => days.where((d) => d.hasCardio).length;
  int get activeDays =>
      days.where((d) => d.hasWeightlifting || d.hasCardio).length;
  int get daysWithData => days.where((d) => d.caloriesIn > 0).length;

  double get avgCaloriesIn =>
      daysWithData == 0 ? 0 : totalCaloriesIn / daysWithData;
  double get avgCaloriesBurned =>
      activeDays == 0 ? 0 : totalCaloriesBurned / activeDays;

  NutritionFacts get totalNutrition {
    NutritionFacts total = const NutritionFacts();
    for (final d in days) {
      total = total + d.nutrition;
    }
    return total;
  }

  NutritionFacts get avgDailyNutrition {
    if (daysWithData == 0) return const NutritionFacts();
    return totalNutrition.scale(1 / daysWithData);
  }
}
