import 'dart:io';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/models.dart';
import '../providers/wardrobe_provider.dart';

class CataloguesScreen extends StatefulWidget {
  const CataloguesScreen({super.key});

  @override
  State<CataloguesScreen> createState() => _CataloguesScreenState();
}

class _CataloguesScreenState extends State<CataloguesScreen> {
  String? _selectedCatalogue; // tag-based catalogue name
  final Set<String> _filterTags = {};
  final Set<String> _filterSubTypes = {};
  bool _showColorFilter = false;

  // Color range filter
  int _filterR = 128, _filterG = 128, _filterB = 128;
  int _rangeR = 255, _rangeG = 255, _rangeB = 255;
  bool _colorFilterActive = false;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Catalogues'),
        actions: [
          IconButton(
            icon: Icon(_showColorFilter
                ? Icons.filter_alt
                : Icons.filter_alt_outlined),
            onPressed: () =>
                setState(() => _showColorFilter = !_showColorFilter),
            tooltip: 'Color Filter',
          ),
        ],
      ),
      body: Consumer<WardrobeProvider>(
        builder: (ctx, wp, _) {
          if (!wp.loaded) {
            return const Center(child: CircularProgressIndicator());
          }

          // Build catalogue list from tags
          final allTags = <String>{};
          for (final item in wp.items) {
            allTags.addAll(item.tags);
          }

          // Also add clothing categories as catalogues
          final allCats = <String>{};
          for (final item in wp.items) {
            allCats.add(item.categoryName);
          }

          // Get filtered items
          List<ClothingItem> filteredItems = wp.items;

          if (_selectedCatalogue != null) {
            // Check if it's a tag or a category
            if (allTags.contains(_selectedCatalogue)) {
              filteredItems = filteredItems
                  .where((i) => i.tags.contains(_selectedCatalogue))
                  .toList();
            } else {
              filteredItems = filteredItems
                  .where((i) => i.categoryName == _selectedCatalogue)
                  .toList();
            }
          }

          // Apply tag sub-filters
          if (_filterTags.isNotEmpty) {
            filteredItems = filteredItems
                .where((i) => _filterTags.every((t) => i.tags.contains(t)))
                .toList();
          }

          // Apply sub-type filter
          if (_filterSubTypes.isNotEmpty) {
            filteredItems = filteredItems
                .where((i) => _filterSubTypes.contains(i.subTypeName))
                .toList();
          }

          // Apply color range filter
          if (_colorFilterActive) {
            filteredItems = filteredItems.where((item) {
              return item.colorTags.any((c) =>
                  c.matchesRange(_filterR, _filterG, _filterB,
                      _rangeR, _rangeG, _rangeB));
            }).toList();
          }

          return Column(
            children: [
              // Catalogue selector (horizontal scroll)
              SizedBox(
                height: 50,
                child: ListView(
                  scrollDirection: Axis.horizontal,
                  padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                  children: [
                    _catalogueChip('All', null),
                    ...allTags.map((t) => _catalogueChip(t, t)),
                    ...allCats.map((c) => _catalogueChip(c, c)),
                  ],
                ),
              ),

              // Tag filter checkboxes
              if (allTags.isNotEmpty)
                ExpansionTile(
                  title: const Text('Filter by Tags',
                      style: TextStyle(fontSize: 14)),
                  initiallyExpanded: false,
                  children: [
                    Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 16),
                      child: Wrap(
                        spacing: 8,
                        children: allTags
                            .map((t) => FilterChip(
                                  label: Text(t, style: const TextStyle(fontSize: 12)),
                                  selected: _filterTags.contains(t),
                                  onSelected: (sel) {
                                    setState(() {
                                      if (sel) {
                                        _filterTags.add(t);
                                      } else {
                                        _filterTags.remove(t);
                                      }
                                    });
                                  },
                                ))
                            .toList(),
                      ),
                    ),
                    const SizedBox(height: 8),
                  ],
                ),

              // Sub-type filter checkboxes
              Builder(
                builder: (ctx) {
                  // Collect all sub-types from current items
                  final allSubTypes = <String>{};
                  for (final item in wp.items) {
                    allSubTypes.add(item.subTypeName);
                  }
                  if (allSubTypes.isEmpty) return const SizedBox();
                  return ExpansionTile(
                    title: const Text('Filter by Sub-type',
                        style: TextStyle(fontSize: 14)),
                    initiallyExpanded: false,
                    children: [
                      Padding(
                        padding: const EdgeInsets.symmetric(horizontal: 16),
                        child: Wrap(
                          spacing: 8,
                          children: allSubTypes
                              .map((st) => FilterChip(
                                    label: Text(st,
                                        style: const TextStyle(fontSize: 12)),
                                    selected: _filterSubTypes.contains(st),
                                    onSelected: (sel) {
                                      setState(() {
                                        if (sel) {
                                          _filterSubTypes.add(st);
                                        } else {
                                          _filterSubTypes.remove(st);
                                        }
                                      });
                                    },
                                  ))
                              .toList(),
                        ),
                      ),
                      const SizedBox(height: 8),
                    ],
                  );
                },
              ),

              // Color range filter
              if (_showColorFilter)
                Container(
                  margin: const EdgeInsets.symmetric(horizontal: 12),
                  padding: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(12),
                    boxShadow: [
                      BoxShadow(
                        color: Colors.black.withOpacity(0.05),
                        blurRadius: 8,
                      ),
                    ],
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          const Text('Color Filter',
                              style: TextStyle(
                                  fontWeight: FontWeight.w600, fontSize: 14)),
                          const Spacer(),
                          Switch(
                            value: _colorFilterActive,
                            onChanged: (v) =>
                                setState(() => _colorFilterActive = v),
                            activeColor: const Color(0xFFD4A373),
                          ),
                        ],
                      ),
                      if (_colorFilterActive) ...[
                        Row(
                          children: [
                            Container(
                              width: 40,
                              height: 40,
                              decoration: BoxDecoration(
                                color: Color.fromARGB(255, _filterR, _filterG, _filterB),
                                borderRadius: BorderRadius.circular(8),
                                border: Border.all(color: Colors.black26),
                              ),
                            ),
                            const SizedBox(width: 12),
                            const Text('Target Color',
                                style: TextStyle(fontSize: 12)),
                          ],
                        ),
                        const SizedBox(height: 8),
                        _colorSlider('R', _filterR, Colors.red,
                            (v) => setState(() => _filterR = v.round())),
                        _rangeSliderRow(
                            'R Range', _rangeR,
                            (v) => setState(() => _rangeR = v.round())),
                        _colorSlider('G', _filterG, Colors.green,
                            (v) => setState(() => _filterG = v.round())),
                        _rangeSliderRow(
                            'G Range', _rangeG,
                            (v) => setState(() => _rangeG = v.round())),
                        _colorSlider('B', _filterB, Colors.blue,
                            (v) => setState(() => _filterB = v.round())),
                        _rangeSliderRow(
                            'B Range', _rangeB,
                            (v) => setState(() => _rangeB = v.round())),
                      ],
                    ],
                  ),
                ),

              // Clothing slider
              Expanded(
                child: filteredItems.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            Icon(Icons.search_off,
                                size: 48, color: Colors.grey.shade400),
                            const SizedBox(height: 8),
                            Text('No items match filters',
                                style: TextStyle(color: Colors.grey.shade600)),
                          ],
                        ),
                      )
                    : PageView.builder(
                        itemCount: filteredItems.length,
                        controller: PageController(viewportFraction: 0.85),
                        itemBuilder: (ctx, i) {
                          final item = filteredItems[i];
                          return Padding(
                            padding: const EdgeInsets.all(12),
                            child: Card(
                              clipBehavior: Clip.antiAlias,
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.stretch,
                                children: [
                                  Expanded(
                                    child: Image.file(
                                      File(item.imagePath),
                                      fit: BoxFit.cover,
                                      errorBuilder: (_, __, ___) => Container(
                                        color: Colors.grey.shade300,
                                        child: const Icon(Icons.broken_image,
                                            size: 48),
                                      ),
                                    ),
                                  ),
                                  Padding(
                                    padding: const EdgeInsets.all(12),
                                    child: Column(
                                      crossAxisAlignment:
                                          CrossAxisAlignment.start,
                                      children: [
                                        Text(
                                          '${item.categoryName} — ${item.subTypeName}',
                                          style: const TextStyle(
                                              fontWeight: FontWeight.w600),
                                        ),
                                        const SizedBox(height: 6),
                                        Row(
                                          children: item.colorTags
                                              .map((c) => Container(
                                                    width: 18,
                                                    height: 18,
                                                    margin: const EdgeInsets
                                                        .only(right: 4),
                                                    decoration: BoxDecoration(
                                                      color: Color.fromARGB(
                                                          255, c.r, c.g, c.b),
                                                      shape: BoxShape.circle,
                                                      border: Border.all(
                                                          color:
                                                              Colors.black26,
                                                          width: 0.5),
                                                    ),
                                                  ))
                                              .toList(),
                                        ),
                                        if (item.tags.isNotEmpty) ...[
                                          const SizedBox(height: 4),
                                          Text(
                                            item.tags.join(', '),
                                            style: TextStyle(
                                                fontSize: 12,
                                                color: Colors.grey.shade600),
                                          ),
                                        ],
                                      ],
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          );
                        },
                      ),
              ),
              if (filteredItems.isNotEmpty)
                Padding(
                  padding: const EdgeInsets.only(bottom: 8),
                  child: Text(
                    '${filteredItems.length} item(s) — swipe to browse',
                    style: TextStyle(fontSize: 12, color: Colors.grey.shade500),
                  ),
                ),
            ],
          );
        },
      ),
    );
  }

  Widget _catalogueChip(String label, String? value) {
    final selected = _selectedCatalogue == value;
    return Padding(
      padding: const EdgeInsets.only(right: 8),
      child: ChoiceChip(
        label: Text(label, style: const TextStyle(fontSize: 12)),
        selected: selected,
        onSelected: (_) => setState(() {
          _selectedCatalogue = value;
          _filterTags.clear();
          _filterSubTypes.clear();
        }),
        selectedColor: const Color(0xFFD4A373),
        labelStyle: TextStyle(
          color: selected ? Colors.white : Colors.black87,
        ),
      ),
    );
  }

  Widget _colorSlider(
      String label, int value, Color color, ValueChanged<double> onChanged) {
    return Row(
      children: [
        SizedBox(width: 16, child: Text(label, style: const TextStyle(fontSize: 11))),
        Expanded(
          child: Slider(
            min: 0,
            max: 255,
            value: value.toDouble(),
            activeColor: color,
            onChanged: onChanged,
          ),
        ),
        SizedBox(
            width: 30,
            child: Text('$value', style: const TextStyle(fontSize: 11))),
      ],
    );
  }

  Widget _rangeSliderRow(
      String label, int value, ValueChanged<double> onChanged) {
    return Row(
      children: [
        SizedBox(
            width: 55,
            child: Text('  ± $label',
                style: TextStyle(fontSize: 10, color: Colors.grey.shade600))),
        Expanded(
          child: Slider(
            min: 0,
            max: 255,
            value: value.toDouble(),
            activeColor: Colors.grey,
            onChanged: onChanged,
          ),
        ),
        SizedBox(
            width: 30,
            child: Text('$value', style: const TextStyle(fontSize: 11))),
      ],
    );
  }
}
