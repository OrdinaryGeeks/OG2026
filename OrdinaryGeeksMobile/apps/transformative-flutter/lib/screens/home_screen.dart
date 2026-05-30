import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';
import '../models/meal_entry.dart';
import '../models/workout_session.dart';
import '../providers/app_provider.dart';
import '../services/cloud_sync_service.dart';
import '../services/tlife_backup_driver.dart';
import 'add_meal_screen.dart';
import 'backup_screen.dart';
import 'calendar_screen.dart';
import 'cloud_sync_screen.dart';
import 'customize_units_screen.dart';
import 'daily_nutrition_screen.dart';
import 'diary_screen.dart';
import 'food_library_screen.dart';
import 'grocery_lists_screen.dart';
import 'groups_screen.dart';
import 'health_sync_screen.dart';
import 'live_workout_banner.dart';
import '../services/watch_pairing_service.dart';
import 'meal_plans_screen.dart';
import 'mind_screen.dart';
import 'steeple_screen.dart';
import 'nutrition_facts_form.dart';
import 'past_workouts_screen.dart';
import 'progress_photos_screen.dart';
import 'stats_screen.dart';
import 'workout_session_screen.dart';

Future<void> _pairGalaxyWatch(BuildContext context) async {
  final messenger = ScaffoldMessenger.of(context);
  messenger.showSnackBar(
    const SnackBar(content: Text('Sending credentials to watch…')),
  );
  try {
    final ack = await WatchPairingService.instance.pairPairedWatches();
    if (!context.mounted) return;
    messenger.hideCurrentSnackBar();
    messenger.showSnackBar(SnackBar(
      content: Text(ack == 0
          ? 'No paired watch found. Make sure it is on and in range.'
          : 'Paired with $ack watch${ack == 1 ? '' : 'es'}.'),
    ));
  } on PairingException catch (e) {
    if (!context.mounted) return;
    messenger.hideCurrentSnackBar();
    messenger.showSnackBar(SnackBar(content: Text(e.message)));
  }
}

class HomeScreen extends StatelessWidget {
  const HomeScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Consumer<AppProvider>(
      builder: (context, provider, _) => Scaffold(
        appBar: AppBar(
          title: const Text('Transformative Life'),
          centerTitle: true,
          actions: [
            UploadButton(
              driversBuilder: () => [
                TLifeBackupDriver(
                  onAfterDownload: () => provider.reload(),
                ),
              ],
              extraActions: [
                SheetAction(
                  label: 'Re-categorize foods from server',
                  description:
                      'Ask the server which foods are global vs. yours, '
                      'so the upload checkboxes show correct counts.',
                  icon: Icons.refresh,
                  onTap: (onStage) async {
                    final r = await CloudSyncService.instance
                        .recategorizeFromServer(onProgress: onStage);
                    return 'Categorized: ${r.global} global · '
                        '${r.cloud} cloud · ${r.local} local-only.';
                  },
                ),
              ],
            ),
            IconButton(
              icon: const Icon(Icons.calendar_month),
              tooltip: 'Calendar',
              onPressed: () => Navigator.push(
                  context,
                  MaterialPageRoute(
                      builder: (_) => const CalendarScreen())),
            ),
            IconButton(
              icon: const Icon(Icons.bar_chart_rounded),
              tooltip: 'Trends & Stats',
              onPressed: () => Navigator.push(context,
                  MaterialPageRoute(builder: (_) => const StatsScreen())),
            ),
            PopupMenuButton<String>(
              icon: const Icon(Icons.more_vert),
              onSelected: (val) {
                switch (val) {
                  case 'past':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const PastWorkoutsScreen()));
                    break;
                  case 'food_lib':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const FoodLibraryScreen()));
                    break;
                  case 'units':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const CustomizeUnitsScreen()));
                    break;
                  case 'watch':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const HealthSyncScreen()));
                    break;
                  case 'pair_watch':
                    _pairGalaxyWatch(context);
                    break;
                  case 'cloud':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const CloudSyncScreen()));
                    break;
                  case 'backup':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const BackupScreen()));
                    break;
                  case 'meal_plans':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const MealPlansScreen()));
                    break;
                  case 'grocery':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const GroceryListsScreen()));
                    break;
                  case 'community':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const GroupsScreen()));
                    break;
                  case 'steeple':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const SteepleScreen()));
                    break;
                  case 'mind':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const MindScreen()));
                    break;
                  case 'photos':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const ProgressPhotosScreen()));
                    break;
                  case 'diary':
                    Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) => const DiaryScreen()));
                    break;
                }
              },
              itemBuilder: (_) => const [
                PopupMenuItem(
                  value: 'community',
                  child: ListTile(
                    leading: Icon(Icons.groups),
                    title: Text('Community'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'steeple',
                  child: ListTile(
                    leading: Icon(Icons.church_outlined),
                    title: Text('The Steeple'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'mind',
                  child: ListTile(
                    leading: Icon(Icons.psychology),
                    title: Text('Mental Challenges'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'photos',
                  child: ListTile(
                    leading: Icon(Icons.photo_library),
                    title: Text('Progress Photos'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'diary',
                  child: ListTile(
                    leading: Icon(Icons.auto_stories),
                    title: Text('Diary'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'meal_plans',
                  child: ListTile(
                    leading: Icon(Icons.event_note),
                    title: Text('Meal Plans'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'grocery',
                  child: ListTile(
                    leading: Icon(Icons.shopping_cart),
                    title: Text('Grocery Lists'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'past',
                  child: ListTile(
                    leading: Icon(Icons.history),
                    title: Text('Past Workouts'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'cloud',
                  child: ListTile(
                    leading: Icon(Icons.cloud),
                    title: Text('Cloud Sync'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'backup',
                  child: ListTile(
                    leading: Icon(Icons.backup),
                    title: Text('Backup / Restore'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'watch',
                  child: ListTile(
                    leading: Icon(Icons.watch),
                    title: Text('Watch Sync'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'pair_watch',
                  child: ListTile(
                    leading: Icon(Icons.bluetooth),
                    title: Text('Pair Galaxy Watch'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'food_lib',
                  child: ListTile(
                    leading: Icon(Icons.menu_book_rounded),
                    title: Text('Food Library'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
                PopupMenuItem(
                  value: 'units',
                  child: ListTile(
                    leading: Icon(Icons.tune_rounded),
                    title: Text('Customize Units'),
                    contentPadding: EdgeInsets.zero,
                    visualDensity: VisualDensity.compact,
                  ),
                ),
              ],
            ),
          ],
        ),
        body: Column(
          children: [
            const LiveWorkoutBanner(),
            _DateBar(provider: provider),
            const Divider(height: 1),
            Expanded(
              child: provider.isLoading
                  ? const Center(child: CircularProgressIndicator())
                  : _DayView(provider: provider),
            ),
          ],
        ),
      ),
    );
  }
}

// ── Date bar ──────────────────────────────────────────────────────────────────

class _DateBar extends StatelessWidget {
  const _DateBar({required this.provider});
  final AppProvider provider;

  bool get _isToday {
    final n = DateTime.now();
    final d = provider.selectedDate;
    return d.year == n.year && d.month == n.month && d.day == n.day;
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 6),
      child: Row(
        children: [
          IconButton(
            icon: const Icon(Icons.chevron_left),
            onPressed: () => provider.setSelectedDate(
                provider.selectedDate.subtract(const Duration(days: 1))),
          ),
          Expanded(
            child: GestureDetector(
              onTap: () => _pickDate(context),
              child: Column(
                children: [
                  Text(
                    DateFormat('EEEE').format(provider.selectedDate),
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                  Text(
                    DateFormat('MMMM d, yyyy').format(provider.selectedDate),
                    style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                          color: Theme.of(context).colorScheme.primary,
                        ),
                  ),
                ],
              ),
            ),
          ),
          if (!_isToday)
            TextButton(
              onPressed: () => provider.setSelectedDate(DateTime.now()),
              child: const Text('Today'),
            )
          else
            const SizedBox(width: 72),
          IconButton(
            icon: const Icon(Icons.chevron_right),
            onPressed: () => provider.setSelectedDate(
                provider.selectedDate.add(const Duration(days: 1))),
          ),
        ],
      ),
    );
  }

  Future<void> _pickDate(BuildContext context) async {
    final picked = await showDatePicker(
      context: context,
      initialDate: provider.selectedDate,
      firstDate: DateTime(2020),
      lastDate: DateTime(2030),
    );
    if (picked != null) provider.setSelectedDate(picked);
  }
}

// ── Day view ──────────────────────────────────────────────────────────────────

class _DayView extends StatelessWidget {
  const _DayView({required this.provider});
  final AppProvider provider;

  @override
  Widget build(BuildContext context) {
    return ListView(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 32),
      children: [
        _CalorieBanner(provider: provider),
        const SizedBox(height: 16),
        _WorkoutsSection(provider: provider),
        const SizedBox(height: 24),
        _MealsSection(provider: provider),
      ],
    );
  }
}

// ── Calorie + nutrition banner (tappable) ─────────────────────────────────────

class _CalorieBanner extends StatelessWidget {
  const _CalorieBanner({required this.provider});
  final AppProvider provider;

  @override
  Widget build(BuildContext context) {
    final ate = provider.totalCaloriesEaten;
    final burned = provider.totalCaloriesBurned;
    final net = provider.netCalories;
    final nutrition = provider.dailyNutrition;
    final hasData = ate > 0 || burned > 0;

    if (!hasData) return const SizedBox.shrink();

    final cs = Theme.of(context).colorScheme;

    return GestureDetector(
      onTap: () => Navigator.push(
        context,
        MaterialPageRoute(
          builder: (_) =>
              DailyNutritionScreen(date: provider.selectedDate),
        ),
      ),
      child: Card(
        color: cs.primaryContainer.withOpacity(0.55),
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 12, 16, 12),
          child: Column(
            children: [
              // ── Calorie row ──────────────────────────────────────────
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                children: [
                  _CalTile('Eaten', ate, Icons.restaurant,
                      cs.onPrimaryContainer),
                  if (burned > 0) ...[
                    Icon(Icons.remove,
                        color: cs.onPrimaryContainer, size: 14),
                    _CalTile('Burned', burned, Icons.bolt,
                        cs.onPrimaryContainer),
                    Icon(Icons.drag_handle,
                        color: cs.onPrimaryContainer, size: 14),
                  ],
                  _CalTile('Net', net, Icons.local_fire_department,
                      net <= 0 && ate > 0 ? Colors.green.shade700 : cs.onPrimaryContainer,
                      bold: true),
                ],
              ),

              // ── Macro quick-row ───────────────────────────────────────
              if (!nutrition.isEmpty) ...[
                const Divider(height: 16, thickness: 0.5),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                  children: [
                    if (nutrition.proteinG != null)
                      _MacroPill('Protein',
                          '${nutrition.proteinG!.round()}g', Colors.blue),
                    if (nutrition.totalCarbsG != null)
                      _MacroPill('Carbs',
                          '${nutrition.totalCarbsG!.round()}g', Colors.orange),
                    if (nutrition.totalFatG != null)
                      _MacroPill('Fat',
                          '${nutrition.totalFatG!.round()}g', Colors.green),
                    if (nutrition.sodiumMg != null)
                      _MacroPill('Sodium',
                          '${nutrition.sodiumMg!.round()}mg', Colors.teal),
                    if (nutrition.dietaryFiberG != null)
                      _MacroPill('Fiber',
                          '${nutrition.dietaryFiberG!.round()}g',
                          Colors.lightGreen.shade700),
                  ],
                ),
                const SizedBox(height: 4),
                Row(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    Icon(Icons.touch_app_outlined,
                        size: 11,
                        color: cs.onPrimaryContainer.withOpacity(0.5)),
                    const SizedBox(width: 3),
                    Text('Tap for full nutrition breakdown',
                        style: TextStyle(
                            fontSize: 10,
                            color:
                                cs.onPrimaryContainer.withOpacity(0.5))),
                  ],
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class _CalTile extends StatelessWidget {
  const _CalTile(this.label, this.value, this.icon, this.color,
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
        Icon(icon, color: color, size: 16),
        const SizedBox(height: 2),
        Text(
          '$value',
          style: TextStyle(
              color: color,
              fontSize: 18,
              fontWeight: bold ? FontWeight.bold : FontWeight.w600),
        ),
        Text(label,
            style: TextStyle(
                color: color.withOpacity(0.8), fontSize: 10)),
        Text('kcal',
            style: TextStyle(
                color: color.withOpacity(0.6), fontSize: 9)),
      ],
    );
  }
}

class _MacroPill extends StatelessWidget {
  const _MacroPill(this.label, this.value, this.color);
  final String label;
  final String value;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Text(value,
            style: TextStyle(
                fontSize: 13,
                fontWeight: FontWeight.bold,
                color: color)),
        Text(label,
            style: const TextStyle(fontSize: 9, color: Colors.grey)),
      ],
    );
  }
}

// ── Workouts section ──────────────────────────────────────────────────────────

class _WorkoutsSection extends StatelessWidget {
  const _WorkoutsSection({required this.provider});
  final AppProvider provider;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Expanded(
              child: Text('Workouts',
                  style: Theme.of(context)
                      .textTheme
                      .titleLarge
                      ?.copyWith(fontWeight: FontWeight.bold)),
            ),
            FilledButton.icon(
              onPressed: () => _startWorkout(context),
              icon: const Icon(Icons.play_arrow, size: 18),
              label: const Text('Start Workout'),
            ),
          ],
        ),
        const SizedBox(height: 8),
        if (provider.sessions.isEmpty)
          _EmptyCard(message: 'No workouts logged')
        else
          ...provider.sessions
              .map((s) => _SessionCard(session: s, provider: provider)),
      ],
    );
  }

  Future<void> _startWorkout(BuildContext context) async {
    final controller = TextEditingController();
    final name = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Name Your Workout'),
        content: TextField(
          controller: controller,
          decoration: const InputDecoration(
            labelText: 'Workout name',
            hintText: 'e.g., Push Day, Morning Run',
            border: OutlineInputBorder(),
          ),
          autofocus: true,
          textCapitalization: TextCapitalization.words,
        ),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: const Text('Cancel')),
          FilledButton(
            onPressed: () {
              final t = controller.text.trim();
              Navigator.pop(ctx, t.isEmpty ? null : t);
            },
            child: const Text('Start'),
          ),
        ],
      ),
    );
    if (name != null && context.mounted) {
      final session = WorkoutSession(
        id: const Uuid().v4(),
        date: AppProvider.fmtDate(provider.selectedDate),
        name: name,
      );
      await provider.addSession(session);
      if (context.mounted) {
        Navigator.push(
          context,
          MaterialPageRoute(
              builder: (_) => WorkoutSessionScreen(session: session)),
        );
      }
    }
  }
}

class _SessionCard extends StatelessWidget {
  const _SessionCard({required this.session, required this.provider});
  final WorkoutSession session;
  final AppProvider provider;

  @override
  Widget build(BuildContext context) {
    final exercises =
        provider.exercises.where((e) => e.sessionId == session.id).toList();
    final count = exercises.length;
    final burned = exercises
        .where((e) => e.caloriesBurned != null)
        .fold<int>(0, (s, e) => s + e.caloriesBurned!);
    final hasCardio = exercises.any((e) => e.workoutType == 'cardio');
    final hasLift = exercises.any((e) => e.workoutType == 'weightlifting');

    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ListTile(
        leading: CircleAvatar(
          backgroundColor: Theme.of(context).colorScheme.primaryContainer,
          child: Icon(
            hasCardio && !hasLift
                ? Icons.directions_run
                : Icons.fitness_center,
            color: Theme.of(context).colorScheme.onPrimaryContainer,
            size: 20,
          ),
        ),
        title: Text(session.name,
            style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text([
          count == 0
              ? 'No exercises yet'
              : '$count exercise${count == 1 ? '' : 's'}',
          if (burned > 0) '$burned kcal burned',
        ].join(' • ')),
        trailing: const Icon(Icons.chevron_right),
        onTap: () => Navigator.push(
          context,
          MaterialPageRoute(
              builder: (_) => WorkoutSessionScreen(session: session)),
        ),
      ),
    );
  }
}

// ── Meals section ─────────────────────────────────────────────────────────────

class _MealsSection extends StatelessWidget {
  const _MealsSection({required this.provider});
  final AppProvider provider;

  @override
  Widget build(BuildContext context) {
    final totalCal = provider.totalCaloriesEaten;

    // Group by category in defined order
    final grouped = <String, List<MealEntry>>{};
    for (final m in provider.meals) {
      grouped.putIfAbsent(m.category, () => []).add(m);
    }
    final categories =
        mealCategories.where((c) => grouped.containsKey(c)).toList();

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Meals & Drinks',
                      style: Theme.of(context)
                          .textTheme
                          .titleLarge
                          ?.copyWith(fontWeight: FontWeight.bold)),
                  if (totalCal > 0)
                    Text('$totalCal kcal total',
                        style: Theme.of(context)
                            .textTheme
                            .bodySmall
                            ?.copyWith(
                                color: Theme.of(context)
                                    .colorScheme
                                    .primary)),
                ],
              ),
            ),
            FilledButton.icon(
              onPressed: () => Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const AddMealScreen()),
              ),
              icon: const Icon(Icons.add, size: 18),
              label: const Text('Add'),
            ),
          ],
        ),
        const SizedBox(height: 8),
        if (provider.meals.isEmpty)
          _EmptyCard(message: 'No meals logged')
        else
          ...categories.expand((cat) => [
                Padding(
                  padding: const EdgeInsets.only(top: 8, bottom: 4),
                  child: Text(cat,
                      style: Theme.of(context)
                          .textTheme
                          .labelLarge
                          ?.copyWith(
                            color: Theme.of(context)
                                .colorScheme
                                .onSurfaceVariant,
                            fontWeight: FontWeight.w600,
                          )),
                ),
                ...grouped[cat]!
                    .map((m) => _MealCard(meal: m, provider: provider)),
              ]),
      ],
    );
  }
}

// ── Meal card — expandable with nutrition label ───────────────────────────────

class _MealCard extends StatelessWidget {
  const _MealCard({required this.meal, required this.provider});
  final MealEntry meal;
  final AppProvider provider;

  @override
  Widget build(BuildContext context) {
    final isDrink = meal.type == 'drink';
    final cs = Theme.of(context).colorScheme;
    final unitLabel = meal.sizeUnit.isNotEmpty ? ' ${meal.sizeUnit}' : '';
    final hasNutrition = !meal.nutrition.isEmpty;

    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      clipBehavior: Clip.antiAlias,
      child: Column(
        children: [
          ListTile(
            leading: CircleAvatar(
              backgroundColor:
                  isDrink ? cs.tertiaryContainer : cs.surfaceContainerHighest,
              child: Icon(
                isDrink ? Icons.local_drink : Icons.restaurant,
                color: isDrink ? cs.onTertiaryContainer : cs.onSurface,
                size: 20,
              ),
            ),
            title: Text(meal.name,
                style: const TextStyle(fontWeight: FontWeight.w600)),
            subtitle: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                Text([
                  '${meal.size}$unitLabel',
                  if (meal.calories != null) '${meal.calories} kcal',
                  if (meal.timeEaten != null) '@ ${meal.timeEaten}',
                ].join(' • ')),
                if (hasNutrition)
                  Padding(
                    padding: const EdgeInsets.only(top: 3),
                    child: Wrap(
                      spacing: 4,
                      children: [
                        if (meal.nutrition.proteinG != null)
                          _MacroTag('P ${meal.nutrition.proteinG!.round()}g',
                              Colors.blue),
                        if (meal.nutrition.totalCarbsG != null)
                          _MacroTag(
                              'C ${meal.nutrition.totalCarbsG!.round()}g',
                              Colors.orange),
                        if (meal.nutrition.totalFatG != null)
                          _MacroTag('F ${meal.nutrition.totalFatG!.round()}g',
                              Colors.green),
                        if (meal.nutrition.sodiumMg != null)
                          _MacroTag(
                              'Na ${meal.nutrition.sodiumMg!.round()}mg',
                              Colors.teal),
                      ],
                    ),
                  ),
              ],
            ),
            trailing: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                IconButton(
                  icon: const Icon(Icons.edit, size: 18),
                  onPressed: () => Navigator.push(
                    context,
                    MaterialPageRoute(
                        builder: (_) => AddMealScreen(existing: meal)),
                  ),
                ),
                IconButton(
                  icon: Icon(Icons.delete, size: 18, color: cs.error),
                  onPressed: () => _confirmDelete(context),
                ),
              ],
            ),
            isThreeLine: hasNutrition,
          ),

          // ── Expandable nutrition label ──────────────────────────────
          if (hasNutrition)
            Theme(
              data: Theme.of(context)
                  .copyWith(dividerColor: Colors.transparent),
              child: ExpansionTile(
                dense: true,
                tilePadding:
                    const EdgeInsets.symmetric(horizontal: 16, vertical: 0),
                minTileHeight: 32,
                title: Row(
                  children: [
                    Icon(Icons.info_outline, size: 13, color: cs.primary),
                    const SizedBox(width: 4),
                    Text('Nutrition Facts',
                        style: TextStyle(
                            fontSize: 12,
                            color: cs.primary,
                            fontWeight: FontWeight.w600)),
                  ],
                ),
                children: [
                  Padding(
                    padding: const EdgeInsets.fromLTRB(12, 0, 12, 12),
                    child: NutritionLabel(
                      nutrition: meal.nutrition,
                      title: meal.name,
                      servingSize: meal.servingsConsumed,
                      servingUnit: meal.sizeUnit.isEmpty
                          ? 'serving'
                          : meal.sizeUnit,
                    ),
                  ),
                ],
              ),
            ),
        ],
      ),
    );
  }

  Future<void> _confirmDelete(BuildContext context) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete Meal'),
        content: Text('Delete "${meal.name}"?'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: const Text('Cancel')),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            style: FilledButton.styleFrom(
                backgroundColor: Theme.of(ctx).colorScheme.error),
            child: const Text('Delete'),
          ),
        ],
      ),
    );
    if (confirmed == true && context.mounted) {
      await provider.deleteMeal(meal.id);
    }
  }
}

// ── Shared widgets ────────────────────────────────────────────────────────────

class _MacroTag extends StatelessWidget {
  const _MacroTag(this.label, this.color);
  final String label;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 1),
      decoration: BoxDecoration(
        color: color.withOpacity(0.15),
        borderRadius: BorderRadius.circular(4),
      ),
      child: Text(label,
          style: TextStyle(
              fontSize: 10, fontWeight: FontWeight.w600, color: color)),
    );
  }
}

class _EmptyCard extends StatelessWidget {
  const _EmptyCard({required this.message});
  final String message;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Center(
          child: Text(message,
              style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                    color:
                        Theme.of(context).colorScheme.onSurfaceVariant,
                  )),
        ),
      ),
    );
  }
}
