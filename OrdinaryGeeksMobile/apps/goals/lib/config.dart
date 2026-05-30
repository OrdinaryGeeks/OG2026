class AppConfig {
  // Override per build with --dart-define=OG_API_BASE=... The default targets
  // the Android emulator's host loopback so a fresh `flutter run` hits a local
  // backend. Use your LAN IP for a physical device.
  static const String apiBaseUrl = String.fromEnvironment(
    'OG_API_BASE',
    defaultValue: 'http://10.0.2.2:5080',
  );
}
