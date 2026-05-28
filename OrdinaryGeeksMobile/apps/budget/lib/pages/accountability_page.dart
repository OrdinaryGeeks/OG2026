import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../store/budget_store.dart';
import '../widgets/inputs.dart';

const _categories = [
  'Dining Out', 'Shopping', 'Entertainment', 'Impulse Buy',
  'Subscription', 'Travel', 'Gambling', 'Other',
];

class AccountabilityPage extends StatelessWidget {
  const AccountabilityPage({super.key});

  @override
  Widget build(BuildContext context) {
    final store = context.watch<BudgetStore>();
    final entries = [...store.accountability]
      ..sort((a, b) => b.date.compareTo(a.date));
    final total = entries.fold<double>(0, (s, e) => s + e.amount);

    return Scaffold(
      body: entries.isEmpty
        ? const _Empty()
        : Column(
            children: [
              Container(
                width: double.infinity,
                color: Colors.orange.shade50,
                padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 16),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text('${entries.length} entries',
                      style: TextStyle(color: Colors.brown.shade800)),
                    Text(fmtFull(total),
                      style: TextStyle(color: Colors.brown.shade900, fontWeight: FontWeight.w700)),
                  ],
                ),
              ),
              Expanded(
                child: ListView.separated(
                  padding: const EdgeInsets.fromLTRB(8, 8, 8, 96),
                  itemCount: entries.length,
                  separatorBuilder: (_, __) => const SizedBox(height: 4),
                  itemBuilder: (ctx, i) {
                    final e = entries[i];
                    return Dismissible(
                      key: ValueKey(e.id),
                      direction: DismissDirection.endToStart,
                      background: Container(
                        alignment: Alignment.centerRight,
                        padding: const EdgeInsets.symmetric(horizontal: 24),
                        color: Colors.red,
                        child: const Icon(Icons.delete, color: Colors.white),
                      ),
                      onDismissed: (_) => store.removeAccountability(e.id),
                      child: Card(
                        margin: EdgeInsets.zero,
                        child: ListTile(
                          title: Row(children: [
                            Text(fmtFull(e.amount),
                              style: TextStyle(color: Colors.brown.shade900, fontWeight: FontWeight.w700)),
                            if (e.category.isNotEmpty) ...[
                              const SizedBox(width: 8),
                              Chip(label: Text(e.category, style: const TextStyle(fontSize: 11)),
                                padding: EdgeInsets.zero, materialTapTargetSize: MaterialTapTargetSize.shrinkWrap),
                            ],
                          ]),
                          subtitle: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(DateFormat.yMMMEd().format(
                                tryParseIsoDate(e.date) ?? DateTime.now())),
                              if (e.note.isNotEmpty)
                                Padding(padding: const EdgeInsets.only(top: 4), child: Text(e.note)),
                            ],
                          ),
                          onTap: () => _showEditor(context, store, existing: e),
                        ),
                      ),
                    );
                  },
                ),
              ),
            ],
          ),
      floatingActionButton: FloatingActionButton(
        onPressed: () => _showEditor(context, store),
        child: const Icon(Icons.add),
      ),
    );
  }

  void _showEditor(BuildContext context, BudgetStore store, {AccountabilityEntry? existing}) {
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _AccountabilityEditor(existing: existing, store: store),
    );
  }
}

class _Empty extends StatelessWidget {
  const _Empty();
  @override
  Widget build(BuildContext context) => const Center(
    child: Padding(
      padding: EdgeInsets.all(24),
      child: Text(
        'Log an overspend whenever it happens.\nThe extra friction is half the point.',
        textAlign: TextAlign.center, style: TextStyle(color: Colors.grey),
      ),
    ),
  );
}

class _AccountabilityEditor extends StatefulWidget {
  const _AccountabilityEditor({required this.store, this.existing});
  final AccountabilityEntry? existing;
  final BudgetStore store;
  @override
  State<_AccountabilityEditor> createState() => _AccountabilityEditorState();
}

class _AccountabilityEditorState extends State<_AccountabilityEditor> {
  late final _amount = TextEditingController(text: widget.existing?.amount.toString() ?? '');
  late final _note   = TextEditingController(text: widget.existing?.note ?? '');
  late String _date = widget.existing?.date ?? todayIso();
  late String? _category = widget.existing?.category.isNotEmpty == true ? widget.existing!.category : null;

  @override
  void dispose() { _amount.dispose(); _note.dispose(); super.dispose(); }

  Future<void> _pickDate() async {
    final initial = tryParseIsoDate(_date) ?? DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: DateTime(2000),
      lastDate: DateTime(2100),
    );
    if (picked != null) setState(() => _date = toIsoDate(picked));
  }

  void _save() {
    final amount = double.tryParse(_amount.text) ?? 0;
    if (amount <= 0) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('A positive amount is required.')));
      return;
    }
    final entry = (widget.existing ?? AccountabilityEntry(
      id: uid(), date: _date, amount: amount,
      category: _category ?? '', note: _note.text.trim(),
    )).copyWith(
      date: _date, amount: amount,
      category: _category ?? '', note: _note.text.trim(),
    );

    if (widget.existing != null) {
      widget.store.updateAccountability(entry);
    } else {
      widget.store.addAccountability(entry);
    }
    Navigator.pop(context);
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.fromLTRB(20, 20, 20, MediaQuery.of(context).viewInsets.bottom + 20),
      child: SingleChildScrollView(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(widget.existing == null ? 'Log Overspend' : 'Edit Entry',
              style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
            const SizedBox(height: 16),
            MoneyField(label: 'Amount', controller: _amount, autofocus: widget.existing == null),
            const SizedBox(height: 12),
            InkWell(
              onTap: _pickDate,
              child: InputDecorator(
                decoration: const InputDecoration(labelText: 'Date', border: OutlineInputBorder(), isDense: true),
                child: Text(DateFormat.yMMMEd().format(tryParseIsoDate(_date) ?? DateTime.now())),
              ),
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<String>(
              initialValue: _category,
              decoration: const InputDecoration(labelText: 'Category', border: OutlineInputBorder(), isDense: true),
              items: [
                const DropdownMenuItem<String>(value: null, child: Text('— none —')),
                ..._categories.map((c) => DropdownMenuItem(value: c, child: Text(c))),
              ],
              onChanged: (v) => setState(() => _category = v),
            ),
            const SizedBox(height: 12),
            LabeledTextField(label: 'Note', controller: _note, maxLines: 3,
              hint: 'What happened? What triggered it?'),
            const SizedBox(height: 20),
            Row(children: [
              Expanded(child: TextButton(onPressed: () => Navigator.pop(context), child: const Text('Cancel'))),
              const SizedBox(width: 8),
              Expanded(child: FilledButton(onPressed: _save, child: const Text('Save'))),
            ]),
          ],
        ),
      ),
    );
  }
}
