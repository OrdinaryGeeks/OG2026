import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../models/models.dart';
import '../services/group_note_take_api.dart';

class QuizAlertsScreen extends StatefulWidget {
  const QuizAlertsScreen({super.key, required this.api, required this.group});
  final GroupNoteTakeApi api;
  final StudyGroup group;

  @override
  State<QuizAlertsScreen> createState() => _QuizAlertsScreenState();
}

class _QuizAlertsScreenState extends State<QuizAlertsScreen> {
  List<QuizAlert> _alerts = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() { super.initState(); _load(); }

  @override
  void didUpdateWidget(covariant QuizAlertsScreen old) {
    super.didUpdateWidget(old);
    if (old.group.id != widget.group.id) _load();
  }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      _alerts = await widget.api.listQuizAlerts(widget.group.id);
    } catch (e) {
      _error = e.toString().replaceFirst('Exception: ', '');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _create() async {
    final className = TextEditingController();
    final description = TextEditingController();
    DateTime? expectedAt;

    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(builder: (ctx, setSt) => AlertDialog(
        title: const Text('Post a quiz alert'),
        content: SingleChildScrollView(child: Column(mainAxisSize: MainAxisSize.min, children: [
          TextField(controller: className, autofocus: true,
            decoration: const InputDecoration(labelText: 'Class', border: OutlineInputBorder())),
          const SizedBox(height: 12),
          TextField(controller: description, maxLines: 3,
            decoration: const InputDecoration(labelText: "What's covered", border: OutlineInputBorder())),
          const SizedBox(height: 12),
          Row(children: [
            Expanded(child: Text(expectedAt == null
                ? 'No date set'
                : DateFormat.yMd().add_jm().format(expectedAt!.toLocal()))),
            TextButton.icon(
              icon: const Icon(Icons.event),
              label: const Text('When'),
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
                setSt(() => expectedAt = DateTime(d.year, d.month, d.day, t.hour, t.minute));
              },
            ),
          ]),
        ])),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Post')),
        ],
      )),
    );

    if (ok != true || className.text.trim().isEmpty) return;
    await widget.api.postQuizAlert(widget.group.id,
        className: className.text.trim(), description: description.text.trim(), expectedAt: expectedAt);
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
                  child: _alerts.isEmpty
                      ? ListView(children: const [Padding(padding: EdgeInsets.all(24), child: Text('No quiz alerts.'))])
                      : ListView.builder(
                          itemCount: _alerts.length,
                          itemBuilder: (_, i) {
                            final a = _alerts[i];
                            return Card(
                              color: Theme.of(context).colorScheme.secondaryContainer,
                              margin: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                              child: ListTile(
                                leading: const Icon(Icons.warning_amber_outlined),
                                title: Text('${a.className} — ${a.description}'),
                                subtitle: Text(
                                  '${a.authorDisplayName}'
                                  '${a.expectedAt != null ? "  ·  expected ${DateFormat.MMMd().add_jm().format(a.expectedAt!.toLocal())}" : ""}',
                                ),
                              ),
                            );
                          },
                        ),
                ),
      floatingActionButton: FloatingActionButton(onPressed: _create, child: const Icon(Icons.add)),
    );
  }
}
