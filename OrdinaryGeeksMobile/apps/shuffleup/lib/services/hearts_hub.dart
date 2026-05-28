import 'package:flutter/foundation.dart';
import 'package:signalr_netcore/signalr_client.dart';

import '../config.dart';
import '../models/hearts_state.dart';

/// Owns the SignalR connection for one Hearts game. State is pushed
/// per-connection (your hand is private). Mirrors the web `useHeartsHub` hook.
class HeartsHub extends ChangeNotifier {
  HeartsHub({required this.tableId, required this.displayName, required this.token});

  final String tableId;
  final String displayName;
  final String token;

  HubConnection? _conn;
  HeartsState? state;
  String? error;
  bool connected = false;

  Future<void> connect() async {
    final conn = HubConnectionBuilder()
        .withUrl(
          '${AppConfig.apiBaseUrl}/hubs/shuffleup/hearts',
          options: HttpConnectionOptions(accessTokenFactory: () async => token),
        )
        .withAutomaticReconnect()
        .build();
    _conn = conn;

    conn.on('HeartsState', (args) {
      final data = args?.isNotEmpty == true ? args![0] : null;
      if (data is Map) {
        state = HeartsState.fromJson(Map<String, dynamic>.from(data));
        notifyListeners();
      }
    });
    conn.on('Error', (args) {
      final v = args?.isNotEmpty == true ? args![0] : null;
      error = v?.toString();
      notifyListeners();
    });
    conn.onreconnected(({connectionId}) {
      conn.invoke('JoinTable', args: [tableId, displayName]);
    });

    try {
      await conn.start();
      connected = true;
      await conn.invoke('JoinTable', args: [tableId, displayName]);
      notifyListeners();
    } catch (_) {
      error = 'Could not connect to the game.';
      notifyListeners();
    }
  }

  Future<void> passCards(List<String> codes) async {
    final conn = _conn;
    if (conn == null || conn.state != HubConnectionState.Connected) return;
    error = null;
    try {
      await conn.invoke('PassCards', args: [tableId, codes]);
    } catch (_) {
      error = 'Action failed — try again.';
      notifyListeners();
    }
  }

  Future<void> playCard(String code) async {
    final conn = _conn;
    if (conn == null || conn.state != HubConnectionState.Connected) return;
    error = null;
    try {
      await conn.invoke('PlayCard', args: [tableId, code]);
    } catch (_) {
      error = 'Action failed — try again.';
      notifyListeners();
    }
  }

  Future<void> startWithBots() async {
    final conn = _conn;
    if (conn == null || conn.state != HubConnectionState.Connected) return;
    try {
      await conn.invoke('StartWithBots', args: [tableId]);
    } catch (_) {/* ignore */}
  }

  Future<void> leaveTable() async {
    final conn = _conn;
    if (conn != null && conn.state == HubConnectionState.Connected) {
      try {
        await conn.invoke('LeaveTable', args: [tableId]);
      } catch (_) {/* ignore */}
    }
  }

  @override
  void dispose() {
    _conn?.stop();
    _conn = null;
    super.dispose();
  }
}
