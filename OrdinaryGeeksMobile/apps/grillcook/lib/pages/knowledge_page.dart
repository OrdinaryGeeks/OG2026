import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../store/grillcook_store.dart';
import '../widgets/inputs.dart';
import '../widgets/method_dropdown.dart';

class KnowledgePage extends StatefulWidget {
  const KnowledgePage({super.key});
  @override
  State<KnowledgePage> createState() => _KnowledgePageState();
}

class _KnowledgePageState extends State<KnowledgePage> {
  String _search = '';
  CookingMethod? _methodFilter;
  KnowledgeSource? _sourceFilter;

  @override
  Widget build(BuildContext context) {
    final store = context.watch<GrillCookStore>();
    final all = store.entries;
    final filtered = all.where((e) {
      if (_search.isNotEmpty) {
        final needle = _search.toLowerCase();
        if (!e.food.toLowerCase().contains(needle) &&
            !(e.cut?.toLowerCase().contains(needle) ?? false)) return false;
      }
      if (_methodFilter != null && e.method != _methodFilter) return false;
      if (_sourceFilter != null && e.source != _sourceFilter) return false;
      return true;
    }).toList()
      ..sort((a, b) {
        final c = a.food.compareTo(b.food);
        if (c != 0) return c;
        return cookingMethodToWire(a.method).compareTo(cookingMethodToWire(b.method));
      });

    return Scaffold(
      body: SafeArea(
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(12, 12, 12, 0),
              child: Column(
                children: [
                  TextField(
                    decoration: const InputDecoration(
                      isDense: true,
                      labelText: 'Search food or cut',
                      prefixIcon: Icon(Icons.search),
                      border: OutlineInputBorder(),
                    ),
                    onChanged: (v) => setState(() => _search = v),
                  ),
                  const SizedBox(height: 8),
                  Row(
                    children: [
                      Expanded(
                        child: DropdownButtonFormField<CookingMethod?>(
                          initialValue: _methodFilter,
                          isExpanded: true,
                          decoration: const InputDecoration(
                            isDense: true, labelText: 'Method', border: OutlineInputBorder(),
                          ),
                          items: [
                            const DropdownMenuItem(value: null, child: Text('All methods')),
                            ...CookingMethod.values.map((m) =>
                              DropdownMenuItem(value: m, child: Text(methodLabel(m)))),
                          ],
                          onChanged: (v) => setState(() => _methodFilter = v),
                        ),
                      ),
                      const SizedBox(width: 8),
                      SegmentedButton<KnowledgeSource?>(
                        showSelectedIcon: false,
                        segments: const [
                          ButtonSegment(value: null, label: Text('All')),
                          ButtonSegment(value: KnowledgeSource.system, label: Text('Curated')),
                          ButtonSegment(value: KnowledgeSource.user,   label: Text('Mine')),
                        ],
                        selected: {_sourceFilter},
                        onSelectionChanged: (s) =>
                          setState(() => _sourceFilter = s.first),
                      ),
                    ],
                  ),
                ],
              ),
            ),
            const SizedBox(height: 8),
            if (store.loadingEntries) const LinearProgressIndicator(),
            if (store.entriesError != null)
              Padding(
                padding: const EdgeInsets.all(12),
                child: Text(store.entriesError!, style: const TextStyle(color: Colors.red)),
              ),
            Expanded(
              child: filtered.isEmpty
                ? const Center(child: Padding(
                    padding: EdgeInsets.all(24),
                    child: Text('No cards match those filters.', style: TextStyle(color: Colors.grey)),
                  ))
                : RefreshIndicator(
                    onRefresh: store.refreshEntries,
                    child: ListView.separated(
                      padding: const EdgeInsets.fromLTRB(8, 0, 8, 96),
                      itemCount: filtered.length,
                      separatorBuilder: (_, __) => const SizedBox(height: 4),
                      itemBuilder: (ctx, i) => _EntryTile(entry: filtered[i]),
                    ),
                  ),
            ),
          ],
        ),
      ),
      floatingActionButton: FloatingActionButton(
        onPressed: () => _showEditor(context, store),
        child: const Icon(Icons.add),
      ),
    );
  }

  static void _showEditor(BuildContext context, GrillCookStore store, {KnowledgeEntry? existing}) {
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _KnowledgeEditor(existing: existing, store: store),
    );
  }
}

class _EntryTile extends StatelessWidget {
  const _EntryTile({required this.entry});
  final KnowledgeEntry entry;

  @override
  Widget build(BuildContext context) {
    final store = context.read<GrillCookStore>();
    final isUser = entry.source == KnowledgeSource.user;

    final summary = <String>[
      if (entry.tempF != null)           '${entry.tempF}°F',
      if (entry.timeMinutes != null)     '${fmtMinutes(entry.timeMinutes)}${entry.timeUnit != null ? " ${entry.timeUnit}" : ""}',
      if (entry.internalTargetF != null) 'to ${entry.internalTargetF}°F internal',
    ].join(' · ');

    final card = Card(
      margin: EdgeInsets.zero,
      child: ListTile(
        leading: Icon(
          isUser ? Icons.person : Icons.verified,
          color: isUser ? const Color(0xffe65100) : Colors.green,
        ),
        title: Text(entry.title, maxLines: 1, overflow: TextOverflow.ellipsis),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(methodLabel(entry.method)),
            if (summary.isNotEmpty)
              Text(summary, style: const TextStyle(fontSize: 12)),
          ],
        ),
        isThreeLine: summary.isNotEmpty,
        onTap: () => _KnowledgePageState._showEditor(context, store, existing: entry),
      ),
    );

    // Swipe to delete — only on own cards.
    if (!isUser) return card;

    return Dismissible(
      key: ValueKey(entry.id),
      direction: DismissDirection.endToStart,
      background: Container(
        alignment: Alignment.centerRight,
        padding: const EdgeInsets.symmetric(horizontal: 24),
        color: Colors.red,
        child: const Icon(Icons.delete, color: Colors.white),
      ),
      confirmDismiss: (_) async {
        final ok = await showDialog<bool>(
          context: context,
          builder: (c) => AlertDialog(
            title: Text('Delete "${entry.title}"?'),
            actions: [
              TextButton(onPressed: () => Navigator.pop(c, false), child: const Text('Cancel')),
              FilledButton(onPressed: () => Navigator.pop(c, true), child: const Text('Delete')),
            ],
          ),
        );
        return ok ?? false;
      },
      onDismissed: (_) async {
        try {
          await store.removeEntry(entry.id);
        } catch (e) {
          if (context.mounted) {
            ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
          }
        }
      },
      child: card,
    );
  }
}

// ── Editor bottom sheet ─────────────────────────────────────────────────────

class _KnowledgeEditor extends StatefulWidget {
  const _KnowledgeEditor({required this.store, this.existing});
  final KnowledgeEntry? existing;
  final GrillCookStore  store;
  @override
  State<_KnowledgeEditor> createState() => _KnowledgeEditorState();
}

class _KnowledgeEditorState extends State<_KnowledgeEditor> {
  late final _food   = TextEditingController(text: widget.existing?.food ?? '');
  late final _cut    = TextEditingController(text: widget.existing?.cut ?? '');
  late final _temp   = TextEditingController(text: widget.existing?.tempF?.toString() ?? '');
  late final _time   = TextEditingController(text: widget.existing?.timeMinutes?.toString() ?? '');
  late final _unit   = TextEditingController(text: widget.existing?.timeUnit ?? 'total');
  late final _intern = TextEditingController(text: widget.existing?.internalTargetF?.toString() ?? '');
  late final _notes  = TextEditingController(text: widget.existing?.notes ?? '');
  late CookingMethod _method = widget.existing?.method ?? CookingMethod.grill;

  bool get _readonly => widget.existing?.source == KnowledgeSource.system;

  @override
  void dispose() {
    _food.dispose(); _cut.dispose(); _temp.dispose(); _time.dispose();
    _unit.dispose(); _intern.dispose(); _notes.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final food = _food.text.trim();
    if (food.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Food is required.')));
      return;
    }
    int? parseInt(String s) => s.trim().isEmpty ? null : int.tryParse(s.trim());

    final req = KnowledgeWriteRequest(
      food: food,
      cut: _cut.text.trim().isEmpty ? null : _cut.text.trim(),
      method: _method,
      tempF: parseInt(_temp.text),
      timeMinutes: parseInt(_time.text),
      timeUnit: _unit.text.trim().isEmpty ? null : _unit.text.trim(),
      internalTargetF: parseInt(_intern.text),
      notes: _notes.text.trim().isEmpty ? null : _notes.text.trim(),
    );

    try {
      if (widget.existing != null && !_readonly) {
        await widget.store.updateEntry(widget.existing!.id, req);
      } else {
        await widget.store.addEntry(req);
      }
      if (mounted) Navigator.pop(context);
    } catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.fromLTRB(20, 20, 20, MediaQuery.of(context).viewInsets.bottom + 20),
      child: SingleChildScrollView(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(
              _readonly
                ? 'Curated card (read-only)'
                : widget.existing == null ? 'Add card' : 'Edit card',
              style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700),
            ),
            if (_readonly) ...[
              const SizedBox(height: 8),
              const Text(
                'Save your version after a cook instead — your card will be picked over the curated one next time.',
                style: TextStyle(color: Colors.grey, fontSize: 12),
              ),
            ],
            const SizedBox(height: 16),
            AbsorbPointer(
              absorbing: _readonly,
              child: Opacity(
                opacity: _readonly ? 0.7 : 1,
                child: Column(
                  children: [
                    LabeledTextField(label: 'Food', controller: _food, autofocus: widget.existing == null,
                      hint: 'e.g. Chicken, Salmon, Asparagus'),
                    const SizedBox(height: 12),
                    LabeledTextField(label: 'Cut / form', controller: _cut, hint: 'e.g. Breast, boneless'),
                    const SizedBox(height: 12),
                    MethodDropdown(value: _method, onChanged: (v) => setState(() => _method = v)),
                    const SizedBox(height: 12),
                    Row(children: [
                      Expanded(child: IntField(label: 'Temp', controller: _temp, suffix: '°F')),
                      const SizedBox(width: 8),
                      Expanded(child: IntField(label: 'Internal target', controller: _intern, suffix: '°F')),
                    ]),
                    const SizedBox(height: 12),
                    Row(children: [
                      Expanded(child: IntField(label: 'Time', controller: _time, suffix: 'min')),
                      const SizedBox(width: 8),
                      Expanded(child: LabeledTextField(label: 'Time unit', controller: _unit,
                        hint: 'total / per side / per lb')),
                    ]),
                    const SizedBox(height: 12),
                    LabeledTextField(label: 'Notes', controller: _notes, maxLines: 4,
                      hint: 'Tips, doneness cues, what to watch for.'),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 20),
            Row(children: [
              Expanded(child: TextButton(onPressed: () => Navigator.pop(context), child: const Text('Close'))),
              const SizedBox(width: 8),
              if (!_readonly)
                Expanded(child: FilledButton(onPressed: _save, child: const Text('Save'))),
            ]),
          ],
        ),
      ),
    );
  }
}
