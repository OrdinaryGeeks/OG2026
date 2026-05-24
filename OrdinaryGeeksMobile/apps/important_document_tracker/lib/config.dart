/// API base URL. Default points at the Android emulator's host loopback
/// so `flutter run` against a local backend works without a flag. Override
/// at build/run time with `--dart-define=OG_API_BASE=https://api.example.com`.
class AppConfig {
  static const String apiBaseUrl = String.fromEnvironment(
    'OG_API_BASE',
    defaultValue: 'http://10.0.2.2:5080',
  );
}
