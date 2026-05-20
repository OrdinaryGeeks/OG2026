import 'package:flutter/material.dart';
import 'package:uuid/uuid.dart';
import '../models/nutrition_models.dart';
import '../services/api_service.dart';
import '../services/nutrition_db_helper.dart';

class NutritionProvider extends ChangeNotifier {
  final ApiService _api = ApiService();
  final NutritionDbHelper _localDb = NutritionDbHelper();

  List<NutritionItem> _myItems = [];
  List<NutritionItem> _approvedItems = [];
  List<NutritionItem> _communityItems = [];
  List<UserListSummary> _userSummaries = [];
  List<NutritionItem> _pendingReview = [];
  bool _loading = false;
  String? _error;
  AuthSession? _session;

  List<NutritionItem> get myItems => _myItems;
  List<NutritionItem> get approvedItems => _approvedItems;
  List<NutritionItem> get communityItems => _communityItems;
  List<UserListSummary> get userSummaries => _userSummaries;
  List<NutritionItem> get pendingReview => _pendingReview;
  bool get loading => _loading;
  String? get error => _error;
  AuthSession? get session => _session;
  bool get isLoggedIn => _session != null;
  bool get isAdmin => _session?.isAdmin ?? false;

  Future<void> init() async {
    // Prefer the shared `ordinarygeeks.auth` secure-storage so a sign-in
    // from a sibling app (TLife/PriceProof/CanvasVoices) auto-rehydrates
    // wardrobe on next launch. Fall back to the legacy sqlite session
    // only when the shared store is empty — covers the upgrade case
    // where an existing wardrobe user hasn't relogged-in yet.
    AuthSession? restored = await _api.restoreSharedSession();
    if (restored == null) {
      final legacy = await _localDb.getSession();
      if (legacy != null) {
        _api.setSession(legacy);
        restored = legacy;
      }
    }
    _session = restored;
    // Load local items regardless of login
    _myItems = await _localDb.getAllLocalItems();
    notifyListeners();
  }

  // ─── Auth ───

  Future<void> register(String username, String email, String password) async {
    _setLoading(true);
    try {
      final s = await _api.register(username, email, password);
      _session = s;
      await _localDb.saveSession(s);
      _error = null;
    } on ApiException catch (e) {
      _error = e.message;
    } finally {
      _setLoading(false);
    }
  }

  Future<void> login(String email, String password) async {
    _setLoading(true);
    try {
      final s = await _api.login(email, password);
      _session = s;
      await _localDb.saveSession(s);
      _error = null;
      // Sync server items → local
      await syncMyItems();
    } on ApiException catch (e) {
      _error = e.message;
    } finally {
      _setLoading(false);
    }
  }

  Future<void> logout() async {
    // ApiService.logout() now signs out of the shared `og.AuthClient`
    // store. Also clear the legacy sqlite row for cleanliness — the
    // restore() fallback above would otherwise re-revive a stale session
    // after the user clicks "sign out".
    await _api.logout();
    _session = null;
    await _localDb.clearSession();
    notifyListeners();
  }

  // ─── My Items ───

  Future<void> syncMyItems() async {
    if (!isLoggedIn) return;
    try {
      final serverItems = await _api.getMyItems();
      _myItems = serverItems;
      await _localDb.replaceAllLocalItems(serverItems);
      notifyListeners();
    } catch (_) {
      // Keep local cache on failure
    }
  }

  Future<void> addItem(NutritionItem item) async {
    final localId = const Uuid().v4();
    final localItem = NutritionItem(
      localId: localId,
      name: item.name,
      brand: item.brand,
      servingSize: item.servingSize,
      calories: item.calories,
      totalFatG: item.totalFatG,
      saturatedFatG: item.saturatedFatG,
      transFatG: item.transFatG,
      cholesterolMg: item.cholesterolMg,
      sodiumMg: item.sodiumMg,
      totalCarbsG: item.totalCarbsG,
      dietaryFiberG: item.dietaryFiberG,
      totalSugarsG: item.totalSugarsG,
      addedSugarsG: item.addedSugarsG,
      proteinG: item.proteinG,
      vitaminDMcg: item.vitaminDMcg,
      calciumMg: item.calciumMg,
      ironMg: item.ironMg,
      potassiumMg: item.potassiumMg,
      barcode: item.barcode,
      notes: item.notes,
      isPublic: item.isPublic,
      createdAt: DateTime.now(),
    );

    // Save locally first
    _myItems.add(localItem);
    await _localDb.upsertItem(localItem);
    notifyListeners();

    // Upload if logged in
    if (isLoggedIn) {
      try {
        final serverItem = await _api.createItem(item);
        // Replace local with server version
        _myItems.removeWhere((i) => i.localId == localId);
        _myItems.add(serverItem);
        await _localDb.upsertItem(serverItem);
        notifyListeners();
      } catch (_) {
        // Stays local until next sync
      }
    }
  }

  Future<void> deleteItem(NutritionItem item) async {
    _myItems.remove(item);
    await _localDb.deleteLocalItem(
        serverId: item.serverId, localId: item.localId);
    notifyListeners();

    if (isLoggedIn && item.serverId != null) {
      try {
        await _api.deleteItem(item.serverId!);
      } catch (_) {}
    }
  }

  // ─── Browse ───

  Future<void> loadApproved({String? search}) async {
    _setLoading(true);
    try {
      _approvedItems = await _api.getApprovedItems(search: search);
      _error = null;
    } on ApiException catch (e) {
      _error = e.message;
    } finally {
      _setLoading(false);
    }
  }

  Future<void> loadCommunity({String? search, String sort = 'score'}) async {
    _setLoading(true);
    try {
      _communityItems = await _api.getCommunityItems(search: search, sort: sort);
      _error = null;
    } on ApiException catch (e) {
      _error = e.message;
    } finally {
      _setLoading(false);
    }
  }

  Future<void> searchUserLists({String? search, String sort = 'rating'}) async {
    _setLoading(true);
    try {
      _userSummaries = await _api.searchUsers(search: search, sort: sort);
      _error = null;
    } on ApiException catch (e) {
      _error = e.message;
    } finally {
      _setLoading(false);
    }
  }

  Future<List<NutritionItem>> getUserItems(int userId) async {
    return await _api.getUserItems(userId);
  }

  // ─── Download to my list ───

  Future<void> downloadItems(List<int> serverIds) async {
    _setLoading(true);
    try {
      final items = await _api.downloadItems(serverIds);
      for (final item in items) {
        _myItems.add(item);
        await _localDb.upsertItem(item);
      }
      _error = null;
      notifyListeners();
    } on ApiException catch (e) {
      _error = e.message;
    } finally {
      _setLoading(false);
    }
  }

  // ─── Voting ───

  Future<void> vote(int itemId, int value) async {
    try {
      await _api.vote(itemId, value);
      // Refresh whatever list contains this item
    } on ApiException catch (e) {
      _error = e.message;
      notifyListeners();
    }
  }

  // ─── Admin ───

  Future<void> loadPendingReview() async {
    if (!isAdmin) return;
    _setLoading(true);
    try {
      _pendingReview = await _api.getPendingReview();
      _error = null;
    } on ApiException catch (e) {
      _error = e.message;
    } finally {
      _setLoading(false);
    }
  }

  Future<void> reviewItem(int itemId, bool approve) async {
    try {
      await _api.reviewItem(itemId, approve);
      _pendingReview.removeWhere((i) => i.serverId == itemId);
      notifyListeners();
    } on ApiException catch (e) {
      _error = e.message;
      notifyListeners();
    }
  }

  void _setLoading(bool v) {
    _loading = v;
    notifyListeners();
  }
}
