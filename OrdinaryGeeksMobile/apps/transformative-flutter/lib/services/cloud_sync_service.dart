import '../models/food_item.dart';
import 'api_service.dart';
import 'database_service.dart';

/// Two-way bridge between the API and the local SQLite food library.
///
/// Strategy:
///  * Download: pull every global food + every personal food the user owns
///    on the server, upsert into local DB by id (clientId on the server is
///    the local id).
///  * Upload: push every local food the server has not seen as a bulk
///    upsert keyed by clientId.
///
/// This keeps the user offline-first: the local SQLite library is the
/// source of truth; the API just lets the user share a library across
/// devices and pull from the curated global list.
class CloudSyncService {
  CloudSyncService._();
  static final CloudSyncService instance = CloudSyncService._();

  final _api = ApiService.instance;
  final _db = DatabaseService();

  /// Downloads global + personal food items and merges them into the
  /// local library. Returns counts for a status message.
  Future<({int globalAdded, int personalAdded})> downloadAll({
    void Function(String stage)? onProgress,
  }) async {
    if (!_api.isLoggedIn) {
      throw StateError('Sign in to sync.');
    }
    onProgress?.call('Fetching global foods…');
    int globalAdded = 0;
    int personalAdded = 0;

    int page = 1;
    while (true) {
      final res = await _api.fetchGlobalFoods(
          page: page, pageSize: 200);
      if (!res.success) {
        throw Exception(res.error ?? 'Failed to fetch global foods.');
      }
      final batch = res.data ?? const <FoodItem>[];
      for (final f in batch) {
        await _upsertLocal(f.copyWith(origin: FoodOrigin.global));
        globalAdded++;
      }
      if (batch.length < 200) break;
      page++;
    }

    onProgress?.call('Fetching your personal foods…');
    page = 1;
    while (true) {
      final res = await _api.fetchMyFoods(page: page, pageSize: 200);
      if (!res.success) {
        throw Exception(res.error ?? 'Failed to fetch your foods.');
      }
      final batch = res.data ?? const <FoodItem>[];
      for (final f in batch) {
        await _upsertLocal(f.copyWith(origin: FoodOrigin.cloud));
        personalAdded++;
      }
      if (batch.length < 200) break;
      page++;
    }

    return (globalAdded: globalAdded, personalAdded: personalAdded);
  }

  /// Re-classifies the local food rows by asking the server which IDs are
  /// global and which belong to the user's personal cloud library, then
  /// updating each row's [FoodOrigin]. Used by the upload sheet to clean
  /// up post-migration rows that defaulted to 'cloud' so the user can
  /// upload selectively.
  ///
  /// Returns a per-origin count of how many local rows were stamped.
  Future<({int global, int cloud, int local})> recategorizeFromServer({
    void Function(String stage)? onProgress,
  }) async {
    if (!_api.isLoggedIn) throw StateError('Sign in to re-categorize.');

    onProgress?.call('Listing global library…');
    final globalIds = <String>{};
    int page = 1;
    while (true) {
      final res = await _api.fetchGlobalFoods(page: page, pageSize: 200);
      if (!res.success) {
        throw Exception(res.error ?? 'Failed to list global foods.');
      }
      final batch = res.data ?? const <FoodItem>[];
      for (final f in batch) {
        globalIds.add(f.id);
      }
      if (batch.length < 200) break;
      page++;
    }

    onProgress?.call('Listing your cloud library…');
    final cloudIds = <String>{};
    page = 1;
    while (true) {
      final res = await _api.fetchMyFoods(page: page, pageSize: 200);
      if (!res.success) {
        throw Exception(res.error ?? 'Failed to list your foods.');
      }
      final batch = res.data ?? const <FoodItem>[];
      for (final f in batch) {
        cloudIds.add(f.id);
      }
      if (batch.length < 200) break;
      page++;
    }

    onProgress?.call('Updating local categories…');
    final all = await _db.getAllFoodItems();
    final unmatched = all
        .where((f) => !globalIds.contains(f.id) && !cloudIds.contains(f.id))
        .map((f) => f.id)
        .toList();

    await _db.setFoodItemsOrigin(globalIds, FoodOrigin.global);
    await _db.setFoodItemsOrigin(cloudIds, FoodOrigin.cloud);
    await _db.setFoodItemsOrigin(unmatched, FoodOrigin.local);

    return (
      global: globalIds.length,
      cloud: cloudIds.length,
      local: unmatched.length,
    );
  }

  Future<void> _upsertLocal(FoodItem incoming) async {
    final existing = await _db.getFoodItemById(incoming.id);
    if (existing == null) {
      await _db.insertFoodItem(incoming);
    } else {
      await _db.updateFoodItem(incoming);
    }
  }

  /// Pushes every local food item to the user's cloud library.
  /// Idempotent: server uses the clientId for upsert, so you can re-run
  /// safely.
  Future<int> uploadAll({void Function(String stage)? onProgress}) async {
    if (!_api.isLoggedIn) {
      throw StateError('Sign in to sync.');
    }
    onProgress?.call('Uploading personal foods…');
    final all = await _db.getAllFoodItems();
    if (all.isEmpty) return 0;

    // Chunk uploads so we don't over-stuff a single request.
    const chunkSize = 100;
    int sent = 0;
    for (int i = 0; i < all.length; i += chunkSize) {
      final chunk =
          all.sublist(i, i + chunkSize > all.length ? all.length : i + chunkSize);
      final res = await _api.bulkUpload(chunk);
      if (!res.success) {
        throw Exception(res.error ?? 'Upload failed at chunk $i.');
      }
      sent += chunk.length;
    }
    return sent;
  }

  /// Convenience: upload one freshly-saved food item. Silently swallows
  /// errors (the local save already succeeded).
  Future<void> uploadOneSilently(FoodItem f) async {
    if (!_api.isLoggedIn) return;
    await _api.uploadFood(f);
  }
}
