import 'dart:async';
import 'dart:io';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:path/path.dart' as p;
import 'package:path_provider/path_provider.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';

import '../models/exercise_entry.dart';
import '../models/live_workout_session.dart';
import '../models/workout_session.dart';
import '../providers/app_provider.dart';
import '../services/api_service.dart';
import '../services/watch_pairing_service.dart';
import 'add_exercise_screen.dart';
import 'exercise_rating_dialog.dart';

class WorkoutSessionScreen extends StatefulWidget {
  const WorkoutSessionScreen({super.key, required this.session});
  final WorkoutSession session;

  @override
  State<WorkoutSessionScreen> createState() => _WorkoutSessionScreenState();
}

class _WorkoutSessionScreenState extends State<WorkoutSessionScreen> {
  // ── Live (watch) tracking ──────────────────────────────────────────────────
  // Polls the backend so the UI reflects what the watch is currently streaming
  // — calories, HR, distance — and learns the session id we hand to
  // AddExerciseScreen so per-exercise calorie segments can be opened.
  LiveWorkoutSession? _liveSession;
  Timer? _livePollTimer;
  bool _starting = false;
  bool _stopping = false;

  // ── Rest timer ─────────────────────────────────────────────────────────────
  Duration _restTarget = const Duration(seconds: 90);
  Duration _restRemaining = Duration.zero;
  Timer? _restTimer;
  bool _timerActive = false;

  void _startRestTimer([Duration? custom]) {
    final target = custom ?? _restTarget;
    _restTimer?.cancel();
    setState(() {
      _restTarget = target;
      _restRemaining = target;
      _timerActive = true;
    });
    _restTimer = Timer.periodic(const Duration(seconds: 1), (_) {
      if (_restRemaining.inSeconds <= 1) {
        _restTimer?.cancel();
        setState(() {
          _restRemaining = Duration.zero;
          _timerActive = false;
        });
        _showRestComplete();
      } else {
        setState(() =>
            _restRemaining -= const Duration(seconds: 1));
      }
    });
  }

  void _cancelRestTimer() {
    _restTimer?.cancel();
    setState(() {
      _restRemaining = Duration.zero;
      _timerActive = false;
    });
  }

  void _showRestComplete() {
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: const Row(
          children: [
            Icon(Icons.timer_off, color: Colors.white),
            SizedBox(width: 8),
            Text('Rest complete! Time to go!'),
          ],
        ),
        backgroundColor: Theme.of(context).colorScheme.primary,
        duration: const Duration(seconds: 4),
      ),
    );
  }

  @override
  void initState() {
    super.initState();
    _pollLive();
  }

  @override
  void dispose() {
    _restTimer?.cancel();
    _livePollTimer?.cancel();
    super.dispose();
  }

  // ── Live workout polling / start / stop ────────────────────────────────────

  Future<void> _pollLive() async {
    final res = await ApiService.instance.getActiveLiveWorkout();
    if (!mounted) return;
    setState(() => _liveSession = res.success ? res.data : null);
    _livePollTimer?.cancel();
    _livePollTimer = Timer(
      _liveSession != null
          ? const Duration(seconds: 4)
          : const Duration(seconds: 20),
      _pollLive,
    );
  }

  Future<void> _startLiveWorkout() async {
    if (_starting) return;
    final type = await _pickWorkoutType();
    if (type == null || !mounted) return;
    setState(() => _starting = true);
    final messenger = ScaffoldMessenger.of(context);
    try {
      final res = await ApiService.instance.startLiveWorkout(
        workoutName: widget.session.name,
        workoutType: type,
      );
      if (!res.success || res.data == null) {
        messenger.showSnackBar(SnackBar(
            content: Text('Could not start: ${res.error ?? 'unknown error'}')));
        return;
      }
      final session = res.data!;
      try {
        final ack = await WatchPairingService.instance.startWorkout(
          sessionId: session.id,
          workoutName: session.exerciseName,
          workoutType: session.workoutType,
        );
        messenger.showSnackBar(SnackBar(
          content: Text(ack == 0
              ? 'Tracking started — no watch in range yet.'
              : 'Tracking started on $ack watch${ack == 1 ? '' : 'es'}.'),
        ));
      } on PairingException catch (e) {
        messenger.showSnackBar(SnackBar(content: Text(e.message)));
      }
      if (mounted) setState(() => _liveSession = session);
    } finally {
      if (mounted) setState(() => _starting = false);
      _pollLive();
    }
  }

  Future<void> _stopLiveWorkout() async {
    final s = _liveSession;
    if (s == null || _stopping) return;
    setState(() => _stopping = true);
    final messenger = ScaffoldMessenger.of(context);
    try {
      // Stop the watch first so it stops streaming; then close the session
      // server-side using the last known calorie total.
      try {
        await WatchPairingService.instance.stopWorkout();
      } on PairingException catch (_) {
        // No paired watch / send failed — proceed with server-side end anyway.
      }
      final res = await ApiService.instance.endLiveWorkout(
        sessionId: s.id,
        caloriesSinceStart: s.lastCalories,
        durationSeconds: s.elapsed.inSeconds.toDouble(),
      );
      if (!res.success) {
        messenger.showSnackBar(SnackBar(
            content: Text('End failed: ${res.error ?? 'unknown error'}')));
      }
      if (mounted) setState(() => _liveSession = null);
    } finally {
      if (mounted) setState(() => _stopping = false);
      _pollLive();
    }
  }

  Future<String?> _pickWorkoutType() => showDialog<String>(
        context: context,
        builder: (ctx) => SimpleDialog(
          title: const Text('Workout type'),
          children: [
            SimpleDialogOption(
              onPressed: () => Navigator.pop(ctx, 'strength'),
              child: const Row(
                children: [
                  Icon(Icons.fitness_center),
                  SizedBox(width: 12),
                  Text('Strength'),
                ],
              ),
            ),
            SimpleDialogOption(
              onPressed: () => Navigator.pop(ctx, 'cardio'),
              child: const Row(
                children: [
                  Icon(Icons.directions_run),
                  SizedBox(width: 12),
                  Text('Cardio'),
                ],
              ),
            ),
          ],
        ),
      );

  // ── Photos ─────────────────────────────────────────────────────────────────

  Future<String?> _takePhoto(String label) async {
    final picker = ImagePicker();
    final xfile = await picker.pickImage(
      source: ImageSource.camera,
      imageQuality: 85,
      maxWidth: 1280,
    );
    if (xfile == null) return null;

    // Save to app documents under workouts/<sessionId>/
    final docDir = await getApplicationDocumentsDirectory();
    final folder = Directory(
        p.join(docDir.path, 'workout_photos', widget.session.id));
    await folder.create(recursive: true);

    final ext = p.extension(xfile.path).isNotEmpty
        ? p.extension(xfile.path)
        : '.jpg';
    final fileName =
        '${label}_${DateTime.now().millisecondsSinceEpoch}$ext';
    final dest = File(p.join(folder.path, fileName));
    await File(xfile.path).copy(dest.path);
    return dest.path;
  }

  Future<void> _addPhotoToSession(BuildContext context, String label,
      AppProvider provider) async {
    final path = await _takePhoto(label);
    if (path == null || !context.mounted) return;

    // Attach the photo path to the session "meta" entry.
    // We store it on the first exercise of the session, or create a meta entry.
    final exercises = provider.exercises
        .where((e) => e.sessionId == widget.session.id)
        .toList();

    if (exercises.isEmpty) {
      // Create a placeholder meta entry to hold photos
      final meta = ExerciseEntry(
        id: const Uuid().v4(),
        sessionId: widget.session.id,
        date: AppProvider.fmtDate(provider.selectedDate),
        workoutType: 'weightlifting',
        name: '__session_photo__',
        photoPaths: [path],
      );
      await provider.addExercise(meta);
    } else {
      // Attach to first exercise that can hold photos (or last added)
      final target = exercises.last;
      final updated = target.copyWith(
          photoPaths: [...target.photoPaths, path]);
      await provider.updateExercise(updated);
    }

    if (context.mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('$label photo saved'),
          action: SnackBarAction(
            label: 'View',
            onPressed: () => _viewPhoto(context, path),
          ),
        ),
      );
    }
  }

  void _viewPhoto(BuildContext context, String path) {
    Navigator.push(
      context,
      MaterialPageRoute(
        builder: (_) => _PhotoViewer(path: path),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Consumer<AppProvider>(
      builder: (context, provider, _) {
        final exercises = provider.exercises
            .where((e) =>
                e.sessionId == widget.session.id &&
                e.name != '__session_photo__')
            .toList();

        // Collect all photos for this session
        final allPhotos = provider.exercises
            .where((e) => e.sessionId == widget.session.id)
            .expand((e) => e.photoPaths)
            .toList();

        return Scaffold(
          appBar: AppBar(
            title: Text(widget.session.name),
            actions: [
              // Photo menu
              PopupMenuButton<String>(
                icon: const Icon(Icons.photo_camera),
                tooltip: 'Workout photo',
                itemBuilder: (_) => [
                  const PopupMenuItem(
                      value: 'before',
                      child: ListTile(
                          leading: Icon(Icons.camera_alt),
                          title: Text('Take Before Photo'))),
                  const PopupMenuItem(
                      value: 'after',
                      child: ListTile(
                          leading: Icon(Icons.camera_enhance),
                          title: Text('Take After Photo'))),
                  if (allPhotos.isNotEmpty)
                    const PopupMenuItem(
                        value: 'view',
                        child: ListTile(
                            leading: Icon(Icons.photo_library),
                            title: Text('View Photos'))),
                ],
                onSelected: (val) {
                  if (val == 'before' || val == 'after') {
                    _addPhotoToSession(context, val, provider);
                  } else if (val == 'view') {
                    _showPhotoGallery(context, allPhotos);
                  }
                },
              ),
              IconButton(
                icon: const Icon(Icons.edit),
                tooltip: 'Rename',
                onPressed: () => _renameDialog(context, provider),
              ),
              IconButton(
                icon: Icon(Icons.delete,
                    color: Theme.of(context).colorScheme.error),
                tooltip: 'Delete workout',
                onPressed: () => _deleteDialog(context, provider),
              ),
            ],
          ),
          body: Column(
            children: [
              // ── Live (watch) tracking banner ───────────────────────────────
              _LiveTrackingBanner(
                session: _liveSession,
                starting: _starting,
                stopping: _stopping,
                onStart: _startLiveWorkout,
                onStop: _stopLiveWorkout,
              ),

              // ── Rest Timer Banner ──────────────────────────────────────────
              _RestTimerBanner(
                isActive: _timerActive,
                remaining: _restRemaining,
                target: _restTarget,
                onStart: _showTimerPicker,
                onCancel: _cancelRestTimer,
              ),

              // ── Photo strip (if any) ───────────────────────────────────────
              if (allPhotos.isNotEmpty)
                _PhotoStrip(
                  paths: allPhotos,
                  onTap: (path) => _viewPhoto(context, path),
                ),

              // ── Exercise list ──────────────────────────────────────────────
              Expanded(
                child: exercises.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            Icon(Icons.fitness_center,
                                size: 64,
                                color: Theme.of(context)
                                    .colorScheme
                                    .outlineVariant),
                            const SizedBox(height: 16),
                            Text('No exercises yet',
                                style: Theme.of(context)
                                    .textTheme
                                    .titleMedium
                                    ?.copyWith(
                                        color: Theme.of(context)
                                            .colorScheme
                                            .onSurfaceVariant)),
                            const SizedBox(height: 8),
                            FilledButton.icon(
                              onPressed: () => _addExercise(context),
                              icon: const Icon(Icons.add),
                              label: const Text('Add Exercise'),
                            ),
                          ],
                        ),
                      )
                    : ListView.builder(
                        padding:
                            const EdgeInsets.fromLTRB(16, 16, 16, 100),
                        itemCount: exercises.length,
                        itemBuilder: (context, i) => _ExerciseCard(
                          exercise: exercises[i],
                          provider: provider,
                          session: widget.session,
                          onRestTimer: (d) => _startRestTimer(d),
                        ),
                      ),
              ),
            ],
          ),
          floatingActionButton: exercises.isEmpty
              ? null
              : FloatingActionButton.extended(
                  onPressed: () => _addExercise(context),
                  icon: const Icon(Icons.add),
                  label: const Text('Add Exercise'),
                ),
        );
      },
    );
  }

  Future<void> _addExercise(BuildContext context) async {
    // Snapshot the exercise list before so we can detect what was just added.
    final provider = context.read<AppProvider>();
    final beforeIds = provider.exercises
        .where((e) => e.sessionId == widget.session.id)
        .map((e) => e.id)
        .toSet();
    await Navigator.push(
      context,
      MaterialPageRoute(
        builder: (_) => AddExerciseScreen(
          sessionId: widget.session.id,
          liveWorkoutSessionId: _liveSession?.id,
        ),
      ),
    );
    if (!context.mounted) return;
    // Find the newly-added exercise (if any).
    final after = provider.exercises
        .where((e) => e.sessionId == widget.session.id)
        .where((e) => !beforeIds.contains(e.id))
        .where((e) => e.name != '__session_photo__')
        .toList();
    if (after.isEmpty) return;
    final newest = after.first;

    // Only prompt for ratings on weightlifting exercises (cardio is usually
    // continuous and the user already gets stats during the run).
    if (newest.workoutType != 'weightlifting') return;

    final rating = await ExerciseRatingDialog.show(
      context,
      exerciseName: newest.name,
    );
    if (rating != null && rating.hasAny && context.mounted) {
      final updated = newest.copyWith(
        formRating: rating.form,
        difficultyRating: rating.difficulty,
        speedRating: rating.speed,
        notes: rating.notes ?? newest.notes,
      );
      await provider.updateExercise(updated);
    }
    // Auto-start rest timer for weightlifting exercises.
    if (context.mounted) _startRestTimer();
  }

  Future<void> _showTimerPicker() async {
    int minutes = _restTarget.inMinutes;
    int seconds = _restTarget.inSeconds.remainder(60);

    await showDialog(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Set Rest Timer'),
        content: StatefulBuilder(
          builder: (ctx2, setSt) => Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  // Quick presets
                  ...([30, 60, 90, 120]).map((s) => Padding(
                        padding: const EdgeInsets.symmetric(horizontal: 4),
                        child: ChoiceChip(
                          label: Text(s >= 60 ? '${s ~/ 60}m' : '${s}s'),
                          selected: _restTarget.inSeconds == s,
                          onSelected: (_) {
                            setSt(() {
                              minutes = s ~/ 60;
                              seconds = s % 60;
                            });
                          },
                        ),
                      )),
                ],
              ),
              const SizedBox(height: 16),
              Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  _NumberPicker(
                    label: 'min',
                    value: minutes,
                    min: 0,
                    max: 30,
                    onChanged: (v) => setSt(() => minutes = v),
                  ),
                  const Text(':', style: TextStyle(fontSize: 24)),
                  _NumberPicker(
                    label: 'sec',
                    value: seconds,
                    min: 0,
                    max: 59,
                    onChanged: (v) => setSt(() => seconds = v),
                  ),
                ],
              ),
            ],
          ),
        ),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: const Text('Cancel')),
          FilledButton(
            onPressed: () {
              Navigator.pop(ctx);
              _startRestTimer(
                  Duration(minutes: minutes, seconds: seconds));
            },
            child: const Text('Start Timer'),
          ),
        ],
      ),
    );
  }

  void _showPhotoGallery(BuildContext context, List<String> paths) {
    Navigator.push(
      context,
      MaterialPageRoute(
        builder: (_) => _PhotoGallery(paths: paths),
      ),
    );
  }

  Future<void> _renameDialog(
      BuildContext context, AppProvider provider) async {
    final controller = TextEditingController(text: widget.session.name);
    final newName = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Rename Workout'),
        content: TextField(
          controller: controller,
          decoration: const InputDecoration(
            labelText: 'Workout name',
            border: OutlineInputBorder(),
          ),
          autofocus: true,
          textCapitalization: TextCapitalization.words,
        ),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: const Text('Cancel')),
          FilledButton(
            onPressed: () {
              final t = controller.text.trim();
              Navigator.pop(ctx, t.isEmpty ? null : t);
            },
            child: const Text('Save'),
          ),
        ],
      ),
    );
    if (newName != null && context.mounted) {
      await provider.updateSession(widget.session.copyWith(name: newName));
    }
  }

  Future<void> _deleteDialog(
      BuildContext context, AppProvider provider) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete Workout'),
        content: Text('Delete "${widget.session.name}" and all its exercises?'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: const Text('Cancel')),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            style: FilledButton.styleFrom(
                backgroundColor: Theme.of(ctx).colorScheme.error),
            child: const Text('Delete'),
          ),
        ],
      ),
    );
    if (confirmed == true && context.mounted) {
      await provider.deleteSession(widget.session.id);
      if (context.mounted) Navigator.pop(context);
    }
  }
}

// ── Live (watch) tracking banner ─────────────────────────────────────────────

class _LiveTrackingBanner extends StatelessWidget {
  const _LiveTrackingBanner({
    required this.session,
    required this.starting,
    required this.stopping,
    required this.onStart,
    required this.onStop,
  });
  final LiveWorkoutSession? session;
  final bool starting;
  final bool stopping;
  final VoidCallback onStart;
  final VoidCallback onStop;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final s = session;
    if (s == null) {
      return Padding(
        padding: const EdgeInsets.fromLTRB(16, 8, 16, 0),
        child: FilledButton.tonalIcon(
          onPressed: starting ? null : onStart,
          icon: starting
              ? const SizedBox(
                  width: 16,
                  height: 16,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : const Icon(Icons.watch),
          label: Text(starting ? 'Starting…' : 'Start Watch Tracking'),
        ),
      );
    }

    return Container(
      margin: const EdgeInsets.fromLTRB(16, 8, 16, 0),
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
      decoration: BoxDecoration(
        color: cs.primaryContainer,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Row(
        children: [
          Icon(Icons.watch, color: cs.onPrimaryContainer),
          const SizedBox(width: 10),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  '${s.lastCalories} kcal',
                  style: Theme.of(context)
                      .textTheme
                      .titleMedium
                      ?.copyWith(fontWeight: FontWeight.bold),
                ),
                Text(
                  _metricsLine(s),
                  style: Theme.of(context).textTheme.bodySmall,
                ),
              ],
            ),
          ),
          OutlinedButton.icon(
            onPressed: stopping ? null : onStop,
            icon: stopping
                ? const SizedBox(
                    width: 14,
                    height: 14,
                    child: CircularProgressIndicator(strokeWidth: 2),
                  )
                : const Icon(Icons.stop, size: 18),
            label: Text(stopping ? '…' : 'Stop'),
          ),
        ],
      ),
    );
  }

  static String _metricsLine(LiveWorkoutSession s) {
    final parts = <String>[];
    if (s.lastHeartRate != null) parts.add('${s.lastHeartRate} bpm');
    if (s.isCardio && s.distanceMeters != null) {
      parts.add('${(s.distanceMeters! / 1000).toStringAsFixed(2)} km');
    }
    final mins = s.elapsed.inMinutes;
    final secs = s.elapsed.inSeconds.remainder(60);
    parts.add('${mins}m ${secs.toString().padLeft(2, '0')}s');
    return parts.join(' · ');
  }
}

// ── Rest timer banner ─────────────────────────────────────────────────────────

class _RestTimerBanner extends StatelessWidget {
  const _RestTimerBanner({
    required this.isActive,
    required this.remaining,
    required this.target,
    required this.onStart,
    required this.onCancel,
  });
  final bool isActive;
  final Duration remaining;
  final Duration target;
  final VoidCallback onStart;
  final VoidCallback onCancel;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    if (!isActive) {
      return Padding(
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
        child: OutlinedButton.icon(
          onPressed: onStart,
          icon: const Icon(Icons.timer, size: 18),
          label: const Text('Set Rest Timer'),
          style: OutlinedButton.styleFrom(
              visualDensity: VisualDensity.compact),
        ),
      );
    }
    final frac = target.inSeconds == 0
        ? 0.0
        : remaining.inSeconds / target.inSeconds;
    final mins = remaining.inMinutes.toString().padLeft(2, '0');
    final secs = remaining.inSeconds.remainder(60).toString().padLeft(2, '0');

    return AnimatedContainer(
      duration: const Duration(milliseconds: 300),
      margin: const EdgeInsets.fromLTRB(16, 8, 16, 0),
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
      decoration: BoxDecoration(
        color: frac < 0.25
            ? cs.errorContainer
            : cs.secondaryContainer,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Row(
        children: [
          const Icon(Icons.timer, size: 20),
          const SizedBox(width: 8),
          Text(
            'Rest: $mins:$secs',
            style: const TextStyle(
                fontWeight: FontWeight.bold, fontSize: 16),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: ClipRRect(
              borderRadius: BorderRadius.circular(4),
              child: LinearProgressIndicator(
                value: frac,
                minHeight: 8,
                backgroundColor: cs.surfaceContainerHighest,
                valueColor: AlwaysStoppedAnimation<Color>(
                  frac < 0.25 ? cs.error : cs.secondary,
                ),
              ),
            ),
          ),
          const SizedBox(width: 8),
          IconButton(
            icon: const Icon(Icons.close, size: 18),
            padding: EdgeInsets.zero,
            visualDensity: VisualDensity.compact,
            onPressed: onCancel,
          ),
        ],
      ),
    );
  }
}

// ── Photo strip ───────────────────────────────────────────────────────────────

class _PhotoStrip extends StatelessWidget {
  const _PhotoStrip({required this.paths, required this.onTap});
  final List<String> paths;
  final ValueChanged<String> onTap;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      height: 72,
      child: ListView.builder(
        scrollDirection: Axis.horizontal,
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
        itemCount: paths.length,
        itemBuilder: (_, i) {
          final path = paths[i];
          return GestureDetector(
            onTap: () => onTap(path),
            child: Container(
              width: 56,
              height: 56,
              margin: const EdgeInsets.only(right: 8),
              decoration: BoxDecoration(
                borderRadius: BorderRadius.circular(8),
                border: Border.all(
                    color:
                        Theme.of(context).colorScheme.outline),
              ),
              child: ClipRRect(
                borderRadius: BorderRadius.circular(7),
                child: Image.file(File(path), fit: BoxFit.cover),
              ),
            ),
          );
        },
      ),
    );
  }
}

// ── Exercise card ─────────────────────────────────────────────────────────────

class _ExerciseCard extends StatelessWidget {
  const _ExerciseCard({
    required this.exercise,
    required this.provider,
    required this.session,
    required this.onRestTimer,
  });
  final ExerciseEntry exercise;
  final AppProvider provider;
  final WorkoutSession session;
  final ValueChanged<Duration> onRestTimer;

  @override
  Widget build(BuildContext context) {
    final isWeight = exercise.workoutType == 'weightlifting';
    final cs = Theme.of(context).colorScheme;
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ExpansionTile(
        leading: CircleAvatar(
          backgroundColor:
              isWeight ? cs.primaryContainer : cs.secondaryContainer,
          child: Icon(
            isWeight ? Icons.fitness_center : Icons.directions_run,
            color: isWeight
                ? cs.onPrimaryContainer
                : cs.onSecondaryContainer,
            size: 20,
          ),
        ),
        title: Text(exercise.name,
            style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text(_subtitle()),
        trailing: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            // Quick rest timer start
            if (isWeight)
              IconButton(
                icon: const Icon(Icons.timer, size: 20),
                tooltip: 'Start rest timer',
                onPressed: () => onRestTimer(const Duration(seconds: 90)),
              ),
            // Rate this exercise
            if (isWeight)
              IconButton(
                icon: Icon(
                    exercise.hasRating
                        ? Icons.star_rounded
                        : Icons.star_outline_rounded,
                    size: 20,
                    color: exercise.hasRating
                        ? Colors.amber.shade700
                        : null),
                tooltip: 'Rate this exercise',
                onPressed: () => _rate(context),
              ),
            IconButton(
              icon: const Icon(Icons.edit, size: 20),
              onPressed: () => Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) => AddExerciseScreen(
                    sessionId: session.id,
                    existing: exercise,
                  ),
                ),
              ),
            ),
            IconButton(
              icon: Icon(Icons.delete,
                  size: 20,
                  color: Theme.of(context).colorScheme.error),
              onPressed: () => _confirmDelete(context),
            ),
          ],
        ),
        children: [
          // Per-set breakdown for weightlifting
          if (isWeight && exercise.effectiveSets.isNotEmpty)
            Padding(
              padding:
                  const EdgeInsets.fromLTRB(16, 0, 16, 12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Divider(height: 1),
                  const SizedBox(height: 8),
                  Row(
                    children: [
                      SizedBox(
                        width: 48,
                        child: Text('Set',
                            style: TextStyle(
                                fontSize: 12,
                                fontWeight: FontWeight.bold,
                                color: cs.onSurfaceVariant)),
                      ),
                      Expanded(
                        child: Text('Reps',
                            style: TextStyle(
                                fontSize: 12,
                                fontWeight: FontWeight.bold,
                                color: cs.onSurfaceVariant)),
                      ),
                      Expanded(
                        child: Text(
                            'Weight (${provider.unitSettings.weightUnit})',
                            style: TextStyle(
                                fontSize: 12,
                                fontWeight: FontWeight.bold,
                                color: cs.onSurfaceVariant)),
                      ),
                    ],
                  ),
                  ...exercise.effectiveSets.map((s) => Padding(
                        padding:
                            const EdgeInsets.symmetric(vertical: 3),
                        child: Row(
                          children: [
                            SizedBox(
                              width: 48,
                              child: Text('${s.setNumber}',
                                  style: TextStyle(
                                      color: cs.primary,
                                      fontWeight:
                                          FontWeight.bold)),
                            ),
                            Expanded(child: Text('${s.reps}')),
                            Expanded(
                              child: Text(s.weight == null
                                  ? '—'
                                  : '${s.weight}'),
                            ),
                          ],
                        ),
                      )),
                ],
              ),
            ),
          // GPS run info
          if (exercise.isOutdoorRun)
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
              child: Row(
                children: [
                  const Icon(Icons.map, size: 16),
                  const SizedBox(width: 6),
                  Text(
                    '${exercise.gpsRoute.length} GPS points recorded',
                    style: const TextStyle(fontSize: 12),
                  ),
                ],
              ),
            ),
          // Ratings strip
          if (exercise.hasRating)
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
              child: Wrap(
                spacing: 12,
                runSpacing: 4,
                children: [
                  if (exercise.formRating != null)
                    _ratingChip('Form', exercise.formRating!,
                        Icons.straighten),
                  if (exercise.difficultyRating != null)
                    _ratingChip('Difficulty', exercise.difficultyRating!,
                        Icons.fitness_center),
                  if (exercise.speedRating != null)
                    _ratingChip(
                        'Speed', exercise.speedRating!, Icons.speed),
                ],
              ),
            ),
          // Heart rate (synced)
          if (exercise.avgHeartRate != null)
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
              child: Row(
                children: [
                  Icon(Icons.favorite,
                      size: 14, color: Colors.red.shade400),
                  const SizedBox(width: 4),
                  Text(
                      'Avg ${exercise.avgHeartRate} bpm'
                      '${exercise.maxHeartRate != null ? "  •  Max ${exercise.maxHeartRate}" : ""}',
                      style: const TextStyle(fontSize: 12)),
                ],
              ),
            ),
        ],
      ),
    );
  }

  Widget _ratingChip(String label, int n, IconData icon) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(icon, size: 13, color: Colors.amber.shade700),
        const SizedBox(width: 3),
        Text('$label ',
            style: const TextStyle(fontSize: 11, color: Colors.grey)),
        ...List.generate(
            5,
            (i) => Icon(
                  i < n ? Icons.star_rounded : Icons.star_outline_rounded,
                  size: 12,
                  color: i < n
                      ? Colors.amber.shade700
                      : Colors.grey.shade400,
                )),
      ],
    );
  }

  Future<void> _rate(BuildContext context) async {
    final rating = await ExerciseRatingDialog.show(
      context,
      exerciseName: exercise.name,
      existing: exercise,
    );
    if (rating == null || !context.mounted) return;
    final updated = exercise.copyWith(
      formRating: rating.form,
      difficultyRating: rating.difficulty,
      speedRating: rating.speed,
      notes: rating.notes ?? exercise.notes,
    );
    await provider.updateExercise(updated);
  }

  String _subtitle() {
    final units = provider.unitSettings;
    if (exercise.workoutType == 'weightlifting') {
      final sets = exercise.effectiveSets;
      if (sets.isNotEmpty) {
        final totalReps = sets.fold(0, (s, e) => s + e.reps);
        final weights = sets
            .where((s) => s.weight != null)
            .map((s) => s.weight!)
            .toSet();
        final weightStr = weights.isEmpty
            ? ''
            : weights.length == 1
                ? ' @ ${weights.first} ${units.weightUnit}'
                : ' @ various';
        return '${sets.length} sets · $totalReps reps$weightStr';
      }
      return 'No sets recorded';
    } else {
      final parts = <String>[];
      if (exercise.duration != null) {
        parts.add('${exercise.duration!.toStringAsFixed(1)} min');
      }
      if (exercise.distance != null) {
        parts.add('${exercise.distance} ${units.distanceUnit}');
      }
      if (exercise.caloriesBurned != null) {
        parts.add('${exercise.caloriesBurned} cal');
      }
      if (exercise.isOutdoorRun) parts.add('🏃 GPS');
      return parts.isEmpty ? 'No data' : parts.join(' • ');
    }
  }

  Future<void> _confirmDelete(BuildContext context) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete Exercise'),
        content: Text('Delete "${exercise.name}"?'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: const Text('Cancel')),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            style: FilledButton.styleFrom(
                backgroundColor: Theme.of(ctx).colorScheme.error),
            child: const Text('Delete'),
          ),
        ],
      ),
    );
    if (confirmed == true && context.mounted) {
      await provider.deleteExercise(exercise.id);
    }
  }
}

// ── Number picker ─────────────────────────────────────────────────────────────

class _NumberPicker extends StatelessWidget {
  const _NumberPicker({
    required this.label,
    required this.value,
    required this.min,
    required this.max,
    required this.onChanged,
  });
  final String label;
  final int value;
  final int min;
  final int max;
  final ValueChanged<int> onChanged;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        IconButton(
          icon: const Icon(Icons.expand_less),
          onPressed:
              value < max ? () => onChanged(value + 1) : null,
        ),
        Text(
          value.toString().padLeft(2, '0'),
          style: const TextStyle(
              fontSize: 28, fontWeight: FontWeight.bold),
        ),
        Text(label,
            style: const TextStyle(fontSize: 11, color: Colors.grey)),
        IconButton(
          icon: const Icon(Icons.expand_more),
          onPressed:
              value > min ? () => onChanged(value - 1) : null,
        ),
      ],
    );
  }
}

// ── Photo viewer ──────────────────────────────────────────────────────────────

class _PhotoViewer extends StatelessWidget {
  const _PhotoViewer({required this.path});
  final String path;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.black,
      appBar: AppBar(
        backgroundColor: Colors.black,
        foregroundColor: Colors.white,
      ),
      body: Center(
        child: InteractiveViewer(
          child: Image.file(File(path)),
        ),
      ),
    );
  }
}

// ── Photo gallery ─────────────────────────────────────────────────────────────

class _PhotoGallery extends StatelessWidget {
  const _PhotoGallery({required this.paths});
  final List<String> paths;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Workout Photos (${paths.length})'),
      ),
      body: GridView.builder(
        padding: const EdgeInsets.all(8),
        gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
          crossAxisCount: 2,
          crossAxisSpacing: 8,
          mainAxisSpacing: 8,
        ),
        itemCount: paths.length,
        itemBuilder: (_, i) {
          return GestureDetector(
            onTap: () => Navigator.push(
              context,
              MaterialPageRoute(
                  builder: (_) => _PhotoViewer(path: paths[i])),
            ),
            child: ClipRRect(
              borderRadius: BorderRadius.circular(8),
              child: Image.file(File(paths[i]), fit: BoxFit.cover),
            ),
          );
        },
      ),
    );
  }
}
