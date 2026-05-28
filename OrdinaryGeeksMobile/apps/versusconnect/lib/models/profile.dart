class PlayerProfile {
  PlayerProfile({
    required this.userId,
    required this.displayName,
    this.bio,
    this.avatarUrl,
    this.homeLatitude,
    this.homeLongitude,
    required this.avgReliability,
    required this.avgFun,
    required this.ratingCount,
    required this.eventsHosted,
    required this.eventsAttended,
  });

  final String userId;
  final String displayName;
  final String? bio;
  final String? avatarUrl;
  final double? homeLatitude;
  final double? homeLongitude;
  final double avgReliability;
  final double avgFun;
  final int ratingCount;
  final int eventsHosted;
  final int eventsAttended;

  factory PlayerProfile.fromJson(Map<String, dynamic> j) => PlayerProfile(
        userId: j['userId'] as String,
        displayName: j['displayName'] as String,
        bio: j['bio'] as String?,
        avatarUrl: j['avatarUrl'] as String?,
        homeLatitude: (j['homeLatitude'] as num?)?.toDouble(),
        homeLongitude: (j['homeLongitude'] as num?)?.toDouble(),
        avgReliability: (j['avgReliability'] as num?)?.toDouble() ?? 0,
        avgFun: (j['avgFun'] as num?)?.toDouble() ?? 0,
        ratingCount: (j['ratingCount'] as num?)?.toInt() ?? 0,
        eventsHosted: (j['eventsHosted'] as num?)?.toInt() ?? 0,
        eventsAttended: (j['eventsAttended'] as num?)?.toInt() ?? 0,
      );
}
