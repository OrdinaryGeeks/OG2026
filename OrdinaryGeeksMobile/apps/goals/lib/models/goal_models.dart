class Goal {
  final String id;
  final String ownerId;
  final String title;
  final String description;
  final String category;
  final String status;
  final bool isGroup;
  final String visibility;
  final String? inviteCode;
  final DateTime createdAt;
  final int participantCount;
  final String? callerRole;

  Goal({
    required this.id,
    required this.ownerId,
    required this.title,
    required this.description,
    required this.category,
    required this.status,
    required this.isGroup,
    required this.visibility,
    required this.inviteCode,
    required this.createdAt,
    required this.participantCount,
    required this.callerRole,
  });

  bool get isOwner => callerRole == 'owner';

  factory Goal.fromJson(Map<String, dynamic> j) => Goal(
        id: j['id'] as String,
        ownerId: (j['ownerId'] ?? '') as String,
        title: (j['title'] ?? '') as String,
        description: (j['description'] ?? '') as String,
        category: (j['category'] ?? '') as String,
        status: (j['status'] ?? 'active') as String,
        isGroup: (j['isGroup'] ?? false) as bool,
        visibility: (j['visibility'] ?? 'friends') as String,
        inviteCode: j['inviteCode'] as String?,
        createdAt: DateTime.parse(j['createdAt'] as String),
        participantCount: (j['participantCount'] ?? 0) as int,
        callerRole: j['callerRole'] as String?,
      );
}

class Photo {
  final String id;
  final String url;

  Photo({required this.id, required this.url});

  factory Photo.fromJson(Map<String, dynamic> j) =>
      Photo(id: j['id'] as String, url: (j['url'] ?? '') as String);
}

class GoalUpdate {
  final String id;
  final String goalId;
  final String? goalTitle;
  final String authorId;
  final String? authorDisplayName;
  final String body;
  final DateTime createdAt;
  final List<Photo> photos;
  final int commentCount;

  GoalUpdate({
    required this.id,
    required this.goalId,
    required this.goalTitle,
    required this.authorId,
    required this.authorDisplayName,
    required this.body,
    required this.createdAt,
    required this.photos,
    required this.commentCount,
  });

  factory GoalUpdate.fromJson(Map<String, dynamic> j) => GoalUpdate(
        id: j['id'] as String,
        goalId: j['goalId'] as String,
        goalTitle: j['goalTitle'] as String?,
        authorId: (j['authorId'] ?? '') as String,
        authorDisplayName: j['authorDisplayName'] as String?,
        body: (j['body'] ?? '') as String,
        createdAt: DateTime.parse(j['createdAt'] as String),
        photos: ((j['photos'] ?? []) as List)
            .map((p) => Photo.fromJson(p as Map<String, dynamic>))
            .toList(),
        commentCount: (j['commentCount'] ?? 0) as int,
      );
}

class GoalComment {
  final String id;
  final String authorId;
  final String? authorDisplayName;
  final String body;
  final DateTime createdAt;

  GoalComment({
    required this.id,
    required this.authorId,
    required this.authorDisplayName,
    required this.body,
    required this.createdAt,
  });

  factory GoalComment.fromJson(Map<String, dynamic> j) => GoalComment(
        id: j['id'] as String,
        authorId: (j['authorId'] ?? '') as String,
        authorDisplayName: j['authorDisplayName'] as String?,
        body: (j['body'] ?? '') as String,
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}

class Friend {
  final String userId;
  final String? displayName;
  final String? email;

  Friend({required this.userId, required this.displayName, required this.email});

  String get label => displayName ?? email ?? userId;

  factory Friend.fromJson(Map<String, dynamic> j) => Friend(
        userId: j['userId'] as String,
        displayName: j['displayName'] as String?,
        email: j['email'] as String?,
      );
}

class FriendRequest {
  final String id;
  final String direction; // incoming | outgoing
  final String userId;
  final String? displayName;
  final String? email;

  FriendRequest({
    required this.id,
    required this.direction,
    required this.userId,
    required this.displayName,
    required this.email,
  });

  String get label => displayName ?? email ?? userId;

  factory FriendRequest.fromJson(Map<String, dynamic> j) => FriendRequest(
        id: j['id'] as String,
        direction: (j['direction'] ?? 'incoming') as String,
        userId: (j['userId'] ?? '') as String,
        displayName: j['displayName'] as String?,
        email: j['email'] as String?,
      );
}

class UserSearchResult {
  final String userId;
  final String? displayName;
  final String? email;
  final String relationshipStatus; // none | friends | request_sent | request_received

  UserSearchResult({
    required this.userId,
    required this.displayName,
    required this.email,
    required this.relationshipStatus,
  });

  String get label => displayName ?? email ?? userId;

  factory UserSearchResult.fromJson(Map<String, dynamic> j) => UserSearchResult(
        userId: j['userId'] as String,
        displayName: j['displayName'] as String?,
        email: j['email'] as String?,
        relationshipStatus: (j['relationshipStatus'] ?? 'none') as String,
      );
}
