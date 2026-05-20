import 'dart:io';
import 'dart:typed_data';
import 'dart:ui' as ui;
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:path_provider/path_provider.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';
import '../models/models.dart';
import '../providers/wardrobe_provider.dart';
import 'color_sampler_screen.dart';

class AddClothingScreen extends StatefulWidget {
  const AddClothingScreen({super.key});

  @override
  State<AddClothingScreen> createState() => _AddClothingScreenState();
}

class _AddClothingScreenState extends State<AddClothingScreen> {
  File? _imageFile;
  final List<ColorTag> _colorTags = [];
  String? _selectedCategory;
  String? _selectedSubType;
  List<BodySlot> _selectedSlots = [];
  final List<String> _selectedTags = [];
  final TextEditingController _newTagCtrl = TextEditingController();
  int _step = 0; // 0=photo, 1=confirm, 2=color, 3=type, 4=tags, 5=review
  bool _showedWarning = false;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(_stepTitle()),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () {
            if (_step > 0) {
              setState(() => _step--);
            } else {
              Navigator.pop(context);
            }
          },
        ),
      ),
      body: SafeArea(child: _buildStep()),
    );
  }

  String _stepTitle() {
    switch (_step) {
      case 0: return 'Take Photo';
      case 1: return 'Confirm Photo';
      case 2: return 'Pick Colors';
      case 3: return 'Clothing Type';
      case 4: return 'Add Tags';
      case 5: return 'Review & Save';
      default: return 'Add Clothing';
    }
  }

  Widget _buildStep() {
    switch (_step) {
      case 0: return _buildPhotoStep();
      case 1: return _buildConfirmStep();
      case 2: return _buildColorStep();
      case 3: return _buildTypeStep();
      case 4: return _buildTagStep();
      case 5: return _buildReviewStep();
      default: return const SizedBox();
    }
  }

  // ─── Step 0: Take Photo ───
  Widget _buildPhotoStep() {
    if (!_showedWarning) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (!_showedWarning) {
          _showedWarning = true;
          showDialog(
            context: context,
            barrierDismissible: false,
            builder: (ctx) => AlertDialog(
              title: Row(
                children: [
                  Icon(Icons.warning_amber_rounded,
                      color: Colors.orange.shade700, size: 28),
                  const SizedBox(width: 8),
                  const Text('Privacy Warning'),
                ],
              ),
              content: const Text(
                'Please photograph your clothing items laid out on a flat surface or on a hanger.\n\n'
                'DO NOT photograph clothing while wearing it unless you are fully and appropriately dressed. '
                'Avoid exposing yourself in photos — these images are stored on your device.',
                style: TextStyle(fontSize: 14, height: 1.5),
              ),
              actions: [
                ElevatedButton(
                  onPressed: () => Navigator.pop(ctx),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFFD4A373),
                  ),
                  child: const Text('I Understand'),
                ),
              ],
            ),
          );
        }
      });
    }

    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(Icons.camera_alt, size: 80, color: Colors.grey.shade400),
          const SizedBox(height: 24),
          ElevatedButton.icon(
            icon: const Icon(Icons.camera_alt),
            label: const Text('Take Photo'),
            onPressed: () => _pickImage(ImageSource.camera),
            style: ElevatedButton.styleFrom(
              padding: const EdgeInsets.symmetric(horizontal: 32, vertical: 14),
            ),
          ),
          const SizedBox(height: 12),
          OutlinedButton.icon(
            icon: const Icon(Icons.photo_library),
            label: const Text('Choose from Gallery'),
            onPressed: () => _pickImage(ImageSource.gallery),
            style: OutlinedButton.styleFrom(
              padding: const EdgeInsets.symmetric(horizontal: 32, vertical: 14),
            ),
          ),
        ],
      ),
    );
  }

  Future<void> _pickImage(ImageSource source) async {
    final picker = ImagePicker();
    final xfile = await picker.pickImage(source: source, maxWidth: 1200);
    if (xfile != null) {
      // Copy to app documents directory
      final dir = await getApplicationDocumentsDirectory();
      final fname = 'clothing_${const Uuid().v4()}.jpg';
      final savedFile = await File(xfile.path).copy('${dir.path}/$fname');
      setState(() {
        _imageFile = savedFile;
        _step = 1;
      });
    }
  }

  // ─── Step 1: Confirm Photo ───
  Widget _buildConfirmStep() {
    return Column(
      children: [
        Expanded(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: ClipRRect(
              borderRadius: BorderRadius.circular(16),
              child: Image.file(_imageFile!, fit: BoxFit.contain),
            ),
          ),
        ),
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 24),
          child: Row(
            children: [
              Expanded(
                child: OutlinedButton(
                  onPressed: () => setState(() => _step = 0),
                  child: const Text('Retake'),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: ElevatedButton(
                  onPressed: () => setState(() => _step = 2),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFFD4A373),
                  ),
                  child: const Text('Use This Photo'),
                ),
              ),
            ],
          ),
        ),
      ],
    );
  }

  // ─── Step 2: Color Sampling ───
  Widget _buildColorStep() {
    return Column(
      children: [
        if (_colorTags.isNotEmpty) ...[
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text('Selected Colors:',
                    style: TextStyle(fontWeight: FontWeight.w600)),
                const SizedBox(height: 8),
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
              ],
            ),
          ),
        ],
        Expanded(
          child: Center(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Icon(Icons.colorize, size: 60, color: Colors.grey.shade400),
                const SizedBox(height: 16),
                const Text(
                  'Sample colors from your clothing photo',
                  style: TextStyle(fontSize: 16),
                ),
                const SizedBox(height: 8),
                Text(
                  'Zoom, scroll, and tap a pixel to pick a color',
                  style: TextStyle(fontSize: 13, color: Colors.grey.shade600),
                ),
              ],
            ),
          ),
        ),
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 24),
          child: Column(
            children: [
              SizedBox(
                width: double.infinity,
                child: ElevatedButton.icon(
                  icon: const Icon(Icons.add),
                  label: const Text('Add Color'),
                  onPressed: () async {
                    final color = await Navigator.push<ColorTag>(
                      context,
                      MaterialPageRoute(
                        builder: (_) =>
                            ColorSamplerScreen(imagePath: _imageFile!.path),
                      ),
                    );
                    if (color != null) {
                      setState(() => _colorTags.add(color));
                    }
                  },
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFFD4A373),
                    padding: const EdgeInsets.symmetric(vertical: 14),
                  ),
                ),
              ),
              const SizedBox(height: 8),
              if (_colorTags.isNotEmpty)
                SizedBox(
                  width: double.infinity,
                  child: ElevatedButton(
                    onPressed: () => setState(() => _step = 3),
                    child: const Text('Next: Choose Type'),
                  ),
                ),
            ],
          ),
        ),
      ],
    );
  }

  // ─── Step 3: Type Selection ───
  Widget _buildTypeStep() {
    final wp = context.read<WardrobeProvider>();
    final cats = wp.allCategories;

    return ListView(
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 32),
      children: [
        const Text('Select Clothing Category',
            style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
        const SizedBox(height: 12),
        ...cats.map((cat) => Card(
              child: ExpansionTile(
                title: Text(cat.name),
                leading: Radio<String>(
                  value: cat.name,
                  groupValue: _selectedCategory,
                  onChanged: null,
                ),
                children: cat.subTypes
                    .map((sub) => ListTile(
                          title: Text(sub.name),
                          leading: Radio<String>(
                            value: '${cat.name}|${sub.name}',
                            groupValue: _selectedCategory != null &&
                                    _selectedSubType != null
                                ? '$_selectedCategory|$_selectedSubType'
                                : null,
                            onChanged: (val) {
                              setState(() {
                                _selectedCategory = cat.name;
                                _selectedSubType = sub.name;
                                _selectedSlots = List.from(sub.slots);
                              });
                            },
                          ),
                          onTap: () {
                            setState(() {
                              _selectedCategory = cat.name;
                              _selectedSubType = sub.name;
                              _selectedSlots = List.from(sub.slots);
                            });
                          },
                        ))
                    .toList(),
              ),
            )),
        const SizedBox(height: 16),
        if (_selectedCategory != null && _selectedSubType != null)
          SizedBox(
            width: double.infinity,
            child: ElevatedButton(
              onPressed: () => setState(() => _step = 4),
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFFD4A373),
                padding: const EdgeInsets.symmetric(vertical: 14),
              ),
              child: const Text('Next: Add Tags'),
            ),
          ),
      ],
    );
  }

  // ─── Step 4: Tags ───
  Widget _buildTagStep() {
    final wp = context.read<WardrobeProvider>();

    return ListView(
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 32),
      children: [
        const Text('Add Tags',
            style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
        const SizedBox(height: 8),
        const Text(
          'Tags help you organize clothes into catalogues (e.g. "club", "school", "business")',
          style: TextStyle(color: Colors.grey, fontSize: 13),
        ),
        const SizedBox(height: 16),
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
                if (tag.isNotEmpty && !_selectedTags.contains(tag)) {
                  setState(() => _selectedTags.add(tag));
                  _newTagCtrl.clear();
                }
              },
            ),
          ],
        ),
        const SizedBox(height: 12),
        if (wp.tags.isNotEmpty) ...[
          const Text('Existing Tags:',
              style: TextStyle(fontWeight: FontWeight.w600, fontSize: 13)),
          const SizedBox(height: 6),
          Wrap(
            spacing: 8,
            runSpacing: 4,
            children: wp.tags
                .map((t) => FilterChip(
                      label: Text(t),
                      selected: _selectedTags.contains(t),
                      onSelected: (sel) {
                        setState(() {
                          if (sel) {
                            _selectedTags.add(t);
                          } else {
                            _selectedTags.remove(t);
                          }
                        });
                      },
                    ))
                .toList(),
          ),
          const SizedBox(height: 12),
        ],
        if (_selectedTags.isNotEmpty) ...[
          const Text('Selected:',
              style: TextStyle(fontWeight: FontWeight.w600, fontSize: 13)),
          const SizedBox(height: 6),
          Wrap(
            spacing: 6,
            children: _selectedTags
                .map((t) => Chip(
                      label: Text(t),
                      onDeleted: () =>
                          setState(() => _selectedTags.remove(t)),
                    ))
                .toList(),
          ),
        ],
        const SizedBox(height: 24),
        SizedBox(
          width: double.infinity,
          child: ElevatedButton(
            onPressed: () => setState(() => _step = 5),
            style: ElevatedButton.styleFrom(
              backgroundColor: const Color(0xFFD4A373),
              padding: const EdgeInsets.symmetric(vertical: 14),
            ),
            child: const Text('Next: Review'),
          ),
        ),
      ],
    );
  }

  // ─── Step 5: Review ───
  Widget _buildReviewStep() {
    return ListView(
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 32),
      children: [
        ClipRRect(
          borderRadius: BorderRadius.circular(16),
          child: Image.file(_imageFile!, height: 250, fit: BoxFit.cover),
        ),
        const SizedBox(height: 16),
        _reviewRow('Type', '$_selectedCategory — $_selectedSubType'),
        _reviewRow('Colors', '${_colorTags.length} color(s)'),
        Row(
          children: _colorTags
              .map((c) => Container(
                    width: 24,
                    height: 24,
                    margin: const EdgeInsets.only(right: 4, bottom: 8),
                    decoration: BoxDecoration(
                      color: Color.fromARGB(255, c.r, c.g, c.b),
                      shape: BoxShape.circle,
                      border: Border.all(color: Colors.black26),
                    ),
                  ))
              .toList(),
        ),
        _reviewRow('Tags', _selectedTags.join(', ')),
        const SizedBox(height: 24),
        SizedBox(
          width: double.infinity,
          child: ElevatedButton(
            onPressed: _save,
            style: ElevatedButton.styleFrom(
              backgroundColor: const Color(0xFF2D2926),
              foregroundColor: Colors.white,
              padding: const EdgeInsets.symmetric(vertical: 16),
            ),
            child: const Text('Save to Wardrobe', style: TextStyle(fontSize: 16)),
          ),
        ),
      ],
    );
  }

  Widget _reviewRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 80,
            child: Text(label,
                style: const TextStyle(fontWeight: FontWeight.bold)),
          ),
          Expanded(child: Text(value)),
        ],
      ),
    );
  }

  Future<void> _save() async {
    final item = ClothingItem(
      id: const Uuid().v4(),
      imagePath: _imageFile!.path,
      categoryName: _selectedCategory!,
      subTypeName: _selectedSubType!,
      bodySlots: _selectedSlots,
      colorTags: _colorTags,
      tags: _selectedTags,
      dateAdded: DateTime.now(),
    );
    await context.read<WardrobeProvider>().addClothing(item);
    if (mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Clothing added!')),
      );
      Navigator.pop(context);
    }
  }
}
