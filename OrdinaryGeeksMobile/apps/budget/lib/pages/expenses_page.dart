import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../store/budget_store.dart';
import '../widgets/inputs.dart';

class ExpensesPage extends StatelessWidget {
  const ExpensesPage({super.key});

  @override
  Widget build(BuildContext context) {
    final store = context.watch<BudgetStore>();
    final planned   = store.expenses.where((e) => e.type == ExpenseType.planned).toList();
    final unplanned = store.expenses.where((e) => e.type == ExpenseType.unplanned).toList();

    return Scaffold(
      body: store.expenses.isEmpty
        ? const _Empty()
        : ListView(
            padding: const EdgeInsets.fromLTRB(8, 8, 8, 96),
            children: [
              if (planned.isNotEmpty) ...[
                _SectionHeader('Planned', store.monthlyPlanned, Colors.purple),
                for (final e in planned) _ExpenseTile(e: e, store: store),
                const SizedBox(height: 12),
              ],
              if (unplanned.isNotEmpty) ...[
                _SectionHeader('Unplanned / buffer', store.monthlyUnplanned, Colors.blue),
                for (final e in unplanned) _ExpenseTile(e: e, store: store),
              ],
            ],
          ),
      floatingActionButton: FloatingActionButton(
        onPressed: () => _showEditor(context, store),
        child: const Icon(Icons.add),
      ),
    );
  }

  void _showEditor(BuildContext context, BudgetStore store, {Expense? existing}) {
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _ExpenseEditor(existing: existing, store: store),
    );
  }
}

class _Empty extends StatelessWidget {
  const _Empty();
  @override
  Widget build(BuildContext context) => const Center(
    child: Padding(
      padding: EdgeInsets.all(24),
      child: Text('No expenses yet.\nTap + to add one.',
        textAlign: TextAlign.center, style: TextStyle(color: Colors.grey)),
    ),
  );
}

class _SectionHeader extends StatelessWidget {
  const _SectionHeader(this.title, this.total, this.color);
  final String title;
  final double total;
  final Color color;
  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(8, 12, 8, 6),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(title, style: TextStyle(color: color, fontWeight: FontWeight.w700)),
          Text('${fmtFull(total)}/mo',
            style: TextStyle(color: color, fontWeight: FontWeight.w600)),
        ],
      ),
    );
  }
}

class _ExpenseTile extends StatelessWidget {
  const _ExpenseTile({required this.e, required this.store});
  final Expense e;
  final BudgetStore store;

  @override
  Widget build(BuildContext context) {
    final mo = toMonthlyFromExpense(e.amount, e.frequency);
    return Dismissible(
      key: ValueKey(e.id),
      background: Container(
        alignment: Alignment.centerRight,
        padding: const EdgeInsets.symmetric(horizontal: 24),
        color: Colors.red,
        child: const Icon(Icons.delete, color: Colors.white),
      ),
      direction: DismissDirection.endToStart,
      onDismissed: (_) => store.removeExpense(e.id),
      child: Card(
        margin: const EdgeInsets.symmetric(vertical: 2),
        child: ListTile(
          dense: true,
          title: Text(e.name),
          subtitle: Text('${fmtFull(e.amount)} · ${expenseFrequencyLabel(e.frequency)}'),
          trailing: Text(
            e.frequency == ExpenseFrequency.oneTime
              ? (e.dueDate != null
                  ? DateFormat.MMMd().format(tryParseIsoDate(e.dueDate!) ?? DateTime.now())
                  : 'one-time')
              : '${fmtFull(mo)}/mo',
            style: TextStyle(
              color: e.type == ExpenseType.planned ? Colors.purple : Colors.blue,
              fontWeight: FontWeight.w600,
            ),
          ),
          onTap: () => showModalBottomSheet<void>(
            context: context,
            isScrollControlled: true,
            builder: (_) => _ExpenseEditor(existing: e, store: store),
          ),
        ),
      ),
    );
  }
}

class _ExpenseEditor extends StatefulWidget {
  const _ExpenseEditor({required this.store, this.existing});
  final Expense? existing;
  final BudgetStore store;
  @override
  State<_ExpenseEditor> createState() => _ExpenseEditorState();
}

class _ExpenseEditorState extends State<_ExpenseEditor> {
  late final _name   = TextEditingController(text: widget.existing?.name ?? '');
  late final _amount = TextEditingController(text: widget.existing?.amount.toString() ?? '');
  late ExpenseType _type           = widget.existing?.type      ?? ExpenseType.planned;
  late ExpenseFrequency _frequency = widget.existing?.frequency ?? ExpenseFrequency.monthly;
  late String? _dueDate = widget.existing?.dueDate;

  @override
  void dispose() { _name.dispose(); _amount.dispose(); super.dispose(); }

  Future<void> _pickDate() async {
    final initial = tryParseIsoDate(_dueDate) ?? DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: DateTime(2000),
      lastDate: DateTime(2100),
    );
    if (picked != null) setState(() => _dueDate = toIsoDate(picked));
  }

  void _save() {
    final name = _name.text.trim();
    final amount = double.tryParse(_amount.text) ?? 0;
    if (name.isEmpty || amount <= 0) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Name and a positive amount are required.')));
      return;
    }
    if (widget.existing != null) {
      widget.store.updateExpense(widget.existing!.copyWith(
        name: name, amount: amount, type: _type, frequency: _frequency,
        dueDate: _frequency == ExpenseFrequency.oneTime ? _dueDate : null,
      ));
    } else {
      widget.store.addExpense(Expense(
        id: uid(), name: name, amount: amount, type: _type, frequency: _frequency,
        dueDate: _frequency == ExpenseFrequency.oneTime ? _dueDate : null,
      ));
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
            Text(widget.existing == null ? 'Add Expense' : 'Edit Expense',
              style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
            const SizedBox(height: 16),
            LabeledTextField(label: 'Name', controller: _name, autofocus: widget.existing == null,
              hint: 'e.g. Groceries, Gym, Car repair'),
            const SizedBox(height: 12),
            MoneyField(label: 'Amount', controller: _amount),
            const SizedBox(height: 12),
            SegmentedButton<ExpenseType>(
              segments: const [
                ButtonSegment(value: ExpenseType.planned,   label: Text('Planned'),   icon: Icon(Icons.event_available)),
                ButtonSegment(value: ExpenseType.unplanned, label: Text('Unplanned'), icon: Icon(Icons.help_outline)),
              ],
              selected: {_type},
              onSelectionChanged: (s) => setState(() => _type = s.first),
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<ExpenseFrequency>(
              initialValue: _frequency,
              decoration: const InputDecoration(labelText: 'Frequency', border: OutlineInputBorder(), isDense: true),
              items: ExpenseFrequency.values.map((f) =>
                DropdownMenuItem(value: f, child: Text(expenseFrequencyLabel(f)))).toList(),
              onChanged: (v) { if (v != null) setState(() => _frequency = v); },
            ),
            if (_frequency == ExpenseFrequency.oneTime) ...[
              const SizedBox(height: 12),
              InkWell(
                onTap: _pickDate,
                child: InputDecorator(
                  decoration: const InputDecoration(
                    labelText: 'Due date', border: OutlineInputBorder(), isDense: true,
                  ),
                  child: Text(_dueDate == null
                    ? 'Tap to choose'
                    : DateFormat.yMMMd().format(tryParseIsoDate(_dueDate!) ?? DateTime.now())),
                ),
              ),
            ],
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
