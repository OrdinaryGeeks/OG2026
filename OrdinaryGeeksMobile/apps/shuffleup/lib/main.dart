import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import 'pages/auth_gate.dart';
import 'providers/auth_provider.dart';

void main() {
  WidgetsFlutterBinding.ensureInitialized();
  runApp(const ShuffleUpApp());
}

class ShuffleUpApp extends StatelessWidget {
  const ShuffleUpApp({super.key});

  @override
  Widget build(BuildContext context) {
    return ChangeNotifierProvider<AuthProvider>(
      create: (_) => AuthProvider()..init(),
      child: MaterialApp(
        title: 'ShuffleUp',
        debugShowCheckedModeBanner: false,
        theme: ThemeData(
          colorSchemeSeed: const Color(0xff2e7d32),
          useMaterial3: true,
          brightness: Brightness.dark,
        ),
        home: const AuthGate(),
      ),
    );
  }
}
