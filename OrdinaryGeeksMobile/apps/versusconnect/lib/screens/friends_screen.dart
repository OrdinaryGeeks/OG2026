import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../models/friend.dart';
import '../state/friends_controller.dart';

class FriendsScreen extends StatefulWidget {
  const FriendsScreen({super.key});

  @override
  State<FriendsScreen> createState() => _FriendsScreenState();
}

class _FriendsScreenState extends State<FriendsScreen> {
  final _newId = TextEditingController();

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => context.read<FriendsController>().load());
  }

  @override
  void dispose() {
    _newId.dispose();
    super.dispose();
  }

  Future<void> _sendRequest() async {
    if (_newId.text.trim().isEmpty) return;
    try {
      await context.read<FriendsController>().request(_newId.text.trim());
      _newId.clear();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Request sent')));
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    final friends = context.watch<FriendsController>();
    return Scaffold(
      appBar: AppBar(title: const Text('Friends')),
      body: RefreshIndicator(
        onRefresh: friends.load,
        child: ListView(
          padding: const EdgeInsets.all(12),
          children: [
            Card(
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('Add a player by user id', style: TextStyle(fontWeight: FontWeight.bold)),
                    const SizedBox(height: 4),
                    const Text(
                      'You can grab a user id from their profile page in the web app or after meeting at an event.',
                      style: TextStyle(fontSize: 12, color: Colors.grey),
                    ),
                    Row(children: [
                      Expanded(
                        child: TextField(
                          controller: _newId,
                          decoration: const InputDecoration(labelText: 'User id'),
                        ),
                      ),
                      const SizedBox(width: 8),
                      FilledButton(onPressed: _sendRequest, child: const Text('Send')),
                    ]),
                  ],
                ),
              ),
            ),
            if (friends.busy) const LinearProgressIndicator(),
            if (friends.error != null)
              Card(color: Colors.red.shade50, child: Padding(padding: const EdgeInsets.all(12), child: Text(friends.error!))),
            ...friends.friends.map((f) => Card(child: _FriendTile(friend: f))),
            if (!friends.busy && friends.friends.isEmpty)
              const Padding(padding: EdgeInsets.all(16), child: Text('No friends yet.')),
          ],
        ),
      ),
    );
  }
}

class _FriendTile extends StatelessWidget {
  const _FriendTile({required this.friend});
  final Friend friend;

  @override
  Widget build(BuildContext context) {
    final ctrl = context.read<FriendsController>();
    final status = kFriendStatusLabel[friend.status] ?? '';
    Widget? trailing;
    if (friend.status == 0 && friend.theyRequested) {
      trailing = Row(mainAxisSize: MainAxisSize.min, children: [
        FilledButton(onPressed: () => ctrl.accept(friend.friendshipId), child: const Text('Accept')),
        TextButton(onPressed: () => ctrl.decline(friend.friendshipId), child: const Text('Decline')),
      ]);
    } else {
      trailing = IconButton(
        onPressed: () => ctrl.remove(friend.friendshipId),
        icon: const Icon(Icons.delete_outline),
      );
    }
    return ListTile(
      leading: CircleAvatar(
        backgroundImage: friend.avatarUrl != null ? NetworkImage(friend.avatarUrl!) : null,
        child: friend.avatarUrl == null ? Text(friend.displayName.characters.first) : null,
      ),
      title: Text(friend.displayName),
      subtitle: Text(friend.status == 0 ? (friend.theyRequested ? 'wants to be friends' : 'request sent') : status),
      trailing: trailing,
    );
  }
}
