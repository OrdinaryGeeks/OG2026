import 'dart:io';

import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';

import '../models/workout_session.dart';
import '../providers/app_provider.dart';
import '../services/database_service.dart';
import '../services/health_service.dart';

/// Settings + manual-sync screen for Samsung Health / Health Connect /
/// Apple HealthKit. On Android, Samsung Health auto-mirrors to Health
/// Connect on modern Galaxy devices, so the same path works for both.
class HealthSyncScreen extends StatefulWidget {
  const HealthSyncScreen({super.key});

  @override
  State<HealthSyncScreen> createState() => _HealthSyncScreenState();
}

class _HealthSyncScreenState extends State<HealthSyncScreen> {
  final _service = HealthService.instance;
  final _db = DatabaseService();

  HealthSdkStatus? _status;
  bool _authorized = false;
  bool _busy = false;
  DateTime? _lastSync;
  String? _statusMessage;
  DailyHealthSummary? _todaySummary;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  Future<void> _refresh() async {
    setState(() => _busy = true);
    final status = await _service.getSdkStatus();
    final last = await _db.getLastHealthSync('workouts');
    _todaySummary = await _service.fetchDailySummary(DateTime.now());
    if (mounted) {
      setState(() {
        _status = status;
        _lastSync = last;
        _busy = false;
      });
    }
  }

  Future<void> _connect() async {
    setState(() {
      _busy = true;
      _statusMessage = null;
    });
    final ok = await _service.requestAuthorization();
    if (mounted) {
      setState(() {
        _authorized = ok;
        _busy = false;
        _statusMessage = ok
            ? 'Permission granted. You can sync workouts now.'
            : 'Permission was denied. Open your phone Settings to grant access.';
      });
    }
  }

  Future<void> _installHealthConnect() async {
    await _service.installHealthConnect();
    await _refresh();
  }

  Future<void> _syncNow() async {
    setState(() {
      _busy = true;
      _statusMessage = null;
    });
    final provider = context.read<AppProvider>();

    // Group all imported workouts under one auto-named session per sync.
    final session = WorkoutSession(
      id: const Uuid().v4(),
      date: AppProvider.fmtDate(DateTime.now()),
      name: 'Synced from watch',
    );
    await provider.addSession(session);

    final added = await _service.syncWorkoutsSinceLastSync(
      db: _db,
      sessionId: session.id,
    );
    if (added == 0) {
      // Keep things tidy: drop the empty session if nothing came in.
      await provider.deleteSession(session.id);
    } else {
      // Reload so the home screen reflects newly imported items.
      await provider.reload();
    }
    final last = await _db.getLastHealthSync('workouts');
    if (mounted) {
      setState(() {
        _lastSync = last;
        _busy = false;
        _statusMessage = added == 0
            ? 'No new workouts found.'
            : 'Imported $added workout${added == 1 ? "" : "s"} from your watch.';
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Scaffold(
      appBar: AppBar(title: const Text('Health & Watch Sync')),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Card(
            color: cs.primaryContainer.withOpacity(0.4),
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Icon(Icons.watch, color: cs.primary, size: 28),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Text(
                          Platform.isIOS
                              ? 'Apple HealthKit'
                              : 'Samsung Health / Health Connect',
                          style: const TextStyle(
                              fontWeight: FontWeight.bold,
                              fontSize: 16),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 8),
                  Text(
                    Platform.isIOS
                        ? 'Pull workouts and heart-rate data from any device that writes to Apple Health.'
                        : 'Pulls workouts and heart-rate data from your Samsung Watch / Galaxy Fit. On modern Galaxy devices, Samsung Health automatically mirrors to Health Connect.',
                    style: const TextStyle(fontSize: 13),
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),

          // Status row
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Status',
                      style: Theme.of(context).textTheme.titleSmall),
                  const SizedBox(height: 8),
                  _statusRow(),
                  if (_lastSync != null) ...[
                    const SizedBox(height: 6),
                    Row(
                      children: [
                        const Icon(Icons.history, size: 16),
                        const SizedBox(width: 6),
                        Text(
                            'Last sync: ${DateFormat('MMM d, h:mm a').format(_lastSync!)}',
                            style: const TextStyle(fontSize: 13)),
                      ],
                    ),
                  ],
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),

          // Today's summary from health source
          if (_todaySummary != null && !_todaySummary!.isEmpty) ...[
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text("Today on your wearable",
                        style: Theme.of(context).textTheme.titleSmall),
                    const SizedBox(height: 12),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceAround,
                      children: [
                        if (_todaySummary!.steps != null)
                          _summaryTile(
                              icon: Icons.directions_walk,
                              value: '${_todaySummary!.steps}',
                              label: 'steps'),
                        if (_todaySummary!.activeCalories != null)
                          _summaryTile(
                              icon: Icons.local_fire_department,
                              value: '${_todaySummary!.activeCalories}',
                              label: 'kcal active'),
                        if (_todaySummary!.distanceKm != null)
                          _summaryTile(
                              icon: Icons.straighten,
                              value:
                                  _todaySummary!.distanceKm!.toStringAsFixed(2),
                              label: 'km'),
                      ],
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
          ],

          // Action buttons
          if (_status == HealthSdkStatus.notInstalled ||
              _status == HealthSdkStatus.updateRequired)
            FilledButton.icon(
              onPressed: _busy ? null : _installHealthConnect,
              icon: const Icon(Icons.download),
              label: Text(_status == HealthSdkStatus.updateRequired
                  ? 'Update Health Connect'
                  : 'Install Health Connect'),
              style: FilledButton.styleFrom(
                  minimumSize: const Size(double.infinity, 48)),
            )
          else if (_status == HealthSdkStatus.available) ...[
            FilledButton.icon(
              onPressed: _busy ? null : _connect,
              icon: const Icon(Icons.lock_open),
              label: Text(_authorized
                  ? 'Re-check Permissions'
                  : 'Grant Permissions'),
              style: FilledButton.styleFrom(
                  minimumSize: const Size(double.infinity, 48)),
            ),
            const SizedBox(height: 8),
            FilledButton.icon(
              onPressed: _busy ? null : _syncNow,
              icon: _busy
                  ? const SizedBox(
                      width: 16,
                      height: 16,
                      child: CircularProgressIndicator(
                          strokeWidth: 2, color: Colors.white))
                  : const Icon(Icons.sync),
              label: const Text('Sync Workouts Now'),
              style: FilledButton.styleFrom(
                  backgroundColor: cs.secondary,
                  foregroundColor: cs.onSecondary,
                  minimumSize: const Size(double.infinity, 48)),
            ),
          ] else if (_status == HealthSdkStatus.unsupported)
            const Card(
              child: Padding(
                padding: EdgeInsets.all(16),
                child: Text(
                  'Health data sync is only available on Android (Samsung Health / Health Connect) and iOS (HealthKit).',
                ),
              ),
            ),

          if (_statusMessage != null) ...[
            const SizedBox(height: 16),
            Card(
              color: cs.secondaryContainer,
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: Row(
                  children: [
                    Icon(Icons.info_outline,
                        color: cs.onSecondaryContainer, size: 20),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(_statusMessage!,
                          style: TextStyle(
                              color: cs.onSecondaryContainer)),
                    ),
                  ],
                ),
              ),
            ),
          ],

          const SizedBox(height: 24),
          // Help text
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 8),
            child: Text(
              Platform.isAndroid
                  ? 'Tip: open Samsung Health → Settings → Health Connect to confirm '
                      'that workouts and heart-rate data are being shared.'
                  : 'Tip: in iOS Settings → Health → Data Access & Devices, '
                      'confirm Transformative Life is allowed to read workout data.',
              style: TextStyle(
                  fontSize: 12,
                  color: cs.onSurfaceVariant,
                  fontStyle: FontStyle.italic),
            ),
          ),
        ],
      ),
    );
  }

  Widget _statusRow() {
    final cs = Theme.of(context).colorScheme;
    IconData icon;
    String label;
    Color color;
    switch (_status) {
      case HealthSdkStatus.available:
        icon = Icons.check_circle;
        label = 'Health data is available';
        color = Colors.green.shade700;
        break;
      case HealthSdkStatus.notInstalled:
        icon = Icons.error_outline;
        label = 'Health Connect is not installed';
        color = cs.error;
        break;
      case HealthSdkStatus.updateRequired:
        icon = Icons.system_update;
        label = 'Health Connect needs an update';
        color = Colors.orange;
        break;
      case HealthSdkStatus.unsupported:
        icon = Icons.block;
        label = 'Not supported on this platform';
        color = cs.onSurfaceVariant;
        break;
      case null:
        icon = Icons.refresh;
        label = 'Checking…';
        color = cs.onSurfaceVariant;
    }
    return Row(
      children: [
        Icon(icon, color: color, size: 20),
        const SizedBox(width: 8),
        Expanded(child: Text(label)),
      ],
    );
  }

  Widget _summaryTile(
      {required IconData icon, required String value, required String label}) {
    final cs = Theme.of(context).colorScheme;
    return Column(
      children: [
        Icon(icon, color: cs.primary, size: 22),
        const SizedBox(height: 4),
        Text(value,
            style: const TextStyle(
                fontWeight: FontWeight.bold, fontSize: 18)),
        Text(label,
            style: TextStyle(fontSize: 11, color: cs.onSurfaceVariant)),
      ],
    );
  }
}
