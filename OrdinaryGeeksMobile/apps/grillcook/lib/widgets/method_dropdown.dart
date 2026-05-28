import 'package:flutter/material.dart';
import '../models/models.dart';

const _methods = CookingMethod.values;

class MethodDropdown extends StatelessWidget {
  const MethodDropdown({super.key, required this.value, required this.onChanged});

  final CookingMethod value;
  final ValueChanged<CookingMethod> onChanged;

  @override
  Widget build(BuildContext context) {
    return DropdownButtonFormField<CookingMethod>(
      initialValue: value,
      isExpanded: true,
      decoration: const InputDecoration(
        labelText: 'Method', border: OutlineInputBorder(), isDense: true,
      ),
      items: _methods.map((m) =>
        DropdownMenuItem(value: m, child: Text(methodLabel(m)))).toList(),
      onChanged: (v) { if (v != null) onChanged(v); },
    );
  }
}
