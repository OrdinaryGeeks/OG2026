import 'package:flutter/foundation.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../config.dart';

/// Slim auth state for the Budget app. Wraps the shared [AuthClient] — the
/// same `ordinarygeeks.auth` secure-storage key sibling apps use, so a
/// sign-in here is reused next time another OG app opens.
///
/// Only what the UI needs: current session, login/register/logout, an error
/// string, and a `ready` flag the gate waits on while the saved session is
/// restored from secure storage.
class AuthProvider extends ChangeNotifier {
  AuthProvider({AuthClient? client})
      : _client = client ?? AuthClient(baseUrl: AppConfig.apiBaseUrl);

  final AuthClient _client;
  AuthSession? _session;
  bool _ready = false;
  bool _busy = false;
  String? _error;

  AuthSession? get session => _session;
  bool get isLoggedIn => _session != null;

  /// True once [init] has finished restoring (or failing to restore) a saved
  /// session. The gate shows a splash until this flips.
  bool get ready => _ready;
  bool get busy => _busy;
  String? get error => _error;

  String get baseUrl => _client.baseUrl;

  /// Current JWT, or null when signed out. Read at request time so the API
  /// layer always sends the freshest token.
  String? get token => _session?.accessToken;

  Future<void> init() async {
    _session = await _client.restore();
    _ready = true;
    notifyListeners();
  }

  Future<bool> login(String email, String password) async {
    _setBusy(true);
    try {
      _session = await _client.login(email, password);
      _error = null;
      return true;
    } catch (e) {
      _error = _friendly(e);
      return false;
    } finally {
      _setBusy(false);
    }
  }

  Future<bool> register({
    required String email,
    required String password,
    required String displayName,
  }) async {
    _setBusy(true);
    try {
      _session = await _client.register(
        email: email,
        password: password,
        displayName: displayName,
        sections: const ['budget'],
      );
      _error = null;
      return true;
    } catch (e) {
      _error = _friendly(e);
      return false;
    } finally {
      _setBusy(false);
    }
  }

  Future<void> logout() async {
    await _client.signOut();
    _session = null;
    notifyListeners();
  }

  void _setBusy(bool v) {
    _busy = v;
    notifyListeners();
  }

  String _friendly(Object e) {
    final s = e.toString();
    // ApiException pre-formats as "ApiException(409): …" — keep the server's
    // message but drop the noisy prefix.
    final m =
        RegExp(r'ApiException\(\d+\):\s*(.*)$', dotAll: true).firstMatch(s);
    return (m?.group(1)?.trim().isNotEmpty == true ? m!.group(1)! : s)
        .replaceFirst('Exception: ', '');
  }
}
