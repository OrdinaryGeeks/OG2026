import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../state/auth_controller.dart';
import 'auth_screen.dart';
import 'home_screen.dart';

/// Routes between the auth screen and the main tab navigator based on
/// AuthController.isAuthenticated. Sitting at the root avoids races during
/// sign-out where a downstream screen would still try to fetch with the
/// stale token.
class RootScreen extends StatelessWidget {
  const RootScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthController>();
    return auth.isAuthenticated ? const HomeScreen() : const AuthScreen();
  }
}
