// Offline queue for casino table events.
//
// When a WIN/LOSS tap can't reach the server (network blip at the table), the
// event is written to disk and drained later by the "Upload to Web" button.
//
// Per the architecture doc: each item is one JSON file under
// `<app docs>/casino_queue/<id>.json`, written atomically via `<id>.json.tmp`
// then renamed. The id is the event's UTC-microsecond timestamp, so lexical
// filename order == chronological order (drain oldest-first). On startup any
// stray `.tmp` files (partial writes from a crash) are swept.

import 'dart:convert';
import 'dart:io';
import 'package:path_provider/path_provider.dart';

class QueuedEvent {
  const QueuedEvent({
    required this.id,
    required this.sessionId,
    required this.game,
    required this.amount,
    required this.points,
    required this.at,
    this.note,
    this.lastError,
    this.attemptCount = 0,
  });

  final String id;
  final String sessionId;
  final String game;
  final double amount;
  final int points;
  final DateTime at;
  final String? note;
  final String? lastError;
  final int attemptCount;

  Map<String, dynamic> toJson() => {
        'id': id,
        'sessionId': sessionId,
        'game': game,
        'amount': amount,
        'points': points,
        'at': at.toUtc().toIso8601String(),
        if (note != null) 'note': note,
        if (lastError != null) 'lastError': lastError,
        'attemptCount': attemptCount,
      };

  factory QueuedEvent.fromJson(Map<String, dynamic> j) => QueuedEvent(
        id: (j['id'] ?? '').toString(),
        sessionId: (j['sessionId'] ?? '').toString(),
        game: (j['game'] ?? '').toString(),
        amount: (j['amount'] as num?)?.toDouble() ?? 0,
        points: (j['points'] as num?)?.toInt() ?? 0,
        at: DateTime.tryParse((j['at'] ?? '').toString()) ?? DateTime.now().toUtc(),
        note: j['note'] as String?,
        lastError: j['lastError'] as String?,
        attemptCount: (j['attemptCount'] as num?)?.toInt() ?? 0,
      );

  QueuedEvent copyWith({String? lastError, int? attemptCount}) => QueuedEvent(
        id: id,
        sessionId: sessionId,
        game: game,
        amount: amount,
        points: points,
        at: at,
        note: note,
        lastError: lastError ?? this.lastError,
        attemptCount: attemptCount ?? this.attemptCount,
      );
}

class EventQueue {
  EventQueue._(this._dir);

  static const String _subdir = 'casino_queue';
  final Directory _dir;

  static Future<EventQueue> open() async {
    final docs = await getApplicationDocumentsDirectory();
    final dir = Directory('${docs.path}/$_subdir');
    if (!await dir.exists()) {
      await dir.create(recursive: true);
    }
    await for (final entity in dir.list()) {
      if (entity is File && entity.path.endsWith('.json.tmp')) {
        try {
          await entity.delete();
        } catch (_) {}
      }
    }
    return EventQueue._(dir);
  }

  /// Build a queue id that sorts chronologically (UTC microseconds, zero-padded).
  static String newId(DateTime at) =>
      at.toUtc().microsecondsSinceEpoch.toString().padLeft(20, '0');

  Future<List<QueuedEvent>> list() async {
    final files = <File>[];
    await for (final entity in _dir.list()) {
      if (entity is File && entity.path.endsWith('.json') && !entity.path.endsWith('.json.tmp')) {
        files.add(entity);
      }
    }
    files.sort((a, b) => a.path.compareTo(b.path));
    final out = <QueuedEvent>[];
    for (final f in files) {
      try {
        out.add(QueuedEvent.fromJson(jsonDecode(await f.readAsString()) as Map<String, dynamic>));
      } catch (_) {
        // Skip corrupt files; leave them for inspection.
      }
    }
    return out;
  }

  Future<void> add(QueuedEvent ev) async {
    final tmp = File('${_dir.path}/${ev.id}.json.tmp');
    final dst = File('${_dir.path}/${ev.id}.json');
    await tmp.writeAsString(jsonEncode(ev.toJson()), flush: true);
    await tmp.rename(dst.path);
  }

  Future<void> update(QueuedEvent ev) => add(ev);

  Future<void> remove(String id) async {
    final f = File('${_dir.path}/$id.json');
    if (await f.exists()) {
      try {
        await f.delete();
      } catch (_) {}
    }
  }

  Future<int> count() async {
    var n = 0;
    await for (final entity in _dir.list()) {
      if (entity is File && entity.path.endsWith('.json') && !entity.path.endsWith('.json.tmp')) {
        n++;
      }
    }
    return n;
  }
}
