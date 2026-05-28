// Dart mirrors of OrdinaryGeeks.ShuffleUp.Dtos Hearts records (camelCase JSON).

class HeartsSeat {
  final int index;
  final bool occupied;
  final String? userId;
  final String displayName;
  final bool isBot;
  final int score;
  final int handPoints;
  final int cardCount;
  final bool hasPassed;
  final List<String>? hand;
  final List<String>? legalCards;

  HeartsSeat({
    required this.index,
    required this.occupied,
    required this.userId,
    required this.displayName,
    required this.isBot,
    required this.score,
    required this.handPoints,
    required this.cardCount,
    required this.hasPassed,
    required this.hand,
    required this.legalCards,
  });

  factory HeartsSeat.fromJson(Map<String, dynamic> j) => HeartsSeat(
        index: j['index'] as int,
        occupied: j['occupied'] as bool,
        userId: j['userId'] as String?,
        displayName: (j['displayName'] ?? '') as String,
        isBot: j['isBot'] as bool,
        score: j['score'] as int,
        handPoints: j['handPoints'] as int,
        cardCount: j['cardCount'] as int,
        hasPassed: j['hasPassed'] as bool,
        hand: (j['hand'] as List?)?.map((e) => e as String).toList(),
        legalCards: (j['legalCards'] as List?)?.map((e) => e as String).toList(),
      );
}

class TrickPlay {
  final int seat;
  final String card;
  TrickPlay({required this.seat, required this.card});
  factory TrickPlay.fromJson(Map<String, dynamic> j) =>
      TrickPlay(seat: j['seat'] as int, card: j['card'] as String);
}

class HeartsSeatResult {
  final int seat;
  final int pointsTaken;
  final int delta;
  HeartsSeatResult({required this.seat, required this.pointsTaken, required this.delta});
  factory HeartsSeatResult.fromJson(Map<String, dynamic> j) => HeartsSeatResult(
        seat: j['seat'] as int,
        pointsTaken: j['pointsTaken'] as int,
        delta: j['delta'] as int,
      );
}

class HeartsHandSummary {
  final List<HeartsSeatResult> seats;
  final int? moonSeat;
  HeartsHandSummary({required this.seats, required this.moonSeat});
  factory HeartsHandSummary.fromJson(Map<String, dynamic> j) => HeartsHandSummary(
        seats: (j['seats'] as List)
            .map((e) => HeartsSeatResult.fromJson(e as Map<String, dynamic>))
            .toList(),
        moonSeat: j['moonSeat'] as int?,
      );
}

class HeartsState {
  final String id;
  final String name;
  final String phase;
  final String passDirection;
  final int handNumber;
  final int currentSeatIndex;
  final String? currentUserId;
  final bool heartsBroken;
  final String? leadSuit;
  final int trickNumber;
  final int targetScore;
  final List<HeartsSeat> seats;
  final List<TrickPlay> currentTrick;
  final int? winningSeat;
  final HeartsHandSummary? lastHand;
  final int? youSeat;

  HeartsState({
    required this.id,
    required this.name,
    required this.phase,
    required this.passDirection,
    required this.handNumber,
    required this.currentSeatIndex,
    required this.currentUserId,
    required this.heartsBroken,
    required this.leadSuit,
    required this.trickNumber,
    required this.targetScore,
    required this.seats,
    required this.currentTrick,
    required this.winningSeat,
    required this.lastHand,
    required this.youSeat,
  });

  factory HeartsState.fromJson(Map<String, dynamic> j) => HeartsState(
        id: j['id'] as String,
        name: j['name'] as String,
        phase: j['phase'] as String,
        passDirection: j['passDirection'] as String,
        handNumber: j['handNumber'] as int,
        currentSeatIndex: j['currentSeatIndex'] as int,
        currentUserId: j['currentUserId'] as String?,
        heartsBroken: j['heartsBroken'] as bool,
        leadSuit: j['leadSuit'] as String?,
        trickNumber: j['trickNumber'] as int,
        targetScore: j['targetScore'] as int,
        seats: (j['seats'] as List)
            .map((e) => HeartsSeat.fromJson(e as Map<String, dynamic>))
            .toList(),
        currentTrick: (j['currentTrick'] as List)
            .map((e) => TrickPlay.fromJson(e as Map<String, dynamic>))
            .toList(),
        winningSeat: j['winningSeat'] as int?,
        lastHand: j['lastHand'] == null
            ? null
            : HeartsHandSummary.fromJson(j['lastHand'] as Map<String, dynamic>),
        youSeat: j['youSeat'] as int?,
      );
}

class HeartsTableSummary {
  final String id;
  final String name;
  final int seatsTaken;
  final int targetScore;

  HeartsTableSummary({
    required this.id,
    required this.name,
    required this.seatsTaken,
    required this.targetScore,
  });

  factory HeartsTableSummary.fromJson(Map<String, dynamic> j) => HeartsTableSummary(
        id: j['id'] as String,
        name: j['name'] as String,
        seatsTaken: j['seatsTaken'] as int,
        targetScore: j['targetScore'] as int,
      );
}
