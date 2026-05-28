import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart' hide ApiClient;
import 'api_client.dart';
import 'api_models.dart';
import 'auth_screen.dart';
import 'push_notifications.dart';
import 'services/atelier_upload_driver.dart';
import 'theme.dart';
import 'token_store.dart';
import 'widgets.dart';
import 'screens/discover.dart';
import 'screens/subscriptions.dart';
import 'screens/bookings.dart';

const _apiBase = String.fromEnvironment(
  'ATELIER_API',
  defaultValue: 'https://www.ordinarygeeks.com',
);

/// Set --dart-define=ATELIER_FIREBASE=true once you've added your
/// google-services.json / GoogleService-Info.plist files. Defaults
/// to false so the app runs without the Firebase plugin configured.
const _firebaseEnabled = bool.fromEnvironment('ATELIER_FIREBASE', defaultValue: false);

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  if (_firebaseEnabled) {
    try {
      await Firebase.initializeApp();
      await PushNotifications.registerBackgroundHandler();
    } catch (e) {
      debugPrint('Firebase init failed (continuing without push): $e');
    }
  }
  runApp(const AtelierClientApp());
}

class AtelierClientApp extends StatelessWidget {
  const AtelierClientApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Atelier',
      debugShowCheckedModeBanner: false,
      theme: AppTheme.theme(),
      home: const AuthGate(),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class AuthGate extends StatefulWidget {
  const AuthGate({super.key});

  @override
  State<AuthGate> createState() => _AuthGateState();
}

class _AuthGateState extends State<AuthGate> {
  late final AtelierApi _api;
  AuthUser? _user;
  bool _bootstrapping = true;

  @override
  void initState() {
    super.initState();
    _api = AtelierApi(
      baseUrl: _apiBase,
      tokens: SecureTokenStore(),
      onAuthLost: () {
        if (mounted) setState(() => _user = null);
      },
    );
    _bootstrap();
  }

  Future<void> _bootstrap() async {
    if (await _api.hasSession()) {
      final me = await _api.currentUser();
      if (me != null) {
        if (_firebaseEnabled) {
          PushNotifications.initialize(_api);
        }
        if (mounted) {
          setState(() {
            _user = me;
            _bootstrapping = false;
          });
          return;
        }
      }
    }
    if (mounted) setState(() => _bootstrapping = false);
  }

  Future<void> _signOut() async {
    if (_firebaseEnabled) {
      await PushNotifications.detach();
    }
    await _api.logout();
    if (mounted) setState(() => _user = null);
  }

  @override
  void dispose() {
    _api.close();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    if (_bootstrapping) {
      return const Scaffold(body: LoadingView());
    }
    if (_user == null) {
      return AuthScreen(
        api: _api,
        roleLabel: 'Client',
        role: 'client',
        onAuthenticated: (u) {
          if (_firebaseEnabled) {
            PushNotifications.initialize(_api);
          }
          setState(() => _user = u);
        },
      );
    }
    return HomeShell(api: _api, user: _user!, onSignOut: _signOut);
  }
}

// ──────────────────────────────────────────────────────────────
class HomeShell extends StatefulWidget {
  final AtelierApi api;
  final AuthUser user;
  final Future<void> Function() onSignOut;

  const HomeShell({
    super.key,
    required this.api,
    required this.user,
    required this.onSignOut,
  });

  @override
  State<HomeShell> createState() => _HomeShellState();
}

class _HomeShellState extends State<HomeShell> {
  int _tab = 0;

  @override
  Widget build(BuildContext context) {
    final screens = [
      DiscoverScreen(api: widget.api),
      SubscriptionsScreen(api: widget.api),
      BookingsScreen(api: widget.api),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Row(
          children: [
            Text('◐', style: AppTheme.serif(size: 22)),
            const SizedBox(width: 8),
            Text(
              'Atelier',
              style: AppTheme.serif(size: 22, letterSpacing: -0.3),
            ),
          ],
        ),
        actions: [
          UploadButton(
            driversBuilder: () => [AtelierUploadDriver(api: widget.api)],
          ),
          PopupMenuButton<String>(
            tooltip: widget.user.displayName,
            offset: const Offset(0, 48),
            icon: Container(
              width: 32,
              height: 32,
              decoration: BoxDecoration(
                color: AppTheme.creamDeep,
                shape: BoxShape.circle,
                border: Border.all(color: AppTheme.ink),
              ),
              child: const Icon(Icons.person_outline,
                  size: 16, color: AppTheme.ink),
            ),
            onSelected: (v) {
              if (v == 'signout') widget.onSignOut();
            },
            itemBuilder: (_) => [
              PopupMenuItem(
                enabled: false,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(widget.user.displayName,
                        style: AppTheme.serif(size: 16)),
                    Text(widget.user.email,
                        style: AppTheme.mono(size: 11)),
                  ],
                ),
              ),
              const PopupMenuDivider(),
              const PopupMenuItem(value: 'signout', child: Text('Sign out')),
            ],
          ),
          const SizedBox(width: 8),
        ],
        bottom: const PreferredSize(
          preferredSize: Size.fromHeight(1),
          child: Divider(height: 1, color: AppTheme.creamDeep),
        ),
      ),
      body: IndexedStack(index: _tab, children: screens),
      bottomNavigationBar: Container(
        decoration: const BoxDecoration(
          color: AppTheme.cream,
          border: Border(top: BorderSide(color: AppTheme.creamDeep)),
        ),
        child: SafeArea(
          top: false,
          child: Padding(
            padding:
                const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceEvenly,
              children: [
                _NavTab(
                  label: 'Discover',
                  active: _tab == 0,
                  onTap: () => setState(() => _tab = 0),
                ),
                _NavTab(
                  label: 'Subscriptions',
                  active: _tab == 1,
                  onTap: () => setState(() => _tab = 1),
                ),
                _NavTab(
                  label: 'Bookings',
                  active: _tab == 2,
                  onTap: () => setState(() => _tab = 2),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _NavTab extends StatelessWidget {
  final String label;
  final bool active;
  final VoidCallback onTap;
  const _NavTab({
    required this.label,
    required this.active,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      behavior: HitTestBehavior.opaque,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
        decoration: BoxDecoration(
          color: active ? AppTheme.ink : Colors.transparent,
          borderRadius: BorderRadius.circular(4),
        ),
        child: Text(
          label,
          style: AppTheme.sans(
            size: 13,
            color: active ? AppTheme.cream : AppTheme.inkSoft,
            letterSpacing: 0.2,
          ),
        ),
      ),
    );
  }
}
