// Dart models mirroring the DTOs in OrdinaryGeeks.Casino.Models (Dtos.cs).

double _toD(dynamic v) => v == null ? 0 : (v as num).toDouble();
double? _toDn(dynamic v) => v == null ? null : (v as num).toDouble();
int _toI(dynamic v) => v == null ? 0 : (v as num).toInt();

class SessionSummary {
  SessionSummary({
    required this.id,
    required this.casinoName,
    required this.primaryGame,
    required this.buyIn,
    required this.cashOut,
    required this.net,
    required this.pointsEarned,
    required this.startedAt,
    required this.endedAt,
    required this.durationMinutes,
    required this.status,
    required this.eventCount,
  });

  final String id;
  final String casinoName;
  final String? primaryGame;
  final double buyIn;
  final double? cashOut;
  final double net;
  final int pointsEarned;
  final DateTime startedAt;
  final DateTime? endedAt;
  final int durationMinutes;
  final String status;
  final int eventCount;

  bool get isOpen => status == 'Open';

  factory SessionSummary.fromJson(Map<String, dynamic> j) => SessionSummary(
        id: (j['id'] ?? '').toString(),
        casinoName: (j['casinoName'] ?? '').toString(),
        primaryGame: j['primaryGame'] as String?,
        buyIn: _toD(j['buyIn']),
        cashOut: _toDn(j['cashOut']),
        net: _toD(j['net']),
        pointsEarned: _toI(j['pointsEarned']),
        startedAt: DateTime.tryParse((j['startedAt'] ?? '').toString())?.toLocal() ?? DateTime.now(),
        endedAt: DateTime.tryParse((j['endedAt'] ?? '').toString())?.toLocal(),
        durationMinutes: _toI(j['durationMinutes']),
        status: (j['status'] ?? 'Open').toString(),
        eventCount: _toI(j['eventCount']),
      );
}

class EventDto {
  EventDto({
    required this.id,
    required this.sessionId,
    required this.game,
    required this.amount,
    required this.points,
    required this.note,
    required this.at,
  });

  final String id;
  final String sessionId;
  final String game;
  final double amount;
  final int points;
  final String? note;
  final DateTime at;

  factory EventDto.fromJson(Map<String, dynamic> j) => EventDto(
        id: (j['id'] ?? '').toString(),
        sessionId: (j['sessionId'] ?? '').toString(),
        game: (j['game'] ?? '').toString(),
        amount: _toD(j['amount']),
        points: _toI(j['points']),
        note: j['note'] as String?,
        at: DateTime.tryParse((j['at'] ?? '').toString())?.toLocal() ?? DateTime.now(),
      );
}

class SessionDetail {
  SessionDetail({required this.session, required this.events});
  final SessionSummary session;
  final List<EventDto> events;

  factory SessionDetail.fromJson(Map<String, dynamic> j) => SessionDetail(
        session: SessionSummary.fromJson(j['session'] as Map<String, dynamic>),
        events: ((j['events'] as List?) ?? const [])
            .map((e) => EventDto.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class GameBreakdown {
  GameBreakdown(this.game, this.net, this.count, this.points);
  final String game;
  final double net;
  final int count;
  final int points;

  factory GameBreakdown.fromJson(Map<String, dynamic> j) =>
      GameBreakdown((j['game'] ?? '').toString(), _toD(j['net']), _toI(j['count']), _toI(j['points']));
}

class CasinoBreakdown {
  CasinoBreakdown(this.casinoName, this.net, this.sessions);
  final String casinoName;
  final double net;
  final int sessions;

  factory CasinoBreakdown.fromJson(Map<String, dynamic> j) =>
      CasinoBreakdown((j['casinoName'] ?? '').toString(), _toD(j['net']), _toI(j['sessions']));
}

class StatsResponse {
  StatsResponse({
    required this.sessionCount,
    required this.openSessionCount,
    required this.totalBuyIn,
    required this.totalCashOut,
    required this.netResult,
    required this.totalPoints,
    required this.totalTimeMinutes,
    required this.byGame,
    required this.byCasino,
  });

  final int sessionCount;
  final int openSessionCount;
  final double totalBuyIn;
  final double totalCashOut;
  final double netResult;
  final int totalPoints;
  final int totalTimeMinutes;
  final List<GameBreakdown> byGame;
  final List<CasinoBreakdown> byCasino;

  factory StatsResponse.fromJson(Map<String, dynamic> j) => StatsResponse(
        sessionCount: _toI(j['sessionCount']),
        openSessionCount: _toI(j['openSessionCount']),
        totalBuyIn: _toD(j['totalBuyIn']),
        totalCashOut: _toD(j['totalCashOut']),
        netResult: _toD(j['netResult']),
        totalPoints: _toI(j['totalPoints']),
        totalTimeMinutes: _toI(j['totalTimeMinutes']),
        byGame: ((j['byGame'] as List?) ?? const [])
            .map((e) => GameBreakdown.fromJson(e as Map<String, dynamic>))
            .toList(),
        byCasino: ((j['byCasino'] as List?) ?? const [])
            .map((e) => CasinoBreakdown.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

/// Common games the client suggests; the backend field is free text.
const List<String> kCommonGames = [
  'Roulette', 'Blackjack', 'Slots', 'Craps', 'Poker', 'Baccarat', 'Other',
];
