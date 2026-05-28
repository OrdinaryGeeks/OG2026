class AppConfig {
  /// The OrdinaryGeeks backend hosts every section behind a single
  /// origin. For local dev, point this at your `dotnet run` URL — the
  /// Vite default is :5173 for the SPA and the API listens on :5000/5001
  /// (HTTPS dev cert). For a physical Android device, replace localhost
  /// with the LAN IP of the dev machine; emulators see the host as 10.0.2.2.
  static const String apiBaseUrl = String.fromEnvironment(
    'VC_API_BASE',
    defaultValue: 'https://www.ordinarygeeks.com',
  );

  /// VersusConnect section name shared with the backend (URL prefix and
  /// auth-section enum value). Keep in sync with SchemaConstants.VersusConnect.
  static const String section = 'versusconnect';
}
