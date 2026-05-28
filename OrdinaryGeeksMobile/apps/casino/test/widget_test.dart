// Smoke test: the login screen renders for a signed-out user.
//
// Auth/network are exercised against the real backend manually (see the app
// README / verification steps); this test just guards that the widget tree
// builds and the unauthenticated entry point shows the sign-in form.

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:casino/pages/login_screen.dart';
import 'package:casino/providers/auth_provider.dart';
import 'package:provider/provider.dart';

void main() {
  testWidgets('login screen renders', (WidgetTester tester) async {
    await tester.pumpWidget(
      ChangeNotifierProvider<AuthProvider>(
        create: (_) => AuthProvider(),
        child: const MaterialApp(home: LoginScreen()),
      ),
    );

    expect(find.text('Casino Tracker'), findsOneWidget);
    expect(find.text('Log in'), findsOneWidget);
  });
}
