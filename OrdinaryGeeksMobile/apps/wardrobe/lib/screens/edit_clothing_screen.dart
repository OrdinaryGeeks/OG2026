import 'dart:io';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/models.dart';
import '../providers/wardrobe_provider.dart';
import 'color_sampler_screen.dart';

class EditClothingScreen extends StatefulWidget {
  final ClothingItem item;
  const EditClothingScreen({super.key, required this.item});

  @override
  State<EditClothingScreen> createState() => _EditClothingScreenState();
}

class _EditClothingScreenState extends State<EditClothingScreen> {
  late List<ColorTag> _colorTags;
  late List<String> _tags;
  late String _selectedCategory;
  late String _selectedSubType;
  late List<BodySlot> _selectedSlots;
  final TextEditingController _newTagCtrl = TextEditingController();
  bool _typeChanged = false;

  @override
  void initState() {
    super.initState();
    _colorTags = List.from(widget.item.colorTags);
    _tags = List.from(widget.item.tags);
    _selectedCategory = widget.item.categoryName;
    _selectedSubType = widget.item.subTypeName;
    _selectedSlots = List.from(widget.item.bodySlots);
  }

  @override
  void dispose() {
    _newTagCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Edit Clothing'),
        actions: [
          TextButton(
            onPressed: _save,
            child: const Text('Save', style: TextStyle(color: Colors.white)),
          ),
        ],
      ),
      // SafeArea wraps the entire body so nothing hides behind nav buttons
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 32),
          children: [
            // Photo preview
            ClipRRect(
              borderRadius: BorderRadius.circular(16),
              child: Image.file(
                File(widget.item.imagePath),
                height: 200,
                fit: BoxFit.cover,
                errorBuilder: (_, __, ___) => Container(
                  height: 200,
                  color: Colors.grey.shade300,
                  child: const Icon(Icons.broken_image, size: 48),
                ),
              ),
            ),
            const SizedBox(height: 20),

            // ─── Colors Section ───
            Row(
              children: [
                const Text('Colors',
                    style:
                        TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
                const Spacer(),
                TextButton.icon(
                  icon: const Icon(Icons.add, size: 18),
                  label: const Text('Add Color'),
                  onPressed: () async {
                    final color = await Navigator.push<ColorTag>(
                      context,
                      MaterialPageRoute(
                        builder: (_) => ColorSamplerScreen(
                            imagePath: widget.item.imagePath),
                      ),
                    );
                    if (color != null) {
                      setState(() => _colorTags.add(color));
                    }
                  },
                ),
              ],
            ),
            const SizedBox(height: 6),
            if (_colorTags.isEmpty)
              Text('No colors — tap Add Color to sample from the photo',
                  style: TextStyle(fontSize: 13, color: Colors.grey.shade600))
            else
              Wrap(
                spacing: 8,
                runSpacing: 6,
                children: _colorTags
                    .asMap()
                    .entries
                    .map((e) => Chip(
                          avatar: CircleAvatar(
                            backgroundColor: Color.fromARGB(
                                255, e.value.r, e.value.g, e.value.b),
                          ),
                          label: Text(
                            'R${e.value.r} G${e.value.g} B${e.value.b}',
                            style: const TextStyle(fontSize: 11),
                          ),
                          onDeleted: () {
                            setState(() => _colorTags.removeAt(e.key));
                          },
                        ))
                    .toList(),
              ),

            const Divider(height: 32),

            // ─── Tags Section ───
            const Text('Tags',
                style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
            const SizedBox(height: 8),
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _newTagCtrl,
                    decoration: InputDecoration(
                      hintText: 'New tag name',
                      border: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(12)),
                      contentPadding: const EdgeInsets.symmetric(
                          horizontal: 14, vertical: 10),
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                IconButton(
                  icon: const Icon(Icons.add_circle, size: 36),
                  color: const Color(0xFFD4A373),
                  onPressed: () {
                    final tag = _newTagCtrl.text.trim();
                    if (tag.isNotEmpty && !_tags.contains(tag)) {
                      setState(() => _tags.add(tag));
                      _newTagCtrl.clear();
                    }
                  },
                ),
              ],
            ),
            const SizedBox(height: 8),
            // Show existing global tags as toggleable chips
            Consumer<WardrobeProvider>(
              builder: (ctx, wp, _) {
                final globalTags = wp.tags
                    .where((t) => !_tags.contains(t))
                    .toList();
                if (globalTags.isEmpty) return const SizedBox();
                return Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Available:',
                        style: TextStyle(
                            fontSize: 12, color: Colors.grey.shade600)),
                    const SizedBox(height: 4),
                    Wrap(
                      spacing: 6,
                      runSpacing: 4,
                      children: globalTags
                          .map((t) => ActionChip(
                                label: Text(t,
                                    style: const TextStyle(fontSize: 12)),
                                onPressed: () {
                                  setState(() => _tags.add(t));
                                },
                              ))
                          .toList(),
                    ),
                    const SizedBox(height: 8),
                  ],
                );
              },
            ),
            if (_tags.isNotEmpty)
              Wrap(
                spacing: 6,
                runSpacing: 4,
                children: _tags
                    .map((t) => Chip(
                          label: Text(t),
                          onDeleted: () => setState(() => _tags.remove(t)),
                        ))
                    .toList(),
              ),

            const Divider(height: 32),

            // ─── Clothing Type Section ───
            Row(
              children: [
                const Text('Clothing Type',
                    style:
                        TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
                const Spacer(),
                Text('$_selectedCategory — $_selectedSubType',
                    style: TextStyle(
                        fontSize: 12, color: Colors.grey.shade600)),
              ],
            ),
            const SizedBox(height: 8),
            ElevatedButton.icon(
              icon: const Icon(Icons.swap_horiz),
              label: const Text('Change Type'),
              onPressed: _showTypePicker,
              style: ElevatedButton.styleFrom(
                backgroundColor: Colors.grey.shade200,
                foregroundColor: Colors.black87,
              ),
            ),

            const SizedBox(height: 32),

            // Save button at bottom
            SizedBox(
              width: double.infinity,
              child: ElevatedButton(
                onPressed: _save,
                style: ElevatedButton.styleFrom(
                  backgroundColor: const Color(0xFF2D2926),
                  foregroundColor: Colors.white,
                  padding: const EdgeInsets.symmetric(vertical: 16),
                ),
                child:
                    const Text('Save Changes', style: TextStyle(fontSize: 16)),
              ),
            ),
          ],
        ),
      ),
    );
  }

  void _showTypePicker() {
    final wp = context.read<WardrobeProvider>();
    final cats = wp.allCategories;

    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(20))),
      builder: (_) => DraggableScrollableSheet(
        expand: false,
        initialChildSize: 0.7,
        maxChildSize: 0.95,
        builder: (ctx, sc) {
          return SafeArea(
            child: ListView(
              controller: sc,
              padding: const EdgeInsets.fromLTRB(16, 16, 16, 32),
              children: [
                Center(
                  child: Container(
                    width: 40,
                    height: 4,
                    margin: const EdgeInsets.only(bottom: 16),
                    decoration: BoxDecoration(
                      color: Colors.grey.shade400,
                      borderRadius: BorderRadius.circular(2),
                    ),
                  ),
                ),
                const Text('Select New Type',
                    style:
                        TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
                const SizedBox(height: 12),
                ...cats.map((cat) => Card(
                      child: ExpansionTile(
                        title: Text(cat.name),
                        children: cat.subTypes
                            .map((sub) => ListTile(
                                  title: Text(sub.name),
                                  trailing:
                                      (_selectedCategory == cat.name &&
                                              _selectedSubType == sub.name)
                                          ? const Icon(Icons.check,
                                              color: Color(0xFFD4A373))
                                          : null,
                                  onTap: () {
                                    setState(() {
                                      _selectedCategory = cat.name;
                                      _selectedSubType = sub.name;
                                      _selectedSlots =
                                          List.from(sub.slots);
                                      _typeChanged = true;
                                    });
                                    Navigator.pop(ctx);
                                  },
                                ))
                            .toList(),
                      ),
                    )),
              ],
            ),
          );
        },
      ),
    );
  }

  Future<void> _save() async {
    final updated = ClothingItem(
      id: widget.item.id,
      imagePath: widget.item.imagePath,
      categoryName: _selectedCategory,
      subTypeName: _selectedSubType,
      bodySlots: _selectedSlots,
      colorTags: _colorTags,
      tags: _tags,
      dateAdded: widget.item.dateAdded,
    );
    await context.read<WardrobeProvider>().updateClothing(updated);
    if (mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Clothing updated!')),
      );
      Navigator.pop(context, true); // true = was edited
    }
  }
}
