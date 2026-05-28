// Local notifications for cook target times.
//
// Fires even when the app is backgrounded or the phone screen is off — the
// whole point of this section is "you're standing at the grill, not staring
// at your phone."
//
// One scheduled notification per active session. Notification id is a
// deterministic hash of the session id so re-scheduling (e.g. after the
// user edits the target time mid-cook) cancels and replaces cleanly.

import 'package:flutter/foundation.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:timezone/data/latest_all.dart' as tzdata;
import 'package:timezone/timezone.dart' as tz;

/// Wrapper around flutter_local_notifications that knows nothing about cooks
/// — just "fire this alarm at this absolute time". Higher layers (Cook page)
/// translate session targets into wall-clock times before calling.
class CookAlarmService {
  CookAlarmService._();
  static final CookAlarmService instance = CookAlarmService._();

  final FlutterLocalNotificationsPlugin _plugin = FlutterLocalNotificationsPlugin();
  bool _initialized = false;

  /// Initialize the plugin. Idempotent — safe to call from main() and again
  /// after re-permission flow.
  Future<void> init() async {
    if (_initialized) return;
    tzdata.initializeTimeZones();

    const android = AndroidInitializationSettings('@mipmap/ic_launcher');
    const ios = DarwinInitializationSettings(
      // We request these at scheduling time too; declaring here makes the
      // first-run prompt feel less surprising.
      requestAlertPermission: true,
      requestBadgePermission: false,
      requestSoundPermission: true,
    );
    await _plugin.initialize(
      const InitializationSettings(android: android, iOS: ios),
    );

    // Android 13+ runtime POST_NOTIFICATIONS permission.
    final androidImpl = _plugin.resolvePlatformSpecificImplementation<
        AndroidFlutterLocalNotificationsPlugin>();
    await androidImpl?.requestNotificationsPermission();

    _initialized = true;
  }

  /// Stable notification id from a session id. Hashing keeps two sessions
  /// from colliding even if they share short prefixes; truncating to 31
  /// bits because flutter_local_notifications ids are 32-bit signed.
  int _idForSession(String sessionId) => sessionId.hashCode & 0x7fffffff;

  /// Schedule (or replace) an alarm. Pass [whenLocal] in the user's local
  /// timezone. Cancels first so editing the target time mid-cook works.
  Future<void> scheduleAlarm({
    required String sessionId,
    required String title,
    required String body,
    required DateTime whenLocal,
  }) async {
    if (!_initialized) await init();
    final id = _idForSession(sessionId);
    await _plugin.cancel(id);

    // If the moment already passed, fire immediately rather than scheduling
    // in the past (which iOS silently drops).
    final now = DateTime.now();
    if (!whenLocal.isAfter(now)) {
      await _plugin.show(id, title, body, _details);
      return;
    }

    try {
      await _plugin.zonedSchedule(
        id, title, body,
        tz.TZDateTime.from(whenLocal, tz.local),
        _details,
        androidScheduleMode: AndroidScheduleMode.exactAllowWhileIdle,
        uiLocalNotificationDateInterpretation:
            UILocalNotificationDateInterpretation.absoluteTime,
      );
    } catch (e) {
      // Android 12+ may deny SCHEDULE_EXACT_ALARM; fall back to an inexact
      // schedule so we at least get fired within a few minutes of target.
      if (kDebugMode) {
        debugPrint('Exact alarm scheduling failed, falling back to inexact: $e');
      }
      await _plugin.zonedSchedule(
        id, title, body,
        tz.TZDateTime.from(whenLocal, tz.local),
        _details,
        androidScheduleMode: AndroidScheduleMode.inexactAllowWhileIdle,
        uiLocalNotificationDateInterpretation:
            UILocalNotificationDateInterpretation.absoluteTime,
      );
    }
  }

  Future<void> cancelAlarm(String sessionId) =>
    _plugin.cancel(_idForSession(sessionId));

  /// Cancel every scheduled alarm. Useful on logout.
  Future<void> cancelAll() => _plugin.cancelAll();

  static const _details = NotificationDetails(
    android: AndroidNotificationDetails(
      'grillcook_alarms',
      'Cook timers',
      channelDescription: 'Fires when a cook reaches its target time.',
      importance: Importance.high,
      priority: Priority.high,
      category: AndroidNotificationCategory.alarm,
      playSound: true,
      enableVibration: true,
    ),
    iOS: DarwinNotificationDetails(
      presentAlert: true,
      presentSound: true,
      interruptionLevel: InterruptionLevel.timeSensitive,
    ),
  );
}
