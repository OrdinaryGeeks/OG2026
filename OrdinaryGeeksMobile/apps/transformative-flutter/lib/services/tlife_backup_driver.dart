import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../models/food_item.dart';
import 'api_service.dart';
import 'backup_service.dart';
import 'database_service.dart';

/// Section ids exposed by [TLifeBackupDriver]. Kept as constants so the
/// upload sheet, the driver, and any tests reference the same strings.
class TLifeSyncSections {
  static const foodsLocal = 'foods.local';
  static const foodsCloud = 'foods.cloud';
  static const foodsGlobal = 'foods.global';
  static const workouts = 'workouts';
  static const exercises = 'exercises';
  static const meals = 'meals';
}

/// Drives the unified "Upload to Web" button for the TLife app. Splits the
/// local data into tickable sections so the user can choose what to push —
/// in particular, the 20k+ globally-downloaded foods stay unchecked by
/// default.
class TLifeBackupDriver extends SyncDriver {
  TLifeBackupDriver({this.onAfterDownload});

  /// Called after a successful download so the host can refresh in-memory
  /// state (e.g. AppProvider.reload()). Skipped on "nothing in the cloud
  /// yet" outcomes.
  final Future<void> Function()? onAfterDownload;

  final _db = DatabaseService();

  @override
  String get label => 'Transformative Life';

  @override
  Future<List<SyncSection>> sections() async {
    final foodCounts = await _db.countFoodItemsByOrigin();
    final localFoods = foodCounts[FoodOrigin.local] ?? 0;
    final cloudFoods = foodCounts[FoodOrigin.cloud] ?? 0;
    final globalFoods = foodCounts[FoodOrigin.global] ?? 0;

    return [
      SyncSection(
        id: TLifeSyncSections.foodsLocal,
        label: 'Foods I added on this phone',
        description: 'Foods you created locally that aren\'t yet on the '
            'server.',
        estimatedCount: localFoods,
        defaultSelected: true,
      ),
      SyncSection(
        id: TLifeSyncSections.foodsCloud,
        label: 'Foods from my cloud library',
        description: 'Foods you previously synced. Re-uploading updates '
            'them on the server.',
        estimatedCount: cloudFoods,
        defaultSelected: false,
      ),
      SyncSection(
        id: TLifeSyncSections.foodsGlobal,
        label: 'Foods from the global library',
        description: 'The admin-curated public library. Almost always '
            'leave this off.',
        estimatedCount: globalFoods,
        defaultSelected: false,
        warning: globalFoods > 100
            ? 'Re-uploads $globalFoods rows already on the server as '
                'personal copies.'
            : null,
      ),
      const SyncSection(
        id: TLifeSyncSections.workouts,
        label: 'Workout sessions',
      ),
      const SyncSection(
        id: TLifeSyncSections.exercises,
        label: 'Exercises',
      ),
      const SyncSection(
        id: TLifeSyncSections.meals,
        label: 'Meals',
      ),
    ];
  }

  @override
  Future<DriverReport> upload(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    final api = ApiService.instance;
    if (!api.isLoggedIn) {
      throw StateError(
          'Sign in (Cloud Sync → Sign In) before uploading to the web.');
    }
    final auth = api.auth!;

    final foodOrigins = <FoodOrigin>{
      if (selectedSectionIds.contains(TLifeSyncSections.foodsLocal))
        FoodOrigin.local,
      if (selectedSectionIds.contains(TLifeSyncSections.foodsCloud))
        FoodOrigin.cloud,
      if (selectedSectionIds.contains(TLifeSyncSections.foodsGlobal))
        FoodOrigin.global,
    };
    final includeWorkouts =
        selectedSectionIds.contains(TLifeSyncSections.workouts);
    final includeExercises =
        selectedSectionIds.contains(TLifeSyncSections.exercises);
    final includeMeals = selectedSectionIds.contains(TLifeSyncSections.meals);

    if (foodOrigins.isEmpty &&
        !includeWorkouts &&
        !includeExercises &&
        !includeMeals) {
      return DriverReport(itemsUploaded: 0, summary: 'Nothing selected');
    }

    onProgress('packaging selected data');
    onProgress('uploading to server');
    final s = await BackupService.instance.uploadToServer(
      baseUrl: api.baseUrl,
      token: auth.token,
      userEmail: auth.email,
      userId: auth.userId,
      userDisplayName: auth.displayName,
      overwriteExisting: true,
      foodOrigins: foodOrigins,
      includeWorkouts: includeWorkouts,
      includeExercises: includeExercises,
      includeMeals: includeMeals,
    );

    final parts = <String>[];
    if (foodOrigins.isNotEmpty) {
      parts.add('Foods: ${s.foodItemsImported}');
    }
    if (includeWorkouts) parts.add('Workouts: ${s.workoutSessionsImported}');
    if (includeExercises) parts.add('Exercises: ${s.exercisesImported}');
    if (includeMeals) parts.add('Meals: ${s.mealsImported}');
    if (s.skipped > 0) parts.add('Skipped: ${s.skipped}');

    return DriverReport(
      itemsUploaded: s.totalImported,
      summary: parts.join(' · '),
      warnings: s.warnings,
    );
  }

  @override
  bool get supportsDownload => true;

  /// Pull the server's snapshot (every food / workout / exercise / meal
  /// for the signed-in user) and merge it into the local DB. Existing rows
  /// with the same `clientId` are overwritten; new rows are inserted. The
  /// shared sheet's section checkboxes are advisory only here — the export
  /// endpoint returns the whole user, and we feed every section in.
  @override
  Future<DriverReport> download(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    final api = ApiService.instance;
    if (!api.isLoggedIn) {
      throw StateError(
          'Sign in (Cloud Sync → Sign In) before downloading from the web.');
    }
    final auth = api.auth!;

    onProgress('fetching from cloud');
    final s = await BackupService.instance.downloadFromServer(
      baseUrl: api.baseUrl,
      token: auth.token,
      overwriteExisting: true,
    );

    onProgress('reloading');
    if (onAfterDownload != null) await onAfterDownload!();

    final parts = <String>[];
    if (s.foodItems > 0) parts.add('Foods: ${s.foodItems}');
    if (s.workoutSessions > 0) parts.add('Workouts: ${s.workoutSessions}');
    if (s.exercises > 0) parts.add('Exercises: ${s.exercises}');
    if (s.meals > 0) parts.add('Meals: ${s.meals}');
    if (s.skipped > 0) parts.add('Skipped: ${s.skipped}');

    return DriverReport(
      itemsUploaded:
          s.foodItems + s.workoutSessions + s.exercises + s.meals,
      summary:
          parts.isEmpty ? 'Cloud snapshot was empty.' : parts.join(' · '),
      warnings: s.warnings,
    );
  }
}
