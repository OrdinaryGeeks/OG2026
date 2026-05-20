import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import '../models/nutrition_facts.dart';
import '../providers/app_provider.dart';
import 'nutrition_facts_form.dart';

enum _Period { week, month, threeMonths, sixMonths, year }

extension _PeriodExt on _Period {
  String get label {
    switch (this) {
      case _Period.week:        return '7 Days';
      case _Period.month:       return '1 Month';
      case _Period.threeMonths: return '3 Months';
      case _Period.sixMonths:   return '6 Months';
      case _Period.year:        return '1 Year';
    }
  }

  DateTime get from {
    final now = DateTime.now();
    switch (this) {
      case _Period.week:
        return now.subtract(const Duration(days: 6));
      case _Period.month:
        // Safe month arithmetic — avoids negative month issues
        final m = now.month - 1;
        return m < 1
            ? DateTime(now.year - 1, 12 + m, now.day)
            : DateTime(now.year, m, now.day);
      case _Period.threeMonths:
        final m = now.month - 3;
        return m < 1
            ? DateTime(now.year - 1, 12 + m, now.day)
            : DateTime(now.year, m, now.day);
      case _Period.sixMonths:
        final m = now.month - 6;
        return m < 1
            ? DateTime(now.year - 1, 12 + m, now.day)
            : DateTime(now.year, m, now.day);
      case _Period.year:
        return DateTime(now.year - 1, now.month, now.day);
    }
  }
}

class StatsScreen extends StatefulWidget {
  const StatsScreen({super.key});
  @override
  State<StatsScreen> createState() => _StatsScreenState();
}

class _StatsScreenState extends State<StatsScreen>
    with SingleTickerProviderStateMixin {
  _Period _period = _Period.week;
  PeriodStats? _stats;
  bool _loading = false;
  late TabController _tabController;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 3, vsync: this);
    _load();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    final provider = context.read<AppProvider>();
    final days =
        await provider.getStatsForRange(_period.from, DateTime.now());
    if (mounted) {
      setState(() {
        _stats = PeriodStats(days: days, label: _period.label);
        _loading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final distUnit =
        context.watch<AppProvider>().unitSettings.distanceUnit;
    return Scaffold(
      appBar: AppBar(
        title: const Text('Trends & Stats'),
        centerTitle: true,
        bottom: TabBar(
          controller: _tabController,
          tabs: const [
            Tab(icon: Icon(Icons.dashboard_outlined), text: 'Overview'),
            Tab(icon: Icon(Icons.egg_outlined), text: 'Nutrition'),
            Tab(icon: Icon(Icons.calendar_today_outlined), text: 'Daily Log'),
          ],
        ),
      ),
      body: Column(
        children: [
          // ── Period selector ────────────────────────────────────────────
          Container(
            color: Theme.of(context).colorScheme.surface,
            padding:
                const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
            child: SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: Row(
                children: _Period.values.map((p) {
                  return Padding(
                    padding: const EdgeInsets.only(right: 8),
                    child: ChoiceChip(
                      label: Text(p.label),
                      selected: _period == p,
                      onSelected: (_) {
                        setState(() => _period = p);
                        _load();
                      },
                    ),
                  );
                }).toList(),
              ),
            ),
          ),
          const Divider(height: 1),
          Expanded(
            child: _loading || _stats == null
                ? const Center(child: CircularProgressIndicator())
                : TabBarView(
                    controller: _tabController,
                    children: [
                      _OverviewTab(stats: _stats!, distUnit: distUnit),
                      _NutritionTab(stats: _stats!),
                      _DailyLogTab(stats: _stats!, distUnit: distUnit),
                    ],
                  ),
          ),
        ],
      ),
    );
  }
}

// ══════════════════════════════════════════════════════════════════════════════
// OVERVIEW TAB
// ══════════════════════════════════════════════════════════════════════════════

class _OverviewTab extends StatelessWidget {
  const _OverviewTab({required this.stats, required this.distUnit});
  final PeriodStats stats;
  final String distUnit;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final days = stats.days;
    final maxCal = days
        .map((d) => d.caloriesIn)
        .fold<int>(0, (a, b) => a > b ? a : b);

    return ListView(
      padding: const EdgeInsets.all(12),
      children: [
        _SectionLabel('Summary — ${stats.label}'),
        // Summary grid
        GridView.count(
          crossAxisCount: 2,
          shrinkWrap: true,
          physics: const NeverScrollableScrollPhysics(),
          crossAxisSpacing: 8,
          mainAxisSpacing: 8,
          childAspectRatio: 1.65,
          children: [
            _StatCard(
              label: 'Avg Cal / Day',
              value: stats.avgCaloriesIn < 1
                  ? '—'
                  : stats.avgCaloriesIn.round().toString(),
              sub: 'kcal eaten',
              icon: Icons.local_fire_department,
              bgColor: cs.primaryContainer,
              fgColor: cs.onPrimaryContainer,
            ),
            _StatCard(
              label: 'Avg Burned / Day',
              value: stats.avgCaloriesBurned < 1
                  ? '—'
                  : stats.avgCaloriesBurned.round().toString(),
              sub: 'kcal burned',
              icon: Icons.bolt,
              bgColor: cs.secondaryContainer,
              fgColor: cs.onSecondaryContainer,
            ),
            _StatCard(
              label: 'Total Distance',
              value: stats.totalDistance < 0.01
                  ? '—'
                  : stats.totalDistance.toStringAsFixed(1),
              sub: distUnit,
              icon: Icons.straighten,
              bgColor: cs.tertiaryContainer,
              fgColor: cs.onTertiaryContainer,
            ),
            _StatCard(
              label: 'Net Calories',
              value: stats.totalCaloriesIn == 0
                  ? '—'
                  : stats.totalNetCalories.toString(),
              sub: 'total for period',
              icon: Icons.balance,
              bgColor: stats.totalNetCalories < 0
                  ? Colors.green.shade100
                  : cs.errorContainer,
              fgColor: stats.totalNetCalories < 0
                  ? Colors.green.shade900
                  : cs.onErrorContainer,
            ),
            _StatCard(
              label: 'Lifting Days',
              value: '${stats.weightliftingDays}',
              sub: 'of ${days.length} days',
              icon: Icons.fitness_center,
              bgColor: cs.primaryContainer,
              fgColor: cs.onPrimaryContainer,
            ),
            _StatCard(
              label: 'Cardio Days',
              value: '${stats.cardioDays}',
              sub: 'of ${days.length} days',
              icon: Icons.directions_run,
              bgColor: cs.secondaryContainer,
              fgColor: cs.onSecondaryContainer,
            ),
          ],
        ),
        const SizedBox(height: 20),

        // Calorie bar chart
        if (maxCal > 0) ...[
          _SectionLabel('Calories In — ${stats.label}'),
          _CalorieBarChart(days: days, maxCal: maxCal),
          const SizedBox(height: 20),
        ],

        // Calorie balance line
        if (stats.totalCaloriesIn > 0 || stats.totalCaloriesBurned > 0) ...[
          _SectionLabel('Calorie Balance'),
          _CalorieBalanceCard(stats: stats),
          const SizedBox(height: 20),
        ],

        // Activity heatmap
        _SectionLabel('Activity Heatmap'),
        _ActivityGrid(days: days),
        const SizedBox(height: 24),
      ],
    );
  }
}

class _CalorieBalanceCard extends StatelessWidget {
  const _CalorieBalanceCard({required this.stats});
  final PeriodStats stats;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final eaten = stats.totalCaloriesIn;
    final burned = stats.totalCaloriesBurned;
    final net = stats.totalNetCalories;

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          children: [
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceAround,
              children: [
                _BalancePart('Eaten', eaten, Icons.restaurant, cs.primary),
                Text('−',
                    style: Theme.of(context)
                        .textTheme
                        .headlineSmall
                        ?.copyWith(color: cs.onSurfaceVariant)),
                _BalancePart('Burned', burned, Icons.bolt, cs.secondary),
                Text('=',
                    style: Theme.of(context)
                        .textTheme
                        .headlineSmall
                        ?.copyWith(color: cs.onSurfaceVariant)),
                _BalancePart(
                  'Net',
                  net,
                  Icons.balance,
                  net <= 0 ? Colors.green : cs.error,
                  bold: true,
                ),
              ],
            ),
            if (eaten > 0 && burned > 0) ...[
              const SizedBox(height: 12),
              // Progress bar showing eaten vs burned
              ClipRRect(
                borderRadius: BorderRadius.circular(6),
                child: LinearProgressIndicator(
                  value: (burned / eaten).clamp(0.0, 1.0),
                  minHeight: 10,
                  backgroundColor: cs.primaryContainer,
                  valueColor:
                      AlwaysStoppedAnimation(cs.secondaryContainer),
                ),
              ),
              const SizedBox(height: 4),
              Text(
                burned == 0
                    ? 'No calories burned logged'
                    : '${((burned / eaten) * 100).round()}% of eaten calories burned',
                style: Theme.of(context)
                    .textTheme
                    .labelSmall
                    ?.copyWith(color: cs.onSurfaceVariant),
                textAlign: TextAlign.center,
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _BalancePart extends StatelessWidget {
  const _BalancePart(this.label, this.value, this.icon, this.color,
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
          value == 0 ? '—' : value.toString(),
          style: Theme.of(context).textTheme.titleLarge?.copyWith(
                color: color,
                fontWeight: bold ? FontWeight.bold : FontWeight.w600,
              ),
        ),
        Text(label,
            style: Theme.of(context)
                .textTheme
                .labelSmall
                ?.copyWith(color: color)),
      ],
    );
  }
}

// ══════════════════════════════════════════════════════════════════════════════
// NUTRITION TAB
// ══════════════════════════════════════════════════════════════════════════════

class _NutritionTab extends StatefulWidget {
  const _NutritionTab({required this.stats});
  final PeriodStats stats;

  @override
  State<_NutritionTab> createState() => _NutritionTabState();
}

class _NutritionTabState extends State<_NutritionTab>
    with SingleTickerProviderStateMixin {
  late TabController _tc;

  @override
  void initState() {
    super.initState();
    _tc = TabController(length: 2, vsync: this);
  }

  @override
  void dispose() {
    _tc.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final total = widget.stats.totalNutrition;

    if (total.isEmpty) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(32),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(Icons.no_food,
                  size: 72,
                  color: Theme.of(context).colorScheme.outlineVariant),
              const SizedBox(height: 16),
              Text('No nutrition data',
                  style: Theme.of(context).textTheme.titleMedium),
              const SizedBox(height: 8),
              Text(
                'Add nutrition facts to meals via the Food Library, or enter them manually when logging a meal.',
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.bodySmall,
              ),
            ],
          ),
        ),
      );
    }

    final avg = widget.stats.avgDailyNutrition;

    return Column(
      children: [
        TabBar(
          controller: _tc,
          tabs: const [
            Tab(text: 'Period Totals'),
            Tab(text: 'Daily Average'),
          ],
        ),
        Expanded(
          child: TabBarView(
            controller: _tc,
            children: [
              _NutritionBreakdown(
                nutrition: total,
                label: 'Total for ${widget.stats.label}',
                daysWithData: widget.stats.daysWithData,
              ),
              _NutritionBreakdown(
                nutrition: avg,
                label:
                    'Daily Average (${widget.stats.daysWithData} days with data)',
                daysWithData: 1,
              ),
            ],
          ),
        ),
      ],
    );
  }
}

class _NutritionBreakdown extends StatelessWidget {
  const _NutritionBreakdown({
    required this.nutrition,
    required this.label,
    required this.daysWithData,
  });
  final NutritionFacts nutrition;
  final String label;
  final int daysWithData;

  @override
  Widget build(BuildContext context) {
    return ListView(
      padding: const EdgeInsets.all(12),
      children: [
        Padding(
          padding: const EdgeInsets.only(bottom: 8),
          child: Text(label,
              style: Theme.of(context)
                  .textTheme
                  .titleSmall
                  ?.copyWith(
                      color: Theme.of(context).colorScheme.onSurfaceVariant)),
        ),

        // Macro bar chart
        if (nutrition.proteinG != null ||
            nutrition.totalCarbsG != null ||
            nutrition.totalFatG != null) ...[
          _MacroBar(nutrition: nutrition),
          const SizedBox(height: 12),
        ],

        // Key nutrients grid
        _NutrientGrid(nutrition: nutrition),
        const SizedBox(height: 12),

        // Full nutrition label
        _SectionLabel('Full Label'),
        NutritionLabel(
          nutrition: nutrition,
          title: label,
        ),
        const SizedBox(height: 24),
      ],
    );
  }
}

class _NutrientGrid extends StatelessWidget {
  const _NutrientGrid({required this.nutrition});
  final NutritionFacts nutrition;

  @override
  Widget build(BuildContext context) {
    final items = <_GridItem>[
      if (nutrition.calories != null)
        _GridItem('Calories', '${nutrition.calories!.round()}', 'kcal',
            Icons.local_fire_department, Colors.orange),
      if (nutrition.proteinG != null)
        _GridItem('Protein', '${nutrition.proteinG!.round()}', 'g',
            Icons.egg, Colors.blue),
      if (nutrition.totalCarbsG != null)
        _GridItem('Carbs', '${nutrition.totalCarbsG!.round()}', 'g',
            Icons.grain, Colors.amber),
      if (nutrition.totalFatG != null)
        _GridItem('Total Fat', '${nutrition.totalFatG!.round()}', 'g',
            Icons.opacity, Colors.green),
      if (nutrition.sodiumMg != null)
        _GridItem('Sodium', '${nutrition.sodiumMg!.round()}', 'mg',
            Icons.water_drop, Colors.teal),
      if (nutrition.dietaryFiberG != null)
        _GridItem('Fiber', '${nutrition.dietaryFiberG!.round()}', 'g',
            Icons.grass, Colors.lightGreen),
      if (nutrition.totalSugarsG != null)
        _GridItem('Sugars', '${nutrition.totalSugarsG!.round()}', 'g',
            Icons.cake, Colors.pink),
      if (nutrition.cholesterolMg != null)
        _GridItem('Cholesterol', '${nutrition.cholesterolMg!.round()}', 'mg',
            Icons.favorite, Colors.red),
    ];

    if (items.isEmpty) return const SizedBox.shrink();

    return GridView.builder(
      shrinkWrap: true,
      physics: const NeverScrollableScrollPhysics(),
      gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
        crossAxisCount: 4,
        childAspectRatio: 0.85,
        crossAxisSpacing: 8,
        mainAxisSpacing: 8,
      ),
      itemCount: items.length,
      itemBuilder: (_, i) {
        final item = items[i];
        final cs = Theme.of(context).colorScheme;
        return Card(
          color: item.color.withOpacity(0.12),
          elevation: 0,
          child: Padding(
            padding: const EdgeInsets.all(6),
            child: Column(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                Icon(item.icon, color: item.color, size: 18),
                const SizedBox(height: 2),
                Text(item.value,
                    style: TextStyle(
                        fontWeight: FontWeight.bold,
                        fontSize: 13,
                        color: item.color)),
                Text(item.unit,
                    style: TextStyle(fontSize: 9, color: item.color)),
                Text(item.label,
                    style: TextStyle(
                        fontSize: 9, color: cs.onSurfaceVariant),
                    textAlign: TextAlign.center,
                    maxLines: 2),
              ],
            ),
          ),
        );
      },
    );
  }
}

class _GridItem {
  final String label;
  final String value;
  final String unit;
  final IconData icon;
  final Color color;
  const _GridItem(
      this.label, this.value, this.unit, this.icon, this.color);
}

class _MacroBar extends StatelessWidget {
  const _MacroBar({required this.nutrition});
  final NutritionFacts nutrition;

  @override
  Widget build(BuildContext context) {
    final p = (nutrition.proteinG ?? 0) * 4;
    final c = (nutrition.totalCarbsG ?? 0) * 4;
    final f = (nutrition.totalFatG ?? 0) * 9;
    final total = p + c + f;
    if (total == 0) return const SizedBox.shrink();

    final pPct = (p / total * 100).round();
    final cPct = (c / total * 100).round();
    final fPct = (f / total * 100).round();

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Macro Breakdown',
                style: Theme.of(context).textTheme.titleSmall),
            const SizedBox(height: 10),
            ClipRRect(
              borderRadius: BorderRadius.circular(6),
              child: Row(
                children: [
                  if (p > 0)
                    Expanded(
                      flex: pPct,
                      child: Container(
                          height: 22,
                          color: Colors.blue,
                          alignment: Alignment.center,
                          child: pPct > 8
                              ? Text('$pPct%',
                                  style: const TextStyle(
                                      color: Colors.white,
                                      fontSize: 10,
                                      fontWeight: FontWeight.bold))
                              : null),
                    ),
                  if (c > 0)
                    Expanded(
                      flex: cPct,
                      child: Container(
                          height: 22,
                          color: Colors.orange,
                          alignment: Alignment.center,
                          child: cPct > 8
                              ? Text('$cPct%',
                                  style: const TextStyle(
                                      color: Colors.white,
                                      fontSize: 10,
                                      fontWeight: FontWeight.bold))
                              : null),
                    ),
                  if (f > 0)
                    Expanded(
                      flex: fPct,
                      child: Container(
                          height: 22,
                          color: Colors.green,
                          alignment: Alignment.center,
                          child: fPct > 8
                              ? Text('$fPct%',
                                  style: const TextStyle(
                                      color: Colors.white,
                                      fontSize: 10,
                                      fontWeight: FontWeight.bold))
                              : null),
                    ),
                ],
              ),
            ),
            const SizedBox(height: 8),
            Row(
              children: [
                _Legend('Protein', '${p.round()} kcal', Colors.blue),
                const SizedBox(width: 16),
                _Legend('Carbs', '${c.round()} kcal', Colors.orange),
                const SizedBox(width: 16),
                _Legend('Fat', '${f.round()} kcal', Colors.green),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _Legend extends StatelessWidget {
  const _Legend(this.label, this.value, this.color);
  final String label;
  final String value;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(
            width: 10,
            height: 10,
            decoration:
                BoxDecoration(color: color, shape: BoxShape.circle)),
        const SizedBox(width: 4),
        Text('$label: $value', style: const TextStyle(fontSize: 11)),
      ],
    );
  }
}

// ══════════════════════════════════════════════════════════════════════════════
// DAILY LOG TAB
// ══════════════════════════════════════════════════════════════════════════════

class _DailyLogTab extends StatelessWidget {
  const _DailyLogTab({required this.stats, required this.distUnit});
  final PeriodStats stats;
  final String distUnit;

  @override
  Widget build(BuildContext context) {
    final days = List<DayStats>.from(stats.days.reversed);
    if (days.every((d) => d.caloriesIn == 0 && !d.hasWeightlifting && !d.hasCardio)) {
      return const Center(
        child: Text('No data logged for this period'),
      );
    }
    return ListView.builder(
      padding: const EdgeInsets.all(12),
      itemCount: days.length,
      itemBuilder: (context, i) =>
          _DayRow(stat: days[i], distUnit: distUnit),
    );
  }
}

// ══════════════════════════════════════════════════════════════════════════════
// SHARED WIDGETS
// ══════════════════════════════════════════════════════════════════════════════

class _SectionLabel extends StatelessWidget {
  const _SectionLabel(this.title);
  final String title;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8, top: 4),
      child: Text(
        title,
        style: Theme.of(context).textTheme.titleSmall?.copyWith(
              fontWeight: FontWeight.bold,
              color: Theme.of(context).colorScheme.primary,
            ),
      ),
    );
  }
}

class _StatCard extends StatelessWidget {
  const _StatCard({
    required this.label,
    required this.value,
    required this.sub,
    required this.icon,
    required this.bgColor,
    required this.fgColor,
  });
  final String label;
  final String value;
  final String sub;
  final IconData icon;
  final Color bgColor;
  final Color fgColor;

  @override
  Widget build(BuildContext context) {
    return Card(
      color: bgColor,
      elevation: 0,
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Row(
              children: [
                Icon(icon, color: fgColor, size: 16),
                const SizedBox(width: 6),
                Expanded(
                  child: Text(label,
                      style: TextStyle(
                          color: fgColor,
                          fontSize: 11,
                          fontWeight: FontWeight.w600),
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis),
                ),
              ],
            ),
            const SizedBox(height: 6),
            Text(value,
                style: TextStyle(
                    color: fgColor,
                    fontSize: 22,
                    fontWeight: FontWeight.bold)),
            Text(sub,
                style:
                    TextStyle(color: fgColor.withOpacity(0.8), fontSize: 10)),
          ],
        ),
      ),
    );
  }
}

class _CalorieBarChart extends StatelessWidget {
  const _CalorieBarChart({required this.days, required this.maxCal});
  final List<DayStats> days;
  final int maxCal;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    // Aggregate into weeks for periods > 31 days
    final display = days.length > 31 ? _toWeekly(days) : days;

    return Card(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(12, 12, 12, 4),
        child: Column(
          children: [
            SizedBox(
              height: 100,
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: display.map((d) {
                  final frac = maxCal == 0 ? 0.0 : d.caloriesIn / maxCal;
                  final isToday = _isToday(d.date);
                  return Expanded(
                    child: Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 1),
                      child: Tooltip(
                        message:
                            '${DateFormat(display.length > 14 ? "MMM d" : "EEE MMM d").format(d.date)}\n${d.caloriesIn} kcal in${d.caloriesBurned > 0 ? '\n${d.caloriesBurned} burned' : ''}',
                        child: Column(
                          mainAxisAlignment: MainAxisAlignment.end,
                          children: [
                            if (d.caloriesIn > 0)
                              Flexible(
                                child: FractionallySizedBox(
                                  heightFactor: frac.clamp(0.04, 1.0),
                                  child: Container(
                                    decoration: BoxDecoration(
                                      color: isToday
                                          ? cs.primary
                                          : cs.primaryContainer,
                                      borderRadius: BorderRadius.circular(3),
                                    ),
                                  ),
                                ),
                              )
                            else
                              Flexible(
                                child: FractionallySizedBox(
                                  heightFactor: 0.04,
                                  child: Container(
                                    decoration: BoxDecoration(
                                      color: cs.surfaceContainerHighest,
                                      borderRadius: BorderRadius.circular(3),
                                    ),
                                  ),
                                ),
                              ),
                          ],
                        ),
                      ),
                    ),
                  );
                }).toList(),
              ),
            ),
            const SizedBox(height: 4),
            // X-axis labels — show only a few
            _XAxisLabels(display: display),
          ],
        ),
      ),
    );
  }

  List<DayStats> _toWeekly(List<DayStats> days) {
    final Map<int, List<DayStats>> buckets = {};
    for (final d in days) {
      final key = d.date.difference(days.first.date).inDays ~/ 7;
      buckets.putIfAbsent(key, () => []).add(d);
    }
    return buckets.values.map((group) {
      final totalCal = group.fold<int>(0, (s, d) => s + d.caloriesIn);
      final totalBurned =
          group.fold<int>(0, (s, d) => s + d.caloriesBurned);
      return DayStats(
        date: group.first.date,
        caloriesIn: group.isEmpty ? 0 : totalCal ~/ group.length,
        caloriesBurned:
            group.isEmpty ? 0 : totalBurned ~/ group.length,
        distance: group.fold(0.0, (s, d) => s + d.distance),
        hasWeightlifting: group.any((d) => d.hasWeightlifting),
        hasCardio: group.any((d) => d.hasCardio),
      );
    }).toList()
      ..sort((a, b) => a.date.compareTo(b.date));
  }

  bool _isToday(DateTime d) {
    final n = DateTime.now();
    return d.year == n.year && d.month == n.month && d.day == n.day;
  }
}

class _XAxisLabels extends StatelessWidget {
  const _XAxisLabels({required this.display});
  final List<DayStats> display;

  @override
  Widget build(BuildContext context) {
    // Show max ~5 labels evenly spaced
    final count = display.length;
    final step = (count / 5).ceil().clamp(1, count);
    return Row(
      children: display.asMap().entries.map((e) {
        final show = e.key % step == 0 || e.key == count - 1;
        return Expanded(
          child: show
              ? Text(
                  DateFormat(count > 60 ? 'MMM' : 'M/d')
                      .format(e.value.date),
                  style: const TextStyle(fontSize: 9),
                  textAlign: TextAlign.center,
                  overflow: TextOverflow.ellipsis,
                )
              : const SizedBox.shrink(),
        );
      }).toList(),
    );
  }
}

class _ActivityGrid extends StatelessWidget {
  const _ActivityGrid({required this.days});
  final List<DayStats> days;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Legend
            Row(
              children: [
                _LegendDot('Lifting + Cardio', cs.primary),
                const SizedBox(width: 12),
                _LegendDot('Lifting', cs.primaryContainer),
                const SizedBox(width: 12),
                _LegendDot('Cardio', cs.secondaryContainer),
                const SizedBox(width: 12),
                _LegendDot('Logged', cs.surfaceContainerHighest),
              ],
            ),
            const SizedBox(height: 8),
            Wrap(
              spacing: 4,
              runSpacing: 4,
              children: days.map((d) {
                Color color;
                if (d.hasWeightlifting && d.hasCardio) {
                  color = cs.primary;
                } else if (d.hasWeightlifting) {
                  color = cs.primaryContainer;
                } else if (d.hasCardio) {
                  color = cs.secondaryContainer;
                } else if (d.caloriesIn > 0) {
                  color = cs.surfaceContainerHighest;
                } else {
                  color = cs.surfaceContainerLow;
                }
                return Tooltip(
                  message: [
                    DateFormat('EEE MMM d').format(d.date),
                    if (d.hasWeightlifting) '🏋️ Lifting',
                    if (d.hasCardio) '🏃 Cardio',
                    if (d.caloriesIn > 0) '${d.caloriesIn} kcal',
                    if (!d.hasWeightlifting && !d.hasCardio && d.caloriesIn == 0)
                      'No data',
                  ].join(' • '),
                  child: Container(
                    width: 14,
                    height: 14,
                    decoration: BoxDecoration(
                      color: color,
                      borderRadius: BorderRadius.circular(3),
                    ),
                  ),
                );
              }).toList(),
            ),
          ],
        ),
      ),
    );
  }
}

class _LegendDot extends StatelessWidget {
  const _LegendDot(this.label, this.color);
  final String label;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(
          width: 10,
          height: 10,
          decoration:
              BoxDecoration(color: color, borderRadius: BorderRadius.circular(2)),
        ),
        const SizedBox(width: 3),
        Text(label, style: const TextStyle(fontSize: 9)),
      ],
    );
  }
}

class _DayRow extends StatelessWidget {
  const _DayRow({required this.stat, required this.distUnit});
  final DayStats stat;
  final String distUnit;

  bool get _isToday {
    final n = DateTime.now();
    return stat.date.year == n.year &&
        stat.date.month == n.month &&
        stat.date.day == n.day;
  }

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final hasData = stat.caloriesIn > 0 ||
        stat.caloriesBurned > 0 ||
        stat.hasWeightlifting ||
        stat.hasCardio;

    if (!hasData) return const SizedBox.shrink();

    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      color: _isToday ? cs.primaryContainer.withOpacity(0.3) : null,
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Date row
            Row(
              children: [
                Expanded(
                  child: Text(
                    _isToday
                        ? 'Today — ${DateFormat('MMM d').format(stat.date)}'
                        : DateFormat('EEEE, MMM d').format(stat.date),
                    style: Theme.of(context).textTheme.titleSmall?.copyWith(
                          fontWeight: _isToday ? FontWeight.bold : null,
                        ),
                  ),
                ),
                if (stat.hasWeightlifting)
                  const Tooltip(
                      message: 'Weightlifting',
                      child: Text('🏋️', style: TextStyle(fontSize: 14))),
                if (stat.hasCardio)
                  const Tooltip(
                      message: 'Cardio',
                      child: Text('🏃', style: TextStyle(fontSize: 14))),
              ],
            ),
            const SizedBox(height: 6),

            // Calorie bar
            if (stat.caloriesIn > 0) ...[
              ClipRRect(
                borderRadius: BorderRadius.circular(3),
                child: LinearProgressIndicator(
                  value: (stat.caloriesIn / 3000).clamp(0.0, 1.0),
                  minHeight: 5,
                  backgroundColor: cs.surfaceContainerHighest,
                  valueColor: AlwaysStoppedAnimation(cs.primary),
                ),
              ),
              const SizedBox(height: 6),
            ],

            // Stats chips
            Wrap(
              spacing: 6,
              runSpacing: 4,
              children: [
                if (stat.caloriesIn > 0)
                  _Chip('${stat.caloriesIn} kcal', Icons.restaurant,
                      cs.primaryContainer, cs.onPrimaryContainer),
                if (stat.caloriesBurned > 0)
                  _Chip('${stat.caloriesBurned} burned', Icons.bolt,
                      cs.secondaryContainer, cs.onSecondaryContainer),
                if (stat.distance > 0)
                  _Chip(
                      '${stat.distance.toStringAsFixed(1)} $distUnit',
                      Icons.straighten,
                      cs.tertiaryContainer,
                      cs.onTertiaryContainer),
                if (stat.nutrition.proteinG != null)
                  _Chip('${stat.nutrition.proteinG!.round()}g protein',
                      Icons.egg,
                      cs.surfaceContainerHighest,
                      cs.onSurface),
                if (stat.nutrition.totalCarbsG != null)
                  _Chip('${stat.nutrition.totalCarbsG!.round()}g carbs',
                      Icons.grain,
                      cs.surfaceContainerHighest,
                      cs.onSurface),
                if (stat.nutrition.totalFatG != null)
                  _Chip('${stat.nutrition.totalFatG!.round()}g fat',
                      Icons.opacity,
                      cs.surfaceContainerHighest,
                      cs.onSurface),
                if (stat.nutrition.sodiumMg != null)
                  _Chip('${stat.nutrition.sodiumMg!.round()}mg sodium',
                      Icons.water_drop,
                      cs.surfaceContainerHighest,
                      cs.onSurface),
              ],
            ),

            // Net calories
            if (stat.caloriesIn > 0 || stat.caloriesBurned > 0)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Row(
                  children: [
                    Text(
                      'Net: ${stat.netCalories} kcal',
                      style: TextStyle(
                        fontSize: 12,
                        fontWeight: FontWeight.w700,
                        color: stat.netCalories <= 0
                            ? Colors.green.shade700
                            : cs.onSurfaceVariant,
                      ),
                    ),
                    if (stat.nutrition.proteinG != null ||
                        stat.nutrition.totalCarbsG != null) ...[
                      const Spacer(),
                      // Mini macro bar
                      SizedBox(
                        width: 80,
                        child: ClipRRect(
                          borderRadius: BorderRadius.circular(3),
                          child: _MiniMacroBar(nutrition: stat.nutrition),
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
}

class _MiniMacroBar extends StatelessWidget {
  const _MiniMacroBar({required this.nutrition});
  final NutritionFacts nutrition;

  @override
  Widget build(BuildContext context) {
    final p = (nutrition.proteinG ?? 0) * 4;
    final c = (nutrition.totalCarbsG ?? 0) * 4;
    final f = (nutrition.totalFatG ?? 0) * 9;
    final total = p + c + f;
    if (total == 0) return const SizedBox.shrink();

    return Row(
      children: [
        if (p > 0)
          Expanded(flex: (p / total * 100).round(), child: Container(height: 6, color: Colors.blue)),
        if (c > 0)
          Expanded(flex: (c / total * 100).round(), child: Container(height: 6, color: Colors.orange)),
        if (f > 0)
          Expanded(flex: (f / total * 100).round(), child: Container(height: 6, color: Colors.green)),
      ],
    );
  }
}

class _Chip extends StatelessWidget {
  const _Chip(this.label, this.icon, this.bg, this.fg);
  final String label;
  final IconData icon;
  final Color bg;
  final Color fg;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
      decoration:
          BoxDecoration(color: bg, borderRadius: BorderRadius.circular(20)),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 11, color: fg),
          const SizedBox(width: 3),
          Text(label, style: TextStyle(fontSize: 11, color: fg)),
        ],
      ),
    );
  }
}
