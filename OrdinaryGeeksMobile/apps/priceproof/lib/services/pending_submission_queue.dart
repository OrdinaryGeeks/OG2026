import 'dart:async';
import 'dart:convert';
import 'dart:io';

import 'package:path_provider/path_provider.dart';

import '../models/models.dart';
import 'api_client.dart';
import 'local_photo_store.dart';

/// Persistent queue of price submissions the user filled out but the
/// server hasn't accepted yet. Keeps the form data on disk so a submission
/// captured offline (or one that hit a transient server error) isn't lost
/// when the user navigates away or kills the app.
///
/// Storage layout under [getApplicationDocumentsDirectory]:
///   pending_submissions/<id>.json
///
/// The photo itself stays in [LocalPhotoStore] and is referenced by the
/// `localPhotoRef` UUID — no need to duplicate the bytes here.
class PendingSubmissionQueue {
  PendingSubmissionQueue._();
  static final PendingSubmissionQueue instance = PendingSubmissionQueue._();

  static const _dirName = 'pending_submissions';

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

  int _counter = 0;

  Future<String> enqueue(PendingSubmission s) async {
    final dir = await _dir();
    final id = s.id.isEmpty ? _newId() : s.id;
    final path = '${dir.path}/$id.json';
    final tmp = File('$path.tmp');
    await tmp.writeAsString(jsonEncode(s.copyWith(id: id).toJson()),
        flush: true);
    await tmp.rename(path);
    return id;
  }

  Future<List<PendingSubmission>> list() async {
    final dir = await _dir();
    if (!await dir.exists()) return const [];
    final entries = await dir.list().toList();
    final out = <PendingSubmission>[];
    for (final e in entries) {
      if (e is! File || !e.path.endsWith('.json')) continue;
      try {
        final m = jsonDecode(await e.readAsString()) as Map<String, dynamic>;
        out.add(PendingSubmission.fromJson(m));
      } catch (_) {
        // Corrupt entry — leave it on disk so a sweep can pick it up,
        // but skip it for now.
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

  /// Walks each pending submission: find/create the item, upload the photo
  /// if the user opted in, then post the price entry. Stops on the first
  /// network-looking failure so a flat connection doesn't burn through
  /// the queue spamming retries.
  Future<DrainResult> drain(
    ApiClient api, {
    void Function(String stage)? onProgress,
  }) async {
    final pending = await list();
    int submitted = 0;
    int failed = 0;
    final failures = <String>[];

    for (var i = 0; i < pending.length; i++) {
      final s = pending[i];
      onProgress?.call(
          'Submitting ${i + 1}/${pending.length}: ${s.itemName}');
      try {
        // 1. Find or create item by canonical name.
        final search = await api.searchItems(q: s.itemName);
        ItemResponse item;
        ItemResponse? existing;
        for (final m in search) {
          if (m.canonicalName.toLowerCase() == s.itemName.toLowerCase()) {
            existing = m;
            break;
          }
        }
        if (existing != null) {
          item = existing;
        } else {
          item = await api.createItem(CreateItemRequest(
            canonicalName: s.itemName,
            brand: s.brand,
            barcode: s.scannedBarcode,
          ));
        }

        // 2. Upload the photo if the user opted to share publicly.
        String? publicUrl;
        if (s.sharePhotoPublicly && s.localPhotoRef != null) {
          final photoFile = await LocalPhotoStore.resolve(s.localPhotoRef!);
          if (photoFile != null) {
            publicUrl = await api.uploadPhoto(item.itemId, photoFile);
          }
        }

        // 3. Submit the price entry.
        await api.submitPrice(
          item.itemId,
          CreatePriceEntryRequest(
            price: s.price,
            originalPrice: s.originalPrice,
            isAdvertisedSale: s.isAdvertisedSale,
            saleLabel: s.saleLabel,
            observedAt: s.observedAt,
            localPhotoRef: s.localPhotoRef,
            photoUrl: publicUrl,
            photoIsPublic: publicUrl != null,
            source: SourceDto(
              retailerName: s.retailerName,
              sourceType: s.sourceType,
              url: s.url,
              latitude: s.latitude,
              longitude: s.longitude,
            ),
          ),
        );

        await remove(s.id);
        submitted++;
      } catch (e) {
        failed++;
        failures.add('${s.itemName}: $e');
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

/// One pending price-tag submission, serialised verbatim so a restart
/// after a crash can still walk it through to the server.
class PendingSubmission {
  PendingSubmission({
    required this.id,
    required this.itemName,
    required this.retailerName,
    required this.price,
    required this.observedAt,
    required this.queuedAt,
    this.brand,
    this.url,
    this.sourceType = SourceType.physical,
    this.originalPrice,
    this.isAdvertisedSale = false,
    this.saleLabel,
    this.scannedBarcode,
    this.localPhotoRef,
    this.sharePhotoPublicly = false,
    this.latitude,
    this.longitude,
  });

  final String id;
  final String itemName;
  final String? brand;
  final String retailerName;
  final String? url;
  final SourceType sourceType;
  final double price;
  final double? originalPrice;
  final bool isAdvertisedSale;
  final String? saleLabel;
  final String? scannedBarcode;

  /// UUID into [LocalPhotoStore]. The photo file is NOT duplicated here.
  final String? localPhotoRef;
  final bool sharePhotoPublicly;

  final double? latitude;
  final double? longitude;
  final DateTime observedAt;
  final DateTime queuedAt;

  PendingSubmission copyWith({String? id}) => PendingSubmission(
        id: id ?? this.id,
        itemName: itemName,
        retailerName: retailerName,
        price: price,
        observedAt: observedAt,
        queuedAt: queuedAt,
        brand: brand,
        url: url,
        sourceType: sourceType,
        originalPrice: originalPrice,
        isAdvertisedSale: isAdvertisedSale,
        saleLabel: saleLabel,
        scannedBarcode: scannedBarcode,
        localPhotoRef: localPhotoRef,
        sharePhotoPublicly: sharePhotoPublicly,
        latitude: latitude,
        longitude: longitude,
      );

  Map<String, dynamic> toJson() => {
        'id': id,
        'itemName': itemName,
        'brand': brand,
        'retailerName': retailerName,
        'url': url,
        'sourceType': sourceType == SourceType.online ? 'online' : 'physical',
        'price': price,
        'originalPrice': originalPrice,
        'isAdvertisedSale': isAdvertisedSale,
        'saleLabel': saleLabel,
        'scannedBarcode': scannedBarcode,
        'localPhotoRef': localPhotoRef,
        'sharePhotoPublicly': sharePhotoPublicly,
        'latitude': latitude,
        'longitude': longitude,
        'observedAt': observedAt.toUtc().toIso8601String(),
        'queuedAt': queuedAt.toUtc().toIso8601String(),
      };

  factory PendingSubmission.fromJson(Map<String, dynamic> j) =>
      PendingSubmission(
        id: (j['id'] as String?) ?? '',
        itemName: (j['itemName'] as String?) ?? '',
        brand: j['brand'] as String?,
        retailerName: (j['retailerName'] as String?) ?? '',
        url: j['url'] as String?,
        sourceType:
            (j['sourceType'] as String?) == 'online'
                ? SourceType.online
                : SourceType.physical,
        price: (j['price'] as num?)?.toDouble() ?? 0,
        originalPrice: (j['originalPrice'] as num?)?.toDouble(),
        isAdvertisedSale: j['isAdvertisedSale'] as bool? ?? false,
        saleLabel: j['saleLabel'] as String?,
        scannedBarcode: j['scannedBarcode'] as String?,
        localPhotoRef: j['localPhotoRef'] as String?,
        sharePhotoPublicly: j['sharePhotoPublicly'] as bool? ?? false,
        latitude: (j['latitude'] as num?)?.toDouble(),
        longitude: (j['longitude'] as num?)?.toDouble(),
        observedAt:
            DateTime.tryParse(j['observedAt'] as String? ?? '')?.toLocal() ??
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
