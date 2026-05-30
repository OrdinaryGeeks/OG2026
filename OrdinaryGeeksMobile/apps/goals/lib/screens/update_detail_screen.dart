import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../models/goal_models.dart';
import '../services/api_service.dart';
import '../widgets/post_card.dart';

class UpdateDetailScreen extends StatefulWidget {
  const UpdateDetailScreen({super.key, required this.api, required this.updateId});
  final ApiService api;
  final String updateId;

  @override
  State<UpdateDetailScreen> createState() => _UpdateDetailScreenState();
}

class _UpdateDetailScreenState extends State<UpdateDetailScreen> {
  GoalUpdate? _update;
  List<GoalComment> _comments = [];
  bool _loading = true;
  final _comment = TextEditingController();
  bool _sending = false;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    final update = await widget.api.getUpdate(widget.updateId);
    final comments = await widget.api.listComments(widget.updateId);
    if (!mounted) return;
    setState(() { _update = update; _comments = comments; _loading = false; });
  }

  Future<void> _send() async {
    if (_comment.text.trim().isEmpty) return;
    setState(() => _sending = true);
    try {
      await widget.api.addComment(widget.updateId, _comment.text.trim());
      _comment.clear();
      _comments = await widget.api.listComments(widget.updateId);
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat.yMMMd().add_jm();
    return Scaffold(
      appBar: AppBar(title: const Text('Post')),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : Column(
              children: [
                Expanded(
                  child: ListView(
                    children: [
                      if (_update != null) PostCard(update: _update!, onTap: () {}),
                      const Padding(
                        padding: EdgeInsets.symmetric(horizontal: 16, vertical: 4),
                        child: Text('Comments'),
                      ),
                      if (_comments.isEmpty)
                        const Padding(padding: EdgeInsets.all(16), child: Text('No comments yet.')),
                      ..._comments.map((c) => ListTile(
                            title: Text(c.body),
                            subtitle: Text(
                                '${c.authorDisplayName ?? 'Someone'} · ${fmt.format(c.createdAt.toLocal())}'),
                          )),
                    ],
                  ),
                ),
                SafeArea(
                  child: Padding(
                    padding: const EdgeInsets.all(8),
                    child: Row(children: [
                      Expanded(
                        child: TextField(
                          controller: _comment,
                          decoration: const InputDecoration(hintText: 'Add a comment…', border: OutlineInputBorder()),
                        ),
                      ),
                      IconButton(
                        onPressed: _sending ? null : _send,
                        icon: const Icon(Icons.send),
                      ),
                    ]),
                  ),
                ),
              ],
            ),
    );
  }
}
