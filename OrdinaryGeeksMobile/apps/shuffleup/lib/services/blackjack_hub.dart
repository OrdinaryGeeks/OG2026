import 'package:flutter/foundation.dart';
import 'package:signalr_netcore/signalr_client.dart';

import '../config.dart';
import '../models/table_state.dart';

/// Owns the SignalR connection for one blackjack table. Joins on connect,
/// re-joins on reconnect, exposes the latest [TableState] + chip balance, and
/// forwards player actions. Mirrors the web `useBlackjackHub` hook.
class BlackjackHub extends ChangeNotifier {
  BlackjackHub({
    required this.tableId,
    required this.displayName,
    required this.token,
  });

  final String tableId;
  final String displayName;
  final String token;

  HubConnection? _conn;
  TableState? state;
  String? error;
  int? chips;
  bool connected = false;

  Future<void> connect() async {
    final conn = HubConnectionBuilder()
        .withUrl(
          '${AppConfig.apiBaseUrl}/hubs/shuffleup/blackjack',
          options: HttpConnectionOptions(
            accessTokenFactory: () async => token,
          ),
        )
        .withAutomaticReconnect()
        .build();
    _conn = conn;

    conn.on('TableState', (args) {
      final data = args?.isNotEmpty == true ? args![0] : null;
      if (data is Map) {
        state = TableState.fromJson(Map<String, dynamic>.from(data));
        notifyListeners();
      }
    });
    conn.on('ChipsUpdated', (args) {
      final v = args?.isNotEmpty == true ? args![0] : null;
      if (v is int) {
        chips = v;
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
      error = 'Could not connect to the table.';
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

  Future<void> placeBet(int amount) => _send('PlaceBet', [amount]);
  Future<void> hit() => _send('Hit');
  Future<void> stand() => _send('Stand');
  Future<void> doubleDown() => _send('DoubleDown');
  Future<void> split() => _send('Split');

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
