import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../models/models.dart';
import '../services/group_note_take_api.dart';

class NotesScreen extends StatefulWidget {
  const NotesScreen({super.key, required this.api, required this.group});
  final GroupNoteTakeApi api;
  final StudyGroup group;

  @override
  State<NotesScreen> createState() => _NotesScreenState();
}

class _NotesScreenState extends State<NotesScreen> {
  List<Note> _notes = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() { super.initState(); _load(); }

  @override
  void didUpdateWidget(covariant NotesScreen old) {
    super.didUpdateWidget(old);
    if (old.group.id != widget.group.id) _load();
  }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      _notes = await widget.api.listNotes(widget.group.id);
    } catch (e) {
      _error = e.toString().replaceFirst('Exception: ', '');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _newNote() async {
    final result = await Navigator.of(context).push<bool>(MaterialPageRoute(
      builder: (_) => _NoteEditor(api: widget.api, group: widget.group),
    ));
    if (result == true) _load();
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
                  child: _notes.isEmpty
                      ? ListView(children: const [Padding(padding: EdgeInsets.all(24), child: Text('No notes yet.'))])
                      : ListView.builder(
                          itemCount: _notes.length,
                          itemBuilder: (_, i) {
                            final n = _notes[i];
                            return Card(
                              margin: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                              child: ListTile(
                                title: Text(n.title, maxLines: 1, overflow: TextOverflow.ellipsis),
                                subtitle: Text(
                                  '${n.className ?? "—"}  ·  ${n.authorDisplayName}\n${n.body}',
                                  maxLines: 3,
                                  overflow: TextOverflow.ellipsis,
                                ),
                                trailing: Text(
                                  DateFormat.MMMd().add_jm().format(n.updatedAt.toLocal()),
                                  style: Theme.of(context).textTheme.bodySmall,
                                ),
                                isThreeLine: true,
                              ),
                            );
                          },
                        ),
                ),
      floatingActionButton: FloatingActionButton(onPressed: _newNote, child: const Icon(Icons.add)),
    );
  }
}

class _NoteEditor extends StatefulWidget {
  const _NoteEditor({required this.api, required this.group});
  final GroupNoteTakeApi api;
  final StudyGroup group;

  @override
  State<_NoteEditor> createState() => _NoteEditorState();
}

class _NoteEditorState extends State<_NoteEditor> {
  final _className = TextEditingController();
  final _title = TextEditingController();
  final _body = TextEditingController();
  bool _busy = false;

  Future<void> _save() async {
    if (_title.text.trim().isEmpty) return;
    setState(() => _busy = true);
    try {
      await widget.api.createNote(
        widget.group.id,
        className: _className.text.trim(),
        title: _title.text.trim(),
        body: _body.text,
      );
      if (mounted) Navigator.of(context).pop(true);
    } catch (e) {
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('New note'),
        actions: [
          IconButton(
            onPressed: _busy ? null : _save,
            icon: _busy ? const SizedBox(height: 18, width: 18, child: CircularProgressIndicator(strokeWidth: 2))
                        : const Icon(Icons.check),
          ),
        ],
      ),
      body: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
          TextField(
            controller: _className,
            decoration: const InputDecoration(labelText: 'Class (optional)', border: OutlineInputBorder()),
          ),
          const SizedBox(height: 12),
          TextField(
            controller: _title,
            decoration: const InputDecoration(labelText: 'Title', border: OutlineInputBorder()),
          ),
          const SizedBox(height: 12),
          Expanded(child: TextField(
            controller: _body,
            maxLines: null,
            expands: true,
            keyboardType: TextInputType.multiline,
            textAlignVertical: TextAlignVertical.top,
            decoration: const InputDecoration(labelText: 'Body', border: OutlineInputBorder(), alignLabelWithHint: true),
          )),
        ]),
      ),
    );
  }
}
