import 'package:flutter/material.dart';

import '../models/hearts_state.dart';
import '../services/hearts_hub.dart';

class HeartsTableScreen extends StatefulWidget {
  const HeartsTableScreen({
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
  State<HeartsTableScreen> createState() => _HeartsTableScreenState();
}

class _HeartsTableScreenState extends State<HeartsTableScreen> {
  late final HeartsHub _hub;
  final Set<String> _selected = {};

  @override
  void initState() {
    super.initState();
    _hub = HeartsHub(tableId: widget.tableId, displayName: widget.displayName, token: widget.token);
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

  void _toggle(String code) {
    setState(() {
      if (_selected.contains(code)) {
        _selected.remove(code);
      } else if (_selected.length < 3) {
        _selected.add(code);
      }
    });
  }

  Future<void> _submitPass() async {
    await _hub.passCards(_selected.toList());
    setState(_selected.clear);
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
              title: Text(state?.name ?? 'Hearts'),
            ),
            body: !_hub.connected || state == null
                ? const Center(child: CircularProgressIndicator())
                : _body(context, state),
          );
        },
      ),
    );
  }

  Widget _body(BuildContext context, HeartsState state) {
    final youSeat = state.youSeat;
    final mySeat = youSeat != null ? state.seats[youSeat] : null;
    final myTurn = state.currentUserId == widget.userId;
    final passing = state.phase == 'Passing' && mySeat != null && !mySeat.hasPassed;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (_hub.error != null)
          Padding(
            padding: const EdgeInsets.only(bottom: 8),
            child: Text(_hub.error!, style: const TextStyle(color: Colors.red)),
          ),
        Text(_statusLine(state, myTurn), style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 12),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: state.seats
              .map((s) => _SeatCard(
                    seat: s,
                    isYou: s.index == youSeat,
                    isTurn: state.phase == 'Playing' && s.index == state.currentSeatIndex,
                    passing: state.phase == 'Passing',
                  ))
              .toList(),
        ),
        const SizedBox(height: 16),
        const Text('CURRENT TRICK', style: TextStyle(letterSpacing: 1, fontSize: 12)),
        const SizedBox(height: 6),
        if (state.currentTrick.isEmpty)
          const Text('No cards played yet.')
        else
          Wrap(
            spacing: 10,
            children: state.currentTrick
                .map((p) => Column(children: [
                      _Card(code: p.card),
                      Text(state.seats[p.seat].displayName, style: const TextStyle(fontSize: 11)),
                    ]))
                .toList(),
          ),
        const SizedBox(height: 16),

        if (state.phase == 'WaitingForPlayers') ...[
          Text('Waiting for players (${state.seats.where((s) => s.occupied).length}/4)…'),
          if (youSeat == 0)
            Padding(
              padding: const EdgeInsets.only(top: 8),
              child: FilledButton(onPressed: _hub.startWithBots, child: const Text('Start now (fill with bots)')),
            ),
        ],

        if (passing) ...[
          Text('Pass 3 cards ${_directionText(state.passDirection)} (${_selected.length}/3)'),
          const SizedBox(height: 6),
          FilledButton(
            onPressed: _selected.length == 3 ? _submitPass : null,
            child: const Text('Pass cards'),
          ),
        ],

        if (state.phase == 'Passing' && mySeat != null && mySeat.hasPassed)
          const Text('Cards passed. Waiting for the others…'),

        if (state.phase == 'GameOver')
          Padding(
            padding: const EdgeInsets.symmetric(vertical: 12),
            child: Text(
              state.winningSeat == youSeat
                  ? 'You win!'
                  : '${state.seats[state.winningSeat ?? 0].displayName} wins',
              style: TextStyle(
                fontSize: 20,
                fontWeight: FontWeight.bold,
                color: state.winningSeat == youSeat ? Colors.green : Colors.red,
              ),
            ),
          ),

        if (state.phase == 'HandComplete' && state.lastHand != null) ...[
          const Text('HAND RESULT', style: TextStyle(letterSpacing: 1, fontSize: 12)),
          if (state.lastHand!.moonSeat != null)
            Text('${state.seats[state.lastHand!.moonSeat!].displayName} shot the moon!',
                style: const TextStyle(color: Colors.green, fontWeight: FontWeight.bold)),
          ...state.lastHand!.seats.map((r) => Text(
                '${r.seat == youSeat ? 'You' : state.seats[r.seat].displayName}: took ${r.pointsTaken} → +${r.delta}',
                style: TextStyle(color: r.delta > 0 ? Colors.red : Colors.green),
              )),
          const Text('Next hand starting…'),
        ],

        if (mySeat?.hand != null) ...[
          const SizedBox(height: 16),
          const Text('Your hand', style: TextStyle(letterSpacing: 1, fontSize: 12)),
          const SizedBox(height: 6),
          Wrap(
            spacing: 6,
            runSpacing: 6,
            children: mySeat!.hand!.map((code) {
              final selected = _selected.contains(code);
              final canPlay = state.phase == 'Playing' && myTurn && (mySeat.legalCards?.contains(code) ?? false);
              final interactive = passing || canPlay;
              return Opacity(
                opacity: interactive ? 1 : 0.5,
                child: GestureDetector(
                  onTap: interactive ? () => (passing ? _toggle(code) : _hub.playCard(code)) : null,
                  child: _Card(code: code, highlight: selected),
                ),
              );
            }).toList(),
          ),
        ],
      ],
    );
  }

  String _directionText(String dir) {
    switch (dir) {
      case 'Left':
        return 'to your left';
      case 'Right':
        return 'to your right';
      case 'Across':
        return 'across';
      default:
        return '';
    }
  }

  String _statusLine(HeartsState s, bool myTurn) {
    switch (s.phase) {
      case 'WaitingForPlayers':
        return 'Waiting for players';
      case 'Passing':
        return 'Passing ${_directionText(s.passDirection)}';
      case 'Playing':
        return '${myTurn ? 'Your turn' : 'Playing'} · trick ${s.trickNumber + 1}/13'
            '${s.heartsBroken ? ' · hearts broken' : ''}';
      case 'HandComplete':
        return 'Hand complete';
      case 'GameOver':
        return 'Game over';
      default:
        return '';
    }
  }
}

class _SeatCard extends StatelessWidget {
  const _SeatCard({required this.seat, required this.isYou, required this.isTurn, required this.passing});

  final HeartsSeat seat;
  final bool isYou;
  final bool isTurn;
  final bool passing;

  @override
  Widget build(BuildContext context) {
    if (!seat.occupied) {
      return const SizedBox(
        width: 150,
        child: Card(child: Padding(padding: EdgeInsets.all(10), child: Text('Empty'))),
      );
    }
    return SizedBox(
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
              Text('${isYou ? 'You' : seat.displayName}${seat.isBot ? ' (CPU)' : ''}',
                  style: const TextStyle(fontWeight: FontWeight.bold)),
              Text('score ${seat.score}', style: const TextStyle(fontSize: 12)),
              Text('this hand +${seat.handPoints}', style: const TextStyle(fontSize: 12)),
              if (passing)
                Text(seat.hasPassed ? 'passed' : 'choosing…',
                    style: const TextStyle(fontSize: 12, color: Colors.grey)),
            ],
          ),
        ),
      ),
    );
  }
}

class _Card extends StatelessWidget {
  const _Card({required this.code, this.highlight = false});

  final String code;
  final bool highlight;
  static const _suits = {'C': '♣', 'D': '♦', 'H': '♥', 'S': '♠'};

  @override
  Widget build(BuildContext context) {
    final suit = code.substring(code.length - 1);
    final rank = code.substring(0, code.length - 1);
    final red = suit == 'D' || suit == 'H';
    return Container(
      width: 40,
      height: 56,
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(6),
        border: highlight ? Border.all(color: Colors.amber, width: 3) : null,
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
