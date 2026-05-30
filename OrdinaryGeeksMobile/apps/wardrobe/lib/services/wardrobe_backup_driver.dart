import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../utils/database_helper.dart';
import 'wardrobe_backup_service.dart';

class WardrobeSyncSections {
  static const clothing = 'clothing';
  static const outfits = 'outfits';
  static const tags = 'tags';
  static const customTypes = 'customTypes';
}

/// Drives the unified cloud-sync button for the Wardrobe app. Two-way:
///   upload()   — POST the local SQLite as one JSON blob to /api/wardrobe/backup.
///   download() — GET that blob and replace the selected local categories.
///
/// Photos referenced by [ClothingItem.imagePath] are NOT moved — they
/// stay local for now. The existing `/api/wardrobe/photos` endpoints
/// already handle photo upload through a separate flow that can be wired
/// later.
class WardrobeBackupDriver extends SyncDriver {
  WardrobeBackupDriver({required this.sessionProvider, this.onAfterDownload});

  /// Read at transfer time so the driver picks up sign-ins that happen
  /// after the home screen builds.
  final AuthSession? Function() sessionProvider;

  /// Called after a successful download so the host can refresh in-memory
  /// state (e.g. provider.loadAll()). Skipped on the "nothing on the cloud
  /// yet" outcome — there's nothing new to reload.
  final Future<void> Function()? onAfterDownload;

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

  @override
  bool get supportsDownload => true;

  @override
  Future<DriverReport> download(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    final session = sessionProvider();
    if (session == null) {
      throw StateError(
          'Sign in (Account tab) before downloading from the web.');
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

    onProgress('fetching from cloud');
    final r = await WardrobeBackupService.instance.downloadFromServer(
      token: session.accessToken,
      includeClothing: includeClothing,
      includeOutfits: includeOutfits,
      includeTags: includeTags,
      includeCustomTypes: includeCustomTypes,
    );

    if (!r.loaded) {
      return DriverReport(
          itemsUploaded: 0,
          summary: 'No cloud backup saved for this account yet.');
    }

    onProgress('reloading');
    if (onAfterDownload != null) await onAfterDownload!();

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
