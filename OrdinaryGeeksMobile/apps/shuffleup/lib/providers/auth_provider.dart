import 'package:flutter/foundation.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../config.dart';

/// Slim auth state for ShuffleUp. Wraps the shared [AuthClient] using the same
/// `ordinarygeeks.auth` secure-storage key sibling apps use, so a sign-in here
/// is reused next time another OG app opens.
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
  bool get ready => _ready;
  bool get busy => _busy;
  String? get error => _error;
  String get baseUrl => _client.baseUrl;
  String? get token => _session?.accessToken;
  String get displayName => _session?.user.displayName ?? 'Player';
  String get userId => _session?.user.id ?? '';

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
        sections: const ['shuffleup'],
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
    final m = RegExp(r'ApiException\(\d+\):\s*(.*)$', dotAll: true).firstMatch(s);
    return (m?.group(1)?.trim().isNotEmpty == true ? m!.group(1)! : s)
        .replaceFirst('Exception: ', '');
  }
}
