import 'package:flutter/material.dart';
import '../models/goal_models.dart';
import '../services/api_service.dart';
import 'goal_detail_screen.dart';

class GoalsTab extends StatefulWidget {
  const GoalsTab({super.key, required this.api});
  final ApiService api;

  @override
  State<GoalsTab> createState() => _GoalsTabState();
}

class _GoalsTabState extends State<GoalsTab> {
  late Future<List<Goal>> _future;

  @override
  void initState() {
    super.initState();
    _future = widget.api.listGoals();
  }

  Future<void> _refresh() async {
    setState(() => _future = widget.api.listGoals());
    await _future;
  }

  void _openGoal(String id) {
    Navigator.push(context, MaterialPageRoute(
      builder: (_) => GoalDetailScreen(api: widget.api, goalId: id),
    )).then((_) => _refresh());
  }

  Future<void> _createGoal() async {
    final created = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _CreateGoalSheet(api: widget.api),
    );
    if (created == true) await _refresh();
  }

  Future<void> _joinByCode() async {
    final controller = TextEditingController();
    final code = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Join a group goal'),
        content: TextField(controller: controller, decoration: const InputDecoration(labelText: 'Invite code')),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, controller.text.trim()), child: const Text('Join')),
        ],
      ),
    );
    if (code == null || code.isEmpty) return;
    try {
      final g = await widget.api.joinByCode(code);
      await _refresh();
      if (mounted) _openGoal(g.id);
    } catch (_) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('That invite code was not recognized.')));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: RefreshIndicator(
        onRefresh: _refresh,
        child: FutureBuilder<List<Goal>>(
          future: _future,
          builder: (context, snap) {
            if (snap.connectionState == ConnectionState.waiting) {
              return const Center(child: CircularProgressIndicator());
            }
            final goals = snap.data ?? [];
            return ListView(
              children: [
                ListTile(
                  leading: const Icon(Icons.group_add),
                  title: const Text('Join a group goal by code'),
                  onTap: _joinByCode,
                ),
                const Divider(),
                if (goals.isEmpty)
                  const Padding(
                    padding: EdgeInsets.all(24),
                    child: Center(child: Text('No goals yet. Tap + to start one.')),
                  ),
                ...goals.map((g) => Card(
                      margin: const EdgeInsets.symmetric(horizontal: 12, vertical: 4),
                      child: ListTile(
                        title: Text(g.title),
                        subtitle: g.description.isEmpty ? null : Text(g.description, maxLines: 2, overflow: TextOverflow.ellipsis),
                        trailing: Wrap(spacing: 6, children: [
                          if (g.isGroup) Chip(label: Text('${g.participantCount}'), visualDensity: VisualDensity.compact),
                          Chip(
                            label: Text(g.status),
                            visualDensity: VisualDensity.compact,
                            backgroundColor: g.status == 'completed' ? Colors.green.shade100 : null,
                          ),
                        ]),
                        onTap: () => _openGoal(g.id),
                      ),
                    )),
              ],
            );
          },
        ),
      ),
      floatingActionButton: FloatingActionButton(
        onPressed: _createGoal,
        child: const Icon(Icons.add),
      ),
    );
  }
}

class _CreateGoalSheet extends StatefulWidget {
  const _CreateGoalSheet({required this.api});
  final ApiService api;

  @override
  State<_CreateGoalSheet> createState() => _CreateGoalSheetState();
}

class _CreateGoalSheetState extends State<_CreateGoalSheet> {
  final _title = TextEditingController();
  final _description = TextEditingController();
  final _category = TextEditingController();
  bool _isGroup = false;
  String _visibility = 'friends';
  bool _busy = false;
  String? _error;

  Future<void> _submit() async {
    if (_title.text.trim().isEmpty) {
      setState(() => _error = 'Title is required.');
      return;
    }
    setState(() { _busy = true; _error = null; });
    try {
      await widget.api.createGoal(
        title: _title.text.trim(),
        description: _description.text.trim(),
        category: _category.text.trim(),
        isGroup: _isGroup,
        visibility: _visibility,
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
    return Padding(
      padding: EdgeInsets.only(
        left: 16, right: 16, top: 16,
        bottom: MediaQuery.of(context).viewInsets.bottom + 16,
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text('New goal', style: Theme.of(context).textTheme.titleLarge),
          if (_error != null) Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Text(_error!, style: const TextStyle(color: Colors.red)),
          ),
          TextField(controller: _title, decoration: const InputDecoration(labelText: 'Title')),
          TextField(controller: _description, decoration: const InputDecoration(labelText: 'Description'), maxLines: 2),
          TextField(controller: _category, decoration: const InputDecoration(labelText: 'Category')),
          const SizedBox(height: 8),
          DropdownButtonFormField<String>(
            initialValue: _visibility,
            decoration: const InputDecoration(labelText: 'Visibility'),
            items: const [
              DropdownMenuItem(value: 'friends', child: Text('Friends can see posts')),
              DropdownMenuItem(value: 'private', child: Text('Private (only participants)')),
            ],
            onChanged: (v) => setState(() => _visibility = v ?? 'friends'),
          ),
          SwitchListTile(
            contentPadding: EdgeInsets.zero,
            title: const Text('Group goal'),
            subtitle: const Text('Friends can join via invite code'),
            value: _isGroup,
            onChanged: (v) => setState(() => _isGroup = v),
          ),
          const SizedBox(height: 8),
          FilledButton(onPressed: _busy ? null : _submit, child: const Text('Create')),
        ],
      ),
    );
  }
}
