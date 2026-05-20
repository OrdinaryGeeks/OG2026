import 'dart:convert';

import 'package:http/http.dart' as http;

import '../models/steeple.dart';
import 'api_service.dart';

/// REST client for the Steeple section. Reuses the auth/token + base
/// URL from [ApiService] singleton.
class SteepleService {
  SteepleService._();
  static final SteepleService instance = SteepleService._();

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

  Future<List<SteepleTradition>> traditions() async {
    final r = await http.get(_u('/api/tlife/steeple/traditions'),
        headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows
        .map((e) => SteepleTradition.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<List<SteepleTrack>> tracksIn(String traditionSlug) async {
    final r = await http.get(
        _u('/api/tlife/steeple/traditions/$traditionSlug/tracks'),
        headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows
        .map((e) => SteepleTrack.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<SteepleTrackDetail> track(String trackId) async {
    final r = await http.get(_u('/api/tlife/steeple/tracks/$trackId'),
        headers: _headers());
    _expect(r);
    return SteepleTrackDetail.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<List<SteepleEnrollment>> myEnrollments() async {
    final r = await http.get(_u('/api/tlife/steeple/enrollments'),
        headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows
        .map((e) => SteepleEnrollment.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<SteepleEnrollment> enroll(String trackId) async {
    final r = await http.post(
        _u('/api/tlife/steeple/tracks/$trackId/enroll'),
        headers: _headers());
    _expect(r);
    return SteepleEnrollment.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> leave(String enrollmentId) async {
    final r = await http.post(
        _u('/api/tlife/steeple/enrollments/$enrollmentId/leave'),
        headers: _headers());
    _expect(r);
  }

  Future<SteepleLesson> lesson(String lessonId) async {
    final r = await http.get(_u('/api/tlife/steeple/lessons/$lessonId'),
        headers: _headers());
    _expect(r);
    return SteepleLesson.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<SteepleLesson> complete(String lessonId, {String? reflection}) async {
    final r = await http.post(
        _u('/api/tlife/steeple/lessons/$lessonId/complete'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'reflection': reflection}));
    _expect(r);
    return SteepleLesson.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<SteepleLesson> saveReflection(String lessonId, String reflection) async {
    final r = await http.put(
        _u('/api/tlife/steeple/lessons/$lessonId/reflection'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'reflection': reflection}));
    _expect(r);
    return SteepleLesson.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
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
