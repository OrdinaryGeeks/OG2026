import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import 'api_service.dart';
import 'pending_checkin_queue.dart';

/// Drives the unified "Upload to Web" button for the CanvasVoices app.
/// CheckInScreen tries to push each check-in immediately on save; this
/// driver only has work when that immediate push failed (offline in the
/// field, server hiccup). Drains the [PendingCheckInQueue] one entry at a
/// time.
class CanvasVoicesUploadDriver implements SyncDriver {
  CanvasVoicesUploadDriver({required this.api});

  final ApiService api;

  @override
  String get label => 'Canvas Voices';

  @override
  Future<List<SyncSection>> sections() async {
    final pending = await PendingCheckInQueue.instance.list();
    return [
      SyncSection(
        id: 'pending',
        label: 'Check-ins waiting to upload',
        description: pending.isEmpty
            ? 'Nothing pending — every check-in you\'ve saved is already '
                'on the server.'
            : 'Check-ins captured offline. Each entry\'s location and '
                'notes live on disk; tap upload to push them in order.',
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
    if (api.auth.current == null) {
      throw StateError('Sign in before uploading queued check-ins.');
    }

    onProgress('Draining queue');
    final r = await PendingCheckInQueue.instance
        .drain(api, onProgress: onProgress);

    final summary = r.failed == 0
        ? (r.submitted == 0 ? 'Nothing pending' : 'Submitted ${r.submitted}')
        : 'Submitted ${r.submitted} · Failed ${r.failed}';

    return DriverReport(
      itemsUploaded: r.submitted,
      summary: summary,
      warnings: r.failures,
    );
  }
}
