import 'dart:convert';
import 'package:http/http.dart' as http;
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart' as og;
import '../config.dart';
import '../models/nutrition_models.dart';

/// Wardrobe's API surface. Auth is delegated to the shared [og.AuthClient]
/// so a sign-in here lands in `ordinarygeeks.auth` secure-storage and is
/// picked up by sibling apps (TLife, PriceProof, CanvasVoices) on next
/// launch. Nutrition CRUD calls keep the original method shapes so the
/// provider doesn't need to change beyond auth wiring.
///
/// <para>
/// Base URL comes from [AppConfig.apiBaseUrl] (was a placeholder constant
/// before this round). The nutrition-data endpoints don't exist on the
/// unified backend yet — they'd 404 today — but the auth path is the
/// thing the SSO follow-up is closing; data-endpoint consolidation is a
/// separate follow-up.
/// </para>
class ApiService {
  ApiService() : _authClient = og.AuthClient(baseUrl: AppConfig.apiBaseUrl);

  final og.AuthClient _authClient;
  AuthSession? _session;

  String get _base => AppConfig.apiBaseUrl;

  og.AuthClient get authClient => _authClient;
  AuthSession? get session => _session;
  bool get isLoggedIn => _session != null;
  bool get isAdmin => _session?.isAdmin ?? false;

  Map<String, String> get _headers => {
    'Content-Type': 'application/json',
    if (_session != null) 'Authorization': 'Bearer ${_session!.token}',
  };

  /// Pulled out so the provider can call it during init() — checks the
  /// shared `ordinarygeeks.auth` secure-storage and, if present, populates
  /// the local [_session] mirror in the legacy shape.
  Future<AuthSession?> restoreSharedSession() async {
    final shared = await _authClient.restore();
    if (shared == null) return null;
    _session = _sessionFromShared(shared);
    return _session;
  }

  /// Legacy callers that already hold an AuthSession (e.g. restored from
  /// the wardrobe-only sqlite table) can rehydrate the in-memory mirror
  /// without round-tripping the shared store.
  void setSession(AuthSession s) {
    _session = s;
  }

  Future<void> logout() async {
    _session = null;
    await _authClient.signOut();
  }

  // ─── Auth ───

  /// Username argument is preserved on the legacy method signature so
  /// `auth_screen.dart` compiles without churn. The unified
  /// `/api/auth/register` takes `displayName`, so the username param is
  /// threaded through there. Opts the user into the `wardrobe` section
  /// so any future server-side wardrobe profile gets seeded.
  Future<AuthSession> register(String username, String email, String password) async {
    final shared = await _authClient.register(
      email: email,
      password: password,
      displayName: username,
      sections: const ['wardrobe'],
    );
    _session = _sessionFromShared(shared);
    return _session!;
  }

  Future<AuthSession> login(String email, String password) async {
    final shared = await _authClient.login(email, password);
    _session = _sessionFromShared(shared);
    return _session!;
  }

  /// Bridges the shared session shape to the wardrobe-local
  /// [AuthSession] DTO that the rest of the app already reads.
  AuthSession _sessionFromShared(og.AuthSession s) => AuthSession(
        userId: s.user.id,
        username: s.user.displayName.isNotEmpty ? s.user.displayName : s.user.email,
        token: s.accessToken,
        isAdmin: s.user.roles.contains('Admin'),
        expiresAt: s.expiresAt,
      );

  // ─── My Items ───

  Future<List<NutritionItem>> getMyItems() async {
    final res = await http.get(
      Uri.parse('$_base/api/nutrition/my'),
      headers: _headers,
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
    final list = jsonDecode(res.body) as List;
    return list.map((m) => NutritionItem.fromMap(m)).toList();
  }

  Future<NutritionItem> createItem(NutritionItem item) async {
    final res = await http.post(
      Uri.parse('$_base/api/nutrition'),
      headers: _headers,
      body: jsonEncode(item.toApiJson()),
    );
    if (res.statusCode != 201 && res.statusCode != 200)
      throw ApiException(_parseError(res));
    return NutritionItem.fromMap(jsonDecode(res.body));
  }

  Future<NutritionItem> updateItem(int id, NutritionItem item) async {
    final body = item.toApiJson();
    body['id'] = id;
    final res = await http.put(
      Uri.parse('$_base/api/nutrition/$id'),
      headers: _headers,
      body: jsonEncode(body),
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
    return NutritionItem.fromMap(jsonDecode(res.body));
  }

  Future<void> deleteItem(int id) async {
    final res = await http.delete(
      Uri.parse('$_base/api/nutrition/$id'),
      headers: _headers,
    );
    if (res.statusCode != 204 && res.statusCode != 200)
      throw ApiException(_parseError(res));
  }

  // ─── Approved (curated) list ───

  Future<List<NutritionItem>> getApprovedItems({
    String? search, int page = 1, int pageSize = 20,
  }) async {
    final params = <String, String>{
      'page': '$page',
      'pageSize': '$pageSize',
      if (search != null && search.isNotEmpty) 'search': search,
    };
    final res = await http.get(
      Uri.parse('$_base/api/nutrition/approved')
          .replace(queryParameters: params),
      headers: _headers,
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
    final data = jsonDecode(res.body);
    return (data['items'] as List).map((m) => NutritionItem.fromMap(m)).toList();
  }

  // ─── Community (all public) list ───

  Future<List<NutritionItem>> getCommunityItems({
    String? search, int page = 1, int pageSize = 20, String sort = 'score',
  }) async {
    final params = <String, String>{
      'page': '$page',
      'pageSize': '$pageSize',
      'sort': sort,
      if (search != null && search.isNotEmpty) 'search': search,
    };
    final res = await http.get(
      Uri.parse('$_base/api/nutrition/community')
          .replace(queryParameters: params),
      headers: _headers,
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
    final data = jsonDecode(res.body);
    return (data['items'] as List).map((m) => NutritionItem.fromMap(m)).toList();
  }

  // ─── User items ───

  Future<List<NutritionItem>> getUserItems(int userId) async {
    final res = await http.get(
      Uri.parse('$_base/api/nutrition/user/$userId'),
      headers: _headers,
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
    final list = jsonDecode(res.body) as List;
    return list.map((m) => NutritionItem.fromMap(m)).toList();
  }

  // ─── User list search ───

  Future<List<UserListSummary>> searchUsers({
    String? search, int page = 1, int pageSize = 20, String sort = 'rating',
  }) async {
    final params = <String, String>{
      'page': '$page',
      'pageSize': '$pageSize',
      'sort': sort,
      if (search != null && search.isNotEmpty) 'search': search,
    };
    final res = await http.get(
      Uri.parse('$_base/api/nutrition/users')
          .replace(queryParameters: params),
      headers: _headers,
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
    final data = jsonDecode(res.body);
    return (data['items'] as List)
        .map((m) => UserListSummary.fromMap(m))
        .toList();
  }

  // ─── Download (copy items to my list) ───

  Future<List<NutritionItem>> downloadItems(List<int> itemIds) async {
    final res = await http.post(
      Uri.parse('$_base/api/nutrition/download'),
      headers: _headers,
      body: jsonEncode(itemIds),
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
    final list = jsonDecode(res.body) as List;
    return list.map((m) => NutritionItem.fromMap(m)).toList();
  }

  // ─── Voting ───

  Future<void> vote(int nutritionItemId, int value) async {
    final res = await http.post(
      Uri.parse('$_base/api/vote'),
      headers: _headers,
      body: jsonEncode({
        'nutritionItemId': nutritionItemId,
        'value': value,
      }),
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
  }

  // ─── Admin ───

  Future<List<NutritionItem>> getPendingReview({int page = 1}) async {
    final res = await http.get(
      Uri.parse('$_base/api/admin/pending?page=$page&pageSize=20'),
      headers: _headers,
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
    final data = jsonDecode(res.body);
    return (data['items'] as List).map((m) => NutritionItem.fromMap(m)).toList();
  }

  Future<void> reviewItem(int itemId, bool approve) async {
    final res = await http.post(
      Uri.parse('$_base/api/admin/review'),
      headers: _headers,
      body: jsonEncode({
        'nutritionItemId': itemId,
        'approve': approve,
      }),
    );
    if (res.statusCode != 200) throw ApiException(_parseError(res));
  }

  // ─── Helpers ───

  String _parseError(http.Response res) {
    try {
      final body = jsonDecode(res.body);
      return body['error'] ?? body['message'] ?? body['title'] ?? 'Request failed (${res.statusCode})';
    } catch (_) {
      return 'Request failed (${res.statusCode})';
    }
  }
}

class ApiException implements Exception {
  final String message;
  ApiException(this.message);
  @override
  String toString() => message;
}
