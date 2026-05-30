import 'dart:io';
import 'package:http/http.dart' as http;
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart' as og;
import '../config.dart';
import '../models/goal_models.dart';

/// Thin wrapper over the unified backend's `/api/goals/*` endpoints. Auth +
/// session storage go through the shared `og.AuthClient`, so a sign-in here is
/// picked up by sibling OrdinaryGeeks apps. API calls use `og.ApiClient` (auth
/// header + 401 handling); the R2 PUT is a raw http call (no bearer — that
/// isn't part of the presigned signature).
class ApiService {
  ApiService() : _auth = og.AuthClient(baseUrl: AppConfig.apiBaseUrl);

  final og.AuthClient _auth;

  og.AuthClient get auth => _auth;
  og.ApiClient get _api => _auth.api;

  Future<og.AuthSession?> restore() => _auth.restore();
  Future<og.AuthSession> login(String email, String password) =>
      _auth.login(email, password);
  Future<og.AuthSession> register({
    required String email,
    required String password,
    required String displayName,
  }) =>
      _auth.register(
        email: email,
        password: password,
        displayName: displayName,
        sections: const ['goals'],
      );
  Future<void> signOut() => _auth.signOut();

  String? get myUserId => _auth.current?.user.id;

  // ---- Goals ----
  Future<List<Goal>> listGoals({String? status}) async {
    final qp = status == null ? '' : '?status=$status';
    final data = await _api.get('/api/goals$qp') as List;
    return data.map((j) => Goal.fromJson(j as Map<String, dynamic>)).toList();
  }

  Future<Goal> getGoal(String id) async {
    final data = await _api.get('/api/goals/$id') as Map<String, dynamic>;
    return Goal.fromJson(data);
  }

  Future<Goal> createGoal({
    required String title,
    String description = '',
    String category = '',
    bool isGroup = false,
    String visibility = 'friends',
  }) async {
    final data = await _api.post('/api/goals', body: {
      'title': title,
      'description': description,
      'category': category,
      'isGroup': isGroup,
      'visibility': visibility,
    }) as Map<String, dynamic>;
    return Goal.fromJson(data);
  }

  Future<void> completeGoal(String id) => _api.post('/api/goals/$id/complete');
  Future<void> deleteGoal(String id) => _api.post('/api/goals/$id/delete');
  Future<void> leaveGoal(String id) => _api.post('/api/goals/$id/leave');

  Future<List<Map<String, dynamic>>> participants(String id) async {
    final data = await _api.get('/api/goals/$id/participants') as List;
    return data.cast<Map<String, dynamic>>();
  }

  Future<Goal> joinByCode(String code) async {
    final data = await _api.post('/api/goals/join', body: {'inviteCode': code})
        as Map<String, dynamic>;
    return Goal.fromJson(data);
  }

  Future<void> inviteFriend(String goalId, String userId) =>
      _api.post('/api/goals/$goalId/invite', body: {'userId': userId});

  Future<Goal> rotateInvite(String id) async {
    final data = await _api.post('/api/goals/$id/rotate-invite') as Map<String, dynamic>;
    return Goal.fromJson(data);
  }

  // ---- Updates (posts) ----
  Future<List<GoalUpdate>> listUpdates(String goalId) async {
    final data = await _api.get('/api/goals/$goalId/updates') as List;
    return data.map((j) => GoalUpdate.fromJson(j as Map<String, dynamic>)).toList();
  }

  Future<GoalUpdate> getUpdate(String updateId) async {
    final data = await _api.get('/api/goals/updates/$updateId') as Map<String, dynamic>;
    return GoalUpdate.fromJson(data);
  }

  Future<GoalUpdate> createUpdate(String goalId, String body) async {
    final data = await _api.post('/api/goals/$goalId/updates', body: {'body': body})
        as Map<String, dynamic>;
    return GoalUpdate.fromJson(data);
  }

  /// Three-step photo attach: presign → PUT to R2 → confirm.
  Future<void> uploadPhoto(String updateId, File file) async {
    final ct = _contentType(file.path);
    final presign = await _api.post('/api/goals/updates/$updateId/photos/upload-url',
        body: {'contentType': ct, 'extension': _extension(file.path)}) as Map<String, dynamic>;

    final bytes = await file.readAsBytes();
    final put = await http.put(
      Uri.parse(presign['uploadUrl'] as String),
      headers: {'Content-Type': ct},
      body: bytes,
    );
    if (put.statusCode < 200 || put.statusCode >= 300) {
      throw Exception('Photo upload failed (${put.statusCode}).');
    }
    await _api.post('/api/goals/photos/${presign['photoId']}/confirm',
        body: {'sizeBytes': bytes.length});
  }

  // ---- Comments ----
  Future<List<GoalComment>> listComments(String updateId) async {
    final data = await _api.get('/api/goals/updates/$updateId/comments') as List;
    return data.map((j) => GoalComment.fromJson(j as Map<String, dynamic>)).toList();
  }

  Future<void> addComment(String updateId, String body) =>
      _api.post('/api/goals/updates/$updateId/comments', body: {'body': body});

  // ---- Friends ----
  Future<List<Friend>> listFriends() async {
    final data = await _api.get('/api/goals/friends') as List;
    return data.map((j) => Friend.fromJson(j as Map<String, dynamic>)).toList();
  }

  Future<List<FriendRequest>> listRequests() async {
    final data = await _api.get('/api/goals/friends/requests') as List;
    return data.map((j) => FriendRequest.fromJson(j as Map<String, dynamic>)).toList();
  }

  Future<List<UserSearchResult>> searchUsers(String q) async {
    final data = await _api.get('/api/goals/friends/search?q=${Uri.encodeQueryComponent(q)}') as List;
    return data.map((j) => UserSearchResult.fromJson(j as Map<String, dynamic>)).toList();
  }

  Future<void> sendRequest(String addresseeId) =>
      _api.post('/api/goals/friends/request', body: {'addresseeId': addresseeId});
  Future<void> acceptRequest(String id) =>
      _api.post('/api/goals/friends/requests/$id/accept');
  Future<void> declineRequest(String id) =>
      _api.post('/api/goals/friends/requests/$id/decline');
  Future<void> removeFriend(String userId) =>
      _api.post('/api/goals/friends/$userId/remove');

  // ---- Feed ----
  Future<List<GoalUpdate>> feed() async {
    final data = await _api.get('/api/goals/feed') as List;
    return data.map((j) => GoalUpdate.fromJson(j as Map<String, dynamic>)).toList();
  }

  String _extension(String path) {
    final i = path.lastIndexOf('.');
    return i >= 0 ? path.substring(i + 1).toLowerCase() : 'jpg';
  }

  String _contentType(String path) {
    switch (_extension(path)) {
      case 'png':
        return 'image/png';
      case 'gif':
        return 'image/gif';
      case 'webp':
        return 'image/webp';
      case 'heic':
        return 'image/heic';
      default:
        return 'image/jpeg';
    }
  }
}
