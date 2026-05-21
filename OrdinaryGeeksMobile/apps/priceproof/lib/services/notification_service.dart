import 'dart:io';
import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';
import 'package:http/http.dart' as http;
import 'dart:convert';
import 'api_config.dart';
import 'auth_service.dart';

class NotificationService {
  final AuthService auth;
  NotificationService(this.auth);

  static Future<void> initFirebase() async {
    await Firebase.initializeApp();
  }

  /// Request permission, fetch the FCM token, and register it with the backend.
  /// Call this once the user is signed in.
  Future<void> registerForPush() async {
    if (auth.token == null) return;

    final messaging = FirebaseMessaging.instance;
    final settings = await messaging.requestPermission(
      alert: true, badge: true, sound: true,
    );
    if (settings.authorizationStatus == AuthorizationStatus.denied) return;

    final pushToken = await messaging.getToken();
    if (pushToken == null) return;

    // Register with our backend
    final platform = Platform.isIOS ? 1 : (Platform.isAndroid ? 2 : 3);
    try {
      await http.post(
        Uri.parse('${ApiConfig.baseUrl}/api/priceproof/devices/register'),
        headers: {
          'Content-Type': 'application/json',
          'Authorization': 'Bearer ${auth.token}',
        },
        body: jsonEncode({
          'platform': platform,
          'pushToken': pushToken,
          'deviceLabel': Platform.operatingSystem,
          'appVersion': '0.1.0',
        }),
      );
    } catch (e) {
      debugPrint('Failed to register push token: $e');
    }

    // Refresh on rotation
    messaging.onTokenRefresh.listen((newToken) async {
      try {
        await http.post(
          Uri.parse('${ApiConfig.baseUrl}/api/priceproof/devices/register'),
          headers: {
            'Content-Type': 'application/json',
            'Authorization': 'Bearer ${auth.token}',
          },
          body: jsonEncode({
            'platform': platform,
            'pushToken': newToken,
            'deviceLabel': Platform.operatingSystem,
            'appVersion': '0.1.0',
          }),
        );
      } catch (_) {}
    });
  }

  Stream<RemoteMessage> get foregroundMessages =>
      FirebaseMessaging.onMessage;
}
