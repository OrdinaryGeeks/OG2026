import 'package:flutter/material.dart';
import 'package:geolocator/geolocator.dart';
import '../models/canvas_models.dart';
import '../services/api_service.dart';

class GroupDetailScreen extends StatefulWidget {
  const GroupDetailScreen({super.key, required this.api, required this.groupId});

  final ApiService api;
  final String groupId;

  @override
  State<GroupDetailScreen> createState() => _GroupDetailScreenState();
}

class _GroupDetailScreenState extends State<GroupDetailScreen> with SingleTickerProviderStateMixin {
  late TabController _tabs;
  Group? _group;
  List<CvLocation> _locations = [];
  List<CvEvent> _events = [];
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _tabs = TabController(length: 2, vsync: this);
    _load();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    try {
      _group = await widget.api.getGroup(widget.groupId);
      _locations = await widget.api.listLocations(widget.groupId);
      _events = await widget.api.listEvents(widget.groupId);
    } catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
    if (mounted) setState(() => _loading = false);
  }

  bool get _isAdmin => _group?.callerRole == 'admin';

  @override
  Widget build(BuildContext context) {
    final title = _group?.name ?? 'Group';
    return Scaffold(
      appBar: AppBar(
        title: Text(title),
        bottom: TabBar(controller: _tabs, tabs: const [
          Tab(icon: Icon(Icons.place_outlined), text: 'Locations'),
          Tab(icon: Icon(Icons.event_outlined), text: 'Events'),
        ]),
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : TabBarView(controller: _tabs, children: [
              _LocationsTab(api: widget.api, groupId: widget.groupId, rows: _locations, onChange: _load),
              _EventsTab(api: widget.api, groupId: widget.groupId, isAdmin: _isAdmin,
                  rows: _events, locations: _locations, onChange: _load),
            ]),
    );
  }
}

class _LocationsTab extends StatelessWidget {
  const _LocationsTab({required this.api, required this.groupId, required this.rows, required this.onChange});
  final ApiService api;
  final String groupId;
  final List<CvLocation> rows;
  final VoidCallback onChange;

  Future<void> _pinHere(BuildContext context) async {
    final controller = TextEditingController();
    Position? pos;
    try {
      var perm = await Geolocator.checkPermission();
      if (perm == LocationPermission.denied) perm = await Geolocator.requestPermission();
      if (perm == LocationPermission.deniedForever) {
        if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Location permission denied.')));
        return;
      }
      pos = await Geolocator.getCurrentPosition();
    } catch (e) {
      if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Location failed: $e')));
      return;
    }
    if (!context.mounted) return;
    final name = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Name this place'),
        content: TextField(controller: controller, decoration: const InputDecoration(labelText: 'Name')),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, controller.text.trim()), child: const Text('Pin')),
        ],
      ),
    );
    if (name == null || name.isEmpty) return;
    try {
      await api.createLocation(
        groupId,
        name: name,
        address: '',
        latitude: pos.latitude,
        longitude: pos.longitude,
      );
      onChange();
    } catch (e) {
      if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: rows.isEmpty
          ? const Center(child: Text('No locations yet.'))
          : ListView(
              children: rows.map((l) => Card(
                margin: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                child: ListTile(
                  leading: const Icon(Icons.place),
                  title: Text(l.name),
                  subtitle: Text(
                    [
                      if (l.address.isNotEmpty) l.address,
                      '${l.latitude.toStringAsFixed(5)}, ${l.longitude.toStringAsFixed(5)}',
                      if (l.notes.isNotEmpty) l.notes,
                    ].join('\n'),
                  ),
                  isThreeLine: l.address.isNotEmpty || l.notes.isNotEmpty,
                ),
              )).toList(),
            ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _pinHere(context),
        icon: const Icon(Icons.add_location),
        label: const Text('Pin here'),
      ),
    );
  }
}

class _EventsTab extends StatelessWidget {
  const _EventsTab({
    required this.api,
    required this.groupId,
    required this.isAdmin,
    required this.rows,
    required this.locations,
    required this.onChange,
  });
  final ApiService api;
  final String groupId;
  final bool isAdmin;
  final List<CvEvent> rows;
  final List<CvLocation> locations;
  final VoidCallback onChange;

  Future<void> _propose(BuildContext context) async {
    if (locations.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Pin at least one location first.')));
      return;
    }
    final title = TextEditingController();
    final desc = TextEditingController();
    String locId = locations.first.id;
    DateTime when = DateTime.now();
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Propose event'),
        content: StatefulBuilder(builder: (ctx, setS) => Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            DropdownButton<String>(
              value: locId,
              isExpanded: true,
              items: locations.map((l) => DropdownMenuItem(value: l.id, child: Text(l.name))).toList(),
              onChanged: (v) => setS(() => locId = v!),
            ),
            TextField(controller: title, decoration: const InputDecoration(labelText: 'Title')),
            TextField(controller: desc, decoration: const InputDecoration(labelText: 'Description'), maxLines: 3),
            const SizedBox(height: 8),
            Row(children: [
              Expanded(child: Text('When: ${when.toLocal()}', style: const TextStyle(fontSize: 12))),
              TextButton(
                onPressed: () async {
                  final picked = await showDatePicker(
                    context: ctx,
                    initialDate: when, firstDate: DateTime(2020), lastDate: DateTime(2030),
                  );
                  if (picked != null) setS(() => when = picked);
                },
                child: const Text('Pick date'),
              ),
            ]),
          ],
        )),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Propose')),
        ],
      ),
    );
    if (ok != true || title.text.trim().isEmpty) return;
    try {
      await api.proposeEvent(
        groupId,
        locationId: locId,
        title: title.text.trim(),
        description: desc.text.trim(),
        occurredAt: when,
      );
      onChange();
    } catch (e) {
      if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  Future<void> _decide(BuildContext context, CvEvent ev, String decision) async {
    try {
      await api.decideEvent(groupId, ev.id, decision: decision);
      onChange();
    } catch (e) {
      if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: rows.isEmpty
          ? const Center(child: Text('No events yet.'))
          : ListView(
              children: rows.map((e) => Card(
                margin: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                child: ListTile(
                  title: Row(children: [
                    Expanded(child: Text(e.title)),
                    Chip(
                      label: Text(e.status),
                      backgroundColor: e.status == 'approved'
                          ? Colors.green.shade100
                          : e.status == 'rejected' ? Colors.grey.shade300 : Colors.amber.shade100,
                    ),
                  ]),
                  subtitle: Text(
                    '${e.occurredAt.toLocal()}\n${e.locationName ?? ''}\n${e.description}'.trim(),
                  ),
                  isThreeLine: true,
                  trailing: isAdmin && e.status == 'pending'
                      ? PopupMenuButton<String>(
                          onSelected: (v) => _decide(context, e, v),
                          itemBuilder: (_) => const [
                            PopupMenuItem(value: 'approve', child: Text('Approve')),
                            PopupMenuItem(value: 'reject', child: Text('Reject')),
                          ],
                        )
                      : null,
                ),
              )).toList(),
            ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _propose(context),
        icon: const Icon(Icons.add),
        label: const Text('Propose'),
      ),
    );
  }
}
