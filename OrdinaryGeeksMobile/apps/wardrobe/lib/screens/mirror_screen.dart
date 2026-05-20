import 'dart:io';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:uuid/uuid.dart';
import '../models/models.dart';
import '../providers/wardrobe_provider.dart';

class MirrorScreen extends StatefulWidget {
  final SavedOutfit? loadedOutfit;
  const MirrorScreen({super.key, this.loadedOutfit});

  @override
  State<MirrorScreen> createState() => MirrorScreenState();
}

class MirrorScreenState extends State<MirrorScreen> {
  // Selected clothing by zone
  ClothingItem? _undershirt;
  ClothingItem? _overshirt;
  ClothingItem? _coat;
  ClothingItem? _bottom; // pants/shorts/skirt
  ClothingItem? _dress;
  ClothingItem? _shoes;
  ClothingItem? _socks;
  ClothingItem? _headwear;
  ClothingItem? _neckwear;
  ClothingItem? _wristLeft;
  ClothingItem? _wristRight;
  ClothingItem? _earrings;

  bool _showSocks = true;
  bool _useImages = true; // true=images mode, false=color swatch mode

  // Color selection indices for swatch mode (per item id)
  final Map<String, int> _colorSelections = {};

  bool _outfitLoaded = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_outfitLoaded && widget.loadedOutfit != null) {
      _outfitLoaded = true;
      _loadOutfit(widget.loadedOutfit!);
    }
  }

  void _loadOutfit(SavedOutfit outfit) {
    final wp = context.read<WardrobeProvider>();
    _showSocks = outfit.showSocks;
    for (final slot in outfit.slots) {
      final item = wp.getItemById(slot.clothingId);
      if (item == null) continue;
      _colorSelections[item.id] = slot.selectedColorIndex;
      _useImages = slot.useImage;
      _assignItemToSlot(item);
    }
  }

  void _assignItemToSlot(ClothingItem item) {
    final zone = item.mirrorZone;
    switch (zone) {
      case 'top':
        if (item.isUndershirt) {
          _undershirt = item;
        } else {
          _overshirt = item;
        }
      case 'outerwear':
        _coat = item;
      case 'bottom':
        _bottom = item;
      case 'fullbody':
        _dress = item;
      case 'shoes':
        _shoes = item;
      case 'socks':
        _socks = item;
      case 'head':
        _headwear = item;
      case 'neck':
        _neckwear = item;
      case 'wrist':
        if (_wristLeft == null) {
          _wristLeft = item;
        } else {
          _wristRight = item;
        }
      case 'ears':
        _earrings = item;
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Mirror'),
        actions: [
          IconButton(
            icon: Icon(_useImages ? Icons.image : Icons.palette),
            tooltip: _useImages ? 'Switch to Color Swatches' : 'Switch to Images',
            onPressed: () => setState(() => _useImages = !_useImages),
          ),
          IconButton(
            icon: const Icon(Icons.save),
            tooltip: 'Save Outfit',
            onPressed: _saveOutfit,
          ),
        ],
      ),
      body: Consumer<WardrobeProvider>(
        builder: (ctx, wp, _) {
          return Column(
            children: [
              // Outfit Display Area
              Expanded(
                flex: 3,
                child: Container(
                  margin: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(20),
                    border: Border.all(color: Colors.grey.shade300),
                    boxShadow: [
                      BoxShadow(
                        color: Colors.black.withOpacity(0.05),
                        blurRadius: 12,
                        offset: const Offset(0, 4),
                      ),
                    ],
                  ),
                  child: LayoutBuilder(
                    builder: (ctx, constraints) {
                      return _buildMirrorDisplay(constraints);
                    },
                  ),
                ),
              ),

              // Socks toggle
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 16),
                child: Row(
                  children: [
                    const Text('Show Socks',
                        style: TextStyle(fontSize: 13)),
                    Switch(
                      value: _showSocks,
                      onChanged: (v) => setState(() => _showSocks = v),
                      activeColor: const Color(0xFFD4A373),
                    ),
                  ],
                ),
              ),

              // Clothing Selectors
              Expanded(
                flex: 2,
                child: _buildSelectors(wp),
              ),
            ],
          );
        },
      ),
    );
  }

  Widget _buildMirrorDisplay(BoxConstraints constraints) {
    final w = constraints.maxWidth;
    final h = constraints.maxHeight;

    final hasFullBody = _dress != null;
    final hasTop = _undershirt != null || _overshirt != null || _coat != null;
    final hasBottom = _bottom != null;
    final hasAnything = hasFullBody || hasTop || hasBottom ||
        _shoes != null || _socks != null || _headwear != null ||
        _neckwear != null || _wristLeft != null || _wristRight != null ||
        _earrings != null;

    if (!hasAnything) {
      return Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(Icons.person_outline, size: 80, color: Colors.grey.shade300),
            const SizedBox(height: 12),
            Text('Select clothing below to build your outfit',
                style: TextStyle(color: Colors.grey.shade500, fontSize: 14)),
          ],
        ),
      );
    }

    if (_useImages) {
      return _buildImageMirror(w, h, hasFullBody, hasTop, hasBottom);
    } else {
      return _buildSwatchMirror(w, h, hasFullBody, hasTop, hasBottom);
    }
  }

  // ─── Image Mode Mirror ───
  Widget _buildImageMirror(
      double w, double h, bool hasFullBody, bool hasTop, bool hasBottom) {
    // Use Expanded with flex weights so all clothing zones get
    // proportional space — no zone is dramatically bigger than another.
    // Accessories (head/neck/wrist) get flex 1, main garments get flex 2-3.
    return Padding(
      padding: const EdgeInsets.all(8),
      child: Column(
        children: [
          // Head / Ears row
          if (_headwear != null || _earrings != null)
            Expanded(
              flex: 1,
              child: Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  if (_earrings != null)
                    Expanded(child: _imgSlotFill(_earrings!)),
                  Expanded(
                    flex: 2,
                    child: _headwear != null
                        ? _imgSlotFill(_headwear!)
                        : Icon(Icons.face, color: Colors.grey.shade300),
                  ),
                  if (_earrings != null)
                    Expanded(child: _imgSlotFill(_earrings!)),
                ],
              ),
            ),

          // Neck
          if (_neckwear != null)
            Expanded(
              flex: 1,
              child: Center(
                child: SizedBox(
                  width: w * 0.4,
                  child: _imgSlotFill(_neckwear!),
                ),
              ),
            ),

          // Top section - side by side for stacking
          if (hasFullBody) ...[
            Expanded(
              flex: 4,
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  if (_undershirt != null)
                    Expanded(child: _imgSlotFill(_undershirt!)),
                  Expanded(
                    flex: 2,
                    child: _imgSlotFill(_dress!),
                  ),
                  if (_coat != null)
                    Expanded(child: _imgSlotFill(_coat!)),
                ],
              ),
            ),
          ] else ...[
            // Top row
            if (hasTop)
              Expanded(
                flex: 3,
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    if (_undershirt != null)
                      Expanded(child: _imgSlotFill(_undershirt!)),
                    if (_overshirt != null)
                      Expanded(child: _imgSlotFill(_overshirt!)),
                    if (_coat != null)
                      Expanded(child: _imgSlotFill(_coat!)),
                  ],
                ),
              ),

            // Bottom row
            if (hasBottom)
              Expanded(
                flex: _isShorts(_bottom!) ? 2 : 3,
                child: Center(
                  child: SizedBox(
                    width: w * 0.55,
                    child: _imgSlotFill(_bottom!),
                  ),
                ),
              ),
          ],

          // Socks
          if (_showSocks && _socks != null && (_isShorts(_bottom) || _bottom == null))
            Expanded(
              flex: 1,
              child: Center(
                child: SizedBox(
                  width: w * 0.35,
                  child: _imgSlotFill(_socks!),
                ),
              ),
            ),

          // Shoes
          if (_shoes != null)
            Expanded(
              flex: 1,
              child: Center(
                child: SizedBox(
                  width: w * 0.4,
                  child: _imgSlotFill(_shoes!),
                ),
              ),
            ),

          // Wrists
          if (_wristLeft != null || _wristRight != null)
            Expanded(
              flex: 1,
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                children: [
                  if (_wristLeft != null)
                    Expanded(child: _imgSlotFill(_wristLeft!)),
                  if (_wristRight != null)
                    Expanded(child: _imgSlotFill(_wristRight!)),
                ],
              ),
            ),
        ],
      ),
    );
  }

  /// Fills its parent constraints — use inside Expanded or SizedBox
  Widget _imgSlotFill(ClothingItem item) {
    return Container(
      margin: const EdgeInsets.all(2),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(8),
        child: Image.file(
          File(item.imagePath),
          fit: BoxFit.contain,
          errorBuilder: (_, __, ___) => Container(
            color: Colors.grey.shade200,
            child: const Icon(Icons.broken_image, size: 24),
          ),
        ),
      ),
    );
  }

  // ─── Color Swatch Mode Mirror ───
  Widget _buildSwatchMirror(
      double w, double h, bool hasFullBody, bool hasTop, bool hasBottom) {
    return Padding(
      padding: const EdgeInsets.all(8),
      child: Column(
        children: [
          // Head
          if (_headwear != null)
            _swatchBand(_headwear!, h * 0.08, 'Head'),
          // Neck
          if (_neckwear != null)
            _swatchBand(_neckwear!, h * 0.06, 'Neck'),

          if (hasFullBody) ...[
            Expanded(
              child: Row(
                children: [
                  if (_undershirt != null)
                    Expanded(child: _swatchBand(_undershirt!, double.infinity, 'Under')),
                  Expanded(flex: 2, child: _swatchBand(_dress!, double.infinity, 'Dress')),
                  if (_coat != null)
                    Expanded(child: _swatchBand(_coat!, double.infinity, 'Coat')),
                ],
              ),
            ),
          ] else ...[
            if (hasTop)
              SizedBox(
                height: h * 0.25,
                child: Row(
                  children: [
                    if (_undershirt != null)
                      Expanded(child: _swatchBand(_undershirt!, h * 0.25, 'Under')),
                    if (_overshirt != null)
                      Expanded(child: _swatchBand(_overshirt!, h * 0.25, 'Shirt')),
                    if (_coat != null)
                      Expanded(child: _swatchBand(_coat!, h * 0.25, 'Coat')),
                  ],
                ),
              ),
            if (hasBottom)
              SizedBox(
                height: _isShorts(_bottom!) ? h * 0.15 : h * 0.25,
                child: _swatchBand(_bottom!, double.infinity, _bottom!.categoryName),
              ),
          ],

          // Socks
          if (_showSocks && _socks != null)
            _swatchBand(_socks!, h * 0.06, 'Socks'),
          // Shoes
          if (_shoes != null)
            _swatchBand(_shoes!, h * 0.08, 'Shoes'),

          // Wrists / Ears
          if (_wristLeft != null || _wristRight != null || _earrings != null)
            SizedBox(
              height: h * 0.06,
              child: Row(
                children: [
                  if (_earrings != null)
                    Expanded(child: _swatchBand(_earrings!, h * 0.06, 'Ears')),
                  if (_wristLeft != null)
                    Expanded(child: _swatchBand(_wristLeft!, h * 0.06, 'L Wrist')),
                  if (_wristRight != null)
                    Expanded(child: _swatchBand(_wristRight!, h * 0.06, 'R Wrist')),
                ],
              ),
            ),
        ],
      ),
    );
  }

  Widget _swatchBand(ClothingItem item, double height, String label) {
    final colorIdx = _colorSelections[item.id] ?? 0;
    final ct = item.colorTags.isNotEmpty
        ? item.colorTags[colorIdx.clamp(0, item.colorTags.length - 1)]
        : null;
    final color = ct != null
        ? Color.fromARGB(255, ct.r, ct.g, ct.b)
        : Colors.grey.shade300;

    return GestureDetector(
      onTap: () {
        // Cycle through colors
        if (item.colorTags.length > 1) {
          setState(() {
            final current = _colorSelections[item.id] ?? 0;
            _colorSelections[item.id] =
                (current + 1) % item.colorTags.length;
          });
        }
      },
      child: Container(
        height: height,
        margin: const EdgeInsets.all(2),
        decoration: BoxDecoration(
          color: color,
          borderRadius: BorderRadius.circular(8),
          border: Border.all(color: Colors.black12),
        ),
        child: Center(
          child: Text(
            label,
            style: TextStyle(
              fontSize: 10,
              color: color.computeLuminance() > 0.5
                  ? Colors.black54
                  : Colors.white70,
            ),
          ),
        ),
      ),
    );
  }

  bool _isShorts(ClothingItem? item) {
    if (item == null) return false;
    return item.categoryName.toLowerCase() == 'shorts';
  }

  // ─── Clothing Selectors ───
  Widget _buildSelectors(WardrobeProvider wp) {
    return ListView(
      padding: const EdgeInsets.symmetric(horizontal: 12),
      children: [
        _selectorRow('Undershirt', _undershirt, wp.items, 'top',
            (i) => setState(() => _undershirt = i),
            filter: (i) => i.isUndershirt),
        _selectorRow('Overshirt', _overshirt, wp.items, 'top',
            (i) => setState(() => _overshirt = i),
            filter: (i) => !i.isUndershirt),
        _selectorRow('Coat', _coat, wp.items, 'outerwear',
            (i) => setState(() => _coat = i)),
        _selectorRow('Dress', _dress, wp.items, 'fullbody',
            (i) => setState(() => _dress = i)),
        _selectorRow('Pants/Shorts', _bottom, wp.items, 'bottom',
            (i) => setState(() => _bottom = i)),
        _selectorRow('Socks', _socks, wp.items, 'socks',
            (i) => setState(() => _socks = i)),
        _selectorRow('Shoes', _shoes, wp.items, 'shoes',
            (i) => setState(() => _shoes = i)),
        _selectorRow('Headwear', _headwear, wp.items, 'head',
            (i) => setState(() => _headwear = i)),
        _selectorRow('Neckwear', _neckwear, wp.items, 'neck',
            (i) => setState(() => _neckwear = i)),
        _selectorRow('Wrist (L)', _wristLeft, wp.items, 'wrist',
            (i) => setState(() => _wristLeft = i)),
        _selectorRow('Wrist (R)', _wristRight, wp.items, 'wrist',
            (i) => setState(() => _wristRight = i)),
        _selectorRow('Earrings', _earrings, wp.items, 'ears',
            (i) => setState(() => _earrings = i)),
      ],
    );
  }

  Widget _selectorRow(
    String label,
    ClothingItem? current,
    List<ClothingItem> allItems,
    String zone,
    ValueChanged<ClothingItem?> onChanged, {
    bool Function(ClothingItem)? filter,
  }) {
    var candidates = allItems.where((i) => i.mirrorZone == zone).toList();
    if (filter != null) {
      candidates = candidates.where(filter).toList();
    }

    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 3),
      child: Row(
        children: [
          SizedBox(
            width: 85,
            child: Text(label,
                style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600)),
          ),
          Expanded(
            child: SizedBox(
              height: 40,
              child: candidates.isEmpty
                  ? Text('No items',
                      style: TextStyle(
                          fontSize: 11, color: Colors.grey.shade500))
                  : ListView.builder(
                      scrollDirection: Axis.horizontal,
                      itemCount: candidates.length + 1,
                      itemBuilder: (ctx, i) {
                        if (i == 0) {
                          // "None" option
                          return GestureDetector(
                            onTap: () => onChanged(null),
                            child: Container(
                              width: 40,
                              height: 40,
                              margin: const EdgeInsets.only(right: 6),
                              decoration: BoxDecoration(
                                color: current == null
                                    ? const Color(0xFFD4A373)
                                    : Colors.grey.shade200,
                                borderRadius: BorderRadius.circular(8),
                                border: Border.all(
                                    color: current == null
                                        ? const Color(0xFFD4A373)
                                        : Colors.grey.shade300),
                              ),
                              child: Icon(Icons.close,
                                  size: 16,
                                  color: current == null
                                      ? Colors.white
                                      : Colors.grey),
                            ),
                          );
                        }
                        final item = candidates[i - 1];
                        final selected = current?.id == item.id;
                        return GestureDetector(
                          onTap: () => onChanged(item),
                          child: Container(
                            width: 40,
                            height: 40,
                            margin: const EdgeInsets.only(right: 6),
                            decoration: BoxDecoration(
                              borderRadius: BorderRadius.circular(8),
                              border: Border.all(
                                color: selected
                                    ? const Color(0xFFD4A373)
                                    : Colors.grey.shade300,
                                width: selected ? 2.5 : 1,
                              ),
                            ),
                            child: ClipRRect(
                              borderRadius: BorderRadius.circular(6),
                              child: Image.file(
                                File(item.imagePath),
                                fit: BoxFit.cover,
                                errorBuilder: (_, __, ___) => Container(
                                  color: Colors.grey.shade200,
                                ),
                              ),
                            ),
                          ),
                        );
                      },
                    ),
            ),
          ),
        ],
      ),
    );
  }

  // ─── Save Outfit ───
  void _saveOutfit() {
    final items = <ClothingItem?>[
      _undershirt, _overshirt, _coat, _bottom, _dress,
      _shoes, _socks, _headwear, _neckwear, _wristLeft, _wristRight, _earrings,
    ].where((i) => i != null).cast<ClothingItem>().toList();

    if (items.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Add some clothing first!')),
      );
      return;
    }

    final nameCtrl = TextEditingController();
    DateTime selectedDate = DateTime.now();

    showDialog(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Save Outfit'),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextField(
                controller: nameCtrl,
                decoration: InputDecoration(
                  labelText: 'Outfit Name',
                  border: OutlineInputBorder(
                      borderRadius: BorderRadius.circular(12)),
                ),
              ),
              const SizedBox(height: 12),
              ListTile(
                title: const Text('Date'),
                subtitle: Text(
                  '${selectedDate.year}-${selectedDate.month.toString().padLeft(2, '0')}-${selectedDate.day.toString().padLeft(2, '0')}',
                ),
                trailing: const Icon(Icons.calendar_today),
                onTap: () async {
                  final d = await showDatePicker(
                    context: ctx,
                    initialDate: selectedDate,
                    firstDate: DateTime(2020),
                    lastDate: DateTime(2030),
                  );
                  if (d != null) {
                    setDialogState(() => selectedDate = d);
                  }
                },
              ),
            ],
          ),
          actions: [
            TextButton(
                onPressed: () => Navigator.pop(ctx),
                child: const Text('Cancel')),
            ElevatedButton(
              onPressed: () {
                final name = nameCtrl.text.trim();
                if (name.isEmpty) return;

                final slots = items
                    .map((i) => MirrorSlotConfig(
                          clothingId: i.id,
                          selectedColorIndex: _colorSelections[i.id] ?? 0,
                          useImage: _useImages,
                        ))
                    .toList();

                final outfit = SavedOutfit(
                  id: const Uuid().v4(),
                  name: name,
                  date: selectedDate,
                  slots: slots,
                  showSocks: _showSocks,
                );

                context.read<WardrobeProvider>().addOutfit(outfit);
                Navigator.pop(ctx);
                ScaffoldMessenger.of(context).showSnackBar(
                  SnackBar(content: Text('Outfit "$name" saved!')),
                );
              },
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFFD4A373),
              ),
              child: const Text('Save'),
            ),
          ],
        ),
      ),
    );
  }
}
