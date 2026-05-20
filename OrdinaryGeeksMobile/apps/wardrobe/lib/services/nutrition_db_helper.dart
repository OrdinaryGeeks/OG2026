import 'dart:convert';
import 'package:sqflite/sqflite.dart';
import 'package:path/path.dart';
import 'package:path_provider/path_provider.dart';
import '../models/nutrition_models.dart';

/// Separate DB for nutrition to avoid migration conflicts with the wardrobe DB.
class NutritionDbHelper {
  static final NutritionDbHelper _instance = NutritionDbHelper._internal();
  factory NutritionDbHelper() => _instance;
  NutritionDbHelper._internal();

  Database? _database;

  Future<Database> get database async {
    _database ??= await _initDatabase();
    return _database!;
  }

  Future<Database> _initDatabase() async {
    final dir = await getApplicationDocumentsDirectory();
    final path = join(dir.path, 'nutrition.db');
    return openDatabase(
      path,
      version: 1,
      onCreate: (db, version) async {
        await db.execute('''
          CREATE TABLE nutrition_items (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            serverId INTEGER,
            localId TEXT,
            data TEXT NOT NULL
          )
        ''');
        await db.execute('''
          CREATE TABLE auth_session (
            id INTEGER PRIMARY KEY CHECK (id = 1),
            data TEXT NOT NULL
          )
        ''');
      },
    );
  }

  // ─── Nutrition Items (local cache) ───

  Future<void> upsertItem(NutritionItem item) async {
    final db = await database;
    final json = item.toJson();

    if (item.serverId != null) {
      // Check if we already have this server ID
      final existing = await db.query('nutrition_items',
          where: 'serverId = ?', whereArgs: [item.serverId]);
      if (existing.isNotEmpty) {
        await db.update('nutrition_items', {'data': json},
            where: 'serverId = ?', whereArgs: [item.serverId]);
        return;
      }
    }

    if (item.localId != null) {
      final existing = await db.query('nutrition_items',
          where: 'localId = ?', whereArgs: [item.localId]);
      if (existing.isNotEmpty) {
        await db.update('nutrition_items', {'data': json},
            where: 'localId = ?', whereArgs: [item.localId]);
        return;
      }
    }

    await db.insert('nutrition_items', {
      'serverId': item.serverId,
      'localId': item.localId,
      'data': json,
    });
  }

  Future<List<NutritionItem>> getAllLocalItems() async {
    final db = await database;
    final rows = await db.query('nutrition_items');
    return rows
        .map((r) => NutritionItem.fromJson(r['data'] as String))
        .toList();
  }

  Future<void> deleteLocalItem({int? serverId, String? localId}) async {
    final db = await database;
    if (serverId != null) {
      await db.delete('nutrition_items',
          where: 'serverId = ?', whereArgs: [serverId]);
    } else if (localId != null) {
      await db.delete('nutrition_items',
          where: 'localId = ?', whereArgs: [localId]);
    }
  }

  Future<void> replaceAllLocalItems(List<NutritionItem> items) async {
    final db = await database;
    await db.delete('nutrition_items');
    for (final item in items) {
      await db.insert('nutrition_items', {
        'serverId': item.serverId,
        'localId': item.localId,
        'data': item.toJson(),
      });
    }
  }

  // ─── Auth Session persistence ───

  Future<void> saveSession(AuthSession session) async {
    final db = await database;
    await db.insert(
      'auth_session',
      {'id': 1, 'data': session.toJson()},
      conflictAlgorithm: ConflictAlgorithm.replace,
    );
  }

  Future<AuthSession?> getSession() async {
    final db = await database;
    final rows = await db.query('auth_session', where: 'id = 1');
    if (rows.isEmpty) return null;
    return AuthSession.fromJson(rows.first['data'] as String);
  }

  Future<void> clearSession() async {
    final db = await database;
    await db.delete('auth_session');
  }
}
