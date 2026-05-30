import 'dart:convert';

import 'package:http/http.dart' as http;

import '../config.dart';
import '../models/models.dart';
import '../utils/database_helper.dart';

/// Bump when the on-the-wire JSON shape changes incompatibly.
const int kWardrobeBackupVersion = 1;

/// Builds the per-user wardrobe backup blob (clothing + outfits + tags +
/// custom types) and PUTs it to `/api/wardrobe/backup`. The server stores
/// it verbatim; the web wardrobe loads it into its Zustand store.
class WardrobeBackupService {
  WardrobeBackupService._();
  static final WardrobeBackupService instance = WardrobeBackupService._();

  final _db = DatabaseHelper();

  /// Serialise the local wardrobe to a backup map. The shape mirrors what
  /// the web wardrobe store expects.
  ///
  /// [includeClothing]/[includeOutfits]/[includeTags]/[includeCustomTypes]
  /// let the upload sheet skip whole categories.
  Future<Map<String, dynamic>> buildBackup({
    bool includeClothing = true,
    bool includeOutfits = true,
    bool includeTags = true,
    bool includeCustomTypes = true,
  }) async {
    final clothing = includeClothing
        ? await _db.getAllClothing()
        : const <ClothingItem>[];
    final outfits =
        includeOutfits ? await _db.getAllOutfits() : const <SavedOutfit>[];
    final tags = includeTags ? await _db.getAllTags() : const <String>[];
    final customTypes = includeCustomTypes
        ? await _db.getCustomTypes()
        : const <CustomClothingType>[];

    return {
      'version': kWardrobeBackupVersion,
      'exportedAt': DateTime.now().toUtc().toIso8601String(),
      'source': 'flutter',
      'clothing': clothing.map((c) => c.toMap()).toList(),
      'outfits': outfits.map((o) => o.toMap()).toList(),
      'tags': tags,
      'customTypes': customTypes.map((c) => c.toMap()).toList(),
    };
  }

  /// PUTs the backup blob to the server. Returns the server's recorded
  /// `updatedAt` so the UI can show "last synced at".
  Future<WardrobeBackupUploadResult> uploadToServer({
    required String token,
    bool includeClothing = true,
    bool includeOutfits = true,
    bool includeTags = true,
    bool includeCustomTypes = true,
  }) async {
    final body = await buildBackup(
      includeClothing: includeClothing,
      includeOutfits: includeOutfits,
      includeTags: includeTags,
      includeCustomTypes: includeCustomTypes,
    );
    final json = jsonEncode(body);
    final clothingCount = (body['clothing'] as List).length;
    final outfitCount = (body['outfits'] as List).length;
    final tagsCount = (body['tags'] as List).length;
    final customTypesCount = (body['customTypes'] as List).length;

    final base = AppConfig.apiBaseUrl.replaceFirst(RegExp(r'/+$'), '');
    final uri = Uri.parse('$base/api/wardrobe/backup');
    // POST (not PUT) because WinHost's IIS WebDAV module intercepts PUT
    // on resource-level paths and returns 405. See the controller for the
    // full story.
    final res = await http.post(
      uri,
      headers: {
        'Content-Type': 'application/json',
        'Accept': 'application/json',
        'Authorization': 'Bearer $token',
      },
      body: jsonEncode({
        'version': kWardrobeBackupVersion,
        'json': json,
      }),
    );
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Upload failed (${res.statusCode}): ${res.body}');
    }
    final j = jsonDecode(res.body) as Map<String, dynamic>;
    return WardrobeBackupUploadResult(
      clothingCount: clothingCount,
      outfitCount: outfitCount,
      tagsCount: tagsCount,
      customTypesCount: customTypesCount,
      updatedAt:
          DateTime.tryParse(j['updatedAt'] as String? ?? '')?.toLocal() ??
              DateTime.now(),
    );
  }
}

class WardrobeBackupUploadResult {
  WardrobeBackupUploadResult({
    required this.clothingCount,
    required this.outfitCount,
    required this.tagsCount,
    required this.customTypesCount,
    required this.updatedAt,
  });

  final int clothingCount;
  final int outfitCount;
  final int tagsCount;
  final int customTypesCount;
  final DateTime updatedAt;

  int get totalItems =>
      clothingCount + outfitCount + tagsCount + customTypesCount;
}

/// Inverse of [WardrobeBackupService.uploadToServer]: GETs the server's
/// blob, decodes the wrapped JSON, and replaces selected categories in the
/// local SQLite. Returns a result describing what was loaded (including the
/// "no cloud backup yet" case, which is not an error).
extension WardrobeBackupDownload on WardrobeBackupService {
  Future<WardrobeBackupDownloadResult> downloadFromServer({
    required String token,
    bool includeClothing = true,
    bool includeOutfits = true,
    bool includeTags = true,
    bool includeCustomTypes = true,
  }) async {
    final base = AppConfig.apiBaseUrl.replaceFirst(RegExp(r'/+$'), '');
    final uri = Uri.parse('$base/api/wardrobe/backup');
    final res = await http.get(uri, headers: {
      'Accept': 'application/json',
      'Authorization': 'Bearer $token',
    });
    if (res.statusCode == 204) {
      return const WardrobeBackupDownloadResult.empty();
    }
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Download failed (${res.statusCode}): ${res.body}');
    }
    final envelope = jsonDecode(res.body) as Map<String, dynamic>;
    final inner =
        jsonDecode(envelope['json'] as String) as Map<String, dynamic>;

    final clothing = includeClothing
        ? (inner['clothing'] as List? ?? const [])
            .map((m) => ClothingItem.fromMap(m as Map<String, dynamic>))
            .toList()
        : const <ClothingItem>[];
    final outfits = includeOutfits
        ? (inner['outfits'] as List? ?? const [])
            .map((m) => SavedOutfit.fromMap(m as Map<String, dynamic>))
            .toList()
        : const <SavedOutfit>[];
    final tags = includeTags
        ? (inner['tags'] as List? ?? const [])
            .map((t) => t.toString())
            .toList()
        : const <String>[];
    final customTypes = includeCustomTypes
        ? (inner['customTypes'] as List? ?? const [])
            .map((m) => CustomClothingType.fromMap(m as Map<String, dynamic>))
            .toList()
        : const <CustomClothingType>[];

    final db = DatabaseHelper();
    await db.replaceFromBackup(
      includeClothing: includeClothing,
      includeOutfits: includeOutfits,
      includeTags: includeTags,
      includeCustomTypes: includeCustomTypes,
      clothing: clothing,
      outfits: outfits,
      tags: tags,
      customTypes: customTypes,
    );

    return WardrobeBackupDownloadResult(
      loaded: true,
      clothingCount: clothing.length,
      outfitCount: outfits.length,
      tagsCount: tags.length,
      customTypesCount: customTypes.length,
      updatedAt: DateTime.tryParse(envelope['updatedAt'] as String? ?? '')
              ?.toLocal() ??
          DateTime.now(),
    );
  }
}

class WardrobeBackupDownloadResult {
  const WardrobeBackupDownloadResult({
    required this.loaded,
    required this.clothingCount,
    required this.outfitCount,
    required this.tagsCount,
    required this.customTypesCount,
    required this.updatedAt,
  });

  const WardrobeBackupDownloadResult.empty()
      : loaded = false,
        clothingCount = 0,
        outfitCount = 0,
        tagsCount = 0,
        customTypesCount = 0,
        updatedAt = null;

  /// False when the account has nothing saved server-side yet (local
  /// SQLite was left untouched).
  final bool loaded;
  final int clothingCount;
  final int outfitCount;
  final int tagsCount;
  final int customTypesCount;
  final DateTime? updatedAt;

  int get totalItems =>
      clothingCount + outfitCount + tagsCount + customTypesCount;
}
