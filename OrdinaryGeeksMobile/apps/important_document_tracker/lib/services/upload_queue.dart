import 'dart:async';
import 'dart:convert';
import 'dart:io';
import 'dart:typed_data';

import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:path/path.dart' as p;
import 'package:path_provider/path_provider.dart';

import 'api_client.dart';

/// Persistent queue of documents the user captured but the server hasn't
/// accepted yet. Lets the app degrade gracefully when offline: the capture
/// flow always queues, then tries to drain immediately. Upload retries
/// happen when the user taps the unified Upload button.
///
/// Storage layout under [getApplicationDocumentsDirectory]:
///   pending_uploads/<uuid>.bin        — raw bytes (NOT pre-encrypted —
///                                       the server encrypts on upload).
///   pending_uploads/<uuid>.json       — small metadata blob.
///
/// Passwords (when the user set one) live in [FlutterSecureStorage] under
/// `important_docs_pending_pw_<uuid>` so they aren't plaintext on the
/// filesystem.
class UploadQueue {
  UploadQueue._();
  static final UploadQueue instance = UploadQueue._();

  static const _secureStoragePrefix = 'important_docs_pending_pw_';
  static const _dirName = 'pending_uploads';

  final _storage = const FlutterSecureStorage();

  Future<Directory> _dir() async {
    final docs = await getApplicationDocumentsDirectory();
    final d = Directory(p.join(docs.path, _dirName));
    if (!await d.exists()) await d.create(recursive: true);
    return d;
  }

  String _newId() {
    // Cheap collision-resistant id — microsecond clock + a 4-byte counter.
    // Not crypto-grade but file collisions need ~10⁹ enqueues/second.
    final stamp = DateTime.now().microsecondsSinceEpoch.toRadixString(36);
    _counter = (_counter + 1) & 0xFFFFFFFF;
    final n = _counter.toRadixString(36).padLeft(4, '0');
    return '$stamp-$n';
  }

  int _counter = 0;

  /// Persists a capture and returns its queue id. Bytes are written
  /// atomically (write-then-rename) so a crash mid-write doesn't leave a
  /// half-readable .bin behind.
  Future<String> enqueue({
    required Uint8List bytes,
    required String fileName,
    required String contentType,
    required String description,
    String? password,
  }) async {
    final dir = await _dir();
    final id = _newId();
    final binPath = p.join(dir.path, '$id.bin');
    final metaPath = p.join(dir.path, '$id.json');

    final tmpBin = File('$binPath.tmp');
    await tmpBin.writeAsBytes(bytes, flush: true);
    await tmpBin.rename(binPath);

    final meta = {
      'fileName': fileName,
      'contentType': contentType,
      'description': description,
      'hasPassword': password != null && password.isNotEmpty,
      'sizeBytes': bytes.length,
      'queuedAt': DateTime.now().toUtc().toIso8601String(),
    };
    final tmpMeta = File('$metaPath.tmp');
    await tmpMeta.writeAsString(jsonEncode(meta), flush: true);
    await tmpMeta.rename(metaPath);

    if (password != null && password.isNotEmpty) {
      await _storage.write(
          key: '$_secureStoragePrefix$id', value: password);
    }
    return id;
  }

  Future<List<PendingUpload>> list() async {
    final dir = await _dir();
    if (!await dir.exists()) return const [];
    final entries = await dir.list().toList();
    final pending = <PendingUpload>[];
    for (final e in entries) {
      if (e is! File) continue;
      if (!e.path.endsWith('.json')) continue;
      final id = p.basenameWithoutExtension(e.path);
      try {
        final m = jsonDecode(await e.readAsString()) as Map<String, dynamic>;
        pending.add(PendingUpload(
          id: id,
          fileName: m['fileName'] as String? ?? 'document',
          contentType:
              m['contentType'] as String? ?? 'application/octet-stream',
          description: m['description'] as String? ?? '',
          hasPassword: m['hasPassword'] as bool? ?? false,
          sizeBytes: (m['sizeBytes'] as num?)?.toInt() ?? 0,
          queuedAt:
              DateTime.tryParse(m['queuedAt'] as String? ?? '')?.toLocal() ??
                  DateTime.now(),
        ));
      } catch (_) {
        // Corrupt manifest — surface as an unknown entry so the user can
        // see something and we can sweep it.
        pending.add(PendingUpload(
          id: id,
          fileName: '(corrupt)',
          contentType: 'application/octet-stream',
          description: '(could not read metadata)',
          hasPassword: false,
          sizeBytes: 0,
          queuedAt: DateTime.now(),
        ));
      }
    }
    pending.sort((a, b) => a.queuedAt.compareTo(b.queuedAt));
    return pending;
  }

  /// Removes the bytes + metadata + secure-storage password for [id]. Safe
  /// to call when any of the three are already missing.
  Future<void> remove(String id) async {
    final dir = await _dir();
    final bin = File(p.join(dir.path, '$id.bin'));
    final meta = File(p.join(dir.path, '$id.json'));
    if (await bin.exists()) await bin.delete();
    if (await meta.exists()) await meta.delete();
    await _storage.delete(key: '$_secureStoragePrefix$id');
  }

  /// Tries to upload every pending document. Stops at the first network
  /// failure to avoid hammering a dead connection, but a subsequent call
  /// resumes from where it left off (failed item still on disk).
  Future<DrainResult> drain(
    DocumentsApi api, {
    void Function(String stage)? onProgress,
  }) async {
    final pending = await list();
    int uploaded = 0;
    int failed = 0;
    final failures = <String>[];

    for (var i = 0; i < pending.length; i++) {
      final item = pending[i];
      onProgress
          ?.call('Uploading ${i + 1}/${pending.length}: ${item.description}');
      try {
        final dir = await _dir();
        final bytes =
            await File(p.join(dir.path, '${item.id}.bin')).readAsBytes();
        final password = item.hasPassword
            ? await _storage.read(key: '$_secureStoragePrefix${item.id}')
            : null;
        await api.upload(
          bytes: bytes,
          fileName: item.fileName,
          contentType: item.contentType,
          description: item.description,
          password: password,
        );
        await remove(item.id);
        uploaded++;
      } catch (e) {
        failed++;
        failures.add('${item.description}: $e');
        // Don't blow through the rest of the queue if we look offline.
        if (_looksLikeNetwork(e)) break;
      }
    }

    return DrainResult(
      uploaded: uploaded,
      failed: failed,
      failures: failures,
    );
  }

  bool _looksLikeNetwork(Object e) {
    final s = e.toString().toLowerCase();
    return s.contains('socketexception') ||
        s.contains('handshake') ||
        s.contains('failed host lookup') ||
        s.contains('connection');
  }
}

class PendingUpload {
  PendingUpload({
    required this.id,
    required this.fileName,
    required this.contentType,
    required this.description,
    required this.hasPassword,
    required this.sizeBytes,
    required this.queuedAt,
  });

  final String id;
  final String fileName;
  final String contentType;
  final String description;
  final bool hasPassword;
  final int sizeBytes;
  final DateTime queuedAt;
}

class DrainResult {
  DrainResult({
    required this.uploaded,
    required this.failed,
    required this.failures,
  });

  final int uploaded;
  final int failed;
  final List<String> failures;
}
