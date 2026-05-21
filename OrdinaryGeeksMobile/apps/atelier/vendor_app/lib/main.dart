import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/material.dart';
import 'api_client.dart';
import 'api_models.dart';
import 'auth_screen.dart';
import 'push_notifications.dart';
import 'theme.dart';
import 'token_store.dart';
import 'widgets.dart';
import 'screens/applications.dart';
import 'screens/requests.dart';
import 'screens/schedule.dart';

const _apiBase = String.fromEnvironment(
  'ATELIER_API',
  defaultValue: 'https://www.ordinarygeeks.com',
);
const _firebaseEnabled =
    bool.fromEnvironment('ATELIER_FIREBASE', defaultValue: false);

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
  runApp(const AtelierVendorApp());
}

class AtelierVendorApp extends StatelessWidget {
  const AtelierVendorApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Atelier · Vendor',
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
      if (me != null && me.isVendor) {
        if (_firebaseEnabled) PushNotifications.initialize(_api);
        if (mounted) {
          setState(() {
            _user = me;
            _bootstrapping = false;
          });
          return;
        }
      } else if (me != null) {
        // Logged in as a client by mistake — clear it.
        await _api.logout();
      }
    }
    if (mounted) setState(() => _bootstrapping = false);
  }

  Future<void> _signOut() async {
    if (_firebaseEnabled) await PushNotifications.detach();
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
    if (_bootstrapping) return const Scaffold(body: LoadingView());
    if (_user == null) {
      return AuthScreen(
        api: _api,
        roleLabel: 'Vendor',
        role: 'vendor',
        onAuthenticated: (u) {
          if (_firebaseEnabled) PushNotifications.initialize(_api);
          setState(() => _user = u);
        },
      );
    }
    return VendorShell(api: _api, user: _user!, onSignOut: _signOut);
  }
}

// ──────────────────────────────────────────────────────────────
class VendorShell extends StatefulWidget {
  final AtelierApi api;
  final AuthUser user;
  final Future<void> Function() onSignOut;

  const VendorShell({
    super.key,
    required this.api,
    required this.user,
    required this.onSignOut,
  });

  @override
  State<VendorShell> createState() => _VendorShellState();
}

class _VendorShellState extends State<VendorShell> {
  int _tab = 0;

  @override
  Widget build(BuildContext context) {
    final screens = [
      ApplicationsScreen(api: widget.api),
      RequestsScreen(api: widget.api),
      ScheduleScreen(api: widget.api),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Row(
          children: [
            Text('◐', style: AppTheme.serif(size: 22)),
            const SizedBox(width: 8),
            Text('Atelier',
                style: AppTheme.serif(size: 22, letterSpacing: -0.3)),
            const SizedBox(width: 10),
            Container(
              padding:
                  const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
              decoration: BoxDecoration(border: Border.all(color: AppTheme.ink)),
              child: Text(
                'VENDOR',
                style: AppTheme.mono(
                  size: 9,
                  color: AppTheme.ink,
                  letterSpacing: 1.5,
                ),
              ),
            ),
          ],
        ),
        actions: [
          PopupMenuButton<String>(
            tooltip: widget.user.displayName,
            offset: const Offset(0, 48),
            icon: Container(
              width: 32,
              height: 32,
              decoration: const BoxDecoration(
                color: AppTheme.ink,
                shape: BoxShape.circle,
              ),
              child: const Icon(Icons.storefront_outlined,
                  size: 16, color: AppTheme.cream),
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
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceEvenly,
              children: [
                _NavTab(
                  label: 'Applications',
                  active: _tab == 0,
                  onTap: () => setState(() => _tab = 0),
                ),
                _NavTab(
                  label: 'Requests',
                  active: _tab == 1,
                  onTap: () => setState(() => _tab = 1),
                ),
                _NavTab(
                  label: 'Schedule',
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
