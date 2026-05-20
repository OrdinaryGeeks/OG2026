import 'dart:io' show Platform;
import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';
import 'api_client.dart';

/// Top-level background message handler.
///
/// FCM invokes this in a separate isolate when a notification arrives while
/// the app is fully terminated or backgrounded. It runs without the app's
/// widget tree, so we keep it short — just initialize Firebase and log.
/// State-changing work (e.g. caching) would go here.
@pragma('vm:entry-point')
Future<void> _atelierBackgroundHandler(RemoteMessage message) async {
  await Firebase.initializeApp();
  debugPrint(
    'Atelier (bg): ${message.notification?.title ?? "(no title)"} · '
    'data=${message.data}',
  );
}

/// Wires firebase_messaging to the Atelier API.
///
/// Call `PushNotifications.initialize(api)` after the user logs in.
/// Call `PushNotifications.detach()` on logout to unregister the device.
class PushNotifications {
  static String? _currentToken;
  static AtelierApi? _api;
  static bool _backgroundHandlerRegistered = false;

  /// Foreground message hook — usually wired to a refresh callback.
  static void Function(RemoteMessage message)? onForegroundMessage;

  /// Notification-tap hook — receives the message that opened the app.
  static void Function(RemoteMessage message)? onMessageOpened;

  /// Called once at app startup, before `runApp`. Must be top-level safe
  /// so it can register the background handler from the platform plugin.
  static Future<void> registerBackgroundHandler() async {
    if (_backgroundHandlerRegistered) return;
    FirebaseMessaging.onBackgroundMessage(_atelierBackgroundHandler);
    _backgroundHandlerRegistered = true;
  }

  static Future<void> initialize(AtelierApi api) async {
    _api = api;
    final messaging = FirebaseMessaging.instance;

    final settings = await messaging.requestPermission(
      alert: true, badge: true, sound: true,
    );
    if (settings.authorizationStatus == AuthorizationStatus.denied) return;

    // On iOS, foreground notifications need explicit opt-in.
    await messaging.setForegroundNotificationPresentationOptions(
      alert: true, badge: true, sound: true,
    );

    final token = await messaging.getToken();
    if (token != null) await _register(token);

    messaging.onTokenRefresh.listen(_register);

    FirebaseMessaging.onMessage.listen((m) {
      onForegroundMessage?.call(m);
    });

    FirebaseMessaging.onMessageOpenedApp.listen((m) {
      onMessageOpened?.call(m);
    });

    // App opened from terminated state via a notification tap.
    final initial = await messaging.getInitialMessage();
    if (initial != null) onMessageOpened?.call(initial);
  }

  static Future<void> _register(String token) async {
    _currentToken = token;
    final api = _api;
    if (api == null) return;
    try {
      await api.registerDevice(
        fcmToken: token,
        platform: _platformString(),
      );
    } catch (e) {
      debugPrint('PushNotifications: registerDevice failed: $e');
    }
  }

  static Future<void> detach() async {
    final api = _api;
    final token = _currentToken;
    if (api != null && token != null) {
      try {
        await api.unregisterDevice(token);
      } catch (_) {/* best effort */}
    }
    try {
      await FirebaseMessaging.instance.deleteToken();
    } catch (_) {/* best effort */}
    _currentToken = null;
  }

  static String _platformString() {
    if (kIsWeb) return 'web';
    if (Platform.isIOS) return 'ios';
    if (Platform.isAndroid) return 'android';
    return 'web';
  }
}
