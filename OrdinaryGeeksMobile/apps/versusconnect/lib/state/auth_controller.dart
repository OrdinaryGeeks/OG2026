import 'package:flutter/foundation.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

/// Thin notifier wrapping [AuthClient]. The shared package handles the
/// HTTP + secure-storage details; this class re-broadcasts state changes
/// to the widget tree.
class AuthController extends ChangeNotifier {
  AuthController(this._client) : _session = _client.current;

  final AuthClient _client;
  AuthSession? _session;
  bool _busy = false;
  String? _lastError;

  AuthSession? get session => _session;
  bool get isAuthenticated => _session != null;
  bool get busy => _busy;
  String? get lastError => _lastError;

  Future<void> register({
    required String email,
    required String password,
    required String displayName,
  }) async {
    _setBusy(true);
    try {
      // Opt the new user into the versusconnect section so the profile row
      // and reputation seed exist immediately. The shared backend handles
      // duplicate opt-ins as a no-op.
      _session = await _client.register(
        email: email,
        password: password,
        displayName: displayName,
        sections: const ['versusconnect'],
      );
      _lastError = null;
      notifyListeners();
    } catch (e) {
      _lastError = e.toString();
      notifyListeners();
      rethrow;
    } finally {
      _setBusy(false);
    }
  }

  Future<void> login(String email, String password) async {
    _setBusy(true);
    try {
      _session = await _client.login(email, password);
      _lastError = null;
      notifyListeners();
    } catch (e) {
      _lastError = e.toString();
      notifyListeners();
      rethrow;
    } finally {
      _setBusy(false);
    }
  }

  Future<void> signOut() async {
    await _client.signOut();
    _session = null;
    notifyListeners();
  }

  void _setBusy(bool v) {
    _busy = v;
    notifyListeners();
  }
}
