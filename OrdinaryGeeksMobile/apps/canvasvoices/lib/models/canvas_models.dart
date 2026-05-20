class Group {
  final String id;
  final String name;
  final String description;
  final String ownerId;
  final String visibility;
  final String? inviteCode;
  final DateTime createdAt;
  final int memberCount;
  final String? callerRole;

  Group({
    required this.id,
    required this.name,
    required this.description,
    required this.ownerId,
    required this.visibility,
    required this.inviteCode,
    required this.createdAt,
    required this.memberCount,
    required this.callerRole,
  });

  factory Group.fromJson(Map<String, dynamic> j) => Group(
        id: j['id'] as String,
        name: (j['name'] ?? '') as String,
        description: (j['description'] ?? '') as String,
        ownerId: (j['ownerId'] ?? '') as String,
        visibility: (j['visibility'] ?? 'private') as String,
        inviteCode: j['inviteCode'] as String?,
        createdAt: DateTime.parse(j['createdAt'] as String),
        memberCount: (j['memberCount'] ?? 0) as int,
        callerRole: j['callerRole'] as String?,
      );
}

class CvLocation {
  final String id;
  final String groupId;
  final String name;
  final String address;
  final double latitude;
  final double longitude;
  final String notes;

  CvLocation({
    required this.id,
    required this.groupId,
    required this.name,
    required this.address,
    required this.latitude,
    required this.longitude,
    required this.notes,
  });

  factory CvLocation.fromJson(Map<String, dynamic> j) => CvLocation(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        name: (j['name'] ?? '') as String,
        address: (j['address'] ?? '') as String,
        latitude: (j['latitude'] as num).toDouble(),
        longitude: (j['longitude'] as num).toDouble(),
        notes: (j['notes'] ?? '') as String,
      );
}

class CvEvent {
  final String id;
  final String groupId;
  final String locationId;
  final String? locationName;
  final String title;
  final String description;
  final DateTime occurredAt;
  final String status;
  final String proposedByUserId;
  final String? decisionNote;

  CvEvent({
    required this.id,
    required this.groupId,
    required this.locationId,
    required this.locationName,
    required this.title,
    required this.description,
    required this.occurredAt,
    required this.status,
    required this.proposedByUserId,
    required this.decisionNote,
  });

  factory CvEvent.fromJson(Map<String, dynamic> j) => CvEvent(
        id: j['id'] as String,
        groupId: j['groupId'] as String,
        locationId: j['locationId'] as String,
        locationName: j['locationName'] as String?,
        title: (j['title'] ?? '') as String,
        description: (j['description'] ?? '') as String,
        occurredAt: DateTime.parse(j['occurredAt'] as String),
        status: (j['status'] ?? 'pending') as String,
        proposedByUserId: (j['proposedByUserId'] ?? '') as String,
        decisionNote: j['decisionNote'] as String?,
      );
}

class CheckIn {
  final String id;
  final String userId;
  final String? groupId;
  final String? locationId;
  final double latitude;
  final double longitude;
  final DateTime capturedAt;
  final String notes;

  CheckIn({
    required this.id,
    required this.userId,
    required this.groupId,
    required this.locationId,
    required this.latitude,
    required this.longitude,
    required this.capturedAt,
    required this.notes,
  });

  factory CheckIn.fromJson(Map<String, dynamic> j) => CheckIn(
        id: j['id'] as String,
        userId: j['userId'] as String,
        groupId: j['groupId'] as String?,
        locationId: j['locationId'] as String?,
        latitude: (j['latitude'] as num).toDouble(),
        longitude: (j['longitude'] as num).toDouble(),
        capturedAt: DateTime.parse(j['capturedAt'] as String),
        notes: (j['notes'] ?? '') as String,
      );
}
