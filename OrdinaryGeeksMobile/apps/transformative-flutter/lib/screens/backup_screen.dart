import 'dart:convert';
import 'dart:io';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:intl/intl.dart';
import 'package:path/path.dart' as p;
import 'package:path_provider/path_provider.dart';
import 'package:provider/provider.dart';

import '../providers/app_provider.dart';
import '../services/api_service.dart';
import '../services/backup_service.dart';

/// Local + cloud backup/restore screen.
///
/// **Local backup** writes a JSON file to the app's documents directory
/// and shows the path so the user can grab it via the file manager / a
/// connected computer / cloud storage.
///
/// **Cloud backup** (when signed in) talks to the .NET API's
/// /api/backup/export and /api/backup/import endpoints. The same JSON
/// shape is used everywhere, so files exchange seamlessly with the
/// React web app.
class BackupScreen extends StatefulWidget {
  const BackupScreen({super.key});

  @override
  State<BackupScreen> createState() => _BackupScreenState();
}

class _BackupScreenState extends State<BackupScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabs = TabController(length: 2, vsync: this);

  bool _busy = false;
  String? _stage;
  String? _error;
  String? _success;

  // Last exported file path, shown after a successful local export.
  String? _lastExportPath;

  // Import preview / state
  Map<String, dynamic>? _previewBackup;
  bool _overwriteExisting = true;
  bool _replaceAll = false;
  final TextEditingController _importJsonCtrl = TextEditingController();

  @override
  void dispose() {
    _tabs.dispose();
    _importJsonCtrl.dispose();
    super.dispose();
  }

  // ── Local actions ────────────────────────────────────────────────────────

  Future<void> _exportLocal() async {
    setState(() {
      _busy = true;
      _stage = 'Building backup…';
      _error = null;
      _success = null;
      _lastExportPath = null;
    });
    try {
      final auth = ApiService.instance.auth;
      final json = await BackupService.instance.buildBackupJson(
        userEmail: auth?.email,
        userDisplayName: auth?.displayName,
        userId: auth?.userId,
      );
      final dir = await getApplicationDocumentsDirectory();
      final stamp = DateFormat('yyyyMMdd-HHmm').format(DateTime.now());
      final filename = 'transformativelife-backup-$stamp.json';
      final file = File(p.join(dir.path, filename));
      await file.writeAsString(json);
      setState(() {
        _success = 'Backup written.';
        _lastExportPath = file.path;
      });
    } catch (e) {
      setState(() => _error = 'Export failed: $e');
    } finally {
      if (mounted) {
        setState(() {
          _busy = false;
          _stage = null;
        });
      }
    }
  }

  Future<void> _importFromText() async {
    final text = _importJsonCtrl.text.trim();
    if (text.isEmpty) {
      setState(() => _error = 'Paste a backup JSON first.');
      return;
    }
    Map<String, dynamic> parsed;
    try {
      final raw = jsonDecode(text);
      if (raw is! Map<String, dynamic> || raw['foodItems'] is! List) {
        throw const FormatException('Not a valid backup JSON');
      }
      parsed = raw;
    } catch (e) {
      setState(() => _error = 'Could not parse: $e');
      return;
    }
    setState(() => _previewBackup = parsed);
  }

  Future<void> _runImport() async {
    final backup = _previewBackup;
    if (backup == null) return;
    if (_replaceAll) {
      final go = await showDialog<bool>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: const Text('Replace ALL local data?'),
          content: const Text(
              'This will permanently delete every food, meal, and workout '
              'currently stored on this device, then load the backup. '
              'This cannot be undone.'),
          actions: [
            TextButton(
                onPressed: () => Navigator.pop(ctx, false),
                child: const Text('Cancel')),
            FilledButton(
              style: FilledButton.styleFrom(
                  backgroundColor:
                      Theme.of(context).colorScheme.error,
                  foregroundColor:
                      Theme.of(context).colorScheme.onError),
              onPressed: () => Navigator.pop(ctx, true),
              child: const Text('Replace'),
            ),
          ],
        ),
      );
      if (go != true) return;
    }
    setState(() {
      _busy = true;
      _stage = 'Importing…';
      _error = null;
      _success = null;
    });
    try {
      final summary = await BackupService.instance.importFromMap(
        backup,
        overwriteExisting: _overwriteExisting,
        replaceAll: _replaceAll,
      );
      if (mounted) await context.read<AppProvider>().reload();
      if (!mounted) return;
      setState(() {
        _success =
            'Imported ${summary.foodItems} foods, ${summary.workoutSessions} '
            'sessions, ${summary.exercises} exercises, ${summary.meals} meals.'
            '${summary.skipped > 0 ? " (${summary.skipped} skipped)" : ""}';
        _previewBackup = null;
        _importJsonCtrl.clear();
      });
    } catch (e) {
      setState(() => _error = 'Import failed: $e');
    } finally {
      if (mounted) {
        setState(() {
          _busy = false;
          _stage = null;
        });
      }
    }
  }

  // ── Cloud actions ────────────────────────────────────────────────────────

  /// Pulls the signed-in user's cloud backup and loads it straight into the
  /// import preview, so a restore takes one tap instead of save-file +
  /// copy-paste. The user still picks the conflict options and confirms.
  Future<void> _downloadCloudForRestore() async {
    final api = ApiService.instance;
    if (!api.isLoggedIn) {
      setState(() => _error = 'Sign in on the Cloud Sync screen first.');
      return;
    }
    setState(() {
      _busy = true;
      _stage = 'Downloading from cloud…';
      _error = null;
      _success = null;
      _previewBackup = null;
    });
    try {
      final res = await api.exportBackup();
      if (!res.success || res.data == null) {
        throw Exception(res.error ?? 'Download failed');
      }
      final raw = jsonDecode(res.data!);
      if (raw is! Map<String, dynamic> || raw['foodItems'] is! List) {
        throw const FormatException('Cloud returned an unexpected format');
      }
      setState(() {
        _importJsonCtrl.text = res.data!;
        _previewBackup = raw;
      });
    } catch (e) {
      setState(() => _error = 'Cloud download failed: $e');
    } finally {
      if (mounted) {
        setState(() {
          _busy = false;
          _stage = null;
        });
      }
    }
  }

  Future<void> _exportCloud() async {
    final api = ApiService.instance;
    if (!api.isLoggedIn) {
      setState(() => _error = 'Sign in on the Cloud Sync screen first.');
      return;
    }
    setState(() {
      _busy = true;
      _stage = 'Downloading from cloud…';
      _error = null;
      _success = null;
      _lastExportPath = null;
    });
    try {
      final res = await api.exportBackup();
      if (!res.success || res.data == null) {
        throw Exception(res.error ?? 'Export failed');
      }
      final dir = await getApplicationDocumentsDirectory();
      final stamp = DateFormat('yyyyMMdd-HHmm').format(DateTime.now());
      final filename = 'tlife-cloud-$stamp.json';
      final file = File(p.join(dir.path, filename));
      await file.writeAsString(res.data!);
      setState(() {
        _success = 'Cloud backup downloaded.';
        _lastExportPath = file.path;
      });
    } catch (e) {
      setState(() => _error = 'Cloud export failed: $e');
    } finally {
      if (mounted) {
        setState(() {
          _busy = false;
          _stage = null;
        });
      }
    }
  }

  Future<void> _importToCloud() async {
    final backup = _previewBackup;
    if (backup == null) return;
    final api = ApiService.instance;
    if (!api.isLoggedIn) {
      setState(() => _error = 'Sign in on the Cloud Sync screen first.');
      return;
    }
    setState(() {
      _busy = true;
      _stage = 'Uploading to cloud…';
      _error = null;
      _success = null;
    });
    try {
      final res = await api.importBackup(
        backup,
        overwriteExisting: _overwriteExisting,
        replaceAll: _replaceAll,
      );
      if (!res.success || res.data == null) {
        throw Exception(res.error ?? 'Import failed');
      }
      final r = res.data!;
      setState(() {
        _success =
            'Cloud import: ${r.foodItemsImported} foods, '
            '${r.workoutSessionsImported} sessions, '
            '${r.exercisesImported} exercises, ${r.mealsImported} meals.';
      });
    } catch (e) {
      setState(() => _error = 'Cloud import failed: $e');
    } finally {
      if (mounted) {
        setState(() {
          _busy = false;
          _stage = null;
        });
      }
    }
  }

  // ── UI ───────────────────────────────────────────────────────────────────

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Backup / Restore'),
        bottom: TabBar(
          controller: _tabs,
          tabs: const [
            Tab(icon: Icon(Icons.upload_file), text: 'Export'),
            Tab(icon: Icon(Icons.download), text: 'Import'),
          ],
        ),
      ),
      body: TabBarView(
        controller: _tabs,
        children: [_buildExport(), _buildImport()],
      ),
    );
  }

  Widget _buildExport() {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        _intro(
          'Export creates a single JSON file containing every food, meal, '
          'workout session, and exercise on this device. The same file '
          'format is used by the web app, so backups are interchangeable.',
        ),
        const SizedBox(height: 12),
        FilledButton.icon(
          onPressed: _busy ? null : _exportLocal,
          icon: const Icon(Icons.save),
          label: const Text('Save Local Backup File'),
          style: FilledButton.styleFrom(
              minimumSize: const Size(double.infinity, 48)),
        ),
        const SizedBox(height: 8),
        OutlinedButton.icon(
          onPressed: _busy ? null : _exportCloud,
          icon: const Icon(Icons.cloud_download),
          label: const Text('Download Cloud Backup'),
          style: OutlinedButton.styleFrom(
              minimumSize: const Size(double.infinity, 48)),
        ),
        const SizedBox(height: 16),
        if (_lastExportPath != null) _exportPathCard(),
        _statusBlock(),
      ],
    );
  }

  Widget _buildImport() {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        _intro(
          'Restore your data from the cloud, or paste a backup JSON file '
          '(from this app, the web app, or another phone). You can preview '
          'it before importing and choose how conflicts are handled.',
        ),
        const SizedBox(height: 12),
        FilledButton.icon(
          onPressed: _busy ? null : _downloadCloudForRestore,
          icon: const Icon(Icons.cloud_download),
          label: const Text('Download from Cloud'),
          style: FilledButton.styleFrom(
              minimumSize: const Size(double.infinity, 48)),
        ),
        const SizedBox(height: 16),
        Row(
          children: [
            const Expanded(child: Divider()),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 8),
              child: Text('or paste a backup',
                  style: TextStyle(
                      fontSize: 12,
                      color: Theme.of(context).colorScheme.onSurfaceVariant)),
            ),
            const Expanded(child: Divider()),
          ],
        ),
        const SizedBox(height: 12),
        TextField(
          controller: _importJsonCtrl,
          maxLines: 8,
          minLines: 5,
          decoration: const InputDecoration(
            labelText: 'Backup JSON',
            hintText: 'Paste your backup JSON here…',
            border: OutlineInputBorder(),
            alignLabelWithHint: true,
          ),
          style: const TextStyle(fontFamily: 'monospace', fontSize: 12),
        ),
        const SizedBox(height: 8),
        Row(
          children: [
            Expanded(
              child: OutlinedButton.icon(
                onPressed: _busy ? null : _pasteFromClipboard,
                icon: const Icon(Icons.paste),
                label: const Text('Paste'),
              ),
            ),
            const SizedBox(width: 8),
            Expanded(
              child: FilledButton.icon(
                onPressed: _busy ? null : _importFromText,
                icon: const Icon(Icons.preview),
                label: const Text('Preview'),
              ),
            ),
          ],
        ),
        const SizedBox(height: 16),
        if (_previewBackup != null) _previewCard(),
        _statusBlock(),
      ],
    );
  }

  Widget _intro(String text) {
    final cs = Theme.of(context).colorScheme;
    return Card(
      color: cs.primaryContainer.withOpacity(0.4),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Text(text, style: const TextStyle(fontSize: 13)),
      ),
    );
  }

  Widget _exportPathCard() {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('Saved to:',
                style: TextStyle(fontWeight: FontWeight.bold)),
            const SizedBox(height: 4),
            SelectableText(
              _lastExportPath!,
              style: const TextStyle(fontFamily: 'monospace', fontSize: 11),
            ),
            const SizedBox(height: 6),
            Wrap(
              spacing: 8,
              children: [
                TextButton.icon(
                  onPressed: () async {
                    await Clipboard.setData(
                        ClipboardData(text: _lastExportPath!));
                    if (mounted) {
                      ScaffoldMessenger.of(context).showSnackBar(
                          const SnackBar(content: Text('Path copied.')));
                    }
                  },
                  icon: const Icon(Icons.copy, size: 16),
                  label: const Text('Copy path'),
                ),
                TextButton.icon(
                  onPressed: () async {
                    final f = File(_lastExportPath!);
                    if (await f.exists()) {
                      await Clipboard.setData(
                          ClipboardData(text: await f.readAsString()));
                      if (mounted) {
                        ScaffoldMessenger.of(context).showSnackBar(
                            const SnackBar(
                                content: Text('Backup contents copied.')));
                      }
                    }
                  },
                  icon: const Icon(Icons.copy_all, size: 16),
                  label: const Text('Copy contents'),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Widget _previewCard() {
    final b = _previewBackup!;
    final foods = (b['foodItems'] as List?)?.length ?? 0;
    final sessions = (b['workoutSessions'] as List?)?.length ?? 0;
    final exercises = (b['exercises'] as List?)?.length ?? 0;
    final meals = (b['meals'] as List?)?.length ?? 0;
    final user = b['user'] as Map<String, dynamic>?;
    final source = b['source'] as String? ?? '–';
    final exportedAt = b['exportedAt'] as String? ?? '–';

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('Preview',
                style:
                    TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
            const SizedBox(height: 8),
            _previewRow('Source', source),
            _previewRow('Exported at', exportedAt),
            if (user != null)
              _previewRow('From', user['email'] as String? ?? '–'),
            const Divider(),
            _previewRow('Foods', '$foods'),
            _previewRow('Workout sessions', '$sessions'),
            _previewRow('Exercises', '$exercises'),
            _previewRow('Meals', '$meals'),
            const SizedBox(height: 8),
            const Divider(),
            SwitchListTile(
              dense: true,
              contentPadding: EdgeInsets.zero,
              title: const Text('Overwrite existing items'),
              subtitle: const Text(
                  'Update rows already on this device with the imported data.'),
              value: _overwriteExisting,
              onChanged: (v) => setState(() => _overwriteExisting = v),
            ),
            SwitchListTile(
              dense: true,
              contentPadding: EdgeInsets.zero,
              title: const Text('Replace ALL local data'),
              subtitle: const Text(
                  'Wipe every existing food, meal, and workout first.'),
              value: _replaceAll,
              activeColor: Theme.of(context).colorScheme.error,
              onChanged: (v) => setState(() => _replaceAll = v),
            ),
            if (_replaceAll)
              Padding(
                padding: const EdgeInsets.only(bottom: 8),
                child: Text(
                  'Caution: this cannot be undone.',
                  style: TextStyle(
                      color: Theme.of(context).colorScheme.error,
                      fontWeight: FontWeight.bold,
                      fontSize: 12),
                ),
              ),
            const SizedBox(height: 4),
            FilledButton.icon(
              onPressed: _busy ? null : _runImport,
              icon: const Icon(Icons.download),
              label: const Text('Import to This Device'),
              style: FilledButton.styleFrom(
                  minimumSize: const Size(double.infinity, 44)),
            ),
            const SizedBox(height: 8),
            OutlinedButton.icon(
              onPressed: _busy ? null : _importToCloud,
              icon: const Icon(Icons.cloud_upload),
              label: const Text('Send to Cloud Account'),
              style: OutlinedButton.styleFrom(
                  minimumSize: const Size(double.infinity, 44)),
            ),
          ],
        ),
      ),
    );
  }

  Widget _previewRow(String k, String v) => Padding(
        padding: const EdgeInsets.symmetric(vertical: 2),
        child: Row(
          children: [
            SizedBox(
                width: 130,
                child: Text(k,
                    style: const TextStyle(
                        fontSize: 12, color: Colors.grey))),
            Expanded(child: Text(v, style: const TextStyle(fontSize: 13))),
          ],
        ),
      );

  Widget _statusBlock() {
    final cs = Theme.of(context).colorScheme;
    return Padding(
      padding: const EdgeInsets.only(top: 16),
      child: Column(
        children: [
          if (_busy) ...[
            const LinearProgressIndicator(),
            const SizedBox(height: 4),
            Text(_stage ?? 'Working…',
                style: const TextStyle(fontSize: 12)),
          ],
          if (_error != null)
            Card(
              color: cs.errorContainer,
              child: Padding(
                padding: const EdgeInsets.all(10),
                child: Row(
                  children: [
                    Icon(Icons.error_outline,
                        color: cs.onErrorContainer, size: 18),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(_error!,
                          style: TextStyle(color: cs.onErrorContainer)),
                    ),
                  ],
                ),
              ),
            ),
          if (_success != null)
            Card(
              color: cs.primaryContainer,
              child: Padding(
                padding: const EdgeInsets.all(10),
                child: Row(
                  children: [
                    Icon(Icons.check_circle_outline,
                        color: cs.onPrimaryContainer, size: 18),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(_success!,
                          style: TextStyle(color: cs.onPrimaryContainer)),
                    ),
                  ],
                ),
              ),
            ),
        ],
      ),
    );
  }

  Future<void> _pasteFromClipboard() async {
    final cd = await Clipboard.getData(Clipboard.kTextPlain);
    if (cd?.text != null) {
      _importJsonCtrl.text = cd!.text!;
    }
  }
}
