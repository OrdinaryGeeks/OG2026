import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/models.dart';
import '../services/auth_store.dart';

/// REST client for the GrillCook section. Same conventions as the Budget
/// mobile client — bearer token from the shared AuthStore, base URL via
/// `--dart-define=OG_API_BASE=...`.
///
/// Unlike Budget, NO encryption layer — cooking data is server-readable
/// per the user's decision.
class GrillCookApi {
  GrillCookApi({required this.baseUrl, required this.auth});

  final String    baseUrl;
  final AuthStore auth;

  Future<Map<String, String>> _headers({bool withBody = false}) async {
    final token = await auth.getAccessToken();
    if (token == null) {
      throw const GrillCookApiException(401, 'Not signed in.');
    }
    return {
      'Authorization': 'Bearer $token',
      if (withBody) 'Content-Type': 'application/json',
    };
  }

  // ── Knowledge ──────────────────────────────────────────────────────────

  Future<List<KnowledgeEntry>> listKnowledge({
    String? food,
    CookingMethod? method,
    KnowledgeSource? source,
  }) async {
    final qp = <String, String>{
      if (food != null && food.isNotEmpty) 'food': food,
      if (method != null)                  'method': cookingMethodToWire(method),
      if (source != null)                  'source': source.name,
    };
    final uri = Uri.parse('$baseUrl/api/grillcook/knowledge').replace(queryParameters: qp.isEmpty ? null : qp);
    final res = await http.get(uri, headers: await _headers());
    _check(res);
    final list = jsonDecode(res.body) as List;
    return list.whereType<Map>()
      .map((j) => KnowledgeEntry.fromJson(Map<String, dynamic>.from(j)))
      .toList();
  }

  Future<KnowledgeEntry> createKnowledge(KnowledgeWriteRequest req) async {
    final res = await http.post(
      Uri.parse('$baseUrl/api/grillcook/knowledge'),
      headers: await _headers(withBody: true),
      body: jsonEncode(req.toJson()),
    );
    _check(res, expected: 201);
    return KnowledgeEntry.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<KnowledgeEntry> updateKnowledge(String id, KnowledgeWriteRequest req) async {
    final res = await http.put(
      Uri.parse('$baseUrl/api/grillcook/knowledge/$id'),
      headers: await _headers(withBody: true),
      body: jsonEncode(req.toJson()),
    );
    _check(res);
    return KnowledgeEntry.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<void> deleteKnowledge(String id) async {
    final res = await http.delete(
      Uri.parse('$baseUrl/api/grillcook/knowledge/$id'),
      headers: await _headers(),
    );
    _check(res, expected: 204);
  }

  // ── Sessions ───────────────────────────────────────────────────────────

  Future<List<CookSession>> listSessions({bool active = false, int limit = 50}) async {
    final qp = <String, String>{
      if (active) 'active': 'true',
      'limit': '$limit',
    };
    final uri = Uri.parse('$baseUrl/api/grillcook/sessions').replace(queryParameters: qp);
    final res = await http.get(uri, headers: await _headers());
    _check(res);
    final list = jsonDecode(res.body) as List;
    return list.whereType<Map>()
      .map((j) => CookSession.fromJson(Map<String, dynamic>.from(j)))
      .toList();
  }

  Future<CookSession> getSession(String id) async {
    final res = await http.get(
      Uri.parse('$baseUrl/api/grillcook/sessions/$id'),
      headers: await _headers(),
    );
    _check(res);
    return CookSession.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<CookSession> startSession(StartCookSessionRequest req) async {
    final res = await http.post(
      Uri.parse('$baseUrl/api/grillcook/sessions'),
      headers: await _headers(withBody: true),
      body: jsonEncode(req.toJson()),
    );
    _check(res, expected: 201);
    return CookSession.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<CookSession> patchSession(String id, UpdateCookSessionRequest req) async {
    final res = await http.patch(
      Uri.parse('$baseUrl/api/grillcook/sessions/$id'),
      headers: await _headers(withBody: true),
      body: jsonEncode(req.toJson()),
    );
    _check(res);
    return CookSession.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<CookSession> endSession(String id, EndCookSessionRequest req) async {
    // Path-segmented POST per the backend's IIS WebDAV workaround.
    final res = await http.post(
      Uri.parse('$baseUrl/api/grillcook/sessions/$id/end'),
      headers: await _headers(withBody: true),
      body: jsonEncode(req.toJson()),
    );
    _check(res);
    return CookSession.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<void> deleteSession(String id) async {
    final res = await http.delete(
      Uri.parse('$baseUrl/api/grillcook/sessions/$id'),
      headers: await _headers(),
    );
    _check(res, expected: 204);
  }

  // ── Error handling ─────────────────────────────────────────────────────

  void _check(http.Response res, {int expected = 200}) {
    if (res.statusCode == expected) return;
    String? apiError;
    try {
      final body = jsonDecode(res.body);
      if (body is Map && body['error'] is String) apiError = body['error'] as String;
    } catch (_) {}
    throw GrillCookApiException(res.statusCode, apiError ?? _statusMessage(res.statusCode));
  }

  String _statusMessage(int code) {
    switch (code) {
      case 401: return 'Sign-in expired. Please log in again.';
      case 403: return 'You can only edit your own cards.';
      case 404: return 'Not found.';
      case 409: return 'Conflict — another change happened first. Refresh and try again.';
      default:  return 'Server error ($code).';
    }
  }
}

class GrillCookApiException implements Exception {
  const GrillCookApiException(this.statusCode, this.message);
  final int statusCode;
  final String message;
  @override
  String toString() => 'GrillCookApiException($statusCode): $message';
}
