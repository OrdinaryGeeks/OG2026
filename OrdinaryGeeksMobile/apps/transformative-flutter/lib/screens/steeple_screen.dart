import 'package:flutter/material.dart';

import '../models/steeple.dart';
import '../services/steeple_service.dart';

/// The Steeple landing screen: shows the four traditions and the user's
/// active enrollments. Subsequent screens (tradition, track, lesson)
/// live in this file too so navigation stays trivial.

class SteepleScreen extends StatefulWidget {
  const SteepleScreen({super.key});

  @override
  State<SteepleScreen> createState() => _SteepleScreenState();
}

class _SteepleScreenState extends State<SteepleScreen> {
  List<SteepleTradition> _traditions = [];
  List<SteepleEnrollment> _enrollments = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  Future<void> _refresh() async {
    setState(() { _loading = true; _error = null; });
    try {
      final results = await Future.wait([
        SteepleService.instance.traditions(),
        SteepleService.instance.myEnrollments(),
      ]);
      if (!mounted) return;
      setState(() {
        _traditions = results[0] as List<SteepleTradition>;
        _enrollments = results[1] as List<SteepleEnrollment>;
        _loading = false;
      });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('The Steeple')),
      body: RefreshIndicator(
        onRefresh: _refresh,
        child: _loading
            ? const Center(child: CircularProgressIndicator())
            : _error != null
                ? _ErrorBox(message: _error!, onRetry: _refresh)
                : ListView(
                    padding: const EdgeInsets.all(16),
                    children: [
                      Text(
                        'A small place inside the app for the part of being human that '
                        "isn't body or mind. Sign up to spend a handful of days inside any "
                        'of four enduring traditions.',
                        style: Theme.of(context).textTheme.bodyMedium,
                      ),
                      const SizedBox(height: 16),
                      if (_enrollments.isNotEmpty) ...[
                        Text('Where you left off',
                            style: Theme.of(context)
                                .textTheme
                                .titleMedium
                                ?.copyWith(fontWeight: FontWeight.w600)),
                        const SizedBox(height: 8),
                        ..._enrollments.map((e) =>
                            _EnrollmentCard(enrollment: e, onChanged: _refresh)),
                        const SizedBox(height: 16),
                      ],
                      Text('Choose a tradition',
                          style: Theme.of(context)
                              .textTheme
                              .titleMedium
                              ?.copyWith(fontWeight: FontWeight.w600)),
                      const SizedBox(height: 8),
                      ..._traditions.map((t) => _TraditionCard(tradition: t)),
                    ],
                  ),
      ),
    );
  }
}

class _EnrollmentCard extends StatelessWidget {
  const _EnrollmentCard({required this.enrollment, required this.onChanged});
  final SteepleEnrollment enrollment;
  final VoidCallback onChanged;

  @override
  Widget build(BuildContext context) {
    final pct = enrollment.completedLessons / enrollment.durationDays;
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ListTile(
        title: Text(enrollment.trackName,
            style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              '${enrollment.traditionName} · Day ${enrollment.currentDay.clamp(1, enrollment.durationDays)} of ${enrollment.durationDays}',
              style: Theme.of(context).textTheme.bodySmall,
            ),
            const SizedBox(height: 6),
            ClipRRect(
              borderRadius: BorderRadius.circular(4),
              child: LinearProgressIndicator(value: pct.clamp(0.0, 1.0)),
            ),
          ],
        ),
        trailing: const Icon(Icons.chevron_right),
        onTap: () async {
          await Navigator.push(context,
              MaterialPageRoute(
                  builder: (_) =>
                      _SteepleTrackScreen(trackId: enrollment.trackId)));
          onChanged();
        },
      ),
    );
  }
}

class _TraditionCard extends StatelessWidget {
  const _TraditionCard({required this.tradition});
  final SteepleTradition tradition;

  Color _color() {
    try {
      final hex = tradition.color.replaceFirst('#', '');
      return Color(int.parse('FF$hex', radix: 16));
    } catch (_) {
      return Colors.indigo;
    }
  }

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: _color(), width: 3),
      ),
      child: ListTile(
        title: Text(tradition.name,
            style: const TextStyle(
                fontWeight: FontWeight.w700, fontSize: 18)),
        subtitle: Padding(
          padding: const EdgeInsets.only(top: 4),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(tradition.description,
                  maxLines: 4, overflow: TextOverflow.ellipsis),
              const SizedBox(height: 6),
              Text(
                '${tradition.trackCount} track${tradition.trackCount == 1 ? '' : 's'}',
                style: Theme.of(context).textTheme.bodySmall,
              ),
            ],
          ),
        ),
        trailing: const Icon(Icons.chevron_right),
        onTap: () => Navigator.push(
            context,
            MaterialPageRoute(
                builder: (_) =>
                    _SteepleTraditionScreen(slug: tradition.slug))),
      ),
    );
  }
}

class _ErrorBox extends StatelessWidget {
  const _ErrorBox({required this.message, required this.onRetry});
  final String message;
  final VoidCallback onRetry;
  @override
  Widget build(BuildContext context) => Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(Icons.error_outline, size: 48, color: Colors.red),
            const SizedBox(height: 8),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24),
              child: Text(message, textAlign: TextAlign.center),
            ),
            const SizedBox(height: 12),
            FilledButton(onPressed: onRetry, child: const Text('Retry')),
          ],
        ),
      );
}

// ── Tradition detail ────────────────────────────────────────────────────────

class _SteepleTraditionScreen extends StatefulWidget {
  const _SteepleTraditionScreen({required this.slug});
  final String slug;

  @override
  State<_SteepleTraditionScreen> createState() =>
      _SteepleTraditionScreenState();
}

class _SteepleTraditionScreenState extends State<_SteepleTraditionScreen> {
  SteepleTradition? _tradition;
  List<SteepleTrack> _tracks = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    try {
      final all = await SteepleService.instance.traditions();
      final tracks = await SteepleService.instance.tracksIn(widget.slug);
      if (!mounted) return;
      setState(() {
        _tradition = all.firstWhere((t) => t.slug == widget.slug,
            orElse: () => throw Exception('Tradition not found.'));
        _tracks = tracks;
        _loading = false;
      });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    if (_error != null || _tradition == null) {
      return Scaffold(
          appBar: AppBar(),
          body: Center(child: Text(_error ?? 'Not found')));
    }
    final t = _tradition!;
    return Scaffold(
      appBar: AppBar(title: Text(t.name)),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Text(t.description),
          const SizedBox(height: 12),
          Container(
            padding: const EdgeInsets.all(12),
            decoration: BoxDecoration(
              color: Theme.of(context).colorScheme.surfaceContainerHighest,
              borderRadius: BorderRadius.circular(8),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text('A note before you begin',
                    style: TextStyle(
                        fontSize: 12,
                        fontWeight: FontWeight.w600,
                        color: Theme.of(context).colorScheme.primary)),
                const SizedBox(height: 4),
                Text(t.teacherNote),
              ],
            ),
          ),
          const SizedBox(height: 20),
          Text('Tracks',
              style: Theme.of(context)
                  .textTheme
                  .titleMedium
                  ?.copyWith(fontWeight: FontWeight.w600)),
          const SizedBox(height: 8),
          if (_tracks.isEmpty)
            const Text('No tracks published yet for this tradition.')
          else
            ..._tracks.map((track) => _TrackTeaser(track: track)),
        ],
      ),
    );
  }
}

class _TrackTeaser extends StatelessWidget {
  const _TrackTeaser({required this.track});
  final SteepleTrack track;

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ListTile(
        title: Text(track.name,
            style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Padding(
          padding: const EdgeInsets.only(top: 4),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(track.description,
                  maxLines: 3, overflow: TextOverflow.ellipsis),
              const SizedBox(height: 6),
              Wrap(
                spacing: 6,
                runSpacing: 4,
                children: [
                  Chip(
                    label: Text('${track.durationDays} days'),
                    visualDensity: VisualDensity.compact,
                  ),
                  Chip(
                    label: Text(track.level),
                    visualDensity: VisualDensity.compact,
                  ),
                  if (track.enrolled)
                    Chip(
                      label: Text(
                          'Day ${(track.currentDay ?? 1).clamp(1, track.durationDays)} of ${track.durationDays}'),
                      visualDensity: VisualDensity.compact,
                      backgroundColor: Colors.green.shade100,
                    ),
                ],
              ),
            ],
          ),
        ),
        trailing: const Icon(Icons.chevron_right),
        onTap: () => Navigator.push(
            context,
            MaterialPageRoute(
                builder: (_) => _SteepleTrackScreen(trackId: track.id))),
      ),
    );
  }
}

// ── Track detail ────────────────────────────────────────────────────────────

class _SteepleTrackScreen extends StatefulWidget {
  const _SteepleTrackScreen({required this.trackId});
  final String trackId;

  @override
  State<_SteepleTrackScreen> createState() => _SteepleTrackScreenState();
}

class _SteepleTrackScreenState extends State<_SteepleTrackScreen> {
  SteepleTrackDetail? _detail;
  bool _loading = true;
  String? _error;
  bool _enrolling = false;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    try {
      final d = await SteepleService.instance.track(widget.trackId);
      if (mounted) setState(() { _detail = d; _loading = false; });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  Future<void> _enroll() async {
    setState(() => _enrolling = true);
    try {
      await SteepleService.instance.enroll(widget.trackId);
      await _load();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.toString())),
        );
      }
    } finally {
      if (mounted) setState(() => _enrolling = false);
    }
  }

  Color _color() {
    try {
      final hex = _detail!.traditionColor.replaceFirst('#', '');
      return Color(int.parse('FF$hex', radix: 16));
    } catch (_) {
      return Theme.of(context).colorScheme.primary;
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    if (_error != null || _detail == null) {
      return Scaffold(
          appBar: AppBar(),
          body: Center(child: Text(_error ?? 'Not found')));
    }
    final d = _detail!;
    final t = d.track;
    final completed = d.lessons.where((l) => l.completed).length;
    final pct = completed / t.durationDays;

    return Scaffold(
      appBar: AppBar(title: Text(t.name)),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Text(t.description),
          const SizedBox(height: 8),
          Text('Source: ${t.sourceAttribution}',
              style: Theme.of(context).textTheme.bodySmall),
          const SizedBox(height: 12),
          Container(
            padding: const EdgeInsets.all(12),
            decoration: BoxDecoration(
              color: Theme.of(context).colorScheme.surfaceContainerHighest,
              borderRadius: BorderRadius.circular(8),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text('A note before you begin',
                    style: TextStyle(
                        fontSize: 12,
                        fontWeight: FontWeight.w600,
                        color: Theme.of(context).colorScheme.primary)),
                const SizedBox(height: 4),
                Text(d.teacherNote),
              ],
            ),
          ),
          const SizedBox(height: 16),
          if (!t.enrolled)
            SizedBox(
              width: double.infinity,
              child: FilledButton(
                style: FilledButton.styleFrom(backgroundColor: _color()),
                onPressed: _enrolling ? null : _enroll,
                child: Text(_enrolling ? 'Enrolling…' : 'Begin this track'),
              ),
            )
          else ...[
            Row(
              children: [
                Expanded(
                  child: Text('$completed of ${t.durationDays} complete',
                      style: Theme.of(context).textTheme.bodySmall),
                ),
                Text('${(pct * 100).round()}%',
                    style: Theme.of(context).textTheme.bodySmall),
              ],
            ),
            const SizedBox(height: 6),
            ClipRRect(
              borderRadius: BorderRadius.circular(4),
              child: LinearProgressIndicator(value: pct.clamp(0.0, 1.0)),
            ),
          ],
          const SizedBox(height: 20),
          Text('Days',
              style: Theme.of(context)
                  .textTheme
                  .titleMedium
                  ?.copyWith(fontWeight: FontWeight.w600)),
          const SizedBox(height: 8),
          ...d.lessons.map((l) => ListTile(
                leading: l.completed
                    ? const Icon(Icons.check_circle, color: Colors.green)
                    : l.unlocked
                        ? const Icon(Icons.radio_button_unchecked)
                        : const Icon(Icons.lock_outline, color: Colors.grey),
                title: Text('Day ${l.dayNumber} — ${l.title}'),
                subtitle: Text(l.sourceReference),
                enabled: l.unlocked,
                onTap: l.unlocked
                    ? () async {
                        await Navigator.push(
                            context,
                            MaterialPageRoute(
                                builder: (_) =>
                                    _SteepleLessonScreen(lessonId: l.id)));
                        _load();
                      }
                    : null,
              )),
        ],
      ),
    );
  }
}

// ── Lesson reader ───────────────────────────────────────────────────────────

class _SteepleLessonScreen extends StatefulWidget {
  const _SteepleLessonScreen({required this.lessonId});
  final String lessonId;

  @override
  State<_SteepleLessonScreen> createState() => _SteepleLessonScreenState();
}

class _SteepleLessonScreenState extends State<_SteepleLessonScreen> {
  SteepleLesson? _lesson;
  final _reflection = TextEditingController();
  bool _loading = true;
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _reflection.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    try {
      final l = await SteepleService.instance.lesson(widget.lessonId);
      if (!mounted) return;
      setState(() {
        _lesson = l;
        _reflection.text = l.reflection ?? '';
        _loading = false;
      });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  Future<void> _save() async {
    setState(() => _busy = true);
    try {
      final l = await SteepleService.instance
          .saveReflection(widget.lessonId, _reflection.text);
      if (mounted) {
        setState(() => _lesson = l);
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Saved.')),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.toString())),
        );
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _complete() async {
    setState(() => _busy = true);
    try {
      final l = await SteepleService.instance
          .complete(widget.lessonId, reflection: _reflection.text);
      if (mounted) {
        setState(() => _lesson = l);
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Marked complete.')),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.toString())),
        );
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    if (_error != null || _lesson == null) {
      return Scaffold(
          appBar: AppBar(),
          body: Center(child: Text(_error ?? 'Not found')));
    }
    final l = _lesson!;
    final completed = l.completedAt != null;

    return Scaffold(
      appBar: AppBar(
        title: Text('Day ${l.dayNumber}'),
        actions: [
          if (completed)
            const Padding(
              padding: EdgeInsets.only(right: 16),
              child: Icon(Icons.check_circle, color: Colors.green),
            ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Text(l.title,
              style: const TextStyle(
                  fontSize: 22, fontWeight: FontWeight.bold)),
          if (l.context.isNotEmpty) ...[
            const SizedBox(height: 8),
            Text(l.context,
                style: const TextStyle(fontStyle: FontStyle.italic)),
          ],
          const SizedBox(height: 16),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Chip(
                    label: Text(l.sourceReference),
                    visualDensity: VisualDensity.compact,
                  ),
                  const SizedBox(height: 12),
                  Text(l.sourceText,
                      style: const TextStyle(
                          fontFamily: 'serif',
                          fontSize: 17,
                          height: 1.6)),
                ],
              ),
            ),
          ),
          if (l.practice != null) ...[
            const SizedBox(height: 12),
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: Theme.of(context).colorScheme.primaryContainer,
                borderRadius: BorderRadius.circular(8),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('A practice',
                      style: TextStyle(
                          fontSize: 11,
                          fontWeight: FontWeight.w600,
                          color: Theme.of(context)
                              .colorScheme
                              .onPrimaryContainer)),
                  const SizedBox(height: 4),
                  Text(l.practice!),
                ],
              ),
            ),
          ],
          const SizedBox(height: 20),
          Text('Reflection',
              style: Theme.of(context)
                  .textTheme
                  .titleMedium
                  ?.copyWith(fontWeight: FontWeight.w600)),
          const SizedBox(height: 6),
          Text(l.reflectionPrompt),
          const SizedBox(height: 10),
          TextField(
            controller: _reflection,
            maxLines: 8,
            maxLength: 8000,
            decoration: const InputDecoration(
              hintText: 'Write what comes up — only you will see this.',
              border: OutlineInputBorder(),
              alignLabelWithHint: true,
            ),
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              Expanded(
                child: OutlinedButton.icon(
                  icon: const Icon(Icons.save_outlined),
                  label: const Text('Save reflection'),
                  onPressed: _busy ? null : _save,
                ),
              ),
              if (!completed) ...[
                const SizedBox(width: 8),
                Expanded(
                  child: FilledButton.icon(
                    icon: const Icon(Icons.check_circle_outline),
                    label: const Text('Mark complete'),
                    onPressed: _busy ? null : _complete,
                  ),
                ),
              ],
            ],
          ),
        ],
      ),
    );
  }
}
