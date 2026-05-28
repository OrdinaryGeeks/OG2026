import 'package:flutter_test/flutter_test.dart';

import 'package:versusconnect/main.dart';

void main() {
  testWidgets('App boots without throwing', (WidgetTester tester) async {
    await tester.pumpWidget(const VersusConnectApp());
    expect(find.byType(VersusConnectApp), findsOneWidget);
  });
}
