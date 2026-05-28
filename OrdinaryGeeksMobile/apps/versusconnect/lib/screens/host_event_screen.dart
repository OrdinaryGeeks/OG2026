import 'package:flutter/material.dart';
import 'package:geolocator/geolocator.dart';
import 'package:provider/provider.dart';

import '../models/event.dart';
import '../models/geocode.dart';
import '../state/events_controller.dart';
import 'event_detail_screen.dart';

class HostEventScreen extends StatefulWidget {
  const HostEventScreen({super.key, this.seed});
  final Position? seed;

  @override
  State<HostEventScreen> createState() => _HostEventScreenState();
}

class _HostEventScreenState extends State<HostEventScreen> {
  final _formKey = GlobalKey<FormState>();
  final _title = TextEditingController();
  final _description = TextEditingController();
  final _venueName = TextEditingController();
  final _address = TextEditingController();
  final _maxPlayers = TextEditingController();
  int _gameType = 1; // Basketball default
  int _mode = 1; // Versus
  double? _latitude;
  double? _longitude;
  DateTime _startsAt = DateTime.now().add(const Duration(hours: 2));
  bool _busy = false;
  String? _error;
  bool _geocoding = false;

  @override
  void initState() {
    super.initState();
    if (widget.seed != null) {
      _latitude = widget.seed!.latitude;
      _longitude = widget.seed!.longitude;
    }
  }

  @override
  void dispose() {
    _title.dispose();
    _description.dispose();
    _venueName.dispose();
    _address.dispose();
    _maxPlayers.dispose();
    super.dispose();
  }

  Future<void> _useMyLocation() async {
    try {
      final pos = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(accuracy: LocationAccuracy.medium),
      );
      setState(() {
        _latitude = pos.latitude;
        _longitude = pos.longitude;
      });
    } catch (e) {
      setState(() => _error = e.toString());
    }
  }

  Future<void> _findFromAddress() async {
    final query = '${_venueName.text.trim()} ${_address.text.trim()}'.trim();
    if (query.length < 3) {
      setState(() => _error = 'Type a venue or address first (3+ chars).');
      return;
    }
    final controller = context.read<EventsController>();
    setState(() {
      _geocoding = true;
      _error = null;
    });
    try {
      final matches = await controller.geocode(query);
      if (!mounted) return;
      if (matches.isEmpty) {
        setState(() => _error = 'No matches. Try refining the address.');
        return;
      }
      final pick = matches.length == 1
          ? matches.single
          : await showModalBottomSheet<GeocodeMatch>(
              context: context,
              showDragHandle: true,
              builder: (_) => _GeocodePickerSheet(matches: matches),
            );
      if (pick == null) return;
      setState(() {
        _latitude = pick.latitude;
        _longitude = pick.longitude;
        // Only overwrite the address field if it was empty — preserve the
        // user's careful wording over Nominatim's verbose label.
        if (_address.text.trim().isEmpty) _address.text = pick.displayName;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _geocoding = false);
    }
  }

  Future<void> _pickStartsAt() async {
    final date = await showDatePicker(
      context: context,
      initialDate: _startsAt,
      firstDate: DateTime.now(),
      lastDate: DateTime.now().add(const Duration(days: 365)),
    );
    if (date == null || !mounted) return;
    final time = await showTimePicker(
      // ignore: use_build_context_synchronously
      context: context,
      initialTime: TimeOfDay.fromDateTime(_startsAt),
    );
    if (time == null) return;
    setState(() => _startsAt = DateTime(date.year, date.month, date.day, time.hour, time.minute));
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    if (_latitude == null || _longitude == null) {
      setState(() => _error = 'Pick a location (use my location, or enter coords).');
      return;
    }
    if (_startsAt.isBefore(DateTime.now())) {
      setState(() => _error = 'Start time must be in the future.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final detail = await context.read<EventsController>().create(
            title: _title.text.trim(),
            description: _description.text.trim().isEmpty ? null : _description.text.trim(),
            gameType: _gameType,
            mode: _mode,
            venueName: _venueName.text.trim().isEmpty ? null : _venueName.text.trim(),
            address: _address.text.trim().isEmpty ? null : _address.text.trim(),
            latitude: _latitude!,
            longitude: _longitude!,
            startsAt: _startsAt,
            maxPlayers: int.tryParse(_maxPlayers.text),
          );
      if (!mounted) return;
      Navigator.of(context).pushReplacement(MaterialPageRoute(
        builder: (_) => EventDetailScreen(eventId: detail.summary.eventId),
      ));
    } catch (e) {
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Host an event')),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              TextFormField(
                controller: _title,
                decoration: const InputDecoration(labelText: 'Title'),
                validator: (v) => v == null || v.trim().isEmpty ? 'Required' : null,
              ),
              const SizedBox(height: 8),
              TextFormField(
                controller: _description,
                decoration: const InputDecoration(labelText: 'Description'),
                maxLines: 3,
              ),
              const SizedBox(height: 8),
              DropdownButtonFormField<int>(
                initialValue: _gameType,
                decoration: const InputDecoration(labelText: 'Game'),
                items: kGameTypeLabel.entries
                    .map((e) => DropdownMenuItem(value: e.key, child: Text(e.value)))
                    .toList(),
                onChanged: (v) => setState(() => _gameType = v ?? _gameType),
              ),
              const SizedBox(height: 8),
              DropdownButtonFormField<int>(
                initialValue: _mode,
                decoration: const InputDecoration(labelText: 'Mode'),
                items: kEventModeLabel.entries
                    .map((e) => DropdownMenuItem(value: e.key, child: Text(e.value)))
                    .toList(),
                onChanged: (v) => setState(() => _mode = v ?? _mode),
              ),
              const SizedBox(height: 8),
              TextFormField(controller: _venueName, decoration: const InputDecoration(labelText: 'Venue')),
              const SizedBox(height: 8),
              Row(children: [
                Expanded(
                  child: TextFormField(
                    controller: _address,
                    decoration: const InputDecoration(
                      labelText: 'Address',
                      helperText: 'Type any address and tap Find to set the location.',
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                FilledButton.tonal(
                  onPressed: _geocoding ? null : _findFromAddress,
                  child: _geocoding
                      ? const SizedBox(
                          width: 16,
                          height: 16,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        )
                      : const Text('Find'),
                ),
              ]),
              const SizedBox(height: 8),
              Row(children: [
                Expanded(
                  child: Text(_latitude == null
                      ? 'No location set'
                      : 'Lat: ${_latitude!.toStringAsFixed(4)}, Lng: ${_longitude!.toStringAsFixed(4)}'),
                ),
                TextButton(onPressed: _useMyLocation, child: const Text('Use my location')),
              ]),
              const SizedBox(height: 8),
              Row(children: [
                Expanded(child: Text('Starts: ${_startsAt.toLocal()}')),
                TextButton(onPressed: _pickStartsAt, child: const Text('Pick time')),
              ]),
              const SizedBox(height: 8),
              TextFormField(
                controller: _maxPlayers,
                decoration: const InputDecoration(labelText: 'Max players (optional)'),
                keyboardType: TextInputType.number,
              ),
              const SizedBox(height: 16),
              if (_error != null) Text(_error!, style: const TextStyle(color: Colors.red)),
              FilledButton(
                onPressed: _busy ? null : _submit,
                child: Text(_busy ? 'Creating…' : 'Host event'),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _GeocodePickerSheet extends StatelessWidget {
  const _GeocodePickerSheet({required this.matches});
  final List<GeocodeMatch> matches;

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: ListView(
        shrinkWrap: true,
        children: [
          const Padding(
            padding: EdgeInsets.fromLTRB(16, 0, 16, 8),
            child: Text('Pick the right match', style: TextStyle(fontWeight: FontWeight.bold)),
          ),
          ...matches.map((m) => ListTile(
                title: Text(m.displayName),
                subtitle: Text(
                  '${m.latitude.toStringAsFixed(5)}, ${m.longitude.toStringAsFixed(5)}',
                ),
                onTap: () => Navigator.of(context).pop(m),
              )),
        ],
      ),
    );
  }
}
