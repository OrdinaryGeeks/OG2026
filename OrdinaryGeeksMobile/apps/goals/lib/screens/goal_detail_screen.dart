import 'dart:io';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import '../models/goal_models.dart';
import '../services/api_service.dart';
import '../widgets/post_card.dart';
import 'update_detail_screen.dart';

class GoalDetailScreen extends StatefulWidget {
  const GoalDetailScreen({super.key, required this.api, required this.goalId});
  final ApiService api;
  final String goalId;

  @override
  State<GoalDetailScreen> createState() => _GoalDetailScreenState();
}

class _GoalDetailScreenState extends State<GoalDetailScreen> {
  Goal? _goal;
  List<Map<String, dynamic>> _participants = [];
  List<GoalUpdate> _updates = [];
  List<Friend> _friends = [];
  bool _loading = true;
  String? _error;

  final _body = TextEditingController();
  final List<XFile> _pending = [];
  bool _posting = false;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      final goal = await widget.api.getGoal(widget.goalId);
      final parts = await widget.api.participants(widget.goalId);
      final updates = await widget.api.listUpdates(widget.goalId);
      final friends = goal.isGroup ? await widget.api.listFriends() : <Friend>[];
      if (!mounted) return;
      setState(() {
        _goal = goal;
        _participants = parts;
        _updates = updates;
        _friends = friends;
        _loading = false;
      });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  Future<void> _pickPhotos() async {
    final picked = await ImagePicker().pickMultiImage();
    if (picked.isNotEmpty) setState(() => _pending.addAll(picked));
  }

  Future<void> _post() async {
    if (_body.text.trim().isEmpty) return;
    setState(() => _posting = true);
    try {
      final update = await widget.api.createUpdate(widget.goalId, _body.text.trim());
      for (final x in _pending) {
        await widget.api.uploadPhoto(update.id, File(x.path));
      }
      _body.clear();
      _pending.clear();
      await _load();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Could not post: $e')));
      }
    } finally {
      if (mounted) setState(() => _posting = false);
    }
  }

  Future<void> _invite() async {
    final memberIds = _participants.map((p) => p['userId'] as String).toSet();
    final invitable = _friends.where((f) => !memberIds.contains(f.userId)).toList();
    if (invitable.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('No friends left to invite. Add friends first.')));
      return;
    }
    final picked = await showModalBottomSheet<String>(
      context: context,
      builder: (_) => ListView(
        children: invitable
            .map((f) => ListTile(title: Text(f.label), onTap: () => Navigator.pop(context, f.userId)))
            .toList(),
      ),
    );
    if (picked == null) return;
    await widget.api.inviteFriend(widget.goalId, picked);
    await _load();
  }

  Future<void> _rotate() async {
    final g = await widget.api.rotateInvite(widget.goalId);
    setState(() => _goal = g);
  }

  Future<void> _menuAction(String action) async {
    if (action == 'complete') {
      await widget.api.completeGoal(widget.goalId);
      await _load();
    } else if (action == 'delete') {
      await widget.api.deleteGoal(widget.goalId);
      if (mounted) Navigator.pop(context);
    } else if (action == 'leave') {
      await widget.api.leaveGoal(widget.goalId);
      if (mounted) Navigator.pop(context);
    }
  }

  @override
  Widget build(BuildContext context) {
    final goal = _goal;
    return Scaffold(
      appBar: AppBar(
        title: Text(goal?.title ?? 'Goal'),
        actions: [
          if (goal != null)
            PopupMenuButton<String>(
              onSelected: _menuAction,
              itemBuilder: (_) => [
                if (goal.isOwner && goal.status != 'completed')
                  const PopupMenuItem(value: 'complete', child: Text('Mark done')),
                if (goal.isOwner)
                  const PopupMenuItem(value: 'delete', child: Text('Delete goal'))
                else
                  const PopupMenuItem(value: 'leave', child: Text('Leave goal')),
              ],
            ),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(child: Text(_error!))
              : RefreshIndicator(
                  onRefresh: _load,
                  child: ListView(
                    children: [
                      if (goal != null) _header(goal),
                      const Divider(),
                      _composer(),
                      const Divider(),
                      if (_updates.isEmpty)
                        const Padding(padding: EdgeInsets.all(24), child: Center(child: Text('No posts yet.'))),
                      ..._updates.map((u) => PostCard(
                            update: u,
                            showGoal: false,
                            onTap: () => Navigator.push(context, MaterialPageRoute(
                              builder: (_) => UpdateDetailScreen(api: widget.api, updateId: u.id),
                            )).then((_) => _load()),
                          )),
                    ],
                  ),
                ),
    );
  }

  Widget _header(Goal goal) {
    return Padding(
      padding: const EdgeInsets.all(12),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (goal.description.isNotEmpty) Text(goal.description),
          const SizedBox(height: 8),
          Wrap(spacing: 6, children: [
            Chip(label: Text(goal.status), visualDensity: VisualDensity.compact),
            Chip(label: Text(goal.visibility), visualDensity: VisualDensity.compact),
            if (goal.isGroup)
              Chip(label: Text('${goal.participantCount} members'), visualDensity: VisualDensity.compact),
          ]),
          if (goal.isGroup) ...[
            const SizedBox(height: 8),
            Row(children: [
              OutlinedButton.icon(onPressed: _invite, icon: const Icon(Icons.person_add), label: const Text('Invite friend')),
              const SizedBox(width: 8),
              if (goal.inviteCode != null)
                Expanded(
                  child: Row(children: [
                    Expanded(child: Text('Code: ${goal.inviteCode}', overflow: TextOverflow.ellipsis)),
                    if (goal.isOwner)
                      TextButton(onPressed: _rotate, child: const Text('Rotate')),
                  ]),
                ),
            ]),
          ],
        ],
      ),
    );
  }

  Widget _composer() {
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 12),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          TextField(
            controller: _body,
            minLines: 2,
            maxLines: 4,
            decoration: const InputDecoration(hintText: 'Share an update…', border: OutlineInputBorder()),
          ),
          const SizedBox(height: 8),
          Row(children: [
            OutlinedButton.icon(onPressed: _pickPhotos, icon: const Icon(Icons.photo), label: const Text('Add photos')),
            const SizedBox(width: 8),
            if (_pending.isNotEmpty) Text('${_pending.length} selected'),
            const Spacer(),
            FilledButton(onPressed: _posting ? null : _post, child: const Text('Post')),
          ]),
          const SizedBox(height: 8),
        ],
      ),
    );
  }
}
