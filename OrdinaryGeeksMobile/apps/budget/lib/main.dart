import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'pages/auth_gate.dart';
import 'providers/auth_provider.dart';
import 'store/budget_store.dart';

void main() async {
  WidgetsFlutterBinding.ensureInitialized();

  // Auth restores itself once mounted in the provider tree (AuthProvider.init),
  // so the gate can show a splash until the saved session is loaded.
  final store = await BudgetStore.load();

  runApp(BudgetApp(store: store));
}

class BudgetApp extends StatelessWidget {
  const BudgetApp({super.key, required this.store});

  final BudgetStore store;

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider<BudgetStore>.value(value: store),
        ChangeNotifierProvider<AuthProvider>(
          create: (_) => AuthProvider()..init(),
        ),
      ],
      child: MaterialApp(
        title: 'Budget',
        debugShowCheckedModeBanner: false,
        theme: ThemeData(
          colorSchemeSeed: const Color(0xff2e7d32),
          useMaterial3: true,
          brightness: Brightness.light,
        ),
        darkTheme: ThemeData(
          colorSchemeSeed: const Color(0xff2e7d32),
          useMaterial3: true,
          brightness: Brightness.dark,
        ),
        // Shows the login screen when signed out, otherwise the app shell.
        home: const AuthGate(),
      ),
    );
  }
}
