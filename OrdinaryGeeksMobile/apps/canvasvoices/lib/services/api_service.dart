import 'dart:convert';
import 'package:http/http.dart' as http;
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart' as og;
import '../config.dart';
import '../models/canvas_models.dart';

/// Thin wrapper over the unified backend's `/api/canvasvoices/*` endpoints.
/// Uses the shared `og.AuthClient` for session storage so a sign-in here
/// is picked up by other OrdinaryGeeks apps (and vice versa).
class ApiService {
  ApiService() : _auth = og.AuthClient(baseUrl: AppConfig.apiBaseUrl);

  final og.AuthClient _auth;

  og.AuthClient get auth => _auth;
  String get _base => AppConfig.apiBaseUrl;

  Future<og.AuthSession?> restore() => _auth.restore();
  Future<og.AuthSession> login(String email, String password) =>
      _auth.login(email, password);
  // Opt the user into the canvasvoices section so the server seeds any
  // section-side profile rows (currently nothing — but the hook is here
  // so adding e.g. an onboarding flag later is a one-line change).
  Future<og.AuthSession> register({
    required String email,
    required String password,
    required String displayName,
  }) =>
      _auth.register(
        email: email,
        password: password,
        displayName: displayName,
        sections: const ['canvasvoices'],
      );
  Future<void> signOut() => _auth.signOut();

  Map<String, String> get _headers => {
        'Content-Type': 'application/json',
        if (_auth.current != null)
          'Authorization': 'Bearer ${_auth.current!.accessToken}',
      };

  Future<List<Group>> listGroups({bool onlyMine = false}) async {
    final res = await http.get(
      Uri.parse('$_base/api/canvasvoices/groups?onlyMine=$onlyMine'),
      headers: _headers,
    );
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((j) => Group.fromJson(j as Map<String, dynamic>))
        .toList();
  }

  Future<Group> getGroup(String id) async {
    final res = await http.get(
      Uri.parse('$_base/api/canvasvoices/groups/$id'),
      headers: _headers,
    );
    _ensureOk(res);
    return Group.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<Group> createGroup(
      {required String name, required String description, required String visibility}) async {
    final res = await http.post(
      Uri.parse('$_base/api/canvasvoices/groups'),
      headers: _headers,
      body: jsonEncode({'name': name, 'description': description, 'visibility': visibility}),
    );
    _ensureOk(res);
    return Group.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<Group> joinByCode(String code) async {
    final res = await http.post(
      Uri.parse('$_base/api/canvasvoices/groups/join'),
      headers: _headers,
      body: jsonEncode({'inviteCode': code}),
    );
    _ensureOk(res);
    return Group.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<List<CvLocation>> listLocations(String groupId) async {
    final res = await http.get(
      Uri.parse('$_base/api/canvasvoices/groups/$groupId/locations'),
      headers: _headers,
    );
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((j) => CvLocation.fromJson(j as Map<String, dynamic>))
        .toList();
  }

  Future<CvLocation> createLocation(
      String groupId, {
        required String name,
        required String address,
        required double latitude,
        required double longitude,
        String notes = '',
      }) async {
    final res = await http.post(
      Uri.parse('$_base/api/canvasvoices/groups/$groupId/locations'),
      headers: _headers,
      body: jsonEncode({
        'name': name,
        'address': address,
        'latitude': latitude,
        'longitude': longitude,
        'notes': notes,
      }),
    );
    _ensureOk(res);
    return CvLocation.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<List<CvEvent>> listEvents(String groupId, {String? status}) async {
    final qp = status == null ? '' : '?status=$status';
    final res = await http.get(
      Uri.parse('$_base/api/canvasvoices/groups/$groupId/events$qp'),
      headers: _headers,
    );
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((j) => CvEvent.fromJson(j as Map<String, dynamic>))
        .toList();
  }

  Future<CvEvent> proposeEvent(
      String groupId, {
        required String locationId,
        required String title,
        required String description,
        required DateTime occurredAt,
      }) async {
    final res = await http.post(
      Uri.parse('$_base/api/canvasvoices/groups/$groupId/events'),
      headers: _headers,
      body: jsonEncode({
        'locationId': locationId,
        'title': title,
        'description': description,
        'occurredAt': occurredAt.toUtc().toIso8601String(),
      }),
    );
    _ensureOk(res);
    return CvEvent.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<CvEvent> decideEvent(
      String groupId, String eventId,
      {required String decision, String? note}) async {
    final res = await http.post(
      Uri.parse('$_base/api/canvasvoices/groups/$groupId/events/$eventId/decide'),
      headers: _headers,
      body: jsonEncode({'decision': decision, 'note': note}),
    );
    _ensureOk(res);
    return CvEvent.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  Future<List<CheckIn>> myCheckIns({String? groupId}) async {
    final qp = groupId == null ? '' : '?groupId=$groupId';
    final res = await http.get(
      Uri.parse('$_base/api/canvasvoices/checkins/mine$qp'),
      headers: _headers,
    );
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((j) => CheckIn.fromJson(j as Map<String, dynamic>))
        .toList();
  }

  Future<CheckIn> createCheckIn({
    String? groupId,
    required double latitude,
    required double longitude,
    String notes = '',
  }) async {
    final res = await http.post(
      Uri.parse('$_base/api/canvasvoices/checkins'),
      headers: _headers,
      body: jsonEncode({
        'groupId': groupId,
        'latitude': latitude,
        'longitude': longitude,
        'notes': notes,
      }),
    );
    _ensureOk(res);
    return CheckIn.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }

  /// GET /api/canvasvoices/backup — every check-in for the signed-in
  /// user, as one JSON envelope. Used by the "Download from cloud" flow
  /// to save a personal copy to disk.
  Future<Map<String, dynamic>> exportBackup() async {
    final res = await http.get(
      Uri.parse('$_base/api/canvasvoices/backup'),
      headers: _headers,
    );
    _ensureOk(res);
    return jsonDecode(res.body) as Map<String, dynamic>;
  }

  void _ensureOk(http.Response res) {
    if (res.statusCode >= 400) {
      // Surface the server's JSON message when one is present — easier
      // to debug than a bare status code.
      String? message;
      try {
        final body = jsonDecode(res.body);
        if (body is Map && body['message'] is String) {
          message = body['message'] as String;
        }
      } catch (_) {}
      throw Exception('HTTP ${res.statusCode}: ${message ?? res.body}');
    }
  }
}
