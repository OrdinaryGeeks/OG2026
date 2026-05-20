class ApiConfig {
  // Use the right URL per platform during dev:
  //   Android emulator: http://10.0.2.2:5000
  //   iOS simulator:    http://localhost:5000
  //   Real device:      http://<your-machine-ip>:5000
  static const String baseUrl = String.fromEnvironment(
    'PRICEPROOF_API',
    defaultValue: 'http://10.0.2.2:5000',
  );
}
