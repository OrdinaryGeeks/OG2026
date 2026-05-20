import 'package:flutter/material.dart';
import '../models/nutrition_facts.dart';

/// A reusable form widget for entering full nutrition facts.
/// Returns the entered values via [onChanged].
class NutritionFactsForm extends StatefulWidget {
  const NutritionFactsForm({
    super.key,
    this.initial,
    required this.onChanged,
    this.compact = false,
  });
  final NutritionFacts? initial;
  final ValueChanged<NutritionFacts> onChanged;
  final bool compact;

  @override
  State<NutritionFactsForm> createState() => _NutritionFactsFormState();
}

class _NutritionFactsFormState extends State<NutritionFactsForm> {
  // Controllers keyed by field name
  final Map<String, TextEditingController> _ctrl = {};
  final Map<String, bool> _flags = {};

  final _fields = [
    _NField('calories', 'Calories', 'kcal', isBold: true),
    _NField('totalFatG', 'Total Fat', 'g'),
    _NField('saturatedFatG', '  Saturated Fat', 'g', indent: true),
    _NField('transFatG', '  Trans Fat', 'g', indent: true),
    _NField('polyunsaturatedFatG', '  Polyunsaturated Fat', 'g', indent: true),
    _NField('monounsaturatedFatG', '  Monounsaturated Fat', 'g', indent: true),
    _NField('cholesterolMg', 'Cholesterol', 'mg'),
    _NField('sodiumMg', 'Sodium', 'mg'),
    _NField('totalCarbsG', 'Total Carbohydrate', 'g'),
    _NField('dietaryFiberG', '  Dietary Fiber', 'g', indent: true),
    _NField('totalSugarsG', '  Total Sugars', 'g', indent: true),
    _NField('addedSugarsG', '    Added Sugars', 'g', indent: true),
    _NField('proteinG', 'Protein', 'g', isBold: true),
    _NField('vitaminDPct', 'Vitamin D', '% DV', isVitamin: true),
    _NField('vitaminCPct', 'Vitamin C', '% DV', isVitamin: true),
    _NField('vitaminAPct', 'Vitamin A', '% DV', isVitamin: true),
    _NField('vitaminB6Pct', 'Vitamin B6', '% DV', isVitamin: true),
    _NField('vitaminB12Pct', 'Vitamin B12', '% DV', isVitamin: true),
    _NField('vitaminEPct', 'Vitamin E', '% DV', isVitamin: true),
    _NField('vitaminKPct', 'Vitamin K', '% DV', isVitamin: true),
    _NField('calciumMg', 'Calcium', 'mg', isMineral: true),
    _NField('ironMg', 'Iron', 'mg', isMineral: true),
    _NField('potassiumMg', 'Potassium', 'mg', isMineral: true),
    _NField('magnesiumMg', 'Magnesium', 'mg', isMineral: true),
    _NField('zincMg', 'Zinc', 'mg', isMineral: true),
    _NField('phosphorusMg', 'Phosphorus', 'mg', isMineral: true),
  ];

  final _flagFields = [
    _FlagField('glutenFree', 'Gluten-Free'),
    _FlagField('dairyFree', 'Dairy-Free'),
    _FlagField('vegan', 'Vegan'),
    _FlagField('vegetarian', 'Vegetarian'),
    _FlagField('organic', 'Organic'),
  ];

  @override
  void initState() {
    super.initState();
    final n = widget.initial ?? const NutritionFacts();
    _initCtrl('calories', n.calories);
    _initCtrl('totalFatG', n.totalFatG);
    _initCtrl('saturatedFatG', n.saturatedFatG);
    _initCtrl('transFatG', n.transFatG);
    _initCtrl('polyunsaturatedFatG', n.polyunsaturatedFatG);
    _initCtrl('monounsaturatedFatG', n.monounsaturatedFatG);
    _initCtrl('cholesterolMg', n.cholesterolMg);
    _initCtrl('sodiumMg', n.sodiumMg);
    _initCtrl('totalCarbsG', n.totalCarbsG);
    _initCtrl('dietaryFiberG', n.dietaryFiberG);
    _initCtrl('totalSugarsG', n.totalSugarsG);
    _initCtrl('addedSugarsG', n.addedSugarsG);
    _initCtrl('proteinG', n.proteinG);
    _initCtrl('vitaminDPct', n.vitaminDPct);
    _initCtrl('vitaminCPct', n.vitaminCPct);
    _initCtrl('vitaminAPct', n.vitaminAPct);
    _initCtrl('vitaminB6Pct', n.vitaminB6Pct);
    _initCtrl('vitaminB12Pct', n.vitaminB12Pct);
    _initCtrl('vitaminEPct', n.vitaminEPct);
    _initCtrl('vitaminKPct', n.vitaminKPct);
    _initCtrl('calciumMg', n.calciumMg);
    _initCtrl('ironMg', n.ironMg);
    _initCtrl('potassiumMg', n.potassiumMg);
    _initCtrl('magnesiumMg', n.magnesiumMg);
    _initCtrl('zincMg', n.zincMg);
    _initCtrl('phosphorusMg', n.phosphorusMg);
    _flags['glutenFree'] = n.glutenFree;
    _flags['dairyFree'] = n.dairyFree;
    _flags['vegan'] = n.vegan;
    _flags['vegetarian'] = n.vegetarian;
    _flags['organic'] = n.organic;
  }

  void _initCtrl(String key, double? value) {
    _ctrl[key] = TextEditingController(
        text: value == null
            ? ''
            : value == value.truncateToDouble()
                ? value.toInt().toString()
                : value.toStringAsFixed(1));
    _ctrl[key]!.addListener(_notify);
  }

  @override
  void dispose() {
    for (final c in _ctrl.values) {
      c.dispose();
    }
    super.dispose();
  }

  double? _v(String key) => double.tryParse(_ctrl[key]?.text ?? '');

  void _notify() {
    widget.onChanged(NutritionFacts(
      calories: _v('calories'),
      totalFatG: _v('totalFatG'),
      saturatedFatG: _v('saturatedFatG'),
      transFatG: _v('transFatG'),
      polyunsaturatedFatG: _v('polyunsaturatedFatG'),
      monounsaturatedFatG: _v('monounsaturatedFatG'),
      cholesterolMg: _v('cholesterolMg'),
      sodiumMg: _v('sodiumMg'),
      totalCarbsG: _v('totalCarbsG'),
      dietaryFiberG: _v('dietaryFiberG'),
      totalSugarsG: _v('totalSugarsG'),
      addedSugarsG: _v('addedSugarsG'),
      proteinG: _v('proteinG'),
      vitaminDPct: _v('vitaminDPct'),
      vitaminCPct: _v('vitaminCPct'),
      vitaminAPct: _v('vitaminAPct'),
      vitaminB6Pct: _v('vitaminB6Pct'),
      vitaminB12Pct: _v('vitaminB12Pct'),
      vitaminEPct: _v('vitaminEPct'),
      vitaminKPct: _v('vitaminKPct'),
      calciumMg: _v('calciumMg'),
      ironMg: _v('ironMg'),
      potassiumMg: _v('potassiumMg'),
      magnesiumMg: _v('magnesiumMg'),
      zincMg: _v('zincMg'),
      phosphorusMg: _v('phosphorusMg'),
      glutenFree: _flags['glutenFree'] ?? false,
      dairyFree: _flags['dairyFree'] ?? false,
      vegan: _flags['vegan'] ?? false,
      vegetarian: _flags['vegetarian'] ?? false,
      organic: _flags['organic'] ?? false,
    ));
  }

  bool _showVitaminsAndMinerals = false;

  @override
  Widget build(BuildContext context) {
    final macroFields = _fields.where((f) => !f.isVitamin && !f.isMineral).toList();
    final vitaminFields = _fields.where((f) => f.isVitamin).toList();
    final mineralFields = _fields.where((f) => f.isMineral).toList();
    final expanded = !widget.compact || _showVitaminsAndMinerals;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        // Macros
        _sectionHeader(context, 'Macronutrients'),
        ...macroFields.map((f) => _fieldRow(f)),
        const SizedBox(height: 16),

        // Vitamins & Minerals
        if (expanded) ...[
          _sectionHeader(context, 'Vitamins (% Daily Value)'),
          _twoColFields(vitaminFields),
          const SizedBox(height: 16),
          _sectionHeader(context, 'Minerals'),
          _twoColFields(mineralFields),
          const SizedBox(height: 16),
          if (widget.compact)
            TextButton.icon(
              onPressed: () => setState(() => _showVitaminsAndMinerals = false),
              icon: const Icon(Icons.expand_less, size: 16),
              label: const Text('Hide Vitamins & Minerals'),
            ),
        ] else
          OutlinedButton.icon(
            onPressed: () => setState(() => _showVitaminsAndMinerals = true),
            icon: const Icon(Icons.expand_more, size: 16),
            label: const Text('Add Vitamins & Minerals'),
          ),

        // Dietary flags
        _sectionHeader(context, 'Dietary Info'),
        Wrap(
          spacing: 8,
          runSpacing: 4,
          children: _flagFields.map((f) {
            return FilterChip(
              label: Text(f.label),
              selected: _flags[f.key] ?? false,
              onSelected: (v) => setState(() {
                _flags[f.key] = v;
                _notify();
              }),
            );
          }).toList(),
        ),
      ],
    );
  }

  Widget _sectionHeader(BuildContext context, String title) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Text(title,
          style: Theme.of(context).textTheme.labelLarge?.copyWith(
                color: Theme.of(context).colorScheme.primary,
                fontWeight: FontWeight.w700,
              )),
    );
  }

  Widget _fieldRow(_NField f) {
    return Padding(
      padding: EdgeInsets.only(
          left: f.indent ? 16.0 : 0, bottom: 8),
      child: Row(
        children: [
          Expanded(
            flex: 3,
            child: Text(
              f.label.trim(),
              style: TextStyle(
                fontWeight:
                    f.isBold ? FontWeight.bold : FontWeight.normal,
                fontSize: f.indent ? 13 : 14,
              ),
            ),
          ),
          Expanded(
            flex: 2,
            child: TextFormField(
              controller: _ctrl[f.key],
              decoration: InputDecoration(
                isDense: true,
                contentPadding:
                    const EdgeInsets.symmetric(horizontal: 8, vertical: 8),
                border: const OutlineInputBorder(),
                suffixText: f.unit,
                suffixStyle: const TextStyle(fontSize: 11),
              ),
              keyboardType:
                  const TextInputType.numberWithOptions(decimal: true),
              style: const TextStyle(fontSize: 14),
            ),
          ),
        ],
      ),
    );
  }

  Widget _twoColFields(List<_NField> fields) {
    return GridView.builder(
      shrinkWrap: true,
      physics: const NeverScrollableScrollPhysics(),
      gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
        crossAxisCount: 2,
        childAspectRatio: 3.2,
        crossAxisSpacing: 8,
        mainAxisSpacing: 8,
      ),
      itemCount: fields.length,
      itemBuilder: (context, i) {
        final f = fields[i];
        return Row(
          children: [
            Expanded(
              child: TextFormField(
                controller: _ctrl[f.key],
                decoration: InputDecoration(
                  labelText: f.label.trim(),
                  isDense: true,
                  border: const OutlineInputBorder(),
                  suffixText: f.unit,
                  suffixStyle: const TextStyle(fontSize: 10),
                ),
                keyboardType:
                    const TextInputType.numberWithOptions(decimal: true),
                style: const TextStyle(fontSize: 13),
              ),
            ),
          ],
        );
      },
    );
  }
}

class _NField {
  final String key;
  final String label;
  final String unit;
  final bool indent;
  final bool isBold;
  final bool isVitamin;
  final bool isMineral;
  const _NField(this.key, this.label, this.unit,
      {this.indent = false,
      this.isBold = false,
      this.isVitamin = false,
      this.isMineral = false});
}

class _FlagField {
  final String key;
  final String label;
  const _FlagField(this.key, this.label);
}

/// Read-only nutrition label display widget (like a food label)
class NutritionLabel extends StatelessWidget {
  const NutritionLabel({
    super.key,
    required this.nutrition,
    this.servingSize,
    this.servingUnit,
    this.title = 'Nutrition Facts',
  });
  final NutritionFacts nutrition;
  final double? servingSize;
  final String? servingUnit;
  final String title;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Container(
      decoration: BoxDecoration(
        border: Border.all(color: cs.outline),
        borderRadius: BorderRadius.circular(8),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            width: double.infinity,
            color: cs.surfaceContainerHighest,
            padding:
                const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title,
                    style: Theme.of(context)
                        .textTheme
                        .titleMedium
                        ?.copyWith(fontWeight: FontWeight.bold)),
                if (servingSize != null)
                  Text(
                      'Serving size: $servingSize ${servingUnit ?? ''}',
                      style: Theme.of(context).textTheme.bodySmall),
              ],
            ),
          ),
          const Divider(height: 1, thickness: 4),
          if (nutrition.calories != null)
            _bigCalRow(context, nutrition.calories!),
          const Divider(height: 1, thickness: 4),
          Padding(
            padding: const EdgeInsets.all(8),
            child: Column(
              children: [
                _row(context, 'Total Fat', nutrition.totalFatG, 'g',
                    dv: DailyValues.totalFatG, bold: true),
                _row(context, '  Saturated Fat',
                    nutrition.saturatedFatG, 'g',
                    dv: DailyValues.saturatedFatG, indent: true),
                _row(context, '  Trans Fat',
                    nutrition.transFatG, 'g', indent: true),
                _row(context, 'Cholesterol', nutrition.cholesterolMg, 'mg',
                    dv: DailyValues.cholesterolMg, bold: true),
                _row(context, 'Sodium', nutrition.sodiumMg, 'mg',
                    dv: DailyValues.sodiumMg, bold: true),
                _row(context, 'Total Carbohydrate', nutrition.totalCarbsG,
                    'g', dv: DailyValues.totalCarbsG, bold: true),
                _row(context, '  Dietary Fiber', nutrition.dietaryFiberG,
                    'g', dv: DailyValues.dietaryFiberG, indent: true),
                _row(context, '  Total Sugars', nutrition.totalSugarsG,
                    'g', indent: true),
                _row(context, '    Added Sugars', nutrition.addedSugarsG,
                    'g', indent: true, dv: DailyValues.addedSugarsG),
                _row(context, 'Protein', nutrition.proteinG, 'g',
                    bold: true),
                const Divider(height: 8, thickness: 4),
                // Vitamins & minerals
                if (_anyVitMin(nutrition))
                  Wrap(
                    children: [
                      _vmChip('Vit D', nutrition.vitaminDPct),
                      _vmChip('Vit C', nutrition.vitaminCPct),
                      _vmChip('Vit A', nutrition.vitaminAPct),
                      _vmChip('Vit B6', nutrition.vitaminB6Pct),
                      _vmChip('Vit B12', nutrition.vitaminB12Pct),
                      _vmChip('Vit E', nutrition.vitaminEPct),
                      _vmChip('Vit K', nutrition.vitaminKPct),
                      _vmChip('Calcium', _mgPct(nutrition.calciumMg, DailyValues.calciumMg)),
                      _vmChip('Iron', _mgPct(nutrition.ironMg, DailyValues.ironMg)),
                      _vmChip('Potassium', _mgPct(nutrition.potassiumMg, DailyValues.potassiumMg)),
                      _vmChip('Magnesium', nutrition.magnesiumMg != null
                          ? nutrition.magnesiumMg! / 4.2 : null),
                      _vmChip('Zinc', nutrition.zincMg != null
                          ? nutrition.zincMg! / 0.11 : null),
                    ].where((w) => w != null).cast<Widget>().toList(),
                  ),
                // Dietary tags
                if (_anyTags(nutrition))
                  Padding(
                    padding: const EdgeInsets.only(top: 8),
                    child: Wrap(
                      spacing: 6,
                      children: [
                        if (nutrition.glutenFree) _tag('Gluten-Free', context),
                        if (nutrition.dairyFree) _tag('Dairy-Free', context),
                        if (nutrition.vegan) _tag('Vegan', context),
                        if (nutrition.vegetarian)
                          _tag('Vegetarian', context),
                        if (nutrition.organic) _tag('Organic', context),
                        ...nutrition.customTags
                            .map((t) => _tag(t, context)),
                      ],
                    ),
                  ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  bool _anyVitMin(NutritionFacts n) =>
      n.vitaminDPct != null || n.calciumMg != null || n.ironMg != null;

  bool _anyTags(NutritionFacts n) =>
      n.glutenFree ||
      n.dairyFree ||
      n.vegan ||
      n.vegetarian ||
      n.organic ||
      n.customTags.isNotEmpty;

  double? _mgPct(double? mg, double dv) =>
      mg == null ? null : (mg / dv) * 100;

  Widget _bigCalRow(BuildContext context, double cal) {
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      child: Row(
        children: [
          Text('Calories',
              style: Theme.of(context)
                  .textTheme
                  .titleMedium
                  ?.copyWith(fontWeight: FontWeight.bold)),
          const Spacer(),
          Text(cal.toInt().toString(),
              style: Theme.of(context)
                  .textTheme
                  .headlineSmall
                  ?.copyWith(fontWeight: FontWeight.bold)),
        ],
      ),
    );
  }

  Widget _row(BuildContext context, String label, double? value, String unit,
      {double? dv, bool bold = false, bool indent = false}) {
    if (value == null) return const SizedBox.shrink();
    final pct = dv != null ? (value / dv * 100).round() : null;
    return Padding(
      padding: EdgeInsets.only(
          left: indent ? 12.0 : 0, top: 2, bottom: 2),
      child: Row(
        children: [
          Text(label.trim(),
              style: TextStyle(
                  fontWeight:
                      bold ? FontWeight.bold : FontWeight.normal,
                  fontSize: indent ? 12 : 13)),
          const SizedBox(width: 4),
          Text(
              '${value == value.truncateToDouble() ? value.toInt() : value.toStringAsFixed(1)}$unit',
              style: TextStyle(
                  fontWeight:
                      bold ? FontWeight.bold : FontWeight.normal,
                  fontSize: indent ? 12 : 13)),
          const Spacer(),
          if (pct != null)
            Text('$pct% DV',
                style: TextStyle(
                    fontWeight: FontWeight.bold,
                    fontSize: 12,
                    color: Theme.of(context).colorScheme.onSurfaceVariant)),
        ],
      ),
    );
  }

  Widget? _vmChip(String label, double? pct) {
    if (pct == null) return null;
    return Padding(
      padding: const EdgeInsets.only(right: 12, bottom: 2),
      child: Text('$label ${pct.round()}%',
          style: const TextStyle(fontSize: 12)),
    );
  }

  Widget _tag(String label, BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
      decoration: BoxDecoration(
        color: Theme.of(context).colorScheme.primaryContainer,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Text(label,
          style: TextStyle(
              fontSize: 11,
              color:
                  Theme.of(context).colorScheme.onPrimaryContainer)),
    );
  }
}
