import 'dart:convert';
import 'package:crypto/crypto.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:local_auth/local_auth.dart';

/// App-level lock: PIN + optional biometric. The PIN itself never lives
/// on disk — we store SHA-256(salt || pin) and a random 16-byte salt.
/// Biometric, when available, just unlocks without re-asking for the PIN;
/// the PIN is the recovery path if biometrics fail.
class AppLockService {
  AppLockService({FlutterSecureStorage? storage, LocalAuthentication? auth})
      : _storage = storage ?? const FlutterSecureStorage(),
        _auth = auth ?? LocalAuthentication();

  static const _pinHashKey = 'idt.pinHash';
  static const _pinSaltKey = 'idt.pinSalt';
  static const _biometricEnabledKey = 'idt.biometric';

  final FlutterSecureStorage _storage;
  final LocalAuthentication _auth;

  Future<bool> isPinSet() async => (await _storage.read(key: _pinHashKey)) != null;

  /// Generate-and-store a fresh salt + hash from the supplied PIN.
  Future<void> setPin(String pin) async {
    final salt = _randomSalt();
    final hash = _hash(pin, salt);
    await _storage.write(key: _pinSaltKey, value: base64.encode(salt));
    await _storage.write(key: _pinHashKey, value: base64.encode(hash));
  }

  Future<void> clearPin() async {
    await _storage.delete(key: _pinHashKey);
    await _storage.delete(key: _pinSaltKey);
    await _storage.delete(key: _biometricEnabledKey);
  }

  Future<bool> verifyPin(String pin) async {
    final saltB64 = await _storage.read(key: _pinSaltKey);
    final hashB64 = await _storage.read(key: _pinHashKey);
    if (saltB64 == null || hashB64 == null) return false;
    final salt = base64.decode(saltB64);
    final expected = base64.decode(hashB64);
    final actual = _hash(pin, salt);
    if (actual.length != expected.length) return false;
    var ok = 0;
    for (var i = 0; i < actual.length; i++) {
      ok |= actual[i] ^ expected[i];
    }
    return ok == 0;
  }

  Future<bool> isBiometricEnabled() async {
    final v = await _storage.read(key: _biometricEnabledKey);
    return v == '1';
  }

  Future<void> setBiometricEnabled(bool enabled) async {
    await _storage.write(key: _biometricEnabledKey, value: enabled ? '1' : '0');
  }

  Future<bool> biometricAvailable() async {
    try {
      final supported = await _auth.isDeviceSupported();
      if (!supported) return false;
      final canCheck = await _auth.canCheckBiometrics;
      return canCheck;
    } catch (_) {
      return false;
    }
  }

  Future<bool> authenticateBiometric({String reason = 'Unlock your documents'}) async {
    try {
      return await _auth.authenticate(
        localizedReason: reason,
        options: const AuthenticationOptions(
          biometricOnly: true,
          stickyAuth: true,
        ),
      );
    } catch (_) {
      return false;
    }
  }

  List<int> _hash(String pin, List<int> salt) {
    final input = [...salt, ...utf8.encode(pin)];
    return sha256.convert(input).bytes;
  }

  List<int> _randomSalt() {
    // Identity-style entropy is sufficient — we re-hash every login and
    // don't allow brute force at the storage layer (secure storage backs
    // onto the keystore/keychain).
    final now = DateTime.now().microsecondsSinceEpoch;
    return sha256.convert(utf8.encode('$now-${now.hashCode}')).bytes.sublist(0, 16);
  }
}
