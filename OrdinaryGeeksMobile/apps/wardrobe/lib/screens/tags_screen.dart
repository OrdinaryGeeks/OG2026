import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/wardrobe_provider.dart';
import '../models/models.dart';

class TagsScreen extends StatefulWidget {
  const TagsScreen({super.key});

  @override
  State<TagsScreen> createState() => _TagsScreenState();
}

class _TagsScreenState extends State<TagsScreen>
    with SingleTickerProviderStateMixin {
  late TabController _tabCtrl;
  final TextEditingController _newTagCtrl = TextEditingController();
  final TextEditingController _catNameCtrl = TextEditingController();
  final TextEditingController _subNameCtrl = TextEditingController();
  final Set<BodySlot> _selectedSlots = {};

  @override
  void initState() {
    super.initState();
    _tabCtrl = TabController(length: 2, vsync: this);
  }

  @override
  void dispose() {
    _tabCtrl.dispose();
    _newTagCtrl.dispose();
    _catNameCtrl.dispose();
    _subNameCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Tags & Types'),
        bottom: TabBar(
          controller: _tabCtrl,
          indicatorColor: const Color(0xFFD4A373),
          labelColor: Colors.white,
          unselectedLabelColor: Colors.grey.shade400,
          tabs: const [
            Tab(text: 'Tags'),
            Tab(text: 'Custom Types'),
          ],
        ),
      ),
      body: TabBarView(
        controller: _tabCtrl,
        children: [
          _buildTagsTab(),
          _buildCustomTypesTab(),
        ],
      ),
    );
  }

  Widget _buildTagsTab() {
    return Consumer<WardrobeProvider>(
      builder: (ctx, wp, _) {
        return ListView(
          padding: const EdgeInsets.all(16),
          children: [
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _newTagCtrl,
                    decoration: InputDecoration(
                      hintText: 'New tag (e.g. "club", "school")',
                      border: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(12)),
                      contentPadding: const EdgeInsets.symmetric(
                          horizontal: 14, vertical: 10),
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                ElevatedButton(
                  onPressed: () {
                    final tag = _newTagCtrl.text.trim();
                    if (tag.isNotEmpty) {
                      wp.addTag(tag);
                      _newTagCtrl.clear();
                    }
                  },
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFFD4A373),
                    padding: const EdgeInsets.symmetric(
                        horizontal: 20, vertical: 14),
                  ),
                  child: const Text('Add'),
                ),
              ],
            ),
            const SizedBox(height: 20),
            if (wp.tags.isEmpty)
              Center(
                child: Column(
                  children: [
                    const SizedBox(height: 40),
                    Icon(Icons.label_off,
                        size: 48, color: Colors.grey.shade400),
                    const SizedBox(height: 8),
                    Text('No tags yet',
                        style: TextStyle(color: Colors.grey.shade600)),
                  ],
                ),
              )
            else
              ...wp.tags.map((tag) {
                final count =
                    wp.items.where((i) => i.tags.contains(tag)).length;
                return Card(
                  child: ListTile(
                    leading: const Icon(Icons.label),
                    title: Text(tag),
                    subtitle: Text('$count item(s)'),
                    trailing: IconButton(
                      icon: const Icon(Icons.delete_outline,
                          color: Colors.red),
                      onPressed: () => _confirmDeleteTag(tag),
                    ),
                  ),
                );
              }),
          ],
        );
      },
    );
  }

  Widget _buildCustomTypesTab() {
    return Consumer<WardrobeProvider>(
      builder: (ctx, wp, _) {
        return ListView(
          padding: const EdgeInsets.all(16),
          children: [
            const Text('Add Custom Clothing Type',
                style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
            const SizedBox(height: 12),
            TextField(
              controller: _catNameCtrl,
              decoration: InputDecoration(
                labelText: 'Category Name',
                hintText: 'e.g. "Jumpsuit"',
                border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12)),
              ),
            ),
            const SizedBox(height: 10),
            TextField(
              controller: _subNameCtrl,
              decoration: InputDecoration(
                labelText: 'Sub-type Name',
                hintText: 'e.g. "Casual"',
                border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12)),
              ),
            ),
            const SizedBox(height: 12),
            const Text('Body Slots',
                style: TextStyle(fontWeight: FontWeight.w600)),
            const SizedBox(height: 6),
            Wrap(
              spacing: 6,
              runSpacing: 4,
              children: BodySlot.values.map((s) {
                return FilterChip(
                  label: Text(_slotLabel(s), style: const TextStyle(fontSize: 11)),
                  selected: _selectedSlots.contains(s),
                  onSelected: (sel) {
                    setState(() {
                      if (sel) {
                        _selectedSlots.add(s);
                      } else {
                        _selectedSlots.remove(s);
                      }
                    });
                  },
                );
              }).toList(),
            ),
            const SizedBox(height: 12),
            ElevatedButton(
              onPressed: () {
                final cat = _catNameCtrl.text.trim();
                final sub = _subNameCtrl.text.trim();
                if (cat.isNotEmpty &&
                    sub.isNotEmpty &&
                    _selectedSlots.isNotEmpty) {
                  wp.addCustomType(CustomClothingType(
                    categoryName: cat,
                    subTypeName: sub,
                    slots: _selectedSlots.toList(),
                  ));
                  _catNameCtrl.clear();
                  _subNameCtrl.clear();
                  _selectedSlots.clear();
                  setState(() {});
                  ScaffoldMessenger.of(context).showSnackBar(
                    const SnackBar(content: Text('Custom type added!')),
                  );
                }
              },
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFFD4A373),
                padding: const EdgeInsets.symmetric(vertical: 14),
              ),
              child: const Text('Add Custom Type'),
            ),
            const Divider(height: 32),
            const Text('Custom Types',
                style: TextStyle(fontWeight: FontWeight.w600, fontSize: 14)),
            const SizedBox(height: 8),
            if (wp.customTypes.isEmpty)
              Text('No custom types yet',
                  style: TextStyle(color: Colors.grey.shade600))
            else
              ...wp.customTypes.map((ct) => Card(
                    child: ListTile(
                      leading: const Icon(Icons.category),
                      title: Text('${ct.categoryName} — ${ct.subTypeName}'),
                      subtitle: Text(ct.slots
                          .map((s) => _slotLabel(s))
                          .join(', ')),
                    ),
                  )),
          ],
        );
      },
    );
  }

  void _confirmDeleteTag(String tag) {
    showDialog(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete Tag?'),
        content: Text(
            'Remove "$tag"? Items with this tag won\'t be affected.'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: const Text('Cancel')),
          TextButton(
            onPressed: () {
              context.read<WardrobeProvider>().removeTag(tag);
              Navigator.pop(ctx);
            },
            child:
                const Text('Delete', style: TextStyle(color: Colors.red)),
          ),
        ],
      ),
    );
  }

  String _slotLabel(BodySlot s) {
    switch (s) {
      case BodySlot.leftUpperArm: return 'L Upper Arm';
      case BodySlot.rightUpperArm: return 'R Upper Arm';
      case BodySlot.leftLowerArm: return 'L Lower Arm';
      case BodySlot.rightLowerArm: return 'R Lower Arm';
      case BodySlot.leftUpperLeg: return 'L Upper Leg';
      case BodySlot.rightUpperLeg: return 'R Upper Leg';
      case BodySlot.leftLowerLeg: return 'L Lower Leg';
      case BodySlot.rightLowerLeg: return 'R Lower Leg';
      case BodySlot.leftFoot: return 'L Foot';
      case BodySlot.rightFoot: return 'R Foot';
      case BodySlot.leftWrist: return 'L Wrist';
      case BodySlot.rightWrist: return 'R Wrist';
      default:
        final n = s.name;
        return n[0].toUpperCase() + n.substring(1);
    }
  }
}
