import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/auth_provider.dart';
import 'login_screen.dart';
import 'shell.dart';

/// Routes between the login screen and the app shell based on the shared
/// [AuthProvider]. Shows a splash while the saved session is restored from
/// secure storage so signed-in users don't see a flash of the login form.
class AuthGate extends StatelessWidget {
  const AuthGate({super.key});

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthProvider>();
    if (!auth.ready) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    return auth.isLoggedIn ? const CasinoShell() : const LoginScreen();
  }
}
