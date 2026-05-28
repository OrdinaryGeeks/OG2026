import 'package:flutter/material.dart';

import '../models/table_state.dart';
import '../services/blackjack_hub.dart';

class TableScreen extends StatefulWidget {
  const TableScreen({
    super.key,
    required this.tableId,
    required this.displayName,
    required this.userId,
    required this.token,
  });

  final String tableId;
  final String displayName;
  final String userId;
  final String token;

  @override
  State<TableScreen> createState() => _TableScreenState();
}

class _TableScreenState extends State<TableScreen> {
  late final BlackjackHub _hub;

  @override
  void initState() {
    super.initState();
    _hub = BlackjackHub(
      tableId: widget.tableId,
      displayName: widget.displayName,
      token: widget.token,
    );
    _hub.connect();
  }

  @override
  void dispose() {
    _hub.dispose();
    super.dispose();
  }

  Future<void> _leave() async {
    await _hub.leaveTable();
    if (mounted) Navigator.of(context).pop();
  }

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) async {
        if (!didPop) await _leave();
      },
      child: ListenableBuilder(
        listenable: _hub,
        builder: (context, _) {
          final state = _hub.state;
          return Scaffold(
            appBar: AppBar(
              leading: IconButton(icon: const Icon(Icons.arrow_back), onPressed: _leave),
              title: Text(state?.name ?? 'ShuffleUp'),
              actions: [
                Center(
                  child: Padding(
                    padding: const EdgeInsets.only(right: 12),
                    child: Text(_hub.chips == null ? '…' : '${_hub.chips} chips',
                        style: const TextStyle(fontWeight: FontWeight.bold)),
                  ),
                ),
              ],
            ),
            body: !_hub.connected || state == null
                ? const Center(child: CircularProgressIndicator())
                : _TableBody(hub: _hub, state: state, myId: widget.userId),
          );
        },
      ),
    );
  }
}

class _TableBody extends StatefulWidget {
  const _TableBody({required this.hub, required this.state, required this.myId});

  final BlackjackHub hub;
  final TableState state;
  final String myId;

  @override
  State<_TableBody> createState() => _TableBodyState();
}

class _TableBodyState extends State<_TableBody> {
  @override
  Widget build(BuildContext context) {
    final state = widget.state;
    SeatView? mySeat;
    for (final s in state.seats) {
      if (s.userId == widget.myId) { mySeat = s; break; }
    }
    final myTurn = state.phase == 'PlayerTurns' && state.currentUserId == widget.myId;
    final canBet = state.phase == 'Betting' && mySeat != null && mySeat.pendingBet == 0;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (widget.hub.error != null)
          Padding(
            padding: const EdgeInsets.only(bottom: 8),
            child: Text(widget.hub.error!, style: const TextStyle(color: Colors.red)),
          ),
        Text(_phaseLabel(state.phase), style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 12),
        const Text('DEALER', style: TextStyle(letterSpacing: 1, fontSize: 12)),
        const SizedBox(height: 4),
        _CardRow(cards: state.dealer.cards),
        if (!state.dealer.holeHidden) Text('Value: ${state.dealer.value}'),
        const Divider(height: 32),
        const Text('PLAYERS', style: TextStyle(letterSpacing: 1, fontSize: 12)),
        const SizedBox(height: 8),
        ...state.seats.where((s) => s.occupied).map((s) => _SeatTile(
              seat: s,
              isYou: s.userId == widget.myId,
              isActiveSeat: state.phase == 'PlayerTurns' && s.index == state.currentSeatIndex,
            )),
        const SizedBox(height: 16),
        if (canBet) _BetControls(state: state, chips: widget.hub.chips, onBet: widget.hub.placeBet),
        if (state.phase == 'Betting' && (mySeat?.pendingBet ?? 0) > 0)
          Text('Bet placed: ${mySeat!.pendingBet}. Waiting for the deal…'),
        if (myTurn && state.actions != null) _ActionControls(hub: widget.hub, actions: state.actions!),
        if (state.phase == 'PlayerTurns' && !myTurn) const Text('Waiting for other players…'),
      ],
    );
  }

  String _phaseLabel(String phase) {
    switch (phase) {
      case 'Betting':
        return 'Place your bets';
      case 'PlayerTurns':
        return 'In play';
      case 'DealerPlay':
        return 'Dealer playing';
      case 'Settled':
        return 'Round over — next round shortly';
      default:
        return phase;
    }
  }
}

class _BetControls extends StatelessWidget {
  const _BetControls({required this.state, required this.chips, required this.onBet});

  final TableState state;
  final int? chips;
  final Future<void> Function(int) onBet;

  @override
  Widget build(BuildContext context) {
    final options = <int>{state.minBet, state.minBet * 2, state.minBet * 5, state.minBet * 10}
        .where((b) => b <= state.maxBet && (chips == null || b <= chips!))
        .toList();
    return Wrap(
      spacing: 8,
      runSpacing: 8,
      children: [
        const Text('Bet:'),
        ...options.map((b) => FilledButton(onPressed: () => onBet(b), child: Text('$b'))),
      ],
    );
  }
}

class _ActionControls extends StatelessWidget {
  const _ActionControls({required this.hub, required this.actions});

  final BlackjackHub hub;
  final LegalActions actions;

  @override
  Widget build(BuildContext context) {
    return Wrap(
      spacing: 8,
      runSpacing: 8,
      children: [
        FilledButton(onPressed: actions.canHit ? hub.hit : null, child: const Text('Hit')),
        FilledButton(onPressed: actions.canStand ? hub.stand : null, child: const Text('Stand')),
        OutlinedButton(onPressed: actions.canDouble ? hub.doubleDown : null, child: const Text('Double')),
        OutlinedButton(onPressed: actions.canSplit ? hub.split : null, child: const Text('Split')),
      ],
    );
  }
}

class _SeatTile extends StatelessWidget {
  const _SeatTile({required this.seat, required this.isYou, required this.isActiveSeat});

  final SeatView seat;
  final bool isYou;
  final bool isActiveSeat;

  @override
  Widget build(BuildContext context) {
    return Card(
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(8),
        side: isActiveSeat ? const BorderSide(color: Colors.amber, width: 2) : BorderSide.none,
      ),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('${isYou ? 'You' : seat.displayName}${seat.isBot ? ' (CPU)' : ''}',
                style: const TextStyle(fontWeight: FontWeight.bold)),
            if (seat.hands.isEmpty && seat.pendingBet > 0) Text('Bet ${seat.pendingBet}'),
            ...seat.hands.map((h) => Padding(
                  padding: const EdgeInsets.only(top: 8),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      _CardRow(cards: h.cards),
                      Text(
                        '${h.value}${h.isSoft ? ' (soft)' : ''}'
                        '${h.isBlackjack ? ' · Blackjack' : ''}'
                        '${h.outcome != 'Pending' ? ' · ${h.outcome}' : ''}',
                        style: TextStyle(color: _outcomeColor(h.outcome)),
                      ),
                    ],
                  ),
                )),
          ],
        ),
      ),
    );
  }

  Color? _outcomeColor(String outcome) {
    switch (outcome) {
      case 'Win':
      case 'Blackjack':
        return Colors.green;
      case 'Lose':
      case 'Bust':
        return Colors.red;
      case 'Push':
        return Colors.amber;
      default:
        return null;
    }
  }
}

class _CardRow extends StatelessWidget {
  const _CardRow({required this.cards});

  final List<String> cards;

  @override
  Widget build(BuildContext context) {
    return Wrap(spacing: 6, runSpacing: 6, children: cards.map((c) => _CardChip(code: c)).toList());
  }
}

class _CardChip extends StatelessWidget {
  const _CardChip({required this.code});

  final String code;
  static const _suits = {'C': '♣', 'D': '♦', 'H': '♥', 'S': '♠'};

  @override
  Widget build(BuildContext context) {
    if (code == '??') {
      return Container(
        width: 38,
        height: 54,
        decoration: BoxDecoration(color: Colors.indigo, borderRadius: BorderRadius.circular(6)),
      );
    }
    final suit = code.substring(code.length - 1);
    final rank = code.substring(0, code.length - 1);
    final red = suit == 'D' || suit == 'H';
    return Container(
      width: 38,
      height: 54,
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(6),
        boxShadow: const [BoxShadow(color: Colors.black26, blurRadius: 2, offset: Offset(0, 1))],
      ),
      child: Center(
        child: Text('$rank${_suits[suit] ?? suit}',
            style: TextStyle(
              color: red ? Colors.red.shade700 : Colors.black87,
              fontWeight: FontWeight.bold,
            )),
      ),
    );
  }
}
