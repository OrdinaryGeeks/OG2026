import 'dart:convert';
import 'package:sqflite/sqflite.dart';
import 'package:path/path.dart';
import 'package:path_provider/path_provider.dart';
import '../models/models.dart';

class DatabaseHelper {
  static final DatabaseHelper _instance = DatabaseHelper._internal();
  factory DatabaseHelper() => _instance;
  DatabaseHelper._internal();

  Database? _database;

  Future<Database> get database async {
    _database ??= await _initDatabase();
    return _database!;
  }

  Future<Database> _initDatabase() async {
    final dir = await getApplicationDocumentsDirectory();
    final path = join(dir.path, 'wardrobe.db');
    return openDatabase(
      path,
      version: 1,
      onCreate: (db, version) async {
        await db.execute('''
          CREATE TABLE clothing (
            id TEXT PRIMARY KEY,
            data TEXT NOT NULL
          )
        ''');
        await db.execute('''
          CREATE TABLE outfits (
            id TEXT PRIMARY KEY,
            data TEXT NOT NULL
          )
        ''');
        await db.execute('''
          CREATE TABLE tags (
            name TEXT PRIMARY KEY
          )
        ''');
        await db.execute('''
          CREATE TABLE custom_types (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            data TEXT NOT NULL
          )
        ''');
      },
    );
  }

  // ─── Clothing CRUD ───
  Future<void> insertClothing(ClothingItem item) async {
    final db = await database;
    await db.insert('clothing', {'id': item.id, 'data': item.toJson()},
        conflictAlgorithm: ConflictAlgorithm.replace);
  }

  Future<List<ClothingItem>> getAllClothing() async {
    final db = await database;
    final rows = await db.query('clothing');
    return rows.map((r) => ClothingItem.fromJson(r['data'] as String)).toList();
  }

  Future<void> deleteClothing(String id) async {
    final db = await database;
    await db.delete('clothing', where: 'id = ?', whereArgs: [id]);
  }

  Future<void> updateClothing(ClothingItem item) async {
    final db = await database;
    await db.update('clothing', {'data': item.toJson()},
        where: 'id = ?', whereArgs: [item.id]);
  }

  // ─── Outfit CRUD ───
  Future<void> insertOutfit(SavedOutfit outfit) async {
    final db = await database;
    await db.insert('outfits', {'id': outfit.id, 'data': outfit.toJson()},
        conflictAlgorithm: ConflictAlgorithm.replace);
  }

  Future<List<SavedOutfit>> getAllOutfits() async {
    final db = await database;
    final rows = await db.query('outfits');
    return rows
        .map((r) => SavedOutfit.fromJson(r['data'] as String))
        .toList();
  }

  Future<void> deleteOutfit(String id) async {
    final db = await database;
    await db.delete('outfits', where: 'id = ?', whereArgs: [id]);
  }

  // ─── Tags ───
  Future<void> insertTag(String name) async {
    final db = await database;
    await db.insert('tags', {'name': name},
        conflictAlgorithm: ConflictAlgorithm.ignore);
  }

  Future<List<String>> getAllTags() async {
    final db = await database;
    final rows = await db.query('tags');
    return rows.map((r) => r['name'] as String).toList();
  }

  Future<void> deleteTag(String name) async {
    final db = await database;
    await db.delete('tags', where: 'name = ?', whereArgs: [name]);
  }

  // ─── Custom Types ───
  Future<void> insertCustomType(CustomClothingType ct) async {
    final db = await database;
    await db.insert('custom_types', {'data': jsonEncode(ct.toMap())});
  }

  Future<List<CustomClothingType>> getCustomTypes() async {
    final db = await database;
    final rows = await db.query('custom_types');
    return rows
        .map((r) => CustomClothingType.fromMap(jsonDecode(r['data'] as String)))
        .toList();
  }

  /// Wipe-and-load the local SQLite from a downloaded cloud backup. Each
  /// category is independent: passing `includeX: false` leaves that
  /// category untouched so the user can restore (say) tags without losing
  /// locally-edited outfits. Runs inside a transaction so a mid-load
  /// failure can't half-replace a category.
  Future<void> replaceFromBackup({
    required bool includeClothing,
    required bool includeOutfits,
    required bool includeTags,
    required bool includeCustomTypes,
    required List<ClothingItem> clothing,
    required List<SavedOutfit> outfits,
    required List<String> tags,
    required List<CustomClothingType> customTypes,
  }) async {
    final db = await database;
    await db.transaction((txn) async {
      if (includeClothing) {
        await txn.delete('clothing');
        for (final c in clothing) {
          await txn.insert('clothing', {'id': c.id, 'data': c.toJson()},
              conflictAlgorithm: ConflictAlgorithm.replace);
        }
      }
      if (includeOutfits) {
        await txn.delete('outfits');
        for (final o in outfits) {
          await txn.insert('outfits', {'id': o.id, 'data': o.toJson()},
              conflictAlgorithm: ConflictAlgorithm.replace);
        }
      }
      if (includeTags) {
        await txn.delete('tags');
        for (final t in tags) {
          await txn.insert('tags', {'name': t},
              conflictAlgorithm: ConflictAlgorithm.ignore);
        }
      }
      if (includeCustomTypes) {
        await txn.delete('custom_types');
        for (final ct in customTypes) {
          await txn.insert('custom_types', {'data': jsonEncode(ct.toMap())});
        }
      }
    });
  }
}
