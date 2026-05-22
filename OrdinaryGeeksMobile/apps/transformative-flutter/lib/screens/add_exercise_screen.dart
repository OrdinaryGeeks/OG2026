import 'dart:async';

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';
import '../models/exercise_entry.dart';
import '../providers/app_provider.dart';
import '../services/api_service.dart';
import 'exercise_history_screen.dart';
import 'outdoor_run_screen.dart';

const _bodyParts = [
  'Chest', 'Back', 'Shoulders', 'Biceps', 'Triceps', 'Forearms',
  'Core / Abs', 'Quads', 'Hamstrings', 'Glutes', 'Calves', 'Full Body',
];

class AddExerciseScreen extends StatefulWidget {
  const AddExerciseScreen({
    super.key,
    this.existing,
    this.sessionId,
    this.liveWorkoutSessionId,
  });
  final ExerciseEntry? existing;
  final String? sessionId;

  /// When non-null, the workout has live watch tracking active. Typing an
  /// exercise name opens a per-exercise calorie segment server-side so Save
  /// can auto-fill the [caloriesBurned] field from the watch's stream.
  final String? liveWorkoutSessionId;

  @override
  State<AddExerciseScreen> createState() => _AddExerciseScreenState();
}

class _AddExerciseScreenState extends State<AddExerciseScreen> {
  final _formKey = GlobalKey<FormState>();

  late String _type;
  late TextEditingController _name;
  late TextEditingController _duration;
  late TextEditingController _distance;
  late TextEditingController _caloriesBurned;
  late TextEditingController _notes;
  late List<String> _selectedParts;
  late String _weightUnit;
  late String _distanceUnit;

  // Per-set list for weightlifting
  late List<_SetRow> _setRows;

  // Cached lookup of the user's most recent occurrence of this exercise.
  // Used to power the "View last time" button + body-part autofill.
  ExerciseEntry? _lastEntry;
  bool _bodyPartsEdited = false; // user has manually toggled chips
  Timer? _nameDebounce;

  // Live (watch) segment for this exercise — opened lazily once the name is
  // non-empty so the per-exercise calorie window starts from "user is about
  // to do this exercise" rather than "user opened the form". Stays null when
  // there's no live workout in progress.
  String? _liveSegmentId;
  bool _segmentClosing = false;

  @override
  void initState() {
    super.initState();
    final e = widget.existing;
    _type = e?.workoutType ?? 'weightlifting';
    _name = TextEditingController(text: e?.name ?? '');
    _duration = TextEditingController(text: e?.duration?.toString() ?? '');
    _distance = TextEditingController(text: e?.distance?.toString() ?? '');
    _caloriesBurned =
        TextEditingController(text: e?.caloriesBurned?.toString() ?? '');
    _notes = TextEditingController(text: e?.notes ?? '');
    _selectedParts = List<String>.from(e?.bodyParts ?? []);
    _bodyPartsEdited = (e?.bodyParts.isNotEmpty ?? false);
    _weightUnit = 'lbs';
    _distanceUnit = 'mi';

    // Build initial set rows from existing data
    final existingSets = e?.effectiveSets ?? [];
    if (existingSets.isNotEmpty) {
      _setRows = existingSets
          .map((s) => _SetRow(reps: s.reps, weight: s.weight))
          .toList();
    } else {
      _setRows = [_SetRow()];
    }

    _name.addListener(_onNameChanged);

    // For an existing entry, do an initial "last time" lookup right away
    // (excluding this very entry).
    if (e != null && e.name.trim().isNotEmpty) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        _lookupNameAsync(e.name, excludeId: e.id);
      });
    }
  }

  void _onNameChanged() {
    _nameDebounce?.cancel();
    _nameDebounce = Timer(const Duration(milliseconds: 350), () {
      final n = _name.text.trim();
      if (n.isEmpty) {
        if (mounted) setState(() => _lastEntry = null);
        return;
      }
      _lookupNameAsync(n, excludeId: widget.existing?.id);
      _ensureLiveSegment(n);
    });
  }

  /// Opens a per-exercise live segment the first time a non-empty name is
  /// entered (and only when a live workout is active and we're creating a new
  /// entry, not editing an existing one). Subsequent name edits don't reopen
  /// the segment — calorie attribution stays tied to the first name used.
  Future<void> _ensureLiveSegment(String name) async {
    if (_liveSegmentId != null) return;
    if (widget.existing != null) return;
    final sid = widget.liveWorkoutSessionId;
    if (sid == null || sid.isEmpty) return;

    final res = await ApiService.instance.startExerciseSegment(
      sessionId: sid,
      exerciseName: name,
    );
    if (!mounted || !res.success || res.data == null) return;
    setState(() => _liveSegmentId = res.data!.id);
  }

  Future<void> _lookupNameAsync(String name, {String? excludeId}) async {
    final provider = context.read<AppProvider>();
    final last =
        await provider.getLastExerciseByName(name, excludeId: excludeId);
    final remembered = await provider.getRememberedBodyParts(name);
    if (!mounted) return;
    setState(() {
      _lastEntry = last;
      // Autofill body parts from memory only if user hasn't manually picked.
      if (!_bodyPartsEdited && remembered != null && remembered.isNotEmpty) {
        _selectedParts = List<String>.from(remembered);
      }
    });
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    final units = context.read<AppProvider>().unitSettings;
    _weightUnit = units.weightUnit;
    _distanceUnit = units.distanceUnit;
  }

  @override
  void dispose() {
    _nameDebounce?.cancel();
    _name.removeListener(_onNameChanged);
    for (final c in [_name, _duration, _distance, _caloriesBurned, _notes]) {
      c.dispose();
    }
    for (final row in _setRows) {
      row.dispose();
    }
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final isEditing = widget.existing != null;
    final provider = context.watch<AppProvider>();
    final units = provider.unitSettings;

    return Scaffold(
      appBar: AppBar(title: Text(isEditing ? 'Edit Exercise' : 'Add Exercise')),
      body: Form(
        key: _formKey,
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            // ── Type toggle ──────────────────────────────────────────────────
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Type', style: Theme.of(context).textTheme.titleMedium),
                    const SizedBox(height: 12),
                    SegmentedButton<String>(
                      segments: const [
                        ButtonSegment(
                          value: 'weightlifting',
                          icon: Icon(Icons.fitness_center),
                          label: Text('Weightlifting'),
                        ),
                        ButtonSegment(
                          value: 'cardio',
                          icon: Icon(Icons.directions_run),
                          label: Text('Cardio'),
                        ),
                      ],
                      selected: {_type},
                      onSelectionChanged: (s) =>
                          setState(() => _type = s.first),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),

            // ── Name ─────────────────────────────────────────────────────────
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Exercise Name',
                        style: Theme.of(context).textTheme.titleMedium),
                    const SizedBox(height: 12),
                    Autocomplete<String>(
                      initialValue: TextEditingValue(text: _name.text),
                      optionsBuilder: (textEditingValue) {
                        if (textEditingValue.text.isEmpty) return [];
                        final q = textEditingValue.text.toLowerCase();
                        return provider.exerciseNameSuggestions
                            .where((s) => s.toLowerCase().contains(q))
                            .take(6);
                      },
                      onSelected: (val) {
                        _name.text = val;
                        // Manual selection -> trust autofill
                        _bodyPartsEdited = false;
                        _onNameChanged();
                      },
                      fieldViewBuilder:
                          (context, controller, focusNode, onSubmitted) {
                        controller.text = _name.text;
                        controller.addListener(() => _name.text = controller.text);
                        return TextFormField(
                          controller: controller,
                          focusNode: focusNode,
                          decoration: InputDecoration(
                            labelText: 'Exercise Name',
                            hintText: _type == 'cardio'
                                ? 'e.g., Running, Cycling'
                                : 'e.g., Bench Press, Squat',
                            border: const OutlineInputBorder(),
                          ),
                          validator: (v) =>
                              v == null || v.trim().isEmpty ? 'Required' : null,
                        );
                      },
                    ),
                    if (_lastEntry != null) ...[
                      const SizedBox(height: 12),
                      _LastTimePreview(
                        last: _lastEntry!,
                        weightUnit: _weightUnit,
                        distanceUnit: _distanceUnit,
                        onViewAll: () => Navigator.push(
                          context,
                          MaterialPageRoute(
                            builder: (_) => ExerciseHistoryScreen(
                                exerciseName: _name.text.trim()),
                          ),
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),

            // ── Type-specific fields ─────────────────────────────────────────
            if (_type == 'weightlifting') ...[
              _BodyPartsCard(
                selected: _selectedParts,
                onChanged: (parts) => setState(() {
                  _selectedParts = parts;
                  _bodyPartsEdited = true;
                }),
              ),
              const SizedBox(height: 12),
              _PerSetCard(
                rows: _setRows,
                weightUnit: _weightUnit,
                allWeightUnits: units.allWeightUnits,
                onWeightUnitChanged: (u) => setState(() => _weightUnit = u),
                onRowsChanged: () => setState(() {}),
                onSetDone: (setNumber) =>
                    _showPerSetRestTimer(context, setNumber),
              ),
              const SizedBox(height: 12),
              _CaloriesCard(controller: _caloriesBurned),
            ] else ...[
              // Cardio options: manual entry OR start outdoor run
              _CardioOptionsCard(
                duration: _duration,
                distance: _distance,
                caloriesBurned: _caloriesBurned,
                distanceUnit: _distanceUnit,
                allDistanceUnits: units.allDistanceUnits,
                onDistanceUnitChanged: (u) =>
                    setState(() => _distanceUnit = u),
                sessionId: widget.existing?.sessionId ?? widget.sessionId ?? '',
                exerciseName: _name.text,
                onOutdoorRunComplete: (entry) {
                  Navigator.pop(context);
                },
              ),
            ],
            const SizedBox(height: 12),

            // ── Notes ────────────────────────────────────────────────────────
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: TextFormField(
                  controller: _notes,
                  decoration: const InputDecoration(
                    labelText: 'Notes (optional)',
                    border: OutlineInputBorder(),
                  ),
                  maxLines: 3,
                ),
              ),
            ),
            const SizedBox(height: 24),

            FilledButton(
              onPressed: _save,
              child: Text(isEditing ? 'Update Exercise' : 'Save Exercise'),
            ),
            const SizedBox(height: 16),
          ],
        ),
      ),
    );
  }

  /// Default rest between sets, persisted in-memory for this session.
  Duration _setRestTarget = const Duration(seconds: 90);

  /// Shows a modal countdown bottom sheet that doubles as a "set complete"
  /// confirmation. Pulls the user back to entering the next set's reps when
  /// the timer ends.
  Future<void> _showPerSetRestTimer(
      BuildContext context, int setNumber) async {
    Duration remaining = _setRestTarget;
    Timer? ticker;
    final cs = Theme.of(context).colorScheme;

    await showModalBottomSheet(
      context: context,
      isDismissible: true,
      builder: (sheetCtx) {
        return StatefulBuilder(
          builder: (sheetCtx, setSt) {
            ticker ??= Timer.periodic(const Duration(seconds: 1), (t) {
              if (remaining.inSeconds <= 1) {
                t.cancel();
                if (Navigator.of(sheetCtx).canPop()) {
                  Navigator.of(sheetCtx).pop();
                }
              } else {
                setSt(() => remaining -= const Duration(seconds: 1));
              }
            });
            final pct = _setRestTarget.inSeconds == 0
                ? 0.0
                : remaining.inSeconds / _setRestTarget.inSeconds;
            final mins =
                remaining.inMinutes.toString().padLeft(2, '0');
            final secs = remaining.inSeconds
                .remainder(60)
                .toString()
                .padLeft(2, '0');

            return Padding(
              padding: const EdgeInsets.fromLTRB(20, 16, 20, 24),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text('Set $setNumber complete — Rest',
                      style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 16),
                  SizedBox(
                    width: 140,
                    height: 140,
                    child: Stack(
                      alignment: Alignment.center,
                      children: [
                        SizedBox(
                          width: 140,
                          height: 140,
                          child: CircularProgressIndicator(
                            value: pct,
                            strokeWidth: 10,
                            backgroundColor: cs.surfaceContainerHigh,
                            valueColor: AlwaysStoppedAnimation(
                                pct < 0.25 ? cs.error : cs.primary),
                          ),
                        ),
                        Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            Text('$mins:$secs',
                                style: Theme.of(context)
                                    .textTheme
                                    .displaySmall
                                    ?.copyWith(
                                        fontWeight:
                                            FontWeight.bold)),
                            const Text('rest',
                                style: TextStyle(fontSize: 12)),
                          ],
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(height: 16),
                  Row(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      ...[30, 60, 90, 120].map((s) => Padding(
                            padding:
                                const EdgeInsets.symmetric(horizontal: 4),
                            child: ChoiceChip(
                              label: Text(
                                  s >= 60 ? '${s ~/ 60}m' : '${s}s'),
                              selected: _setRestTarget.inSeconds == s,
                              onSelected: (_) {
                                setSt(() {
                                  _setRestTarget = Duration(seconds: s);
                                  remaining = _setRestTarget;
                                });
                              },
                            ),
                          )),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: OutlinedButton(
                          onPressed: () {
                            ticker?.cancel();
                            Navigator.of(sheetCtx).pop();
                          },
                          child: const Text('Skip'),
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: FilledButton(
                          onPressed: () {
                            ticker?.cancel();
                            Navigator.of(sheetCtx).pop();
                          },
                          child: const Text('Done resting'),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            );
          },
        );
      },
    );
    ticker?.cancel();
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;
    final provider = context.read<AppProvider>();
    final sid = widget.existing?.sessionId ?? widget.sessionId ?? '';

    // Build set data from rows
    final setData = _type == 'weightlifting'
        ? _setRows
            .asMap()
            .entries
            .map((e) => SetEntry(
                  setNumber: e.key + 1,
                  reps: int.tryParse(e.value.repsCtrl.text) ?? 0,
                  weight: double.tryParse(e.value.weightCtrl.text),
                ))
            .where((s) => s.reps > 0)
            .toList()
        : <SetEntry>[];

    // If the watch is tracking this exercise as a live segment, close it and
    // use the server-computed calories / HR (delta of cumulative session
    // values between segment start and end) instead of any manual entry.
    int? caloriesFromWatch;
    int? avgHrFromWatch;
    int? maxHrFromWatch;
    final segId = _liveSegmentId;
    final liveSid = widget.liveWorkoutSessionId;
    if (segId != null && liveSid != null) {
      setState(() => _segmentClosing = true);
      try {
        final res = await ApiService.instance.endExerciseSegment(
          sessionId: liveSid,
          segmentId: segId,
        );
        if (res.success && res.data != null) {
          caloriesFromWatch = res.data!.caloriesBurned;
          avgHrFromWatch = res.data!.avgHeartRate;
          maxHrFromWatch = res.data!.maxHeartRate;
        }
      } finally {
        if (mounted) setState(() => _segmentClosing = false);
      }
    }

    final manualCal = _caloriesBurned.text.isNotEmpty
        ? int.tryParse(_caloriesBurned.text)
        : null;

    final entry = ExerciseEntry(
      id: widget.existing?.id ?? const Uuid().v4(),
      sessionId: sid,
      date: AppProvider.fmtDate(provider.selectedDate),
      workoutType: _type,
      name: _name.text.trim(),
      bodyParts: _selectedParts,
      sets: _type == 'weightlifting' ? setData.length : null,
      reps: null,
      weight: null,
      setData: setData,
      duration: _duration.text.isNotEmpty
          ? double.tryParse(_duration.text)
          : null,
      distance: _distance.text.isNotEmpty
          ? double.tryParse(_distance.text)
          : null,
      caloriesBurned: caloriesFromWatch ?? manualCal,
      avgHeartRate: avgHrFromWatch,
      maxHeartRate: maxHrFromWatch,
      fromHealthSync: caloriesFromWatch != null,
      notes: _notes.text.trim().isEmpty ? null : _notes.text.trim(),
    );

    if (widget.existing != null) {
      await provider.updateExercise(entry);
    } else {
      await provider.addExercise(entry);
    }
    if (mounted) Navigator.pop(context);
  }
}

// ── Per-set row model ─────────────────────────────────────────────────────────

class _SetRow {
  final TextEditingController repsCtrl;
  final TextEditingController weightCtrl;
  bool done; // user marked this set complete during the workout

  _SetRow({int? reps, double? weight, this.done = false})
      : repsCtrl = TextEditingController(text: reps?.toString() ?? ''),
        weightCtrl = TextEditingController(
            text: weight == null ? '' : weight.toString());

  void dispose() {
    repsCtrl.dispose();
    weightCtrl.dispose();
  }
}

// ── Per-set card ─────────────────────────────────────────────────────────────

class _PerSetCard extends StatelessWidget {
  const _PerSetCard({
    required this.rows,
    required this.weightUnit,
    required this.allWeightUnits,
    required this.onWeightUnitChanged,
    required this.onRowsChanged,
    this.onSetDone,
  });
  final List<_SetRow> rows;
  final String weightUnit;
  final List<String> allWeightUnits;
  final ValueChanged<String> onWeightUnitChanged;
  final VoidCallback onRowsChanged;
  /// Called when the user taps the small ✓ button on a row, signalling
  /// that they finished that set. The set index (1-based) is passed.
  final ValueChanged<int>? onSetDone;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Text('Sets', style: Theme.of(context).textTheme.titleMedium),
                const Spacer(),
                DropdownButton<String>(
                  value: weightUnit,
                  isDense: true,
                  items: allWeightUnits
                      .map((u) => DropdownMenuItem(value: u, child: Text(u)))
                      .toList(),
                  onChanged: (v) => onWeightUnitChanged(v ?? weightUnit),
                ),
              ],
            ),
            const SizedBox(height: 8),
            // Header row
            Row(
              children: [
                const SizedBox(width: 40),
                Expanded(
                  child: Text('Reps',
                      style: TextStyle(
                          fontSize: 12,
                          fontWeight: FontWeight.w600,
                          color: cs.onSurfaceVariant)),
                ),
                const SizedBox(width: 8),
                Expanded(
                  child: Text('Weight ($weightUnit)',
                      style: TextStyle(
                          fontSize: 12,
                          fontWeight: FontWeight.w600,
                          color: cs.onSurfaceVariant)),
                ),
                const SizedBox(width: 36),
              ],
            ),
            const SizedBox(height: 4),
            // Set rows
            ...rows.asMap().entries.map((entry) {
              final i = entry.key;
              final row = entry.value;
              return Padding(
                padding: const EdgeInsets.only(bottom: 8),
                child: Row(
                  children: [
                    SizedBox(
                      width: 40,
                      child: Text('${i + 1}',
                          style: TextStyle(
                              fontWeight: FontWeight.bold,
                              color: cs.primary)),
                    ),
                    Expanded(
                      child: TextFormField(
                        controller: row.repsCtrl,
                        decoration: const InputDecoration(
                          isDense: true,
                          border: OutlineInputBorder(),
                          hintText: '0',
                        ),
                        keyboardType: TextInputType.number,
                        validator: (v) =>
                            (int.tryParse(v ?? '') ?? 0) < 0
                                ? 'Invalid'
                                : null,
                      ),
                    ),
                    const SizedBox(width: 8),
                    Expanded(
                      child: TextFormField(
                        controller: row.weightCtrl,
                        decoration: const InputDecoration(
                          isDense: true,
                          border: OutlineInputBorder(),
                          hintText: 'optional',
                        ),
                        keyboardType: const TextInputType.numberWithOptions(
                            decimal: true),
                      ),
                    ),
                    SizedBox(
                      width: 36,
                      child: row.done
                          ? Icon(Icons.check_circle,
                              color: cs.primary, size: 22)
                          : (onSetDone != null
                              ? IconButton(
                                  icon: Icon(Icons.check_circle_outline,
                                      size: 22, color: cs.primary),
                                  padding: EdgeInsets.zero,
                                  tooltip: 'Mark set complete\n(starts rest timer)',
                                  onPressed: () {
                                    final reps =
                                        int.tryParse(row.repsCtrl.text) ?? 0;
                                    if (reps <= 0) return;
                                    row.done = true;
                                    onRowsChanged();
                                    onSetDone!(i + 1);
                                  },
                                )
                              : const SizedBox.shrink()),
                    ),
                    SizedBox(
                      width: 36,
                      child: rows.length > 1
                          ? IconButton(
                              icon: Icon(Icons.remove_circle_outline,
                                  size: 18, color: cs.error),
                              padding: EdgeInsets.zero,
                              onPressed: () {
                                rows.removeAt(i);
                                onRowsChanged();
                              },
                            )
                          : const SizedBox.shrink(),
                    ),
                  ],
                ),
              );
            }),
            const SizedBox(height: 4),
            OutlinedButton.icon(
              onPressed: () {
                // Copy weight from last set as convenience
                final lastWeight = rows.isNotEmpty
                    ? rows.last.weightCtrl.text
                    : '';
                rows.add(_SetRow(
                  weight: double.tryParse(lastWeight),
                ));
                onRowsChanged();
              },
              icon: const Icon(Icons.add, size: 16),
              label: const Text('Add Set'),
              style: OutlinedButton.styleFrom(
                  visualDensity: VisualDensity.compact),
            ),
          ],
        ),
      ),
    );
  }
}

// ── Body parts card ───────────────────────────────────────────────────────────

class _BodyPartsCard extends StatelessWidget {
  const _BodyPartsCard({required this.selected, required this.onChanged});
  final List<String> selected;
  final ValueChanged<List<String>> onChanged;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Body Parts Targeted',
                style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 12),
            Wrap(
              spacing: 8,
              runSpacing: 4,
              children: _bodyParts.map((part) {
                final isSelected = selected.contains(part);
                return FilterChip(
                  label: Text(part),
                  selected: isSelected,
                  onSelected: (val) {
                    final updated = List<String>.from(selected);
                    val ? updated.add(part) : updated.remove(part);
                    onChanged(updated);
                  },
                );
              }).toList(),
            ),
          ],
        ),
      ),
    );
  }
}

// ── Calories card ─────────────────────────────────────────────────────────────

class _CaloriesCard extends StatelessWidget {
  const _CaloriesCard({required this.controller});
  final TextEditingController controller;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: TextFormField(
          controller: controller,
          decoration: const InputDecoration(
            labelText: 'Calories Burned (optional)',
            border: OutlineInputBorder(),
            prefixIcon: Icon(Icons.local_fire_department),
          ),
          keyboardType: TextInputType.number,
        ),
      ),
    );
  }
}

// ── Cardio options card ───────────────────────────────────────────────────────

class _CardioOptionsCard extends StatefulWidget {
  const _CardioOptionsCard({
    required this.duration,
    required this.distance,
    required this.caloriesBurned,
    required this.distanceUnit,
    required this.allDistanceUnits,
    required this.onDistanceUnitChanged,
    required this.sessionId,
    required this.exerciseName,
    required this.onOutdoorRunComplete,
  });
  final TextEditingController duration;
  final TextEditingController distance;
  final TextEditingController caloriesBurned;
  final String distanceUnit;
  final List<String> allDistanceUnits;
  final ValueChanged<String> onDistanceUnitChanged;
  final String sessionId;
  final String exerciseName;
  final ValueChanged<ExerciseEntry> onOutdoorRunComplete;

  @override
  State<_CardioOptionsCard> createState() => _CardioOptionsCardState();
}

class _CardioOptionsCardState extends State<_CardioOptionsCard> {
  bool _showManual = false;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Cardio', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 16),

            // Outdoor run button
            SizedBox(
              width: double.infinity,
              child: FilledButton.icon(
                onPressed: () => _startOutdoorRun(context),
                icon: const Icon(Icons.directions_run),
                label: const Text('Run Outside (GPS Tracking)'),
                style: FilledButton.styleFrom(
                  backgroundColor: cs.secondary,
                  foregroundColor: cs.onSecondary,
                ),
              ),
            ),
            const SizedBox(height: 8),

            // Manual toggle
            TextButton.icon(
              onPressed: () => setState(() => _showManual = !_showManual),
              icon: Icon(
                  _showManual ? Icons.expand_less : Icons.expand_more,
                  size: 16),
              label: Text(_showManual
                  ? 'Hide manual entry'
                  : 'Enter manually instead'),
            ),

            if (_showManual) ...[
              const SizedBox(height: 8),
              TextFormField(
                controller: widget.duration,
                decoration: const InputDecoration(
                  labelText: 'Duration (minutes)',
                  border: OutlineInputBorder(),
                ),
                keyboardType:
                    const TextInputType.numberWithOptions(decimal: true),
              ),
              const SizedBox(height: 12),
              Row(
                children: [
                  Expanded(
                    child: TextFormField(
                      controller: widget.distance,
                      decoration: const InputDecoration(
                        labelText: 'Distance (optional)',
                        border: OutlineInputBorder(),
                      ),
                      keyboardType:
                          const TextInputType.numberWithOptions(decimal: true),
                    ),
                  ),
                  const SizedBox(width: 8),
                  DropdownButton<String>(
                    value: widget.distanceUnit,
                    items: widget.allDistanceUnits
                        .map((u) =>
                            DropdownMenuItem(value: u, child: Text(u)))
                        .toList(),
                    onChanged: (v) =>
                        widget.onDistanceUnitChanged(v ?? widget.distanceUnit),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: widget.caloriesBurned,
                decoration: const InputDecoration(
                  labelText: 'Calories Burned (optional)',
                  border: OutlineInputBorder(),
                  prefixIcon: Icon(Icons.local_fire_department),
                ),
                keyboardType: TextInputType.number,
              ),
            ],
          ],
        ),
      ),
    );
  }

  Future<void> _startOutdoorRun(BuildContext context) async {
    final provider = context.read<AppProvider>();
    final result = await Navigator.push<ExerciseEntry>(
      context,
      MaterialPageRoute(
        builder: (_) => OutdoorRunScreen(
          sessionId: widget.sessionId,
          exerciseName: widget.exerciseName.isNotEmpty
              ? widget.exerciseName
              : 'Outdoor Run',
          date: AppProvider.fmtDate(provider.selectedDate),
          weightKg: 70.0, // TODO: pull from user profile once added
        ),
      ),
    );
    if (result != null) {
      widget.onOutdoorRunComplete(result);
    }
  }
}
// ── Last-time preview ────────────────────────────────────────────────────────

class _LastTimePreview extends StatelessWidget {
  const _LastTimePreview({
    required this.last,
    required this.weightUnit,
    required this.distanceUnit,
    required this.onViewAll,
  });
  final ExerciseEntry last;
  final String weightUnit;
  final String distanceUnit;
  final VoidCallback onViewAll;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final dateObj = DateTime.tryParse(last.date);
    final dateStr = dateObj == null
        ? last.date
        : _relative(dateObj);
    final summary = _summary();

    return Container(
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: cs.secondaryContainer.withOpacity(0.4),
        borderRadius: BorderRadius.circular(10),
        border: Border.all(color: cs.secondary.withOpacity(0.3)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(Icons.history, size: 16, color: cs.secondary),
              const SizedBox(width: 6),
              Text('Last time: $dateStr',
                  style: TextStyle(
                      fontSize: 12,
                      color: cs.onSecondaryContainer,
                      fontWeight: FontWeight.bold)),
              const Spacer(),
              TextButton(
                onPressed: onViewAll,
                style: TextButton.styleFrom(
                  visualDensity: VisualDensity.compact,
                  padding: const EdgeInsets.symmetric(horizontal: 6),
                ),
                child: const Text('View all',
                    style: TextStyle(fontSize: 11)),
              ),
            ],
          ),
          if (summary.isNotEmpty)
            Padding(
              padding: const EdgeInsets.only(top: 4, left: 22),
              child: Text(summary,
                  style: TextStyle(
                      fontSize: 13, color: cs.onSecondaryContainer)),
            ),
        ],
      ),
    );
  }

  String _summary() {
    if (last.workoutType == 'cardio') {
      final parts = <String>[];
      if (last.duration != null) {
        parts.add('${last.duration!.toStringAsFixed(1)} min');
      }
      if (last.distance != null) {
        parts.add('${last.distance} $distanceUnit');
      }
      if (last.caloriesBurned != null) {
        parts.add('${last.caloriesBurned} cal');
      }
      return parts.join(' • ');
    }
    final sets = last.effectiveSets;
    if (sets.isEmpty) return '';
    // Compact rep@weight summary
    final parts = sets.map((s) {
      if (s.weight != null) {
        return '${s.reps}×${s.weight}';
      }
      return '${s.reps}';
    }).join(', ');
    return '${sets.length} sets: $parts ${last.weight != null ? weightUnit : ""}'.trim();
  }

  String _relative(DateTime d) {
    final now = DateTime.now();
    final diff = DateTime(now.year, now.month, now.day)
        .difference(DateTime(d.year, d.month, d.day))
        .inDays;
    if (diff == 0) return 'today';
    if (diff == 1) return 'yesterday';
    if (diff < 7) return '$diff days ago';
    if (diff < 14) return '1 week ago';
    if (diff < 30) return '${(diff / 7).floor()} weeks ago';
    return '${(diff / 30).floor()} month${(diff / 30).floor() == 1 ? "" : "s"} ago';
  }
}
