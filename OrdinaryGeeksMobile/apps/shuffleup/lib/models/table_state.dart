// Dart mirrors of OrdinaryGeeks.ShuffleUp.Dtos (camelCase JSON).

class HandView {
  final List<String> cards;
  final int value;
  final bool isSoft;
  final bool isBust;
  final bool isBlackjack;
  final bool isResolved;
  final int wager;
  final String outcome;
  final bool isDoubled;
  final bool fromSplit;

  HandView({
    required this.cards,
    required this.value,
    required this.isSoft,
    required this.isBust,
    required this.isBlackjack,
    required this.isResolved,
    required this.wager,
    required this.outcome,
    required this.isDoubled,
    required this.fromSplit,
  });

  factory HandView.fromJson(Map<String, dynamic> j) => HandView(
        cards: (j['cards'] as List).map((e) => e as String).toList(),
        value: j['value'] as int,
        isSoft: j['isSoft'] as bool,
        isBust: j['isBust'] as bool,
        isBlackjack: j['isBlackjack'] as bool,
        isResolved: j['isResolved'] as bool,
        wager: j['wager'] as int,
        outcome: j['outcome'] as String,
        isDoubled: j['isDoubled'] as bool,
        fromSplit: j['fromSplit'] as bool,
      );
}

class SeatView {
  final int index;
  final bool occupied;
  final String? userId;
  final String displayName;
  final bool isBot;
  final int pendingBet;
  final List<HandView> hands;
  final int activeHandIndex;

  SeatView({
    required this.index,
    required this.occupied,
    required this.userId,
    required this.displayName,
    required this.isBot,
    required this.pendingBet,
    required this.hands,
    required this.activeHandIndex,
  });

  factory SeatView.fromJson(Map<String, dynamic> j) => SeatView(
        index: j['index'] as int,
        occupied: j['occupied'] as bool,
        userId: j['userId'] as String?,
        displayName: (j['displayName'] ?? '') as String,
        isBot: j['isBot'] as bool,
        pendingBet: j['pendingBet'] as int,
        hands: ((j['hands'] as List?) ?? const [])
            .map((e) => HandView.fromJson(e as Map<String, dynamic>))
            .toList(),
        activeHandIndex: j['activeHandIndex'] as int,
      );
}

class DealerView {
  final List<String> cards;
  final int value;
  final bool holeHidden;

  DealerView({required this.cards, required this.value, required this.holeHidden});

  factory DealerView.fromJson(Map<String, dynamic> j) => DealerView(
        cards: (j['cards'] as List).map((e) => e as String).toList(),
        value: j['value'] as int,
        holeHidden: j['holeHidden'] as bool,
      );
}

class LegalActions {
  final bool canHit;
  final bool canStand;
  final bool canDouble;
  final bool canSplit;

  LegalActions({
    required this.canHit,
    required this.canStand,
    required this.canDouble,
    required this.canSplit,
  });

  factory LegalActions.fromJson(Map<String, dynamic> j) => LegalActions(
        canHit: j['canHit'] as bool,
        canStand: j['canStand'] as bool,
        canDouble: j['canDouble'] as bool,
        canSplit: j['canSplit'] as bool,
      );
}

class TableState {
  final String id;
  final String name;
  final String phase; // Betting | PlayerTurns | DealerPlay | Settled
  final int currentSeatIndex;
  final String? currentUserId;
  final int minBet;
  final int maxBet;
  final DealerView dealer;
  final List<SeatView> seats;
  final LegalActions? actions;

  TableState({
    required this.id,
    required this.name,
    required this.phase,
    required this.currentSeatIndex,
    required this.currentUserId,
    required this.minBet,
    required this.maxBet,
    required this.dealer,
    required this.seats,
    required this.actions,
  });

  factory TableState.fromJson(Map<String, dynamic> j) => TableState(
        id: j['id'] as String,
        name: j['name'] as String,
        phase: j['phase'] as String,
        currentSeatIndex: j['currentSeatIndex'] as int,
        currentUserId: j['currentUserId'] as String?,
        minBet: j['minBet'] as int,
        maxBet: j['maxBet'] as int,
        dealer: DealerView.fromJson(j['dealer'] as Map<String, dynamic>),
        seats: (j['seats'] as List)
            .map((e) => SeatView.fromJson(e as Map<String, dynamic>))
            .toList(),
        actions: j['actions'] == null
            ? null
            : LegalActions.fromJson(j['actions'] as Map<String, dynamic>),
      );
}

class TableSummary {
  final String id;
  final String name;
  final int seatsTaken;
  final int maxSeats;
  final int minBet;
  final int maxBet;

  TableSummary({
    required this.id,
    required this.name,
    required this.seatsTaken,
    required this.maxSeats,
    required this.minBet,
    required this.maxBet,
  });

  factory TableSummary.fromJson(Map<String, dynamic> j) => TableSummary(
        id: j['id'] as String,
        name: j['name'] as String,
        seatsTaken: j['seatsTaken'] as int,
        maxSeats: j['maxSeats'] as int,
        minBet: j['minBet'] as int,
        maxBet: j['maxBet'] as int,
      );
}
