import 'package:flutter/material.dart';
import 'services/auth_service.dart';
import 'services/notification_service.dart';
import 'screens/login_screen.dart';
import 'screens/home_screen.dart';

void main() async {
  WidgetsFlutterBinding.ensureInitialized();
  try {
    await NotificationService.initFirebase();
  } catch (e) {
    // Firebase config is optional in dev — app still works without push
    debugPrint('Firebase init skipped: $e');
  }
  runApp(const PriceProofApp());
}

class PriceProofApp extends StatefulWidget {
  const PriceProofApp({super.key});

  @override
  State<PriceProofApp> createState() => _PriceProofAppState();
}

class _PriceProofAppState extends State<PriceProofApp> {
  final AuthService _auth = AuthService();
  bool _loading = true;
  bool _signedIn = false;

  @override
  void initState() {
    super.initState();
    _bootstrap();
  }

  Future<void> _bootstrap() async {
    final hasSession = await _auth.hasValidSession();
    if (hasSession) {
      // Fire-and-forget — failures shouldn't block the UI
      _registerPushQuietly();
    }
    if (mounted) setState(() { _signedIn = hasSession; _loading = false; });
  }

  Future<void> _registerPushQuietly() async {
    try {
      await NotificationService(_auth).registerForPush();
    } catch (e) {
      debugPrint('Push registration failed: $e');
    }
  }

  void _onSignedIn() {
    setState(() => _signedIn = true);
    _registerPushQuietly();
  }

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'PriceProof',
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xFF2A7AE2)),
        useMaterial3: true,
        scaffoldBackgroundColor: const Color(0xFFFAFAF8),
      ),
      home: _loading
          ? const Scaffold(body: Center(child: CircularProgressIndicator()))
          : _signedIn
              ? HomeScreen(auth: _auth)
              : LoginScreen(auth: _auth, onSignedIn: _onSignedIn),
    );
  }
}
