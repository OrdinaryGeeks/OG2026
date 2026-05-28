import 'package:flutter/foundation.dart';
import 'package:signalr_netcore/signalr_client.dart';

import '../config.dart';
import '../models/spades_state.dart';

/// Owns the SignalR connection for one Spades game. State is pushed
/// per-connection (your hand is private). Mirrors the web `useSpadesHub` hook.
class SpadesHub extends ChangeNotifier {
  SpadesHub({required this.tableId, required this.displayName, required this.token});

  final String tableId;
  final String displayName;
  final String token;

  HubConnection? _conn;
  SpadesState? state;
  String? error;
  bool connected = false;

  Future<void> connect() async {
    final conn = HubConnectionBuilder()
        .withUrl(
          '${AppConfig.apiBaseUrl}/hubs/shuffleup/spades',
          options: HttpConnectionOptions(accessTokenFactory: () async => token),
        )
        .withAutomaticReconnect()
        .build();
    _conn = conn;

    conn.on('SpadesState', (args) {
      final data = args?.isNotEmpty == true ? args![0] : null;
      if (data is Map) {
        state = SpadesState.fromJson(Map<String, dynamic>.from(data));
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

  Future<void> _send(String method, [List<Object> args = const []]) async {
    final conn = _conn;
    if (conn == null || conn.state != HubConnectionState.Connected) return;
    error = null;
    try {
      await conn.invoke(method, args: [tableId, ...args]);
    } catch (_) {
      error = 'Action failed — try again.';
      notifyListeners();
    }
  }

  Future<void> placeBid(int bid) => _send('PlaceBid', [bid]);
  Future<void> playCard(String code) => _send('PlayCard', [code]);
  Future<void> startWithBots() => _send('StartWithBots');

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
