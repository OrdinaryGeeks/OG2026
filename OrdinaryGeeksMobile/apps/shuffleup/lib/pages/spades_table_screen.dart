import 'package:flutter/material.dart';

import '../models/spades_state.dart';
import '../services/spades_hub.dart';

class SpadesTableScreen extends StatefulWidget {
  const SpadesTableScreen({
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
  State<SpadesTableScreen> createState() => _SpadesTableScreenState();
}

class _SpadesTableScreenState extends State<SpadesTableScreen> {
  late final SpadesHub _hub;

  @override
  void initState() {
    super.initState();
    _hub = SpadesHub(tableId: widget.tableId, displayName: widget.displayName, token: widget.token);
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
              title: Text(state?.name ?? 'Spades'),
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

class _Body extends StatelessWidget {
  const _Body({required this.hub, required this.state, required this.myId});

  final SpadesHub hub;
  final SpadesState state;
  final String myId;

  @override
  Widget build(BuildContext context) {
    final youSeat = state.youSeat;
    final myTeam = youSeat != null ? youSeat % 2 : 0;
    final oppTeam = 1 - myTeam;
    final myTurn = state.currentUserId == myId;
    final mySeat = youSeat != null ? state.seats[youSeat] : null;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (hub.error != null)
          Padding(
            padding: const EdgeInsets.only(bottom: 8),
            child: Text(hub.error!, style: const TextStyle(color: Colors.red)),
          ),
        _Scoreboard(state: state, myTeam: myTeam, oppTeam: oppTeam),
        const SizedBox(height: 8),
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
              child: FilledButton(onPressed: hub.startWithBots, child: const Text('Start now (fill with bots)')),
            ),
        ],

        if (state.phase == 'Bidding' && myTurn) ...[
          const Text('Your bid:'),
          const SizedBox(height: 6),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: List.generate(14, (b) => b)
                .map((b) => FilledButton(
                      onPressed: () => hub.placeBid(b),
                      child: Text(b == 0 ? 'Nil' : '$b'),
                    ))
                .toList(),
          ),
        ],

        if (state.phase == 'GameOver')
          Padding(
            padding: const EdgeInsets.symmetric(vertical: 12),
            child: Column(children: [
              Text(
                state.winningTeam == myTeam ? 'Your team wins!' : 'Your team lost.',
                style: TextStyle(
                  fontSize: 20,
                  fontWeight: FontWeight.bold,
                  color: state.winningTeam == myTeam ? Colors.green : Colors.red,
                ),
              ),
            ]),
          ),

        if (state.phase == 'HandComplete' && state.lastHand != null) ...[
          const Text('HAND RESULT', style: TextStyle(letterSpacing: 1, fontSize: 12)),
          ...state.lastHand!.map((r) => Text(
                '${r.team == myTeam ? 'You' : 'Opponents'}: bid ${r.bid}, took ${r.tricks} → '
                '${r.delta >= 0 ? '+' : ''}${r.delta}',
                style: TextStyle(color: r.delta >= 0 ? Colors.green : Colors.red),
              )),
          const Text('Next hand starting…'),
        ],

        if (mySeat?.hand != null) ...[
          const SizedBox(height: 16),
          Text('Your hand${mySeat!.bid != null ? ' · bid ${mySeat.bid == 0 ? 'Nil' : mySeat.bid}' : ''}',
              style: const TextStyle(letterSpacing: 1, fontSize: 12)),
          const SizedBox(height: 6),
          Wrap(
            spacing: 6,
            runSpacing: 6,
            children: mySeat.hand!.map((code) {
              final legal = state.phase == 'Playing' && myTurn && (mySeat.legalCards?.contains(code) ?? false);
              return Opacity(
                opacity: legal ? 1 : 0.5,
                child: GestureDetector(
                  onTap: legal ? () => hub.playCard(code) : null,
                  child: _Card(code: code),
                ),
              );
            }).toList(),
          ),
        ],
      ],
    );
  }

  String _statusLine(SpadesState s, bool myTurn) {
    switch (s.phase) {
      case 'WaitingForPlayers':
        return 'Waiting for players';
      case 'Bidding':
        return myTurn ? 'Your turn to bid' : 'Bidding…';
      case 'Playing':
        return '${myTurn ? 'Your turn' : 'Playing'} · trick ${s.trickNumber + 1}/13'
            '${s.spadesBroken ? ' · spades broken' : ''}';
      case 'HandComplete':
        return 'Hand complete';
      case 'GameOver':
        return 'Game over';
      default:
        return '';
    }
  }
}

class _Scoreboard extends StatelessWidget {
  const _Scoreboard({required this.state, required this.myTeam, required this.oppTeam});

  final SpadesState state;
  final int myTeam;
  final int oppTeam;

  @override
  Widget build(BuildContext context) {
    Widget col(String label, int score, int bags) => Column(children: [
          Text(label, style: const TextStyle(fontSize: 12)),
          Text('$score', style: const TextStyle(fontSize: 26, fontWeight: FontWeight.bold)),
          Text('bags $bags', style: const TextStyle(fontSize: 11)),
        ]);
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Row(
          mainAxisAlignment: MainAxisAlignment.spaceAround,
          children: [
            col('Your team', state.scores[myTeam], state.bags[myTeam]),
            Text('to ${state.targetScore}', style: const TextStyle(fontSize: 12)),
            col('Opponents', state.scores[oppTeam], state.bags[oppTeam]),
          ],
        ),
      ),
    );
  }
}

class _SeatCard extends StatelessWidget {
  const _SeatCard({required this.seat, required this.isYou, required this.isTurn});

  final SpadesSeat seat;
  final bool isYou;
  final bool isTurn;

  @override
  Widget build(BuildContext context) {
    if (!seat.occupied) {
      return const SizedBox(
        width: 150,
        child: Card(child: Padding(padding: EdgeInsets.all(10), child: Text('Empty'))),
      );
    }
    final bid = seat.bid == null ? '—' : seat.bid == 0 ? 'Nil' : '${seat.bid}';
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
              Text('${isYou ? 'You' : seat.displayName}${seat.isBot ? ' (CPU)' : ''}${seat.isDealer ? ' · D' : ''}',
                  style: const TextStyle(fontWeight: FontWeight.bold)),
              Text('Team ${seat.team == 0 ? 'A' : 'B'}', style: const TextStyle(fontSize: 12)),
              Text('bid $bid · won ${seat.tricksWon}', style: const TextStyle(fontSize: 12)),
              Text('${seat.cardCount} cards', style: const TextStyle(fontSize: 12, color: Colors.grey)),
            ],
          ),
        ),
      ),
    );
  }
}

class _Card extends StatelessWidget {
  const _Card({required this.code});

  final String code;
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
