import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../models/models.dart';
import '../services/group_note_take_api.dart';

class AssignmentsScreen extends StatefulWidget {
  const AssignmentsScreen({super.key, required this.api, required this.group});
  final GroupNoteTakeApi api;
  final StudyGroup group;

  @override
  State<AssignmentsScreen> createState() => _AssignmentsScreenState();
}

class _AssignmentsScreenState extends State<AssignmentsScreen> {
  List<AssignmentUpdate> _updates = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() { super.initState(); _load(); }

  @override
  void didUpdateWidget(covariant AssignmentsScreen old) {
    super.didUpdateWidget(old);
    if (old.group.id != widget.group.id) _load();
  }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      _updates = await widget.api.listAssignmentUpdates(widget.group.id);
    } catch (e) {
      _error = e.toString().replaceFirst('Exception: ', '');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _create() async {
    final className = TextEditingController();
    final assignmentName = TextEditingController();
    final description = TextEditingController();
    String changeType = 'due_date';
    DateTime? newDueDate;

    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(builder: (ctx, setSt) => AlertDialog(
        title: const Text('Post assignment update'),
        content: SingleChildScrollView(child: Column(mainAxisSize: MainAxisSize.min, children: [
          TextField(controller: className, autofocus: true,
            decoration: const InputDecoration(labelText: 'Class', border: OutlineInputBorder())),
          const SizedBox(height: 12),
          TextField(controller: assignmentName,
            decoration: const InputDecoration(labelText: 'Assignment', border: OutlineInputBorder())),
          const SizedBox(height: 12),
          DropdownButtonFormField<String>(
            initialValue: changeType,
            decoration: const InputDecoration(labelText: 'Change type', border: OutlineInputBorder()),
            items: const [
              DropdownMenuItem(value: 'due_date', child: Text('Due date changed')),
              DropdownMenuItem(value: 'scope', child: Text('Scope changed')),
              DropdownMenuItem(value: 'other', child: Text('Other update')),
            ],
            onChanged: (v) => setSt(() => changeType = v ?? 'other'),
          ),
          if (changeType == 'due_date') ...[
            const SizedBox(height: 12),
            Row(children: [
              Expanded(child: Text(newDueDate == null
                  ? 'No new date'
                  : DateFormat.yMd().add_jm().format(newDueDate!.toLocal()))),
              TextButton.icon(
                icon: const Icon(Icons.event),
                label: const Text('Pick'),
                onPressed: () async {
                  final d = await showDatePicker(
                    context: ctx,
                    firstDate: DateTime.now().subtract(const Duration(days: 1)),
                    lastDate: DateTime.now().add(const Duration(days: 365)),
                    initialDate: DateTime.now(),
                  );
                  if (d == null) return;
                  final t = await showTimePicker(context: ctx, initialTime: TimeOfDay.now());
                  if (t == null) return;
                  setSt(() => newDueDate = DateTime(d.year, d.month, d.day, t.hour, t.minute));
                },
              ),
            ]),
          ],
          const SizedBox(height: 12),
          TextField(controller: description, maxLines: 3,
            decoration: const InputDecoration(labelText: 'Description', border: OutlineInputBorder())),
        ])),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Post')),
        ],
      )),
    );

    if (ok != true || className.text.trim().isEmpty || assignmentName.text.trim().isEmpty) return;
    await widget.api.postAssignmentUpdate(
      widget.group.id,
      className: className.text.trim(),
      assignmentName: assignmentName.text.trim(),
      changeType: changeType,
      description: description.text.trim(),
      newDueDate: changeType == 'due_date' ? newDueDate : null,
    );
    _load();
  }

  String _label(String t) {
    switch (t) {
      case 'due_date': return 'Due date changed';
      case 'scope':    return 'Scope changed';
      default:         return 'Update';
    }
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
                  child: _updates.isEmpty
                      ? ListView(children: const [Padding(padding: EdgeInsets.all(24), child: Text('No assignment updates.'))])
                      : ListView.builder(
                          itemCount: _updates.length,
                          itemBuilder: (_, i) {
                            final u = _updates[i];
                            return Card(
                              margin: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                              child: ListTile(
                                title: Text('${u.className} — ${u.assignmentName}'),
                                subtitle: Text(
                                  '${_label(u.changeType)}'
                                  '${u.newDueDate != null ? "\nNew due date: ${DateFormat.yMd().add_jm().format(u.newDueDate!.toLocal())}" : ""}'
                                  '${u.description.isNotEmpty ? "\n${u.description}" : ""}'
                                  '\n${u.authorDisplayName}',
                                ),
                                isThreeLine: true,
                              ),
                            );
                          },
                        ),
                ),
      floatingActionButton: FloatingActionButton(onPressed: _create, child: const Icon(Icons.add)),
    );
  }
}
