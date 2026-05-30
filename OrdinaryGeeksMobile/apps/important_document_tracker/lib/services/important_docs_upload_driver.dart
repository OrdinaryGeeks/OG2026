import 'dart:convert';
import 'dart:io';

import 'package:http/http.dart' as http;
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import 'package:path_provider/path_provider.dart';

import 'api_client.dart';
import 'upload_queue.dart';

/// Drives the unified "Upload to Web" button for the Important Documents
/// app. Unlike TLife/Wardrobe, each captured document tries to upload
/// immediately — this driver only has work to do when those immediate
/// uploads failed (offline at capture, server down, expired token).
/// Drains the [UploadQueue] and reports per-document outcomes.
class ImportantDocsUploadDriver extends SyncDriver {
  ImportantDocsUploadDriver({required this.api, this.onAfterDownload});

  final DocumentsApi api;

  /// Called after a successful download so the host can refresh the
  /// on-screen document list. Skipped when the cloud has nothing to give.
  final Future<void> Function()? onAfterDownload;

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

  @override
  bool get supportsDownload => true;

  /// "Restore the document list" — GET /api/important-docs/backup,
  /// save the metadata envelope to `<app docs>/important_docs_backup.json`,
  /// and let the host refresh the on-screen list. The encrypted bytes
  /// stay in R2; opening a document re-fetches its content via the
  /// existing `/{id}/content` endpoint.
  @override
  Future<DriverReport> download(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    if (api.auth.current == null) {
      throw StateError('Sign in before downloading from the cloud.');
    }

    onProgress('fetching from server');
    final session = api.auth.current!;
    final base = api.auth.baseUrl.replaceFirst(RegExp(r'/+$'), '');
    final res = await http.get(
      Uri.parse('$base/api/important-docs/backup'),
      headers: {
        'Authorization': 'Bearer ${session.accessToken}',
        'Accept': 'application/json',
      },
    );
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw StateError('Download failed: HTTP ${res.statusCode}');
    }
    final envelope = jsonDecode(res.body) as Map<String, dynamic>;
    final documents = envelope['documents'] as List? ?? const [];

    onProgress('saving to disk');
    final dir = await getApplicationDocumentsDirectory();
    final out = File(
        '${dir.path}${Platform.pathSeparator}important_docs_backup.json');
    await out.writeAsString(
        const JsonEncoder.withIndent('  ').convert(envelope),
        flush: true);

    if (onAfterDownload != null) await onAfterDownload!();

    return DriverReport(
      itemsUploaded: documents.length,
      summary:
          'Documents: ${documents.length} · Metadata saved to ${out.path}',
    );
  }
}
