import 'dart:async';
import 'dart:math' as math;
import 'dart:ui';

import 'package:flutter/material.dart';
import 'package:geolocator/geolocator.dart';
import 'package:flutter_tts/flutter_tts.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';
import 'package:wakelock_plus/wakelock_plus.dart';

import '../models/exercise_entry.dart';
import '../providers/app_provider.dart';

/// Outdoor GPS run screen.
///
/// Distance: Haversine formula on consecutive GPS coordinates.
/// Speed: rolling average of last 5 readings (m/s → km/h or mph).
/// Calories: Keytel et al. (2005) heart-rate based formula.
///   Male:   C/min = (-55.0969 + 0.6309×HR + 0.1988×W + 0.2017×Age) / 4.184
///   Female: C/min = (-20.4022 + 0.4472×HR + 0.1263×W + 0.074×Age)  / 4.184
/// When HR is unknown, MET-based approximation is used:
///   MET ≈ 3.5 + 0.5 × speed_kmh  (conservative running estimate)
///   C/min = MET × weightKg / 60
class OutdoorRunScreen extends StatefulWidget {
  const OutdoorRunScreen({
    super.key,
    required this.sessionId,
    required this.exerciseName,
    required this.date,
    this.weightKg = 70.0,
    this.ageYears = 30,
    this.isMale = true,
  });

  final String sessionId;
  final String exerciseName;
  final String date;
  final double weightKg;
  final int ageYears;
  final bool isMale;

  @override
  State<OutdoorRunScreen> createState() => _OutdoorRunScreenState();
}

class _OutdoorRunScreenState extends State<OutdoorRunScreen>
    with WidgetsBindingObserver {
  final _tts = FlutterTts();
  Timer? _ticker;
  Timer? _voiceTimer;

  bool _running = false;
  bool _paused = false;
  Duration _elapsed = Duration.zero;

  final List<GpsPoint> _route = [];
  double _distanceM = 0; // metres
  double _currentSpeedMs = 0; // m/s
  final List<double> _recentSpeeds = []; // for rolling avg
  double _calories = 0;

  // HR placeholder – could be expanded with heart-rate monitor later
  final int? _heartRateBpm = null;

  StreamSubscription<Position>? _posSub;

  String get _distLabel {
    final units = _distanceUnit;
    if (units == 'km') {
      return '${(_distanceM / 1000).toStringAsFixed(2)} km';
    } else if (units == 'mi') {
      return '${(_distanceM / 1609.344).toStringAsFixed(2)} mi';
    } else {
      return '${_distanceM.toStringAsFixed(0)} m';
    }
  }

  String get _speedLabel {
    final units = _distanceUnit;
    if (units == 'km') {
      return '${(_currentSpeedMs * 3.6).toStringAsFixed(1)} km/h';
    } else if (units == 'mi') {
      return '${(_currentSpeedMs * 2.23694).toStringAsFixed(1)} mph';
    }
    return '${_currentSpeedMs.toStringAsFixed(1)} m/s';
  }

  String get _distanceUnit =>
      context.read<AppProvider>().unitSettings.distanceUnit;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _initTts();
  }

  Future<void> _initTts() async {
    await _tts.setLanguage('en-US');
    await _tts.setSpeechRate(0.5);
    await _tts.setVolume(1.0);
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _ticker?.cancel();
    _voiceTimer?.cancel();
    _posSub?.cancel();
    _tts.stop();
    WakelockPlus.disable();
    super.dispose();
  }

  // ── GPS ───────────────────────────────────────────────────────────────────

  Future<bool> _requestPermission() async {
    bool serviceEnabled = await Geolocator.isLocationServiceEnabled();
    if (!serviceEnabled) {
      _showError('Location services are disabled. Please enable them.');
      return false;
    }
    LocationPermission permission = await Geolocator.checkPermission();
    if (permission == LocationPermission.denied) {
      permission = await Geolocator.requestPermission();
      if (permission == LocationPermission.denied) {
        _showError('Location permission denied.');
        return false;
      }
    }
    if (permission == LocationPermission.deniedForever) {
      _showError(
          'Location permission permanently denied. Enable it in Settings.');
      return false;
    }
    return true;
  }

  void _showError(String msg) {
    if (mounted) {
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(msg)));
    }
  }

  void _startGps() {
    const settings = LocationSettings(
      accuracy: LocationAccuracy.bestForNavigation,
      distanceFilter: 5, // metres – avoid jitter
    );
    _posSub = Geolocator.getPositionStream(locationSettings: settings)
        .listen(_onPosition);
  }

  void _onPosition(Position pos) {
    if (!_running || _paused) return;
    final point = GpsPoint(
      lat: pos.latitude,
      lng: pos.longitude,
      timestamp: DateTime.now(),
      altitudeM: pos.altitude,
    );

    if (_route.isNotEmpty) {
      final prev = _route.last;
      final d = _haversine(prev.lat, prev.lng, point.lat, point.lng);
      _distanceM += d;

      // Speed: use position speed if available, else derive from delta
      final rawSpeed = pos.speed > 0 ? pos.speed : 0.0;
      _recentSpeeds.add(rawSpeed);
      if (_recentSpeeds.length > 5) _recentSpeeds.removeAt(0);
      _currentSpeedMs =
          _recentSpeeds.fold(0.0, (a, b) => a + b) / _recentSpeeds.length;
    }

    _route.add(point);
    _updateCalories();
    setState(() {});
  }

  /// Haversine formula → distance in metres between two lat/lng points.
  double _haversine(double lat1, double lon1, double lat2, double lon2) {
    const r = 6371000.0; // earth radius metres
    final dLat = _deg2rad(lat2 - lat1);
    final dLon = _deg2rad(lon2 - lon1);
    final a = math.sin(dLat / 2) * math.sin(dLat / 2) +
        math.cos(_deg2rad(lat1)) *
            math.cos(_deg2rad(lat2)) *
            math.sin(dLon / 2) *
            math.sin(dLon / 2);
    final c = 2 * math.atan2(math.sqrt(a), math.sqrt(1 - a));
    return r * c;
  }

  double _deg2rad(double deg) => deg * math.pi / 180;

  /// Keytel et al. (2005) heart-rate calorie formula.
  /// Falls back to MET-based estimate when HR unavailable.
  void _updateCalories() {
    if (_elapsed.inSeconds == 0) return;
    final minutes = _elapsed.inSeconds / 60.0;
    final hr = _heartRateBpm;
    final w = widget.weightKg;
    final age = widget.ageYears.toDouble();

    double calPerMin;
    if (hr != null) {
      if (widget.isMale) {
        calPerMin = (-55.0969 + 0.6309 * hr + 0.1988 * w + 0.2017 * age) /
            4.184;
      } else {
        calPerMin =
            (-20.4022 + 0.4472 * hr + 0.1263 * w + 0.074 * age) / 4.184;
      }
    } else {
      // MET estimate: base 8 MET for running, scaled by speed
      final speedKmh = _currentSpeedMs * 3.6;
      final met = speedKmh < 1 ? 1.5 : (3.5 + 0.8 * speedKmh).clamp(3.5, 20.0);
      calPerMin = met * w / 60.0;
    }
    _calories = (calPerMin * minutes).clamp(0, double.infinity);
  }

  // ── Controls ──────────────────────────────────────────────────────────────

  Future<void> _start() async {
    final ok = await _requestPermission();
    if (!ok) return;
    WakelockPlus.enable();
    setState(() {
      _running = true;
      _paused = false;
    });
    _startGps();
    _startTicker();
    _startVoiceTimer();
    await _tts.speak('Run started. Good luck!');
  }

  void _pause() {
    setState(() => _paused = true);
    _ticker?.cancel();
    _voiceTimer?.cancel();
    _tts.speak('Run paused.');
  }

  void _resume() {
    setState(() => _paused = false);
    _startTicker();
    _startVoiceTimer();
    _tts.speak('Resuming run.');
  }

  void _startTicker() {
    _ticker = Timer.periodic(const Duration(seconds: 1), (_) {
      if (!_paused) {
        setState(() => _elapsed += const Duration(seconds: 1));
        _updateCalories();
      }
    });
  }

  void _startVoiceTimer() {
    _voiceTimer =
        Timer.periodic(const Duration(minutes: 1), (_) => _voiceUpdate());
  }

  void _voiceUpdate() {
    if (!_running || _paused) return;
    final mins = _elapsed.inMinutes;
    final dist = _distLabel;
    final speed = _speedLabel;
    final cal = _calories.round();
    final msg =
        '$mins minutes. Distance: $dist. Current pace: $speed. Calories burned: $cal.';
    _tts.speak(msg);
  }

  Future<void> _finish() async {
    _ticker?.cancel();
    _voiceTimer?.cancel();
    _posSub?.cancel();
    WakelockPlus.disable();

    final provider = context.read<AppProvider>();
    final distUnit = _distanceUnit;
    double distanceInUnit;
    if (distUnit == 'km') {
      distanceInUnit = _distanceM / 1000;
    } else if (distUnit == 'mi') {
      distanceInUnit = _distanceM / 1609.344;
    } else {
      distanceInUnit = _distanceM;
    }

    final entry = ExerciseEntry(
      id: const Uuid().v4(),
      sessionId: widget.sessionId,
      date: widget.date,
      workoutType: 'cardio',
      name: widget.exerciseName,
      duration: _elapsed.inSeconds / 60.0,
      distance: double.parse(distanceInUnit.toStringAsFixed(3)),
      caloriesBurned: _calories.round(),
      isOutdoorRun: true,
      gpsRoute: _route,
    );

    await provider.addExercise(entry);

    final finalMsg =
        'Run complete! ${_distLabel} in ${_elapsed.inMinutes} minutes. '
        '${_calories.round()} calories burned. Great work!';
    await _tts.speak(finalMsg);

    if (mounted) Navigator.pop(context, entry);
  }

  // ── UI ────────────────────────────────────────────────────────────────────

  String _formatDuration(Duration d) {
    final h = d.inHours;
    final m = d.inMinutes.remainder(60).toString().padLeft(2, '0');
    final s = d.inSeconds.remainder(60).toString().padLeft(2, '0');
    return h > 0 ? '$h:$m:$s' : '$m:$s';
  }

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;

    return Scaffold(
      backgroundColor: cs.surface,
      appBar: AppBar(
        title: Text(widget.exerciseName),
        centerTitle: true,
        actions: [
          if (_running)
            TextButton(
              onPressed: _confirmFinish,
              child: const Text('Finish',
                  style: TextStyle(fontWeight: FontWeight.bold)),
            ),
        ],
      ),
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            children: [
              // ── Timer ──────────────────────────────────────────────────────
              Container(
                padding: const EdgeInsets.symmetric(
                    vertical: 24, horizontal: 32),
                decoration: BoxDecoration(
                  color: cs.primaryContainer,
                  borderRadius: BorderRadius.circular(24),
                ),
                child: Column(
                  children: [
                    Text(
                      _formatDuration(_elapsed),
                      style: Theme.of(context)
                          .textTheme
                          .displayLarge
                          ?.copyWith(
                            color: cs.onPrimaryContainer,
                            fontWeight: FontWeight.bold,
                            fontFeatures: const [FontFeature.tabularFigures()],
                          ),
                    ),
                    Text('elapsed',
                        style: TextStyle(color: cs.onPrimaryContainer)),
                  ],
                ),
              ),
              const SizedBox(height: 24),

              // ── Stats grid ────────────────────────────────────────────────
              Row(
                children: [
                  Expanded(
                    child: _StatBox(
                      label: 'Distance',
                      value: _distLabel,
                      icon: Icons.straighten,
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: _StatBox(
                      label: 'Speed',
                      value: _speedLabel,
                      icon: Icons.speed,
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: _StatBox(
                      label: 'Calories',
                      value: '${_calories.round()} kcal',
                      icon: Icons.local_fire_department,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              Row(
                children: [
                  Expanded(
                    child: _StatBox(
                      label: 'GPS Points',
                      value: '${_route.length}',
                      icon: Icons.location_on,
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: _StatBox(
                      label: 'Status',
                      value: !_running
                          ? 'Ready'
                          : _paused
                              ? 'Paused'
                              : 'Running',
                      icon: _paused
                          ? Icons.pause_circle
                          : Icons.play_circle,
                      highlight: _running && !_paused,
                    ),
                  ),
                ],
              ),
              const Spacer(),

              // ── Controls ──────────────────────────────────────────────────
              if (!_running)
                FilledButton.icon(
                  onPressed: _start,
                  icon: const Icon(Icons.play_arrow, size: 28),
                  label: const Text('Start Run'),
                  style: FilledButton.styleFrom(
                    minimumSize: const Size(double.infinity, 56),
                    textStyle: const TextStyle(
                        fontSize: 18, fontWeight: FontWeight.bold),
                  ),
                )
              else
                Row(
                  children: [
                    Expanded(
                      child: _paused
                          ? FilledButton.icon(
                              onPressed: _resume,
                              icon: const Icon(Icons.play_arrow),
                              label: const Text('Resume'),
                              style: FilledButton.styleFrom(
                                  minimumSize:
                                      const Size(double.infinity, 52)),
                            )
                          : OutlinedButton.icon(
                              onPressed: _pause,
                              icon: const Icon(Icons.pause),
                              label: const Text('Pause'),
                              style: OutlinedButton.styleFrom(
                                  minimumSize:
                                      const Size(double.infinity, 52)),
                            ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: FilledButton.icon(
                        onPressed: _confirmFinish,
                        icon: const Icon(Icons.stop),
                        label: const Text('Finish'),
                        style: FilledButton.styleFrom(
                          backgroundColor: cs.error,
                          foregroundColor: cs.onError,
                          minimumSize: const Size(double.infinity, 52),
                        ),
                      ),
                    ),
                  ],
                ),
              const SizedBox(height: 16),
              Text(
                'Voice prompts every minute  •  Screen stays on',
                style: TextStyle(
                    fontSize: 11, color: cs.onSurfaceVariant),
                textAlign: TextAlign.center,
              ),
            ],
          ),
        ),
      ),
    );
  }

  Future<void> _confirmFinish() async {
    if (!_running) return;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Finish Run?'),
        content: Text(
            'Save this run?\n\n'
            '${_distLabel}  •  ${_formatDuration(_elapsed)}\n'
            '${_calories.round()} calories'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: const Text('Keep going')),
          FilledButton(
              onPressed: () => Navigator.pop(ctx, true),
              child: const Text('Save & Finish')),
        ],
      ),
    );
    if (confirmed == true) await _finish();
  }
}

class _StatBox extends StatelessWidget {
  const _StatBox({
    required this.label,
    required this.value,
    required this.icon,
    this.highlight = false,
  });
  final String label;
  final String value;
  final IconData icon;
  final bool highlight;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 8),
      decoration: BoxDecoration(
        color: highlight
            ? cs.secondaryContainer
            : cs.surfaceContainerHighest,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Column(
        children: [
          Icon(icon,
              size: 20,
              color: highlight
                  ? cs.onSecondaryContainer
                  : cs.onSurfaceVariant),
          const SizedBox(height: 4),
          Text(
            value,
            style: TextStyle(
              fontWeight: FontWeight.bold,
              fontSize: 13,
              color: highlight
                  ? cs.onSecondaryContainer
                  : cs.onSurface,
            ),
            textAlign: TextAlign.center,
          ),
          Text(
            label,
            style: TextStyle(
                fontSize: 10,
                color: highlight
                    ? cs.onSecondaryContainer
                    : cs.onSurfaceVariant),
          ),
        ],
      ),
    );
  }
}
