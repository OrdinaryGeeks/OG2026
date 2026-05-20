/// DTOs for the Steeple (spiritual content). Mirrors the .NET API's
/// camelCase JSON shape exactly.

class SteepleTradition {
  final String slug;
  final String name;
  final String description;
  final String color;
  final String teacherNote;
  final int trackCount;

  const SteepleTradition({
    required this.slug,
    required this.name,
    required this.description,
    required this.color,
    required this.teacherNote,
    required this.trackCount,
  });

  factory SteepleTradition.fromJson(Map<String, dynamic> j) => SteepleTradition(
        slug: j['slug'] as String,
        name: j['name'] as String,
        description: j['description'] as String,
        color: (j['color'] ?? '#5C6BC0') as String,
        teacherNote: (j['teacherNote'] ?? '') as String,
        trackCount: (j['trackCount'] as num).toInt(),
      );
}

class SteepleTrack {
  final String id;
  final String traditionSlug;
  final String slug;
  final String name;
  final String description;
  final String level;
  final int durationDays;
  final String sourceAttribution;
  final bool enrolled;
  final int? currentDay;
  final int? completedLessons;

  const SteepleTrack({
    required this.id,
    required this.traditionSlug,
    required this.slug,
    required this.name,
    required this.description,
    required this.level,
    required this.durationDays,
    required this.sourceAttribution,
    required this.enrolled,
    required this.currentDay,
    required this.completedLessons,
  });

  factory SteepleTrack.fromJson(Map<String, dynamic> j) => SteepleTrack(
        id: j['id'] as String,
        traditionSlug: j['traditionSlug'] as String,
        slug: j['slug'] as String,
        name: j['name'] as String,
        description: j['description'] as String,
        level: j['level'] as String,
        durationDays: (j['durationDays'] as num).toInt(),
        sourceAttribution: (j['sourceAttribution'] ?? '') as String,
        enrolled: (j['enrolled'] as bool?) ?? false,
        currentDay: (j['currentDay'] as num?)?.toInt(),
        completedLessons: (j['completedLessons'] as num?)?.toInt(),
      );
}

class SteepleLessonSummary {
  final String id;
  final int dayNumber;
  final String title;
  final String sourceReference;
  final bool unlocked;
  final bool completed;

  const SteepleLessonSummary({
    required this.id,
    required this.dayNumber,
    required this.title,
    required this.sourceReference,
    required this.unlocked,
    required this.completed,
  });

  factory SteepleLessonSummary.fromJson(Map<String, dynamic> j) =>
      SteepleLessonSummary(
        id: j['id'] as String,
        dayNumber: (j['dayNumber'] as num).toInt(),
        title: j['title'] as String,
        sourceReference: (j['sourceReference'] ?? '') as String,
        unlocked: (j['unlocked'] as bool?) ?? false,
        completed: (j['completed'] as bool?) ?? false,
      );
}

class SteepleTrackDetail {
  final SteepleTrack track;
  final String traditionName;
  final String traditionColor;
  final String teacherNote;
  final List<SteepleLessonSummary> lessons;

  const SteepleTrackDetail({
    required this.track,
    required this.traditionName,
    required this.traditionColor,
    required this.teacherNote,
    required this.lessons,
  });

  factory SteepleTrackDetail.fromJson(Map<String, dynamic> j) =>
      SteepleTrackDetail(
        track: SteepleTrack.fromJson(j['track'] as Map<String, dynamic>),
        traditionName: j['traditionName'] as String,
        traditionColor: j['traditionColor'] as String,
        teacherNote: (j['teacherNote'] ?? '') as String,
        lessons: (j['lessons'] as List<dynamic>)
            .map((e) =>
                SteepleLessonSummary.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class SteepleLesson {
  final String id;
  final String trackId;
  final int dayNumber;
  final String title;
  final String sourceReference;
  final String sourceText;
  final String context;
  final String reflectionPrompt;
  final String? practice;
  final String? reflection;
  final DateTime? completedAt;

  const SteepleLesson({
    required this.id,
    required this.trackId,
    required this.dayNumber,
    required this.title,
    required this.sourceReference,
    required this.sourceText,
    required this.context,
    required this.reflectionPrompt,
    required this.practice,
    required this.reflection,
    required this.completedAt,
  });

  factory SteepleLesson.fromJson(Map<String, dynamic> j) => SteepleLesson(
        id: j['id'] as String,
        trackId: j['trackId'] as String,
        dayNumber: (j['dayNumber'] as num).toInt(),
        title: j['title'] as String,
        sourceReference: (j['sourceReference'] ?? '') as String,
        sourceText: j['sourceText'] as String,
        context: (j['context'] ?? '') as String,
        reflectionPrompt: j['reflectionPrompt'] as String,
        practice: j['practice'] as String?,
        reflection: j['reflection'] as String?,
        completedAt: j['completedAt'] == null
            ? null
            : DateTime.parse(j['completedAt'] as String),
      );
}

class SteepleEnrollment {
  final String id;
  final String trackId;
  final String trackName;
  final String traditionSlug;
  final String traditionName;
  final DateTime startedAt;
  final DateTime? completedAt;
  final int durationDays;
  final int currentDay;
  final int completedLessons;

  const SteepleEnrollment({
    required this.id,
    required this.trackId,
    required this.trackName,
    required this.traditionSlug,
    required this.traditionName,
    required this.startedAt,
    required this.completedAt,
    required this.durationDays,
    required this.currentDay,
    required this.completedLessons,
  });

  factory SteepleEnrollment.fromJson(Map<String, dynamic> j) => SteepleEnrollment(
        id: j['id'] as String,
        trackId: j['trackId'] as String,
        trackName: j['trackName'] as String,
        traditionSlug: j['traditionSlug'] as String,
        traditionName: j['traditionName'] as String,
        startedAt: DateTime.parse(j['startedAt'] as String),
        completedAt: j['completedAt'] == null
            ? null
            : DateTime.parse(j['completedAt'] as String),
        durationDays: (j['durationDays'] as num).toInt(),
        currentDay: (j['currentDay'] as num).toInt(),
        completedLessons: (j['completedLessons'] as num).toInt(),
      );
}
