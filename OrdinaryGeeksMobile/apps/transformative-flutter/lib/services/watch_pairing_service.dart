import 'package:flutter/services.dart';

import 'api_service.dart';

/// Bridges the Flutter app to the Wearable Data Layer on the Android side,
/// so the phone can push credentials and workout-control commands to a
/// paired Galaxy Watch running the OrdinaryGeeks Watch app.
class WatchPairingService {
  WatchPairingService._();
  static final WatchPairingService instance = WatchPairingService._();

  static const _channel = MethodChannel('tlife/watch_pairing');

  /// Returns the number of paired nodes that ack'd the message. Zero means
  /// no watch is reachable (off, out of range, or no app installed yet).
  Future<int> pairPairedWatches() async {
    final api = ApiService.instance;
    final token = api.auth?.token;
    final baseUrl = api.baseUrl;
    if (token == null || token.isEmpty || baseUrl.isEmpty) {
      throw PairingException('Sign in first so we have a token to send.');
    }
    return _invoke('sendPairingMessage', {
      'apiBase': baseUrl,
      'token': token,
    });
  }

  /// Tells the watch to begin a workout session. Server-side session id is
  /// supplied so the watch's sample posts target the right row.
  Future<int> startWorkout({
    required String sessionId,
    required String workoutName,
    required String workoutType,
  }) =>
      _invoke('sendWorkoutStart', {
        'sessionId': sessionId,
        'workoutName': workoutName,
        'workoutType': workoutType,
      });

  /// Tells the watch to end the in-progress workout (stops Health Services).
  Future<int> stopWorkout() => _invoke('sendWorkoutStop', const {});

  Future<int> _invoke(String method, Map<String, dynamic> args) async {
    try {
      final count = await _channel.invokeMethod<int>(method, args);
      return count ?? 0;
    } on PlatformException catch (e) {
      throw PairingException(e.message ?? 'Watch message failed.');
    } on MissingPluginException {
      throw PairingException('Watch integration is Android-only.');
    }
  }
}

class PairingException implements Exception {
  final String message;
  PairingException(this.message);
  @override
  String toString() => message;
}
