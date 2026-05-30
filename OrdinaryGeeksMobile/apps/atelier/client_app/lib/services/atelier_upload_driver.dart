import 'dart:convert';
import 'dart:io';

import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart' hide ApiException;
import 'package:path_provider/path_provider.dart';

import '../api_client.dart';
import 'pending_action_queue.dart';

/// Drives the unified "Upload to Web" button for the Atelier client app.
/// Bookings and reviews each become their own tickable sub-section so a
/// user can drain only one kind (e.g. retry the failed booking but leave
/// the still-being-drafted review alone).
class AtelierUploadDriver extends SyncDriver {
  AtelierUploadDriver({required this.api});

  final AtelierApi api;

  @override
  String get label => 'Atelier';

  @override
  Future<List<SyncSection>> sections() async {
    final counts = await PendingActionQueue.instance.countsByKind();
    final bookings = counts[PendingActionKind.booking] ?? 0;
    final reviewCreates = counts[PendingActionKind.reviewCreate] ?? 0;
    final reviewUpdates = counts[PendingActionKind.reviewUpdate] ?? 0;
    final reviewsTotal = reviewCreates + reviewUpdates;

    return [
      SyncSection(
        id: 'bookings',
        label: 'Booking requests waiting to send',
        description: bookings == 0
            ? 'Nothing pending — every booking attempt has reached the '
                'server.'
            : 'Booking attempts you tapped Confirm on but the server '
                'never accepted. Tap upload to retry in order.',
        estimatedCount: bookings,
        defaultSelected: bookings > 0,
      ),
      SyncSection(
        id: 'reviews',
        label: 'Reviews waiting to publish',
        description: reviewsTotal == 0
            ? 'Nothing pending.'
            : 'Reviews you wrote/edited offline. New and edited reviews '
                'are sent in the order you queued them.',
        estimatedCount: reviewsTotal,
        defaultSelected: reviewsTotal > 0,
      ),
    ];
  }

  @override
  Future<DriverReport> upload(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    final kinds = <PendingActionKind>{};
    if (selectedSectionIds.contains('bookings')) {
      kinds.add(PendingActionKind.booking);
    }
    if (selectedSectionIds.contains('reviews')) {
      kinds.add(PendingActionKind.reviewCreate);
      kinds.add(PendingActionKind.reviewUpdate);
    }
    if (kinds.isEmpty) {
      return DriverReport(itemsUploaded: 0, summary: 'Nothing selected');
    }

    onProgress('Draining queue');
    final r = await PendingActionQueue.instance
        .drain(api, kinds: kinds, onProgress: onProgress);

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

  /// "Data takeout": GET /api/atelier/backup (all bookings + reviews for
  /// the signed-in user) and save the envelope to
  /// `<app docs>/atelier_backup.json`. The bookings screen already
  /// fetches live data, so there's no in-app cache to repopulate — this
  /// is for the user's own records / device migration.
  @override
  Future<DriverReport> download(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    onProgress('fetching from server');
    Map<String, dynamic> envelope;
    try {
      envelope = await api.exportBackup();
    } on ApiException catch (e) {
      throw StateError('Download failed: ${e.message}');
    }

    final bookings = (envelope['bookings'] as List? ?? const []);
    final reviews = (envelope['reviews'] as List? ?? const []);

    onProgress('saving to disk');
    final dir = await getApplicationDocumentsDirectory();
    final out = File('${dir.path}${Platform.pathSeparator}atelier_backup.json');
    await out.writeAsString(
        const JsonEncoder.withIndent('  ').convert(envelope),
        flush: true);

    return DriverReport(
      itemsUploaded: bookings.length + reviews.length,
      summary:
          'Bookings: ${bookings.length} · Reviews: ${reviews.length} · '
          'Saved to ${out.path}',
    );
  }
}
