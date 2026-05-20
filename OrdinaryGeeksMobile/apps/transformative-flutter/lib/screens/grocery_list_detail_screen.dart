import 'package:flutter/material.dart';

import '../models/food_item.dart';
import '../models/meal_plan.dart';
import '../services/api_service.dart';
import 'food_library_screen.dart';

/// Check off items as you shop. Optimistic UI — toggles flip immediately
/// and only roll back if the server call fails. Tapping the pencil opens
/// the nutrition editor for the linked global food (handy after looking
/// at the actual label on the can you just bought).
class GroceryListDetailScreen extends StatefulWidget {
  const GroceryListDetailScreen({super.key, required this.listId});

  final String listId;

  @override
  State<GroceryListDetailScreen> createState() =>
      _GroceryListDetailScreenState();
}

class _GroceryListDetailScreenState extends State<GroceryListDetailScreen> {
  GroceryListData? _list;
  String? _error;
  bool _loading = false;

  @override
  void initState() {
    super.initState();
    _reload();
  }

  Future<void> _reload() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    final res = await ApiService.instance.getGroceryList(widget.listId);
    if (!mounted) return;
    setState(() {
      _loading = false;
      if (res.success && res.data != null) {
        _list = res.data;
      } else {
        _error = res.error ?? 'Failed to load.';
      }
    });
  }

  Future<void> _toggle(GroceryListItem item) async {
    final list = _list;
    if (list == null) return;
    final newValue = !item.purchased;

    // Optimistic flip.
    setState(() => item.purchased = newValue);

    final res = await ApiService.instance.updateGroceryItem(
      listId: list.id,
      itemId: item.id,
      purchased: newValue,
    );
    if (!res.success && mounted) {
      // Roll back.
      setState(() => item.purchased = !newValue);
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(
          content: Text('Could not save: ${res.error ?? "unknown"}')));
    }
  }

  Future<void> _saveNotes(GroceryListItem item, String notes) async {
    final list = _list;
    if (list == null) return;
    final previous = item.notes;
    setState(() => item.notes = notes);
    final res = await ApiService.instance.updateGroceryItem(
      listId: list.id,
      itemId: item.id,
      notes: notes,
    );
    if (!res.success && mounted) {
      setState(() => item.notes = previous);
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(
          content: Text('Could not save notes: ${res.error ?? "unknown"}')));
    }
  }

  Future<void> _editNutrition(GroceryListItem item) async {
    if (item.globalFoodItemId == null) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(
        content: Text(
            'No linked food. The admin can link this item from the meal plan editor.'),
      ));
      return;
    }
    // Pull the most recent global food data so the editor opens with
    // up-to-date numbers.
    final res = await ApiService.instance.fetchGlobalFoods(pageSize: 500);
    if (!res.success || res.data == null) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(
          content: Text('Could not load food: ${res.error ?? "unknown"}')));
      return;
    }
    FoodItem? food;
    for (final f in res.data!) {
      if (f.id == item.globalFoodItemId) {
        food = f;
        break;
      }
    }
    if (food == null) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(
        content: Text('Linked food not found in the global library.'),
      ));
      return;
    }
    if (!mounted) return;
    await Navigator.push(
      context,
      MaterialPageRoute(
        // Opens the existing food editor prefilled with this global food.
        // Saving creates a personal copy in the user's library reflecting
        // the actual numbers from the carton/can they bought. (Updating
        // the canonical global food itself requires admin access via the
        // web app.)
        builder: (_) => EditFoodItemScreen(existing: food),
      ),
    );
    if (mounted) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(
        content: Text(
            'Saved to your personal food library. Use the web app to update the global entry.'),
      ));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(_list?.name ?? 'Grocery List'),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: _loading ? null : _reload,
          ),
        ],
      ),
      body: _buildBody(),
    );
  }

  Widget _buildBody() {
    if (_list == null && _loading) {
      return const Center(child: CircularProgressIndicator());
    }
    if (_error != null) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Text(_error!,
              textAlign: TextAlign.center,
              style: TextStyle(color: Theme.of(context).colorScheme.error)),
        ),
      );
    }
    final list = _list;
    if (list == null) return const SizedBox.shrink();

    final purchased = list.items.where((i) => i.purchased).length;
    final total = list.items.length;

    // Group by category, alphabetical.
    final byCat = <String, List<GroceryListItem>>{};
    for (final i in list.items) {
      byCat.putIfAbsent(i.category, () => []).add(i);
    }
    final cats = byCat.keys.toList()..sort();

    return Column(
      children: [
        Container(
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
          color: Theme.of(context).colorScheme.surfaceContainerHighest,
          child: Row(
            children: [
              Text('$purchased / $total purchased',
                  style: const TextStyle(fontWeight: FontWeight.bold)),
              const Spacer(),
              if (total > 0)
                SizedBox(
                  width: 100,
                  child: ClipRRect(
                    borderRadius: BorderRadius.circular(4),
                    child: LinearProgressIndicator(
                      value: purchased / total,
                      minHeight: 6,
                    ),
                  ),
                ),
            ],
          ),
        ),
        Expanded(
          child: RefreshIndicator(
            onRefresh: _reload,
            child: ListView(
              padding: const EdgeInsets.all(12),
              children: [
                for (final cat in cats) ...[
                  Padding(
                    padding: const EdgeInsets.fromLTRB(4, 12, 4, 6),
                    child: Text(cat.toUpperCase(),
                        style: TextStyle(
                            fontSize: 11,
                            fontWeight: FontWeight.bold,
                            color: Colors.grey.shade700)),
                  ),
                  for (final item in byCat[cat]!) _itemTile(item),
                ],
              ],
            ),
          ),
        ),
      ],
    );
  }

  Widget _itemTile(GroceryListItem item) {
    return Card(
      margin: const EdgeInsets.only(bottom: 6),
      child: Padding(
        padding: const EdgeInsets.all(10),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Checkbox(
              value: item.purchased,
              onChanged: (_) => _toggle(item),
            ),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    '${_round1(item.quantity)} ${item.unit} · ${item.name}',
                    style: TextStyle(
                      fontWeight: FontWeight.w600,
                      decoration: item.purchased
                          ? TextDecoration.lineThrough
                          : null,
                      color: item.purchased
                          ? Colors.grey.shade600
                          : null,
                    ),
                  ),
                  const SizedBox(height: 4),
                  TextFormField(
                    initialValue: item.notes ?? '',
                    decoration: const InputDecoration(
                      hintText: 'Notes (brand, store, price…)',
                      isDense: true,
                      border: InputBorder.none,
                    ),
                    style: const TextStyle(fontSize: 12),
                    onFieldSubmitted: (val) => _saveNotes(item, val),
                    onEditingComplete: () => FocusScope.of(context).unfocus(),
                  ),
                ],
              ),
            ),
            IconButton(
              icon: const Icon(Icons.edit, size: 18),
              tooltip: 'Update nutrition info',
              visualDensity: VisualDensity.compact,
              onPressed: item.globalFoodItemId == null
                  ? null
                  : () => _editNutrition(item),
            ),
          ],
        ),
      ),
    );
  }

  String _round1(double x) {
    if (x == x.roundToDouble()) return x.toStringAsFixed(0);
    return x.toStringAsFixed(1);
  }
}
