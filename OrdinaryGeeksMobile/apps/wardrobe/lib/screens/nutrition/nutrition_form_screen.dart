import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import '../../models/nutrition_models.dart';
import '../../providers/nutrition_provider.dart';

class NutritionFormScreen extends StatefulWidget {
  final NutritionItem? existing; // null = create, non-null = edit
  const NutritionFormScreen({super.key, this.existing});

  @override
  State<NutritionFormScreen> createState() => _NutritionFormScreenState();
}

class _NutritionFormScreenState extends State<NutritionFormScreen> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _name;
  late final TextEditingController _brand;
  late final TextEditingController _serving;
  late final TextEditingController _barcode;
  late final TextEditingController _notes;
  late final Map<String, TextEditingController> _macros;
  bool _isPublic = true;

  static const _macroFields = [
    ('calories', 'Calories'),
    ('totalFatG', 'Total Fat (g)'),
    ('saturatedFatG', 'Saturated Fat (g)'),
    ('transFatG', 'Trans Fat (g)'),
    ('cholesterolMg', 'Cholesterol (mg)'),
    ('sodiumMg', 'Sodium (mg)'),
    ('totalCarbsG', 'Total Carbs (g)'),
    ('dietaryFiberG', 'Dietary Fiber (g)'),
    ('totalSugarsG', 'Total Sugars (g)'),
    ('addedSugarsG', 'Added Sugars (g)'),
    ('proteinG', 'Protein (g)'),
    ('vitaminDMcg', 'Vitamin D (mcg)'),
    ('calciumMg', 'Calcium (mg)'),
    ('ironMg', 'Iron (mg)'),
    ('potassiumMg', 'Potassium (mg)'),
  ];

  @override
  void initState() {
    super.initState();
    final e = widget.existing;
    _name = TextEditingController(text: e?.name ?? '');
    _brand = TextEditingController(text: e?.brand ?? '');
    _serving = TextEditingController(text: e?.servingSize ?? '');
    _barcode = TextEditingController(text: e?.barcode ?? '');
    _notes = TextEditingController(text: e?.notes ?? '');
    _isPublic = e?.isPublic ?? true;

    _macros = {};
    for (final (key, _) in _macroFields) {
      double val = 0;
      if (e != null) {
        val = _getMacroValue(e, key);
      }
      _macros[key] = TextEditingController(
          text: val > 0 ? val.toString() : '');
    }
  }

  double _getMacroValue(NutritionItem e, String key) {
    switch (key) {
      case 'calories': return e.calories;
      case 'totalFatG': return e.totalFatG;
      case 'saturatedFatG': return e.saturatedFatG;
      case 'transFatG': return e.transFatG;
      case 'cholesterolMg': return e.cholesterolMg;
      case 'sodiumMg': return e.sodiumMg;
      case 'totalCarbsG': return e.totalCarbsG;
      case 'dietaryFiberG': return e.dietaryFiberG;
      case 'totalSugarsG': return e.totalSugarsG;
      case 'addedSugarsG': return e.addedSugarsG;
      case 'proteinG': return e.proteinG;
      case 'vitaminDMcg': return e.vitaminDMcg;
      case 'calciumMg': return e.calciumMg;
      case 'ironMg': return e.ironMg;
      case 'potassiumMg': return e.potassiumMg;
      default: return 0;
    }
  }

  @override
  void dispose() {
    _name.dispose();
    _brand.dispose();
    _serving.dispose();
    _barcode.dispose();
    _notes.dispose();
    for (final c in _macros.values) {
      c.dispose();
    }
    super.dispose();
  }

  double _d(String key) =>
      double.tryParse(_macros[key]?.text ?? '') ?? 0;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(widget.existing == null
            ? 'Add Nutrition Item'
            : 'Edit Nutrition Item'),
      ),
      body: SafeArea(
        child: Form(
          key: _formKey,
          child: ListView(
            padding: const EdgeInsets.fromLTRB(16, 16, 16, 32),
            children: [
              TextFormField(
                controller: _name,
                decoration: _inputDec('Food Name *'),
                validator: (v) =>
                    (v == null || v.trim().isEmpty) ? 'Required' : null,
              ),
              const SizedBox(height: 10),
              TextFormField(
                controller: _brand,
                decoration: _inputDec('Brand (optional)'),
              ),
              const SizedBox(height: 10),
              TextFormField(
                controller: _serving,
                decoration: _inputDec('Serving Size (e.g. "1 cup, 240ml")'),
              ),
              const SizedBox(height: 10),
              TextFormField(
                controller: _barcode,
                decoration: _inputDec('Barcode / UPC (optional)'),
              ),
              const Divider(height: 28),
              const Text('Nutrition Facts (per serving)',
                  style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
              const SizedBox(height: 10),
              // Build macro fields in a 2-column grid
              ...List.generate(
                (_macroFields.length / 2).ceil(),
                (row) {
                  final i1 = row * 2;
                  final i2 = row * 2 + 1;
                  return Padding(
                    padding: const EdgeInsets.only(bottom: 8),
                    child: Row(
                      children: [
                        Expanded(child: _macroField(_macroFields[i1])),
                        const SizedBox(width: 10),
                        if (i2 < _macroFields.length)
                          Expanded(child: _macroField(_macroFields[i2]))
                        else
                          const Expanded(child: SizedBox()),
                      ],
                    ),
                  );
                },
              ),
              const Divider(height: 28),
              TextFormField(
                controller: _notes,
                decoration: _inputDec('Notes (optional)'),
                maxLines: 3,
              ),
              const SizedBox(height: 12),
              SwitchListTile(
                title: const Text('Make Public'),
                subtitle: const Text(
                    'Other users can see and download this item'),
                value: _isPublic,
                onChanged: (v) => setState(() => _isPublic = v),
                activeColor: const Color(0xFFD4A373),
                contentPadding: EdgeInsets.zero,
              ),
              const SizedBox(height: 16),
              SizedBox(
                width: double.infinity,
                child: ElevatedButton(
                  onPressed: _save,
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFF2D2926),
                    foregroundColor: Colors.white,
                    padding: const EdgeInsets.symmetric(vertical: 16),
                  ),
                  child: Text(
                    widget.existing == null ? 'Save Item' : 'Update Item',
                    style: const TextStyle(fontSize: 16),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _macroField((String, String) field) {
    final (key, label) = field;
    return TextFormField(
      controller: _macros[key],
      decoration: _inputDec(label),
      keyboardType: const TextInputType.numberWithOptions(decimal: true),
      inputFormatters: [
        FilteringTextInputFormatter.allow(RegExp(r'[\d.]')),
      ],
    );
  }

  InputDecoration _inputDec(String label) => InputDecoration(
        labelText: label,
        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
        contentPadding:
            const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
        isDense: true,
      );

  void _save() {
    if (!_formKey.currentState!.validate()) return;

    final item = NutritionItem(
      name: _name.text.trim(),
      brand: _brand.text.trim().isEmpty ? null : _brand.text.trim(),
      servingSize: _serving.text.trim().isEmpty ? null : _serving.text.trim(),
      calories: _d('calories'),
      totalFatG: _d('totalFatG'),
      saturatedFatG: _d('saturatedFatG'),
      transFatG: _d('transFatG'),
      cholesterolMg: _d('cholesterolMg'),
      sodiumMg: _d('sodiumMg'),
      totalCarbsG: _d('totalCarbsG'),
      dietaryFiberG: _d('dietaryFiberG'),
      totalSugarsG: _d('totalSugarsG'),
      addedSugarsG: _d('addedSugarsG'),
      proteinG: _d('proteinG'),
      vitaminDMcg: _d('vitaminDMcg'),
      calciumMg: _d('calciumMg'),
      ironMg: _d('ironMg'),
      potassiumMg: _d('potassiumMg'),
      barcode: _barcode.text.trim().isEmpty ? null : _barcode.text.trim(),
      notes: _notes.text.trim().isEmpty ? null : _notes.text.trim(),
      isPublic: _isPublic,
    );

    context.read<NutritionProvider>().addItem(item);
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(content: Text('Nutrition item saved!')),
    );
    Navigator.pop(context);
  }
}
