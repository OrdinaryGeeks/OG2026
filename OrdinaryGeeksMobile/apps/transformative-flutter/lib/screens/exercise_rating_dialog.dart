import 'package:flutter/material.dart';

import '../models/exercise_entry.dart';

/// Result returned when the user saves a rating.
class ExerciseRating {
  final int? form;
  final int? difficulty;
  final int? speed;
  final String? notes;

  const ExerciseRating({this.form, this.difficulty, this.speed, this.notes});

  bool get hasAny => form != null || difficulty != null || speed != null;
}

/// Lightweight 1-5 rating sheet shown after the user finishes an exercise.
/// Lets the lifter score themselves on form, difficulty, and speed.
class ExerciseRatingDialog extends StatefulWidget {
  const ExerciseRatingDialog({
    super.key,
    required this.exerciseName,
    this.existing,
    this.existingNotes,
  });

  final String exerciseName;
  final ExerciseEntry? existing;
  final String? existingNotes;

  static Future<ExerciseRating?> show(
    BuildContext context, {
    required String exerciseName,
    ExerciseEntry? existing,
    String? existingNotes,
  }) {
    return showDialog<ExerciseRating>(
      context: context,
      barrierDismissible: false,
      builder: (_) => ExerciseRatingDialog(
        exerciseName: exerciseName,
        existing: existing,
        existingNotes: existingNotes,
      ),
    );
  }

  @override
  State<ExerciseRatingDialog> createState() => _ExerciseRatingDialogState();
}

class _ExerciseRatingDialogState extends State<ExerciseRatingDialog> {
  late int? _form = widget.existing?.formRating;
  late int? _difficulty = widget.existing?.difficultyRating;
  late int? _speed = widget.existing?.speedRating;
  late final TextEditingController _notes =
      TextEditingController(text: widget.existingNotes ?? widget.existing?.notes ?? '');

  @override
  void dispose() {
    _notes.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          const Text('Rate Your Set'),
          Text(widget.exerciseName,
              style: Theme.of(context).textTheme.bodySmall),
        ],
      ),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            _RatingRow(
              label: 'Form',
              icon: Icons.straighten,
              value: _form,
              onChanged: (v) => setState(() => _form = v),
              hint: 'How clean was your technique?',
            ),
            const SizedBox(height: 12),
            _RatingRow(
              label: 'Difficulty',
              icon: Icons.fitness_center,
              value: _difficulty,
              onChanged: (v) => setState(() => _difficulty = v),
              hint: 'How hard did this feel?',
            ),
            const SizedBox(height: 12),
            _RatingRow(
              label: 'Speed',
              icon: Icons.speed,
              value: _speed,
              onChanged: (v) => setState(() => _speed = v),
              hint: 'Bar speed / tempo',
            ),
            const SizedBox(height: 16),
            TextField(
              controller: _notes,
              maxLines: 2,
              decoration: const InputDecoration(
                labelText: 'Notes (optional)',
                hintText: 'e.g. felt strong, dropped on rep 8',
                border: OutlineInputBorder(),
                isDense: true,
              ),
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context, null),
          child: const Text('Skip'),
        ),
        FilledButton(
          onPressed: () {
            Navigator.pop(
              context,
              ExerciseRating(
                form: _form,
                difficulty: _difficulty,
                speed: _speed,
                notes: _notes.text.trim().isEmpty ? null : _notes.text.trim(),
              ),
            );
          },
          child: const Text('Save Rating'),
        ),
      ],
    );
  }
}

class _RatingRow extends StatelessWidget {
  const _RatingRow({
    required this.label,
    required this.icon,
    required this.value,
    required this.onChanged,
    required this.hint,
  });
  final String label;
  final IconData icon;
  final int? value;
  final ValueChanged<int?> onChanged;
  final String hint;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Icon(icon, size: 16, color: cs.primary),
            const SizedBox(width: 6),
            Text(label,
                style: const TextStyle(fontWeight: FontWeight.bold)),
            const Spacer(),
            if (value != null)
              TextButton(
                style: TextButton.styleFrom(
                  visualDensity: VisualDensity.compact,
                  padding: const EdgeInsets.symmetric(horizontal: 8),
                ),
                onPressed: () => onChanged(null),
                child: const Text('Clear', style: TextStyle(fontSize: 11)),
              ),
          ],
        ),
        Text(hint,
            style: TextStyle(fontSize: 11, color: cs.onSurfaceVariant)),
        const SizedBox(height: 4),
        Row(
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
          children: List.generate(5, (i) {
            final n = i + 1;
            final filled = (value ?? 0) >= n;
            return IconButton(
              onPressed: () => onChanged(n),
              padding: EdgeInsets.zero,
              constraints: const BoxConstraints(),
              icon: Icon(
                filled ? Icons.star_rounded : Icons.star_outline_rounded,
                size: 32,
                color: filled ? Colors.amber.shade700 : cs.outline,
              ),
            );
          }),
        ),
      ],
    );
  }
}
