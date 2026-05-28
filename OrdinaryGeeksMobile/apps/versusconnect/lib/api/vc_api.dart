import 'dart:io';

import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../models/event.dart';
import '../models/friend.dart';
import '../models/geocode.dart';
import '../models/profile.dart';
import '../models/signup.dart';

/// Thin typed wrapper around the shared `ApiClient` that targets the
/// VersusConnect controllers. Each method maps to one HTTP endpoint and
/// returns model objects — view code never touches raw maps.
class VcApi {
  VcApi(this._api);

  final ApiClient _api;

  // Profile -----------------------------------------------------------------
  Future<PlayerProfile> getMe() async {
    final j = await _api.get('/api/versusconnect/profile/me') as Map<String, dynamic>;
    return PlayerProfile.fromJson(j);
  }

  Future<PlayerProfile> updateMe({
    required String displayName,
    String? bio,
    double? homeLatitude,
    double? homeLongitude,
  }) async {
    final j = await _api.put('/api/versusconnect/profile/me', body: {
      'displayName': displayName,
      'bio': bio,
      'homeLatitude': homeLatitude,
      'homeLongitude': homeLongitude,
    }) as Map<String, dynamic>;
    return PlayerProfile.fromJson(j);
  }

  Future<PlayerProfile> setAvatarObjectKey(String objectKey) async {
    final j = await _api.put('/api/versusconnect/profile/me/avatar', body: {
      'objectKey': objectKey,
    }) as Map<String, dynamic>;
    return PlayerProfile.fromJson(j);
  }

  // Avatar upload (R2 presigned, mirrors PriceProof's photo flow) -----------
  Future<({String objectKey, String uploadUrl, String publicUrl})> requestAvatarUpload({
    required String contentType,
    String? extension,
  }) async {
    final j = await _api.post('/api/versusconnect/avatars/upload-url', body: {
      'contentType': contentType,
      'extension': ?extension,
    }) as Map<String, dynamic>;
    return (
      objectKey: j['objectKey'] as String,
      uploadUrl: j['uploadUrl'] as String,
      publicUrl: j['publicUrl'] as String,
    );
  }

  /// PUT the raw bytes to the presigned R2 URL. The shared R2Uploader
  /// already does this for other apps but we inline a single call here so
  /// versusconnect doesn't take a hard dep on it.
  Future<void> uploadAvatarBytes({
    required String uploadUrl,
    required File file,
    required String contentType,
  }) async {
    final bytes = await file.readAsBytes();
    final client = HttpClient();
    try {
      final req = await client.putUrl(Uri.parse(uploadUrl));
      req.headers.set(HttpHeaders.contentTypeHeader, contentType);
      req.add(bytes);
      final res = await req.close();
      if (res.statusCode < 200 || res.statusCode >= 300) {
        throw HttpException('R2 PUT failed: ${res.statusCode}');
      }
      // Drain so the connection can be closed cleanly.
      await res.drain();
    } finally {
      client.close();
    }
  }

  // Events ------------------------------------------------------------------
  Future<List<EventSummary>> nearby({
    required double latitude,
    required double longitude,
    double radiusKm = 25,
    int days = 14,
    int? gameType,
  }) async {
    final q = {
      'latitude': latitude.toString(),
      'longitude': longitude.toString(),
      'radiusKm': radiusKm.toString(),
      'days': days.toString(),
      if (gameType != null) 'gameType': gameType.toString(),
    };
    final qs = q.entries.map((e) => '${e.key}=${Uri.encodeQueryComponent(e.value)}').join('&');
    final raw = await _api.get('/api/versusconnect/events/nearby?$qs') as List;
    return raw.map((e) => EventSummary.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<EventSummary>> mine() async {
    final raw = await _api.get('/api/versusconnect/events/mine') as List;
    return raw.map((e) => EventSummary.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<EventDetail> getEvent(int eventId) async {
    final j = await _api.get('/api/versusconnect/events/$eventId') as Map<String, dynamic>;
    return EventDetail.fromJson(j);
  }

  Future<EventDetail> createEvent({
    required String title,
    String? description,
    required int gameType,
    String? gameLabel,
    required int mode,
    String? venueName,
    String? address,
    required double latitude,
    required double longitude,
    required DateTime startsAt,
    DateTime? endsAt,
    int? maxPlayers,
    int? maxSignups,
  }) async {
    final j = await _api.post('/api/versusconnect/events', body: {
      'title': title,
      'description': description,
      'gameType': gameType,
      'gameLabel': gameLabel,
      'mode': mode,
      'venueName': venueName,
      'address': address,
      'latitude': latitude,
      'longitude': longitude,
      'startsAt': startsAt.toUtc().toIso8601String(),
      'endsAt': endsAt?.toUtc().toIso8601String(),
      'maxPlayers': maxPlayers,
      'maxSignups': maxSignups,
    }) as Map<String, dynamic>;
    return EventDetail.fromJson(j);
  }

  Future<void> cancelEvent(int eventId) async {
    await _api.post('/api/versusconnect/events/$eventId/cancel');
  }

  // Signups -----------------------------------------------------------------
  Future<Signup> join(int eventId, int status, {String? note}) async {
    final j = await _api.post('/api/versusconnect/events/$eventId/signups',
        body: {'status': status, 'note': note}) as Map<String, dynamic>;
    return Signup.fromJson(j);
  }

  Future<void> withdraw(int eventId) async {
    await _api.delete('/api/versusconnect/events/$eventId/signups');
  }

  Future<void> markAttendance(int eventId, int signupId, bool attended) async {
    await _api.post('/api/versusconnect/events/$eventId/signups/$signupId/attendance',
        body: {'attended': attended});
  }

  // Ratings -----------------------------------------------------------------
  Future<void> rateEvent(int eventId, int stars, {String? comment}) async {
    await _api.post('/api/versusconnect/ratings/events/$eventId',
        body: {'stars': stars, 'comment': comment});
  }

  Future<void> ratePlayer(int eventId, String ratedUserId, int reliability, int fun, {String? comment}) async {
    await _api.post('/api/versusconnect/ratings/events/$eventId/players', body: {
      'ratedUserId': ratedUserId,
      'reliability': reliability,
      'fun': fun,
      'comment': comment,
    });
  }

  // Friends -----------------------------------------------------------------
  Future<List<Friend>> friends() async {
    final raw = await _api.get('/api/versusconnect/friends') as List;
    return raw.map((e) => Friend.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Friend> requestFriend(String addresseeUserId) async {
    final j = await _api.post('/api/versusconnect/friends/request', body: {
      'addresseeUserId': addresseeUserId,
    }) as Map<String, dynamic>;
    return Friend.fromJson(j);
  }

  Future<void> acceptFriend(int id) async => _api.post('/api/versusconnect/friends/$id/accept');
  Future<void> declineFriend(int id) async => _api.post('/api/versusconnect/friends/$id/decline');
  Future<void> removeFriend(int id) async => _api.delete('/api/versusconnect/friends/$id');

  // Geocoding ---------------------------------------------------------------
  /// Resolve an address (or venue + address) to candidate lat/lng pairs.
  /// Returns up to `limit` matches; the UI lets the user pick when ambiguous.
  Future<List<GeocodeMatch>> geocode(String query, {int limit = 5}) async {
    final q = Uri.encodeQueryComponent(query);
    final raw = await _api.get('/api/versusconnect/geocode?q=$q&limit=$limit') as List;
    return raw
        .map((e) => GeocodeMatch.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  // Devices -----------------------------------------------------------------
  Future<void> registerDevice({
    required int platform,
    required String pushToken,
    String? deviceLabel,
    String? appVersion,
  }) async {
    await _api.post('/api/versusconnect/devices/register', body: {
      'platform': platform,
      'pushToken': pushToken,
      'deviceLabel': deviceLabel,
      'appVersion': appVersion,
    });
  }
}
