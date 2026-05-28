import 'dart:async';
import 'dart:convert';
import 'dart:io';

import 'package:path_provider/path_provider.dart';

import 'api_service.dart';

/// Persistent queue of check-ins captured but not yet accepted by the
/// server. Lets check-ins survive a no-signal moment in the field — the
/// user keeps capturing, and the next time they hit the Upload button
/// (or come back to the home screen and tap it) the queue drains in
/// timestamp order.
///
/// Storage: `<app docs>/pending_checkins/<id>.json` per entry. JSON is
/// small so we keep one file per entry for atomicity, mirroring the same
/// pattern used in PriceProof and ImportantDocs.
class PendingCheckInQueue {
  PendingCheckInQueue._();
  static final PendingCheckInQueue instance = PendingCheckInQueue._();

  static const _dirName = 'pending_checkins';
  int _counter = 0;

  Future<Directory> _dir() async {
    final docs = await getApplicationDocumentsDirectory();
    final d = Directory('${docs.path}/$_dirName');
    if (!await d.exists()) await d.create(recursive: true);
    return d;
  }

  String _newId() {
    final stamp = DateTime.now().microsecondsSinceEpoch.toRadixString(36);
    _counter = (_counter + 1) & 0xFFFFFFFF;
    return '$stamp-${_counter.toRadixString(36).padLeft(4, '0')}';
  }

  Future<String> enqueue(PendingCheckIn c) async {
    final dir = await _dir();
    final id = c.id.isEmpty ? _newId() : c.id;
    final path = '${dir.path}/$id.json';
    final tmp = File('$path.tmp');
    await tmp.writeAsString(jsonEncode(c.copyWith(id: id).toJson()),
        flush: true);
    await tmp.rename(path);
    return id;
  }

  Future<List<PendingCheckIn>> list() async {
    final dir = await _dir();
    if (!await dir.exists()) return const [];
    final entries = await dir.list().toList();
    final out = <PendingCheckIn>[];
    for (final e in entries) {
      if (e is! File || !e.path.endsWith('.json')) continue;
      try {
        final m = jsonDecode(await e.readAsString()) as Map<String, dynamic>;
        out.add(PendingCheckIn.fromJson(m));
      } catch (_) {
        // Skip corrupt entries; leave on disk so a sweep can pick them up.
      }
    }
    out.sort((a, b) => a.queuedAt.compareTo(b.queuedAt));
    return out;
  }

  Future<void> remove(String id) async {
    final dir = await _dir();
    final f = File('${dir.path}/$id.json');
    if (await f.exists()) await f.delete();
  }

  Future<DrainResult> drain(
    ApiService api, {
    void Function(String stage)? onProgress,
  }) async {
    final pending = await list();
    int submitted = 0;
    int failed = 0;
    final failures = <String>[];

    for (var i = 0; i < pending.length; i++) {
      final c = pending[i];
      onProgress?.call('Submitting ${i + 1}/${pending.length}');
      try {
        await api.createCheckIn(
          groupId: c.groupId,
          latitude: c.latitude,
          longitude: c.longitude,
          notes: c.notes,
        );
        await remove(c.id);
        submitted++;
      } catch (e) {
        failed++;
        failures.add('${c.capturedAt.toIso8601String()}: $e');
        if (_looksLikeNetwork(e)) break;
      }
    }

    return DrainResult(
        submitted: submitted, failed: failed, failures: failures);
  }

  bool _looksLikeNetwork(Object e) {
    final s = e.toString().toLowerCase();
    return s.contains('socketexception') ||
        s.contains('handshake') ||
        s.contains('failed host lookup') ||
        s.contains('connection');
  }
}

class PendingCheckIn {
  PendingCheckIn({
    required this.id,
    required this.latitude,
    required this.longitude,
    required this.notes,
    required this.capturedAt,
    required this.queuedAt,
    this.groupId,
  });

  final String id;
  final String? groupId;
  final double latitude;
  final double longitude;
  final String notes;
  final DateTime capturedAt;
  final DateTime queuedAt;

  PendingCheckIn copyWith({String? id}) => PendingCheckIn(
        id: id ?? this.id,
        latitude: latitude,
        longitude: longitude,
        notes: notes,
        capturedAt: capturedAt,
        queuedAt: queuedAt,
        groupId: groupId,
      );

  Map<String, dynamic> toJson() => {
        'id': id,
        'groupId': groupId,
        'latitude': latitude,
        'longitude': longitude,
        'notes': notes,
        'capturedAt': capturedAt.toUtc().toIso8601String(),
        'queuedAt': queuedAt.toUtc().toIso8601String(),
      };

  factory PendingCheckIn.fromJson(Map<String, dynamic> j) => PendingCheckIn(
        id: (j['id'] as String?) ?? '',
        groupId: j['groupId'] as String?,
        latitude: (j['latitude'] as num?)?.toDouble() ?? 0,
        longitude: (j['longitude'] as num?)?.toDouble() ?? 0,
        notes: (j['notes'] as String?) ?? '',
        capturedAt:
            DateTime.tryParse(j['capturedAt'] as String? ?? '')?.toLocal() ??
                DateTime.now(),
        queuedAt:
            DateTime.tryParse(j['queuedAt'] as String? ?? '')?.toLocal() ??
                DateTime.now(),
      );
}

class DrainResult {
  DrainResult(
      {required this.submitted,
      required this.failed,
      required this.failures});
  final int submitted;
  final int failed;
  final List<String> failures;
}
