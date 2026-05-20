import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';
import '../models/food_item.dart';
import '../models/nutrition_facts.dart';
import '../providers/app_provider.dart';
import 'cloud_sync_screen.dart';
import 'nutrition_facts_form.dart';

class FoodLibraryScreen extends StatefulWidget {
  const FoodLibraryScreen({super.key});

  @override
  State<FoodLibraryScreen> createState() => _FoodLibraryScreenState();
}

class _FoodLibraryScreenState extends State<FoodLibraryScreen> {
  final _searchCtrl = TextEditingController();
  String _query = '';

  @override
  void dispose() {
    _searchCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<AppProvider>();
    final items = _query.isEmpty
        ? provider.foodLibrary
        : provider.foodLibrary
            .where((f) =>
                f.name.toLowerCase().contains(_query.toLowerCase()) ||
                f.brand.toLowerCase().contains(_query.toLowerCase()))
            .toList();

    return Scaffold(
      appBar: AppBar(
        title: const Text('Food Library'),
        centerTitle: true,
        actions: [
          IconButton(
            icon: const Icon(Icons.cloud_download),
            tooltip: 'Sync with cloud',
            onPressed: () => Navigator.push(
                context,
                MaterialPageRoute(
                    builder: (_) => const CloudSyncScreen())),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _openEditor(context, null),
        icon: const Icon(Icons.add),
        label: const Text('Add Food'),
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.all(12),
            child: TextField(
              controller: _searchCtrl,
              decoration: InputDecoration(
                hintText: 'Search foods…',
                prefixIcon: const Icon(Icons.search),
                suffixIcon: _query.isNotEmpty
                    ? IconButton(
                        icon: const Icon(Icons.clear),
                        onPressed: () {
                          _searchCtrl.clear();
                          setState(() => _query = '');
                        })
                    : null,
                border: const OutlineInputBorder(),
                isDense: true,
              ),
              onChanged: (v) => setState(() => _query = v),
            ),
          ),
          Expanded(
            child: items.isEmpty
                ? Center(
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(Icons.menu_book,
                            size: 64,
                            color: Theme.of(context)
                                .colorScheme
                                .outlineVariant),
                        const SizedBox(height: 12),
                        Text(_query.isEmpty
                            ? 'No foods in library yet'
                            : 'No results for "$_query"'),
                        const SizedBox(height: 8),
                        if (_query.isEmpty)
                          FilledButton.icon(
                            onPressed: () => _openEditor(context, null),
                            icon: const Icon(Icons.add),
                            label: const Text('Add First Food'),
                          ),
                      ],
                    ),
                  )
                : ListView.builder(
                    padding:
                        const EdgeInsets.fromLTRB(12, 0, 12, 100),
                    itemCount: items.length,
                    itemBuilder: (context, i) => _FoodItemCard(
                      item: items[i],
                      onEdit: () => _openEditor(context, items[i]),
                      onDelete: () => _confirmDelete(context, items[i]),
                    ),
                  ),
          ),
        ],
      ),
    );
  }

  Future<void> _openEditor(BuildContext context, FoodItem? existing) async {
    await Navigator.push(
      context,
      MaterialPageRoute(
        builder: (_) => EditFoodItemScreen(existing: existing),
      ),
    );
  }

  Future<void> _confirmDelete(BuildContext context, FoodItem item) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete Food Item'),
        content: Text('Delete "${item.displayName}" from the library?'),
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
      await context.read<AppProvider>().deleteFoodItem(item.id);
    }
  }
}

class _FoodItemCard extends StatelessWidget {
  const _FoodItemCard(
      {required this.item, required this.onEdit, required this.onDelete});
  final FoodItem item;
  final VoidCallback onEdit;
  final VoidCallback onDelete;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final cal = item.nutrition.calories;
    final protein = item.nutrition.proteinG;
    final carbs = item.nutrition.totalCarbsG;
    final fat = item.nutrition.totalFatG;

    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ExpansionTile(
        leading: CircleAvatar(
          backgroundColor: cs.primaryContainer,
          child: Icon(Icons.set_meal,
              color: cs.onPrimaryContainer, size: 20),
        ),
        title: Text(item.name,
            style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text([
          if (item.brand.isNotEmpty) item.brand,
          'Per ${item.servingSize}${item.servingUnit}',
          if (cal != null) '${cal.toInt()} kcal',
        ].join(' • ')),
        trailing: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            IconButton(
                icon: const Icon(Icons.edit, size: 20), onPressed: onEdit),
            IconButton(
              icon: Icon(Icons.delete, size: 20, color: cs.error),
              onPressed: onDelete,
            ),
          ],
        ),
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (protein != null || carbs != null || fat != null)
                  Row(
                    children: [
                      if (protein != null)
                        _MacroChip('P', '${protein.toInt()}g', Colors.blue),
                      if (carbs != null)
                        _MacroChip('C', '${carbs.toInt()}g', Colors.orange),
                      if (fat != null)
                        _MacroChip('F', '${fat.toInt()}g', Colors.green),
                    ],
                  ),
                const SizedBox(height: 8),
                NutritionLabel(
                  nutrition: item.nutrition,
                  servingSize: item.servingSize,
                  servingUnit: item.servingUnit,
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _MacroChip extends StatelessWidget {
  const _MacroChip(this.label, this.value, this.color);
  final String label;
  final String value;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(right: 8),
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(
        color: color.withOpacity(0.15),
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: color.withOpacity(0.4)),
      ),
      child: Text('$label: $value',
          style: TextStyle(
              fontSize: 12, fontWeight: FontWeight.w600, color: color)),
    );
  }
}

// ── Edit/Create food item screen ──────────────────────────────────────────────

class EditFoodItemScreen extends StatefulWidget {
  const EditFoodItemScreen({super.key, this.existing});
  final FoodItem? existing;

  @override
  State<EditFoodItemScreen> createState() => _EditFoodItemScreenState();
}

class _EditFoodItemScreenState extends State<EditFoodItemScreen> {
  final _formKey = GlobalKey<FormState>();
  late TextEditingController _name;
  late TextEditingController _brand;
  late TextEditingController _servingSize;
  late TextEditingController _servingUnit;
  NutritionFacts _nutrition = const NutritionFacts();

  @override
  void initState() {
    super.initState();
    final f = widget.existing;
    _name = TextEditingController(text: f?.name ?? '');
    _brand = TextEditingController(text: f?.brand ?? '');
    _servingSize = TextEditingController(
        text: f?.servingSize.toString() ?? '1');
    _servingUnit =
        TextEditingController(text: f?.servingUnit ?? 'serving');
    _nutrition = f?.nutrition ?? const NutritionFacts();
  }

  @override
  void dispose() {
    _name.dispose();
    _brand.dispose();
    _servingSize.dispose();
    _servingUnit.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final isEditing = widget.existing != null;
    return Scaffold(
      appBar: AppBar(
          title: Text(isEditing ? 'Edit Food Item' : 'New Food Item')),
      body: Form(
        key: _formKey,
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            // Basic info
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Basic Info',
                        style: Theme.of(context).textTheme.titleMedium),
                    const SizedBox(height: 12),
                    TextFormField(
                      controller: _name,
                      decoration: const InputDecoration(
                        labelText: 'Food Name *',
                        hintText: 'e.g., Chicken Breast',
                        border: OutlineInputBorder(),
                      ),
                      validator: (v) => v == null || v.trim().isEmpty
                          ? 'Required'
                          : null,
                    ),
                    const SizedBox(height: 12),
                    TextFormField(
                      controller: _brand,
                      decoration: const InputDecoration(
                        labelText: 'Brand (optional)',
                        hintText: "e.g., Tyson",
                        border: OutlineInputBorder(),
                      ),
                    ),
                    const SizedBox(height: 12),
                    Row(
                      children: [
                        Expanded(
                          child: TextFormField(
                            controller: _servingSize,
                            decoration: const InputDecoration(
                              labelText: 'Serving Size *',
                              border: OutlineInputBorder(),
                            ),
                            keyboardType:
                                const TextInputType.numberWithOptions(
                                    decimal: true),
                            validator: (v) =>
                                double.tryParse(v ?? '') == null
                                    ? 'Enter a number'
                                    : null,
                          ),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: TextFormField(
                            controller: _servingUnit,
                            decoration: const InputDecoration(
                              labelText: 'Unit',
                              hintText: 'g, oz, cup…',
                              border: OutlineInputBorder(),
                            ),
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),

            // Nutrition
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Nutrition Facts (per serving)',
                        style: Theme.of(context).textTheme.titleMedium),
                    const SizedBox(height: 16),
                    NutritionFactsForm(
                      initial: _nutrition,
                      onChanged: (n) => _nutrition = n,
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 24),

            FilledButton(
              onPressed: _save,
              child: Text(isEditing ? 'Update' : 'Save to Library'),
            ),
            const SizedBox(height: 24),
          ],
        ),
      ),
    );
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;
    final provider = context.read<AppProvider>();
    final item = FoodItem(
      id: widget.existing?.id ?? const Uuid().v4(),
      name: _name.text.trim(),
      brand: _brand.text.trim(),
      servingSize:
          double.tryParse(_servingSize.text) ?? 1.0,
      servingUnit: _servingUnit.text.trim().isEmpty
          ? 'serving'
          : _servingUnit.text.trim(),
      nutrition: _nutrition,
      createdAt: widget.existing?.createdAt ?? DateTime.now(),
    );
    if (widget.existing != null) {
      await provider.updateFoodItem(item);
    } else {
      await provider.addFoodItem(item);
    }
    if (mounted) Navigator.pop(context);
  }
}
