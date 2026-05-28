import 'package:flutter/foundation.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

/// Thin [ChangeNotifier] wrapper over the shared [AuthClient] from the
/// `ordinarygeeks_auth` package. Same pattern as PriceProof's `AuthService`
/// — the wire shape, secure-storage persistence, and unified Identity
/// endpoints (`/api/auth/{register,login}`) all live in the shared client;
/// this just adds Listenable semantics so widgets can rebuild on sign-in /
/// sign-out and an `AuthGate` can render the right screen.
class AuthStore extends ChangeNotifier {
  AuthStore._({required this.apiBase, required this.sections, AuthClient? client})
      : _client = client ?? AuthClient(baseUrl: apiBase);

  final String apiBase;
  final List<String> sections;
  final AuthClient _client;

  /// Boots the store. Restores any persisted session from secure storage
  /// and signs the user out if it has expired.
  static Future<AuthStore> init({
    required String apiBase,
    List<String> sections = const [],
  }) async {
    final s = AuthStore._(apiBase: apiBase, sections: sections);
    final session = await s._client.restore();
    if (session != null && session.expiresAt.isBefore(DateTime.now().toUtc())) {
      await s._client.signOut();
    }
    return s;
  }

  AuthSession? get session => _client.current;
  UserSummary? get user => _client.current?.user;
  bool get isSignedIn => _client.current != null;

  /// The current access token, if any. Returns null when not signed in.
  Future<String?> getAccessToken() async => _client.current?.accessToken;

  Future<void> login(String email, String password) async {
    await _client.login(email, password);
    notifyListeners();
  }

  Future<void> register({
    required String email,
    required String password,
    required String displayName,
  }) async {
    await _client.register(
      email: email,
      password: password,
      displayName: displayName,
      sections: sections,
    );
    notifyListeners();
  }

  Future<void> signOut() async {
    await _client.signOut();
    notifyListeners();
  }
}
