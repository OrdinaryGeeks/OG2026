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
        await _upsertLocal(f);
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
        await _upsertLocal(f);
        personalAdded++;
      }
      if (batch.length < 200) break;
      page++;
    }

    return (globalAdded: globalAdded, personalAdded: personalAdded);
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
