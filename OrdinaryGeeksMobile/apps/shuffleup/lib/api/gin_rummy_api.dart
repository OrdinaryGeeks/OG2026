import 'dart:convert';
import 'package:http/http.dart' as http;

import '../config.dart';
import '../models/gin_rummy_state.dart';

/// REST calls for the Gin Rummy lobby. Gameplay runs over SignalR (see GinRummyHub).
class GinRummyApi {
  GinRummyApi({required this.tokenProvider});

  final String Function() tokenProvider;
  String get _base => AppConfig.apiBaseUrl;

  Map<String, String> get _headers => {
        'Authorization': 'Bearer ${tokenProvider()}',
        'Content-Type': 'application/json',
      };

  Future<List<GinTableSummary>> tables() async {
    final res = await http.get(Uri.parse('$_base/api/shuffleup/ginrummy/tables'), headers: _headers);
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((e) => GinTableSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<String> createTable({
    required bool vsComputer,
    required String displayName,
    String scoringMode = 'Match',
    int targetScore = 100,
  }) async {
    final res = await http.post(
      Uri.parse('$_base/api/shuffleup/ginrummy/tables'),
      headers: _headers,
      body: jsonEncode({
        'name': "$displayName's Gin Rummy",
        'vsComputer': vsComputer,
        'scoringMode': scoringMode,
        'targetScore': targetScore,
        'displayName': displayName,
      }),
    );
    _ensureOk(res);
    return (jsonDecode(res.body) as Map<String, dynamic>)['id'] as String;
  }

  void _ensureOk(http.Response res) {
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Gin Rummy API ${res.statusCode}: ${res.body}');
    }
  }
}
