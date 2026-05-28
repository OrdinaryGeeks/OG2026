import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../store/budget_store.dart';

class DashboardPage extends StatelessWidget {
  const DashboardPage({super.key});

  @override
  Widget build(BuildContext context) {
    final store = context.watch<BudgetStore>();
    final income    = store.monthlyIncome;
    final bills     = store.monthlyBills;
    final interest  = store.monthlyInterest;
    final planned   = store.monthlyPlanned;
    final unplanned = store.monthlyUnplanned;
    final savings   = store.monthlySavings;
    final goal      = store.savingsGoal;
    final isEmpty   = store.incomes.isEmpty && store.bills.isEmpty;

    return SafeArea(
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            const Text('Monthly Overview', style: TextStyle(fontSize: 20, fontWeight: FontWeight.w700)),
            const SizedBox(height: 16),
            _StatGrid(items: [
              _Stat('Income',           income,    Colors.green),
              _Stat('Bills',            bills,     Colors.red),
              _Stat('Interest cost',    interest,  Colors.orange),
              _Stat('Planned',          planned,   Colors.purple),
              _Stat('Unplanned buffer', unplanned, Colors.blue),
              _Stat('Savings', savings, savings >= 0 ? Colors.teal : Colors.red.shade700),
            ]),
            if (income > 0) ...[
              const SizedBox(height: 20),
              _BreakdownBar(income: income, bills: bills, planned: planned, unplanned: unplanned, savings: savings),
            ],
            if (goal > 0) ...[
              const SizedBox(height: 20),
              _GoalCard(goal: goal, monthlySavings: savings),
            ],
            if (isEmpty) ...[
              const SizedBox(height: 24),
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(20),
                  child: Column(
                    children: const [
                      Text('Get started by adding your income and bills.',
                        style: TextStyle(fontSize: 14), textAlign: TextAlign.center),
                      SizedBox(height: 8),
                      Text('Use the bottom tabs.', style: TextStyle(color: Colors.grey, fontSize: 13)),
                    ],
                  ),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _Stat {
  const _Stat(this.label, this.value, this.color);
  final String label;
  final double value;
  final Color color;
}

class _StatGrid extends StatelessWidget {
  const _StatGrid({required this.items});
  final List<_Stat> items;

  @override
  Widget build(BuildContext context) {
    return GridView.count(
      crossAxisCount: 2,
      shrinkWrap: true,
      mainAxisSpacing: 12,
      crossAxisSpacing: 12,
      childAspectRatio: 1.7,
      physics: const NeverScrollableScrollPhysics(),
      children: items.map((it) => _StatCard(stat: it)).toList(),
    );
  }
}

class _StatCard extends StatelessWidget {
  const _StatCard({required this.stat});
  final _Stat stat;
  @override
  Widget build(BuildContext context) {
    return Card(
      color: stat.color.withValues(alpha: 0.08),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: stat.color.withValues(alpha: 0.25)),
      ),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Text(stat.label.toUpperCase(),
              style: TextStyle(fontSize: 11, fontWeight: FontWeight.w600, letterSpacing: 0.6, color: stat.color)),
            const SizedBox(height: 4),
            Text(fmt(stat.value),
              style: TextStyle(fontSize: 22, fontWeight: FontWeight.w700, color: stat.color)),
          ],
        ),
      ),
    );
  }
}

class _BreakdownBar extends StatelessWidget {
  const _BreakdownBar({
    required this.income, required this.bills, required this.planned,
    required this.unplanned, required this.savings,
  });
  final double income, bills, planned, unplanned, savings;

  double _pct(double v) => income > 0 ? (v / income).clamp(0.0, 1.0) : 0.0;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('Income breakdown', style: TextStyle(fontWeight: FontWeight.w600, fontSize: 14)),
            const SizedBox(height: 12),
            ClipRRect(
              borderRadius: BorderRadius.circular(4),
              child: Row(
                children: [
                  Expanded(flex: (_pct(bills)     * 1000).round(), child: Container(height: 16, color: Colors.red.shade400)),
                  Expanded(flex: (_pct(planned)   * 1000).round(), child: Container(height: 16, color: Colors.purple.shade400)),
                  Expanded(flex: (_pct(unplanned) * 1000).round(), child: Container(height: 16, color: Colors.blue.shade400)),
                  Expanded(flex: (_pct(savings > 0 ? savings : 0) * 1000).round(),
                    child: Container(height: 16, color: Colors.green.shade400)),
                ],
              ),
            ),
            const SizedBox(height: 10),
            Wrap(spacing: 12, runSpacing: 4, children: const [
              _LegendDot(c: Colors.red,    l: 'Bills'),
              _LegendDot(c: Colors.purple, l: 'Planned'),
              _LegendDot(c: Colors.blue,   l: 'Unplanned'),
              _LegendDot(c: Colors.green,  l: 'Savings'),
            ]),
          ],
        ),
      ),
    );
  }
}

class _LegendDot extends StatelessWidget {
  const _LegendDot({required this.c, required this.l});
  final Color c;
  final String l;
  @override
  Widget build(BuildContext context) {
    return Row(mainAxisSize: MainAxisSize.min, children: [
      Container(width: 10, height: 10, decoration: BoxDecoration(color: c, shape: BoxShape.circle)),
      const SizedBox(width: 4),
      Text(l, style: const TextStyle(fontSize: 12)),
    ]);
  }
}

class _GoalCard extends StatelessWidget {
  const _GoalCard({required this.goal, required this.monthlySavings});
  final double goal;
  final double monthlySavings;
  @override
  Widget build(BuildContext context) {
    final monthsToGoal = monthlySavings > 0 ? (goal / monthlySavings).ceil() : null;
    return Card(
      color: Colors.amber.shade50,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Savings Goal: ${fmt(goal)}',
              style: TextStyle(color: Colors.brown.shade800, fontWeight: FontWeight.w700)),
            const SizedBox(height: 6),
            if (monthsToGoal != null)
              Text('Reached in $monthsToGoal months at ${fmt(monthlySavings)}/mo',
                style: TextStyle(color: Colors.brown.shade800))
            else
              Text('Increase savings to reach your goal',
                style: TextStyle(color: Colors.red.shade800)),
          ],
        ),
      ),
    );
  }
}
