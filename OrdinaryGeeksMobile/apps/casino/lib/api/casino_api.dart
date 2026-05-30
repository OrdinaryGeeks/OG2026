// Mobile API client for the Casino section. Targets /api/casino/* on the
// backend. Auth token comes from the shared OG auth state via a [TokenProvider]
// closure, read fresh on every request. OG_API_BASE is passed at build time
// (default http://10.0.2.2:5080 — the Android emulator's loopback to the host).

import 'dart:convert';
import 'package:http/http.dart' as http;

import '../models/models.dart';

typedef TokenProvider = Future<String?> Function();

class CasinoApiException implements Exception {
  CasinoApiException(this.statusCode, this.message);
  final int statusCode;
  final String message;
  @override
  String toString() => 'CasinoApiException($statusCode): $message';
}

class CasinoApi {
  CasinoApi({required this.baseUrl, required this.tokenProvider});

  final String baseUrl;
  final TokenProvider tokenProvider;

  Future<Map<String, String>> _headers() async {
    final token = await tokenProvider();
    if (token == null || token.isEmpty) {
      throw CasinoApiException(401, 'Not signed in.');
    }
    return {
      'Content-Type': 'application/json',
      'Authorization': 'Bearer $token',
    };
  }

  Uri _u(String path, [Map<String, String>? query]) =>
      Uri.parse('$baseUrl$path').replace(queryParameters: query);

  Never _throw(http.Response res) {
    String? apiError;
    try {
      final body = jsonDecode(res.body);
      if (body is Map && body['error'] is String) apiError = body['error'] as String;
    } catch (_) {}
    throw CasinoApiException(res.statusCode, apiError ?? 'Server error (${res.statusCode}).');
  }

  dynamic _ok(http.Response res) {
    if (res.statusCode >= 200 && res.statusCode < 300) {
      if (res.body.isEmpty) return null;
      return jsonDecode(res.body);
    }
    _throw(res);
  }

  // ── Backup / data takeout ────────────────────────────────────────────────

  /// GET /api/casino/backup — every session + event for the signed-in
  /// user, as a single JSON envelope. Used by the mobile "Download from
  /// cloud" flow to persist a personal copy to disk.
  Future<Map<String, dynamic>> exportBackup() async {
    final res = await http.get(_u('/api/casino/backup'), headers: await _headers());
    return _ok(res) as Map<String, dynamic>;
  }

  // ── Sessions ──────────────────────────────────────────────────────────────

  Future<SessionSummary> startSession({
    required String casinoName,
    required double buyIn,
    String? primaryGame,
    String? notes,
  }) async {
    final res = await http.post(_u('/api/casino/sessions'),
        headers: await _headers(),
        body: jsonEncode({
          'casinoName': casinoName,
          'buyIn': buyIn,
          if (primaryGame != null) 'primaryGame': primaryGame,
          if (notes != null) 'notes': notes,
        }));
    return SessionSummary.fromJson(_ok(res) as Map<String, dynamic>);
  }

  Future<List<SessionSummary>> listSessions({String? status, int limit = 100}) async {
    final res = await http.get(
        _u('/api/casino/sessions', {
          if (status != null) 'status': status,
          'limit': '$limit',
        }),
        headers: await _headers());
    final list = (_ok(res) as List).cast<Map<String, dynamic>>();
    return list.map(SessionSummary.fromJson).toList();
  }

  Future<SessionDetail> getSession(String id) async {
    final res = await http.get(_u('/api/casino/sessions/$id'), headers: await _headers());
    return SessionDetail.fromJson(_ok(res) as Map<String, dynamic>);
  }

  Future<SessionSummary> closeSession(String id, double cashOut) async {
    final res = await http.post(_u('/api/casino/sessions/$id/close'),
        headers: await _headers(), body: jsonEncode({'cashOut': cashOut}));
    return SessionSummary.fromJson(_ok(res) as Map<String, dynamic>);
  }

  Future<void> deleteSession(String id) async {
    final res = await http.delete(_u('/api/casino/sessions/$id'), headers: await _headers());
    _ok(res);
  }

  // ── Events ──────────────────────────────────────────────────────────────

  Future<EventDto> addEvent(
    String sessionId, {
    required String game,
    required double amount,
    int points = 0,
    String? note,
    DateTime? at,
  }) async {
    final res = await http.post(_u('/api/casino/sessions/$sessionId/events'),
        headers: await _headers(),
        body: jsonEncode({
          'game': game,
          'amount': amount,
          'points': points,
          if (note != null) 'note': note,
          if (at != null) 'at': at.toUtc().toIso8601String(),
        }));
    return EventDto.fromJson(_ok(res) as Map<String, dynamic>);
  }

  Future<void> deleteEvent(String sessionId, String eventId) async {
    final res = await http.delete(_u('/api/casino/sessions/$sessionId/events/$eventId'),
        headers: await _headers());
    _ok(res);
  }

  // ── Stats ──────────────────────────────────────────────────────────────

  Future<StatsResponse> getStats() async {
    final res = await http.get(_u('/api/casino/stats'), headers: await _headers());
    return StatsResponse.fromJson(_ok(res) as Map<String, dynamic>);
  }
}
