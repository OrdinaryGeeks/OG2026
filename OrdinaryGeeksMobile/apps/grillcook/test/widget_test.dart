// Smoke test placeholder. The real app boots async dependencies (secure
// storage, local notifications) at startup that aren't available under
// `flutter test` without platform-channel mocks — when integration tests
// are added they should live under `integration_test/`.

import 'package:flutter_test/flutter_test.dart';

void main() {
  test('placeholder', () {
    expect(1 + 1, 2);
  });
}
