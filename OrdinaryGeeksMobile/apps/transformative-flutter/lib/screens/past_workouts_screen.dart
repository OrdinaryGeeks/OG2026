import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import '../models/exercise_entry.dart';
import '../models/workout_session.dart';
import '../providers/app_provider.dart';
import 'workout_session_screen.dart';

/// Browse every saved workout session, newest first. Each card shows a
/// preview of the session's exercises so you can scan history quickly.
class PastWorkoutsScreen extends StatefulWidget {
  const PastWorkoutsScreen({super.key});

  @override
  State<PastWorkoutsScreen> createState() => _PastWorkoutsScreenState();
}

class _PastWorkoutsScreenState extends State<PastWorkoutsScreen> {
  late Future<List<WorkoutSession>> _future;
  String _query = '';

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  void _refresh() {
    _future = context.read<AppProvider>().getAllSessions();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Past Workouts'),
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(56),
          child: Padding(
            padding: const EdgeInsets.fromLTRB(12, 0, 12, 8),
            child: TextField(
              decoration: InputDecoration(
                hintText: 'Search by name…',
                prefixIcon: const Icon(Icons.search, size: 20),
                isDense: true,
                fillColor: Theme.of(context).colorScheme.surface,
                filled: true,
                border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(8),
                    borderSide: BorderSide.none),
              ),
              onChanged: (v) => setState(() => _query = v.trim().toLowerCase()),
            ),
          ),
        ),
      ),
      body: FutureBuilder<List<WorkoutSession>>(
        future: _future,
        builder: (context, snap) {
          if (!snap.hasData) {
            return const Center(child: CircularProgressIndicator());
          }
          final all = snap.data!;
          if (all.isEmpty) {
            return _empty(context);
          }
          final filtered = _query.isEmpty
              ? all
              : all
                  .where((s) => s.name.toLowerCase().contains(_query))
                  .toList();
          if (filtered.isEmpty) {
            return Center(
              child: Text("No workouts match \"$_query\""),
            );
          }
          return ListView.builder(
            padding: const EdgeInsets.all(12),
            itemCount: filtered.length,
            itemBuilder: (_, i) =>
                _SessionTile(session: filtered[i], onChanged: () {
                  setState(_refresh);
                }),
          );
        },
      ),
    );
  }

  Widget _empty(BuildContext context) {
    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(Icons.fitness_center,
              size: 64,
              color: Theme.of(context).colorScheme.outlineVariant),
          const SizedBox(height: 12),
          Text('No workouts saved yet',
              style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 4),
          Text('Start a workout from the home screen to see it here.',
              style: Theme.of(context).textTheme.bodySmall,
              textAlign: TextAlign.center),
        ],
      ),
    );
  }
}

class _SessionTile extends StatefulWidget {
  const _SessionTile({required this.session, required this.onChanged});
  final WorkoutSession session;
  final VoidCallback onChanged;

  @override
  State<_SessionTile> createState() => _SessionTileState();
}

class _SessionTileState extends State<_SessionTile> {
  late Future<List<ExerciseEntry>> _future;

  @override
  void initState() {
    super.initState();
    _future = context
        .read<AppProvider>()
        .getExercisesForSession(widget.session.id);
  }

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final dateObj = DateTime.tryParse(widget.session.date);
    final dateStr = dateObj == null
        ? widget.session.date
        : DateFormat('EEE, MMM d, y').format(dateObj);

    return FutureBuilder<List<ExerciseEntry>>(
      future: _future,
      builder: (context, snap) {
        final exercises = snap.data ?? const <ExerciseEntry>[];
        // Filter out internal photo-only meta entries.
        final realExercises =
            exercises.where((e) => e.name != '__session_photo__').toList();
        final hasCardio =
            realExercises.any((e) => e.workoutType == 'cardio');
        final hasLift = realExercises
            .any((e) => e.workoutType == 'weightlifting');
        final totalBurned = realExercises
            .where((e) => e.caloriesBurned != null)
            .fold<int>(0, (s, e) => s + e.caloriesBurned!);

        return Card(
          margin: const EdgeInsets.only(bottom: 8),
          child: InkWell(
            borderRadius: BorderRadius.circular(12),
            onTap: () async {
              await Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) =>
                      WorkoutSessionScreen(session: widget.session),
                ),
              );
              widget.onChanged();
            },
            child: Padding(
              padding: const EdgeInsets.all(14),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      CircleAvatar(
                        radius: 18,
                        backgroundColor:
                            hasCardio && !hasLift
                                ? cs.secondaryContainer
                                : cs.primaryContainer,
                        child: Icon(
                          hasCardio && !hasLift
                              ? Icons.directions_run
                              : Icons.fitness_center,
                          size: 18,
                          color: hasCardio && !hasLift
                              ? cs.onSecondaryContainer
                              : cs.onPrimaryContainer,
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(widget.session.name,
                                style: const TextStyle(
                                    fontWeight: FontWeight.bold,
                                    fontSize: 15)),
                            Text(dateStr,
                                style: TextStyle(
                                    fontSize: 12,
                                    color: cs.onSurfaceVariant)),
                          ],
                        ),
                      ),
                      const Icon(Icons.chevron_right),
                    ],
                  ),
                  if (realExercises.isNotEmpty) ...[
                    const SizedBox(height: 8),
                    Wrap(
                      spacing: 6,
                      runSpacing: 4,
                      children: [
                        _chip('${realExercises.length} exercise'
                            '${realExercises.length == 1 ? "" : "s"}'),
                        if (totalBurned > 0)
                          _chip('$totalBurned kcal',
                              icon: Icons.local_fire_department),
                        if (hasLift) _chip('Lifting', icon: Icons.fitness_center),
                        if (hasCardio)
                          _chip('Cardio', icon: Icons.directions_run),
                      ],
                    ),
                    const SizedBox(height: 6),
                    Text(
                      realExercises.take(4).map((e) => e.name).join(' • ') +
                          (realExercises.length > 4 ? '…' : ''),
                      style: TextStyle(
                          fontSize: 12,
                          color: cs.onSurfaceVariant),
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ] else if (snap.connectionState == ConnectionState.done) ...[
                    const SizedBox(height: 6),
                    Text('No exercises in this workout',
                        style: TextStyle(
                            fontSize: 12,
                            color: cs.onSurfaceVariant,
                            fontStyle: FontStyle.italic)),
                  ],
                ],
              ),
            ),
          ),
        );
      },
    );
  }

  Widget _chip(String label, {IconData? icon}) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
      decoration: BoxDecoration(
        color: Theme.of(context).colorScheme.surfaceContainerHighest,
        borderRadius: BorderRadius.circular(20),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (icon != null) ...[
            Icon(icon, size: 11),
            const SizedBox(width: 3),
          ],
          Text(label, style: const TextStyle(fontSize: 11)),
        ],
      ),
    );
  }
}
