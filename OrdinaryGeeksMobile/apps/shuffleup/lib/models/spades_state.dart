// Dart mirrors of OrdinaryGeeks.ShuffleUp.Dtos Spades records (camelCase JSON).

class SpadesSeat {
  final int index;
  final bool occupied;
  final String? userId;
  final String displayName;
  final bool isBot;
  final int team;
  final int? bid;
  final int tricksWon;
  final int cardCount;
  final bool isDealer;
  final List<String>? hand;
  final List<String>? legalCards;

  SpadesSeat({
    required this.index,
    required this.occupied,
    required this.userId,
    required this.displayName,
    required this.isBot,
    required this.team,
    required this.bid,
    required this.tricksWon,
    required this.cardCount,
    required this.isDealer,
    required this.hand,
    required this.legalCards,
  });

  factory SpadesSeat.fromJson(Map<String, dynamic> j) => SpadesSeat(
        index: j['index'] as int,
        occupied: j['occupied'] as bool,
        userId: j['userId'] as String?,
        displayName: (j['displayName'] ?? '') as String,
        isBot: j['isBot'] as bool,
        team: j['team'] as int,
        bid: j['bid'] as int?,
        tricksWon: j['tricksWon'] as int,
        cardCount: j['cardCount'] as int,
        isDealer: j['isDealer'] as bool,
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

class TeamHandResult {
  final int team;
  final int bid;
  final int tricks;
  final int delta;
  final bool madeContract;

  TeamHandResult({
    required this.team,
    required this.bid,
    required this.tricks,
    required this.delta,
    required this.madeContract,
  });

  factory TeamHandResult.fromJson(Map<String, dynamic> j) => TeamHandResult(
        team: j['team'] as int,
        bid: j['bid'] as int,
        tricks: j['tricks'] as int,
        delta: j['delta'] as int,
        madeContract: j['madeContract'] as bool,
      );
}

class SpadesState {
  final String id;
  final String name;
  final String phase;
  final int dealerIndex;
  final int currentSeatIndex;
  final String? currentUserId;
  final bool spadesBroken;
  final String? leadSuit;
  final int trickNumber;
  final int targetScore;
  final List<int> scores;
  final List<int> bags;
  final List<SpadesSeat> seats;
  final List<TrickPlay> currentTrick;
  final int? winningTeam;
  final List<TeamHandResult>? lastHand;
  final int? youSeat;

  SpadesState({
    required this.id,
    required this.name,
    required this.phase,
    required this.dealerIndex,
    required this.currentSeatIndex,
    required this.currentUserId,
    required this.spadesBroken,
    required this.leadSuit,
    required this.trickNumber,
    required this.targetScore,
    required this.scores,
    required this.bags,
    required this.seats,
    required this.currentTrick,
    required this.winningTeam,
    required this.lastHand,
    required this.youSeat,
  });

  factory SpadesState.fromJson(Map<String, dynamic> j) => SpadesState(
        id: j['id'] as String,
        name: j['name'] as String,
        phase: j['phase'] as String,
        dealerIndex: j['dealerIndex'] as int,
        currentSeatIndex: j['currentSeatIndex'] as int,
        currentUserId: j['currentUserId'] as String?,
        spadesBroken: j['spadesBroken'] as bool,
        leadSuit: j['leadSuit'] as String?,
        trickNumber: j['trickNumber'] as int,
        targetScore: j['targetScore'] as int,
        scores: (j['scores'] as List).map((e) => e as int).toList(),
        bags: (j['bags'] as List).map((e) => e as int).toList(),
        seats: (j['seats'] as List)
            .map((e) => SpadesSeat.fromJson(e as Map<String, dynamic>))
            .toList(),
        currentTrick: (j['currentTrick'] as List)
            .map((e) => TrickPlay.fromJson(e as Map<String, dynamic>))
            .toList(),
        winningTeam: j['winningTeam'] as int?,
        lastHand: (j['lastHand'] as List?)
            ?.map((e) => TeamHandResult.fromJson(e as Map<String, dynamic>))
            .toList(),
        youSeat: j['youSeat'] as int?,
      );
}

class SpadesTableSummary {
  final String id;
  final String name;
  final int seatsTaken;
  final int targetScore;

  SpadesTableSummary({
    required this.id,
    required this.name,
    required this.seatsTaken,
    required this.targetScore,
  });

  factory SpadesTableSummary.fromJson(Map<String, dynamic> j) => SpadesTableSummary(
        id: j['id'] as String,
        name: j['name'] as String,
        seatsTaken: j['seatsTaken'] as int,
        targetScore: j['targetScore'] as int,
      );
}
