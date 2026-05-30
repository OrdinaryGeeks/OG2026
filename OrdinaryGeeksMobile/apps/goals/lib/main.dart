import 'package:flutter/material.dart';
import 'services/api_service.dart';
import 'screens/login_screen.dart';
import 'screens/home_screen.dart';

void main() {
  runApp(const GoalsApp());
}

class GoalsApp extends StatefulWidget {
  const GoalsApp({super.key});

  @override
  State<GoalsApp> createState() => _GoalsAppState();
}

class _GoalsAppState extends State<GoalsApp> {
  final ApiService _api = ApiService();
  bool _loading = true;
  bool _signedIn = false;

  @override
  void initState() {
    super.initState();
    _bootstrap();
  }

  Future<void> _bootstrap() async {
    final session = await _api.restore();
    if (mounted) setState(() { _signedIn = session != null; _loading = false; });
  }

  void _onSignedIn() => setState(() => _signedIn = true);
  void _onSignedOut() => setState(() => _signedIn = false);

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Goal Tracker',
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xFF5B21B6)),
        useMaterial3: true,
      ),
      home: _loading
          ? const Scaffold(body: Center(child: CircularProgressIndicator()))
          : _signedIn
              ? HomeScreen(api: _api, onSignedOut: _onSignedOut)
              : LoginScreen(api: _api, onSignedIn: _onSignedIn),
    );
  }
}
