import 'package:flutter/material.dart';
import 'package:geolocator/geolocator.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import '../models/event.dart';
import '../state/events_controller.dart';
import 'event_detail_screen.dart';
import 'host_event_screen.dart';

class NearbyScreen extends StatefulWidget {
  const NearbyScreen({super.key});

  @override
  State<NearbyScreen> createState() => _NearbyScreenState();
}

class _NearbyScreenState extends State<NearbyScreen> {
  Position? _position;
  double _radiusKm = 25;
  int _days = 14;
  int? _gameType;
  bool _locating = false;
  String? _locationError;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _locate());
  }

  Future<void> _locate() async {
    setState(() {
      _locating = true;
      _locationError = null;
    });
    try {
      final serviceOn = await Geolocator.isLocationServiceEnabled();
      if (!serviceOn) {
        setState(() => _locationError = 'Turn on location services to find events near you.');
        return;
      }
      var perm = await Geolocator.checkPermission();
      if (perm == LocationPermission.denied) perm = await Geolocator.requestPermission();
      if (perm == LocationPermission.denied || perm == LocationPermission.deniedForever) {
        setState(() => _locationError = 'Location permission denied.');
        return;
      }
      final pos = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(accuracy: LocationAccuracy.medium),
      );
      _position = pos;
      await _reload();
    } catch (e) {
      setState(() => _locationError = e.toString());
    } finally {
      if (mounted) setState(() => _locating = false);
    }
  }

  Future<void> _reload() async {
    if (_position == null) return;
    await context.read<EventsController>().loadNearby(
          latitude: _position!.latitude,
          longitude: _position!.longitude,
          radiusKm: _radiusKm,
          days: _days,
          gameType: _gameType,
        );
  }

  @override
  Widget build(BuildContext context) {
    final events = context.watch<EventsController>();
    return Scaffold(
      appBar: AppBar(
        title: const Text('Nearby'),
        actions: [
          IconButton(
            tooltip: 'Refresh',
            onPressed: events.busy ? null : _reload,
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () {
          Navigator.of(context).push(MaterialPageRoute(
            builder: (_) => HostEventScreen(seed: _position),
          ));
        },
        icon: const Icon(Icons.add),
        label: const Text('Host'),
      ),
      body: RefreshIndicator(
        onRefresh: _reload,
        child: ListView(
          padding: const EdgeInsets.all(12),
          children: [
            if (_locating) const LinearProgressIndicator(),
            if (_locationError != null)
              Card(
                color: Colors.red.shade50,
                child: Padding(
                  padding: const EdgeInsets.all(12),
                  child: Row(children: [
                    const Icon(Icons.error_outline, color: Colors.red),
                    const SizedBox(width: 8),
                    Expanded(child: Text(_locationError!)),
                    TextButton(onPressed: _locate, child: const Text('Retry')),
                  ]),
                ),
              ),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Radius: ${_radiusKm.toStringAsFixed(0)} km'),
                    Slider(
                      min: 1,
                      max: 100,
                      divisions: 99,
                      value: _radiusKm,
                      onChanged: (v) => setState(() => _radiusKm = v),
                      onChangeEnd: (_) => _reload(),
                    ),
                    Text('Days ahead: $_days'),
                    Slider(
                      min: 1,
                      max: 60,
                      divisions: 59,
                      value: _days.toDouble(),
                      onChanged: (v) => setState(() => _days = v.toInt()),
                      onChangeEnd: (_) => _reload(),
                    ),
                    SizedBox(
                      height: 36,
                      child: ListView(
                        scrollDirection: Axis.horizontal,
                        children: [
                          _GameChip(
                            label: 'All',
                            selected: _gameType == null,
                            onTap: () {
                              setState(() => _gameType = null);
                              _reload();
                            },
                          ),
                          ...kGameTypeLabel.entries.map((e) => _GameChip(
                                label: e.value,
                                selected: _gameType == e.key,
                                onTap: () {
                                  setState(() => _gameType = e.key);
                                  _reload();
                                },
                              )),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
            if (events.busy) const Padding(padding: EdgeInsets.all(16), child: LinearProgressIndicator()),
            if (events.error != null)
              Card(
                color: Colors.red.shade50,
                child: Padding(padding: const EdgeInsets.all(12), child: Text(events.error!)),
              ),
            if (!events.busy && events.nearby.isEmpty && _position != null)
              const Padding(
                padding: EdgeInsets.all(16),
                child: Center(child: Text('No events here yet. Be the first — hit Host below.')),
              ),
            ...events.nearby.map((e) => _EventCard(event: e)),
          ],
        ),
      ),
    );
  }
}

class _GameChip extends StatelessWidget {
  const _GameChip({required this.label, required this.selected, required this.onTap});
  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.only(right: 6),
        child: ChoiceChip(label: Text(label), selected: selected, onSelected: (_) => onTap()),
      );
}

class _EventCard extends StatelessWidget {
  const _EventCard({required this.event});
  final EventSummary event;

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat.yMMMd().add_jm();
    return Card(
      child: ListTile(
        title: Text(event.title),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('${kGameTypeLabel[event.gameType] ?? 'Other'}'
                '${event.gameLabel != null ? ' · ${event.gameLabel}' : ''} · '
                '${kEventModeLabel[event.mode] ?? ''}'),
            Text(fmt.format(event.startsAt.toLocal())),
            if (event.venueName != null) Text(event.venueName!),
            Text('${event.goingCount} going'
                '${event.maxPlayers != null ? ' / ${event.maxPlayers}' : ''} · '
                '${event.distanceKm.toStringAsFixed(1)} km'),
          ],
        ),
        isThreeLine: true,
        trailing: const Icon(Icons.chevron_right),
        onTap: () {
          Navigator.of(context).push(MaterialPageRoute(
            builder: (_) => EventDetailScreen(eventId: event.eventId),
          ));
        },
      ),
    );
  }
}
