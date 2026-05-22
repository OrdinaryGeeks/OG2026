import 'dart:async';

import 'package:flutter/material.dart';

import '../models/live_workout_session.dart';
import '../services/api_service.dart';

/// Polls the backend for an active live-workout session (one being streamed
/// from a paired Galaxy Watch) and renders a slim banner with rolling
/// calories / HR / distance while one is in progress. Renders nothing the
/// rest of the time so it can sit at the top of any screen without cost.
class LiveWorkoutBanner extends StatefulWidget {
  const LiveWorkoutBanner({super.key});

  @override
  State<LiveWorkoutBanner> createState() => _LiveWorkoutBannerState();
}

class _LiveWorkoutBannerState extends State<LiveWorkoutBanner> {
  static const _activePollInterval = Duration(seconds: 3);
  static const _idlePollInterval = Duration(seconds: 20);

  Timer? _timer;
  LiveWorkoutSession? _session;
  Timer? _tickTimer;
  Duration _elapsedTick = Duration.zero;

  @override
  void initState() {
    super.initState();
    _poll();
    _tickTimer = Timer.periodic(const Duration(seconds: 1), (_) {
      if (_session != null && mounted) {
        setState(() => _elapsedTick = _session!.elapsed);
      }
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    _tickTimer?.cancel();
    super.dispose();
  }

  Future<void> _poll() async {
    final result = await ApiService.instance.getActiveLiveWorkout();
    if (!mounted) return;
    setState(() {
      _session = result.success ? result.data : null;
      if (_session != null) _elapsedTick = _session!.elapsed;
    });
    _timer?.cancel();
    _timer = Timer(
      _session != null ? _activePollInterval : _idlePollInterval,
      _poll,
    );
  }

  @override
  Widget build(BuildContext context) {
    final s = _session;
    if (s == null || !s.isActive) return const SizedBox.shrink();
    final activeSegment = s.activeSegment;

    return Material(
      color: Theme.of(context).colorScheme.primaryContainer,
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
        child: Row(
          children: [
            const Icon(Icons.watch, size: 20),
            const SizedBox(width: 8),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    activeSegment != null
                        ? '${s.exerciseName} · ${activeSegment.exerciseName}'
                        : s.exerciseName,
                    style: Theme.of(context).textTheme.labelLarge,
                    overflow: TextOverflow.ellipsis,
                  ),
                  Text(
                    _metricsLine(s, _elapsedTick),
                    style: Theme.of(context).textTheme.bodySmall,
                  ),
                ],
              ),
            ),
            Column(
              crossAxisAlignment: CrossAxisAlignment.end,
              children: [
                Text(
                  '${s.lastCalories}',
                  style: Theme.of(context)
                      .textTheme
                      .headlineSmall
                      ?.copyWith(fontWeight: FontWeight.bold),
                ),
                const Text('kcal', style: TextStyle(fontSize: 11)),
              ],
            ),
          ],
        ),
      ),
    );
  }

  static String _metricsLine(LiveWorkoutSession s, Duration elapsed) {
    final parts = <String>[_formatDuration(elapsed)];
    if (s.lastHeartRate != null) parts.add('♥ ${s.lastHeartRate}');
    if (s.isCardio && s.distanceMeters != null) {
      parts.add('${(s.distanceMeters! / 1000).toStringAsFixed(2)} km');
    }
    return parts.join('  ·  ');
  }

  static String _twoDigits(int n) => n.toString().padLeft(2, '0');

  static String _formatDuration(Duration d) {
    final h = d.inHours;
    final m = d.inMinutes.remainder(60);
    final s = d.inSeconds.remainder(60);
    return h > 0
        ? '$h:${_twoDigits(m)}:${_twoDigits(s)}'
        : '${_twoDigits(m)}:${_twoDigits(s)}';
  }
}
