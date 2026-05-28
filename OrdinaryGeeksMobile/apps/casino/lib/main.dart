import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'pages/auth_gate.dart';
import 'providers/auth_provider.dart';
import 'sync/event_queue.dart';

void main() async {
  WidgetsFlutterBinding.ensureInitialized();

  // Open the offline event queue before the UI mounts. Auth restores itself
  // once the provider is in the tree (AuthProvider.init).
  final queue = await EventQueue.open();

  runApp(CasinoApp(queue: queue));
}

class CasinoApp extends StatelessWidget {
  const CasinoApp({super.key, required this.queue});

  final EventQueue queue;

  @override
  Widget build(BuildContext context) {
    final scheme = ColorScheme.fromSeed(
      seedColor: const Color(0xffc9a227), // gold
      brightness: Brightness.dark,
    );
    return MultiProvider(
      providers: [
        ChangeNotifierProvider<AuthProvider>(create: (_) => AuthProvider()..init()),
        Provider<EventQueue>.value(value: queue),
      ],
      child: MaterialApp(
        title: 'Casino Tracker',
        debugShowCheckedModeBanner: false,
        theme: ThemeData(colorScheme: scheme, useMaterial3: true),
        home: const AuthGate(),
      ),
    );
  }
}
