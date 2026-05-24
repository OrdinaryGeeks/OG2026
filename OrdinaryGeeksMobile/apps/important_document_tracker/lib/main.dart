import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import 'config.dart';
import 'screens/app_lock_screen.dart';
import 'screens/list_screen.dart';
import 'screens/login_screen.dart';
import 'services/app_lock_service.dart';

void main() {
  runApp(const ImportantDocumentTrackerApp());
}

class ImportantDocumentTrackerApp extends StatefulWidget {
  const ImportantDocumentTrackerApp({super.key});

  @override
  State<ImportantDocumentTrackerApp> createState() => _ImportantDocumentTrackerAppState();
}

class _ImportantDocumentTrackerAppState extends State<ImportantDocumentTrackerApp> {
  late final AuthClient _auth = AuthClient(baseUrl: AppConfig.apiBaseUrl);
  final AppLockService _lock = AppLockService();
  bool _loading = true;
  bool _signedIn = false;
  bool _pinSet = false;
  bool _unlocked = false;

  @override
  void initState() {
    super.initState();
    _bootstrap();
  }

  Future<void> _bootstrap() async {
    final session = await _auth.restore();
    final pin = await _lock.isPinSet();
    if (mounted) {
      setState(() {
        _signedIn = session != null;
        _pinSet = pin;
        _unlocked = !pin; // no PIN = no lock to satisfy
        _loading = false;
      });
    }
  }

  void _onSignedIn() {
    setState(() => _signedIn = true);
  }

  void _onSignedOut() {
    setState(() {
      _signedIn = false;
      // Re-lock on sign-out so the next user has to satisfy the PIN too.
      _unlocked = !_pinSet;
    });
  }

  void _onUnlocked() {
    setState(() => _unlocked = true);
  }

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Important Documents',
      theme: ThemeData(
        useMaterial3: true,
        colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xFF4F46E5)),
        scaffoldBackgroundColor: const Color(0xFFFAFAFB),
      ),
      home: _buildHome(),
    );
  }

  Widget _buildHome() {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    if (!_signedIn) {
      return LoginScreen(auth: _auth, onSignedIn: _onSignedIn);
    }
    if (_pinSet && !_unlocked) {
      return AppLockScreen(lock: _lock, onUnlocked: _onUnlocked);
    }
    return ListScreen(auth: _auth, lock: _lock, onSignedOut: _onSignedOut);
  }
}
