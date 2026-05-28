import 'dart:convert';
import 'package:http/http.dart' as http;

import '../config.dart';
import '../models/hearts_state.dart';

/// REST calls for the Hearts lobby. Gameplay runs over SignalR (see HeartsHub).
class HeartsApi {
  HeartsApi({required this.tokenProvider});

  final String Function() tokenProvider;
  String get _base => AppConfig.apiBaseUrl;

  Map<String, String> get _headers => {
        'Authorization': 'Bearer ${tokenProvider()}',
        'Content-Type': 'application/json',
      };

  Future<List<HeartsTableSummary>> tables() async {
    final res = await http.get(Uri.parse('$_base/api/shuffleup/hearts/tables'), headers: _headers);
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((e) => HeartsTableSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<String> createTable({
    required bool vsComputer,
    required String displayName,
    int targetScore = 100,
  }) async {
    final res = await http.post(
      Uri.parse('$_base/api/shuffleup/hearts/tables'),
      headers: _headers,
      body: jsonEncode({
        'name': "$displayName's Hearts",
        'vsComputer': vsComputer,
        'targetScore': targetScore,
        'displayName': displayName,
      }),
    );
    _ensureOk(res);
    return (jsonDecode(res.body) as Map<String, dynamic>)['id'] as String;
  }

  void _ensureOk(http.Response res) {
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Hearts API ${res.statusCode}: ${res.body}');
    }
  }
}
