import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import 'api_config.dart';

/// Thin facade that exposes PriceProof's legacy `AuthService` API surface
/// (positional `login(email, password)` / `register(email, password, displayName)`,
/// `token` / `userId` / `displayName` getters) on top of the shared
/// [AuthClient] from the `ordinarygeeks_auth` package.
///
/// The shared client owns the wire shape (unified Identity
/// `{accessToken, expiresAt, user: { id, displayName, roles }, profiles}`)
/// and the secure-storage persistence (key `ordinarygeeks.auth`). This
/// facade lets the existing `LoginScreen`, `HomeScreen`, `ApiClient`, and
/// `NotificationService` callers compile unchanged while fixing the prior
/// implementation's shape mismatch — that one read `userId`/`displayName`
/// off the response root, but the unified endpoint nests them under `user`.
class AuthService {
  AuthService({AuthClient? client})
      : _client = client ?? AuthClient(baseUrl: ApiConfig.baseUrl);

  final AuthClient _client;

  String? get token => _client.current?.accessToken;
  String? get userId => _client.current?.user.id;
  String? get displayName => _client.current?.user.displayName;

  /// Restores any previously-saved session from secure storage. Returns
  /// true if the restored session is still within its `expiresAt`. Callers
  /// invoke this on app boot before deciding whether to show login.
  Future<bool> hasValidSession() async {
    final s = await _client.restore();
    if (s == null) return false;
    if (s.expiresAt.isBefore(DateTime.now().toUtc())) {
      await signOut();
      return false;
    }
    return true;
  }

  Future<void> register(String email, String password, String displayName) async {
    await _client.register(
      email: email,
      password: password,
      displayName: displayName,
      // PriceProof users automatically opt into the priceproof section so
      // the server seeds their reputation row at register time. Other
      // sections can be added if the user opts in later.
      sections: const ['priceproof'],
    );
  }

  Future<void> login(String email, String password) async {
    await _client.login(email, password);
  }

  Future<void> signOut() async {
    await _client.signOut();
  }
}
