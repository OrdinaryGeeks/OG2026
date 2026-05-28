import 'dart:convert';
import 'package:http/http.dart' as http;

import '../config.dart';
import '../models/table_state.dart';

/// REST calls for the lobby (wallet, table list, create). Live gameplay goes
/// over SignalR (see BlackjackHub). The bearer token is read lazily so the
/// freshest session token is always sent.
class ShuffleUpApi {
  ShuffleUpApi({required this.tokenProvider});

  final String Function() tokenProvider;
  String get _base => AppConfig.apiBaseUrl;

  Map<String, String> get _headers => {
        'Authorization': 'Bearer ${tokenProvider()}',
        'Content-Type': 'application/json',
      };

  Future<int> wallet() async {
    final res = await http.get(Uri.parse('$_base/api/shuffleup/wallet'), headers: _headers);
    _ensureOk(res);
    return (jsonDecode(res.body) as Map<String, dynamic>)['chips'] as int;
  }

  Future<List<TableSummary>> tables() async {
    final res = await http.get(Uri.parse('$_base/api/shuffleup/tables'), headers: _headers);
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((e) => TableSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<String> createTable({
    required String name,
    required bool vsComputer,
    required int botCount,
    required int maxSeats,
    required String displayName,
    int minBet = 10,
    int maxBet = 500,
  }) async {
    final res = await http.post(
      Uri.parse('$_base/api/shuffleup/tables'),
      headers: _headers,
      body: jsonEncode({
        'name': name,
        'vsComputer': vsComputer,
        'botCount': botCount,
        'maxSeats': maxSeats,
        'minBet': minBet,
        'maxBet': maxBet,
        'displayName': displayName,
      }),
    );
    _ensureOk(res);
    return (jsonDecode(res.body) as Map<String, dynamic>)['id'] as String;
  }

  void _ensureOk(http.Response res) {
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('ShuffleUp API ${res.statusCode}: ${res.body}');
    }
  }
}
