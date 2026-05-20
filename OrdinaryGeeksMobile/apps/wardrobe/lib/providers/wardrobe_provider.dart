import 'package:flutter/material.dart';
import '../models/models.dart';
import '../utils/database_helper.dart';

class WardrobeProvider extends ChangeNotifier {
  final DatabaseHelper _db = DatabaseHelper();

  List<ClothingItem> _items = [];
  List<SavedOutfit> _outfits = [];
  List<String> _tags = [];
  List<CustomClothingType> _customTypes = [];
  bool _loaded = false;

  List<ClothingItem> get items => _items;
  List<SavedOutfit> get outfits => _outfits;
  List<String> get tags => _tags;
  List<CustomClothingType> get customTypes => _customTypes;
  bool get loaded => _loaded;

  Future<void> loadAll() async {
    _items = await _db.getAllClothing();
    _outfits = await _db.getAllOutfits();
    _tags = await _db.getAllTags();
    _customTypes = await _db.getCustomTypes();
    _loaded = true;
    notifyListeners();
  }

  // ─── Clothing ───
  Future<void> addClothing(ClothingItem item) async {
    await _db.insertClothing(item);
    _items.add(item);
    // Auto-add tags
    for (final t in item.tags) {
      if (!_tags.contains(t)) {
        _tags.add(t);
        await _db.insertTag(t);
      }
    }
    notifyListeners();
  }

  Future<void> removeClothing(String id) async {
    await _db.deleteClothing(id);
    _items.removeWhere((i) => i.id == id);
    notifyListeners();
  }

  Future<void> updateClothing(ClothingItem updated) async {
    await _db.updateClothing(updated);
    final idx = _items.indexWhere((i) => i.id == updated.id);
    if (idx >= 0) {
      _items[idx] = updated;
    }
    // Auto-add any new tags
    for (final t in updated.tags) {
      if (!_tags.contains(t)) {
        _tags.add(t);
        await _db.insertTag(t);
      }
    }
    notifyListeners();
  }

  // ─── Outfits ───
  Future<void> addOutfit(SavedOutfit outfit) async {
    await _db.insertOutfit(outfit);
    _outfits.add(outfit);
    notifyListeners();
  }

  Future<void> removeOutfit(String id) async {
    await _db.deleteOutfit(id);
    _outfits.removeWhere((o) => o.id == id);
    notifyListeners();
  }

  List<SavedOutfit> outfitsForDate(DateTime date) {
    return _outfits.where((o) =>
        o.date.year == date.year &&
        o.date.month == date.month &&
        o.date.day == date.day).toList();
  }

  // ─── Tags ───
  Future<void> addTag(String name) async {
    if (!_tags.contains(name)) {
      await _db.insertTag(name);
      _tags.add(name);
      notifyListeners();
    }
  }

  Future<void> removeTag(String name) async {
    await _db.deleteTag(name);
    _tags.remove(name);
    notifyListeners();
  }

  // ─── Custom Types ───
  Future<void> addCustomType(CustomClothingType ct) async {
    await _db.insertCustomType(ct);
    _customTypes.add(ct);
    notifyListeners();
  }

  /// Get all categories including user-defined
  List<ClothingCategory> get allCategories {
    final cats = List<ClothingCategory>.from(defaultClothingCategories);
    for (final ct in _customTypes) {
      final existing = cats.indexWhere((c) => c.name == ct.categoryName);
      if (existing >= 0) {
        cats[existing].subTypes.add(ClothingSubType(ct.subTypeName, ct.slots));
      } else {
        cats.add(ClothingCategory(
            ct.categoryName, [ClothingSubType(ct.subTypeName, ct.slots)]));
      }
    }
    return cats;
  }

  ClothingItem? getItemById(String id) {
    try {
      return _items.firstWhere((i) => i.id == id);
    } catch (_) {
      return null;
    }
  }
}
