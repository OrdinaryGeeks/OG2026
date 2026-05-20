import 'dart:convert';

import 'package:http/http.dart' as http;

import '../models/crossword.dart';
import 'api_service.dart';

class CrosswordService {
  CrosswordService._();
  static final CrosswordService instance = CrosswordService._();

  String get _base => ApiService.instance.baseUrl;
  String? get _token => ApiService.instance.auth?.token;

  Uri _u(String path, [Map<String, dynamic>? q]) {
    final base = _base.endsWith('/') ? _base.substring(0, _base.length - 1) : _base;
    final p = path.startsWith('/') ? path : '/$path';
    final qp = q?.map((k, v) => MapEntry(k, v?.toString() ?? ''))
      ?..removeWhere((_, v) => v.isEmpty);
    return Uri.parse('$base$p').replace(
        queryParameters: qp == null || qp.isEmpty ? null : qp);
  }

  Map<String, String> _headers({bool jsonBody = false}) {
    final h = <String, String>{'Accept': 'application/json'};
    if (jsonBody) h['Content-Type'] = 'application/json';
    final t = _token;
    if (t != null) h['Authorization'] = 'Bearer $t';
    return h;
  }

  Future<List<CrosswordPuzzleSummary>> list({String? category, int? difficulty}) async {
    final r = await http.get(_u('/api/tlife/crosswords', {
      if (category != null) 'category': category,
      if (difficulty != null) 'difficulty': difficulty,
    }), headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows
        .map((e) =>
            CrosswordPuzzleSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<CrosswordPlay> play(String id) async {
    final r = await http.get(_u('/api/tlife/crosswords/$id/play'),
        headers: _headers());
    _expect(r);
    return CrosswordPlay.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<CrosswordCompletionResult> complete(
      String id, List<List<String>> cells, {int? durationMs}) async {
    final r = await http.post(_u('/api/tlife/crosswords/$id/complete'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'cells': cells, 'durationMs': durationMs}));
    _expect(r);
    return CrosswordCompletionResult.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  /// Null when no draft exists (server returns 204).
  Future<CrosswordDraft?> getDraft(String id) async {
    final r = await http.get(_u('/api/tlife/crosswords/$id/draft'),
        headers: _headers());
    if (r.statusCode == 204 || r.statusCode == 404) return null;
    _expect(r);
    return CrosswordDraft.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> saveDraft(String id, List<List<String>> cells) async {
    final r = await http.put(_u('/api/tlife/crosswords/$id/draft'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'cells': cells}));
    _expect(r);
  }

  Future<void> clearDraft(String id) async {
    final r = await http.delete(_u('/api/tlife/crosswords/$id/draft'),
        headers: _headers());
    _expect(r);
  }

  Future<CrosswordHintResponse> requestHint(String id, int row, int col) async {
    final r = await http.post(_u('/api/tlife/crosswords/$id/hint'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'row': row, 'col': col}));
    _expect(r);
    return CrosswordHintResponse.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<CrosswordHintWordResponse> requestHintWord(
      String id, int number, String direction) async {
    final r = await http.post(_u('/api/tlife/crosswords/$id/hint-word'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'number': number, 'direction': direction}));
    _expect(r);
    return CrosswordHintWordResponse.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  void _expect(http.Response r) {
    if (r.statusCode >= 200 && r.statusCode < 300) return;
    String message = r.body.isEmpty ? 'HTTP ${r.statusCode}' : r.body;
    try {
      final j = jsonDecode(r.body);
      if (j is Map && j['error'] != null) message = j['error'].toString();
    } catch (_) {}
    throw Exception('${r.statusCode}: $message');
  }
}
