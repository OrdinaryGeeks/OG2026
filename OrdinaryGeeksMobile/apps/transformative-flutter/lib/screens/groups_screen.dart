import 'package:flutter/material.dart';

import '../models/group.dart';
import '../services/groups_service.dart';
import 'group_detail_screen.dart';

class GroupsScreen extends StatefulWidget {
  const GroupsScreen({super.key});

  @override
  State<GroupsScreen> createState() => _GroupsScreenState();
}

enum _Tab { discover, mine }

class _GroupsScreenState extends State<GroupsScreen> {
  _Tab _tab = _Tab.discover;
  List<AccountabilityGroup> _groups = [];
  bool _loading = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  Future<void> _refresh() async {
    setState(() { _loading = true; _error = null; });
    try {
      final rows = await GroupsService.instance.list(mine: _tab == _Tab.mine);
      if (!mounted) return;
      setState(() => _groups = rows);
    } catch (e) {
      if (mounted) setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Community')),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(12, 8, 12, 0),
            child: SegmentedButton<_Tab>(
              segments: const [
                ButtonSegment(value: _Tab.discover, label: Text('Discover')),
                ButtonSegment(value: _Tab.mine, label: Text('My groups')),
              ],
              selected: {_tab},
              onSelectionChanged: (s) {
                setState(() => _tab = s.first);
                _refresh();
              },
            ),
          ),
          Expanded(
            child: RefreshIndicator(
              onRefresh: _refresh,
              child: _loading
                  ? const Center(child: CircularProgressIndicator())
                  : _error != null
                      ? _ErrorBox(message: _error!, onRetry: _refresh)
                      : _groups.isEmpty
                          ? _EmptyBox(forMine: _tab == _Tab.mine)
                          : ListView.separated(
                              padding: const EdgeInsets.all(12),
                              itemCount: _groups.length,
                              separatorBuilder: (_, __) =>
                                  const SizedBox(height: 8),
                              itemBuilder: (_, i) => _GroupCard(
                                  group: _groups[i], onChanged: _refresh),
                            ),
            ),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        icon: const Icon(Icons.add),
        label: const Text('New group'),
        onPressed: () async {
          final created = await showDialog<bool>(
              context: context, builder: (_) => const _CreateGroupDialog());
          if (created == true) _refresh();
        },
      ),
    );
  }
}

class _GroupCard extends StatelessWidget {
  const _GroupCard({required this.group, required this.onChanged});
  final AccountabilityGroup group;
  final VoidCallback onChanged;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Card(
      child: ListTile(
        leading: CircleAvatar(
          backgroundColor: cs.primaryContainer,
          child: Icon(
            group.privacy == 'open' ? Icons.lock_open : Icons.lock_outline,
            color: cs.onPrimaryContainer,
          ),
        ),
        title: Text(group.name,
            style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (group.description.isNotEmpty)
              Text(group.description,
                  maxLines: 2, overflow: TextOverflow.ellipsis),
            const SizedBox(height: 4),
            Wrap(
              spacing: 4,
              runSpacing: 4,
              children: [
                _Tag(group.privacy),
                if (group.focus.isNotEmpty) _Tag(group.focus, outline: true),
                _Tag(
                    '${group.memberCount} member${group.memberCount == 1 ? '' : 's'}',
                    outline: true),
                if (group.isMember)
                  _Tag(group.isOwner ? 'Owner' : 'Joined',
                      color: Colors.green.shade100),
              ],
            ),
          ],
        ),
        trailing: const Icon(Icons.chevron_right),
        onTap: () async {
          await Navigator.push(
              context,
              MaterialPageRoute(
                  builder: (_) => GroupDetailScreen(groupId: group.id)));
          onChanged();
        },
      ),
    );
  }
}

class _Tag extends StatelessWidget {
  const _Tag(this.text, {this.outline = false, this.color});
  final String text;
  final bool outline;
  final Color? color;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
      decoration: BoxDecoration(
        color: color ?? (outline ? null : Theme.of(context).colorScheme.surfaceContainerHighest),
        border: outline ? Border.all(color: Theme.of(context).dividerColor) : null,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Text(text, style: const TextStyle(fontSize: 11)),
    );
  }
}

class _EmptyBox extends StatelessWidget {
  const _EmptyBox({required this.forMine});
  final bool forMine;
  @override
  Widget build(BuildContext context) => ListView(
        children: [
          Padding(
            padding: const EdgeInsets.all(48),
            child: Center(
              child: Text(
                forMine
                    ? "You haven't joined any groups yet.\nSwitch to Discover to find one."
                    : 'No groups yet. Tap "New group" to start one.',
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.bodyMedium,
              ),
            ),
          ),
        ],
      );
}

class _ErrorBox extends StatelessWidget {
  const _ErrorBox({required this.message, required this.onRetry});
  final String message;
  final VoidCallback onRetry;
  @override
  Widget build(BuildContext context) => Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(Icons.error_outline, size: 48, color: Colors.red),
            const SizedBox(height: 8),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24),
              child: Text(message, textAlign: TextAlign.center),
            ),
            const SizedBox(height: 12),
            FilledButton(onPressed: onRetry, child: const Text('Retry')),
          ],
        ),
      );
}

// ── Create dialog ───────────────────────────────────────────────────────────

class _CreateGroupDialog extends StatefulWidget {
  const _CreateGroupDialog();
  @override
  State<_CreateGroupDialog> createState() => _CreateGroupDialogState();
}

class _CreateGroupDialogState extends State<_CreateGroupDialog> {
  final _name = TextEditingController();
  final _desc = TextEditingController();
  String _privacy = 'open';
  String _focus = 'weight-loss';
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _name.dispose();
    _desc.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (_name.text.trim().isEmpty) {
      setState(() => _error = 'Name is required.');
      return;
    }
    setState(() { _busy = true; _error = null; });
    try {
      await GroupsService.instance.create(
        name: _name.text.trim(),
        description: _desc.text.trim(),
        privacy: _privacy,
        focus: _focus,
      );
      if (mounted) Navigator.pop(context, true);
    } catch (e) {
      if (mounted) setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Start a group'),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (_error != null) ...[
              Text(_error!, style: const TextStyle(color: Colors.red)),
              const SizedBox(height: 8),
            ],
            TextField(
              controller: _name,
              decoration: const InputDecoration(
                labelText: 'Group name',
                border: OutlineInputBorder(),
              ),
              maxLength: 120,
              autofocus: true,
            ),
            const SizedBox(height: 8),
            TextField(
              controller: _desc,
              decoration: const InputDecoration(
                labelText: 'Description',
                border: OutlineInputBorder(),
              ),
              maxLines: 3,
              maxLength: 2000,
            ),
            const SizedBox(height: 8),
            DropdownButtonFormField<String>(
              initialValue: _privacy,
              decoration: const InputDecoration(
                labelText: 'Privacy', border: OutlineInputBorder()),
              items: const [
                DropdownMenuItem(value: 'open', child: Text('Open — anyone can join')),
                DropdownMenuItem(value: 'request', child: Text('Request to join — owner approves')),
                DropdownMenuItem(value: 'secret', child: Text('Secret — invite only')),
              ],
              onChanged: (v) { if (v != null) setState(() => _privacy = v); },
            ),
            const SizedBox(height: 8),
            DropdownButtonFormField<String>(
              initialValue: _focus,
              decoration: const InputDecoration(
                labelText: 'Focus', border: OutlineInputBorder()),
              items: const [
                DropdownMenuItem(value: 'weight-loss', child: Text('Weight loss')),
                DropdownMenuItem(value: 'strength', child: Text('Strength')),
                DropdownMenuItem(value: 'mental-health', child: Text('Mental health')),
                DropdownMenuItem(value: 'nutrition', child: Text('Nutrition')),
                DropdownMenuItem(value: 'general', child: Text('General')),
              ],
              onChanged: (v) { if (v != null) setState(() => _focus = v); },
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
            onPressed: _busy ? null : () => Navigator.pop(context, false),
            child: const Text('Cancel')),
        FilledButton(
            onPressed: _busy ? null : _save,
            child: Text(_busy ? 'Creating…' : 'Create')),
      ],
    );
  }
}
