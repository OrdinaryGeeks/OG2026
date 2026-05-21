class AppConfig {
  static const String apiBaseUrl = String.fromEnvironment(
    'OG_API_BASE',
    defaultValue: 'https://www.ordinarygeeks.com',
  );
}
