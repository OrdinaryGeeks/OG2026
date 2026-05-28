import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:geolocator/geolocator.dart';
import 'package:latlong2/latlong.dart';
import 'package:provider/provider.dart';

import '../models/event.dart';
import '../state/events_controller.dart';
import 'event_detail_screen.dart';

class MapScreen extends StatefulWidget {
  const MapScreen({super.key});

  @override
  State<MapScreen> createState() => _MapScreenState();
}

class _MapScreenState extends State<MapScreen> {
  final MapController _controller = MapController();
  LatLng _center = const LatLng(40.7128, -74.0060); // NYC fallback
  bool _located = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _initLocation());
  }

  Future<void> _initLocation() async {
    // Capture the controller before the first await so we don't reach
    // through BuildContext after an async gap.
    final eventsCtrl = context.read<EventsController>();
    try {
      final perm = await Geolocator.checkPermission();
      // Permission flow happens on the Nearby tab; here we just consume
      // whatever we're already granted and fall back to a default if not.
      if (perm == LocationPermission.always || perm == LocationPermission.whileInUse) {
        final pos = await Geolocator.getCurrentPosition(
          locationSettings: const LocationSettings(accuracy: LocationAccuracy.medium),
        );
        if (!mounted) return;
        _center = LatLng(pos.latitude, pos.longitude);
        setState(() => _located = true);
        _controller.move(_center, 12);
        await eventsCtrl.loadNearby(
          latitude: pos.latitude,
          longitude: pos.longitude,
          radiusKm: 50,
          days: 30,
        );
      }
    } catch (_) {
      // Ignore — map still works with the default center.
    }
  }

  @override
  Widget build(BuildContext context) {
    final events = context.watch<EventsController>().nearby;
    return Scaffold(
      appBar: AppBar(title: const Text('Map')),
      body: FlutterMap(
        mapController: _controller,
        options: MapOptions(initialCenter: _center, initialZoom: 11),
        children: [
          TileLayer(
            urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
            userAgentPackageName: 'com.ordinarygeeks.versusconnect',
          ),
          if (_located)
            MarkerLayer(markers: [
              Marker(
                point: _center,
                width: 24,
                height: 24,
                child: const Icon(Icons.my_location, color: Colors.blue),
              ),
            ]),
          MarkerLayer(
            markers: events
                .map((e) => Marker(
                      point: LatLng(e.latitude, e.longitude),
                      width: 110,
                      height: 60,
                      alignment: Alignment.topCenter,
                      child: _PinForEvent(event: e),
                    ))
                .toList(),
          ),
        ],
      ),
    );
  }
}

class _PinForEvent extends StatelessWidget {
  const _PinForEvent({required this.event});
  final EventSummary event;

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: () {
        Navigator.of(context).push(MaterialPageRoute(
          builder: (_) => EventDetailScreen(eventId: event.eventId),
        ));
      },
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Material(
            color: Theme.of(context).colorScheme.primary,
            shape: const StadiumBorder(),
            elevation: 4,
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
              child: Text(
                event.title.length > 14 ? '${event.title.substring(0, 14)}…' : event.title,
                style: const TextStyle(color: Colors.white, fontSize: 12),
              ),
            ),
          ),
          Icon(Icons.location_on, color: Theme.of(context).colorScheme.primary, size: 28),
        ],
      ),
    );
  }
}
