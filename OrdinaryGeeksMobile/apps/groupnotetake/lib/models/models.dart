// Mirror of the C# DTOs in OrdinaryGeeks.Api/Controllers/GroupNoteTake/*.
// Field names match the camelCase JSON the backend ships.

class StudyGroup {
  StudyGroup({
    required this.id,
    required this.name,
    required this.joinCode,
    required this.role,
    required this.memberCount,
    required this.createdAt,
  });

  final String id;
  final String name;
  final String joinCode;
  final String role; // "owner" | "member"
  final int memberCount;
  final DateTime createdAt;

  factory StudyGroup.fromJson(Map<String, dynamic> j) => StudyGroup(
        id: j['id'] as String,
        name: j['name'] as String,
        joinCode: j['joinCode'] as String,
        role: j['role'] as String,
        memberCount: (j['memberCount'] as num).toInt(),
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}

class Note {
  Note({
    required this.id,
    required this.groupId,
    required this.authorId,
    required this.authorDisplayName,
    required this.className,
    required this.title,
    required this.body,
    required this.createdAt,
    required this.updatedAt,
  });

  final String id;
  final String groupId;
  final String authorId;
  final String authorDisplayName;
  final String? className;
  final String title;
  final String body;
  final DateTime createdAt;
  final DateTime updatedAt;

  factory Note.fromJson(Map<String, dynamic> j) => Note(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        authorId: j['authorId'] as String,
        authorDisplayName: j['authorDisplayName'] as String? ?? '',
        className: j['className'] as String?,
        title: j['title'] as String,
        body: j['body'] as String? ?? '',
        createdAt: DateTime.parse(j['createdAt'] as String),
        updatedAt: DateTime.parse(j['updatedAt'] as String),
      );
}

class Question {
  Question({
    required this.id,
    required this.groupId,
    required this.authorId,
    required this.authorDisplayName,
    required this.className,
    required this.body,
    required this.createdAt,
    required this.replyCount,
  });

  final String id;
  final String groupId;
  final String authorId;
  final String authorDisplayName;
  final String? className;
  final String body;
  final DateTime createdAt;
  final int replyCount;

  factory Question.fromJson(Map<String, dynamic> j) => Question(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        authorId: j['authorId'] as String,
        authorDisplayName: j['authorDisplayName'] as String? ?? '',
        className: j['className'] as String?,
        body: j['body'] as String? ?? '',
        createdAt: DateTime.parse(j['createdAt'] as String),
        replyCount: (j['replyCount'] as num?)?.toInt() ?? 0,
      );
}

class QuestionReply {
  QuestionReply({
    required this.id,
    required this.questionId,
    required this.authorId,
    required this.authorDisplayName,
    required this.body,
    required this.createdAt,
  });

  final String id;
  final String questionId;
  final String authorId;
  final String authorDisplayName;
  final String body;
  final DateTime createdAt;

  factory QuestionReply.fromJson(Map<String, dynamic> j) => QuestionReply(
        id: j['id'] as String,
        questionId: j['questionId'] as String,
        authorId: j['authorId'] as String,
        authorDisplayName: j['authorDisplayName'] as String? ?? '',
        body: j['body'] as String? ?? '',
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}

class QuizAlert {
  QuizAlert({
    required this.id,
    required this.groupId,
    required this.authorId,
    required this.authorDisplayName,
    required this.className,
    required this.description,
    required this.expectedAt,
    required this.createdAt,
  });

  final String id;
  final String groupId;
  final String authorId;
  final String authorDisplayName;
  final String className;
  final String description;
  final DateTime? expectedAt;
  final DateTime createdAt;

  factory QuizAlert.fromJson(Map<String, dynamic> j) => QuizAlert(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        authorId: j['authorId'] as String,
        authorDisplayName: j['authorDisplayName'] as String? ?? '',
        className: j['className'] as String,
        description: j['description'] as String? ?? '',
        expectedAt: j['expectedAt'] == null ? null : DateTime.parse(j['expectedAt'] as String),
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}

class AssignmentUpdate {
  AssignmentUpdate({
    required this.id,
    required this.groupId,
    required this.authorId,
    required this.authorDisplayName,
    required this.className,
    required this.assignmentName,
    required this.changeType,
    required this.description,
    required this.newDueDate,
    required this.createdAt,
  });

  final String id;
  final String groupId;
  final String authorId;
  final String authorDisplayName;
  final String className;
  final String assignmentName;
  final String changeType; // "due_date" | "scope" | "other"
  final String description;
  final DateTime? newDueDate;
  final DateTime createdAt;

  factory AssignmentUpdate.fromJson(Map<String, dynamic> j) => AssignmentUpdate(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        authorId: j['authorId'] as String,
        authorDisplayName: j['authorDisplayName'] as String? ?? '',
        className: j['className'] as String,
        assignmentName: j['assignmentName'] as String,
        changeType: j['changeType'] as String,
        description: j['description'] as String? ?? '',
        newDueDate: j['newDueDate'] == null ? null : DateTime.parse(j['newDueDate'] as String),
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}
