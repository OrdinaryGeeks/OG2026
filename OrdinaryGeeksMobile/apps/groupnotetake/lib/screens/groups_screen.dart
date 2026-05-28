import 'package:flutter/material.dart';
import '../models/models.dart';
import '../services/group_note_take_api.dart';

class GroupsScreen extends StatefulWidget {
  const GroupsScreen({super.key, required this.api});
  final GroupNoteTakeApi api;

  @override
  State<GroupsScreen> createState() => _GroupsScreenState();
}

class _GroupsScreenState extends State<GroupsScreen> {
  List<StudyGroup> _groups = [];
  bool _loading = true;
  String? _error;
  bool _dirty = false; // true if we should tell the parent to refresh

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      _groups = await widget.api.listGroups();
    } catch (e) {
      _error = e.toString().replaceFirst('Exception: ', '');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _create() async {
    final name = await _promptText(context, title: 'New group', label: 'Group name');
    if (name == null || name.trim().isEmpty) return;
    try {
      await widget.api.createGroup(name.trim());
      _dirty = true;
      await _load();
    } catch (e) {
      _toast(e.toString());
    }
  }

  Future<void> _join() async {
    final code = await _promptText(context, title: 'Join a group', label: 'Join code');
    if (code == null || code.trim().isEmpty) return;
    try {
      await widget.api.joinGroup(code.trim().toUpperCase());
      _dirty = true;
      await _load();
    } catch (e) {
      _toast(e.toString());
    }
  }

  Future<void> _leave(StudyGroup g) async {
    final ok = await _confirm(context, 'Leave "${g.name}"?');
    if (ok != true) return;
    await widget.api.leaveGroup(g.id);
    _dirty = true;
    await _load();
  }

  Future<void> _delete(StudyGroup g) async {
    final ok = await _confirm(context, 'Delete "${g.name}" for everyone?');
    if (ok != true) return;
    await widget.api.deleteGroup(g.id);
    _dirty = true;
    await _load();
  }

  void _toast(String msg) {
    ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(msg)));
  }

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: true,
      onPopInvokedWithResult: (didPop, _) {
        if (didPop) Navigator.of(context); // no-op; result is delivered via Navigator.pop below.
      },
      child: Scaffold(
        appBar: AppBar(
          title: const Text('Groups'),
          leading: IconButton(
            icon: const Icon(Icons.arrow_back),
            onPressed: () => Navigator.of(context).pop(_dirty),
          ),
        ),
        body: _loading
            ? const Center(child: CircularProgressIndicator())
            : _error != null
                ? Center(child: Text(_error!))
                : ListView(
                    children: [
                      ..._groups.map((g) => Card(
                            margin: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                            child: ListTile(
                              title: Text(g.name),
                              subtitle: Text('Join code: ${g.joinCode}  ·  ${g.memberCount} members  ·  ${g.role}'),
                              trailing: g.role == 'owner'
                                  ? IconButton(
                                      icon: const Icon(Icons.delete_outline),
                                      onPressed: () => _delete(g),
                                    )
                                  : IconButton(
                                      icon: const Icon(Icons.exit_to_app),
                                      onPressed: () => _leave(g),
                                    ),
                            ),
                          )),
                      if (_groups.isEmpty)
                        const Padding(
                          padding: EdgeInsets.all(24),
                          child: Text("No groups yet — create one or join with a code."),
                        ),
                    ],
                  ),
        floatingActionButton: Wrap(
          spacing: 8,
          children: [
            FloatingActionButton.extended(
              heroTag: 'join',
              onPressed: _join,
              icon: const Icon(Icons.login),
              label: const Text('Join'),
            ),
            FloatingActionButton.extended(
              heroTag: 'create',
              onPressed: _create,
              icon: const Icon(Icons.add),
              label: const Text('Create'),
            ),
          ],
        ),
      ),
    );
  }
}

Future<String?> _promptText(BuildContext context, {required String title, required String label}) {
  final controller = TextEditingController();
  return showDialog<String>(
    context: context,
    builder: (_) => AlertDialog(
      title: Text(title),
      content: TextField(
        controller: controller,
        autofocus: true,
        decoration: InputDecoration(labelText: label, border: const OutlineInputBorder()),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: const Text('Cancel')),
        FilledButton(onPressed: () => Navigator.pop(context, controller.text), child: const Text('OK')),
      ],
    ),
  );
}

Future<bool?> _confirm(BuildContext context, String message) {
  return showDialog<bool>(
    context: context,
    builder: (_) => AlertDialog(
      content: Text(message),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
        FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('Yes')),
      ],
    ),
  );
}
