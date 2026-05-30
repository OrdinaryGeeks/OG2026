import 'package:flutter/material.dart';
import '../models/goal_models.dart';
import '../services/api_service.dart';

class FriendsTab extends StatefulWidget {
  const FriendsTab({super.key, required this.api});
  final ApiService api;

  @override
  State<FriendsTab> createState() => _FriendsTabState();
}

class _FriendsTabState extends State<FriendsTab> {
  List<Friend> _friends = [];
  List<FriendRequest> _requests = [];
  List<UserSearchResult> _results = [];
  bool _loading = true;
  bool _searching = false;
  final _query = TextEditingController();

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    final f = await widget.api.listFriends();
    final r = await widget.api.listRequests();
    if (!mounted) return;
    setState(() { _friends = f; _requests = r; _loading = false; });
  }

  Future<void> _search() async {
    final q = _query.text.trim();
    if (q.length < 2) { setState(() => _results = []); return; }
    setState(() => _searching = true);
    try {
      _results = await widget.api.searchUsers(q);
    } finally {
      if (mounted) setState(() => _searching = false);
    }
  }

  Future<void> _sendRequest(String userId) async {
    await widget.api.sendRequest(userId);
    await _search();
    await _load();
  }

  Future<void> _respond(String id, bool accept) async {
    if (accept) {
      await widget.api.acceptRequest(id);
    } else {
      await widget.api.declineRequest(id);
    }
    await _load();
  }

  Future<void> _remove(String userId) async {
    await widget.api.removeFriend(userId);
    await _load();
  }

  Widget _relTrailing(UserSearchResult u) {
    switch (u.relationshipStatus) {
      case 'friends':
        return const Chip(label: Text('Friends'), visualDensity: VisualDensity.compact);
      case 'request_sent':
        return const Chip(label: Text('Requested'), visualDensity: VisualDensity.compact);
      case 'request_received':
        return const Chip(label: Text('Wants to connect'), visualDensity: VisualDensity.compact);
      default:
        return TextButton(onPressed: () => _sendRequest(u.userId), child: const Text('Add'));
    }
  }

  @override
  Widget build(BuildContext context) {
    final incoming = _requests.where((r) => r.direction == 'incoming').toList();
    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        children: [
          Padding(
            padding: const EdgeInsets.all(12),
            child: Row(children: [
              Expanded(
                child: TextField(
                  controller: _query,
                  decoration: const InputDecoration(labelText: 'Find people by name or email', border: OutlineInputBorder()),
                  onSubmitted: (_) => _search(),
                ),
              ),
              IconButton(onPressed: _search, icon: const Icon(Icons.search)),
            ]),
          ),
          if (_searching) const Center(child: Padding(padding: EdgeInsets.all(8), child: CircularProgressIndicator())),
          ..._results.map((u) => ListTile(
                title: Text(u.label),
                trailing: _relTrailing(u),
              )),
          if (incoming.isNotEmpty) ...[
            const Padding(padding: EdgeInsets.fromLTRB(16, 8, 16, 0), child: Text('Requests')),
            ...incoming.map((r) => ListTile(
                  title: Text(r.label),
                  trailing: Wrap(spacing: 4, children: [
                    FilledButton(onPressed: () => _respond(r.id, true), child: const Text('Accept')),
                    TextButton(onPressed: () => _respond(r.id, false), child: const Text('Decline')),
                  ]),
                )),
          ],
          const Padding(padding: EdgeInsets.fromLTRB(16, 8, 16, 0), child: Text('Your friends')),
          if (_loading)
            const Center(child: Padding(padding: EdgeInsets.all(16), child: CircularProgressIndicator()))
          else if (_friends.isEmpty)
            const Padding(padding: EdgeInsets.all(16), child: Text('No friends yet. Search above to connect.'))
          else
            ..._friends.map((f) => ListTile(
                  title: Text(f.label),
                  trailing: IconButton(
                    icon: const Icon(Icons.person_remove),
                    onPressed: () => _remove(f.userId),
                  ),
                )),
        ],
      ),
    );
  }
}
