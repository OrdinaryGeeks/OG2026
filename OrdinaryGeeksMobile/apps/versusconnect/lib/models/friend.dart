class Friend {
  Friend({
    required this.friendshipId,
    required this.userId,
    required this.displayName,
    this.avatarUrl,
    required this.status,
    required this.theyRequested,
    required this.createdAt,
    this.respondedAt,
  });

  final int friendshipId;
  final String userId;
  final String displayName;
  final String? avatarUrl;
  final int status;
  final bool theyRequested;
  final DateTime createdAt;
  final DateTime? respondedAt;

  factory Friend.fromJson(Map<String, dynamic> j) => Friend(
        friendshipId: (j['friendshipId'] as num).toInt(),
        userId: j['userId'] as String,
        displayName: j['displayName'] as String,
        avatarUrl: j['avatarUrl'] as String?,
        status: (j['status'] as num).toInt(),
        theyRequested: j['theyRequested'] as bool? ?? false,
        createdAt: DateTime.parse(j['createdAt'] as String),
        respondedAt: j['respondedAt'] == null ? null : DateTime.parse(j['respondedAt'] as String),
      );
}

const Map<int, String> kFriendStatusLabel = {
  0: 'Pending',
  1: 'Accepted',
  2: 'Blocked',
  3: 'Declined',
};
