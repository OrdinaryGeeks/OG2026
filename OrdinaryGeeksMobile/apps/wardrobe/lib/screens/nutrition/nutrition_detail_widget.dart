import 'package:flutter/material.dart';
import '../../models/nutrition_models.dart';

class NutritionDetailSheet extends StatelessWidget {
  final NutritionItem item;
  const NutritionDetailSheet({super.key, required this.item});

  @override
  Widget build(BuildContext context) {
    return DraggableScrollableSheet(
      expand: false,
      initialChildSize: 0.7,
      maxChildSize: 0.95,
      builder: (ctx, sc) => SafeArea(
        child: ListView(
          controller: sc,
          padding: const EdgeInsets.fromLTRB(20, 12, 20, 32),
          children: [
            Center(
              child: Container(
                width: 40, height: 4,
                decoration: BoxDecoration(
                  color: Colors.grey.shade400,
                  borderRadius: BorderRadius.circular(2),
                ),
              ),
            ),
            const SizedBox(height: 16),
            Text(item.name,
                style: const TextStyle(
                    fontSize: 22, fontWeight: FontWeight.bold)),
            if (item.brand != null && item.brand!.isNotEmpty) ...[
              const SizedBox(height: 4),
              Text(item.brand!,
                  style: TextStyle(fontSize: 15, color: Colors.grey.shade600)),
            ],
            if (item.servingSize != null) ...[
              const SizedBox(height: 4),
              Text('Serving: ${item.servingSize}',
                  style: TextStyle(fontSize: 13, color: Colors.grey.shade500)),
            ],
            const SizedBox(height: 16),

            // Nutrition facts card
            Container(
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                border: Border.all(color: Colors.black, width: 2),
                borderRadius: BorderRadius.circular(8),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('Nutrition Facts',
                      style: TextStyle(
                          fontSize: 20, fontWeight: FontWeight.w900)),
                  const Divider(thickness: 8, color: Colors.black),
                  _factRow('Calories', '${item.calories.round()}', bold: true),
                  const Divider(thickness: 4, color: Colors.black),
                  _factRow('Total Fat', '${item.totalFatG}g', bold: true),
                  _subRow('Saturated Fat', '${item.saturatedFatG}g'),
                  _subRow('Trans Fat', '${item.transFatG}g'),
                  const Divider(),
                  _factRow('Cholesterol', '${item.cholesterolMg}mg', bold: true),
                  const Divider(),
                  _factRow('Sodium', '${item.sodiumMg}mg', bold: true),
                  const Divider(),
                  _factRow('Total Carbohydrate', '${item.totalCarbsG}g',
                      bold: true),
                  _subRow('Dietary Fiber', '${item.dietaryFiberG}g'),
                  _subRow('Total Sugars', '${item.totalSugarsG}g'),
                  _subRow('  Added Sugars', '${item.addedSugarsG}g'),
                  const Divider(),
                  _factRow('Protein', '${item.proteinG}g', bold: true),
                  const Divider(thickness: 4, color: Colors.black),
                  _factRow('Vitamin D', '${item.vitaminDMcg}mcg'),
                  const Divider(),
                  _factRow('Calcium', '${item.calciumMg}mg'),
                  const Divider(),
                  _factRow('Iron', '${item.ironMg}mg'),
                  const Divider(),
                  _factRow('Potassium', '${item.potassiumMg}mg'),
                ],
              ),
            ),

            if (item.barcode != null && item.barcode!.isNotEmpty) ...[
              const SizedBox(height: 12),
              Text('Barcode: ${item.barcode}',
                  style: TextStyle(fontSize: 12, color: Colors.grey.shade500)),
            ],
            if (item.notes != null && item.notes!.isNotEmpty) ...[
              const SizedBox(height: 12),
              Text('Notes: ${item.notes}',
                  style: TextStyle(fontSize: 13, color: Colors.grey.shade600)),
            ],
            const SizedBox(height: 8),
            if (item.ownerUsername.isNotEmpty)
              Text('Added by ${item.ownerUsername}',
                  style: TextStyle(fontSize: 11, color: Colors.grey.shade500)),
          ],
        ),
      ),
    );
  }

  Widget _factRow(String label, String value, {bool bold = false}) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 2),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(label,
              style: TextStyle(
                  fontWeight: bold ? FontWeight.bold : FontWeight.normal,
                  fontSize: 14)),
          Text(value,
              style: TextStyle(
                  fontWeight: bold ? FontWeight.bold : FontWeight.normal,
                  fontSize: 14)),
        ],
      ),
    );
  }

  Widget _subRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(left: 20, top: 1, bottom: 1),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(label, style: const TextStyle(fontSize: 13)),
          Text(value, style: const TextStyle(fontSize: 13)),
        ],
      ),
    );
  }
}
