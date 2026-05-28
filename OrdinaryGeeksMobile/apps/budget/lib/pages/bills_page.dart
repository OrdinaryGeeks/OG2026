import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../store/budget_store.dart';
import '../widgets/inputs.dart';

class BillsPage extends StatelessWidget {
  const BillsPage({super.key});

  @override
  Widget build(BuildContext context) {
    final store = context.watch<BudgetStore>();
    return Scaffold(
      body: store.bills.isEmpty
        ? const _Empty()
        : ListView.separated(
            padding: const EdgeInsets.fromLTRB(8, 8, 8, 96),
            itemCount: store.bills.length + 1,
            separatorBuilder: (_, __) => const SizedBox(height: 4),
            itemBuilder: (ctx, i) {
              if (i == store.bills.length) {
                return Padding(
                  padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
                  child: Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      const Text('Total monthly', style: TextStyle(fontWeight: FontWeight.w600)),
                      Text(fmtFull(store.monthlyBills),
                        style: const TextStyle(fontWeight: FontWeight.w700, color: Colors.red)),
                    ],
                  ),
                );
              }
              final b = store.bills[i];
              final mo = toMonthlyFromPeriod(b.amount, b.frequency);
              final isDebt = b.balance > 0 && b.interestRate > 0;
              return Dismissible(
                key: ValueKey(b.id),
                background: Container(
                  alignment: Alignment.centerRight,
                  padding: const EdgeInsets.symmetric(horizontal: 24),
                  color: Colors.red,
                  child: const Icon(Icons.delete, color: Colors.white),
                ),
                direction: DismissDirection.endToStart,
                confirmDismiss: (_) async {
                  final ok = await showDialog<bool>(
                    context: ctx,
                    builder: (_) => AlertDialog(
                      title: Text('Delete ${b.name}?'),
                      actions: [
                        TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
                        FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Delete')),
                      ],
                    ),
                  );
                  return ok ?? false;
                },
                onDismissed: (_) => store.removeBill(b.id),
                child: Card(
                  margin: EdgeInsets.zero,
                  child: ListTile(
                    title: Text(b.name),
                    subtitle: Text([
                      '${fmtFull(b.amount)} · ${periodLabel(b.frequency)}',
                      if (b.dueDay != null) 'day ${b.dueDay}',
                      if (isDebt) '${b.interestRate.toStringAsFixed(2)}% APR, ${fmt(b.balance)} bal',
                    ].join(' · ')),
                    trailing: Text('${fmtFull(mo)}/mo',
                      style: const TextStyle(color: Colors.red, fontWeight: FontWeight.w600)),
                    onTap: () => _showEditor(context, store, existing: b),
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

  void _showEditor(BuildContext context, BudgetStore store, {Bill? existing}) {
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _BillEditor(existing: existing, store: store),
    );
  }
}

class _Empty extends StatelessWidget {
  const _Empty();
  @override
  Widget build(BuildContext context) => const Center(
    child: Padding(
      padding: EdgeInsets.all(24),
      child: Text('No bills yet.\nTap + to add one.',
        textAlign: TextAlign.center, style: TextStyle(color: Colors.grey)),
    ),
  );
}

class _BillEditor extends StatefulWidget {
  const _BillEditor({required this.store, this.existing});
  final Bill? existing;
  final BudgetStore store;
  @override
  State<_BillEditor> createState() => _BillEditorState();
}

class _BillEditorState extends State<_BillEditor> {
  late final _name    = TextEditingController(text: widget.existing?.name ?? '');
  late final _amount  = TextEditingController(text: widget.existing?.amount.toString() ?? '');
  late final _apr     = TextEditingController(text: (widget.existing?.interestRate ?? 0) > 0 ? widget.existing!.interestRate.toString() : '');
  late final _balance = TextEditingController(text: (widget.existing?.balance ?? 0) > 0 ? widget.existing!.balance.toString() : '');
  late final _dueDay  = TextEditingController(text: widget.existing?.dueDay?.toString() ?? '');
  late Period  _frequency = widget.existing?.frequency ?? Period.monthly;
  late String? _startDate = widget.existing?.startDate;

  @override
  void dispose() {
    _name.dispose(); _amount.dispose(); _apr.dispose();
    _balance.dispose(); _dueDay.dispose();
    super.dispose();
  }

  bool get _needsStartDate =>
    _frequency == Period.quarterly || _frequency == Period.yearly || _frequency == Period.biweekly;

  void _save() {
    final name = _name.text.trim();
    final amount = double.tryParse(_amount.text) ?? 0;
    if (name.isEmpty || amount <= 0) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Name and a positive payment are required.')));
      return;
    }
    final apr     = double.tryParse(_apr.text)     ?? 0;
    final balance = double.tryParse(_balance.text) ?? 0;
    final dueDay  = int.tryParse(_dueDay.text);

    if (widget.existing != null) {
      widget.store.updateBill(widget.existing!.copyWith(
        name: name, amount: amount, interestRate: apr, balance: balance,
        frequency: _frequency, dueDay: dueDay, startDate: _needsStartDate ? _startDate : null,
      ));
    } else {
      widget.store.addBill(Bill(
        id: uid(), name: name, amount: amount,
        interestRate: apr, balance: balance, frequency: _frequency,
        dueDay: dueDay, startDate: _needsStartDate ? _startDate : null,
      ));
    }
    Navigator.pop(context);
  }

  Future<void> _pickStart() async {
    final initial = tryParseIsoDate(_startDate) ?? DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: DateTime(2000),
      lastDate: DateTime(2100),
    );
    if (picked != null) setState(() => _startDate = toIsoDate(picked));
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.fromLTRB(20, 20, 20, MediaQuery.of(context).viewInsets.bottom + 20),
      child: SingleChildScrollView(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(widget.existing == null ? 'Add Bill' : 'Edit Bill',
              style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
            const SizedBox(height: 16),
            LabeledTextField(label: 'Bill name', controller: _name, autofocus: widget.existing == null,
              hint: 'e.g. Rent, Car loan, Credit card'),
            const SizedBox(height: 12),
            MoneyField(label: 'Payment', controller: _amount),
            const SizedBox(height: 12),
            DropdownButtonFormField<Period>(
              initialValue: _frequency,
              decoration: const InputDecoration(labelText: 'Frequency', border: OutlineInputBorder(), isDense: true),
              items: Period.values.map((p) => DropdownMenuItem(value: p, child: Text(periodLabel(p)))).toList(),
              onChanged: (v) { if (v != null) setState(() => _frequency = v); },
            ),
            const SizedBox(height: 12),
            Row(children: [
              Expanded(child: MoneyField(label: 'Balance (optional)', controller: _balance)),
              const SizedBox(width: 8),
              Expanded(child: TextField(
                controller: _apr,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                decoration: const InputDecoration(
                  labelText: 'APR %', border: OutlineInputBorder(), isDense: true,
                ),
              )),
            ]),
            const SizedBox(height: 12),
            IntField(label: 'Due day of month (optional, 1–31)', controller: _dueDay),
            if (_needsStartDate) ...[
              const SizedBox(height: 12),
              InkWell(
                onTap: _pickStart,
                child: InputDecorator(
                  decoration: const InputDecoration(
                    labelText: 'Start date',
                    helperText: 'Anchors quarterly / yearly / biweekly schedule',
                    border: OutlineInputBorder(),
                    isDense: true,
                  ),
                  child: Text(_startDate == null
                    ? 'Tap to choose'
                    : DateFormat.yMMMd().format(tryParseIsoDate(_startDate!) ?? DateTime.now())),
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
