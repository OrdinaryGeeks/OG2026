import 'dart:convert';

import 'package:http/http.dart' as http;

import '../models/diary_entry.dart';
import 'api_service.dart';

/// REST client for `/api/tlife/diary`. Owned-by-user CRUD plus a
/// per-group read endpoint for entries shared to that accountability group.
class DiaryService {
  DiaryService._();
  static final DiaryService instance = DiaryService._();

  String get _base => ApiService.instance.baseUrl;
  String? get _token => ApiService.instance.auth?.token;

  Uri _u(String path) {
    final base = _base.endsWith('/') ? _base.substring(0, _base.length - 1) : _base;
    final p = path.startsWith('/') ? path : '/$path';
    return Uri.parse('$base$p');
  }

  Map<String, String> _headers({bool jsonBody = false}) {
    final h = <String, String>{'Accept': 'application/json'};
    if (jsonBody) h['Content-Type'] = 'application/json';
    final t = _token;
    if (t != null) h['Authorization'] = 'Bearer $t';
    return h;
  }

  Future<List<DiaryEntry>> listMine() async {
    final r = await http.get(_u('/api/tlife/diary'), headers: _headers());
    _expect(r);
    return (jsonDecode(r.body) as List<dynamic>)
        .map((e) => DiaryEntry.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<List<DiaryEntry>> listForGroup(String groupId) async {
    final r = await http.get(_u('/api/tlife/groups/$groupId/diary'),
        headers: _headers());
    _expect(r);
    return (jsonDecode(r.body) as List<dynamic>)
        .map((e) => DiaryEntry.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<DiaryEntry> getOne(int id) async {
    final r = await http.get(_u('/api/tlife/diary/$id'), headers: _headers());
    _expect(r);
    return DiaryEntry.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<DiaryEntry> create({
    required DateTime entryDate,
    String? title,
    String? body,
    double? bodyweightLbs,
    double? bodyFatPct,
    int? caloriesIn,
    int? caloriesOut,
    int? workoutsCompleted,
    List<int>? progressPhotoIds,
    String? sharedToGroupId,
  }) async {
    final r = await http.post(_u('/api/tlife/diary'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          'entryDate': entryDate.toIso8601String(),
          if (title != null) 'title': title,
          if (body != null) 'body': body,
          if (bodyweightLbs != null) 'bodyweightLbs': bodyweightLbs,
          if (bodyFatPct != null) 'bodyFatPct': bodyFatPct,
          if (caloriesIn != null) 'caloriesIn': caloriesIn,
          if (caloriesOut != null) 'caloriesOut': caloriesOut,
          if (workoutsCompleted != null) 'workoutsCompleted': workoutsCompleted,
          if (progressPhotoIds != null) 'progressPhotoIds': progressPhotoIds,
          if (sharedToGroupId != null) 'sharedToGroupId': sharedToGroupId,
        }));
    _expect(r);
    return DiaryEntry.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<DiaryEntry> update(
    int id, {
    DateTime? entryDate,
    String? title,
    String? body,
    double? bodyweightLbs,
    double? bodyFatPct,
    int? caloriesIn,
    int? caloriesOut,
    int? workoutsCompleted,
    List<int>? progressPhotoIds,
    String? sharedToGroupId,
    bool? unshare,
  }) async {
    final r = await http.patch(_u('/api/tlife/diary/$id'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          if (entryDate != null) 'entryDate': entryDate.toIso8601String(),
          if (title != null) 'title': title,
          if (body != null) 'body': body,
          if (bodyweightLbs != null) 'bodyweightLbs': bodyweightLbs,
          if (bodyFatPct != null) 'bodyFatPct': bodyFatPct,
          if (caloriesIn != null) 'caloriesIn': caloriesIn,
          if (caloriesOut != null) 'caloriesOut': caloriesOut,
          if (workoutsCompleted != null) 'workoutsCompleted': workoutsCompleted,
          if (progressPhotoIds != null) 'progressPhotoIds': progressPhotoIds,
          if (sharedToGroupId != null) 'sharedToGroupId': sharedToGroupId,
          if (unshare != null) 'unshare': unshare,
        }));
    _expect(r);
    return DiaryEntry.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> delete(int id) async {
    final r = await http.delete(_u('/api/tlife/diary/$id'), headers: _headers());
    _expect(r);
  }

  void _expect(http.Response r) {
    if (r.statusCode >= 200 && r.statusCode < 300) return;
    String message = r.body.isEmpty ? 'HTTP ${r.statusCode}' : r.body;
    try {
      final j = jsonDecode(r.body);
      if (j is Map && j['error'] != null) message = j['error'].toString();
      if (j is Map && j['message'] != null) message = j['message'].toString();
    } catch (_) {}
    throw Exception('${r.statusCode}: $message');
  }
}
