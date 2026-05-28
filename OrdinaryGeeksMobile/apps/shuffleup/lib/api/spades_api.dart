import 'dart:convert';
import 'package:http/http.dart' as http;

import '../config.dart';
import '../models/spades_state.dart';

/// REST calls for the Spades lobby. Gameplay runs over SignalR (see SpadesHub).
class SpadesApi {
  SpadesApi({required this.tokenProvider});

  final String Function() tokenProvider;
  String get _base => AppConfig.apiBaseUrl;

  Map<String, String> get _headers => {
        'Authorization': 'Bearer ${tokenProvider()}',
        'Content-Type': 'application/json',
      };

  Future<List<SpadesTableSummary>> tables() async {
    final res = await http.get(Uri.parse('$_base/api/shuffleup/spades/tables'), headers: _headers);
    _ensureOk(res);
    return (jsonDecode(res.body) as List)
        .map((e) => SpadesTableSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<String> createTable({
    required bool vsComputer,
    required String displayName,
    int targetScore = 250,
  }) async {
    final res = await http.post(
      Uri.parse('$_base/api/shuffleup/spades/tables'),
      headers: _headers,
      body: jsonEncode({
        'name': "$displayName's Spades",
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
      throw Exception('Spades API ${res.statusCode}: ${res.body}');
    }
  }
}
