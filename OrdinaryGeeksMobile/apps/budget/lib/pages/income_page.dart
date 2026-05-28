import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../store/budget_store.dart';
import '../widgets/inputs.dart';

class IncomePage extends StatelessWidget {
  const IncomePage({super.key});

  @override
  Widget build(BuildContext context) {
    final store = context.watch<BudgetStore>();
    return Scaffold(
      body: store.incomes.isEmpty
        ? const _EmptyIncomes()
        : ListView.separated(
            padding: const EdgeInsets.fromLTRB(8, 8, 8, 96),
            itemCount: store.incomes.length + 1,
            separatorBuilder: (_, __) => const SizedBox(height: 4),
            itemBuilder: (ctx, i) {
              if (i == store.incomes.length) {
                return Padding(
                  padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
                  child: Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      const Text('Monthly equivalent total',
                        style: TextStyle(fontWeight: FontWeight.w600)),
                      Text(fmtFull(store.monthlyIncome),
                        style: const TextStyle(fontWeight: FontWeight.w700, color: Colors.green)),
                    ],
                  ),
                );
              }
              final inc = store.incomes[i];
              return Dismissible(
                key: ValueKey(inc.id),
                background: Container(
                  alignment: Alignment.centerRight,
                  padding: const EdgeInsets.symmetric(horizontal: 24),
                  color: Colors.red,
                  child: const Icon(Icons.delete, color: Colors.white),
                ),
                direction: DismissDirection.endToStart,
                confirmDismiss: (_) async => _confirm(ctx, 'Delete ${inc.name}?'),
                onDismissed: (_) => store.removeIncome(inc.id),
                child: Card(
                  margin: EdgeInsets.zero,
                  child: ListTile(
                    title: Text(inc.name),
                    subtitle: Text('${fmtFull(inc.amount)} · ${periodLabel(inc.period)}'),
                    trailing: Text('${fmtFull(toMonthlyFromPeriod(inc.amount, inc.period))}/mo',
                      style: const TextStyle(color: Colors.green, fontWeight: FontWeight.w600)),
                    onTap: () => _showEditor(context, store, existing: inc),
                  ),
                ),
              );
            },
          ),
      floatingActionButton: FloatingActionButton(
        onPressed: () => _showEditor(context, store),
        child: const Icon(Icons.add),
      ),
    );
  }

  static Future<bool> _confirm(BuildContext ctx, String msg) async {
    final ok = await showDialog<bool>(
      context: ctx,
      builder: (_) => AlertDialog(
        title: Text(msg),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Delete')),
        ],
      ),
    );
    return ok ?? false;
  }

  void _showEditor(BuildContext context, BudgetStore store, {Income? existing}) {
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _IncomeEditor(existing: existing, store: store),
    );
  }
}

class _EmptyIncomes extends StatelessWidget {
  const _EmptyIncomes();
  @override
  Widget build(BuildContext context) => const Center(
    child: Padding(
      padding: EdgeInsets.all(24),
      child: Text('No income sources yet.\nTap + to add your first one.',
        textAlign: TextAlign.center, style: TextStyle(color: Colors.grey)),
    ),
  );
}

class _IncomeEditor extends StatefulWidget {
  const _IncomeEditor({required this.store, this.existing});
  final Income? existing;
  final BudgetStore store;
  @override
  State<_IncomeEditor> createState() => _IncomeEditorState();
}

class _IncomeEditorState extends State<_IncomeEditor> {
  late final _name = TextEditingController(text: widget.existing?.name ?? '');
  late final _amount = TextEditingController(text: widget.existing?.amount.toString() ?? '');
  late Period _period = widget.existing?.period ?? Period.monthly;

  @override
  void dispose() { _name.dispose(); _amount.dispose(); super.dispose(); }

  void _save() {
    final name = _name.text.trim();
    final amount = double.tryParse(_amount.text) ?? 0;
    if (name.isEmpty || amount <= 0) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Name and a positive amount are required.')));
      return;
    }
    if (widget.existing != null) {
      widget.store.updateIncome(widget.existing!.copyWith(name: name, amount: amount, period: _period));
    } else {
      widget.store.addIncome(Income(id: uid(), name: name, amount: amount, period: _period));
    }
    Navigator.pop(context);
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.fromLTRB(20, 20, 20, MediaQuery.of(context).viewInsets.bottom + 20),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(widget.existing == null ? 'Add Income' : 'Edit Income',
            style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
          const SizedBox(height: 16),
          LabeledTextField(label: 'Source name', controller: _name, autofocus: widget.existing == null,
            hint: 'e.g. Salary, Freelance'),
          const SizedBox(height: 12),
          MoneyField(label: 'Amount', controller: _amount),
          const SizedBox(height: 12),
          DropdownButtonFormField<Period>(
            initialValue: _period,
            decoration: const InputDecoration(labelText: 'Period', border: OutlineInputBorder(), isDense: true),
            items: const [Period.weekly, Period.biweekly, Period.monthly, Period.yearly]
              .map((p) => DropdownMenuItem(value: p, child: Text(periodLabel(p))))
              .toList(),
            onChanged: (v) { if (v != null) setState(() => _period = v); },
          ),
          const SizedBox(height: 20),
          Row(children: [
            Expanded(child: TextButton(onPressed: () => Navigator.pop(context), child: const Text('Cancel'))),
            const SizedBox(width: 8),
            Expanded(child: FilledButton(onPressed: _save, child: const Text('Save'))),
          ]),
        ],
      ),
    );
  }
}
