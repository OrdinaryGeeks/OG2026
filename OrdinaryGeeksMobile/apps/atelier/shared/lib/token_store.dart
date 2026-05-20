import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'api_client.dart';
import 'api_models.dart';

/// Production token store backed by flutter_secure_storage on mobile.
/// On web, falls back to SharedPreferences since secure storage there
/// is essentially window.localStorage anyway and adds plugin overhead.
///
/// <para>
/// Cross-app SSO: in addition to the five atelier-scoped keys, this store
/// dual-writes a snapshot of the session under the shared
/// <c>ordinarygeeks.auth</c> key in the unified [og.AuthSession] JSON
/// shape so sibling apps (TLife / PriceProof / Wardrobe / CanvasVoices)
/// can pick it up on next launch. The shared snapshot has no refresh
/// token — when atelier rehydrates from it (in [readAccessToken] etc.),
/// the access token is used until it expires, then the user is sent back
/// to login. A fresh login re-fills both stores.
/// </para>
///
/// <para>
/// FlutterSecureStorage option mismatch caveat: atelier's secure store
/// uses <c>encryptedSharedPreferences: true</c> on Android which produces
/// values that the unified [og.AuthClient]'s default-options FSS cannot
/// read. We side-step this by keeping a second FSS instance configured
/// with the same default options as <c>og.AuthClient</c> exclusively for
/// the <c>ordinarygeeks.auth</c> key — that one's values stay
/// interoperable across apps.
/// </para>
class SecureTokenStore implements TokenStore {
  static const _kAccess = 'atelier.accessToken';
  static const _kRefresh = 'atelier.refreshToken';
  static const _kAccessExp = 'atelier.accessExpires';
  static const _kRefreshExp = 'atelier.refreshExpires';
  static const _kUser = 'atelier.user';

  static const _kShared = 'ordinarygeeks.auth';

  late final FlutterSecureStorage? _secure = kIsWeb
      ? null
      : const FlutterSecureStorage(
          aOptions: AndroidOptions(encryptedSharedPreferences: true),
          iOptions: IOSOptions(
            accessibility: KeychainAccessibility.first_unlock,
          ),
        );

  /// Default-options FSS that interops with `og.AuthClient`. Same backing
  /// data file/keychain entries, just a different encryption envelope on
  /// Android. The web branch reuses SharedPreferences either way.
  late final FlutterSecureStorage? _sharedSecure =
      kIsWeb ? null : const FlutterSecureStorage();

  Future<String?> _read(String key) async {
    if (_secure != null) return _secure!.read(key: key);
    final p = await SharedPreferences.getInstance();
    return p.getString(key);
  }

  Future<void> _write(String key, String value) async {
    if (_secure != null) {
      await _secure!.write(key: key, value: value);
      return;
    }
    final p = await SharedPreferences.getInstance();
    await p.setString(key, value);
  }

  Future<void> _delete(String key) async {
    if (_secure != null) {
      await _secure!.delete(key: key);
      return;
    }
    final p = await SharedPreferences.getInstance();
    await p.remove(key);
  }

  Future<String?> _readShared() async {
    if (_sharedSecure != null) return _sharedSecure!.read(key: _kShared);
    final p = await SharedPreferences.getInstance();
    return p.getString(_kShared);
  }

  Future<void> _writeShared(String value) async {
    if (_sharedSecure != null) {
      await _sharedSecure!.write(key: _kShared, value: value);
      return;
    }
    final p = await SharedPreferences.getInstance();
    await p.setString(_kShared, value);
  }

  Future<void> _deleteShared() async {
    if (_sharedSecure != null) {
      await _sharedSecure!.delete(key: _kShared);
      return;
    }
    final p = await SharedPreferences.getInstance();
    await p.remove(_kShared);
  }

  /// Reads the shared `ordinarygeeks.auth` snapshot, returning the parsed
  /// JSON or null if the key is absent / unparseable. Sibling apps write
  /// this in the unified [og.AuthSession] shape:
  /// <c>{ accessToken, expiresAt, user: { id, email, displayName, roles },
  /// profiles }</c>.
  Future<Map<String, dynamic>?> _readSharedSnapshot() async {
    final raw = await _readShared();
    if (raw == null) return null;
    try {
      return jsonDecode(raw) as Map<String, dynamic>;
    } catch (_) {
      return null;
    }
  }

  @override
  Future<String?> readAccessToken() async {
    final atelier = await _read(_kAccess);
    if (atelier != null) return atelier;
    // Fall back to a sibling app's session if one is present in the
    // shared store. The atelier-specific access expiry is also missing
    // in that case — readAccessExpires() handles the same fallback so
    // the API client's 401-retry path stays coherent.
    final shared = await _readSharedSnapshot();
    return shared?['accessToken'] as String?;
  }

  @override
  Future<String?> readRefreshToken() => _read(_kRefresh);

  @override
  Future<DateTime?> readAccessExpires() async {
    final s = await _read(_kAccessExp);
    if (s != null) return DateTime.parse(s).toUtc();
    final shared = await _readSharedSnapshot();
    final raw = shared?['expiresAt'] as String?;
    return raw == null ? null : DateTime.parse(raw).toUtc();
  }

  @override
  Future<DateTime?> readRefreshExpires() async {
    final s = await _read(_kRefreshExp);
    return s == null ? null : DateTime.parse(s).toUtc();
  }

  @override
  Future<AuthUser?> readUser() async {
    final s = await _read(_kUser);
    if (s != null) {
      return AuthUser.fromJson(jsonDecode(s) as Map<String, dynamic>);
    }
    // Bridge the unified user shape (id/email/displayName/roles) to
    // atelier's AuthUser via `fromJson`, which already tolerates both
    // shapes and derives a canonical role.
    final shared = await _readSharedSnapshot();
    final userMap = shared?['user'] as Map<String, dynamic>?;
    if (userMap == null) return null;
    return AuthUser.fromJson(
      userMap,
      profiles: shared?['profiles'] as Map<String, dynamic>?,
    );
  }

  @override
  Future<void> writeSession(AuthResult r) async {
    await _write(_kAccess, r.accessToken);
    await _write(_kRefresh, r.refreshToken);
    await _write(_kAccessExp, r.accessExpiresAt.toUtc().toIso8601String());
    await _write(_kRefreshExp, r.refreshExpiresAt.toUtc().toIso8601String());
    await _write(
      _kUser,
      jsonEncode({
        'id': r.user.id,
        'email': r.user.email,
        'displayName': r.user.displayName,
        'role': r.user.role,
      }),
    );
    // Snapshot to the shared key in og.AuthSession shape. Sibling apps
    // that hydrate from this won't see the refresh token (atelier-only
    // plumbing) but will get a working access token + identity until it
    // expires.
    await _writeShared(jsonEncode({
      'accessToken': r.accessToken,
      'expiresAt': r.accessExpiresAt.toUtc().toIso8601String(),
      'user': {
        'id': r.user.id,
        'email': r.user.email,
        'displayName': r.user.displayName,
        'roles': r.user.roles,
      },
      'profiles': r.user.vendorId == null
          ? const <String, dynamic>{}
          : {'atelier': {'vendorId': r.user.vendorId}},
    }));
  }

  @override
  Future<void> clear() async {
    await _delete(_kAccess);
    await _delete(_kRefresh);
    await _delete(_kAccessExp);
    await _delete(_kRefreshExp);
    await _delete(_kUser);
    await _deleteShared();
  }
}
