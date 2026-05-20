import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import '../models/exercise_entry.dart';
import '../models/unit_settings.dart';
import '../providers/app_provider.dart';

/// Lists every previous occurrence of a named exercise, newest first.
/// Reachable from the Add Exercise screen via the "View last time" button.
class ExerciseHistoryScreen extends StatefulWidget {
  const ExerciseHistoryScreen({super.key, required this.exerciseName});
  final String exerciseName;

  @override
  State<ExerciseHistoryScreen> createState() => _ExerciseHistoryScreenState();
}

class _ExerciseHistoryScreenState extends State<ExerciseHistoryScreen> {
  late Future<List<ExerciseEntry>> _future;

  @override
  void initState() {
    super.initState();
    _future = context
        .read<AppProvider>()
        .getExerciseHistoryByName(widget.exerciseName);
  }

  @override
  Widget build(BuildContext context) {
    final units = context.watch<AppProvider>().unitSettings;
    return Scaffold(
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('History', style: TextStyle(fontSize: 16)),
            Text(widget.exerciseName,
                style: Theme.of(context)
                    .textTheme
                    .bodySmall
                    ?.copyWith(color: Colors.white70)),
          ],
        ),
      ),
      body: FutureBuilder<List<ExerciseEntry>>(
        future: _future,
        builder: (context, snap) {
          if (!snap.hasData) {
            return const Center(child: CircularProgressIndicator());
          }
          final entries = snap.data!;
          if (entries.isEmpty) {
            return _empty(context);
          }

          // Compute personal-best across the whole list for highlighting.
          final pr = _bestSet(entries);

          return ListView.builder(
            padding: const EdgeInsets.all(16),
            itemCount: entries.length + 1,
            itemBuilder: (_, i) {
              if (i == 0) {
                return _StatsHeader(entries: entries, units: units);
              }
              final e = entries[i - 1];
              return _HistoryCard(
                entry: e,
                units: units,
                isPrPerformance:
                    pr != null && _entryHasSet(e, pr),
              );
            },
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
          Icon(Icons.history,
              size: 64,
              color: Theme.of(context).colorScheme.outlineVariant),
          const SizedBox(height: 12),
          Text("No previous data for \"${widget.exerciseName}\"",
              style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 4),
          Text("This will be your first time logging it.",
              style: Theme.of(context).textTheme.bodySmall),
        ],
      ),
    );
  }

  /// Returns the heaviest single set across all entries (for PR badging).
  SetEntry? _bestSet(List<ExerciseEntry> entries) {
    SetEntry? best;
    for (final e in entries) {
      for (final s in e.effectiveSets) {
        if (s.weight == null) continue;
        if (best == null || s.weight! > (best.weight ?? 0)) {
          best = s;
        }
      }
    }
    return best;
  }

  bool _entryHasSet(ExerciseEntry e, SetEntry s) {
    return e.effectiveSets.any((x) =>
        x.weight == s.weight && x.reps == s.reps);
  }
}

class _StatsHeader extends StatelessWidget {
  const _StatsHeader({required this.entries, required this.units});
  final List<ExerciseEntry> entries;
  final dynamic units;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final n = entries.length;
    double maxWeight = 0;
    int totalSets = 0;
    int totalReps = 0;
    for (final e in entries) {
      for (final s in e.effectiveSets) {
        totalSets++;
        totalReps += s.reps;
        if (s.weight != null && s.weight! > maxWeight) {
          maxWeight = s.weight!;
        }
      }
    }

    return Card(
      color: cs.primaryContainer.withOpacity(0.4),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Row(
          mainAxisAlignment: MainAxisAlignment.spaceAround,
          children: [
            _Stat(label: 'Sessions', value: '$n'),
            _Stat(label: 'Total Sets', value: '$totalSets'),
            _Stat(label: 'Total Reps', value: '$totalReps'),
            if (maxWeight > 0)
              _Stat(
                label: 'PR',
                value: '${maxWeight.toStringAsFixed(1)} ${units.weightUnit}',
                highlight: true,
              ),
          ],
        ),
      ),
    );
  }
}

class _Stat extends StatelessWidget {
  const _Stat({
    required this.label,
    required this.value,
    this.highlight = false,
  });
  final String label;
  final String value;
  final bool highlight;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final color = highlight ? Colors.amber.shade800 : cs.onSurface;
    return Column(
      children: [
        if (highlight)
          Icon(Icons.emoji_events, size: 16, color: color),
        Text(value,
            style: TextStyle(
                fontSize: 16,
                fontWeight: FontWeight.bold,
                color: color)),
        Text(label,
            style: TextStyle(
                fontSize: 10, color: cs.onSurfaceVariant)),
      ],
    );
  }
}

class _HistoryCard extends StatelessWidget {
  const _HistoryCard({
    required this.entry,
    required this.units,
    this.isPrPerformance = false,
  });
  final ExerciseEntry entry;
  final dynamic units;
  final bool isPrPerformance;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final dateObj = DateTime.tryParse(entry.date);
    final dateStr = dateObj == null
        ? entry.date
        : DateFormat('EEE, MMM d, y').format(dateObj);
    final sets = entry.effectiveSets;
    final isCardio = entry.workoutType == 'cardio';

    return Card(
      margin: const EdgeInsets.only(top: 8),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(dateStr,
                      style: const TextStyle(
                          fontWeight: FontWeight.w700, fontSize: 14)),
                ),
                if (isPrPerformance)
                  Container(
                    padding: const EdgeInsets.symmetric(
                        horizontal: 6, vertical: 2),
                    decoration: BoxDecoration(
                      color: Colors.amber.shade100,
                      borderRadius: BorderRadius.circular(4),
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(Icons.emoji_events,
                            size: 12, color: Colors.amber.shade800),
                        const SizedBox(width: 3),
                        Text('PR',
                            style: TextStyle(
                                fontSize: 10,
                                fontWeight: FontWeight.bold,
                                color: Colors.amber.shade800)),
                      ],
                    ),
                  ),
                if (entry.fromHealthSync) ...[
                  const SizedBox(width: 4),
                  Container(
                    padding: const EdgeInsets.symmetric(
                        horizontal: 6, vertical: 2),
                    decoration: BoxDecoration(
                      color: cs.tertiaryContainer,
                      borderRadius: BorderRadius.circular(4),
                    ),
                    child: Text('⌚ Synced',
                        style: TextStyle(
                            fontSize: 10,
                            color: cs.onTertiaryContainer)),
                  ),
                ],
              ],
            ),
            const SizedBox(height: 8),
            if (isCardio) _cardioInfo(context) else _sets(context, sets),
            if (entry.hasRating) ...[
              const Divider(height: 16),
              _ratings(context),
            ],
            if (entry.avgHeartRate != null) ...[
              const SizedBox(height: 4),
              Row(
                children: [
                  Icon(Icons.favorite, size: 13, color: Colors.red.shade400),
                  const SizedBox(width: 4),
                  Text(
                      'Avg ${entry.avgHeartRate} bpm'
                      '${entry.maxHeartRate != null ? " / Max ${entry.maxHeartRate}" : ""}',
                      style: const TextStyle(fontSize: 12)),
                ],
              ),
            ],
            if (entry.notes != null && entry.notes!.isNotEmpty) ...[
              const SizedBox(height: 4),
              Text(entry.notes!,
                  style: TextStyle(
                      fontSize: 12,
                      fontStyle: FontStyle.italic,
                      color: cs.onSurfaceVariant)),
            ],
          ],
        ),
      ),
    );
  }

  Widget _sets(BuildContext context, List<SetEntry> sets) {
    if (sets.isEmpty) {
      return const Text('No set data',
          style: TextStyle(fontStyle: FontStyle.italic, fontSize: 12));
    }
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: sets
          .map((s) => Padding(
                padding: const EdgeInsets.symmetric(vertical: 1),
                child: Text(
                  'Set ${s.setNumber}: ${s.reps} reps'
                  '${s.weight != null ? " @ ${s.weight} ${units.weightUnit}" : ""}',
                  style: const TextStyle(fontSize: 13),
                ),
              ))
          .toList(),
    );
  }

  Widget _cardioInfo(BuildContext context) {
    final parts = <String>[];
    if (entry.duration != null) {
      parts.add('${entry.duration!.toStringAsFixed(1)} min');
    }
    if (entry.distance != null) {
      parts.add('${entry.distance} ${units.distanceUnit}');
    }
    if (entry.caloriesBurned != null) {
      parts.add('${entry.caloriesBurned} cal');
    }
    return Text(parts.isEmpty ? 'No data' : parts.join(' • '),
        style: const TextStyle(fontSize: 13));
  }

  Widget _ratings(BuildContext context) {
    return Wrap(
      spacing: 12,
      children: [
        if (entry.formRating != null)
          _ratingChip('Form', entry.formRating!, Icons.straighten),
        if (entry.difficultyRating != null)
          _ratingChip(
              'Difficulty', entry.difficultyRating!, Icons.fitness_center),
        if (entry.speedRating != null)
          _ratingChip('Speed', entry.speedRating!, Icons.speed),
      ],
    );
  }

  Widget _ratingChip(String label, int n, IconData icon) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(icon, size: 13, color: Colors.amber.shade700),
        const SizedBox(width: 3),
        Text('$label: ',
            style: const TextStyle(fontSize: 11, color: Colors.grey)),
        Row(
          mainAxisSize: MainAxisSize.min,
          children: List.generate(
              5,
              (i) => Icon(
                    i < n
                        ? Icons.star_rounded
                        : Icons.star_outline_rounded,
                    size: 12,
                    color: i < n
                        ? Colors.amber.shade700
                        : Colors.grey.shade400,
                  )),
        ),
      ],
    );
  }
}
