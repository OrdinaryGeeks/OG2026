/// Display labels for GameType. Keep in sync with backend Domain.GameType.
const Map<int, String> kGameTypeLabel = {
  0: 'Other',
  1: 'Basketball',
  2: 'Volleyball',
  3: 'Soccer',
  4: 'Tennis',
  5: 'Pickleball',
  6: 'Golf',
  10: 'Card game',
  11: 'Board game',
  20: 'Video game',
  21: 'Tabletop RPG',
};

const Map<int, String> kEventModeLabel = {
  0: 'Co-op',
  1: 'Versus',
  2: 'Either',
};

const Map<int, String> kEventStatusLabel = {
  0: 'Scheduled',
  1: 'Cancelled',
  2: 'Completed',
};

class EventSummary {
  EventSummary({
    required this.eventId,
    required this.title,
    required this.gameType,
    this.gameLabel,
    required this.mode,
    required this.startsAt,
    this.endsAt,
    required this.latitude,
    required this.longitude,
    this.venueName,
    this.address,
    required this.distanceKm,
    this.maxPlayers,
    required this.goingCount,
    required this.waitlistCount,
    required this.status,
    required this.hostUserId,
    required this.hostDisplayName,
    this.hostAvatarUrl,
  });

  final int eventId;
  final String title;
  final int gameType;
  final String? gameLabel;
  final int mode;
  final DateTime startsAt;
  final DateTime? endsAt;
  final double latitude;
  final double longitude;
  final String? venueName;
  final String? address;
  final double distanceKm;
  final int? maxPlayers;
  final int goingCount;
  final int waitlistCount;
  final int status;
  final String hostUserId;
  final String hostDisplayName;
  final String? hostAvatarUrl;

  factory EventSummary.fromJson(Map<String, dynamic> j) => EventSummary(
        eventId: (j['eventId'] as num).toInt(),
        title: j['title'] as String,
        gameType: (j['gameType'] as num).toInt(),
        gameLabel: j['gameLabel'] as String?,
        mode: (j['mode'] as num).toInt(),
        startsAt: DateTime.parse(j['startsAt'] as String),
        endsAt: j['endsAt'] == null ? null : DateTime.parse(j['endsAt'] as String),
        latitude: (j['latitude'] as num).toDouble(),
        longitude: (j['longitude'] as num).toDouble(),
        venueName: j['venueName'] as String?,
        address: j['address'] as String?,
        distanceKm: (j['distanceKm'] as num?)?.toDouble() ?? 0,
        maxPlayers: (j['maxPlayers'] as num?)?.toInt(),
        goingCount: (j['goingCount'] as num?)?.toInt() ?? 0,
        waitlistCount: (j['waitlistCount'] as num?)?.toInt() ?? 0,
        status: (j['status'] as num).toInt(),
        hostUserId: j['hostUserId'] as String,
        hostDisplayName: j['hostDisplayName'] as String,
        hostAvatarUrl: j['hostAvatarUrl'] as String?,
      );
}

class EventDetail {
  EventDetail({
    required this.summary,
    this.description,
    required this.signups,
    this.mySignupStatus,
    required this.iCanRate,
    this.myEventRating,
  });

  final EventSummary summary;
  final String? description;
  final List<EventSignupView> signups;
  final int? mySignupStatus;
  final bool iCanRate;
  final double? myEventRating;

  factory EventDetail.fromJson(Map<String, dynamic> j) => EventDetail(
        summary: EventSummary.fromJson(j['summary'] as Map<String, dynamic>),
        description: j['description'] as String?,
        signups: ((j['signups'] as List?) ?? [])
            .map((e) => EventSignupView.fromJson(e as Map<String, dynamic>))
            .toList(),
        mySignupStatus: (j['mySignupStatus'] as num?)?.toInt(),
        iCanRate: j['iCanRate'] as bool? ?? false,
        myEventRating: (j['myEventRating'] as num?)?.toDouble(),
      );
}

class EventSignupView {
  EventSignupView({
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

  factory EventSignupView.fromJson(Map<String, dynamic> j) => EventSignupView(
        eventSignupId: (j['eventSignupId'] as num).toInt(),
        userId: j['userId'] as String,
        displayName: j['displayName'] as String,
        avatarUrl: j['avatarUrl'] as String?,
        status: (j['status'] as num).toInt(),
        note: j['note'] as String?,
        joinedAt: DateTime.parse(j['joinedAt'] as String),
      );
}
