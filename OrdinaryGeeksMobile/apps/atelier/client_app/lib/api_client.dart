import 'dart:async';
import 'dart:convert';
import 'package:http/http.dart' as http;
import 'api_models.dart';

class ApiException implements Exception {
  final int statusCode;
  final String message;
  ApiException(this.statusCode, this.message);
  @override
  String toString() => 'ApiException($statusCode): $message';
}

/// Storage interface so the API client doesn't depend on shared_preferences directly.
/// Each app passes in its own implementation (e.g. shared_preferences-backed).
abstract class TokenStore {
  Future<String?> readAccessToken();
  Future<String?> readRefreshToken();
  Future<DateTime?> readAccessExpires();
  Future<DateTime?> readRefreshExpires();
  Future<AuthUser?> readUser();

  Future<void> writeSession(AuthResult result);
  Future<void> clear();
}

/// In-memory store, fine as a fallback or for tests.
class InMemoryTokenStore implements TokenStore {
  String? _access;
  String? _refresh;
  DateTime? _accessExp;
  DateTime? _refreshExp;
  AuthUser? _user;

  @override
  Future<String?> readAccessToken() async => _access;
  @override
  Future<String?> readRefreshToken() async => _refresh;
  @override
  Future<DateTime?> readAccessExpires() async => _accessExp;
  @override
  Future<DateTime?> readRefreshExpires() async => _refreshExp;
  @override
  Future<AuthUser?> readUser() async => _user;

  @override
  Future<void> writeSession(AuthResult r) async {
    _access = r.accessToken;
    _refresh = r.refreshToken;
    _accessExp = r.accessExpiresAt;
    _refreshExp = r.refreshExpiresAt;
    _user = r.user;
  }

  @override
  Future<void> clear() async {
    _access = _refresh = null;
    _accessExp = _refreshExp = null;
    _user = null;
  }
}

class AtelierApi {
  final String baseUrl;
  final TokenStore tokens;
  final http.Client _client;

  /// Called when a refresh attempt fails — the app should send the user back to login.
  void Function()? onAuthLost;

  Future<void>? _refreshing; // de-dup concurrent refresh attempts

  AtelierApi({
    required this.baseUrl,
    TokenStore? tokens,
    http.Client? client,
    this.onAuthLost,
  })  : tokens = tokens ?? InMemoryTokenStore(),
        _client = client ?? http.Client();

  // ─── Session helpers ──────────────────────────────────────
  Future<bool> hasSession() async {
    final t = await tokens.readRefreshToken();
    final exp = await tokens.readRefreshExpires();
    return t != null && exp != null && exp.isAfter(DateTime.now().toUtc());
  }

  Future<AuthUser?> currentUser() => tokens.readUser();

  // ─── HTTP plumbing ────────────────────────────────────────
  Uri _uri(String path, [Map<String, String>? query]) {
    final cleanBase = baseUrl.endsWith('/')
        ? baseUrl.substring(0, baseUrl.length - 1)
        : baseUrl;
    return Uri.parse('$cleanBase$path').replace(queryParameters: query);
  }

  Future<Map<String, String>> _headers({bool jsonBody = false}) async {
    final t = await tokens.readAccessToken();
    return {
      if (jsonBody) 'Content-Type': 'application/json',
      if (t != null) 'Authorization': 'Bearer $t',
    };
  }

  Future<dynamic> _send(
    Future<http.Response> Function() request, {
    bool retried = false,
  }) async {
    final resp = await request();
    if (resp.statusCode == 401 && !retried && await _attemptRefresh()) {
      return _send(request, retried: true);
    }
    return _decode(resp);
  }

  Future<bool> _attemptRefresh() async {
    final existing = _refreshing;
    if (existing != null) {
      await existing;
      final t = await tokens.readAccessToken();
      return t != null;
    }

    final completer = Completer<void>();
    _refreshing = completer.future;
    try {
      final refresh = await tokens.readRefreshToken();
      if (refresh == null) return false;
      final r = await _client.post(
        _uri('/api/auth/refresh'),
        headers: const {'Content-Type': 'application/json'},
        body: jsonEncode({'refreshToken': refresh}),
      );
      if (r.statusCode < 200 || r.statusCode >= 300) {
        await tokens.clear();
        onAuthLost?.call();
        return false;
      }
      final parsed = AuthResult.fromJson(
          jsonDecode(r.body) as Map<String, dynamic>);
      await tokens.writeSession(parsed);
      return true;
    } catch (_) {
      await tokens.clear();
      onAuthLost?.call();
      return false;
    } finally {
      completer.complete();
      _refreshing = null;
    }
  }

  dynamic _decode(http.Response r) {
    if (r.statusCode >= 200 && r.statusCode < 300) {
      if (r.body.isEmpty) return null;
      return jsonDecode(r.body);
    }
    String message;
    try {
      message =
          (jsonDecode(r.body) as Map<String, dynamic>)['error']?.toString() ??
              r.body;
    } catch (_) {
      message = r.body;
    }
    throw ApiException(r.statusCode, message);
  }

  Future<dynamic> _get(String path, [Map<String, String>? query]) =>
      _send(() async => _client.get(_uri(path, query), headers: await _headers()));

  Future<dynamic> _post(String path, Map<String, dynamic>? body) =>
      _send(() async => _client.post(
            _uri(path),
            headers: await _headers(jsonBody: true),
            body: jsonEncode(body ?? const {}),
          ));

  Future<dynamic> _delete(String path) =>
      _send(() async => _client.delete(_uri(path), headers: await _headers()));

  // ─── Auth ─────────────────────────────────────────────────
  Future<AuthResult> register({
    required String email,
    required String displayName,
    required String password,
    String role = 'client',
  }) async {
    // Bypass auth — call directly without _send wrapping.
    final r = await _client.post(
      _uri('/api/auth/register'),
      headers: const {'Content-Type': 'application/json'},
      body: jsonEncode({
        'email': email,
        'displayName': displayName,
        'password': password,
        'role': role,
      }),
    );
    final j = _decode(r) as Map<String, dynamic>;
    final result = AuthResult.fromJson(j);
    await tokens.writeSession(result);
    return result;
  }

  Future<AuthResult> login(String email, String password) async {
    final r = await _client.post(
      _uri('/api/auth/login'),
      headers: const {'Content-Type': 'application/json'},
      body: jsonEncode({'email': email, 'password': password}),
    );
    final j = _decode(r) as Map<String, dynamic>;
    final result = AuthResult.fromJson(j);
    await tokens.writeSession(result);
    return result;
  }

  Future<void> logout() async {
    final refresh = await tokens.readRefreshToken();
    if (refresh != null) {
      try {
        await _client.post(
          _uri('/api/auth/logout'),
          headers: const {'Content-Type': 'application/json'},
          body: jsonEncode({'refreshToken': refresh}),
        );
      } catch (_) {/* best effort */}
    }
    await tokens.clear();
  }

  Future<AuthUser?> me() async {
    try {
      final j = await _get('/api/me');
      return AuthUser.fromJson(j as Map<String, dynamic>);
    } on ApiException catch (e) {
      if (e.statusCode == 401) return null;
      rethrow;
    }
  }

  // ─── Devices ──────────────────────────────────────────────
  Future<void> registerDevice({required String fcmToken, required String platform}) async {
    await _post('/api/atelier/devices', {'fcmToken': fcmToken, 'platform': platform});
  }

  Future<void> unregisterDevice(String fcmToken) async {
    await _delete('/api/atelier/devices/${Uri.encodeComponent(fcmToken)}');
  }

  // ─── Vendors ──────────────────────────────────────────────
  Future<List<Vendor>> listVendors({String? query}) async {
    final j = await _get('/api/atelier/vendors', query == null ? null : {'q': query});
    return (j as List).map((e) => Vendor.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Vendor> getVendor(String id) async {
    final j = await _get('/api/atelier/vendors/$id');
    return Vendor.fromJson(j as Map<String, dynamic>);
  }

  /// GET /api/vendors/mine — vendors owned by the current user.
  Future<List<Vendor>> myVendors() async {
    final j = await _get('/api/atelier/vendors/mine');
    return (j as List)
        .map((e) => Vendor.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  // ─── Availability ─────────────────────────────────────────
  Future<List<AvailabilityDay>> availability({
    required String vendorId,
    required String serviceId,
    DateTime? from,
    DateTime? to,
  }) async {
    String fmt(DateTime d) =>
        '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';
    final params = <String, String>{'serviceId': serviceId};
    if (from != null) params['from'] = fmt(from);
    if (to != null) params['to'] = fmt(to);
    final j = await _get('/api/atelier/vendors/$vendorId/availability', params);
    return (j as List)
        .map((e) => AvailabilityDay.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  // ─── Vendor schedule (vendor-side) ────────────────────────
  Future<List<ScheduleRule>> listSchedule(String vendorId) async {
    final j = await _get('/api/atelier/vendors/$vendorId/schedule');
    return (j as List)
        .map((e) => ScheduleRule.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<ScheduleRule> addScheduleRule({
    required String vendorId,
    required int dayOfWeek,
    required int startMinute,
    required int endMinute,
    int slotMinutes = 30,
  }) async {
    final j = await _post('/api/atelier/vendors/$vendorId/schedule', {
      'dayOfWeek': dayOfWeek,
      'startMinute': startMinute,
      'endMinute': endMinute,
      'slotMinutes': slotMinutes,
    });
    return ScheduleRule.fromJson(j as Map<String, dynamic>);
  }

  Future<void> deleteScheduleRule(String vendorId, String ruleId) async {
    await _delete('/api/atelier/vendors/$vendorId/schedule/$ruleId');
  }

  Future<List<TimeOff>> listTimeOff(String vendorId) async {
    final j = await _get('/api/atelier/vendors/$vendorId/time-off');
    return (j as List)
        .map((e) => TimeOff.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<TimeOff> addTimeOff({
    required String vendorId,
    required DateTime startsAtUtc,
    required DateTime endsAtUtc,
    String? reason,
  }) async {
    final j = await _post('/api/atelier/vendors/$vendorId/time-off', {
      'startsAt': startsAtUtc.toUtc().toIso8601String(),
      'endsAt': endsAtUtc.toUtc().toIso8601String(),
      if (reason != null) 'reason': reason,
    });
    return TimeOff.fromJson(j as Map<String, dynamic>);
  }

  Future<void> deleteTimeOff(String vendorId, String id) async {
    await _delete('/api/atelier/vendors/$vendorId/time-off/$id');
  }

  // ─── Subscriptions ────────────────────────────────────────
  Future<List<Subscription>> mySubscriptions() async {
    final j = await _get('/api/atelier/subscriptions/mine');
    return (j as List).map((e) => Subscription.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<Subscription>> incomingSubscriptions({String? status}) async {
    final j = await _get(
        '/api/atelier/subscriptions/incoming', status == null ? null : {'status': status});
    return (j as List).map((e) => Subscription.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Subscription> subscribe(String vendorId) async {
    final j = await _post('/api/atelier/subscriptions', {'vendorId': vendorId});
    return Subscription.fromJson(j as Map<String, dynamic>);
  }

  Future<Subscription> decideSubscription(String id, String decision) async {
    final j = await _post('/api/atelier/subscriptions/$id/decide', {'decision': decision});
    return Subscription.fromJson(j as Map<String, dynamic>);
  }

  // ─── Bookings ─────────────────────────────────────────────
  Future<List<Booking>> myBookings({String? status}) async {
    final j = await _get('/api/atelier/bookings/mine',
        status == null ? null : {'status': status});
    return (j as List).map((e) => Booking.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<Booking>> incomingBookings({String? status}) async {
    final j = await _get('/api/atelier/bookings/incoming',
        status == null ? null : {'status': status});
    return (j as List).map((e) => Booking.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Booking> createBooking({
    required String vendorId,
    required String serviceId,
    required DateTime startsAtUtc,
    String? clientNote,
  }) async {
    final j = await _post('/api/atelier/bookings', {
      'vendorId': vendorId,
      'serviceId': serviceId,
      'startsAt': startsAtUtc.toUtc().toIso8601String(),
      if (clientNote != null) 'clientNote': clientNote,
    });
    return Booking.fromJson(j as Map<String, dynamic>);
  }

  Future<Booking> decideBooking({
    required String id,
    required String decision,
    String? vendorNote,
    DateTime? suggestedStartsAt,
  }) async {
    final j = await _post('/api/atelier/bookings/$id/decide', {
      'decision': decision,
      if (vendorNote != null) 'vendorNote': vendorNote,
      if (suggestedStartsAt != null)
        'suggestedStartsAt': suggestedStartsAt.toUtc().toIso8601String(),
    });
    return Booking.fromJson(j as Map<String, dynamic>);
  }

  Future<Booking> cancelBooking(String id) async {
    final j = await _post('/api/atelier/bookings/$id/cancel', null);
    return Booking.fromJson(j as Map<String, dynamic>);
  }

  // ─── Reviews ──────────────────────────────────────────────
  Future<List<Review>> vendorReviews(String vendorId, {int skip = 0, int take = 20}) async {
    final j = await _get('/api/atelier/vendors/$vendorId/reviews', {
      'skip': '$skip',
      'take': '$take',
    });
    return (j as List)
        .map((e) => Review.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<List<Review>> myReviews() async {
    final j = await _get('/api/atelier/reviews/mine');
    return (j as List)
        .map((e) => Review.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  // ─── Backup / data takeout ────────────────────────────────
  /// GET /api/atelier/backup — every booking + review the signed-in user
  /// has, as a single JSON envelope. Stored to disk by the mobile sync
  /// driver so the user has a personal copy / can migrate devices.
  Future<Map<String, dynamic>> exportBackup() async {
    final j = await _get('/api/atelier/backup');
    return j as Map<String, dynamic>;
  }

  Future<Review> createReview({
    required String bookingId,
    required int rating,
    String? body,
  }) async {
    final j = await _post('/api/atelier/reviews', {
      'bookingId': bookingId,
      'rating': rating,
      if (body != null) 'body': body,
    });
    return Review.fromJson(j as Map<String, dynamic>);
  }

  Future<Review> updateReview({
    required String id,
    required int rating,
    String? body,
  }) async {
    final r = await _send(() async => _client.put(
          _uri('/api/atelier/reviews/$id'),
          headers: await _headers(jsonBody: true),
          body: jsonEncode({'rating': rating, if (body != null) 'body': body}),
        ));
    return Review.fromJson(r as Map<String, dynamic>);
  }

  Future<void> deleteReview(String id) => _delete('/api/atelier/reviews/$id');

  Future<VendorRatingSummary> reviewSummary(String vendorId) async {
    final j = await _get('/api/atelier/vendors/$vendorId/reviews/summary');
    return VendorRatingSummary.fromJson(j as Map<String, dynamic>);
  }

  // ─── Calendar feed ────────────────────────────────────────
  Future<CalendarFeed> createCalendarFeed() async {
    final j = await _post('/api/atelier/calendar/feed', const {});
    return CalendarFeed.fromJson(j as Map<String, dynamic>);
  }

  void close() => _client.close();
}
