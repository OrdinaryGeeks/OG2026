import 'package:flutter/material.dart';
import 'package:geolocator/geolocator.dart';
import '../models/canvas_models.dart';
import '../services/api_service.dart';
import '../services/pending_checkin_queue.dart';

class CheckInScreen extends StatefulWidget {
  const CheckInScreen({super.key, required this.api});
  final ApiService api;

  @override
  State<CheckInScreen> createState() => _CheckInScreenState();
}

class _CheckInScreenState extends State<CheckInScreen> {
  Position? _pos;
  String? _error;
  bool _busy = false;
  String? _groupId;
  final _notes = TextEditingController();
  List<Group> _groups = [];

  @override
  void initState() {
    super.initState();
    _capture();
    _loadGroups();
  }

  Future<void> _loadGroups() async {
    try {
      _groups = await widget.api.listGroups(onlyMine: true);
      if (mounted) setState(() {});
    } catch (_) {}
  }

  Future<void> _capture() async {
    setState(() { _error = null; _pos = null; });
    try {
      var perm = await Geolocator.checkPermission();
      if (perm == LocationPermission.denied) perm = await Geolocator.requestPermission();
      if (perm == LocationPermission.deniedForever) {
        setState(() => _error = 'Location permission denied permanently.');
        return;
      }
      final pos = await Geolocator.getCurrentPosition();
      if (mounted) setState(() => _pos = pos);
    } catch (e) {
      if (mounted) setState(() => _error = e.toString());
    }
  }

  Future<void> _submit() async {
    if (_pos == null) return;
    setState(() => _busy = true);

    // Queue first, send second. Field check-ins commonly happen in spots
    // with patchy signal; persisting before we touch the network means a
    // failed POST doesn't lose the capture.
    final now = DateTime.now();
    final pending = PendingCheckIn(
      id: '',
      groupId: _groupId,
      latitude: _pos!.latitude,
      longitude: _pos!.longitude,
      notes: _notes.text.trim(),
      capturedAt: now,
      queuedAt: now,
    );

    String? queueId;
    try {
      queueId = await PendingCheckInQueue.instance.enqueue(pending);
    } catch (e) {
      if (mounted) {
        setState(() {
          _error = 'Could not save locally: $e';
          _busy = false;
        });
      }
      return;
    }

    try {
      await widget.api.createCheckIn(
        groupId: pending.groupId,
        latitude: pending.latitude,
        longitude: pending.longitude,
        notes: pending.notes,
      );
      await PendingCheckInQueue.instance.remove(queueId);
      if (mounted) Navigator.of(context).pop(true);
    } catch (e) {
      if (mounted) {
        setState(() {
          _error = 'Saved offline — retry from the Upload button. '
              '${e.toString().replaceFirst('Exception: ', '')}';
        });
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Check in here')),
      body: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (_error != null) Padding(
              padding: const EdgeInsets.only(bottom: 12),
              child: Text(_error!, style: const TextStyle(color: Colors.red)),
            ),
            if (_pos == null)
              const Padding(
                padding: EdgeInsets.symmetric(vertical: 32),
                child: Center(child: CircularProgressIndicator()),
              )
            else ...[
              Card(
                child: ListTile(
                  leading: const Icon(Icons.place),
                  title: Text('${_pos!.latitude.toStringAsFixed(6)}, ${_pos!.longitude.toStringAsFixed(6)}'),
                  subtitle: Text('Accuracy ±${_pos!.accuracy.toStringAsFixed(0)} m'),
                  trailing: IconButton(icon: const Icon(Icons.refresh), onPressed: _capture),
                ),
              ),
              const SizedBox(height: 8),
              DropdownButtonFormField<String?>(
                value: _groupId,
                decoration: const InputDecoration(labelText: 'Group (optional)'),
                items: [
                  const DropdownMenuItem(value: null, child: Text('No group')),
                  ..._groups.map((g) => DropdownMenuItem(value: g.id, child: Text(g.name))),
                ],
                onChanged: (v) => setState(() => _groupId = v),
              ),
              TextField(
                controller: _notes,
                decoration: const InputDecoration(labelText: 'Notes'),
                maxLines: 3,
              ),
              const SizedBox(height: 16),
              FilledButton.icon(
                onPressed: _busy ? null : _submit,
                icon: const Icon(Icons.check),
                label: const Text('Save check-in'),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
