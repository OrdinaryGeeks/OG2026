import 'dart:async';
import 'dart:convert';
import 'dart:io';

import 'package:path_provider/path_provider.dart';

import '../api_client.dart';

/// What kind of work a [PendingAction] represents. The single-queue
/// design lets bookings and reviews share retry/drain logic instead of
/// duplicating two parallel implementations.
enum PendingActionKind { booking, reviewCreate, reviewUpdate }

PendingActionKind _kindFromString(String s) {
  switch (s) {
    case 'reviewCreate':
      return PendingActionKind.reviewCreate;
    case 'reviewUpdate':
      return PendingActionKind.reviewUpdate;
    case 'booking':
    default:
      return PendingActionKind.booking;
  }
}

String _kindToString(PendingActionKind k) {
  switch (k) {
    case PendingActionKind.booking:
      return 'booking';
    case PendingActionKind.reviewCreate:
      return 'reviewCreate';
    case PendingActionKind.reviewUpdate:
      return 'reviewUpdate';
  }
}

/// Persistent queue of online writes the user attempted but the server
/// hasn't accepted yet. Bookings and reviews share the same queue so
/// users see a single "Pending" count and one Upload tap drains both.
///
/// Storage: `<app docs>/atelier_pending/<id>.json`. One file per entry
/// (atomic write-then-rename so a crash mid-write doesn't leave a
/// half-readable file) matching the pattern used in PriceProof and the
/// other apps.
class PendingActionQueue {
  PendingActionQueue._();
  static final PendingActionQueue instance = PendingActionQueue._();

  static const _dirName = 'atelier_pending';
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

  Future<String> enqueue(PendingAction a) async {
    final dir = await _dir();
    final id = a.id.isEmpty ? _newId() : a.id;
    final path = '${dir.path}/$id.json';
    final tmp = File('$path.tmp');
    await tmp.writeAsString(jsonEncode(a.copyWith(id: id).toJson()),
        flush: true);
    await tmp.rename(path);
    return id;
  }

  Future<List<PendingAction>> list() async {
    final dir = await _dir();
    if (!await dir.exists()) return const [];
    final entries = await dir.list().toList();
    final out = <PendingAction>[];
    for (final e in entries) {
      if (e is! File || !e.path.endsWith('.json')) continue;
      try {
        final m = jsonDecode(await e.readAsString()) as Map<String, dynamic>;
        out.add(PendingAction.fromJson(m));
      } catch (_) {
        // Leave corrupt entries on disk for a future sweep.
      }
    }
    out.sort((a, b) => a.queuedAt.compareTo(b.queuedAt));
    return out;
  }

  /// Counts pending entries by kind. Lets the upload sheet show separate
  /// "Bookings (N)" / "Reviews (N)" sections.
  Future<Map<PendingActionKind, int>> countsByKind() async {
    final all = await list();
    final out = {
      PendingActionKind.booking: 0,
      PendingActionKind.reviewCreate: 0,
      PendingActionKind.reviewUpdate: 0,
    };
    for (final a in all) {
      out[a.kind] = (out[a.kind] ?? 0) + 1;
    }
    return out;
  }

  Future<void> remove(String id) async {
    final dir = await _dir();
    final f = File('${dir.path}/$id.json');
    if (await f.exists()) await f.delete();
  }

  /// Walks pending actions oldest-first, replaying each through
  /// [AtelierApi]. Only acts on entries whose kind is in [kinds] so the
  /// upload sheet can selectively drain "just reviews" etc.
  ///
  /// Stops on the first network-looking failure so a flat connection
  /// doesn't burn through the queue spamming retries.
  Future<DrainResult> drain(
    AtelierApi api, {
    Set<PendingActionKind> kinds = const {
      PendingActionKind.booking,
      PendingActionKind.reviewCreate,
      PendingActionKind.reviewUpdate,
    },
    void Function(String stage)? onProgress,
  }) async {
    final pending = (await list())
        .where((a) => kinds.contains(a.kind))
        .toList(growable: false);
    int submitted = 0;
    int failed = 0;
    final failures = <String>[];

    for (var i = 0; i < pending.length; i++) {
      final a = pending[i];
      onProgress?.call('Submitting ${i + 1}/${pending.length}');
      try {
        switch (a.kind) {
          case PendingActionKind.booking:
            await api.createBooking(
              vendorId: a.vendorId!,
              serviceId: a.serviceId!,
              startsAtUtc: a.startsAtUtc!,
              clientNote: a.clientNote,
            );
          case PendingActionKind.reviewCreate:
            await api.createReview(
              bookingId: a.bookingId!,
              rating: a.rating!,
              body: a.body,
            );
          case PendingActionKind.reviewUpdate:
            await api.updateReview(
              id: a.reviewId!,
              rating: a.rating!,
              body: a.body,
            );
        }
        await remove(a.id);
        submitted++;
      } catch (e) {
        failed++;
        failures.add('${_kindToString(a.kind)} @ '
            '${a.queuedAt.toLocal().toIso8601String()}: $e');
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

/// One queued write. Fields are all nullable because each [PendingActionKind]
/// uses a different subset; the alternative — three subclass types per kind
/// — multiplies the JSON I/O surface for marginal type safety in a class
/// the user never touches directly.
class PendingAction {
  PendingAction({
    required this.id,
    required this.kind,
    required this.queuedAt,
    this.vendorId,
    this.serviceId,
    this.startsAtUtc,
    this.clientNote,
    this.bookingId,
    this.reviewId,
    this.rating,
    this.body,
  });

  final String id;
  final PendingActionKind kind;
  final DateTime queuedAt;

  // booking fields
  final String? vendorId;
  final String? serviceId;
  final DateTime? startsAtUtc;
  final String? clientNote;

  // review fields
  final String? bookingId; // for create
  final String? reviewId; // for update
  final int? rating;
  final String? body;

  PendingAction copyWith({String? id}) => PendingAction(
        id: id ?? this.id,
        kind: kind,
        queuedAt: queuedAt,
        vendorId: vendorId,
        serviceId: serviceId,
        startsAtUtc: startsAtUtc,
        clientNote: clientNote,
        bookingId: bookingId,
        reviewId: reviewId,
        rating: rating,
        body: body,
      );

  Map<String, dynamic> toJson() => {
        'id': id,
        'kind': _kindToString(kind),
        'queuedAt': queuedAt.toUtc().toIso8601String(),
        if (vendorId != null) 'vendorId': vendorId,
        if (serviceId != null) 'serviceId': serviceId,
        if (startsAtUtc != null)
          'startsAtUtc': startsAtUtc!.toUtc().toIso8601String(),
        if (clientNote != null) 'clientNote': clientNote,
        if (bookingId != null) 'bookingId': bookingId,
        if (reviewId != null) 'reviewId': reviewId,
        if (rating != null) 'rating': rating,
        if (body != null) 'body': body,
      };

  factory PendingAction.fromJson(Map<String, dynamic> j) => PendingAction(
        id: (j['id'] as String?) ?? '',
        kind: _kindFromString((j['kind'] as String?) ?? 'booking'),
        queuedAt:
            DateTime.tryParse(j['queuedAt'] as String? ?? '')?.toLocal() ??
                DateTime.now(),
        vendorId: j['vendorId'] as String?,
        serviceId: j['serviceId'] as String?,
        startsAtUtc:
            DateTime.tryParse(j['startsAtUtc'] as String? ?? '')?.toUtc(),
        clientNote: j['clientNote'] as String?,
        bookingId: j['bookingId'] as String?,
        reviewId: j['reviewId'] as String?,
        rating: (j['rating'] as num?)?.toInt(),
        body: j['body'] as String?,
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
