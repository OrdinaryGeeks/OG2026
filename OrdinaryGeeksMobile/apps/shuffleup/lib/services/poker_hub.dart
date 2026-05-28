import 'package:flutter/foundation.dart';
import 'package:signalr_netcore/signalr_client.dart';

import '../config.dart';
import '../models/poker_state.dart';

/// Owns the SignalR connection for one poker table. State is pushed
/// per-connection (your hole cards are private). Mirrors the web `usePokerHub` hook.
class PokerHub extends ChangeNotifier {
  PokerHub({required this.tableId, required this.displayName, required this.token});

  final String tableId;
  final String displayName;
  final String token;

  HubConnection? _conn;
  PokerState? state;
  String? error;
  bool connected = false;
  int? chips;

  Future<void> connect() async {
    final conn = HubConnectionBuilder()
        .withUrl(
          '${AppConfig.apiBaseUrl}/hubs/shuffleup/poker',
          options: HttpConnectionOptions(accessTokenFactory: () async => token),
        )
        .withAutomaticReconnect()
        .build();
    _conn = conn;

    conn.on('PokerState', (args) {
      final data = args?.isNotEmpty == true ? args![0] : null;
      if (data is Map) {
        state = PokerState.fromJson(Map<String, dynamic>.from(data));
        notifyListeners();
      }
    });
    conn.on('ChipsUpdated', (args) {
      final v = args?.isNotEmpty == true ? args![0] : null;
      if (v is int) { chips = v; notifyListeners(); }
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

  Future<void> act(String action, [int amount = 0]) => _send('Act', [action, amount]);
  Future<void> discard(List<String> codes) => _send('Discard', [codes]);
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
