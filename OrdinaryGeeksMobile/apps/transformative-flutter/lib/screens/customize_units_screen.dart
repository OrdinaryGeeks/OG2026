import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/unit_settings.dart';
import '../providers/app_provider.dart';

class CustomizeUnitsScreen extends StatefulWidget {
  const CustomizeUnitsScreen({super.key});

  @override
  State<CustomizeUnitsScreen> createState() => _CustomizeUnitsScreenState();
}

class _CustomizeUnitsScreenState extends State<CustomizeUnitsScreen> {
  late UnitSettings _settings;

  @override
  void initState() {
    super.initState();
    _settings = context.read<AppProvider>().unitSettings;
  }

  Future<void> _save() async {
    await context.read<AppProvider>().saveUnitSettings(_settings);
    if (mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Unit preferences saved')),
      );
      Navigator.pop(context);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Customize Units'),
        actions: [
          FilledButton(
            onPressed: _save,
            child: const Text('Save'),
          ),
          const SizedBox(width: 8),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          _UnitSection(
            title: 'Weight',
            icon: Icons.fitness_center,
            builtIn: ['kg', 'lbs'],
            custom: _settings.customWeightUnits,
            selected: _settings.weightUnit,
            onSelected: (v) =>
                setState(() => _settings = _settings.copyWith(weightUnit: v)),
            onCustomChanged: (list) => setState(
                () => _settings = _settings.copyWith(customWeightUnits: list)),
          ),
          const SizedBox(height: 16),
          _UnitSection(
            title: 'Distance',
            icon: Icons.straighten,
            builtIn: ['mi', 'km', 'ft'],
            custom: _settings.customDistanceUnits,
            selected: _settings.distanceUnit,
            onSelected: (v) => setState(
                () => _settings = _settings.copyWith(distanceUnit: v)),
            onCustomChanged: (list) => setState(() =>
                _settings = _settings.copyWith(customDistanceUnits: list)),
          ),
          const SizedBox(height: 16),
          _UnitSection(
            title: 'Drink',
            icon: Icons.local_drink,
            builtIn: ['fl oz', 'litre', 'gal'],
            custom: _settings.customDrinkUnits,
            selected: _settings.drinkUnit,
            onSelected: (v) =>
                setState(() => _settings = _settings.copyWith(drinkUnit: v)),
            onCustomChanged: (list) => setState(
                () => _settings = _settings.copyWith(customDrinkUnits: list)),
          ),
          const SizedBox(height: 16),
          _UnitSection(
            title: 'Food',
            icon: Icons.restaurant,
            builtIn: ['oz', 'g'],
            custom: _settings.customFoodUnits,
            selected: _settings.foodUnit,
            onSelected: (v) =>
                setState(() => _settings = _settings.copyWith(foodUnit: v)),
            onCustomChanged: (list) => setState(
                () => _settings = _settings.copyWith(customFoodUnits: list)),
          ),
          const SizedBox(height: 24),
        ],
      ),
    );
  }
}

class _UnitSection extends StatelessWidget {
  const _UnitSection({
    required this.title,
    required this.icon,
    required this.builtIn,
    required this.custom,
    required this.selected,
    required this.onSelected,
    required this.onCustomChanged,
  });

  final String title;
  final IconData icon;
  final List<String> builtIn;
  final List<String> custom;
  final String selected;
  final ValueChanged<String> onSelected;
  final ValueChanged<List<String>> onCustomChanged;

  @override
  Widget build(BuildContext context) {
    final all = [...builtIn, ...custom];
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(icon,
                    size: 20,
                    color: Theme.of(context).colorScheme.primary),
                const SizedBox(width: 8),
                Text(title,
                    style: Theme.of(context).textTheme.titleMedium),
              ],
            ),
            const SizedBox(height: 12),
            Text('Default unit:',
                style: Theme.of(context).textTheme.labelMedium),
            const SizedBox(height: 6),
            Wrap(
              spacing: 8,
              runSpacing: 4,
              children: all.map((u) {
                return ChoiceChip(
                  label: Text(u),
                  selected: selected == u,
                  onSelected: (_) => onSelected(u),
                );
              }).toList(),
            ),
            const Divider(height: 24),
            Row(
              children: [
                Text('Custom units:',
                    style: Theme.of(context).textTheme.labelMedium),
                const Spacer(),
                TextButton.icon(
                  onPressed: () =>
                      _addCustomUnit(context, custom, onCustomChanged),
                  icon: const Icon(Icons.add, size: 16),
                  label: const Text('Add'),
                ),
              ],
            ),
            if (custom.isEmpty)
              Text('None added',
                  style: TextStyle(
                      color:
                          Theme.of(context).colorScheme.onSurfaceVariant,
                      fontSize: 12))
            else
              Wrap(
                spacing: 8,
                runSpacing: 4,
                children: custom.map((u) {
                  return Chip(
                    label: Text(u),
                    onDeleted: () {
                      final updated = List<String>.from(custom)..remove(u);
                      onCustomChanged(updated);
                    },
                  );
                }).toList(),
              ),
          ],
        ),
      ),
    );
  }

  Future<void> _addCustomUnit(BuildContext context, List<String> current,
      ValueChanged<List<String>> onChanged) async {
    final ctrl = TextEditingController();
    final result = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text('Add Custom $title Unit'),
        content: TextField(
          controller: ctrl,
          decoration: InputDecoration(
            labelText: '$title unit label',
            hintText: 'e.g., cups',
            border: const OutlineInputBorder(),
          ),
          autofocus: true,
          textCapitalization: TextCapitalization.none,
        ),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: const Text('Cancel')),
          FilledButton(
            onPressed: () {
              final t = ctrl.text.trim();
              Navigator.pop(ctx, t.isEmpty ? null : t);
            },
            child: const Text('Add'),
          ),
        ],
      ),
    );
    if (result != null) {
      onChanged([...current, result]);
    }
  }
}
