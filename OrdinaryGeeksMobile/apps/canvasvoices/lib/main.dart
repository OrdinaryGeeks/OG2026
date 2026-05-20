import 'package:flutter/material.dart';
import 'services/api_service.dart';
import 'screens/login_screen.dart';
import 'screens/home_screen.dart';

void main() {
  runApp(const CanvasVoicesApp());
}

class CanvasVoicesApp extends StatefulWidget {
  const CanvasVoicesApp({super.key});

  @override
  State<CanvasVoicesApp> createState() => _CanvasVoicesAppState();
}

class _CanvasVoicesAppState extends State<CanvasVoicesApp> {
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
      title: 'Canvas Voices',
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xFF2E7D32)),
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
