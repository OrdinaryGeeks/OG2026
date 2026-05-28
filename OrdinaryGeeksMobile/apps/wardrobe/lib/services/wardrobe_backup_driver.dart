import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../utils/database_helper.dart';
import 'wardrobe_backup_service.dart';

class WardrobeSyncSections {
  static const clothing = 'clothing';
  static const outfits = 'outfits';
  static const tags = 'tags';
  static const customTypes = 'customTypes';
}

/// Drives the unified "Upload to Web" button for the Wardrobe app. Pushes
/// the local SQLite (clothing items + outfits + tags + custom clothing
/// types) up to `/api/wardrobe/backup` as a single JSON blob so the web
/// wardrobe can render the same data.
///
/// Photos referenced by [ClothingItem.imagePath] are NOT uploaded here —
/// they stay local for now. The existing `/api/wardrobe/photos` endpoints
/// already handle photo upload through a separate flow that can be wired
/// later.
class WardrobeBackupDriver implements SyncDriver {
  WardrobeBackupDriver({required this.sessionProvider});

  /// Read at upload time so the driver picks up sign-ins that happen
  /// after the home screen builds.
  final AuthSession? Function() sessionProvider;

  final _db = DatabaseHelper();

  @override
  String get label => 'Wardrobe';

  @override
  Future<List<SyncSection>> sections() async {
    final clothing = await _db.getAllClothing();
    final outfits = await _db.getAllOutfits();
    final tags = await _db.getAllTags();
    final customTypes = await _db.getCustomTypes();

    return [
      SyncSection(
        id: WardrobeSyncSections.clothing,
        label: 'Clothing items',
        description: 'Garments saved to your wardrobe. Photos stay on '
            'this phone for now.',
        estimatedCount: clothing.length,
      ),
      SyncSection(
        id: WardrobeSyncSections.outfits,
        label: 'Saved outfits',
        description: 'Looks you put together on the mirror.',
        estimatedCount: outfits.length,
      ),
      SyncSection(
        id: WardrobeSyncSections.tags,
        label: 'Tags',
        description: 'Your custom tag list (club, school, …).',
        estimatedCount: tags.length,
      ),
      SyncSection(
        id: WardrobeSyncSections.customTypes,
        label: 'Custom clothing types',
        description: 'Categories you added beyond the built-in list.',
        estimatedCount: customTypes.length,
      ),
    ];
  }

  @override
  Future<DriverReport> upload(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    final session = sessionProvider();
    if (session == null) {
      throw StateError(
          'Sign in (Account tab) before uploading to the web.');
    }

    final includeClothing =
        selectedSectionIds.contains(WardrobeSyncSections.clothing);
    final includeOutfits =
        selectedSectionIds.contains(WardrobeSyncSections.outfits);
    final includeTags =
        selectedSectionIds.contains(WardrobeSyncSections.tags);
    final includeCustomTypes =
        selectedSectionIds.contains(WardrobeSyncSections.customTypes);

    if (!includeClothing &&
        !includeOutfits &&
        !includeTags &&
        !includeCustomTypes) {
      return DriverReport(itemsUploaded: 0, summary: 'Nothing selected');
    }

    onProgress('packaging wardrobe');
    onProgress('uploading to server');
    final r = await WardrobeBackupService.instance.uploadToServer(
      token: session.accessToken,
      includeClothing: includeClothing,
      includeOutfits: includeOutfits,
      includeTags: includeTags,
      includeCustomTypes: includeCustomTypes,
    );

    final parts = <String>[];
    if (includeClothing) parts.add('Clothing: ${r.clothingCount}');
    if (includeOutfits) parts.add('Outfits: ${r.outfitCount}');
    if (includeTags) parts.add('Tags: ${r.tagsCount}');
    if (includeCustomTypes) parts.add('Custom types: ${r.customTypesCount}');

    return DriverReport(
      itemsUploaded: r.totalItems,
      summary: parts.join(' · '),
    );
  }
}
