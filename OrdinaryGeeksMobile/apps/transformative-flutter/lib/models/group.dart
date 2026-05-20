/// DTOs for accountability groups. Wire format mirrors the .NET API's
/// camelCase JSON exactly (see `OrdinaryGeeks.TLife.Dtos.GroupDtos`).
class AccountabilityGroup {
  final String id;
  final String name;
  final String description;
  /// "open" | "request" | "secret".
  final String privacy;
  final String focus;
  final String ownerId;
  final int memberCount;
  final DateTime createdAt;
  final DateTime updatedAt;
  /// "owner" | "moderator" | "member" if the caller belongs to the group.
  final String? myRole;
  /// Non-null only when the caller is the owner.
  final int? pendingRequestCount;

  const AccountabilityGroup({
    required this.id,
    required this.name,
    required this.description,
    required this.privacy,
    required this.focus,
    required this.ownerId,
    required this.memberCount,
    required this.createdAt,
    required this.updatedAt,
    required this.myRole,
    required this.pendingRequestCount,
  });

  factory AccountabilityGroup.fromJson(Map<String, dynamic> j) =>
      AccountabilityGroup(
        id: j['id'] as String,
        name: j['name'] as String,
        description: (j['description'] ?? '') as String,
        privacy: j['privacy'] as String,
        focus: (j['focus'] ?? '') as String,
        ownerId: j['ownerId'] as String,
        memberCount: (j['memberCount'] as num).toInt(),
        createdAt: DateTime.parse(j['createdAt'] as String),
        updatedAt: DateTime.parse(
            (j['updatedAt'] ?? j['createdAt']) as String),
        myRole: j['myRole'] as String?,
        pendingRequestCount: (j['pendingRequestCount'] as num?)?.toInt(),
      );

  bool get isMember => myRole != null;
  bool get isOwner => myRole == 'owner';
}

class GroupMember {
  final String userId;
  final String? displayName;
  final String role;
  final DateTime joinedAt;

  const GroupMember({
    required this.userId,
    required this.displayName,
    required this.role,
    required this.joinedAt,
  });

  factory GroupMember.fromJson(Map<String, dynamic> j) => GroupMember(
        userId: j['userId'] as String,
        displayName: j['displayName'] as String?,
        role: j['role'] as String,
        joinedAt: DateTime.parse(j['joinedAt'] as String),
      );
}

class GroupJoinRequest {
  final String id;
  final String groupId;
  final String userId;
  final String? message;
  final String status;
  final DateTime requestedAt;

  const GroupJoinRequest({
    required this.id,
    required this.groupId,
    required this.userId,
    required this.message,
    required this.status,
    required this.requestedAt,
  });

  factory GroupJoinRequest.fromJson(Map<String, dynamic> j) => GroupJoinRequest(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        userId: j['userId'] as String,
        message: j['message'] as String?,
        status: j['status'] as String,
        requestedAt: DateTime.parse(j['requestedAt'] as String),
      );
}

class GroupPost {
  final String id;
  final String groupId;
  final String authorId;
  final String? authorDisplayName;
  final String body;
  final double? weightLbs;
  /// "great" | "good" | "ok" | "low" | "struggling".
  final String? mood;
  /// "on-plan" | "off-plan" | "binged" | "fasting" | "macros-hit".
  final String? eatingTag;
  final int commentCount;
  int cheerCount;
  bool mineCheered;
  final DateTime createdAt;

  GroupPost({
    required this.id,
    required this.groupId,
    required this.authorId,
    required this.authorDisplayName,
    required this.body,
    required this.weightLbs,
    required this.mood,
    required this.eatingTag,
    required this.commentCount,
    required this.cheerCount,
    required this.mineCheered,
    required this.createdAt,
  });

  factory GroupPost.fromJson(Map<String, dynamic> j) => GroupPost(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        authorId: j['authorId'] as String,
        authorDisplayName: j['authorDisplayName'] as String?,
        body: j['body'] as String,
        weightLbs: (j['weightLbs'] as num?)?.toDouble(),
        mood: j['mood'] as String?,
        eatingTag: j['eatingTag'] as String?,
        commentCount: (j['commentCount'] as num).toInt(),
        cheerCount: (j['cheerCount'] as num).toInt(),
        mineCheered: (j['mineCheered'] as bool?) ?? false,
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}

class GroupComment {
  final String id;
  final String postId;
  final String authorId;
  final String? authorDisplayName;
  final String body;
  final DateTime createdAt;

  const GroupComment({
    required this.id,
    required this.postId,
    required this.authorId,
    required this.authorDisplayName,
    required this.body,
    required this.createdAt,
  });

  factory GroupComment.fromJson(Map<String, dynamic> j) => GroupComment(
        id: j['id'] as String,
        postId: j['postId'] as String,
        authorId: j['authorId'] as String,
        authorDisplayName: j['authorDisplayName'] as String?,
        body: j['body'] as String,
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}

class GroupChatMessage {
  final String id;
  final String groupId;
  final String authorId;
  final String? authorDisplayName;
  final String body;
  final DateTime sentAt;

  const GroupChatMessage({
    required this.id,
    required this.groupId,
    required this.authorId,
    required this.authorDisplayName,
    required this.body,
    required this.sentAt,
  });

  factory GroupChatMessage.fromJson(Map<String, dynamic> j) => GroupChatMessage(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        authorId: j['authorId'] as String,
        authorDisplayName: j['authorDisplayName'] as String?,
        body: j['body'] as String,
        sentAt: DateTime.parse(j['sentAt'] as String),
      );
}
