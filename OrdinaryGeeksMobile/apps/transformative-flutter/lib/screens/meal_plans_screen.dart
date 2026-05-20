import 'package:flutter/material.dart';

import '../models/meal_plan.dart';
import '../services/api_service.dart';
import 'meal_plan_detail_screen.dart';

const Map<String, ({String label, IconData icon, Color color})> kGoalMeta = {
  'bulk':      (label: 'Add Muscle / Bulk',     icon: Icons.fitness_center,    color: Color(0xFF1976D2)),
  'cut':       (label: 'Cut Fat / Lean',        icon: Icons.trending_down,     color: Color(0xFFD32F2F)),
  'maintain':  (label: 'Maintain',              icon: Icons.restaurant_menu,   color: Color(0xFF7B1FA2)),
  'healthy':   (label: 'Healthy Eating',        icon: Icons.spa,               color: Color(0xFF388E3C)),
  'lose_slow': (label: 'Lose Slowly (~½ lb)',   icon: Icons.monitor_weight,    color: Color(0xFFF57C00)),
  'lose_fast': (label: 'Lose Faster (~1½ lb)',  icon: Icons.monitor_weight,    color: Color(0xFFC62828)),
};

class MealPlansScreen extends StatefulWidget {
  const MealPlansScreen({super.key});

  @override
  State<MealPlansScreen> createState() => _MealPlansScreenState();
}

class _MealPlansScreenState extends State<MealPlansScreen> {
  String? _goalFilter;
  Future<ApiResult<List<MealPlanSummary>>>? _future;

  @override
  void initState() {
    super.initState();
    _reload();
  }

  void _reload() {
    setState(() {
      _future = ApiService.instance.listMealPlans(goal: _goalFilter);
    });
  }

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Scaffold(
      appBar: AppBar(
        title: const Text('Meal Plans'),
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(12, 12, 12, 4),
            child: SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: Row(
                children: [
                  ChoiceChip(
                    label: const Text('All'),
                    selected: _goalFilter == null,
                    onSelected: (_) {
                      _goalFilter = null;
                      _reload();
                    },
                  ),
                  for (final entry in kGoalMeta.entries) ...[
                    const SizedBox(width: 6),
                    ChoiceChip(
                      label: Text(entry.value.label),
                      avatar: Icon(entry.value.icon, size: 16,
                          color: _goalFilter == entry.key
                              ? Colors.white : entry.value.color),
                      selected: _goalFilter == entry.key,
                      selectedColor: entry.value.color,
                      labelStyle: TextStyle(
                          color: _goalFilter == entry.key
                              ? Colors.white : null),
                      onSelected: (_) {
                        _goalFilter = entry.key;
                        _reload();
                      },
                    ),
                  ],
                ],
              ),
            ),
          ),
          Expanded(
            child: FutureBuilder<ApiResult<List<MealPlanSummary>>>(
              future: _future,
              builder: (context, snap) {
                if (!snap.hasData) {
                  return const Center(child: CircularProgressIndicator());
                }
                final res = snap.data!;
                if (!res.success) {
                  return Center(
                    child: Padding(
                      padding: const EdgeInsets.all(24),
                      child: Text(res.error ?? 'Failed.',
                          textAlign: TextAlign.center,
                          style: TextStyle(color: cs.error)),
                    ),
                  );
                }
                final plans = res.data ?? const <MealPlanSummary>[];
                if (plans.isEmpty) {
                  return const Center(
                    child: Padding(
                      padding: EdgeInsets.all(24),
                      child: Text(
                        'No meal plans yet. Ask your admin to publish some, or use the web app to create them.',
                        textAlign: TextAlign.center,
                      ),
                    ),
                  );
                }
                return RefreshIndicator(
                  onRefresh: () async => _reload(),
                  child: ListView.builder(
                    padding: const EdgeInsets.all(12),
                    itemCount: plans.length,
                    itemBuilder: (_, i) => _PlanCard(plan: plans[i]),
                  ),
                );
              },
            ),
          ),
        ],
      ),
    );
  }
}

class _PlanCard extends StatelessWidget {
  const _PlanCard({required this.plan});
  final MealPlanSummary plan;

  @override
  Widget build(BuildContext context) {
    final meta = kGoalMeta[plan.goal] ??
        (label: plan.goal, icon: Icons.restaurant, color: Colors.grey);
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: InkWell(
        borderRadius: BorderRadius.circular(12),
        onTap: () => Navigator.push(
            context,
            MaterialPageRoute(
                builder: (_) => MealPlanDetailScreen(planId: plan.id))),
        child: Padding(
          padding: const EdgeInsets.all(16),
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
                                fontSize: 16, fontWeight: FontWeight.bold)),
                        Text(meta.label,
                            style: TextStyle(
                                fontSize: 12, color: meta.color)),
                      ],
                    ),
                  ),
                  const Icon(Icons.chevron_right),
                ],
              ),
              const SizedBox(height: 8),
              Text(plan.description,
                  maxLines: 3,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(fontSize: 13)),
              const SizedBox(height: 10),
              Wrap(
                spacing: 6,
                runSpacing: 4,
                children: [
                  _chip('${plan.targetCalories} kcal/day',
                      color: Theme.of(context).colorScheme.primaryContainer),
                  if (plan.targetProteinG != null)
                    _chip('P ${plan.targetProteinG}g'),
                  if (plan.targetCarbsG != null)
                    _chip('C ${plan.targetCarbsG}g'),
                  if (plan.targetFatG != null)
                    _chip('F ${plan.targetFatG}g'),
                  _chip('${plan.durationDays} days'),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _chip(String label, {Color? color}) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
        decoration: BoxDecoration(
          color: color ?? Colors.grey.shade200,
          borderRadius: BorderRadius.circular(12),
        ),
        child:
            Text(label, style: const TextStyle(fontSize: 11)),
      );
}
