import 'dart:io';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/wardrobe_provider.dart';
import '../models/models.dart';
import 'add_clothing_screen.dart';
import 'edit_clothing_screen.dart';

class ClothingScreen extends StatelessWidget {
  const ClothingScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('My Clothing')),
      body: Consumer<WardrobeProvider>(
        builder: (ctx, wp, _) {
          if (!wp.loaded) {
            return const Center(child: CircularProgressIndicator());
          }
          if (wp.items.isEmpty) {
            return Center(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(Icons.checkroom,
                      size: 80, color: Colors.grey.shade400),
                  const SizedBox(height: 16),
                  Text('No clothing yet',
                      style: TextStyle(
                          fontSize: 18, color: Colors.grey.shade600)),
                  const SizedBox(height: 8),
                  Text('Tap + to add your first item',
                      style: TextStyle(color: Colors.grey.shade500)),
                ],
              ),
            );
          }
          return GridView.builder(
            padding: const EdgeInsets.all(12),
            gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
              crossAxisCount: 2,
              childAspectRatio: 0.75,
              mainAxisSpacing: 12,
              crossAxisSpacing: 12,
            ),
            itemCount: wp.items.length,
            itemBuilder: (ctx, i) {
              final item = wp.items[i];
              return _ClothingCard(item: item);
            },
          );
        },
      ),
      floatingActionButton: FloatingActionButton(
        onPressed: () => Navigator.push(
          context,
          MaterialPageRoute(builder: (_) => const AddClothingScreen()),
        ),
        child: const Icon(Icons.add),
      ),
    );
  }
}

class _ClothingCard extends StatelessWidget {
  final ClothingItem item;
  const _ClothingCard({required this.item});

  @override
  Widget build(BuildContext context) {
    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => _showDetail(context),
        onLongPress: () => _confirmDelete(context),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Expanded(
              child: Image.file(
                File(item.imagePath),
                fit: BoxFit.cover,
                errorBuilder: (_, __, ___) => Container(
                  color: Colors.grey.shade300,
                  child: const Icon(Icons.broken_image, size: 48),
                ),
              ),
            ),
            Padding(
              padding: const EdgeInsets.all(8),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    '${item.categoryName} — ${item.subTypeName}',
                    style: const TextStyle(
                        fontSize: 12, fontWeight: FontWeight.w600),
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                  ),
                  const SizedBox(height: 4),
                  Row(
                    children: [
                      ...item.colorTags.take(4).map((c) => Container(
                            width: 14,
                            height: 14,
                            margin: const EdgeInsets.only(right: 3),
                            decoration: BoxDecoration(
                              color: Color.fromARGB(255, c.r, c.g, c.b),
                              shape: BoxShape.circle,
                              border: Border.all(
                                  color: Colors.black26, width: 0.5),
                            ),
                          )),
                      if (item.colorTags.length > 4)
                        Text('+${item.colorTags.length - 4}',
                            style: const TextStyle(fontSize: 10)),
                    ],
                  ),
                  if (item.tags.isNotEmpty) ...[
                    const SizedBox(height: 4),
                    Text(
                      item.tags.join(', '),
                      style: TextStyle(
                          fontSize: 10, color: Colors.grey.shade600),
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ],
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }

  void _showDetail(BuildContext context) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(20))),
      builder: (sheetCtx) => DraggableScrollableSheet(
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
                  width: 40,
                  height: 4,
                  decoration: BoxDecoration(
                    color: Colors.grey.shade400,
                    borderRadius: BorderRadius.circular(2),
                  ),
                ),
              ),
              const SizedBox(height: 16),
              ClipRRect(
                borderRadius: BorderRadius.circular(16),
                child: Image.file(File(item.imagePath),
                    height: 300, fit: BoxFit.cover),
              ),
              const SizedBox(height: 16),
              Text('${item.categoryName} — ${item.subTypeName}',
                  style: const TextStyle(
                      fontSize: 20, fontWeight: FontWeight.bold)),
              const SizedBox(height: 12),
              const Text('Colors',
                  style: TextStyle(fontWeight: FontWeight.w600)),
              const SizedBox(height: 6),
              Wrap(
                spacing: 8,
                runSpacing: 6,
                children: item.colorTags
                    .map((c) => Chip(
                          avatar: CircleAvatar(
                              backgroundColor:
                                  Color.fromARGB(255, c.r, c.g, c.b)),
                          label: Text('R${c.r} G${c.g} B${c.b}',
                              style: const TextStyle(fontSize: 11)),
                        ))
                    .toList(),
              ),
              const SizedBox(height: 12),
              const Text('Tags',
                  style: TextStyle(fontWeight: FontWeight.w600)),
              const SizedBox(height: 6),
              Wrap(
                spacing: 6,
                children: item.tags
                    .map((t) => Chip(
                        label:
                            Text(t, style: const TextStyle(fontSize: 11))))
                    .toList(),
              ),
              const SizedBox(height: 12),
              const Text('Body Slots',
                  style: TextStyle(fontWeight: FontWeight.w600)),
              const SizedBox(height: 6),
              Wrap(
                spacing: 6,
                children: item.bodySlots
                    .map((s) => Chip(
                        label: Text(_slotLabel(s),
                            style: const TextStyle(fontSize: 11))))
                    .toList(),
              ),
              const SizedBox(height: 20),
              // ─── Edit Button ───
              SizedBox(
                width: double.infinity,
                child: ElevatedButton.icon(
                  icon: const Icon(Icons.edit),
                  label: const Text('Edit Item'),
                  onPressed: () {
                    Navigator.pop(sheetCtx);
                    Navigator.push(
                      context,
                      MaterialPageRoute(
                        builder: (_) => EditClothingScreen(item: item),
                      ),
                    );
                  },
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFFD4A373),
                    foregroundColor: Colors.white,
                    padding: const EdgeInsets.symmetric(vertical: 14),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  void _confirmDelete(BuildContext context) {
    showDialog(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete Item?'),
        content: const Text('This will permanently remove this clothing item.'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: const Text('Cancel')),
          TextButton(
            onPressed: () {
              context.read<WardrobeProvider>().removeClothing(item.id);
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
