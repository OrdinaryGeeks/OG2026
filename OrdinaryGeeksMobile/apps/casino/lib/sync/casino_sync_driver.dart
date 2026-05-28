// CasinoSyncDriver
//
// Drains the offline event queue to the backend through the shared "Upload to
// Web" button (`UploadButton` from ordinarygeeks_auth). Each queued event is
// POSTed to /api/casino/sessions/{id}/events, oldest-first.
//
// Draining stops on the first network-class failure (SocketException etc.) so a
// flaky connection doesn't burn through the queue — remaining events stay put
// for the next attempt. A 4xx response means the event can never succeed (e.g.
// its session was closed or deleted), so it's dropped with a warning rather
// than retried forever.

import 'dart:io';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../api/casino_api.dart';
import 'event_queue.dart';

class CasinoSyncDriver implements SyncDriver {
  CasinoSyncDriver({required this.api, required this.queue});

  final CasinoApi api;
  final EventQueue queue;

  static const String _sectionId = 'events';

  @override
  String get label => 'Casino';

  @override
  Future<List<SyncSection>> sections() async {
    final pending = await queue.count();
    return [
      SyncSection(
        id: _sectionId,
        label: 'Table events',
        description: pending > 0
            ? 'Upload $pending win/loss event(s) captured offline at the table.'
            : 'No offline events are waiting — everything is already synced.',
        estimatedCount: pending,
      ),
    ];
  }

  @override
  Future<DriverReport> upload(Set<String> selectedSectionIds, SyncProgress onProgress) async {
    if (!selectedSectionIds.contains(_sectionId)) {
      return DriverReport(itemsUploaded: 0, summary: 'Nothing selected');
    }

    final all = await queue.list();
    if (all.isEmpty) {
      return DriverReport(itemsUploaded: 0, summary: 'Nothing to upload');
    }

    var uploaded = 0;
    var dropped = 0;
    final warnings = <String>[];

    for (var i = 0; i < all.length; i++) {
      final ev = all[i];
      onProgress('uploading ${i + 1}/${all.length}');
      try {
        await api.addEvent(
          ev.sessionId,
          game: ev.game,
          amount: ev.amount,
          points: ev.points,
          note: ev.note,
          at: ev.at,
        );
        await queue.remove(ev.id);
        uploaded++;
      } on CasinoApiException catch (e) {
        if (e.statusCode >= 400 && e.statusCode < 500) {
          // Permanent failure — the session is gone/closed. Drop it.
          await queue.remove(ev.id);
          dropped++;
          warnings.add('Dropped 1 event (${e.message})');
        } else {
          // Server error — stop, keep the rest for next time.
          await queue.update(ev.copyWith(lastError: e.message, attemptCount: ev.attemptCount + 1));
          warnings.add('Stopped after a server error — ${all.length - uploaded - dropped} event(s) still queued.');
          break;
        }
      } on SocketException {
        warnings.add('Lost connection — ${all.length - uploaded - dropped} event(s) still queued.');
        break;
      } catch (e) {
        await queue.update(ev.copyWith(lastError: e.toString(), attemptCount: ev.attemptCount + 1));
        warnings.add('Stopped — ${all.length - uploaded - dropped} event(s) still queued.');
        break;
      }
    }

    return DriverReport(
      itemsUploaded: uploaded,
      summary: dropped > 0 ? '$uploaded uploaded · $dropped dropped' : '$uploaded uploaded',
      warnings: warnings,
    );
  }
}
