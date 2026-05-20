class AppConfig {
  static const String apiBaseUrl = String.fromEnvironment(
    'OG_API_BASE',
    defaultValue: 'http://10.0.2.2:5080',
  );
}
