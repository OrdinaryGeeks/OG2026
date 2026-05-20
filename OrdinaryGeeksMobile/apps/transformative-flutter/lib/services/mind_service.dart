import 'dart:convert';

import 'package:http/http.dart' as http;

import '../models/mind.dart';
import 'api_service.dart';

class MindService {
  MindService._();
  static final MindService instance = MindService._();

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

  Future<List<MindWordList>> wordLists({String? category}) async {
    final r = await http.get(
        _u('/api/tlife/mind/word-lists', {if (category != null) 'category': category}),
        headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows
        .map((e) => MindWordList.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<WordSearchPuzzle> newWordSearch(String wordListId,
      {int size = 12, int maxWords = 10}) async {
    final r = await http.get(
        _u('/api/tlife/mind/word-lists/$wordListId/word-search',
            {'size': size, 'maxWords': maxWords}),
        headers: _headers());
    _expect(r);
    return WordSearchPuzzle.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> completeWordSearch(String wordListId, {int? durationMs}) async {
    final r = await http.post(
        _u('/api/tlife/mind/word-lists/$wordListId/word-search/complete'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'durationMs': durationMs}));
    _expect(r);
  }

  Future<WordScramblePuzzle> newWordScramble(String wordListId,
      {int count = 8}) async {
    final r = await http.get(
        _u('/api/tlife/mind/word-lists/$wordListId/word-scramble',
            {'count': count}),
        headers: _headers());
    _expect(r);
    return WordScramblePuzzle.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<ScrambleResult> checkScramble(
      String wordListId, List<String> answers, {int? durationMs}) async {
    final r = await http.post(
        _u('/api/tlife/mind/word-lists/$wordListId/word-scramble/check'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'answers': answers, 'durationMs': durationMs}));
    _expect(r);
    return ScrambleResult.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<List<BrainTeaserSummary>> brainTeasers(
      {String? category, int? difficulty, int take = 20}) async {
    final r = await http.get(
        _u('/api/tlife/mind/brain-teasers', {
          if (category != null) 'category': category,
          if (difficulty != null) 'difficulty': difficulty,
          'take': take,
        }),
        headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows
        .map((e) => BrainTeaserSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<BrainTeaserDetail> brainTeaser(String id,
      {bool hint = false, bool answer = false}) async {
    final r = await http.get(
        _u('/api/tlife/mind/brain-teasers/$id',
            {'hint': hint, 'answer': answer}),
        headers: _headers());
    _expect(r);
    return BrainTeaserDetail.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> logTeaserAttempt(String id, {
    required bool revealedAnswer,
    required bool gotIt,
    int? durationMs,
  }) async {
    final r = await http.post(
        _u('/api/tlife/mind/brain-teasers/$id/attempt'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          'revealedAnswer': revealedAnswer,
          'gotIt': gotIt,
          'durationMs': durationMs,
        }));
    _expect(r);
  }

  Future<MindStats> stats() async {
    final r = await http.get(_u('/api/tlife/mind/stats'),
        headers: _headers());
    _expect(r);
    return MindStats.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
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
