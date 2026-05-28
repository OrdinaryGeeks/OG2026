import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../api/hearts_api.dart';
import '../models/hearts_state.dart';
import '../providers/auth_provider.dart';
import 'hearts_table_screen.dart';

class HeartsLobbyScreen extends StatefulWidget {
  const HeartsLobbyScreen({super.key});

  @override
  State<HeartsLobbyScreen> createState() => _HeartsLobbyScreenState();
}

class _HeartsLobbyScreenState extends State<HeartsLobbyScreen> {
  late final HeartsApi _api;
  List<HeartsTableSummary> _tables = const [];
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    final auth = context.read<AuthProvider>();
    _api = HeartsApi(tokenProvider: () => auth.token ?? '');
    _refresh();
  }

  Future<void> _refresh() async {
    try {
      final tables = await _api.tables();
      if (mounted) setState(() { _tables = tables; _error = null; });
    } catch (_) {
      if (mounted) setState(() => _error = 'Could not load games.');
    }
  }

  Future<void> _create(bool vsComputer) async {
    final auth = context.read<AuthProvider>();
    setState(() { _busy = true; _error = null; });
    try {
      final id = await _api.createTable(vsComputer: vsComputer, displayName: auth.displayName);
      if (mounted) await _open(id);
    } catch (_) {
      if (mounted) setState(() => _error = 'Could not create a game.');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _open(String id) async {
    final auth = context.read<AuthProvider>();
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => HeartsTableScreen(
        tableId: id,
        displayName: auth.displayName,
        userId: auth.userId,
        token: auth.token ?? '',
      ),
    ));
    if (mounted) _refresh();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Hearts')),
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
              label: const Text('New multiplayer game'),
              style: OutlinedButton.styleFrom(padding: const EdgeInsets.symmetric(vertical: 14)),
            ),
            const SizedBox(height: 24),
            Text('Open games', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            if (_tables.isEmpty)
              const Padding(
                padding: EdgeInsets.symmetric(vertical: 12),
                child: Text('No games waiting. Start one!'),
              ),
            ..._tables.map((t) => Card(
                  child: ListTile(
                    title: Text(t.name),
                    subtitle: Text('${t.seatsTaken}/4 seated · to ${t.targetScore}'),
                    trailing: FilledButton(onPressed: () => _open(t.id), child: const Text('Join')),
                  ),
                )),
          ],
        ),
      ),
    );
  }
}
