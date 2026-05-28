import 'package:flutter/material.dart';

import '../models/poker_state.dart';
import '../services/poker_hub.dart';

class PokerTableScreen extends StatefulWidget {
  const PokerTableScreen({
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
  State<PokerTableScreen> createState() => _PokerTableScreenState();
}

class _PokerTableScreenState extends State<PokerTableScreen> {
  late final PokerHub _hub;

  @override
  void initState() {
    super.initState();
    _hub = PokerHub(tableId: widget.tableId, displayName: widget.displayName, token: widget.token);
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
              title: Text(state?.name ?? 'Poker'),
            ),
            body: !_hub.connected || state == null
                ? const Center(child: CircularProgressIndicator())
                : _Body(hub: _hub, state: state, myId: widget.userId),
          );
        },
      ),
    );
  }
}

class _Body extends StatefulWidget {
  const _Body({required this.hub, required this.state, required this.myId});

  final PokerHub hub;
  final PokerState state;
  final String myId;

  @override
  State<_Body> createState() => _BodyState();
}

class _BodyState extends State<_Body> {
  double _raiseTo = 0;
  final Set<String> _selected = {};
  int _lastSeat = -2;
  String _lastPhase = '';

  @override
  Widget build(BuildContext context) {
    final state = widget.state;
    final hub = widget.hub;
    final youSeat = state.youSeat;
    final mySeat = youSeat != null ? state.seats[youSeat] : null;
    final myTurn = state.currentUserId == widget.myId;
    final la = state.yourActions;
    final isLimit = state.structure == 'Limit';

    // Reset transient controls when the turn / phase changes.
    if (state.currentSeatIndex != _lastSeat || state.phase != _lastPhase) {
      _lastSeat = state.currentSeatIndex;
      _lastPhase = state.phase;
      _raiseTo = (la?.minRaiseTo ?? 0).toDouble();
      if (state.phase != 'Drawing') _selected.clear();
    }

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (hub.error != null)
          Padding(
            padding: const EdgeInsets.only(bottom: 8),
            child: Text(hub.error!, style: const TextStyle(color: Colors.red)),
          ),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(12),
            child: Column(
              children: [
                Text('Pot ${state.pot}', style: const TextStyle(fontSize: 22, fontWeight: FontWeight.bold)),
                Text('${state.streetLabel}${state.currentBet > 0 ? ' · bet ${state.currentBet}' : ''}',
                    style: const TextStyle(fontSize: 12)),
                const SizedBox(height: 8),
                if (state.board.isEmpty)
                  Text(state.variant == 'Holdem' ? 'No community cards yet.' : 'Five-Card Draw',
                      style: const TextStyle(color: Colors.grey))
                else
                  Wrap(spacing: 6, children: state.board.map((c) => _Card(code: c)).toList()),
              ],
            ),
          ),
        ),
        const SizedBox(height: 12),
        Text(_statusLine(state, myTurn), style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 12),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: state.seats
              .map((s) => _SeatCard(
                    seat: s,
                    isYou: s.index == youSeat,
                    isTurn: s.index == state.currentSeatIndex,
                    isWinner: s.index == state.winningSeatIndex,
                  ))
              .toList(),
        ),
        const SizedBox(height: 16),

        if (state.phase == 'WaitingForPlayers') ...[
          Text('Waiting for players (${state.seats.where((s) => s.occupied).length}/${state.seats.length})…'),
          if (youSeat == 0)
            Padding(
              padding: const EdgeInsets.only(top: 8),
              child: FilledButton(onPressed: hub.startWithBots, child: const Text('Start now (fill with bots)')),
            ),
        ],

        if (state.phase == 'Betting' && myTurn && la != null) _betControls(state, hub, la, isLimit),

        if (state.phase == 'Drawing' && myTurn) ...[
          Text('Select up to ${state.drawDiscardMax} cards to replace, then draw.'),
          const SizedBox(height: 8),
          FilledButton(
            onPressed: () { hub.discard(_selected.toList()); _selected.clear(); },
            child: Text(_selected.isEmpty ? 'Stand pat' : 'Draw ${_selected.length}'),
          ),
        ],

        if ((state.phase == 'HandComplete' || state.phase == 'GameOver') && state.lastHand != null)
          _handResult(state, youSeat),

        if (state.phase == 'GameOver')
          Padding(
            padding: const EdgeInsets.symmetric(vertical: 12),
            child: Text(
              state.winningSeatIndex == youSeat ? 'You win the game!' : 'Game over.',
              style: TextStyle(
                fontSize: 20,
                fontWeight: FontWeight.bold,
                color: state.winningSeatIndex == youSeat ? Colors.green : Colors.red,
              ),
            ),
          ),

        if (mySeat?.cards != null) ...[
          const SizedBox(height: 16),
          Text(
            'Your hand${mySeat!.folded ? ' · folded' : ''}${mySeat.allIn ? ' · all-in' : ''} · stack ${mySeat.stack}',
            style: const TextStyle(letterSpacing: 1, fontSize: 12),
          ),
          const SizedBox(height: 6),
          Wrap(
            spacing: 6,
            runSpacing: 6,
            children: mySeat.cards!.map((code) {
              final selectable = state.phase == 'Drawing' && myTurn;
              final sel = _selected.contains(code);
              return GestureDetector(
                onTap: selectable ? () => _toggle(code, state.drawDiscardMax) : null,
                child: _Card(code: code, raised: sel),
              );
            }).toList(),
          ),
        ],
      ],
    );
  }

  void _toggle(String code, int max) {
    setState(() {
      if (_selected.contains(code)) {
        _selected.remove(code);
      } else if (_selected.length < max) {
        _selected.add(code);
      }
    });
  }

  Widget _betControls(PokerState state, PokerHub hub, PokerLegalActions la, bool isLimit) {
    final min = la.minRaiseTo.toDouble();
    final max = la.maxRaiseTo.toDouble();
    final raise = _raiseTo.clamp(min, max);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            if (la.canFold)
              OutlinedButton(onPressed: () => hub.act('Fold'), child: const Text('Fold')),
            if (la.canCheck)
              FilledButton(onPressed: () => hub.act('Check'), child: const Text('Check')),
            if (la.canCall)
              FilledButton(onPressed: () => hub.act('Call'), child: Text('Call ${state.toCall}')),
            if ((la.canBet || la.canRaise) && isLimit)
              FilledButton(
                onPressed: () => hub.act(la.canBet ? 'Bet' : 'Raise', la.minRaiseTo),
                child: Text('${la.canBet ? 'Bet' : 'Raise'} ${la.minRaiseTo}'),
              ),
          ],
        ),
        if ((la.canBet || la.canRaise) && !isLimit) ...[
          const SizedBox(height: 8),
          if (max > min)
            Slider(
              value: raise,
              min: min,
              max: max,
              onChanged: (v) => setState(() => _raiseTo = v),
            ),
          Wrap(
            spacing: 8,
            children: [
              FilledButton(
                onPressed: () => hub.act(la.canBet ? 'Bet' : 'Raise', raise.round()),
                child: Text('${la.canBet ? 'Bet' : 'Raise to'} ${raise.round()}'),
              ),
              OutlinedButton(
                onPressed: () => hub.act(la.canBet ? 'Bet' : 'Raise', la.maxRaiseTo),
                child: Text('All-in ${la.maxRaiseTo}'),
              ),
            ],
          ),
        ],
      ],
    );
  }

  Widget _handResult(PokerState state, int? youSeat) {
    final summary = state.lastHand!;
    final rows = summary.seats.where((r) => r.won || r.showedDown).map((r) {
      final seat = state.seats[r.seat];
      final who = r.seat == youSeat ? 'You' : seat.displayName;
      return Text(
        '$who: ${r.handLabel ?? (r.won ? 'wins' : '')} '
        '${r.netChips >= 0 ? '+' : ''}${r.netChips}',
        style: TextStyle(color: r.won ? Colors.green : Colors.grey),
      );
    }).toList();
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 8),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Hand result · pot ${summary.pot}', style: const TextStyle(letterSpacing: 1, fontSize: 12)),
          ...rows,
          if (state.phase == 'HandComplete') const Text('Next hand starting…'),
        ],
      ),
    );
  }

  String _statusLine(PokerState s, bool myTurn) {
    switch (s.phase) {
      case 'WaitingForPlayers':
        return 'Waiting for players';
      case 'Betting':
        return '${myTurn ? 'Your turn' : 'Betting'} · ${s.streetLabel}';
      case 'Drawing':
        return myTurn ? 'Your turn to draw' : 'Players are drawing…';
      case 'Showdown':
      case 'HandComplete':
        return 'Showdown';
      case 'GameOver':
        return 'Game over';
      default:
        return '';
    }
  }
}

class _SeatCard extends StatelessWidget {
  const _SeatCard({required this.seat, required this.isYou, required this.isTurn, required this.isWinner});

  final PokerSeat seat;
  final bool isYou;
  final bool isTurn;
  final bool isWinner;

  @override
  Widget build(BuildContext context) {
    if (!seat.occupied) {
      return const SizedBox(
        width: 150,
        child: Card(child: Padding(padding: EdgeInsets.all(10), child: Text('Empty'))),
      );
    }
    return Opacity(
      opacity: seat.folded ? 0.5 : 1,
      child: SizedBox(
        width: 150,
        child: Card(
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(8),
            side: isTurn ? const BorderSide(color: Colors.amber, width: 2) : BorderSide.none,
          ),
          child: Padding(
            padding: const EdgeInsets.all(10),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  '${isYou ? 'You' : seat.displayName}${seat.isBot ? ' (CPU)' : ''}'
                  '${seat.isButton ? ' · D' : ''}${isWinner ? ' 🏆' : ''}',
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
                Text('${seat.stack} chips', style: const TextStyle(fontSize: 12, color: Colors.amber)),
                Text(
                  seat.folded
                      ? 'Folded'
                      : seat.allIn
                          ? 'All-in'
                          : seat.committedThisRound > 0
                              ? 'Bet ${seat.committedThisRound}'
                              : 'In',
                  style: const TextStyle(fontSize: 12, color: Colors.grey),
                ),
                if (seat.cards != null && !isYou)
                  Padding(
                    padding: const EdgeInsets.only(top: 6),
                    child: Wrap(spacing: 4, children: seat.cards!.map((c) => _Card(code: c)).toList()),
                  ),
                if (seat.handLabel != null)
                  Text(seat.handLabel!, style: const TextStyle(fontSize: 11, color: Colors.green)),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _Card extends StatelessWidget {
  const _Card({required this.code, this.raised = false});

  final String code;
  final bool raised;
  static const _suits = {'C': '♣', 'D': '♦', 'H': '♥', 'S': '♠'};

  @override
  Widget build(BuildContext context) {
    final suit = code.substring(code.length - 1);
    final rank = code.substring(0, code.length - 1);
    final red = suit == 'D' || suit == 'H';
    return Transform.translate(
      offset: Offset(0, raised ? -10 : 0),
      child: Container(
        width: 40,
        height: 56,
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(6),
          border: raised ? Border.all(color: Colors.amber, width: 2) : null,
          boxShadow: const [BoxShadow(color: Colors.black26, blurRadius: 2, offset: Offset(0, 1))],
        ),
        child: Center(
          child: Text('$rank${_suits[suit] ?? suit}',
              style: TextStyle(
                color: red ? Colors.red.shade700 : Colors.black87,
                fontWeight: FontWeight.bold,
              )),
        ),
      ),
    );
  }
}
