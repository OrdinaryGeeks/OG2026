import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../api/poker_api.dart';
import '../models/poker_state.dart';
import '../providers/auth_provider.dart';
import 'poker_table_screen.dart';

const _variantLabels = {'Holdem': "Texas Hold'em", 'FiveCardDraw': 'Five-Card Draw'};

class PokerLobbyScreen extends StatefulWidget {
  const PokerLobbyScreen({super.key});

  @override
  State<PokerLobbyScreen> createState() => _PokerLobbyScreenState();
}

class _PokerLobbyScreenState extends State<PokerLobbyScreen> {
  late final PokerApi _api;
  List<PokerTableSummary> _tables = const [];
  bool _busy = false;
  String? _error;

  String _variant = 'Holdem';
  String _structure = 'NoLimit';
  String _chipModel = 'WalletBuyIn';
  int _botCount = 3;
  int _buyIn = 400;

  @override
  void initState() {
    super.initState();
    final auth = context.read<AuthProvider>();
    _api = PokerApi(tokenProvider: () => auth.token ?? '');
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
        variant: _variant,
        structure: _structure,
        chipModel: _chipModel,
        vsComputer: vsComputer,
        botCount: _botCount,
        buyIn: _buyIn,
        displayName: auth.displayName,
      );
      if (mounted) await _open(id);
    } catch (_) {
      if (mounted) setState(() => _error = 'Could not create a game (check your chip balance).');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _open(String id) async {
    final auth = context.read<AuthProvider>();
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => PokerTableScreen(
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
      appBar: AppBar(title: const Text('Poker')),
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
            _dropdown('Style', _variant, const {
              'Holdem': "Texas Hold'em",
              'FiveCardDraw': 'Five-Card Draw',
            }, (v) => setState(() => _variant = v)),
            _dropdown('Betting', _structure, const {
              'NoLimit': 'No-Limit',
              'Limit': 'Limit',
            }, (v) => setState(() => _structure = v)),
            _dropdown('Chips', _chipModel, const {
              'WalletBuyIn': 'Wallet buy-in',
              'FixedStack': 'Fixed stacks',
            }, (v) => setState(() => _chipModel = v)),
            _dropdown('Buy-in', '$_buyIn', const {
              '200': '200 chips',
              '400': '400 chips',
              '800': '800 chips',
              '1600': '1600 chips',
            }, (v) => setState(() => _buyIn = int.parse(v))),
            _dropdown('Opponents', '$_botCount', const {
              '1': '1 bot', '2': '2 bots', '3': '3 bots', '4': '4 bots', '5': '5 bots',
            }, (v) => setState(() => _botCount = int.parse(v))),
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
                    subtitle: Text(
                      '${_variantLabels[t.variant] ?? t.variant} · '
                      '${t.structure == 'NoLimit' ? 'No-Limit' : 'Limit'} · '
                      '${t.seatsTaken}/${t.maxSeats} seated · ${t.smallBlind}/${t.bigBlind}',
                    ),
                    trailing: FilledButton(onPressed: () => _open(t.id), child: const Text('Join')),
                  ),
                )),
          ],
        ),
      ),
    );
  }

  Widget _dropdown(String label, String value, Map<String, String> options, ValueChanged<String> onChanged) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        children: [
          SizedBox(width: 96, child: Text(label)),
          Expanded(
            child: DropdownButton<String>(
              isExpanded: true,
              value: value,
              items: options.entries
                  .map((e) => DropdownMenuItem(value: e.key, child: Text(e.value)))
                  .toList(),
              onChanged: (v) { if (v != null) onChanged(v); },
            ),
          ),
        ],
      ),
    );
  }
}
