import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../api/gin_rummy_api.dart';
import '../models/gin_rummy_state.dart';
import '../providers/auth_provider.dart';
import 'gin_rummy_table_screen.dart';

class GinRummyLobbyScreen extends StatefulWidget {
  const GinRummyLobbyScreen({super.key});

  @override
  State<GinRummyLobbyScreen> createState() => _GinRummyLobbyScreenState();
}

class _GinRummyLobbyScreenState extends State<GinRummyLobbyScreen> {
  late final GinRummyApi _api;
  List<GinTableSummary> _tables = const [];
  String _mode = 'Match';
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    final auth = context.read<AuthProvider>();
    _api = GinRummyApi(tokenProvider: () => auth.token ?? '');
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
      final id = await _api.createTable(
        vsComputer: vsComputer, displayName: auth.displayName, scoringMode: _mode);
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
      builder: (_) => GinRummyTableScreen(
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
      appBar: AppBar(title: const Text('Gin Rummy')),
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
            SegmentedButton<String>(
              segments: const [
                ButtonSegment(value: 'Match', label: Text('Match to 100')),
                ButtonSegment(value: 'SingleHand', label: Text('Single hand')),
              ],
              selected: {_mode},
              onSelectionChanged: (s) => setState(() => _mode = s.first),
            ),
            const SizedBox(height: 12),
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
              label: const Text('New 2-player game'),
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
                    subtitle: Text('${t.seatsTaken}/2 seated · '
                        '${t.scoringMode == 'Match' ? 'to ${t.targetScore}' : 'single hand'}'),
                    trailing: FilledButton(onPressed: () => _open(t.id), child: const Text('Join')),
                  ),
                )),
          ],
        ),
      ),
    );
  }
}
