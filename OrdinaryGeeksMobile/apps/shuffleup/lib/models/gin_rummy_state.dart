// Dart mirrors of OrdinaryGeeks.ShuffleUp.Dtos Gin Rummy records (camelCase JSON).

class GinSeat {
  final int index;
  final bool occupied;
  final String? userId;
  final String displayName;
  final bool isBot;
  final int score;
  final int roundsWon;
  final int cardCount;
  final bool hasDrawn;
  final List<String>? hand;

  GinSeat({
    required this.index,
    required this.occupied,
    required this.userId,
    required this.displayName,
    required this.isBot,
    required this.score,
    required this.roundsWon,
    required this.cardCount,
    required this.hasDrawn,
    required this.hand,
  });

  factory GinSeat.fromJson(Map<String, dynamic> j) => GinSeat(
        index: j['index'] as int,
        occupied: j['occupied'] as bool,
        userId: j['userId'] as String?,
        displayName: (j['displayName'] ?? '') as String,
        isBot: j['isBot'] as bool,
        score: j['score'] as int,
        roundsWon: j['roundsWon'] as int,
        cardCount: j['cardCount'] as int,
        hasDrawn: j['hasDrawn'] as bool,
        hand: (j['hand'] as List?)?.map((e) => e as String).toList(),
      );
}

class GinSeatResult {
  final int seat;
  final int deadwood;
  final int delta;
  final List<List<String>> melds;
  final List<String> deadwoodCards;

  GinSeatResult({
    required this.seat,
    required this.deadwood,
    required this.delta,
    required this.melds,
    required this.deadwoodCards,
  });

  factory GinSeatResult.fromJson(Map<String, dynamic> j) => GinSeatResult(
        seat: j['seat'] as int,
        deadwood: j['deadwood'] as int,
        delta: j['delta'] as int,
        melds: (j['melds'] as List? ?? const [])
            .map((m) => (m as List).map((e) => e as String).toList())
            .toList(),
        deadwoodCards: (j['deadwoodCards'] as List? ?? const []).map((e) => e as String).toList(),
      );
}

class GinRoundSummary {
  final int? knockerSeat;
  final int? winnerSeat;
  final bool gin;
  final bool undercut;
  final bool wash;
  final int points;
  final List<GinSeatResult> seats;

  GinRoundSummary({
    required this.knockerSeat,
    required this.winnerSeat,
    required this.gin,
    required this.undercut,
    required this.wash,
    required this.points,
    required this.seats,
  });

  factory GinRoundSummary.fromJson(Map<String, dynamic> j) => GinRoundSummary(
        knockerSeat: j['knockerSeat'] as int?,
        winnerSeat: j['winnerSeat'] as int?,
        gin: j['gin'] as bool,
        undercut: j['undercut'] as bool,
        wash: j['wash'] as bool,
        points: j['points'] as int,
        seats: (j['seats'] as List)
            .map((e) => GinSeatResult.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class GinState {
  final String id;
  final String name;
  final String phase;
  final String scoringMode;
  final int roundNumber;
  final int dealerIndex;
  final int currentSeatIndex;
  final String? currentUserId;
  final int stockCount;
  final String? discardTop;
  final int targetScore;
  final List<GinSeat> seats;
  final int? winningSeat;
  final GinRoundSummary? lastRound;
  final int? youSeat;
  final List<List<String>>? yourMelds;
  final List<String>? yourDeadwood;
  final int? yourDeadwoodValue;
  final bool canKnock;

  GinState({
    required this.id,
    required this.name,
    required this.phase,
    required this.scoringMode,
    required this.roundNumber,
    required this.dealerIndex,
    required this.currentSeatIndex,
    required this.currentUserId,
    required this.stockCount,
    required this.discardTop,
    required this.targetScore,
    required this.seats,
    required this.winningSeat,
    required this.lastRound,
    required this.youSeat,
    required this.yourMelds,
    required this.yourDeadwood,
    required this.yourDeadwoodValue,
    required this.canKnock,
  });

  factory GinState.fromJson(Map<String, dynamic> j) => GinState(
        id: j['id'] as String,
        name: j['name'] as String,
        phase: j['phase'] as String,
        scoringMode: j['scoringMode'] as String,
        roundNumber: j['roundNumber'] as int,
        dealerIndex: j['dealerIndex'] as int,
        currentSeatIndex: j['currentSeatIndex'] as int,
        currentUserId: j['currentUserId'] as String?,
        stockCount: j['stockCount'] as int,
        discardTop: j['discardTop'] as String?,
        targetScore: j['targetScore'] as int,
        seats: (j['seats'] as List)
            .map((e) => GinSeat.fromJson(e as Map<String, dynamic>))
            .toList(),
        winningSeat: j['winningSeat'] as int?,
        lastRound: j['lastRound'] == null
            ? null
            : GinRoundSummary.fromJson(j['lastRound'] as Map<String, dynamic>),
        youSeat: j['youSeat'] as int?,
        yourMelds: (j['yourMelds'] as List?)
            ?.map((m) => (m as List).map((e) => e as String).toList())
            .toList(),
        yourDeadwood: (j['yourDeadwood'] as List?)?.map((e) => e as String).toList(),
        yourDeadwoodValue: j['yourDeadwoodValue'] as int?,
        canKnock: j['canKnock'] as bool,
      );
}

class GinTableSummary {
  final String id;
  final String name;
  final int seatsTaken;
  final String scoringMode;
  final int targetScore;

  GinTableSummary({
    required this.id,
    required this.name,
    required this.seatsTaken,
    required this.scoringMode,
    required this.targetScore,
  });

  factory GinTableSummary.fromJson(Map<String, dynamic> j) => GinTableSummary(
        id: j['id'] as String,
        name: j['name'] as String,
        seatsTaken: j['seatsTaken'] as int,
        scoringMode: (j['scoringMode'] ?? 'Match') as String,
        targetScore: j['targetScore'] as int,
      );
}
