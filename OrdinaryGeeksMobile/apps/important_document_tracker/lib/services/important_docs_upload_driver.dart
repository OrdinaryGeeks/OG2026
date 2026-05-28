import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import 'api_client.dart';
import 'upload_queue.dart';

/// Drives the unified "Upload to Web" button for the Important Documents
/// app. Unlike TLife/Wardrobe, each captured document tries to upload
/// immediately — this driver only has work to do when those immediate
/// uploads failed (offline at capture, server down, expired token).
/// Drains the [UploadQueue] and reports per-document outcomes.
class ImportantDocsUploadDriver implements SyncDriver {
  ImportantDocsUploadDriver({required this.api});

  final DocumentsApi api;

  @override
  String get label => 'Important Documents';

  @override
  Future<List<SyncSection>> sections() async {
    final pending = await UploadQueue.instance.list();
    return [
      SyncSection(
        id: 'pending',
        label: 'Documents waiting to upload',
        description: pending.isEmpty
            ? 'Nothing pending — every doc you\'ve captured is already on '
                'the server.'
            : 'Documents you captured but the server hasn\'t accepted '
                'yet. They\'re stored encrypted in app storage; passwords '
                '(if set) live in secure storage.',
        estimatedCount: pending.length,
        defaultSelected: pending.isNotEmpty,
      ),
    ];
  }

  @override
  Future<DriverReport> upload(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    if (!selectedSectionIds.contains('pending')) {
      return DriverReport(itemsUploaded: 0, summary: 'Nothing selected');
    }

    onProgress('Draining queue');
    final r = await UploadQueue.instance.drain(api, onProgress: onProgress);

    final summary = r.failed == 0
        ? (r.uploaded == 0
            ? 'Nothing pending'
            : 'Uploaded ${r.uploaded}')
        : 'Uploaded ${r.uploaded} · Failed ${r.failed}';

    return DriverReport(
      itemsUploaded: r.uploaded,
      summary: summary,
      warnings: r.failures,
    );
  }
}
