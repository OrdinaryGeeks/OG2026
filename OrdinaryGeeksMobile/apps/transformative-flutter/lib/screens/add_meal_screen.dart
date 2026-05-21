import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';
import '../models/food_item.dart';
import '../models/meal_entry.dart';
import '../models/nutrition_facts.dart';
import '../providers/app_provider.dart';
import 'nutrition_facts_form.dart';

class AddMealScreen extends StatefulWidget {
  const AddMealScreen({super.key, this.existing});
  final MealEntry? existing;

  @override
  State<AddMealScreen> createState() => _AddMealScreenState();
}

class _MealRow {
  String type;
  String name;
  String size;
  String sizeUnit;
  double servings;
  int? calories;
  String? timeEaten;
  String? foodItemId;
  NutritionFacts nutrition;
  FoodItem? linkedItem;

  _MealRow({
    this.type = 'food',
    this.name = '',
    this.size = '',
    this.sizeUnit = '',
    this.servings = 1.0,
    this.calories,
    this.timeEaten,
    this.foodItemId,
    this.nutrition = const NutritionFacts(),
    this.linkedItem,
  });
}

class _AddMealScreenState extends State<AddMealScreen> {
  String _category = 'Breakfast';
  final List<_MealRow> _rows = [_MealRow()];

  @override
  void initState() {
    super.initState();
    if (widget.existing != null) {
      final m = widget.existing!;
      _category = m.category;
      _rows
        ..clear()
        ..add(_MealRow(
          type: m.type,
          name: m.name,
          size: m.size,
          sizeUnit: m.sizeUnit,
          servings: m.servingsConsumed ?? 1.0,
          calories: m.calories,
          timeEaten: m.timeEaten,
          foodItemId: m.foodItemId,
          nutrition: m.nutrition,
        ));
    }
  }

  @override
  Widget build(BuildContext context) {
    final isEditing = widget.existing != null;
    return Scaffold(
      appBar: AppBar(title: Text(isEditing ? 'Edit Meal' : 'Add Meal')),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          // Category
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Meal Category',
                      style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 12),
                  SingleChildScrollView(
                    scrollDirection: Axis.horizontal,
                    child: Row(
                      children: mealCategories.map((cat) {
                        return Padding(
                          padding: const EdgeInsets.only(right: 8),
                          child: ChoiceChip(
                            label: Text(cat),
                            selected: _category == cat,
                            onSelected: (_) =>
                                setState(() => _category = cat),
                          ),
                        );
                      }).toList(),
                    ),
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 12),

          ..._rows.asMap().entries.map((entry) => _MealRowCard(
                key: ValueKey(entry.key),
                row: entry.value,
                index: entry.key,
                total: _rows.length,
                onRemove: () => setState(() => _rows.removeAt(entry.key)),
                onChanged: () => setState(() {}),
              )),

          const SizedBox(height: 8),
          OutlinedButton.icon(
            onPressed: () => setState(() => _rows.add(_MealRow())),
            icon: const Icon(Icons.add),
            label: const Text('Add Another Item'),
          ),
          const SizedBox(height: 24),
          FilledButton(
            onPressed: _save,
            child: Text(isEditing ? 'Update' : 'Save'),
          ),
          const SizedBox(height: 16),
        ],
      ),
    );
  }

  Future<void> _save() async {
    for (final row in _rows) {
      if (row.name.trim().isEmpty) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Please fill in name for all items')),
        );
        return;
      }
      // Auto-fill size from linked item if empty
      if (row.size.trim().isEmpty) {
        if (row.linkedItem != null) {
          row.size = (row.linkedItem!.servingSize * row.servings).toStringAsFixed(1);
        } else {
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(content: Text('Please fill in amount for all items')),
          );
          return;
        }
      }
    }
    final provider = context.read<AppProvider>();
    if (widget.existing != null && _rows.length == 1) {
      final row = _rows.first;
      await provider.updateMeal(_buildEntry(row, widget.existing!.id, provider));
    } else {
      for (final row in _rows) {
        await provider.addMeal(
            _buildEntry(row, const Uuid().v4(), provider));
      }
    }
    if (mounted) Navigator.pop(context);
  }

  MealEntry _buildEntry(_MealRow row, String id, AppProvider provider) {
    int? cal = row.calories;
    NutritionFacts nutr = row.nutrition;
    String size = row.size.trim();
    String sizeUnit = row.sizeUnit;

    if (row.linkedItem != null) {
      final item = row.linkedItem!;
      final scaled = item.nutrition.scale(row.servings);
      nutr = scaled;
      if (scaled.calories != null) cal = scaled.calories!.round();
      // Size = servings × serving size
      final totalSize = item.servingSize * row.servings;
      size = totalSize == totalSize.truncateToDouble()
          ? totalSize.toInt().toString()
          : totalSize.toStringAsFixed(1);
      sizeUnit = item.servingUnit;
    }

    return MealEntry(
      id: id,
      date: AppProvider.fmtDate(provider.selectedDate),
      category: _category,
      type: row.type,
      name: row.name.trim(),
      size: size.isEmpty ? '1' : size,
      sizeUnit: sizeUnit,
      calories: cal,
      timeEaten: row.timeEaten,
      foodItemId: row.foodItemId,
      servingsConsumed: row.servings,
      nutrition: nutr,
    );
  }
}

class _MealRowCard extends StatefulWidget {
  const _MealRowCard({
    super.key,
    required this.row,
    required this.index,
    required this.total,
    required this.onRemove,
    required this.onChanged,
  });
  final _MealRow row;
  final int index;
  final int total;
  final VoidCallback onRemove;
  final VoidCallback onChanged;

  @override
  State<_MealRowCard> createState() => _MealRowCardState();
}

class _MealRowCardState extends State<_MealRowCard> {
  late TextEditingController _nameCtrl;
  late TextEditingController _sizeCtrl;
  late TextEditingController _calCtrl;
  late TextEditingController _servingsCtrl;
  bool _showManualNutrition = false;

  @override
  void initState() {
    super.initState();
    _nameCtrl = TextEditingController(text: widget.row.name);
    _sizeCtrl = TextEditingController(text: widget.row.size);
    _calCtrl = TextEditingController(
        text: widget.row.calories?.toString() ?? '');
    _servingsCtrl = TextEditingController(
        text: widget.row.servings.toString());
    _nameCtrl.addListener(() => widget.row.name = _nameCtrl.text);
    _sizeCtrl.addListener(() {
      widget.row.size = _sizeCtrl.text;
      // If a food item is linked, derive servings from the size the user
      // typed so nutrition auto-recalculates. e.g. serving_size=100g,
      // typed size=250 → servings = 2.5
      _recalcFromSize();
    });
    _calCtrl.addListener(
        () => widget.row.calories = int.tryParse(_calCtrl.text));
    _servingsCtrl.addListener(() {
      widget.row.servings =
          double.tryParse(_servingsCtrl.text) ?? 1.0;
      _recalcFromLinked();
    });
  }

  bool _suppressSizeListener = false;
  bool _suppressServingsListener = false;

  /// Triggered when the user changes the consumed-size field. If a food
  /// item is linked, derive the # of servings from typed size ÷ serving
  /// size, then recalculate nutrition for that ratio.
  void _recalcFromSize() {
    if (_suppressSizeListener) return;
    final item = widget.row.linkedItem;
    if (item == null) return;
    final typed = double.tryParse(_sizeCtrl.text);
    if (typed == null || typed <= 0) return;
    if (item.servingSize <= 0) return;
    final servings = typed / item.servingSize;
    _suppressServingsListener = true;
    _servingsCtrl.text = servings.toStringAsFixed(2);
    widget.row.servings = servings;
    _suppressServingsListener = false;
    final scaled = item.nutrition.scale(servings);
    widget.row.nutrition = scaled;
    if (scaled.calories != null) {
      _calCtrl.text = scaled.calories!.round().toString();
      widget.row.calories = scaled.calories!.round();
    }
    widget.onChanged();
  }

  void _recalcFromLinked() {
    if (_suppressServingsListener) return;
    final item = widget.row.linkedItem;
    if (item == null) return;
    final scaled = item.nutrition.scale(widget.row.servings);
    widget.row.nutrition = scaled;
    if (scaled.calories != null) {
      _calCtrl.text = scaled.calories!.round().toString();
      widget.row.calories = scaled.calories!.round();
    }
    // Keep size field in sync: servings × serving_size = consumed size.
    _suppressSizeListener = true;
    final newSize = (item.servingSize * widget.row.servings);
    _sizeCtrl.text = newSize.toStringAsFixed(
        newSize.truncateToDouble() == newSize ? 0 : 2);
    widget.row.size = _sizeCtrl.text;
    _suppressSizeListener = false;
    widget.onChanged();
  }

  void _linkFoodItem(FoodItem item) {
    setState(() {
      widget.row.linkedItem = item;
      widget.row.foodItemId = item.id;
      widget.row.name = item.name;
      _nameCtrl.text = item.name;
      widget.row.sizeUnit = item.servingUnit;
      widget.row.size = item.servingSize.toString();
      _sizeCtrl.text = item.servingSize.toString();
      _recalcFromLinked();
    });
  }

  void _unlinkFoodItem() {
    setState(() {
      widget.row.linkedItem = null;
      widget.row.foodItemId = null;
      widget.row.nutrition = const NutritionFacts();
      widget.onChanged();
    });
  }

  @override
  void dispose() {
    _nameCtrl.dispose();
    _sizeCtrl.dispose();
    _calCtrl.dispose();
    _servingsCtrl.dispose();
    super.dispose();
  }

  Future<void> _pickTime() async {
    final current = widget.row.timeEaten;
    TimeOfDay initial = TimeOfDay.now();
    if (current != null) {
      final parts = current.split(':');
      initial = TimeOfDay(
          hour: int.parse(parts[0]),
          minute: int.parse(parts[1]));
    }
    final picked =
        await showTimePicker(context: context, initialTime: initial);
    if (picked != null) {
      setState(() {
        widget.row.timeEaten =
            '${picked.hour.toString().padLeft(2, '0')}:${picked.minute.toString().padLeft(2, '0')}';
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<AppProvider>();
    final units = provider.unitSettings;
    final isDrink = widget.row.type == 'drink';
    final unitList = isDrink ? units.allDrinkUnits : units.allFoodUnits;
    if (!unitList.contains(widget.row.sizeUnit)) {
      widget.row.sizeUnit = unitList.first;
    }

    final linkedItem = widget.row.linkedItem;
    final cs = Theme.of(context).colorScheme;

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Header
            Row(
              children: [
                Text(widget.total > 1 ? 'Item ${widget.index + 1}' : 'Details',
                    style: Theme.of(context).textTheme.titleSmall),
                const Spacer(),
                if (widget.total > 1)
                  IconButton(
                    icon: Icon(Icons.remove_circle_outline,
                        color: cs.error),
                    onPressed: widget.onRemove,
                  ),
              ],
            ),
            const SizedBox(height: 8),

            // Type toggle
            SegmentedButton<String>(
              segments: const [
                ButtonSegment(
                    value: 'food',
                    icon: Icon(Icons.restaurant),
                    label: Text('Food')),
                ButtonSegment(
                    value: 'drink',
                    icon: Icon(Icons.local_drink),
                    label: Text('Drink')),
              ],
              selected: {widget.row.type},
              onSelectionChanged: (s) =>
                  setState(() => widget.row.type = s.first),
            ),
            const SizedBox(height: 12),

            // Library link banner
            if (linkedItem != null)
              Container(
                margin: const EdgeInsets.only(bottom: 12),
                padding: const EdgeInsets.symmetric(
                    horizontal: 12, vertical: 8),
                decoration: BoxDecoration(
                  color: cs.primaryContainer,
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Row(
                  children: [
                    Icon(Icons.link, color: cs.onPrimaryContainer, size: 16),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        'Linked: ${linkedItem.displayName}  •  ${linkedItem.servingSize}${linkedItem.servingUnit}/serving',
                        style: TextStyle(
                            color: cs.onPrimaryContainer, fontSize: 12),
                      ),
                    ),
                    GestureDetector(
                      onTap: _unlinkFoodItem,
                      child: Icon(Icons.close,
                          color: cs.onPrimaryContainer, size: 16),
                    ),
                  ],
                ),
              ),

            // Name with autocomplete + library search
            Row(
              children: [
                Expanded(
                  child: Autocomplete<String>(
                    initialValue: TextEditingValue(text: _nameCtrl.text),
                    optionsBuilder: (v) {
                      if (v.text.isEmpty) return [];
                      final q = v.text.toLowerCase();
                      return provider.mealNameSuggestions
                          .where((s) => s.toLowerCase().contains(q))
                          .take(6);
                    },
                    onSelected: (val) {
                      _nameCtrl.text = val;
                      widget.row.name = val;
                      // Auto-link if food item matches
                      final match =
                          provider.getFoodItemByName(val);
                      if (match != null) _linkFoodItem(match);
                    },
                    fieldViewBuilder:
                        (ctx, controller, focusNode, onSubmitted) {
                      controller.text = _nameCtrl.text;
                      controller.addListener(
                          () => widget.row.name = controller.text);
                      return TextFormField(
                        controller: controller,
                        focusNode: focusNode,
                        decoration: InputDecoration(
                          labelText:
                              isDrink ? 'Drink Name' : 'Food Name',
                          hintText: isDrink
                              ? 'e.g., Water, Coffee'
                              : 'e.g., Chicken Breast',
                          border: const OutlineInputBorder(),
                        ),
                      );
                    },
                  ),
                ),
                const SizedBox(width: 8),
                // Library picker button
                IconButton.outlined(
                  icon: const Icon(Icons.menu_book, size: 20),
                  tooltip: 'Pick from library',
                  onPressed: () => _pickFromLibrary(context, provider),
                ),
              ],
            ),
            const SizedBox(height: 12),

            // Amount (when linked, in item's unit — servings are derived)
            // or size+unit when not linked.
            if (linkedItem != null) ...[
              Row(
                children: [
                  Expanded(
                    child: TextFormField(
                      controller: _sizeCtrl,
                      decoration: InputDecoration(
                        labelText: 'Amount (${linkedItem.servingUnit})',
                        hintText: linkedItem.servingSize
                            .toStringAsFixed(
                                linkedItem.servingSize.truncateToDouble() ==
                                        linkedItem.servingSize
                                    ? 0
                                    : 1),
                        border: const OutlineInputBorder(),
                        suffixText: linkedItem.servingUnit,
                      ),
                      keyboardType: const TextInputType.numberWithOptions(
                          decimal: true),
                    ),
                  ),
                ],
              ),
              Padding(
                padding: const EdgeInsets.only(top: 8),
                child: Text(
                  [
                    '${widget.row.servings.toStringAsFixed(2)} serving${widget.row.servings == 1.0 ? '' : 's'} '
                        '(${linkedItem.servingSize}${linkedItem.servingUnit} each)',
                    if (widget.row.nutrition.calories != null)
                      '${widget.row.nutrition.calories!.round()} kcal',
                  ].join(' • '),
                  style: TextStyle(
                      color: cs.primary,
                      fontWeight: FontWeight.w600,
                      fontSize: 13),
                ),
              ),
            ] else ...[
              Row(
                children: [
                  Expanded(
                    child: TextFormField(
                      controller: _sizeCtrl,
                      decoration: const InputDecoration(
                        labelText: 'Amount',
                        border: OutlineInputBorder(),
                      ),
                      keyboardType: const TextInputType.numberWithOptions(
                          decimal: true),
                    ),
                  ),
                  const SizedBox(width: 8),
                  DropdownButton<String>(
                    value: widget.row.sizeUnit.isEmpty
                        ? unitList.first
                        : widget.row.sizeUnit,
                    items: unitList
                        .map((u) => DropdownMenuItem(
                            value: u, child: Text(u)))
                        .toList(),
                    onChanged: (v) => setState(
                        () => widget.row.sizeUnit = v ?? unitList.first),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _calCtrl,
                decoration: const InputDecoration(
                  labelText: 'Calories (optional)',
                  border: OutlineInputBorder(),
                ),
                keyboardType: TextInputType.number,
              ),
            ],
            const SizedBox(height: 12),

            // Time
            InkWell(
              onTap: _pickTime,
              borderRadius: BorderRadius.circular(8),
              child: InputDecorator(
                decoration: const InputDecoration(
                  labelText: 'Time eaten (optional)',
                  border: OutlineInputBorder(),
                  suffixIcon: Icon(Icons.access_time),
                ),
                child: Text(
                  widget.row.timeEaten ?? 'Tap to set time',
                  style: widget.row.timeEaten == null
                      ? TextStyle(color: cs.onSurfaceVariant)
                      : null,
                ),
              ),
            ),
            const SizedBox(height: 12),

            // Manual nutrition toggle (only if not linked to library)
            if (linkedItem == null) ...[
              InkWell(
                onTap: () => setState(
                    () => _showManualNutrition = !_showManualNutrition),
                child: Row(
                  children: [
                    Icon(
                      _showManualNutrition
                          ? Icons.expand_less
                          : Icons.expand_more,
                      size: 18,
                      color: cs.primary,
                    ),
                    const SizedBox(width: 4),
                    Text(
                      _showManualNutrition
                          ? 'Hide Nutrition Facts'
                          : 'Enter Nutrition Facts',
                      style: TextStyle(
                          color: cs.primary,
                          fontWeight: FontWeight.w600,
                          fontSize: 13),
                    ),
                  ],
                ),
              ),
              if (_showManualNutrition) ...[
                const SizedBox(height: 12),
                NutritionFactsForm(
                  initial: widget.row.nutrition,
                  onChanged: (n) {
                    widget.row.nutrition = n;
                    if (n.calories != null) {
                      _calCtrl.text = n.calories!.round().toString();
                      widget.row.calories = n.calories!.round();
                    }
                  },
                  compact: true,
                ),
              ],
            ] else ...[
              // Show full label for linked item
              const SizedBox(height: 8),
              InkWell(
                onTap: () => setState(
                    () => _showManualNutrition = !_showManualNutrition),
                child: Row(
                  children: [
                    Icon(
                        _showManualNutrition
                            ? Icons.expand_less
                            : Icons.expand_more,
                        size: 18,
                        color: cs.primary),
                    const SizedBox(width: 4),
                    Text(
                      'View Nutrition Label',
                      style: TextStyle(
                          color: cs.primary,
                          fontWeight: FontWeight.w600,
                          fontSize: 13),
                    ),
                  ],
                ),
              ),
              if (_showManualNutrition) ...[
                const SizedBox(height: 12),
                NutritionLabel(
                  nutrition: widget.row.nutrition,
                  title:
                      '${widget.row.servings}× ${linkedItem.displayName}',
                ),
              ],
            ],
          ],
        ),
      ),
    );
  }

  Future<void> _pickFromLibrary(
      BuildContext context, AppProvider provider) async {
    final picked = await showModalBottomSheet<FoodItem>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _LibraryPicker(provider: provider),
    );
    if (picked != null) _linkFoodItem(picked);
  }
}

class _LibraryPicker extends StatefulWidget {
  const _LibraryPicker({required this.provider});
  final AppProvider provider;

  @override
  State<_LibraryPicker> createState() => _LibraryPickerState();
}

class _LibraryPickerState extends State<_LibraryPicker> {
  final _ctrl = TextEditingController();
  String _q = '';

  @override
  Widget build(BuildContext context) {
    final items = _q.isEmpty
        ? widget.provider.foodLibrary
        : widget.provider.foodLibrary
            .where((f) =>
                f.name.toLowerCase().contains(_q.toLowerCase()) ||
                f.brand.toLowerCase().contains(_q.toLowerCase()))
            .toList();

    return DraggableScrollableSheet(
      expand: false,
      initialChildSize: 0.6,
      maxChildSize: 0.9,
      builder: (_, scrollCtrl) => Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          children: [
            Container(
              width: 40,
              height: 4,
              decoration: BoxDecoration(
                color: Theme.of(context).colorScheme.outlineVariant,
                borderRadius: BorderRadius.circular(2),
              ),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _ctrl,
              autofocus: true,
              decoration: const InputDecoration(
                hintText: 'Search food library…',
                prefixIcon: Icon(Icons.search),
                border: OutlineInputBorder(),
                isDense: true,
              ),
              onChanged: (v) => setState(() => _q = v),
            ),
            const SizedBox(height: 8),
            Expanded(
              child: items.isEmpty
                  ? const Center(child: Text('No foods found'))
                  : ListView.builder(
                      controller: scrollCtrl,
                      itemCount: items.length,
                      itemBuilder: (_, i) {
                        final f = items[i];
                        return ListTile(
                          title: Text(f.name),
                          subtitle: Text([
                            if (f.brand.isNotEmpty) f.brand,
                            'Per ${f.servingSize}${f.servingUnit}',
                            if (f.nutrition.calories != null)
                              '${f.nutrition.calories!.toInt()} kcal',
                          ].join(' • ')),
                          onTap: () => Navigator.pop(context, f),
                        );
                      },
                    ),
            ),
          ],
        ),
      ),
    );
  }
}
