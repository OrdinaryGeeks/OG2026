import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:goals/screens/login_screen.dart';
import 'package:goals/services/api_service.dart';

void main() {
  testWidgets('Login screen renders sign-in form', (WidgetTester tester) async {
    await tester.pumpWidget(MaterialApp(
      home: LoginScreen(api: ApiService(), onSignedIn: () {}),
    ));

    expect(find.text('Sign in'), findsOneWidget);
    expect(find.widgetWithText(TextField, 'Email'), findsOneWidget);
    expect(find.widgetWithText(TextField, 'Password'), findsOneWidget);
  });
}
