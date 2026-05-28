import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../models/models.dart';
import '../services/group_note_take_api.dart';

class QuestionsScreen extends StatefulWidget {
  const QuestionsScreen({super.key, required this.api, required this.group});
  final GroupNoteTakeApi api;
  final StudyGroup group;

  @override
  State<QuestionsScreen> createState() => _QuestionsScreenState();
}

class _QuestionsScreenState extends State<QuestionsScreen> {
  List<Question> _questions = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() { super.initState(); _load(); }

  @override
  void didUpdateWidget(covariant QuestionsScreen old) {
    super.didUpdateWidget(old);
    if (old.group.id != widget.group.id) _load();
  }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      _questions = await widget.api.listQuestions(widget.group.id);
    } catch (e) {
      _error = e.toString().replaceFirst('Exception: ', '');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _ask() async {
    final body = TextEditingController();
    final className = TextEditingController();
    final ok = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Ask the group'),
        content: Column(mainAxisSize: MainAxisSize.min, children: [
          TextField(controller: className,
            decoration: const InputDecoration(labelText: 'Class (optional)', border: OutlineInputBorder())),
          const SizedBox(height: 12),
          TextField(controller: body, autofocus: true, maxLines: 3,
            decoration: const InputDecoration(labelText: 'Question', border: OutlineInputBorder())),
        ]),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('Ask')),
        ],
      ),
    );
    if (ok != true || body.text.trim().isEmpty) return;
    await widget.api.askQuestion(widget.group.id, className: className.text.trim(), body: body.text.trim());
    _load();
  }

  Future<void> _openThread(Question q) async {
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => _QuestionThread(api: widget.api, group: widget.group, question: q),
    ));
    _load();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(child: Text(_error!))
              : RefreshIndicator(
                  onRefresh: _load,
                  child: _questions.isEmpty
                      ? ListView(children: const [Padding(padding: EdgeInsets.all(24), child: Text('No questions yet.'))])
                      : ListView.builder(
                          itemCount: _questions.length,
                          itemBuilder: (_, i) {
                            final q = _questions[i];
                            return Card(
                              margin: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                              child: ListTile(
                                title: Text(q.body, maxLines: 2, overflow: TextOverflow.ellipsis),
                                subtitle: Text(
                                  '${q.className ?? "—"}  ·  ${q.authorDisplayName}  ·  ${q.replyCount} repl${q.replyCount == 1 ? "y" : "ies"}',
                                ),
                                trailing: Text(
                                  DateFormat.MMMd().format(q.createdAt.toLocal()),
                                  style: Theme.of(context).textTheme.bodySmall,
                                ),
                                onTap: () => _openThread(q),
                              ),
                            );
                          },
                        ),
                ),
      floatingActionButton: FloatingActionButton(onPressed: _ask, child: const Icon(Icons.add)),
    );
  }
}

class _QuestionThread extends StatefulWidget {
  const _QuestionThread({required this.api, required this.group, required this.question});
  final GroupNoteTakeApi api;
  final StudyGroup group;
  final Question question;

  @override
  State<_QuestionThread> createState() => _QuestionThreadState();
}

class _QuestionThreadState extends State<_QuestionThread> {
  List<QuestionReply> _replies = [];
  final _reply = TextEditingController();
  bool _loading = true;
  bool _sending = false;

  @override
  void initState() { super.initState(); _load(); }

  Future<void> _load() async {
    setState(() => _loading = true);
    try {
      _replies = await widget.api.listReplies(widget.group.id, widget.question.id);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _send() async {
    if (_reply.text.trim().isEmpty) return;
    setState(() => _sending = true);
    try {
      final r = await widget.api.reply(widget.group.id, widget.question.id, _reply.text.trim());
      setState(() => _replies = [..._replies, r]);
      _reply.clear();
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Question')),
      body: Column(children: [
        Padding(
          padding: const EdgeInsets.all(16),
          child: Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                Text(widget.question.body, style: const TextStyle(fontWeight: FontWeight.bold)),
                const SizedBox(height: 4),
                Text('${widget.question.authorDisplayName} · ${DateFormat.yMd().add_jm().format(widget.question.createdAt.toLocal())}',
                  style: Theme.of(context).textTheme.bodySmall),
              ]),
            ),
          ),
        ),
        Expanded(
          child: _loading
              ? const Center(child: CircularProgressIndicator())
              : ListView.builder(
                  itemCount: _replies.length,
                  itemBuilder: (_, i) {
                    final r = _replies[i];
                    return ListTile(
                      title: Text(r.body),
                      subtitle: Text('${r.authorDisplayName} · ${DateFormat.yMd().add_jm().format(r.createdAt.toLocal())}'),
                    );
                  },
                ),
        ),
        SafeArea(
          child: Padding(
            padding: const EdgeInsets.all(8),
            child: Row(children: [
              Expanded(child: TextField(
                controller: _reply,
                decoration: const InputDecoration(hintText: 'Write a reply…', border: OutlineInputBorder()),
              )),
              IconButton(
                onPressed: _sending ? null : _send,
                icon: _sending ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2))
                              : const Icon(Icons.send),
              ),
            ]),
          ),
        ),
      ]),
    );
  }
}
