import 'package:flutter/foundation.dart';
import 'package:signalr_netcore/signalr_client.dart';

import '../config.dart';
import '../models/gin_rummy_state.dart';

/// Owns the SignalR connection for one Gin Rummy game. State is pushed
/// per-connection (your hand is private). Mirrors the web `useGinRummyHub` hook.
class GinRummyHub extends ChangeNotifier {
  GinRummyHub({required this.tableId, required this.displayName, required this.token});

  final String tableId;
  final String displayName;
  final String token;

  HubConnection? _conn;
  GinState? state;
  String? error;
  bool connected = false;

  Future<void> connect() async {
    final conn = HubConnectionBuilder()
        .withUrl(
          '${AppConfig.apiBaseUrl}/hubs/shuffleup/ginrummy',
          options: HttpConnectionOptions(accessTokenFactory: () async => token),
        )
        .withAutomaticReconnect()
        .build();
    _conn = conn;

    conn.on('GinState', (args) {
      final data = args?.isNotEmpty == true ? args![0] : null;
      if (data is Map) {
        state = GinState.fromJson(Map<String, dynamic>.from(data));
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

  Future<void> _send(String method, [List<Object>? extra]) async {
    final conn = _conn;
    if (conn == null || conn.state != HubConnectionState.Connected) return;
    error = null;
    try {
      await conn.invoke(method, args: [tableId, ...?extra]);
    } catch (_) {
      error = 'Action failed — try again.';
      notifyListeners();
    }
  }

  Future<void> takeUpcard() => _send('TakeUpcard');
  Future<void> passUpcard() => _send('PassUpcard');
  Future<void> drawStock() => _send('DrawStock');
  Future<void> drawDiscard() => _send('DrawDiscard');
  Future<void> discard(String code, bool knock) => _send('Discard', [code, knock]);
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
