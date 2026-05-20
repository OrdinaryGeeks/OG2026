import 'package:flutter/material.dart';

import '../models/food_item.dart';
import '../models/meal_plan.dart';
import '../services/api_service.dart';
import 'grocery_list_detail_screen.dart';
import 'meal_plans_screen.dart';

/// Day-by-day view of one meal plan. Shows the goal/macro header,
/// expandable days with per-meal-slot grouping, per-item caloric
/// breakdown chips, an Enroll/Unenroll button, and a Grocery List
/// preview that can be saved as a real list.
class MealPlanDetailScreen extends StatefulWidget {
  const MealPlanDetailScreen({super.key, required this.planId});

  final String planId;

  @override
  State<MealPlanDetailScreen> createState() => _MealPlanDetailScreenState();
}

class _MealPlanDetailScreenState extends State<MealPlanDetailScreen> {
  Future<ApiResult<MealPlanDetail>>? _future;
  bool _busy = false;

  @override
  void initState() {
    super.initState();
    _reload();
  }

  void _reload() {
    setState(() {
      _future = ApiService.instance.getMealPlan(widget.planId);
    });
  }

  Future<void> _enroll(MealPlanDetail plan) async {
    setState(() => _busy = true);
    try {
      final today = DateTime.now().toIso8601String().substring(0, 10);
      final res = await ApiService.instance.enrollInPlan(
        mealPlanId: plan.id,
        startDate: today,
        targetCalories: plan.targetCalories,
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(
        content: Text(res.success
            ? 'Enrolled in ${plan.name}'
            : 'Failed: ${res.error}'),
      ));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _generateGrocery(MealPlanDetail plan, {required bool save}) async {
    setState(() => _busy = true);
    try {
      final res = await ApiService.instance.generateGroceryList(
        mealPlanId: plan.id,
        save: save,
      );
      if (!mounted) return;
      if (!res.success || res.data == null) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
            content: Text('Could not build list: ${res.error ?? "unknown"}')));
        return;
      }
      if (save) {
        Navigator.push(context, MaterialPageRoute(
          builder: (_) => GroceryListDetailScreen(listId: res.data!.id),
        ));
      } else {
        await _showGroceryPreview(plan, res.data!);
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _showGroceryPreview(MealPlanDetail plan, GroceryListData preview) {
    // Group by category, alphabetical.
    final byCat = <String, List<GroceryListItem>>{};
    for (final i in preview.items) {
      byCat.putIfAbsent(i.category, () => []).add(i);
    }
    final cats = byCat.keys.toList()..sort();

    return showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (ctx) => DraggableScrollableSheet(
        expand: false,
        initialChildSize: 0.85,
        maxChildSize: 0.95,
        builder: (_, scrollCtrl) => Column(
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 16, 16, 8),
              child: Row(
                children: [
                  const Icon(Icons.shopping_cart),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text('Grocery list for ${plan.name}',
                        style: const TextStyle(
                            fontSize: 16, fontWeight: FontWeight.bold)),
                  ),
                  TextButton(
                    onPressed: () {
                      Navigator.pop(ctx);
                      _generateGrocery(plan, save: true);
                    },
                    child: const Text('Save'),
                  ),
                ],
              ),
            ),
            const Divider(height: 1),
            Expanded(
              child: ListView(
                controller: scrollCtrl,
                padding: const EdgeInsets.all(16),
                children: [
                  for (final cat in cats) ...[
                    Padding(
                      padding: const EdgeInsets.only(top: 8, bottom: 4),
                      child: Text(cat.toUpperCase(),
                          style: TextStyle(
                              fontSize: 11,
                              fontWeight: FontWeight.bold,
                              color: Colors.grey.shade700)),
                    ),
                    for (final i in byCat[cat]!)
                      ListTile(
                        dense: true,
                        leading: const Icon(Icons.label_outline, size: 18),
                        title: Text(i.name),
                        trailing: Text(
                          '${_round1(i.quantity)} ${i.unit}',
                          style: const TextStyle(
                              fontFeatures: [FontFeature.tabularFigures()]),
                        ),
                      ),
                  ],
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _showSubstitutions(MealPlanItem item) async {
    final cs = Theme.of(context).colorScheme;
    // Kick off the network call; show the dialog with the note immediately.
    final future = ApiService.instance.getMealPlanSubstitutions(item.id);

    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text('Swap: ${item.name}'),
        content: SizedBox(
          width: 360,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (item.substitutionNote != null &&
                  item.substitutionNote!.isNotEmpty)
                Container(
                  padding: const EdgeInsets.all(10),
                  margin: const EdgeInsets.only(bottom: 12),
                  decoration: BoxDecoration(
                    color: cs.primaryContainer,
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Icon(Icons.lightbulb_outline,
                          size: 18, color: cs.onPrimaryContainer),
                      const SizedBox(width: 6),
                      Expanded(
                          child: Text(item.substitutionNote!,
                              style: TextStyle(
                                  fontSize: 13,
                                  color: cs.onPrimaryContainer))),
                    ],
                  ),
                ),
              FutureBuilder<ApiResult<List<FoodItem>>>(
                future: future,
                builder: (_, snap) {
                  if (!snap.hasData) {
                    return const Padding(
                      padding: EdgeInsets.symmetric(vertical: 12),
                      child: Center(child: CircularProgressIndicator()),
                    );
                  }
                  final foods = snap.data!.data ?? const <FoodItem>[];
                  if (foods.isEmpty) {
                    return Text(
                      (item.substitutionNote ?? '').isEmpty
                          ? 'No substitutions configured.'
                          : 'See suggestion above. The admin can also link specific foods.',
                      style: TextStyle(color: Colors.grey.shade700),
                    );
                  }
                  return Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text('Alternates:',
                          style:
                              TextStyle(fontWeight: FontWeight.bold)),
                      const SizedBox(height: 6),
                      for (final f in foods)
                        Padding(
                          padding: const EdgeInsets.symmetric(vertical: 4),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(f.name,
                                  style: const TextStyle(
                                      fontWeight: FontWeight.w600)),
                              Text(
                                '${f.servingSize} ${f.servingUnit} · '
                                '${f.nutrition.calories?.toStringAsFixed(0) ?? "?"} kcal · '
                                'P ${f.nutrition.proteinG?.toStringAsFixed(0) ?? "?"}g · '
                                'C ${f.nutrition.totalCarbsG?.toStringAsFixed(0) ?? "?"}g · '
                                'F ${f.nutrition.totalFatG?.toStringAsFixed(0) ?? "?"}g',
                                style: const TextStyle(fontSize: 12),
                              ),
                            ],
                          ),
                        ),
                    ],
                  );
                },
              ),
            ],
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx),
            child: const Text('Close'),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Meal Plan')),
      body: FutureBuilder<ApiResult<MealPlanDetail>>(
        future: _future,
        builder: (context, snap) {
          if (!snap.hasData) {
            return const Center(child: CircularProgressIndicator());
          }
          final res = snap.data!;
          if (!res.success || res.data == null) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Text(res.error ?? 'Failed to load.',
                    textAlign: TextAlign.center),
              ),
            );
          }
          return _buildContent(res.data!);
        },
      ),
    );
  }

  Widget _buildContent(MealPlanDetail plan) {
    final meta = kGoalMeta[plan.goal] ??
        (label: plan.goal, icon: Icons.restaurant, color: Colors.grey);
    return RefreshIndicator(
      onRefresh: () async => _reload(),
      child: ListView(
        padding: const EdgeInsets.all(12),
        children: [
          _header(plan, meta),
          const SizedBox(height: 8),
          _actionsRow(plan),
          if (_busy) ...[
            const SizedBox(height: 8),
            const LinearProgressIndicator(),
          ],
          const SizedBox(height: 12),
          ...plan.days.map((d) => _dayTile(d)),
        ],
      ),
    );
  }

  Widget _header(MealPlanDetail plan,
      ({String label, IconData icon, Color color}) meta) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                CircleAvatar(
                    backgroundColor: meta.color,
                    child: Icon(meta.icon, color: Colors.white, size: 20)),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(plan.name,
                          style: const TextStyle(
                              fontSize: 18, fontWeight: FontWeight.bold)),
                      Text(meta.label,
                          style: TextStyle(
                              fontSize: 12, color: meta.color)),
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: 10),
            Text(plan.description, style: const TextStyle(fontSize: 13)),
            const SizedBox(height: 12),
            Wrap(
              spacing: 6,
              runSpacing: 4,
              children: [
                _miniChip('${plan.targetCalories} kcal/day',
                    bg: Theme.of(context).colorScheme.primaryContainer),
                if (plan.targetProteinG != null)
                  _miniChip('Protein ${plan.targetProteinG}g',
                      bg: Colors.green.shade100),
                if (plan.targetCarbsG != null)
                  _miniChip('Carbs ${plan.targetCarbsG}g',
                      bg: Colors.orange.shade100),
                if (plan.targetFatG != null)
                  _miniChip('Fat ${plan.targetFatG}g',
                      bg: Colors.blue.shade100),
                _miniChip('${plan.durationDays} days'),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Widget _actionsRow(MealPlanDetail plan) {
    return Row(
      children: [
        Expanded(
          child: FilledButton.icon(
            onPressed: _busy ? null : () => _enroll(plan),
            icon: const Icon(Icons.bookmark_add),
            label: const Text('Enroll in Plan'),
          ),
        ),
        const SizedBox(width: 8),
        Expanded(
          child: OutlinedButton.icon(
            onPressed: _busy ? null : () => _generateGrocery(plan, save: false),
            icon: const Icon(Icons.shopping_cart),
            label: const Text('Grocery List'),
          ),
        ),
      ],
    );
  }

  Widget _dayTile(MealPlanDay day) {
    // Group items by meal slot.
    final groups = <String, List<MealPlanItem>>{};
    for (final i in day.items) {
      groups.putIfAbsent(i.mealSlot, () => []).add(i);
    }
    return Card(
      child: ExpansionTile(
        initiallyExpanded: day.dayNumber == 1,
        title: Row(
          children: [
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Day ${day.dayNumber}',
                      style: const TextStyle(fontWeight: FontWeight.bold)),
                  Text(day.label,
                      style: TextStyle(
                          fontSize: 11, color: Colors.grey.shade700)),
                ],
              ),
            ),
          ],
        ),
        subtitle: Padding(
          padding: const EdgeInsets.only(top: 6),
          child: Wrap(
            spacing: 4,
            runSpacing: 4,
            children: [
              _miniChip('${day.calories.round()} kcal',
                  bg: Colors.grey.shade200, dense: true),
              _miniChip('P ${day.proteinG.round()}g',
                  bg: Colors.green.shade100, dense: true),
              _miniChip('C ${day.carbsG.round()}g',
                  bg: Colors.orange.shade100, dense: true),
              _miniChip('F ${day.fatG.round()}g',
                  bg: Colors.blue.shade100, dense: true),
            ],
          ),
        ),
        children: [
          for (final entry in groups.entries) ...[
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 8, 16, 4),
              child: Align(
                alignment: Alignment.centerLeft,
                child: Text(entry.key.toUpperCase(),
                    style: TextStyle(
                        fontSize: 11,
                        fontWeight: FontWeight.bold,
                        color: Colors.grey.shade700)),
              ),
            ),
            for (final item in entry.value) _itemRow(item),
            const SizedBox(height: 4),
          ],
        ],
      ),
    );
  }

  Widget _itemRow(MealPlanItem item) {
    final n = item.itemNutrition;
    final hasSubs = (item.substitutionNote != null &&
            item.substitutionNote!.isNotEmpty) ||
        item.substituteFoodIds.isNotEmpty;
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 4),
      child: Container(
        padding: const EdgeInsets.all(10),
        decoration: BoxDecoration(
          color: Colors.grey.shade50,
          border: Border.all(color: Colors.grey.shade200),
          borderRadius: BorderRadius.circular(8),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(
                    '${_round1(item.quantity)} ${item.unit} · ${item.name}',
                    style: const TextStyle(fontWeight: FontWeight.w600),
                  ),
                ),
                _miniChip(item.groceryCategory, dense: true),
                if (hasSubs)
                  IconButton(
                    icon: const Icon(Icons.swap_horiz, size: 18),
                    tooltip: 'Substitutions',
                    visualDensity: VisualDensity.compact,
                    onPressed: () => _showSubstitutions(item),
                  ),
              ],
            ),
            if (item.preparationNote != null &&
                item.preparationNote!.isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(top: 2),
                child: Text(item.preparationNote!,
                    style: TextStyle(
                        fontSize: 11,
                        fontStyle: FontStyle.italic,
                        color: Colors.grey.shade700)),
              ),
            const SizedBox(height: 6),
            if (n != null)
              Wrap(
                spacing: 4,
                runSpacing: 4,
                children: [
                  _miniChip('${(n.calories ?? 0).round()} kcal', dense: true),
                  _miniChip('P ${(n.proteinG ?? 0).round()}g',
                      bg: Colors.green.shade100, dense: true),
                  _miniChip('C ${(n.totalCarbsG ?? 0).round()}g',
                      bg: Colors.orange.shade100, dense: true),
                  _miniChip('F ${(n.totalFatG ?? 0).round()}g',
                      bg: Colors.blue.shade100, dense: true),
                  if (n.dietaryFiberG != null && n.dietaryFiberG! > 0)
                    _miniChip('Fiber ${n.dietaryFiberG!.round()}g',
                        bg: Colors.purple.shade50, dense: true),
                ],
              )
            else
              Text(
                'Caloric breakdown unavailable — admin can link this item to a food.',
                style: TextStyle(
                    fontSize: 11, color: Colors.grey.shade600),
              ),
          ],
        ),
      ),
    );
  }

  Widget _miniChip(String label, {Color? bg, bool dense = false}) {
    return Container(
      padding: EdgeInsets.symmetric(
          horizontal: dense ? 6 : 8, vertical: dense ? 2 : 3),
      decoration: BoxDecoration(
        color: bg ?? Colors.grey.shade200,
        borderRadius: BorderRadius.circular(10),
      ),
      child: Text(label, style: TextStyle(fontSize: dense ? 10 : 11)),
    );
  }

  String _round1(double x) {
    if (x == x.roundToDouble()) return x.toStringAsFixed(0);
    return x.toStringAsFixed(1);
  }
}
