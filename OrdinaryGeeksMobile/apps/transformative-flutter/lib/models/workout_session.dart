class WorkoutSession {
  final String id;
  final String date;
  final String name;

  const WorkoutSession({
    required this.id,
    required this.date,
    required this.name,
  });

  Map<String, dynamic> toMap() => {
        'id': id,
        'date': date,
        'name': name,
      };

  factory WorkoutSession.fromMap(Map<String, dynamic> map) => WorkoutSession(
        id: map['id'] as String,
        date: map['date'] as String,
        name: map['name'] as String,
      );

  WorkoutSession copyWith({String? id, String? date, String? name}) =>
      WorkoutSession(
        id: id ?? this.id,
        date: date ?? this.date,
        name: name ?? this.name,
      );
}
