import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import 'package:provider/provider.dart';

import 'config.dart';
import 'state/auth_controller.dart';
import 'state/events_controller.dart';
import 'state/friends_controller.dart';
import 'state/profile_controller.dart';
import 'screens/root_screen.dart';

void main() async {
  WidgetsFlutterBinding.ensureInitialized();

  final authClient = AuthClient(baseUrl: AppConfig.apiBaseUrl);
  await authClient.restore();
  final auth = AuthController(authClient);

  runApp(MultiProvider(providers: [
    ChangeNotifierProvider<AuthController>.value(value: auth),
    // The feature controllers each hold a reference to the AuthClient.
    // Token lookup is lazy via tokenProvider on every request, so a
    // sign-in/sign-out swaps the in-flight token without recreating them.
    ChangeNotifierProxyProvider<AuthController, ProfileController>(
      create: (_) => ProfileController(authClient),
      update: (_, auth, prev) => prev ?? ProfileController(authClient),
    ),
    ChangeNotifierProxyProvider<AuthController, EventsController>(
      create: (_) => EventsController(authClient),
      update: (_, auth, prev) => prev ?? EventsController(authClient),
    ),
    ChangeNotifierProxyProvider<AuthController, FriendsController>(
      create: (_) => FriendsController(authClient),
      update: (_, auth, prev) => prev ?? FriendsController(authClient),
    ),
  ], child: const VersusConnectApp()));
}

class VersusConnectApp extends StatelessWidget {
  const VersusConnectApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Versus Connect',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xFF5E35B1)),
        useMaterial3: true,
      ),
      darkTheme: ThemeData(
        colorScheme: ColorScheme.fromSeed(
          seedColor: const Color(0xFF5E35B1),
          brightness: Brightness.dark,
        ),
        useMaterial3: true,
      ),
      home: const RootScreen(),
    );
  }
}
