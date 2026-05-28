class Signup {
  Signup({
    required this.eventSignupId,
    required this.userId,
    required this.displayName,
    this.avatarUrl,
    required this.status,
    this.note,
    required this.joinedAt,
  });

  final int eventSignupId;
  final String userId;
  final String displayName;
  final String? avatarUrl;
  final int status;
  final String? note;
  final DateTime joinedAt;

  factory Signup.fromJson(Map<String, dynamic> j) => Signup(
        eventSignupId: (j['eventSignupId'] as num).toInt(),
        userId: j['userId'] as String,
        displayName: j['displayName'] as String,
        avatarUrl: j['avatarUrl'] as String?,
        status: (j['status'] as num).toInt(),
        note: j['note'] as String?,
        joinedAt: DateTime.parse(j['joinedAt'] as String),
      );
}

const Map<int, String> kSignupStatusLabel = {
  0: 'Going',
  1: 'Maybe',
  2: 'Waitlist',
  10: 'No-show',
  11: 'Attended',
  20: 'Withdrew',
};
