import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import '../models/nutrition_facts.dart';
import '../models/meal_entry.dart';
import '../providers/app_provider.dart';
import 'nutrition_facts_form.dart';

/// Full-screen daily nutrition breakdown for a given day.
/// Accessible by tapping the calorie banner on the home screen.
class DailyNutritionScreen extends StatelessWidget {
  const DailyNutritionScreen({super.key, required this.date});
  final DateTime date;

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<AppProvider>();
    final meals = provider.meals;
    final nutrition = provider.dailyNutrition;
    final caloriesIn = provider.totalCaloriesEaten;
    final caloriesBurned = provider.totalCaloriesBurned;
    final net = provider.netCalories;
    final cs = Theme.of(context).colorScheme;

    return Scaffold(
      appBar: AppBar(
        title: Text(
          DateFormat('MMM d — Daily Nutrition').format(date),
          style: const TextStyle(fontSize: 16),
        ),
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          // ── Calorie summary ────────────────────────────────────────────
          Card(
            color: cs.primaryContainer.withOpacity(0.5),
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceAround,
                children: [
                  _CalPart('Eaten', caloriesIn, Icons.restaurant, cs.primary),
                  if (caloriesBurned > 0) ...[
                    Icon(Icons.remove,
                        color: cs.onSurfaceVariant, size: 18),
                    _CalPart('Burned', caloriesBurned, Icons.bolt, cs.secondary),
                    Icon(Icons.drag_handle,
                        color: cs.onSurfaceVariant, size: 18),
                  ],
                  _CalPart(
                    'Net',
                    net,
                    Icons.balance,
                    net <= 0 ? Colors.green : cs.error,
                    bold: true,
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),

          // ── Macro bar ──────────────────────────────────────────────────
          if (!nutrition.isEmpty) ...[
            _MacroSummaryCard(nutrition: nutrition),
            const SizedBox(height: 16),
          ],

          // ── Per-meal breakdown ─────────────────────────────────────────
          _SectionHeader('Meal Breakdown'),
          ...meals.map((m) => _MealNutritionRow(meal: m)),
          const SizedBox(height: 16),

          // ── Daily totals label ─────────────────────────────────────────
          if (!nutrition.isEmpty) ...[
            _SectionHeader('Daily Totals'),
            NutritionLabel(
              nutrition: nutrition,
              title: 'Total for ${DateFormat("MMM d").format(date)}',
            ),
            const SizedBox(height: 16),
          ],

          // ── DV progress bars ───────────────────────────────────────────
          if (_hasDVData(nutrition)) ...[
            _SectionHeader('% Daily Value Progress'),
            _DVProgressCard(nutrition: nutrition),
            const SizedBox(height: 24),
          ],
        ],
      ),
    );
  }

  bool _hasDVData(NutritionFacts n) =>
      n.totalFatG != null ||
      n.sodiumMg != null ||
      n.totalCarbsG != null ||
      n.proteinG != null ||
      n.calciumMg != null ||
      n.ironMg != null;
}

class _CalPart extends StatelessWidget {
  const _CalPart(this.label, this.value, this.icon, this.color,
      {this.bold = false});
  final String label;
  final int value;
  final IconData icon;
  final Color color;
  final bool bold;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Icon(icon, color: color, size: 20),
        const SizedBox(height: 4),
        Text(
          value == 0 ? '—' : '$value',
          style: TextStyle(
              color: color,
              fontSize: 20,
              fontWeight: bold ? FontWeight.bold : FontWeight.w600),
        ),
        Text(label,
            style: TextStyle(color: color, fontSize: 11)),
        Text('kcal',
            style: TextStyle(color: color.withOpacity(0.7), fontSize: 10)),
      ],
    );
  }
}

class _MacroSummaryCard extends StatelessWidget {
  const _MacroSummaryCard({required this.nutrition});
  final NutritionFacts nutrition;

  @override
  Widget build(BuildContext context) {
    final p = (nutrition.proteinG ?? 0) * 4;
    final c = (nutrition.totalCarbsG ?? 0) * 4;
    final f = (nutrition.totalFatG ?? 0) * 9;
    final total = p + c + f;

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Macro Split',
                style: Theme.of(context).textTheme.titleSmall),
            const SizedBox(height: 10),
            if (total > 0) ...[
              ClipRRect(
                borderRadius: BorderRadius.circular(8),
                child: Row(
                  children: [
                    if (p > 0)
                      Expanded(
                          flex: (p / total * 100).round(),
                          child: Container(
                              height: 20,
                              color: Colors.blue,
                              alignment: Alignment.center,
                              child: Text(
                                  '${(p / total * 100).round()}%',
                                  style: const TextStyle(
                                      color: Colors.white,
                                      fontSize: 10,
                                      fontWeight: FontWeight.bold)))),
                    if (c > 0)
                      Expanded(
                          flex: (c / total * 100).round(),
                          child: Container(
                              height: 20,
                              color: Colors.orange,
                              alignment: Alignment.center,
                              child: Text(
                                  '${(c / total * 100).round()}%',
                                  style: const TextStyle(
                                      color: Colors.white,
                                      fontSize: 10,
                                      fontWeight: FontWeight.bold)))),
                    if (f > 0)
                      Expanded(
                          flex: (f / total * 100).round(),
                          child: Container(
                              height: 20,
                              color: Colors.green,
                              alignment: Alignment.center,
                              child: Text(
                                  '${(f / total * 100).round()}%',
                                  style: const TextStyle(
                                      color: Colors.white,
                                      fontSize: 10,
                                      fontWeight: FontWeight.bold)))),
                  ],
                ),
              ),
              const SizedBox(height: 8),
            ],
            Row(
              children: [
                _MacroLegend(
                  'Protein',
                  nutrition.proteinG != null
                      ? '${nutrition.proteinG!.round()}g'
                      : '—',
                  '${p.round()} kcal',
                  Colors.blue,
                ),
                const SizedBox(width: 16),
                _MacroLegend(
                  'Carbs',
                  nutrition.totalCarbsG != null
                      ? '${nutrition.totalCarbsG!.round()}g'
                      : '—',
                  '${c.round()} kcal',
                  Colors.orange,
                ),
                const SizedBox(width: 16),
                _MacroLegend(
                  'Fat',
                  nutrition.totalFatG != null
                      ? '${nutrition.totalFatG!.round()}g'
                      : '—',
                  '${f.round()} kcal',
                  Colors.green,
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _MacroLegend extends StatelessWidget {
  const _MacroLegend(this.label, this.grams, this.kcal, this.color);
  final String label;
  final String grams;
  final String kcal;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
                width: 10,
                height: 10,
                decoration: BoxDecoration(
                    color: color, shape: BoxShape.circle)),
            const SizedBox(width: 4),
            Text(label, style: const TextStyle(fontSize: 12)),
          ],
        ),
        Text(grams,
            style: TextStyle(
                fontWeight: FontWeight.bold,
                fontSize: 14,
                color: color)),
        Text(kcal,
            style: const TextStyle(fontSize: 10, color: Colors.grey)),
      ],
    );
  }
}

class _SectionHeader extends StatelessWidget {
  const _SectionHeader(this.title);
  final String title;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8, top: 4),
      child: Text(title,
          style: Theme.of(context).textTheme.titleSmall?.copyWith(
                color: Theme.of(context).colorScheme.primary,
                fontWeight: FontWeight.bold,
              )),
    );
  }
}

class _MealNutritionRow extends StatelessWidget {
  const _MealNutritionRow({required this.meal});
  final MealEntry meal;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final unitLabel =
        meal.sizeUnit.isNotEmpty ? ' ${meal.sizeUnit}' : '';

    return Card(
      margin: const EdgeInsets.only(bottom: 6),
      child: ListTile(
        dense: true,
        leading: Icon(
          meal.type == 'drink' ? Icons.local_drink : Icons.restaurant,
          size: 18,
          color: cs.primary,
        ),
        title: Text(meal.name,
            style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 14)),
        subtitle: Text([
          '${meal.size}$unitLabel',
          if (meal.calories != null) '${meal.calories} kcal',
          if (meal.timeEaten != null) '@ ${meal.timeEaten}',
          if (meal.nutrition.proteinG != null)
            'P ${meal.nutrition.proteinG!.round()}g',
          if (meal.nutrition.totalCarbsG != null)
            'C ${meal.nutrition.totalCarbsG!.round()}g',
          if (meal.nutrition.totalFatG != null)
            'F ${meal.nutrition.totalFatG!.round()}g',
        ].join(' • '),
            style: const TextStyle(fontSize: 12)),
        trailing: meal.nutrition.isEmpty
            ? null
            : Icon(Icons.info_outline, size: 16, color: cs.outline),
      ),
    );
  }
}

class _DVProgressCard extends StatelessWidget {
  const _DVProgressCard({required this.nutrition});
  final NutritionFacts nutrition;

  @override
  Widget build(BuildContext context) {
    final items = <_DVItem>[
      if (nutrition.totalFatG != null)
        _DVItem('Total Fat', nutrition.totalFatG!, DailyValues.totalFatG, 'g'),
      if (nutrition.saturatedFatG != null)
        _DVItem('Saturated Fat', nutrition.saturatedFatG!,
            DailyValues.saturatedFatG, 'g'),
      if (nutrition.cholesterolMg != null)
        _DVItem('Cholesterol', nutrition.cholesterolMg!,
            DailyValues.cholesterolMg, 'mg'),
      if (nutrition.sodiumMg != null)
        _DVItem('Sodium', nutrition.sodiumMg!, DailyValues.sodiumMg, 'mg'),
      if (nutrition.totalCarbsG != null)
        _DVItem('Total Carbs', nutrition.totalCarbsG!,
            DailyValues.totalCarbsG, 'g'),
      if (nutrition.dietaryFiberG != null)
        _DVItem('Dietary Fiber', nutrition.dietaryFiberG!,
            DailyValues.dietaryFiberG, 'g'),
      if (nutrition.addedSugarsG != null)
        _DVItem('Added Sugars', nutrition.addedSugarsG!,
            DailyValues.addedSugarsG, 'g'),
      if (nutrition.proteinG != null)
        _DVItem('Protein', nutrition.proteinG!, DailyValues.proteinG, 'g'),
      if (nutrition.calciumMg != null)
        _DVItem('Calcium', nutrition.calciumMg!, DailyValues.calciumMg, 'mg'),
      if (nutrition.ironMg != null)
        _DVItem('Iron', nutrition.ironMg!, DailyValues.ironMg, 'mg'),
      if (nutrition.potassiumMg != null)
        _DVItem('Potassium', nutrition.potassiumMg!,
            DailyValues.potassiumMg, 'mg'),
    ];

    if (items.isEmpty) return const SizedBox.shrink();

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          children: items
              .map((item) => _DVBar(item: item))
              .toList(),
        ),
      ),
    );
  }
}

class _DVItem {
  final String label;
  final double value;
  final double dv;
  final String unit;
  const _DVItem(this.label, this.value, this.dv, this.unit);
  double get pct => (value / dv).clamp(0.0, 1.5);
  int get pctInt => (value / dv * 100).round();
}

class _DVBar extends StatelessWidget {
  const _DVBar({required this.item});
  final _DVItem item;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final over = item.pctInt > 100;
    final barColor = over ? cs.error : cs.primary;

    return Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: Column(
        children: [
          Row(
            children: [
              Expanded(
                child: Text(item.label,
                    style: const TextStyle(fontSize: 12)),
              ),
              Text(
                '${item.value.round()}${item.unit} / ${item.pctInt}% DV',
                style: TextStyle(
                    fontSize: 11,
                    fontWeight: FontWeight.w600,
                    color: over ? cs.error : cs.onSurfaceVariant),
              ),
            ],
          ),
          const SizedBox(height: 3),
          ClipRRect(
            borderRadius: BorderRadius.circular(4),
            child: LinearProgressIndicator(
              value: item.pct.clamp(0.0, 1.0),
              minHeight: 7,
              backgroundColor: cs.surfaceContainerHighest,
              valueColor: AlwaysStoppedAnimation(barColor),
            ),
          ),
        ],
      ),
    );
  }
}
