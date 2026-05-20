import 'dart:convert';

import 'package:http/http.dart' as http;

import '../models/group.dart';
import 'api_service.dart';

/// REST client for accountability groups. Reuses the auth/token + base
/// URL from the existing [ApiService] singleton so all calls stay on the
/// same session.
///
/// v1 chat is REST-polled (see [GroupDetailScreen]); the web client uses
/// SignalR for live updates. Adding `signalr_netcore` to Flutter is a
/// future task once group activity volume justifies it.
class GroupsService {
  GroupsService._();
  static final GroupsService instance = GroupsService._();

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

  // ── Group discovery / CRUD ──────────────────────────────────────────────

  Future<List<AccountabilityGroup>> list({
    String? q,
    String? focus,
    bool mine = false,
  }) async {
    final r = await http.get(_u('/api/tlife/groups', {
      if (q != null && q.isNotEmpty) 'q': q,
      if (focus != null && focus.isNotEmpty) 'focus': focus,
      'mine': mine,
    }), headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows.map((e) =>
        AccountabilityGroup.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<AccountabilityGroup> get(String id) async {
    final r = await http.get(_u('/api/tlife/groups/$id'), headers: _headers());
    _expect(r);
    return AccountabilityGroup.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<AccountabilityGroup> create({
    required String name,
    required String description,
    required String privacy,
    required String focus,
  }) async {
    final r = await http.post(_u('/api/tlife/groups'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          'name': name,
          'description': description,
          'privacy': privacy,
          'focus': focus,
        }));
    _expect(r);
    return AccountabilityGroup.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> delete(String id) async {
    final r = await http.delete(_u('/api/tlife/groups/$id'),
        headers: _headers());
    _expect(r);
  }

  // ── Membership ──────────────────────────────────────────────────────────

  Future<List<GroupMember>> members(String groupId) async {
    final r = await http.get(_u('/api/tlife/groups/$groupId/members'),
        headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows.map((e) =>
        GroupMember.fromJson(e as Map<String, dynamic>)).toList();
  }

  /// Returns true on immediate join, false if the request is pending.
  Future<bool> join(String groupId, {String? message}) async {
    final r = await http.post(_u('/api/tlife/groups/$groupId/join'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'message': message}));
    _expect(r);
    return r.statusCode == 200;
  }

  Future<void> leave(String groupId) async {
    final r = await http.post(_u('/api/tlife/groups/$groupId/leave'),
        headers: _headers());
    _expect(r);
  }

  Future<void> removeMember(String groupId, String userId) async {
    final r = await http.delete(
        _u('/api/tlife/groups/$groupId/members/$userId'),
        headers: _headers());
    _expect(r);
  }

  Future<List<GroupJoinRequest>> joinRequests(String groupId) async {
    final r = await http.get(_u('/api/tlife/groups/$groupId/requests'),
        headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows.map((e) =>
        GroupJoinRequest.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<void> decideRequest(
      String groupId, String requestId, String decision) async {
    final r = await http.post(
        _u('/api/tlife/groups/$groupId/requests/$requestId/decision'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'decision': decision}));
    _expect(r);
  }

  // ── Feed ────────────────────────────────────────────────────────────────

  Future<List<GroupPost>> posts(String groupId,
      {DateTime? before, int take = 30}) async {
    final r = await http.get(_u('/api/tlife/groups/$groupId/posts', {
      if (before != null) 'before': before.toUtc().toIso8601String(),
      'take': take,
    }), headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows.map((e) =>
        GroupPost.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<GroupPost> createPost(String groupId, {
    required String body,
    double? weightLbs,
    String? mood,
    String? eatingTag,
  }) async {
    final r = await http.post(_u('/api/tlife/groups/$groupId/posts'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          'body': body,
          if (weightLbs != null) 'weightLbs': weightLbs,
          if (mood != null) 'mood': mood,
          if (eatingTag != null) 'eatingTag': eatingTag,
        }));
    _expect(r);
    return GroupPost.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> deletePost(String groupId, String postId) async {
    final r = await http.delete(
        _u('/api/tlife/groups/$groupId/posts/$postId'),
        headers: _headers());
    _expect(r);
  }

  Future<List<GroupComment>> comments(String groupId, String postId) async {
    final r = await http.get(
        _u('/api/tlife/groups/$groupId/posts/$postId/comments'),
        headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows.map((e) =>
        GroupComment.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<GroupComment> addComment(
      String groupId, String postId, String body) async {
    final r = await http.post(
        _u('/api/tlife/groups/$groupId/posts/$postId/comments'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'body': body}));
    _expect(r);
    return GroupComment.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> cheer(String groupId, String postId) async {
    final r = await http.post(
        _u('/api/tlife/groups/$groupId/posts/$postId/cheer'),
        headers: _headers());
    _expect(r);
  }

  Future<void> uncheer(String groupId, String postId) async {
    final r = await http.delete(
        _u('/api/tlife/groups/$groupId/posts/$postId/cheer'),
        headers: _headers());
    _expect(r);
  }

  // ── Chat (REST-polled on Flutter) ───────────────────────────────────────

  Future<List<GroupChatMessage>> chatHistory(String groupId,
      {DateTime? before, int take = 50}) async {
    final r = await http.get(_u('/api/tlife/groups/$groupId/chat', {
      if (before != null) 'before': before.toUtc().toIso8601String(),
      'take': take,
    }), headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows.map((e) =>
        GroupChatMessage.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<GroupChatMessage> sendChat(String groupId, String body) async {
    final r = await http.post(_u('/api/tlife/groups/$groupId/chat'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'body': body}));
    _expect(r);
    return GroupChatMessage.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  // ── Reports / blocks ────────────────────────────────────────────────────

  Future<void> report(String groupId, {
    required String targetType,
    String? targetId,
    String? targetUserId,
    required String reason,
    String? notes,
  }) async {
    final r = await http.post(_u('/api/tlife/groups/$groupId/reports'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          'targetType': targetType,
          if (targetId != null) 'targetId': targetId,
          if (targetUserId != null) 'targetUserId': targetUserId,
          'reason': reason,
          if (notes != null) 'notes': notes,
        }));
    _expect(r);
  }

  Future<void> block(String userId) async {
    final r = await http.post(_u('/api/tlife/blocks'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({'userId': userId}));
    _expect(r);
  }

  // ── Internal ────────────────────────────────────────────────────────────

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
