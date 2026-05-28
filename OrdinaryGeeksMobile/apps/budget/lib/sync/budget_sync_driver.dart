// BudgetSyncDriver
//
// Drives two-way cloud sync for the Budget section against the same canonical
// snapshot the web client uses:
//
//   upload()   — encrypt the device's state and PUT it to /api/budget/data,
//                replacing the cloud copy (guarded by a revision check).
//   download() — GET /api/budget/data, decrypt it, and replace local data.
//
// upload() is the `SyncDriver` contract method the shared `UploadButton` runs
// through the `SyncEngine`. download() is Budget-specific (the shared interface
// is upload-only) and is invoked directly by the shell's download action.
//
// The user's encryption password is NOT stored in secure storage — per the
// architecture decision, the UI prompts for it on every transfer. Since the
// shared `SyncDriver.upload` signature has no BuildContext, the host injects a
// [promptPassword] callback (see `BudgetShell`) that shows the dialog.

import 'dart:typed_data';
import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import '../api/budget_api.dart';
import '../store/budget_store.dart';
import 'crypto.dart';
import 'state_transfer.dart';

class BudgetSyncDriver implements SyncDriver {
  BudgetSyncDriver({
    required this.store,
    required this.api,
    required this.promptPassword,
  });

  final BudgetStore store;
  final BudgetApi   api;

  /// Asks the user for their encryption password. Returns null/empty when the
  /// user cancels. Injected by the host so the driver carries no UI of its own.
  final Future<String?> Function() promptPassword;

  static const String _sectionId = 'snapshot';

  @override
  String get label => 'Budget';

  @override
  Future<List<SyncSection>> sections() async {
    final itemCount = store.incomes.length +
        store.bills.length +
        store.expenses.length +
        store.accountability.length;
    return [
      SyncSection(
        id: _sectionId,
        label: 'Budget snapshot',
        description: 'Encrypts your whole budget on this device and saves it to '
            'the cloud, replacing the cloud copy.',
        estimatedCount: itemCount,
      ),
    ];
  }

  /// Encrypt the current snapshot and save it to the cloud (PUT /data). Uses the
  /// last-seen revision for optimistic concurrency; a 409 means the cloud is
  /// newer and the user should download first.
  @override
  Future<DriverReport> upload(
      Set<String> selectedSectionIds, SyncProgress onProgress) async {
    if (!selectedSectionIds.contains(_sectionId)) {
      return DriverReport(itemsUploaded: 0, summary: 'Nothing selected');
    }

    onProgress('waiting for password');
    final password = await promptPassword();
    if (password == null || password.isEmpty) {
      throw StateError('Upload cancelled — no password entered.');
    }

    onProgress('encrypting snapshot');
    final snapshot = store.toSnapshot();
    final Uint8List blob;
    try {
      blob = await encryptWithPassword(snapshot.toJsonString(), password);
    } catch (e) {
      throw StateError('Encryption failed: $e');
    }

    onProgress('uploading');
    final SavedSnapshot saved;
    try {
      saved = await api.saveSnapshot(
        payloadBase64:    bytesToBase64(blob),
        schemaVersion:    1,
        expectedRevision: store.cloudRevision,
      );
    } on BudgetApiException catch (e) {
      throw StateError(e.message);
    } catch (_) {
      throw StateError('Could not reach the server — check your connection and try again.');
    }

    await store.setCloudRevision(saved.revision);
    return DriverReport(itemsUploaded: 1, summary: 'Saved to cloud');
  }

  /// Pull the cloud snapshot, decrypt it with the user's password, and replace
  /// local data. Returns a result describing what happened (including the
  /// "nothing in the cloud yet" case, which is not an error).
  Future<BudgetDownloadResult> download(SyncProgress onProgress) async {
    onProgress('waiting for password');
    final password = await promptPassword();
    if (password == null || password.isEmpty) {
      throw StateError('Download cancelled — no password entered.');
    }

    onProgress('fetching from cloud');
    final LoadedSnapshot? loaded;
    try {
      loaded = await api.loadSnapshot();
    } on BudgetApiException catch (e) {
      throw StateError(e.message);
    } catch (_) {
      throw StateError('Could not reach the server — check your connection and try again.');
    }

    if (loaded == null) {
      return const BudgetDownloadResult(loaded: false, message: 'No cloud data saved for this account yet.');
    }

    onProgress('decrypting');
    final String json;
    try {
      json = await decryptWithPassword(base64ToBytes(loaded.payloadBase64), password);
    } on FormatException {
      throw StateError('Wrong password — could not decrypt the cloud data.');
    }

    final AppStateSnapshot snap;
    try {
      snap = AppStateSnapshot.fromJsonString(json);
    } catch (e) {
      throw StateError('Cloud data is in an unexpected format: $e');
    }

    onProgress('applying');
    await store.applySnapshot(snap);
    await store.setCloudRevision(loaded.revision);

    return BudgetDownloadResult(
      loaded: true,
      message: 'Loaded from cloud (saved ${_friendly(loaded.updatedAt)}).',
    );
  }

  static String _friendly(DateTime utc) {
    final l = utc.toLocal();
    String two(int n) => n.toString().padLeft(2, '0');
    return '${l.year}-${two(l.month)}-${two(l.day)} ${two(l.hour)}:${two(l.minute)}';
  }
}

/// Outcome of [BudgetSyncDriver.download].
class BudgetDownloadResult {
  const BudgetDownloadResult({required this.loaded, required this.message});

  /// True when a cloud snapshot was found and applied; false when the account
  /// had nothing stored yet (local data left untouched).
  final bool loaded;
  final String message;
}

/// Default password dialog. Replace by setting [passwordDialogBuilder] before
/// the first transfer if the host app wants its own styling.
typedef PasswordDialogBuilder = Future<String?> Function(BuildContext context);

PasswordDialogBuilder passwordDialogBuilder = _defaultPasswordDialog;

Future<String?> showPasswordDialog(BuildContext context) =>
    passwordDialogBuilder(context);

Future<String?> _defaultPasswordDialog(BuildContext context) {
  final ctrl = TextEditingController();
  return showDialog<String>(
    context: context,
    barrierDismissible: false,
    builder: (ctx) => AlertDialog(
      title: const Text('Encryption password'),
      content: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const Text(
            'Your data is encrypted before it leaves this device. '
            'Enter the same password you use on the web — without it, '
            'the snapshot is unreadable to anyone, including us.',
            style: TextStyle(fontSize: 13),
          ),
          const SizedBox(height: 16),
          TextField(
            controller: ctrl,
            obscureText: true,
            autofocus: true,
            decoration: const InputDecoration(
              labelText: 'Password',
              border: OutlineInputBorder(),
            ),
            onSubmitted: (v) => Navigator.of(ctx).pop(v),
          ),
        ],
      ),
      actions: [
        TextButton(
            onPressed: () => Navigator.of(ctx).pop(null),
            child: const Text('Cancel')),
        FilledButton(
            onPressed: () => Navigator.of(ctx).pop(ctrl.text),
            child: const Text('OK')),
      ],
    ),
  );
}
