import 'dart:async';

import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

import '../models/group.dart';
import '../services/api_service.dart';
import '../services/groups_service.dart';

/// Tabbed group detail: Feed | Chat | Members. v1 chat polls every 4s
/// because the Flutter app doesn't carry a SignalR client yet — the
/// REST history endpoint is fast enough for typical group volume.
class GroupDetailScreen extends StatefulWidget {
  const GroupDetailScreen({super.key, required this.groupId});
  final String groupId;

  @override
  State<GroupDetailScreen> createState() => _GroupDetailScreenState();
}

class _GroupDetailScreenState extends State<GroupDetailScreen> {
  AccountabilityGroup? _group;
  bool _loading = true;
  String? _error;

  Future<void> _refresh() async {
    try {
      final g = await GroupsService.instance.get(widget.groupId);
      if (!mounted) return;
      setState(() { _group = g; _error = null; });
    } catch (e) {
      if (mounted) setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    if (_error != null || _group == null) {
      return Scaffold(
        appBar: AppBar(),
        body: Center(child: Padding(
          padding: const EdgeInsets.all(24),
          child: Text(_error ?? 'Group not found.'),
        )),
      );
    }

    final g = _group!;
    if (!g.isMember) return _NotMemberView(group: g, onChanged: _refresh);

    return DefaultTabController(
      length: 3,
      child: Scaffold(
        appBar: AppBar(
          title: Text(g.name, overflow: TextOverflow.ellipsis),
          bottom: const TabBar(tabs: [
            Tab(text: 'Feed'),
            Tab(text: 'Chat'),
            Tab(text: 'Members'),
          ]),
          actions: [
            if (g.isOwner)
              IconButton(
                icon: Badge(
                  isLabelVisible: (g.pendingRequestCount ?? 0) > 0,
                  label: Text('${g.pendingRequestCount}'),
                  child: const Icon(Icons.person_add),
                ),
                tooltip: 'Pending requests',
                onPressed: () => _openRequests(g),
              ),
            if (!g.isOwner)
              IconButton(
                icon: const Icon(Icons.logout),
                tooltip: 'Leave group',
                onPressed: () => _leave(g),
              ),
          ],
        ),
        body: TabBarView(
          children: [
            _FeedTab(groupId: g.id),
            _ChatTab(groupId: g.id),
            _MembersTab(group: g, onChanged: _refresh),
          ],
        ),
      ),
    );
  }

  Future<void> _openRequests(AccountabilityGroup g) async {
    await Navigator.push(context,
        MaterialPageRoute(builder: (_) => _RequestsScreen(group: g)));
    _refresh();
  }

  Future<void> _leave(AccountabilityGroup g) async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Leave group?'),
        content: const Text("You'll stop seeing this group's feed and chat."),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Leave')),
        ],
      ),
    );
    if (ok != true) return;
    await GroupsService.instance.leave(g.id);
    if (mounted) Navigator.pop(context);
  }
}

// ── Non-member view ─────────────────────────────────────────────────────────

class _NotMemberView extends StatelessWidget {
  const _NotMemberView({required this.group, required this.onChanged});
  final AccountabilityGroup group;
  final VoidCallback onChanged;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text(group.name)),
      body: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(group.description.isEmpty ? 'No description.' : group.description,
                style: Theme.of(context).textTheme.bodyLarge),
            const Spacer(),
            Center(
              child: FilledButton.icon(
                icon: const Icon(Icons.group_add),
                label: Text(group.privacy == 'request' ? 'Request to join' : 'Join'),
                onPressed: () async {
                  final immediate =
                      await GroupsService.instance.join(group.id);
                  if (!context.mounted) return;
                  if (immediate) {
                    onChanged();
                  } else {
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(content: Text('Request sent.')),
                    );
                  }
                },
              ),
            ),
          ],
        ),
      ),
    );
  }
}

// ── Feed ────────────────────────────────────────────────────────────────────

class _FeedTab extends StatefulWidget {
  const _FeedTab({required this.groupId});
  final String groupId;
  @override
  State<_FeedTab> createState() => _FeedTabState();
}

class _FeedTabState extends State<_FeedTab> {
  List<GroupPost> _posts = [];
  bool _loading = true;

  Future<void> _refresh() async {
    try {
      final p = await GroupsService.instance.posts(widget.groupId);
      if (!mounted) return;
      setState(() { _posts = p; _loading = false; });
    } catch (_) {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  void initState() { super.initState(); _refresh(); }

  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      onRefresh: _refresh,
      child: ListView(
        padding: const EdgeInsets.all(12),
        children: [
          _PostComposer(groupId: widget.groupId, onPosted: _refresh),
          const SizedBox(height: 12),
          if (_loading)
            const Padding(
              padding: EdgeInsets.all(24),
              child: Center(child: CircularProgressIndicator()),
            )
          else if (_posts.isEmpty)
            const Padding(
              padding: EdgeInsets.all(24),
              child: Center(child: Text('No posts yet — be the first.')),
            )
          else
            ..._posts.map((p) => _PostCard(
                  post: p,
                  groupId: widget.groupId,
                  onChanged: _refresh,
                )),
        ],
      ),
    );
  }
}

class _PostComposer extends StatefulWidget {
  const _PostComposer({required this.groupId, required this.onPosted});
  final String groupId;
  final VoidCallback onPosted;
  @override
  State<_PostComposer> createState() => _PostComposerState();
}

class _PostComposerState extends State<_PostComposer> {
  final _body = TextEditingController();
  final _weight = TextEditingController();
  String? _mood;
  String? _eating;
  bool _busy = false;

  @override
  void dispose() {
    _body.dispose();
    _weight.dispose();
    super.dispose();
  }

  Future<void> _post() async {
    if (_body.text.trim().isEmpty) return;
    setState(() => _busy = true);
    try {
      await GroupsService.instance.createPost(
        widget.groupId,
        body: _body.text.trim(),
        weightLbs: double.tryParse(_weight.text.trim()),
        mood: _mood,
        eatingTag: _eating,
      );
      _body.clear();
      _weight.clear();
      setState(() { _mood = null; _eating = null; });
      widget.onPosted();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.toString())),
        );
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            TextField(
              controller: _body,
              maxLines: 3,
              maxLength: 4000,
              decoration: const InputDecoration(
                hintText: "Share an update — how's your eating, mood, progress?",
                border: OutlineInputBorder(),
              ),
            ),
            const SizedBox(height: 8),
            Wrap(
              spacing: 8,
              runSpacing: 8,
              alignment: WrapAlignment.start,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                SizedBox(
                  width: 140,
                  child: TextField(
                    controller: _weight,
                    keyboardType: const TextInputType.numberWithOptions(decimal: true),
                    decoration: const InputDecoration(
                      labelText: 'Weight (lb)',
                      isDense: true,
                      border: OutlineInputBorder(),
                    ),
                  ),
                ),
                DropdownButton<String?>(
                  value: _mood,
                  hint: const Text('Mood'),
                  items: const [
                    DropdownMenuItem(value: null, child: Text('—')),
                    DropdownMenuItem(value: 'great', child: Text('Great')),
                    DropdownMenuItem(value: 'good', child: Text('Good')),
                    DropdownMenuItem(value: 'ok', child: Text('OK')),
                    DropdownMenuItem(value: 'low', child: Text('Low')),
                    DropdownMenuItem(value: 'struggling', child: Text('Struggling')),
                  ],
                  onChanged: (v) => setState(() => _mood = v),
                ),
                DropdownButton<String?>(
                  value: _eating,
                  hint: const Text('Eating'),
                  items: const [
                    DropdownMenuItem(value: null, child: Text('—')),
                    DropdownMenuItem(value: 'on-plan', child: Text('On plan')),
                    DropdownMenuItem(value: 'off-plan', child: Text('Off plan')),
                    DropdownMenuItem(value: 'binged', child: Text('Binged')),
                    DropdownMenuItem(value: 'fasting', child: Text('Fasting')),
                    DropdownMenuItem(value: 'macros-hit', child: Text('Hit macros')),
                  ],
                  onChanged: (v) => setState(() => _eating = v),
                ),
                FilledButton.icon(
                  onPressed: _busy ? null : _post,
                  icon: const Icon(Icons.send, size: 16),
                  label: const Text('Post'),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _PostCard extends StatefulWidget {
  const _PostCard({required this.post, required this.groupId, required this.onChanged});
  final GroupPost post;
  final String groupId;
  final VoidCallback onChanged;

  @override
  State<_PostCard> createState() => _PostCardState();
}

class _PostCardState extends State<_PostCard> {
  bool _commentsOpen = false;
  List<GroupComment>? _comments;
  final _commentCtl = TextEditingController();

  @override
  void dispose() {
    _commentCtl.dispose();
    super.dispose();
  }

  Future<void> _toggleComments() async {
    if (!_commentsOpen && _comments == null) {
      _comments = await GroupsService.instance.comments(
          widget.groupId, widget.post.id);
    }
    setState(() => _commentsOpen = !_commentsOpen);
  }

  Future<void> _addComment() async {
    if (_commentCtl.text.trim().isEmpty) return;
    final c = await GroupsService.instance.addComment(
        widget.groupId, widget.post.id, _commentCtl.text.trim());
    _commentCtl.clear();
    setState(() => _comments = [...(_comments ?? []), c]);
  }

  Future<void> _toggleCheer() async {
    final p = widget.post;
    // Optimistic — we don't want the user to wait for the API to feel
    // good about giving someone a cheer.
    setState(() {
      p.mineCheered = !p.mineCheered;
      p.cheerCount += p.mineCheered ? 1 : -1;
    });
    try {
      if (p.mineCheered) {
        await GroupsService.instance.cheer(widget.groupId, p.id);
      } else {
        await GroupsService.instance.uncheer(widget.groupId, p.id);
      }
    } catch (_) {
      // Roll back if the round-trip failed.
      setState(() {
        p.mineCheered = !p.mineCheered;
        p.cheerCount += p.mineCheered ? 1 : -1;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final p = widget.post;
    final mineId = ApiService.instance.auth?.userId;
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                CircleAvatar(
                  radius: 16,
                  child: Text(
                    (p.authorDisplayName ?? '?').characters.first.toUpperCase(),
                  ),
                ),
                const SizedBox(width: 8),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(p.authorDisplayName ?? 'Member',
                          style: const TextStyle(fontWeight: FontWeight.w600)),
                      Text(DateFormat.yMMMd().add_jm().format(p.createdAt),
                          style: Theme.of(context).textTheme.bodySmall),
                    ],
                  ),
                ),
                if (p.authorId == mineId)
                  IconButton(
                    icon: const Icon(Icons.delete, size: 18),
                    onPressed: () async {
                      final ok = await showDialog<bool>(
                        context: context,
                        builder: (ctx) => AlertDialog(
                          title: const Text('Delete post?'),
                          actions: [
                            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
                            FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Delete')),
                          ],
                        ),
                      );
                      if (ok == true) {
                        await GroupsService.instance.deletePost(widget.groupId, p.id);
                        widget.onChanged();
                      }
                    },
                  ),
                IconButton(
                  icon: const Icon(Icons.flag_outlined, size: 18),
                  onPressed: () => _openReport(context, p),
                ),
              ],
            ),
            const SizedBox(height: 8),
            Text(p.body),
            if (p.weightLbs != null || p.mood != null || p.eatingTag != null) ...[
              const SizedBox(height: 8),
              Wrap(
                spacing: 6,
                runSpacing: 4,
                children: [
                  if (p.weightLbs != null)
                    Chip(label: Text('${p.weightLbs} lb'), visualDensity: VisualDensity.compact),
                  if (p.mood != null) Chip(label: Text(p.mood!), visualDensity: VisualDensity.compact),
                  if (p.eatingTag != null)
                    Chip(label: Text(p.eatingTag!), visualDensity: VisualDensity.compact),
                ],
              ),
            ],
            Row(
              children: [
                IconButton(
                  icon: Icon(
                    p.mineCheered ? Icons.favorite : Icons.favorite_border,
                    color: p.mineCheered ? Colors.red : null,
                    size: 20,
                  ),
                  onPressed: _toggleCheer,
                ),
                Text('${p.cheerCount}'),
                const SizedBox(width: 12),
                TextButton(
                  onPressed: _toggleComments,
                  child: Text(
                    '${_commentsOpen ? 'Hide' : 'Show'} ${p.commentCount} comment${p.commentCount == 1 ? '' : 's'}',
                  ),
                ),
              ],
            ),
            if (_commentsOpen) ...[
              const Divider(),
              if (_comments == null)
                const Padding(
                  padding: EdgeInsets.all(8),
                  child: Center(child: CircularProgressIndicator(strokeWidth: 2)),
                )
              else
                ...(_comments!).map((c) => Padding(
                      padding: const EdgeInsets.symmetric(vertical: 4),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            '${c.authorDisplayName ?? 'Member'} · ${DateFormat.yMMMd().add_jm().format(c.createdAt)}',
                            style: Theme.of(context).textTheme.bodySmall,
                          ),
                          Text(c.body),
                        ],
                      ),
                    )),
              Row(
                children: [
                  Expanded(
                    child: TextField(
                      controller: _commentCtl,
                      decoration: const InputDecoration(
                        hintText: 'Add a comment…',
                        isDense: true,
                        border: OutlineInputBorder(),
                      ),
                    ),
                  ),
                  IconButton(
                    icon: const Icon(Icons.send),
                    onPressed: _addComment,
                  ),
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }

  Future<void> _openReport(BuildContext context, GroupPost p) async {
    String reason = 'harassment';
    final notesCtl = TextEditingController();
    final submit = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Report this post'),
        content: StatefulBuilder(builder: (ctx, setSt) {
          return Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              DropdownButtonFormField<String>(
                initialValue: reason,
                decoration: const InputDecoration(labelText: 'Reason'),
                items: const [
                  DropdownMenuItem(value: 'harassment', child: Text('Harassment')),
                  DropdownMenuItem(value: 'spam', child: Text('Spam')),
                  DropdownMenuItem(value: 'self-harm', child: Text('Self-harm / disordered eating')),
                  DropdownMenuItem(value: 'hate', child: Text('Hateful content')),
                  DropdownMenuItem(value: 'other', child: Text('Other')),
                ],
                onChanged: (v) { if (v != null) setSt(() => reason = v); },
              ),
              const SizedBox(height: 8),
              TextField(
                controller: notesCtl,
                maxLines: 2,
                decoration: const InputDecoration(labelText: 'Notes (optional)'),
              ),
            ],
          );
        }),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Submit')),
        ],
      ),
    );
    if (submit == true) {
      await GroupsService.instance.report(
        widget.groupId,
        targetType: 'post',
        targetId: p.id,
        reason: reason,
        notes: notesCtl.text.trim().isEmpty ? null : notesCtl.text.trim(),
      );
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Report submitted.')),
        );
      }
    }
    notesCtl.dispose();
  }
}

// ── Chat (polled) ───────────────────────────────────────────────────────────

class _ChatTab extends StatefulWidget {
  const _ChatTab({required this.groupId});
  final String groupId;

  @override
  State<_ChatTab> createState() => _ChatTabState();
}

class _ChatTabState extends State<_ChatTab> {
  final _scroll = ScrollController();
  final _input = TextEditingController();
  List<GroupChatMessage> _messages = [];
  Timer? _poll;
  bool _sending = false;

  @override
  void initState() {
    super.initState();
    _load();
    _poll = Timer.periodic(const Duration(seconds: 4), (_) => _load());
  }

  @override
  void dispose() {
    _poll?.cancel();
    _scroll.dispose();
    _input.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    try {
      final m = await GroupsService.instance.chatHistory(widget.groupId);
      if (!mounted) return;
      final shouldStickToBottom = _scroll.hasClients &&
          _scroll.position.pixels >= _scroll.position.maxScrollExtent - 40;
      setState(() => _messages = m);
      if (shouldStickToBottom) _scrollToBottom();
    } catch (_) {
      // swallow — next tick retries
    }
  }

  void _scrollToBottom() {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (_scroll.hasClients) {
        _scroll.animateTo(_scroll.position.maxScrollExtent,
            duration: const Duration(milliseconds: 200), curve: Curves.easeOut);
      }
    });
  }

  Future<void> _send() async {
    final body = _input.text.trim();
    if (body.isEmpty) return;
    setState(() => _sending = true);
    try {
      final m = await GroupsService.instance.sendChat(widget.groupId, body);
      _input.clear();
      if (!mounted) return;
      setState(() => _messages = [..._messages, m]);
      _scrollToBottom();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
      }
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final mineId = ApiService.instance.auth?.userId;
    final cs = Theme.of(context).colorScheme;
    return Column(
      children: [
        Expanded(
          child: _messages.isEmpty
              ? const Center(child: Text('No messages yet — say hi.'))
              : ListView.builder(
                  controller: _scroll,
                  padding: const EdgeInsets.all(12),
                  itemCount: _messages.length,
                  itemBuilder: (_, i) {
                    final m = _messages[i];
                    final mine = m.authorId == mineId;
                    return Align(
                      alignment: mine ? Alignment.centerRight : Alignment.centerLeft,
                      child: ConstrainedBox(
                        constraints: BoxConstraints(
                          maxWidth: MediaQuery.of(context).size.width * 0.75,
                        ),
                        child: Container(
                          margin: const EdgeInsets.symmetric(vertical: 2),
                          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                          decoration: BoxDecoration(
                            color: mine ? cs.primary : cs.surfaceContainerHighest,
                            borderRadius: BorderRadius.circular(12),
                          ),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              if (!mine)
                                Text(m.authorDisplayName ?? 'Member',
                                    style: TextStyle(
                                        fontSize: 11,
                                        color: cs.onSurfaceVariant)),
                              Text(m.body,
                                  style: TextStyle(
                                      color: mine ? cs.onPrimary : null)),
                              Text(DateFormat.jm().format(m.sentAt.toLocal()),
                                  style: TextStyle(
                                      fontSize: 10,
                                      color: mine
                                          ? cs.onPrimary.withValues(alpha: 0.7)
                                          : cs.onSurfaceVariant)),
                            ],
                          ),
                        ),
                      ),
                    );
                  },
                ),
        ),
        SafeArea(
          top: false,
          child: Padding(
            padding: const EdgeInsets.fromLTRB(8, 4, 8, 8),
            child: Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _input,
                    decoration: const InputDecoration(
                      hintText: 'Type a message…',
                      isDense: true,
                      border: OutlineInputBorder(),
                    ),
                    onSubmitted: (_) => _send(),
                  ),
                ),
                IconButton(
                  icon: const Icon(Icons.send),
                  onPressed: _sending ? null : _send,
                ),
              ],
            ),
          ),
        ),
      ],
    );
  }
}

// ── Members ─────────────────────────────────────────────────────────────────

class _MembersTab extends StatefulWidget {
  const _MembersTab({required this.group, required this.onChanged});
  final AccountabilityGroup group;
  final VoidCallback onChanged;
  @override
  State<_MembersTab> createState() => _MembersTabState();
}

class _MembersTabState extends State<_MembersTab> {
  List<GroupMember> _members = [];
  bool _loading = true;

  @override
  void initState() { super.initState(); _load(); }

  Future<void> _load() async {
    try {
      final m = await GroupsService.instance.members(widget.group.id);
      if (mounted) setState(() { _members = m; _loading = false; });
    } catch (_) {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) return const Center(child: CircularProgressIndicator());
    return ListView.builder(
      itemCount: _members.length,
      itemBuilder: (_, i) {
        final m = _members[i];
        final canRemove = widget.group.isOwner && m.role != 'owner';
        return ListTile(
          leading: CircleAvatar(
            child: Text((m.displayName ?? '?').characters.first.toUpperCase()),
          ),
          title: Text(m.displayName ?? m.userId),
          subtitle: Text('${m.role} · joined ${DateFormat.yMMMd().format(m.joinedAt)}'),
          trailing: canRemove
              ? IconButton(
                  icon: const Icon(Icons.person_remove),
                  onPressed: () async {
                    final ok = await showDialog<bool>(
                      context: context,
                      builder: (ctx) => AlertDialog(
                        title: const Text('Remove member?'),
                        actions: [
                          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
                          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Remove')),
                        ],
                      ),
                    );
                    if (ok == true) {
                      await GroupsService.instance
                          .removeMember(widget.group.id, m.userId);
                      _load();
                      widget.onChanged();
                    }
                  },
                )
              : null,
        );
      },
    );
  }
}

// ── Join requests (owner-only review screen) ────────────────────────────────

class _RequestsScreen extends StatefulWidget {
  const _RequestsScreen({required this.group});
  final AccountabilityGroup group;
  @override
  State<_RequestsScreen> createState() => _RequestsScreenState();
}

class _RequestsScreenState extends State<_RequestsScreen> {
  List<GroupJoinRequest> _requests = [];
  bool _loading = true;

  Future<void> _load() async {
    try {
      final r = await GroupsService.instance.joinRequests(widget.group.id);
      if (mounted) setState(() { _requests = r; _loading = false; });
    } catch (_) {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  void initState() { super.initState(); _load(); }

  Future<void> _decide(String requestId, String decision) async {
    await GroupsService.instance.decideRequest(widget.group.id, requestId, decision);
    _load();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Pending requests')),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _requests.isEmpty
              ? const Center(child: Text('No pending requests.'))
              : ListView.builder(
                  itemCount: _requests.length,
                  itemBuilder: (_, i) {
                    final r = _requests[i];
                    return ListTile(
                      title: Text(r.userId),
                      subtitle: Text(r.message ?? '—'),
                      trailing: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          IconButton(
                            icon: const Icon(Icons.check, color: Colors.green),
                            onPressed: () => _decide(r.id, 'approve'),
                          ),
                          IconButton(
                            icon: const Icon(Icons.close, color: Colors.red),
                            onPressed: () => _decide(r.id, 'deny'),
                          ),
                        ],
                      ),
                    );
                  },
                ),
    );
  }
}
