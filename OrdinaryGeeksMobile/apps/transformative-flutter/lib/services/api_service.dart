import 'dart:async';
import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:http/http.dart' as http;
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart' as og;
import 'package:shared_preferences/shared_preferences.dart';

import '../models/food_item.dart';
import '../models/live_workout_session.dart';
import '../models/meal_plan.dart';
import '../models/nutrition_facts.dart';

/// Result envelope used by [ApiService] so callers can render errors without
/// catching exceptions everywhere. `data` is null when `success` is false.
class ApiResult<T> {
  final bool success;
  final T? data;
  final String? error;
  final int statusCode;
  const ApiResult.ok(this.data, this.statusCode)
      : success = true,
        error = null;
  const ApiResult.fail(this.error, this.statusCode)
      : success = false,
        data = null;
}

/// Auth state carried in shared_preferences so the user stays logged in.
///
/// <p>Tolerates two on-the-wire shapes:</p>
/// <ul>
///   <li><strong>Legacy TLife</strong>:
///   <code>{ token, expiresAt, userId, email, displayName, isAdmin }</code> —
///   what the old standalone TLife backend returned.</li>
///   <li><strong>Unified Identity</strong>:
///   <code>{ accessToken, expiresAt, user: { id, email, displayName, roles },
///   profiles }</code> — what <code>/api/auth/login</code> returns on the
///   consolidated <code>OrdinaryGeeksBackend</code>.</li>
/// </ul>
///
/// <p>The two-shape tolerance is also why this class duplicates the
/// shared <code>AuthClient</code> rather than delegating to it today: the
/// existing ChangeNotifier-based <code>ApiService</code> has many in-app
/// consumers reading <code>auth.userId</code>, <code>auth.isAdmin</code>
/// directly. Routing through <code>AuthClient</code> would mean rewriting
/// those consumers; the shape-tolerance keeps them working while the
/// underlying wire format is migrated.</p>
class AuthInfo {
  final String token;
  final DateTime expiresAt;
  final String userId;
  final String email;
  final String? displayName;
  final bool isAdmin;
  const AuthInfo({
    required this.token,
    required this.expiresAt,
    required this.userId,
    required this.email,
    required this.displayName,
    required this.isAdmin,
  });

  bool get isExpired => DateTime.now().isAfter(expiresAt);

  Map<String, dynamic> toJson() => {
        'token': token,
        'expiresAt': expiresAt.toIso8601String(),
        'userId': userId,
        'email': email,
        'displayName': displayName,
        'isAdmin': isAdmin,
      };

  factory AuthInfo.fromJson(Map<String, dynamic> j) {
    // Token: legacy is `token`, unified is `accessToken`.
    final token = (j['token'] ?? j['accessToken']) as String;

    // User identity: legacy has flat `userId`/`email`/`displayName`/`isAdmin`;
    // unified nests them under `user` and represents admin via `roles`.
    final userMap = j['user'] as Map<String, dynamic>?;
    final userId = (j['userId'] ?? userMap?['id']) as String;
    final email = (j['email'] ?? userMap?['email']) as String;
    final displayName = (j['displayName'] ?? userMap?['displayName']) as String?;
    final bool isAdmin;
    if (j['isAdmin'] is bool) {
      isAdmin = j['isAdmin'] as bool;
    } else if (userMap?['roles'] is List) {
      isAdmin = (userMap!['roles'] as List).contains('Admin');
    } else {
      isAdmin = false;
    }

    return AuthInfo(
      token: token,
      expiresAt: DateTime.parse(j['expiresAt'] as String),
      userId: userId,
      email: email,
      displayName: displayName,
      isAdmin: isAdmin,
    );
  }
}

/// Thin REST client over the .NET API. Stores the JWT in
/// shared_preferences so it survives app restarts.
///
/// Configure the base URL once at app start:
///   ApiService.instance.configure(baseUrl: 'https://api.example.com');
class ApiService extends ChangeNotifier {
  ApiService._();
  static final ApiService instance = ApiService._();

  String _baseUrl = '';
  AuthInfo? _auth;
  og.AuthClient? _authClient;
  static const _prefsKey = 'tlife_auth_v1';
  // v2: bumped after the production default URL change so any users with a
  // stale `v1` value (e.g. http://10.0.2.2:5080 or a typed http URL that
  // resulted in 405s) silently migrate to the new HTTPS default.
  static const _baseUrlKey = 'tlife_api_base_url_v2';

  String get baseUrl => _baseUrl;
  AuthInfo? get auth => _auth;
  bool get isLoggedIn => _auth != null && !_auth!.isExpired;
  bool get isAdmin => _auth?.isAdmin ?? false;

  /// Loads the saved base URL + auth from disk. Call once on app boot.
  ///
  /// <p>Restore order is shared-store-first, legacy-second: a session
  /// persisted by any sibling OrdinaryGeeks app via
  /// <code>ordinarygeeks_auth</code>'s [og.AuthClient] is picked up here so
  /// the user lands signed-in without retyping. If that's empty we fall
  /// back to TLife's own <code>tlife_auth_v1</code> SharedPreferences
  /// blob from older builds.</p>
  Future<void> init({String? defaultBaseUrl}) async {
    final prefs = await SharedPreferences.getInstance();
    _baseUrl = _normalizeBaseUrl(
        prefs.getString(_baseUrlKey) ?? defaultBaseUrl ?? '');

    // Build the AuthClient now so we use the same instance for restore +
    // subsequent login/register/logout. baseUrl is required by the client
    // but only used for its own login/register POSTs — restore is local.
    _authClient = og.AuthClient(baseUrl: _baseUrl);

    final shared = await _authClient!.restore();
    if (shared != null && shared.expiresAt.isAfter(DateTime.now().toUtc())) {
      _auth = _authInfoFromSession(shared);
    } else {
      final raw = prefs.getString(_prefsKey);
      if (raw != null) {
        try {
          _auth = AuthInfo.fromJson(
              jsonDecode(raw) as Map<String, dynamic>);
          if (_auth!.isExpired) _auth = null;
        } catch (_) {
          _auth = null;
        }
      }
    }
    notifyListeners();
  }

  /// Lazy accessor that re-creates the AuthClient if [init] hadn't been
  /// called or the base URL changed after init. Used by login/register so
  /// they never NPE on the field; in well-behaved bootstraps the
  /// [init]-time client is the one that gets used.
  og.AuthClient _ensureAuthClient() {
    final existing = _authClient;
    if (existing != null && existing.baseUrl == _baseUrl) return existing;
    return _authClient = og.AuthClient(baseUrl: _baseUrl);
  }

  /// Build the legacy typed [AuthInfo] from a unified [og.AuthSession].
  /// Keeps every existing consumer of [auth.userId] / [auth.isAdmin] /
  /// [auth.displayName] working without churn.
  AuthInfo _authInfoFromSession(og.AuthSession s) => AuthInfo(
        token: s.accessToken,
        expiresAt: s.expiresAt,
        userId: s.user.id,
        email: s.user.email,
        displayName: s.user.displayName,
        isAdmin: s.user.roles.contains('Admin'),
      );

  Future<void> setBaseUrl(String url) async {
    _baseUrl = _normalizeBaseUrl(url);
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_baseUrlKey, _baseUrl);
    notifyListeners();
  }

  /// Trim and strip trailing slashes. The unified backend's SPA fallback
  /// returns 405 on POSTs to unmatched routes, so a stray trailing slash
  /// (e.g. user types `https://www.ordinarygeeks.com/`) used to produce
  /// `host//api/auth/login` → fallback → 405.
  static String _normalizeBaseUrl(String url) =>
      url.trim().replaceFirst(RegExp(r'/+$'), '');

  Future<void> _saveAuth(AuthInfo info) async {
    _auth = info;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_prefsKey, jsonEncode(info.toJson()));
    notifyListeners();
  }

  Future<void> logout() async {
    _auth = null;
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove(_prefsKey);
    // Also clear the shared store so sibling apps see the sign-out.
    await _ensureAuthClient().signOut();
    notifyListeners();
  }

  Map<String, String> _headers({bool jsonBody = false}) {
    final h = <String, String>{
      'Accept': 'application/json',
    };
    if (jsonBody) h['Content-Type'] = 'application/json';
    final t = _auth?.token;
    if (t != null) h['Authorization'] = 'Bearer $t';
    return h;
  }

  Uri _u(String path, [Map<String, dynamic>? q]) {
    final base = _baseUrl.endsWith('/')
        ? _baseUrl.substring(0, _baseUrl.length - 1)
        : _baseUrl;
    final p = path.startsWith('/') ? path : '/$path';
    final qp = q?.map((k, v) => MapEntry(k, v?.toString() ?? ''));
    return Uri.parse('$base$p').replace(
        queryParameters: qp == null || qp.isEmpty ? null : qp);
  }

  // ── Auth ────────────────────────────────────────────────────────────────

  Future<ApiResult<AuthInfo>> register({
    required String email,
    required String password,
    String? displayName,
  }) async {
    if (_baseUrl.isEmpty) {
      return const ApiResult.fail('API base URL not configured.', 0);
    }
    try {
      final session = await _ensureAuthClient().register(
        email: email,
        password: password,
        displayName: displayName ?? email,
        sections: const ['tlife'],
      );
      final info = _authInfoFromSession(session);
      await _saveAuth(info);
      return ApiResult.ok(info, 200);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  Future<ApiResult<AuthInfo>> login({
    required String email,
    required String password,
  }) async {
    if (_baseUrl.isEmpty) {
      return const ApiResult.fail('API base URL not configured.', 0);
    }
    try {
      final session = await _ensureAuthClient().login(email, password);
      final info = _authInfoFromSession(session);
      await _saveAuth(info);
      return ApiResult.ok(info, 200);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  // ── Foods (mine) ────────────────────────────────────────────────────────

  Future<ApiResult<List<FoodItem>>> fetchMyFoods({
    String? query,
    DateTime? updatedSince,
    int page = 1,
    int pageSize = 200,
  }) async {
    return _fetchFoodPage('/api/tlife/foods', query, updatedSince, page, pageSize);
  }

  Future<ApiResult<List<FoodItem>>> fetchGlobalFoods({
    String? query,
    DateTime? updatedSince,
    int page = 1,
    int pageSize = 200,
  }) async {
    return _fetchFoodPage(
        '/api/tlife/foods/global', query, updatedSince, page, pageSize);
  }

  Future<ApiResult<List<FoodItem>>> _fetchFoodPage(String path, String? q,
      DateTime? updatedSince, int page, int pageSize) async {
    if (!isLoggedIn) {
      return const ApiResult.fail('Not signed in.', 401);
    }
    try {
      final resp = await http.get(
        _u(path, {
          if (q != null && q.isNotEmpty) 'q': q,
          if (updatedSince != null)
            'updatedSince': updatedSince.toUtc().toIso8601String(),
          'page': page,
          'pageSize': pageSize,
        }),
        headers: _headers(),
      ).timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final body = jsonDecode(resp.body) as Map<String, dynamic>;
        final raw = (body['items'] as List<dynamic>);
        final items = raw
            .map((e) => _foodItemFromDto(e as Map<String, dynamic>))
            .toList();
        return ApiResult.ok(items, resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  /// Uploads a single food item to the user's cloud library.
  /// Pass [clientId] = the local SQLite id so the server can deduplicate.
  Future<ApiResult<FoodItem>> uploadFood(
      FoodItem local, {String? clientId}) async {
    if (!isLoggedIn) {
      return const ApiResult.fail('Not signed in.', 401);
    }
    try {
      final body = _foodItemToDto(local, clientId: clientId ?? local.id);
      final resp = await http
          .post(_u('/api/tlife/foods'),
              headers: _headers(jsonBody: true), body: jsonEncode(body))
          .timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final j = jsonDecode(resp.body) as Map<String, dynamic>;
        return ApiResult.ok(_foodItemFromDto(j), resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  /// Bulk upload — used during the "push all to cloud" sync flow.
  Future<ApiResult<List<FoodItem>>> bulkUpload(List<FoodItem> locals) async {
    if (!isLoggedIn) {
      return const ApiResult.fail('Not signed in.', 401);
    }
    try {
      final body = locals
          .map((f) => _foodItemToDto(f, clientId: f.id))
          .toList();
      final resp = await http
          .post(_u('/api/tlife/foods/bulk'),
              headers: _headers(jsonBody: true), body: jsonEncode(body))
          .timeout(const Duration(seconds: 60));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final list = jsonDecode(resp.body) as List<dynamic>;
        final items = list
            .map((e) => _foodItemFromDto(e as Map<String, dynamic>))
            .toList();
        return ApiResult.ok(items, resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  // ── Backup / Restore ───────────────────────────────────────────────────

  /// GETs /api/backup/export. Returns the JSON string body.
  Future<ApiResult<String>> exportBackup() async {
    if (!isLoggedIn) {
      return const ApiResult.fail('Not signed in.', 401);
    }
    try {
      final resp = await http
          .get(_u('/api/tlife/backup/export'), headers: _headers())
          .timeout(const Duration(seconds: 60));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        return ApiResult.ok(resp.body, resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  /// POSTs a backup payload to /api/backup/import.
  Future<ApiResult<RemoteImportResult>> importBackup(
    Map<String, dynamic> backup, {
    bool overwriteExisting = true,
    bool replaceAll = false,
  }) async {
    if (!isLoggedIn) {
      return const ApiResult.fail('Not signed in.', 401);
    }
    try {
      final uri = _u('/api/tlife/backup/import', {
        'overwriteExisting': overwriteExisting,
        'replaceAll': replaceAll,
      });
      final resp = await http
          .post(uri,
              headers: _headers(jsonBody: true),
              body: jsonEncode(backup))
          .timeout(const Duration(seconds: 120));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final j = jsonDecode(resp.body) as Map<String, dynamic>;
        return ApiResult.ok(RemoteImportResult.fromJson(j), resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  // ── Meal plans / Grocery lists ───────────────────────────────────────────

  Future<ApiResult<List<MealPlanSummary>>> listMealPlans({String? goal}) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .get(
              _u('/api/tlife/meal-plans',
                  {if (goal != null && goal.isNotEmpty) 'goal': goal}),
              headers: _headers())
          .timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final list = jsonDecode(resp.body) as List<dynamic>;
        return ApiResult.ok(
            list
                .map((j) =>
                    MealPlanSummary.fromJson(j as Map<String, dynamic>))
                .toList(),
            resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  Future<ApiResult<List<FoodItem>>> getMealPlanSubstitutions(
      String itemId) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .get(_u('/api/tlife/meal-plans/items/$itemId/substitutions'),
              headers: _headers())
          .timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final list = jsonDecode(resp.body) as List<dynamic>;
        return ApiResult.ok(
            list
                .map((j) => _foodItemFromDto(j as Map<String, dynamic>))
                .toList(),
            resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  Future<ApiResult<MealPlanDetail>> getMealPlan(String id) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .get(_u('/api/tlife/meal-plans/$id'), headers: _headers())
          .timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        return ApiResult.ok(
            MealPlanDetail.fromJson(
                jsonDecode(resp.body) as Map<String, dynamic>),
            resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  /// Enroll in a plan. Returns nothing — UI just refetches enrollment.
  Future<ApiResult<void>> enrollInPlan(
      {required String mealPlanId,
      required String startDate,
      int? targetCalories}) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .post(_u('/api/tlife/meal-plans/enroll'),
              headers: _headers(jsonBody: true),
              body: jsonEncode({
                'mealPlanId': mealPlanId,
                'startDate': startDate,
                if (targetCalories != null) 'targetCalories': targetCalories,
              }))
          .timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        return ApiResult.ok(null, resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  Future<ApiResult<GroceryListData>> generateGroceryList(
      {required String mealPlanId, bool save = true, String? name}) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .post(_u('/api/tlife/meal-plans/grocery-list'),
              headers: _headers(jsonBody: true),
              body: jsonEncode({
                'mealPlanId': mealPlanId,
                'save': save,
                if (name != null) 'name': name,
              }))
          .timeout(const Duration(seconds: 60));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        return ApiResult.ok(
            GroceryListData.fromJson(
                jsonDecode(resp.body) as Map<String, dynamic>),
            resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  Future<ApiResult<List<GroceryListData>>> listGroceryLists() async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .get(_u('/api/tlife/grocery-lists'), headers: _headers())
          .timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final list = jsonDecode(resp.body) as List<dynamic>;
        return ApiResult.ok(
            list
                .map((j) =>
                    GroceryListData.fromJson(j as Map<String, dynamic>))
                .toList(),
            resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  Future<ApiResult<GroceryListData>> getGroceryList(String id) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .get(_u('/api/tlife/grocery-lists/$id'), headers: _headers())
          .timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        return ApiResult.ok(
            GroceryListData.fromJson(
                jsonDecode(resp.body) as Map<String, dynamic>),
            resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  Future<ApiResult<void>> updateGroceryItem(
      {required String listId,
      required String itemId,
      bool? purchased,
      String? notes,
      double? quantity,
      String? unit}) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final body = <String, dynamic>{};
      if (purchased != null) body['purchased'] = purchased;
      if (notes != null) body['notes'] = notes;
      if (quantity != null) body['quantity'] = quantity;
      if (unit != null) body['unit'] = unit;
      final resp = await http
          .patch(_u('/api/tlife/grocery-lists/$listId/items/$itemId'),
              headers: _headers(jsonBody: true), body: jsonEncode(body))
          .timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        return ApiResult.ok(null, resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  // ── Live workouts (Galaxy Watch stream) ─────────────────────────────────

  /// Returns the in-progress live-workout session for the signed-in user,
  /// or null if none. 404 from the server maps to a successful null result —
  /// "no active session" is the common case while the user isn't exercising.
  Future<ApiResult<LiveWorkoutSession?>> getActiveLiveWorkout() async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .get(_u('/api/tlife/live-workouts/active'), headers: _headers())
          .timeout(const Duration(seconds: 10));
      if (resp.statusCode == 404) return const ApiResult.ok(null, 404);
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final j = jsonDecode(resp.body) as Map<String, dynamic>;
        return ApiResult.ok(LiveWorkoutSession.fromJson(j), resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  /// Creates a server-side [LiveWorkoutSession] for the signed-in user.
  /// Returns the session including its id; the caller hands that id to the
  /// watch so its sample posts target the right row.
  Future<ApiResult<LiveWorkoutSession>> startLiveWorkout({
    required String workoutName,
    required String workoutType,
  }) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .post(_u('/api/tlife/live-workouts'),
              headers: _headers(jsonBody: true),
              body: jsonEncode({
                'exerciseName': workoutName,
                'workoutType': workoutType,
              }))
          .timeout(const Duration(seconds: 15));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final j = jsonDecode(resp.body) as Map<String, dynamic>;
        return ApiResult.ok(LiveWorkoutSession.fromJson(j), resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  /// Ends the live workout. Watch handles its own end call via WorkManager;
  /// the phone calls this to close the session immediately so the UI updates
  /// without waiting for the watch's network round-trip.
  Future<ApiResult<LiveWorkoutSession>> endLiveWorkout({
    required String sessionId,
    required int caloriesSinceStart,
    double? durationSeconds,
  }) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .post(_u('/api/tlife/live-workouts/$sessionId/end'),
              headers: _headers(jsonBody: true),
              body: jsonEncode({
                'caloriesSinceStart': caloriesSinceStart,
                'endedAt': DateTime.now().toUtc().toIso8601String(),
                'durationSeconds': ?durationSeconds,
              }))
          .timeout(const Duration(seconds: 15));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final j = jsonDecode(resp.body) as Map<String, dynamic>;
        return ApiResult.ok(LiveWorkoutSession.fromJson(j), resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  /// Opens a per-exercise segment inside the active live workout.
  /// The server snapshots the session's cumulative calories at this moment;
  /// the matching [endExerciseSegment] call returns calories burned as the
  /// delta, which the caller plugs into the new [ExerciseEntry].
  Future<ApiResult<LiveExerciseSegment>> startExerciseSegment({
    required String sessionId,
    required String exerciseName,
  }) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .post(_u('/api/tlife/live-workouts/$sessionId/segments'),
              headers: _headers(jsonBody: true),
              body: jsonEncode({'exerciseName': exerciseName}))
          .timeout(const Duration(seconds: 15));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final j = jsonDecode(resp.body) as Map<String, dynamic>;
        return ApiResult.ok(
            LiveExerciseSegment.fromJson(j), resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  /// Closes a segment. The returned segment has [caloriesBurned] populated.
  Future<ApiResult<LiveExerciseSegment>> endExerciseSegment({
    required String sessionId,
    required String segmentId,
  }) async {
    if (!isLoggedIn) return const ApiResult.fail('Not signed in.', 401);
    try {
      final resp = await http
          .post(
              _u('/api/tlife/live-workouts/$sessionId/segments/$segmentId/end'),
              headers: _headers(jsonBody: true),
              body: '{}')
          .timeout(const Duration(seconds: 15));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        final j = jsonDecode(resp.body) as Map<String, dynamic>;
        return ApiResult.ok(
            LiveExerciseSegment.fromJson(j), resp.statusCode);
      }
      return ApiResult.fail(_extractError(resp), resp.statusCode);
    } catch (e) {
      return ApiResult.fail(e.toString(), 0);
    }
  }

  // ── Helpers ─────────────────────────────────────────────────────────────

  String _extractError(http.Response resp) {
    try {
      final j = jsonDecode(resp.body) as Map<String, dynamic>;
      final err = j['error'] ?? j['title'] ?? j['message'];
      if (err is String) return err;
      return 'HTTP ${resp.statusCode}';
    } catch (_) {
      return 'HTTP ${resp.statusCode}';
    }
  }

  /// API DTO -> local FoodItem. Serving and nutrition keys match exactly.
  FoodItem _foodItemFromDto(Map<String, dynamic> j) {
    final n = (j['nutrition'] as Map<String, dynamic>?) ?? const {};
    return FoodItem(
      id: (j['clientId'] as String?) ?? (j['id'] as String),
      name: j['name'] as String? ?? '',
      brand: j['brand'] as String? ?? '',
      servingSize: (j['servingSize'] as num?)?.toDouble() ?? 1.0,
      servingUnit: j['servingUnit'] as String? ?? 'serving',
      createdAt: DateTime.tryParse(j['createdAt'] as String? ?? '')
              ?.toLocal() ??
          DateTime.now(),
      nutrition: NutritionFacts(
        calories: (n['calories'] as num?)?.toDouble(),
        totalFatG: (n['totalFatG'] as num?)?.toDouble(),
        saturatedFatG: (n['saturatedFatG'] as num?)?.toDouble(),
        transFatG: (n['transFatG'] as num?)?.toDouble(),
        polyunsaturatedFatG: (n['polyFatG'] as num?)?.toDouble(),
        monounsaturatedFatG: (n['monoFatG'] as num?)?.toDouble(),
        cholesterolMg: (n['cholesterolMg'] as num?)?.toDouble(),
        sodiumMg: (n['sodiumMg'] as num?)?.toDouble(),
        totalCarbsG: (n['totalCarbsG'] as num?)?.toDouble(),
        dietaryFiberG: (n['fiberG'] as num?)?.toDouble(),
        totalSugarsG: (n['totalSugarsG'] as num?)?.toDouble(),
        addedSugarsG: (n['addedSugarsG'] as num?)?.toDouble(),
        proteinG: (n['proteinG'] as num?)?.toDouble(),
        vitaminDPct: (n['vitDPct'] as num?)?.toDouble(),
        vitaminCPct: (n['vitCPct'] as num?)?.toDouble(),
        vitaminB6Pct: (n['vitB6Pct'] as num?)?.toDouble(),
        vitaminAPct: (n['vitAPct'] as num?)?.toDouble(),
        vitaminB12Pct: (n['vitB12Pct'] as num?)?.toDouble(),
        vitaminEPct: (n['vitEPct'] as num?)?.toDouble(),
        vitaminKPct: (n['vitKPct'] as num?)?.toDouble(),
        calciumMg: (n['calciumMg'] as num?)?.toDouble(),
        ironMg: (n['ironMg'] as num?)?.toDouble(),
        potassiumMg: (n['potassiumMg'] as num?)?.toDouble(),
        magnesiumMg: (n['magnesiumMg'] as num?)?.toDouble(),
        zincMg: (n['zincMg'] as num?)?.toDouble(),
        phosphorusMg: (n['phosphorusMg'] as num?)?.toDouble(),
        glutenFree: (n['glutenFree'] as bool?) ?? false,
        dairyFree: (n['dairyFree'] as bool?) ?? false,
        vegan: (n['vegan'] as bool?) ?? false,
        vegetarian: (n['vegetarian'] as bool?) ?? false,
        organic: (n['organic'] as bool?) ?? false,
        customTags: NutritionFacts.customTagsFromWire(n['customTags']),
      ),
    );
  }

  Map<String, dynamic> _foodItemToDto(FoodItem f, {String? clientId}) {
    final n = f.nutrition;
    return {
      'name': f.name,
      'brand': f.brand,
      'servingSize': f.servingSize,
      'servingUnit': f.servingUnit,
      'clientId': clientId,
      'nutrition': {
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
      },
    };
  }
}

/// Mirror of the .NET API's ImportResult DTO.
class RemoteImportResult {
  final int foodItemsImported;
  final int workoutSessionsImported;
  final int exercisesImported;
  final int mealsImported;
  final int skipped;
  final List<String> warnings;
  const RemoteImportResult({
    required this.foodItemsImported,
    required this.workoutSessionsImported,
    required this.exercisesImported,
    required this.mealsImported,
    required this.skipped,
    required this.warnings,
  });
  factory RemoteImportResult.fromJson(Map<String, dynamic> j) =>
      RemoteImportResult(
        foodItemsImported: (j['foodItemsImported'] as num?)?.toInt() ?? 0,
        workoutSessionsImported:
            (j['workoutSessionsImported'] as num?)?.toInt() ?? 0,
        exercisesImported: (j['exercisesImported'] as num?)?.toInt() ?? 0,
        mealsImported: (j['mealsImported'] as num?)?.toInt() ?? 0,
        skipped: (j['skipped'] as num?)?.toInt() ?? 0,
        warnings: (j['warnings'] as List<dynamic>?)
                ?.whereType<String>()
                .toList() ??
            const [],
      );
}
