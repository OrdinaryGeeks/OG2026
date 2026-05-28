// Mobile API client for the Budget section. Talks to the same canonical
// snapshot endpoints the web client uses, so the phone and web read and write
// one shared cloud copy:
//
//   GET /api/budget/data   → 200 { payload, schemaVersion, revision, updatedAt }
//                            204 when nothing is stored yet
//   PUT /api/budget/data   { payload, schemaVersion, expectedRevision }
//                            → 200 { revision, updatedAt }
//                            → 409 when the cloud copy moved on (download first)
//
// Auth headers come from the shared OG auth package. OG_API_BASE is passed
// in at build time via --dart-define (default for the emulator is
// http://10.0.2.2:5080 — Android's loopback to the host).

import 'dart:convert';
import 'package:http/http.dart' as http;

/// Returns the current JWT (or null when signed out). The driver passes a
/// closure over the shared auth state so each request reads the freshest token.
typedef TokenProvider = Future<String?> Function();

class BudgetApi {
  BudgetApi({required this.baseUrl, required this.tokenProvider});

  /// Base URL of the backend — pass `--dart-define=OG_API_BASE=...` at build
  /// time. Default for `flutter run` against the dev backend on the local
  /// machine, hit from an Android emulator, is `http://10.0.2.2:5080`.
  final String baseUrl;
  final TokenProvider tokenProvider;

  /// Load the user's encrypted snapshot from the cloud. Returns null when the
  /// account has no snapshot yet (204). Throws [BudgetApiException] otherwise.
  Future<LoadedSnapshot?> loadSnapshot() async {
    final token = await tokenProvider();
    if (token == null) {
      throw BudgetApiException(401, 'Not signed in.');
    }

    final uri = Uri.parse('$baseUrl/api/budget/data');
    final res = await http.get(uri, headers: {
      'Authorization': 'Bearer $token',
    });

    if (res.statusCode == 204) return null;
    if (res.statusCode == 200) {
      final body = jsonDecode(res.body) as Map<String, dynamic>;
      return LoadedSnapshot(
        payloadBase64: (body['payload'] ?? '').toString(),
        schemaVersion: (body['schemaVersion'] as num?)?.toInt() ?? 1,
        revision:      (body['revision'] as num?)?.toInt() ?? 0,
        updatedAt:     DateTime.tryParse((body['updatedAt'] ?? '').toString()) ?? DateTime.now().toUtc(),
      );
    }

    throw BudgetApiException(res.statusCode, _errorOf(res) ?? _statusMessage(res.statusCode));
  }

  /// Save the encrypted snapshot to the cloud. Pass the last revision this
  /// device saw as [expectedRevision] so the server can reject the write with
  /// 409 if someone else updated the cloud copy in the meantime. Pass null to
  /// force the write (first save from this device).
  ///
  /// Returns the new server revision and timestamp. Throws [BudgetApiException]
  /// on non-200 responses (409 → caller should download first).
  Future<SavedSnapshot> saveSnapshot({
    required String payloadBase64,
    required int    schemaVersion,
    int?            expectedRevision,
  }) async {
    final token = await tokenProvider();
    if (token == null) {
      throw BudgetApiException(401, 'Not signed in.');
    }

    final uri = Uri.parse('$baseUrl/api/budget/data');
    final res = await http.put(
      uri,
      headers: {
        'Content-Type':  'application/json',
        'Authorization': 'Bearer $token',
      },
      body: jsonEncode({
        'payload':          payloadBase64,
        'schemaVersion':    schemaVersion,
        'expectedRevision': expectedRevision,
      }),
    );

    if (res.statusCode == 200) {
      final body = jsonDecode(res.body) as Map<String, dynamic>;
      return SavedSnapshot(
        revision:  (body['revision'] as num?)?.toInt() ?? 0,
        updatedAt: DateTime.tryParse((body['updatedAt'] ?? '').toString()) ?? DateTime.now().toUtc(),
      );
    }

    throw BudgetApiException(res.statusCode, _errorOf(res) ?? _statusMessage(res.statusCode));
  }

  /// Pulls the `error` field out of a JSON error body, if present.
  static String? _errorOf(http.Response res) {
    try {
      final body = jsonDecode(res.body);
      if (body is Map && body['error'] is String) return body['error'] as String;
    } catch (_) {}
    return null;
  }

  static String _statusMessage(int code) {
    switch (code) {
      case 401: return 'Sign-in expired. Please log in again.';
      case 409: return 'The cloud copy is newer than this device. Download first, then upload.';
      case 413: return 'Snapshot is too large for the server (4MB cap).';
      default:  return 'Server error ($code).';
    }
  }
}

/// Result of a successful GET /api/budget/data.
class LoadedSnapshot {
  const LoadedSnapshot({
    required this.payloadBase64,
    required this.schemaVersion,
    required this.revision,
    required this.updatedAt,
  });
  final String   payloadBase64;
  final int      schemaVersion;
  final int      revision;
  final DateTime updatedAt;
}

/// Result of a successful PUT /api/budget/data.
class SavedSnapshot {
  const SavedSnapshot({required this.revision, required this.updatedAt});
  final int      revision;
  final DateTime updatedAt;
}

class BudgetApiException implements Exception {
  BudgetApiException(this.statusCode, this.message);
  final int statusCode;
  final String message;
  @override
  String toString() => 'BudgetApiException($statusCode): $message';
}
