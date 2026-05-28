import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import '../models/models.dart';

/// Thin wrappers around the section's REST endpoints. The shared
/// [ApiClient] (held on [AuthClient.api]) handles the bearer token and
/// JSON serialization.
///
/// All mutations are POST — bare PUT/DELETE on a resource path is eaten
/// by IIS WebDAV on WinHost (ARCHITECTURE §6).
class GroupNoteTakeApi {
  GroupNoteTakeApi(this._auth);

  final AuthClient _auth;
  ApiClient get _api => _auth.api;

  static const _base = '/api/groupnotetake';

  // ─── Groups ─────────────────────────────────────────────

  Future<List<StudyGroup>> listGroups() async {
    final raw = await _api.get('$_base/groups') as List<dynamic>;
    return raw.map((e) => StudyGroup.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<StudyGroup> createGroup(String name) async {
    final raw = await _api.post('$_base/groups', body: {'name': name});
    return StudyGroup.fromJson(raw as Map<String, dynamic>);
  }

  Future<StudyGroup> joinGroup(String joinCode) async {
    final raw = await _api.post('$_base/groups/join', body: {'joinCode': joinCode});
    return StudyGroup.fromJson(raw as Map<String, dynamic>);
  }

  Future<void> leaveGroup(String groupId) =>
      _api.post('$_base/groups/$groupId/leave');

  Future<void> deleteGroup(String groupId) =>
      _api.post('$_base/groups/$groupId/delete');

  // ─── Notes ──────────────────────────────────────────────

  Future<List<Note>> listNotes(String groupId) async {
    final raw = await _api.get('$_base/groups/$groupId/notes') as List<dynamic>;
    return raw.map((e) => Note.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Note> createNote(String groupId,
      {String? className, required String title, required String body}) async {
    final raw = await _api.post('$_base/groups/$groupId/notes', body: {
      if (className != null && className.isNotEmpty) 'className': className,
      'title': title,
      'body': body,
    });
    return Note.fromJson(raw as Map<String, dynamic>);
  }

  // ─── Questions ──────────────────────────────────────────

  Future<List<Question>> listQuestions(String groupId) async {
    final raw = await _api.get('$_base/groups/$groupId/questions') as List<dynamic>;
    return raw.map((e) => Question.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Question> askQuestion(String groupId,
      {String? className, required String body}) async {
    final raw = await _api.post('$_base/groups/$groupId/questions', body: {
      if (className != null && className.isNotEmpty) 'className': className,
      'body': body,
    });
    return Question.fromJson(raw as Map<String, dynamic>);
  }

  Future<List<QuestionReply>> listReplies(String groupId, String questionId) async {
    final raw = await _api.get('$_base/groups/$groupId/questions/$questionId/replies') as List<dynamic>;
    return raw.map((e) => QuestionReply.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<QuestionReply> reply(String groupId, String questionId, String body) async {
    final raw = await _api.post(
      '$_base/groups/$groupId/questions/$questionId/replies',
      body: {'body': body},
    );
    return QuestionReply.fromJson(raw as Map<String, dynamic>);
  }

  // ─── Quiz alerts ────────────────────────────────────────

  Future<List<QuizAlert>> listQuizAlerts(String groupId) async {
    final raw = await _api.get('$_base/groups/$groupId/quiz-alerts') as List<dynamic>;
    return raw.map((e) => QuizAlert.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<QuizAlert> postQuizAlert(String groupId,
      {required String className, required String description, DateTime? expectedAt}) async {
    final raw = await _api.post('$_base/groups/$groupId/quiz-alerts', body: {
      'className': className,
      'description': description,
      'expectedAt': expectedAt?.toUtc().toIso8601String(),
    });
    return QuizAlert.fromJson(raw as Map<String, dynamic>);
  }

  // ─── Assignment updates ─────────────────────────────────

  Future<List<AssignmentUpdate>> listAssignmentUpdates(String groupId) async {
    final raw = await _api.get('$_base/groups/$groupId/assignment-updates') as List<dynamic>;
    return raw.map((e) => AssignmentUpdate.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<AssignmentUpdate> postAssignmentUpdate(
    String groupId, {
    required String className,
    required String assignmentName,
    required String changeType,
    required String description,
    DateTime? newDueDate,
  }) async {
    final raw = await _api.post('$_base/groups/$groupId/assignment-updates', body: {
      'className': className,
      'assignmentName': assignmentName,
      'changeType': changeType,
      'description': description,
      'newDueDate': newDueDate?.toUtc().toIso8601String(),
    });
    return AssignmentUpdate.fromJson(raw as Map<String, dynamic>);
  }

  // ─── Devices (FCM push) ─────────────────────────────────

  Future<void> registerDevice(String fcmToken, {String platform = 'android'}) =>
      _api.post('$_base/devices', body: {'fcmToken': fcmToken, 'platform': platform});

  Future<void> unregisterDevice(String fcmToken) =>
      _api.post('$_base/devices/unregister', body: {'fcmToken': fcmToken});
}
