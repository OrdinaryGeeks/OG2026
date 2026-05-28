import 'progress_photo.dart';

/// Wire format mirrors `OrdinaryGeeks.TLife.Dtos.DiaryEntryResponse`.
class DiaryEntry {
  final int diaryEntryId;
  final String userId;
  final String? authorDisplayName;
  final DateTime entryDate;
  final String? title;
  final String? body;
  final double? bodyweightLbs;
  final double? bodyFatPct;
  final int? caloriesIn;
  final int? caloriesOut;
  final int? workoutsCompleted;
  final List<ProgressPhoto> photos;
  final String? sharedToGroupId;
  final DateTime createdAt;
  final DateTime updatedAt;

  const DiaryEntry({
    required this.diaryEntryId,
    required this.userId,
    required this.authorDisplayName,
    required this.entryDate,
    required this.title,
    required this.body,
    required this.bodyweightLbs,
    required this.bodyFatPct,
    required this.caloriesIn,
    required this.caloriesOut,
    required this.workoutsCompleted,
    required this.photos,
    required this.sharedToGroupId,
    required this.createdAt,
    required this.updatedAt,
  });

  factory DiaryEntry.fromJson(Map<String, dynamic> j) {
    final rawPhotos = (j['photos'] as List<dynamic>? ?? const []);
    return DiaryEntry(
      diaryEntryId: (j['diaryEntryId'] as num).toInt(),
      userId: j['userId'] as String,
      authorDisplayName: j['authorDisplayName'] as String?,
      entryDate: DateTime.parse(j['entryDate'] as String),
      title: j['title'] as String?,
      body: j['body'] as String?,
      bodyweightLbs: (j['bodyweightLbs'] as num?)?.toDouble(),
      bodyFatPct: (j['bodyFatPct'] as num?)?.toDouble(),
      caloriesIn: (j['caloriesIn'] as num?)?.toInt(),
      caloriesOut: (j['caloriesOut'] as num?)?.toInt(),
      workoutsCompleted: (j['workoutsCompleted'] as num?)?.toInt(),
      photos: rawPhotos
          .map((p) => ProgressPhoto.fromJson(p as Map<String, dynamic>))
          .toList(),
      sharedToGroupId: j['sharedToGroupId'] as String?,
      createdAt: DateTime.parse(j['createdAt'] as String),
      updatedAt: DateTime.parse(j['updatedAt'] as String),
    );
  }
}
