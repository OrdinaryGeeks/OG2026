class ApiConfig {
  // Production default. Override during dev with --dart-define=PRICEPROOF_API=<url>:
  //   Android emulator: http://10.0.2.2:5000
  //   iOS simulator:    http://localhost:5000
  //   Real device:      http://<your-machine-ip>:5000
  static const String baseUrl = String.fromEnvironment(
    'PRICEPROOF_API',
    defaultValue: 'https://www.ordinarygeeks.com',
  );
}
