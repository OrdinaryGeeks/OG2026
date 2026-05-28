/// Backend base URL — passed in at build time:
///   flutter run --dart-define=OG_API_BASE=https://api.ordinarygeeks.com
/// Default points at the Android emulator's loopback to the host machine,
/// where the dev backend listens on port 5080.
class AppConfig {
  static const String apiBaseUrl = String.fromEnvironment(
    'OG_API_BASE',
    defaultValue: 'http://10.0.2.2:5080',
  );
}
