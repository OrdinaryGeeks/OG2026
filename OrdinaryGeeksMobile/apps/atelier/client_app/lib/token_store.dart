import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'api_client.dart';
import 'api_models.dart';

/// Production token store backed by flutter_secure_storage on mobile.
/// On web, falls back to SharedPreferences since secure storage there
/// is essentially window.localStorage anyway and adds plugin overhead.
class SecureTokenStore implements TokenStore {
  static const _kAccess = 'atelier.accessToken';
  static const _kRefresh = 'atelier.refreshToken';
  static const _kAccessExp = 'atelier.accessExpires';
  static const _kRefreshExp = 'atelier.refreshExpires';
  static const _kUser = 'atelier.user';

  late final FlutterSecureStorage? _secure = kIsWeb
      ? null
      : const FlutterSecureStorage(
          aOptions: AndroidOptions(encryptedSharedPreferences: true),
          iOptions: IOSOptions(
            accessibility: KeychainAccessibility.first_unlock,
          ),
        );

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

  @override
  Future<String?> readAccessToken() => _read(_kAccess);

  @override
  Future<String?> readRefreshToken() => _read(_kRefresh);

  @override
  Future<DateTime?> readAccessExpires() async {
    final s = await _read(_kAccessExp);
    return s == null ? null : DateTime.parse(s).toUtc();
  }

  @override
  Future<DateTime?> readRefreshExpires() async {
    final s = await _read(_kRefreshExp);
    return s == null ? null : DateTime.parse(s).toUtc();
  }

  @override
  Future<AuthUser?> readUser() async {
    final s = await _read(_kUser);
    if (s == null) return null;
    return AuthUser.fromJson(jsonDecode(s) as Map<String, dynamic>);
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
  }

  @override
  Future<void> clear() async {
    await _delete(_kAccess);
    await _delete(_kRefresh);
    await _delete(_kAccessExp);
    await _delete(_kRefreshExp);
    await _delete(_kUser);
  }
}
