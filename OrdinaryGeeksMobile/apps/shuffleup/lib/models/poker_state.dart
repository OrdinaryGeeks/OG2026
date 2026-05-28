// Dart mirrors of OrdinaryGeeks.ShuffleUp.Dtos Poker records (camelCase JSON).

class PokerLegalActions {
  final bool canFold;
  final bool canCheck;
  final bool canCall;
  final bool canBet;
  final bool canRaise;
  final int callAmount;
  final int minRaiseTo;
  final int maxRaiseTo;

  PokerLegalActions({
    required this.canFold,
    required this.canCheck,
    required this.canCall,
    required this.canBet,
    required this.canRaise,
    required this.callAmount,
    required this.minRaiseTo,
    required this.maxRaiseTo,
  });

  factory PokerLegalActions.fromJson(Map<String, dynamic> j) => PokerLegalActions(
        canFold: j['canFold'] as bool,
        canCheck: j['canCheck'] as bool,
        canCall: j['canCall'] as bool,
        canBet: j['canBet'] as bool,
        canRaise: j['canRaise'] as bool,
        callAmount: j['callAmount'] as int,
        minRaiseTo: j['minRaiseTo'] as int,
        maxRaiseTo: j['maxRaiseTo'] as int,
      );
}

class PokerSeat {
  final int index;
  final bool occupied;
  final String? userId;
  final String displayName;
  final bool isBot;
  final int stack;
  final int committedThisRound;
  final bool folded;
  final bool allIn;
  final bool inHand;
  final bool isButton;
  final int cardCount;
  final List<String>? cards;
  final String? handLabel;

  PokerSeat({
    required this.index,
    required this.occupied,
    required this.userId,
    required this.displayName,
    required this.isBot,
    required this.stack,
    required this.committedThisRound,
    required this.folded,
    required this.allIn,
    required this.inHand,
    required this.isButton,
    required this.cardCount,
    required this.cards,
    required this.handLabel,
  });

  factory PokerSeat.fromJson(Map<String, dynamic> j) => PokerSeat(
        index: j['index'] as int,
        occupied: j['occupied'] as bool,
        userId: j['userId'] as String?,
        displayName: (j['displayName'] ?? '') as String,
        isBot: j['isBot'] as bool,
        stack: j['stack'] as int,
        committedThisRound: j['committedThisRound'] as int,
        folded: j['folded'] as bool,
        allIn: j['allIn'] as bool,
        inHand: j['inHand'] as bool,
        isButton: j['isButton'] as bool,
        cardCount: j['cardCount'] as int,
        cards: (j['cards'] as List?)?.map((e) => e as String).toList(),
        handLabel: j['handLabel'] as String?,
      );
}

class PokerSeatResult {
  final int seat;
  final int netChips;
  final bool won;
  final bool showedDown;
  final String? handLabel;
  final List<String>? revealedCards;

  PokerSeatResult({
    required this.seat,
    required this.netChips,
    required this.won,
    required this.showedDown,
    required this.handLabel,
    required this.revealedCards,
  });

  factory PokerSeatResult.fromJson(Map<String, dynamic> j) => PokerSeatResult(
        seat: j['seat'] as int,
        netChips: j['netChips'] as int,
        won: j['won'] as bool,
        showedDown: j['showedDown'] as bool,
        handLabel: j['handLabel'] as String?,
        revealedCards: (j['revealedCards'] as List?)?.map((e) => e as String).toList(),
      );
}

class PokerHandSummary {
  final List<String> board;
  final List<PokerSeatResult> seats;
  final int pot;

  PokerHandSummary({required this.board, required this.seats, required this.pot});

  factory PokerHandSummary.fromJson(Map<String, dynamic> j) => PokerHandSummary(
        board: (j['board'] as List).map((e) => e as String).toList(),
        seats: (j['seats'] as List)
            .map((e) => PokerSeatResult.fromJson(e as Map<String, dynamic>))
            .toList(),
        pot: j['pot'] as int,
      );
}

class PokerState {
  final String id;
  final String name;
  final String variant;
  final String structure;
  final String chipModel;
  final String phase;
  final String streetLabel;
  final int buttonIndex;
  final int currentSeatIndex;
  final String? currentUserId;
  final int smallBlind;
  final int bigBlind;
  final int buyIn;
  final int currentBet;
  final int pot;
  final List<String> board;
  final List<PokerSeat> seats;
  final int toCall;
  final int drawDiscardMax;
  final PokerLegalActions? yourActions;
  final int? youSeat;
  final int? winningSeatIndex;
  final PokerHandSummary? lastHand;

  PokerState({
    required this.id,
    required this.name,
    required this.variant,
    required this.structure,
    required this.chipModel,
    required this.phase,
    required this.streetLabel,
    required this.buttonIndex,
    required this.currentSeatIndex,
    required this.currentUserId,
    required this.smallBlind,
    required this.bigBlind,
    required this.buyIn,
    required this.currentBet,
    required this.pot,
    required this.board,
    required this.seats,
    required this.toCall,
    required this.drawDiscardMax,
    required this.yourActions,
    required this.youSeat,
    required this.winningSeatIndex,
    required this.lastHand,
  });

  factory PokerState.fromJson(Map<String, dynamic> j) => PokerState(
        id: j['id'] as String,
        name: j['name'] as String,
        variant: j['variant'] as String,
        structure: j['structure'] as String,
        chipModel: j['chipModel'] as String,
        phase: j['phase'] as String,
        streetLabel: j['streetLabel'] as String,
        buttonIndex: j['buttonIndex'] as int,
        currentSeatIndex: j['currentSeatIndex'] as int,
        currentUserId: j['currentUserId'] as String?,
        smallBlind: j['smallBlind'] as int,
        bigBlind: j['bigBlind'] as int,
        buyIn: j['buyIn'] as int,
        currentBet: j['currentBet'] as int,
        pot: j['pot'] as int,
        board: (j['board'] as List).map((e) => e as String).toList(),
        seats: (j['seats'] as List)
            .map((e) => PokerSeat.fromJson(e as Map<String, dynamic>))
            .toList(),
        toCall: j['toCall'] as int,
        drawDiscardMax: j['drawDiscardMax'] as int,
        yourActions: j['yourActions'] == null
            ? null
            : PokerLegalActions.fromJson(j['yourActions'] as Map<String, dynamic>),
        youSeat: j['youSeat'] as int?,
        winningSeatIndex: j['winningSeatIndex'] as int?,
        lastHand: j['lastHand'] == null
            ? null
            : PokerHandSummary.fromJson(j['lastHand'] as Map<String, dynamic>),
      );
}

class PokerTableSummary {
  final String id;
  final String name;
  final String variant;
  final String structure;
  final String chipModel;
  final int seatsTaken;
  final int maxSeats;
  final int smallBlind;
  final int bigBlind;
  final int buyIn;

  PokerTableSummary({
    required this.id,
    required this.name,
    required this.variant,
    required this.structure,
    required this.chipModel,
    required this.seatsTaken,
    required this.maxSeats,
    required this.smallBlind,
    required this.bigBlind,
    required this.buyIn,
  });

  factory PokerTableSummary.fromJson(Map<String, dynamic> j) => PokerTableSummary(
        id: j['id'] as String,
        name: j['name'] as String,
        variant: j['variant'] as String,
        structure: j['structure'] as String,
        chipModel: j['chipModel'] as String,
        seatsTaken: j['seatsTaken'] as int,
        maxSeats: j['maxSeats'] as int,
        smallBlind: j['smallBlind'] as int,
        bigBlind: j['bigBlind'] as int,
        buyIn: j['buyIn'] as int,
      );
}
