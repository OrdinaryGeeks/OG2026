import 'package:flutter/material.dart';

import '../models/gin_rummy_state.dart';
import '../services/gin_rummy_hub.dart';

class GinRummyTableScreen extends StatefulWidget {
  const GinRummyTableScreen({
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
  State<GinRummyTableScreen> createState() => _GinRummyTableScreenState();
}

class _GinRummyTableScreenState extends State<GinRummyTableScreen> {
  late final GinRummyHub _hub;
  bool _knock = false;

  @override
  void initState() {
    super.initState();
    _hub = GinRummyHub(tableId: widget.tableId, displayName: widget.displayName, token: widget.token);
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
              title: Text(state?.name ?? 'Gin Rummy'),
            ),
            body: !_hub.connected || state == null
                ? const Center(child: CircularProgressIndicator())
                : _body(context, state),
          );
        },
      ),
    );
  }

  Widget _body(BuildContext context, GinState state) {
    final youSeat = state.youSeat;
    final mySeat = youSeat != null ? state.seats[youSeat] : null;
    final myTurn = state.currentUserId == widget.userId;
    final matchMode = state.scoringMode == 'Match';

    final upcardStep = state.phase == 'UpcardDecision' && myTurn;
    final drawStep = state.phase == 'Playing' && myTurn && mySeat != null && !mySeat.hasDrawn;
    final discardStep = state.phase == 'Playing' && myTurn && mySeat != null && mySeat.hasDrawn;
    final deadwood = (state.yourDeadwood ?? const []).toSet();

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
                    isTurn: s.index == state.currentSeatIndex,
                    matchMode: matchMode,
                  ))
              .toList(),
        ),
        const SizedBox(height: 16),

        Row(
          children: [
            Column(children: [
              const _CardBack(),
              Text('Stock · ${state.stockCount}', style: const TextStyle(fontSize: 11)),
            ]),
            const SizedBox(width: 24),
            Column(children: [
              state.discardTop != null ? _Card(code: state.discardTop!) : const _CardSlot(),
              const Text('Discard', style: TextStyle(fontSize: 11)),
            ]),
            const Spacer(),
            if (state.yourDeadwoodValue != null)
              Text('Deadwood\n${state.yourDeadwoodValue}', textAlign: TextAlign.center),
          ],
        ),
        const SizedBox(height: 16),

        if (state.phase == 'WaitingForPlayers') ...[
          Text('Waiting for a player (${state.seats.where((s) => s.occupied).length}/2)…'),
          if (youSeat == 0)
            Padding(
              padding: const EdgeInsets.only(top: 8),
              child: FilledButton(onPressed: _hub.startWithBots, child: const Text('Play vs computer')),
            ),
        ],

        if (upcardStep && state.discardTop != null) ...[
          const Text('Take the upcard?'),
          const SizedBox(height: 6),
          Row(children: [
            FilledButton(onPressed: _hub.takeUpcard, child: Text('Take ${state.discardTop}')),
            const SizedBox(width: 8),
            OutlinedButton(onPressed: _hub.passUpcard, child: const Text('Pass')),
          ]),
        ],

        if (drawStep) ...[
          const Text('Draw a card'),
          const SizedBox(height: 6),
          Row(children: [
            FilledButton(onPressed: _hub.drawStock, child: const Text('Draw from stock')),
            const SizedBox(width: 8),
            if (state.discardTop != null)
              OutlinedButton(onPressed: _hub.drawDiscard, child: Text('Take ${state.discardTop}')),
          ]),
        ],

        if (discardStep) ...[
          const Text('Tap a card to discard'),
          SwitchListTile(
            contentPadding: EdgeInsets.zero,
            title: Text(state.canKnock ? 'Knock / Gin (you can knock)' : 'Knock / Gin (deadwood over 10)'),
            value: _knock && state.canKnock,
            onChanged: state.canKnock ? (v) => setState(() => _knock = v) : null,
          ),
        ],

        if (state.phase == 'RoundComplete' && state.lastRound != null)
          _RoundSummary(state: state),

        if (state.phase == 'GameOver') ...[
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
          if (state.lastRound != null) _RoundSummary(state: state),
        ],

        if (mySeat?.hand != null) ...[
          const SizedBox(height: 16),
          const Text('Your hand', style: TextStyle(letterSpacing: 1, fontSize: 12)),
          const SizedBox(height: 6),
          Wrap(
            spacing: 6,
            runSpacing: 6,
            children: mySeat!.hand!.map((code) {
              final isDeadwood = deadwood.contains(code);
              return Opacity(
                opacity: discardStep ? 1 : (isDeadwood ? 0.55 : 0.9),
                child: GestureDetector(
                  onTap: discardStep ? () => _hub.discard(code, _knock && state.canKnock) : null,
                  child: _Card(code: code, melded: !isDeadwood),
                ),
              );
            }).toList(),
          ),
        ],
      ],
    );
  }

  String _statusLine(GinState s, bool myTurn) {
    switch (s.phase) {
      case 'WaitingForPlayers':
        return 'Waiting for a player';
      case 'UpcardDecision':
        return myTurn ? 'Your call: take the upcard or pass' : 'Opponent is deciding on the upcard';
      case 'Playing':
        return myTurn ? 'Your turn' : "Opponent's turn";
      case 'RoundComplete':
        return 'Round complete';
      case 'GameOver':
        return 'Game over';
      default:
        return '';
    }
  }
}

class _SeatCard extends StatelessWidget {
  const _SeatCard({required this.seat, required this.isYou, required this.isTurn, required this.matchMode});

  final GinSeat seat;
  final bool isYou;
  final bool isTurn;
  final bool matchMode;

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
              if (matchMode) Text('score ${seat.score}', style: const TextStyle(fontSize: 12)),
              Text('${seat.cardCount} cards', style: const TextStyle(fontSize: 12)),
              if (matchMode)
                Text('${seat.roundsWon} rounds won',
                    style: const TextStyle(fontSize: 12, color: Colors.grey)),
            ],
          ),
        ),
      ),
    );
  }
}

class _RoundSummary extends StatelessWidget {
  const _RoundSummary({required this.state});
  final GinState state;

  @override
  Widget build(BuildContext context) {
    final r = state.lastRound!;
    final headline = r.wash
        ? 'Washed out — no score.'
        : r.gin
            ? 'Gin! +${r.points}'
            : r.undercut
                ? 'Undercut! +${r.points}'
                : 'Knock — +${r.points}';
    final win = r.winnerSeat == state.youSeat;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        const Text('ROUND RESULT', style: TextStyle(letterSpacing: 1, fontSize: 12)),
        Text(headline,
            style: TextStyle(fontWeight: FontWeight.bold, color: win ? Colors.green : Colors.red)),
        ...r.seats.map((s) {
          final who = s.seat == state.youSeat ? 'You' : state.seats[s.seat].displayName;
          final melds = s.melds.map((m) => m.join(' ')).join(' | ');
          return Padding(
            padding: const EdgeInsets.only(top: 4),
            child: Text(
              '$who · deadwood ${s.deadwood}'
              '${melds.isNotEmpty ? ' · melds: $melds' : ''}'
              '${s.deadwoodCards.isNotEmpty ? ' · left: ${s.deadwoodCards.join(' ')}' : ''}',
              style: const TextStyle(fontSize: 12),
            ),
          );
        }),
        if (state.phase == 'RoundComplete') const Text('Next round starting…'),
      ],
    );
  }
}

class _Card extends StatelessWidget {
  const _Card({required this.code, this.melded = false});

  final String code;
  final bool melded;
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
        border: melded ? Border.all(color: Colors.green, width: 2) : null,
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

class _CardBack extends StatelessWidget {
  const _CardBack();
  @override
  Widget build(BuildContext context) => Container(
        width: 40,
        height: 56,
        decoration: BoxDecoration(color: Colors.indigo.shade700, borderRadius: BorderRadius.circular(6)),
      );
}

class _CardSlot extends StatelessWidget {
  const _CardSlot();
  @override
  Widget build(BuildContext context) => Container(
        width: 40,
        height: 56,
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(6),
          border: Border.all(color: Colors.white24, width: 2),
        ),
      );
}
