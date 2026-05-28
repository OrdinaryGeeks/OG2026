import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import '../models/canvas_models.dart';
import '../services/api_service.dart';
import '../services/canvasvoices_upload_driver.dart';
import 'group_detail_screen.dart';
import 'check_in_screen.dart';

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key, required this.api, required this.onSignedOut});

  final ApiService api;
  final VoidCallback onSignedOut;

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  int _tab = 0;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Canvas Voices'),
        actions: [
          UploadButton(
            driversBuilder: () =>
                [CanvasVoicesUploadDriver(api: widget.api)],
          ),
          IconButton(
            icon: const Icon(Icons.logout),
            onPressed: () async {
              await widget.api.signOut();
              widget.onSignedOut();
            },
          ),
        ],
      ),
      body: _tab == 0 ? _GroupsTab(api: widget.api) : _CheckInsTab(api: widget.api),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _tab,
        onDestinationSelected: (i) => setState(() => _tab = i),
        destinations: const [
          NavigationDestination(icon: Icon(Icons.groups_outlined), selectedIcon: Icon(Icons.groups), label: 'Groups'),
          NavigationDestination(icon: Icon(Icons.place_outlined), selectedIcon: Icon(Icons.place), label: 'Check-ins'),
        ],
      ),
      floatingActionButton: _tab == 1
          ? FloatingActionButton(
              onPressed: () async {
                await Navigator.of(context).push(
                  MaterialPageRoute(builder: (_) => CheckInScreen(api: widget.api)),
                );
                if (mounted) setState(() {});
              },
              child: const Icon(Icons.add_location_alt),
            )
          : null,
    );
  }
}

class _GroupsTab extends StatefulWidget {
  const _GroupsTab({required this.api});
  final ApiService api;

  @override
  State<_GroupsTab> createState() => _GroupsTabState();
}

class _GroupsTabState extends State<_GroupsTab> {
  List<Group> _rows = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    try {
      _rows = await widget.api.listGroups();
      _error = null;
    } catch (e) {
      _error = e.toString();
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _showJoinDialog() async {
    final ctrl = TextEditingController();
    final code = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Join with invite code'),
        content: TextField(controller: ctrl, decoration: const InputDecoration(labelText: 'Code')),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, ctrl.text.trim()), child: const Text('Join')),
        ],
      ),
    );
    if (code != null && code.isNotEmpty) {
      try {
        await widget.api.joinByCode(code);
        await _load();
      } catch (e) {
        if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
      }
    }
  }

  Future<void> _showCreateDialog() async {
    final name = TextEditingController();
    final desc = TextEditingController();
    String visibility = 'private';
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('New group'),
        content: StatefulBuilder(builder: (ctx, setS) {
          return Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextField(controller: name, decoration: const InputDecoration(labelText: 'Name')),
              TextField(controller: desc, decoration: const InputDecoration(labelText: 'Description')),
              const SizedBox(height: 8),
              SegmentedButton<String>(
                segments: const [
                  ButtonSegment(value: 'private', label: Text('Private')),
                  ButtonSegment(value: 'public', label: Text('Public')),
                ],
                selected: {visibility},
                onSelectionChanged: (s) => setS(() => visibility = s.first),
              ),
            ],
          );
        }),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Create')),
        ],
      ),
    );
    if (ok == true && name.text.trim().isNotEmpty) {
      try {
        await widget.api.createGroup(
          name: name.text.trim(),
          description: desc.text.trim(),
          visibility: visibility,
        );
        await _load();
      } catch (e) {
        if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) return const Center(child: CircularProgressIndicator());
    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        children: [
          if (_error != null) Padding(
            padding: const EdgeInsets.all(16),
            child: Text(_error!, style: const TextStyle(color: Colors.red)),
          ),
          Padding(
            padding: const EdgeInsets.all(8),
            child: Row(
              children: [
                Expanded(child: OutlinedButton.icon(
                  onPressed: _showJoinDialog,
                  icon: const Icon(Icons.qr_code),
                  label: const Text('Join'),
                )),
                const SizedBox(width: 8),
                Expanded(child: FilledButton.icon(
                  onPressed: _showCreateDialog,
                  icon: const Icon(Icons.add),
                  label: const Text('New'),
                )),
              ],
            ),
          ),
          if (_rows.isEmpty)
            const Padding(padding: EdgeInsets.all(24), child: Text('No groups yet.', textAlign: TextAlign.center))
          else
            ..._rows.map((g) => Card(
              margin: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
              child: ListTile(
                title: Text(g.name),
                subtitle: Text('${g.memberCount} members · ${g.visibility}'),
                trailing: g.callerRole == null ? const Chip(label: Text('Not joined')) : Chip(label: Text(g.callerRole!)),
                onTap: g.callerRole == null
                    ? null
                    : () => Navigator.of(context).push(MaterialPageRoute(
                          builder: (_) => GroupDetailScreen(api: widget.api, groupId: g.id),
                        )),
              ),
            )),
        ],
      ),
    );
  }
}

class _CheckInsTab extends StatefulWidget {
  const _CheckInsTab({required this.api});
  final ApiService api;

  @override
  State<_CheckInsTab> createState() => _CheckInsTabState();
}

class _CheckInsTabState extends State<_CheckInsTab> {
  List<CheckIn> _rows = [];
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    try {
      _rows = await widget.api.myCheckIns();
    } catch (_) {}
    if (mounted) setState(() => _loading = false);
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) return const Center(child: CircularProgressIndicator());
    return RefreshIndicator(
      onRefresh: _load,
      child: _rows.isEmpty
          ? ListView(children: const [
              Padding(padding: EdgeInsets.all(24), child: Text(
                'Tap the + button to record a check-in.', textAlign: TextAlign.center)),
            ])
          : ListView.builder(
              itemCount: _rows.length,
              itemBuilder: (ctx, i) {
                final c = _rows[i];
                return Card(
                  margin: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                  child: ListTile(
                    leading: const Icon(Icons.place),
                    title: Text(c.notes.isEmpty ? 'Check-in' : c.notes),
                    subtitle: Text(
                      '${c.capturedAt.toLocal()} · ${c.latitude.toStringAsFixed(5)}, ${c.longitude.toStringAsFixed(5)}',
                    ),
                  ),
                );
              },
            ),
    );
  }
}
