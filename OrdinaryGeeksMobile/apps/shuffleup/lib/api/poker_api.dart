import 'dart:convert';
import 'package:http/http.dart' as http;

import '../config.dart';
import '../models/poker_state.dart';

/// REST calls for the Poker lobby. Gameplay runs over SignalR (see PokerHub).
class PokerApi {
  PokerApi({required this.tokenProvider});

  final String Function() tokenProvider;
  String get _base => AppConfig.apiBaseUrl;

  Map<String, String> get _headers => {
        'Authorization': 'Bearer ${tokenProvider()}',
        'Content-Type': 'application/json',
      };

  Future<List<PokerTableSummary>> tables() async {
    final res = await http.get(Uri.parse('$_base/api/shuffleup/poker/tables'), headers: _headers);
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((e) => PokerTableSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<String> createTable({
    required String variant,
    required String structure,
    required String chipModel,
    required bool vsComputer,
    required int botCount,
    required int buyIn,
    required String displayName,
  }) async {
    final res = await http.post(
      Uri.parse('$_base/api/shuffleup/poker/tables'),
      headers: _headers,
      body: jsonEncode({
        'name': "$displayName's Poker",
        'variant': variant,
        'structure': structure,
        'chipModel': chipModel,
        'vsComputer': vsComputer,
        'botCount': botCount,
        'maxSeats': 6,
        'smallBlind': (buyIn / 80).floor().clamp(1, 1 << 30),
        'bigBlind': (buyIn / 40).floor().clamp(2, 1 << 30),
        'buyIn': buyIn,
        'displayName': displayName,
      }),
    );
    _ensureOk(res);
    return (jsonDecode(res.body) as Map<String, dynamic>)['id'] as String;
  }

  void _ensureOk(http.Response res) {
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Poker API ${res.statusCode}: ${res.body}');
    }
  }
}
