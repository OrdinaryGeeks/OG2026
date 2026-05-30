import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart' show ApiException;
import 'package:provider/provider.dart';

import '../api/shuffleup_api.dart';
import '../models/table_state.dart';
import '../providers/auth_provider.dart';
import 'table_screen.dart';

class LobbyScreen extends StatefulWidget {
  const LobbyScreen({super.key});

  @override
  State<LobbyScreen> createState() => _LobbyScreenState();
}

class _LobbyScreenState extends State<LobbyScreen> {
  late final ShuffleUpApi _api;
  int? _chips;
  List<TableSummary> _tables = const [];
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    final auth = context.read<AuthProvider>();
    _api = ShuffleUpApi(
      tokenProvider: () => auth.token ?? '',
      onUnauthorized: _handleUnauthorized,
    );
    _refresh();
  }

  /// The server rejected our token (expired or issued by another environment).
  /// Clear the session and return to the gate, which shows the login screen.
  Future<void> _handleUnauthorized() async {
    if (!mounted) return;
    final navigator = Navigator.of(context);
    final messenger = ScaffoldMessenger.of(context);
    await context.read<AuthProvider>().logout();
    if (!mounted) return;
    navigator.popUntil((r) => r.isFirst);
    messenger.showSnackBar(
      const SnackBar(content: Text('Your session expired. Please sign in again.')),
    );
  }

  Future<void> _refresh() async {
    try {
      final chips = await _api.wallet();
      final tables = await _api.tables();
      if (!mounted) return;
      setState(() {
        _chips = chips;
        _tables = tables;
        _error = null;
      });
    } on ApiException catch (e) {
      if (e.statusCode == 401) return; // handled by _handleUnauthorized
      if (mounted) setState(() => _error = 'Could not load the lobby (HTTP ${e.statusCode}).');
    } catch (e) {
      if (mounted) setState(() => _error = 'Could not load the lobby: $e');
    }
  }

  Future<void> _create(bool vsComputer) async {
    final auth = context.read<AuthProvider>();
    setState(() { _busy = true; _error = null; });
    try {
      final id = await _api.createTable(
        name: vsComputer ? "${auth.displayName}'s table" : "${auth.displayName}'s multiplayer table",
        vsComputer: vsComputer,
        botCount: vsComputer ? 2 : 1,
        maxSeats: vsComputer ? 3 : 5,
        displayName: auth.displayName,
      );
      if (!mounted) return;
      await _openTable(id);
    } on ApiException catch (e) {
      if (e.statusCode == 401) return; // handled by _handleUnauthorized
      if (mounted) setState(() => _error = 'Could not create a table (HTTP ${e.statusCode}).');
    } catch (e) {
      if (mounted) setState(() => _error = 'Could not create a table: $e');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _openTable(String id) async {
    final auth = context.read<AuthProvider>();
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => TableScreen(
        tableId: id,
        displayName: auth.displayName,
        userId: auth.userId,
        token: auth.token ?? '',
      ),
    ));
    if (mounted) _refresh(); // refresh chips/tables after returning
  }

  @override
  Widget build(BuildContext context) {
    final auth = context.read<AuthProvider>();
    return Scaffold(
      appBar: AppBar(
        title: const Text('ShuffleUp — Blackjack'),
        actions: [
          Center(
            child: Padding(
              padding: const EdgeInsets.only(right: 12),
              child: Text(_chips == null ? '…' : '$_chips chips',
                  style: const TextStyle(fontWeight: FontWeight.bold)),
            ),
          ),
          IconButton(
            icon: const Icon(Icons.logout),
            onPressed: () => auth.logout(),
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: _refresh,
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            if (_error != null)
              Padding(
                padding: const EdgeInsets.only(bottom: 12),
                child: Text(_error!, style: const TextStyle(color: Colors.red)),
              ),
            FilledButton.icon(
              onPressed: _busy ? null : () => _create(true),
              icon: const Icon(Icons.smart_toy),
              label: const Text('Play vs computer'),
              style: FilledButton.styleFrom(padding: const EdgeInsets.symmetric(vertical: 14)),
            ),
            const SizedBox(height: 8),
            OutlinedButton.icon(
              onPressed: _busy ? null : () => _create(false),
              icon: const Icon(Icons.group_add),
              label: const Text('New multiplayer table'),
              style: OutlinedButton.styleFrom(padding: const EdgeInsets.symmetric(vertical: 14)),
            ),
            const SizedBox(height: 24),
            Text('Open tables', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            if (_tables.isEmpty)
              const Padding(
                padding: EdgeInsets.symmetric(vertical: 12),
                child: Text('No open multiplayer tables. Start one!'),
              ),
            ..._tables.map((t) => Card(
                  child: ListTile(
                    title: Text(t.name),
                    subtitle: Text('${t.seatsTaken}/${t.maxSeats} seated · bet ${t.minBet}–${t.maxBet}'),
                    trailing: FilledButton(
                      onPressed: () => _openTable(t.id),
                      child: const Text('Join'),
                    ),
                  ),
                )),
          ],
        ),
      ),
    );
  }
}
