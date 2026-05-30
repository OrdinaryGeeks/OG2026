import 'dart:convert';
import 'dart:io';

import 'package:http/http.dart' as http;
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart' hide ApiClient;
import 'package:path_provider/path_provider.dart';

import 'api_client.dart';
import 'api_config.dart';
import 'auth_service.dart';
import 'pending_submission_queue.dart';

/// Drives the unified "Upload to Web" button for the PriceProof app. The
/// submit flow already tries to push the entry immediately on tap; this
/// driver only has work when that immediate push failed (offline, server
/// down, expired token). Drains the [PendingSubmissionQueue] one entry at
/// a time and reports per-submission outcomes.
class PriceProofUploadDriver extends SyncDriver {
  PriceProofUploadDriver({required this.auth});

  final AuthService auth;

  ApiClient get _api => ApiClient(auth);

  @override
  String get label => 'PriceProof';

  @override
  Future<List<SyncSection>> sections() async {
    final pending = await PendingSubmissionQueue.instance.list();
    return [
      SyncSection(
        id: 'pending',
        label: 'Price submissions waiting to upload',
        description: pending.isEmpty
            ? 'Nothing pending — every submission you\'ve made is already '
                'on the server.'
            : 'Price entries you submitted but the server hasn\'t accepted '
                'yet. Each one\'s form data is on disk; photos stay in '
                'local-photo storage.',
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
    if (auth.token == null) {
      throw StateError('Sign in before uploading queued submissions.');
    }

    onProgress('Draining queue');
    final r = await PendingSubmissionQueue.instance
        .drain(_api, onProgress: onProgress);

    final summary = r.failed == 0
        ? (r.submitted == 0
            ? 'Nothing pending'
            : 'Submitted ${r.submitted}')
        : 'Submitted ${r.submitted} · Failed ${r.failed}';

    return DriverReport(
      itemsUploaded: r.submitted,
      summary: summary,
      warnings: r.failures,
    );
  }

  @override
  bool get supportsDownload => true;

  /// "Data takeout": GET /api/priceproof/backup and save the envelope
  /// (every price submission for the signed-in user) to
  /// `<app docs>/priceproof_backup.json`. PriceProof has no in-app
  /// history view of past submissions, so this is for personal
  /// record-keeping and cross-device migration.
  @override
  Future<DriverReport> download(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    final token = auth.token;
    if (token == null) {
      throw StateError('Sign in before downloading from the cloud.');
    }

    onProgress('fetching from server');
    final res = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/priceproof/backup'),
      headers: {
        'Authorization': 'Bearer $token',
        'Accept': 'application/json',
      },
    );
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw StateError('Download failed: HTTP ${res.statusCode}');
    }
    final envelope = jsonDecode(res.body) as Map<String, dynamic>;
    final subs = envelope['submissions'] as List? ?? const [];

    onProgress('saving to disk');
    final dir = await getApplicationDocumentsDirectory();
    final out = File(
        '${dir.path}${Platform.pathSeparator}priceproof_backup.json');
    await out.writeAsString(
        const JsonEncoder.withIndent('  ').convert(envelope),
        flush: true);

    return DriverReport(
      itemsUploaded: subs.length,
      summary: 'Submissions: ${subs.length} · Saved to ${out.path}',
    );
  }
}
