import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import '../models/document.dart';
import '../services/api_client.dart';
import '../services/app_lock_service.dart';
import '../services/important_docs_upload_driver.dart';
import 'capture_screen.dart';
import 'view_screen.dart';
import 'settings_screen.dart';

class ListScreen extends StatefulWidget {
  const ListScreen({
    super.key,
    required this.auth,
    required this.lock,
    required this.onSignedOut,
  });

  final AuthClient auth;
  final AppLockService lock;
  final VoidCallback onSignedOut;

  @override
  State<ListScreen> createState() => _ListScreenState();
}

class _ListScreenState extends State<ListScreen> {
  late final DocumentsApi _api = DocumentsApi(auth: widget.auth);
  Future<List<DocumentSummary>>? _future;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  void _refresh() {
    setState(() => _future = _api.list());
  }

  Future<void> _openCapture() async {
    final added = await Navigator.of(context).push<bool>(
      MaterialPageRoute(builder: (_) => CaptureScreen(api: _api)),
    );
    if (added == true) _refresh();
  }

  Future<void> _openView(DocumentSummary doc) async {
    await Navigator.of(context).push(
      MaterialPageRoute(builder: (_) => ViewScreen(api: _api, doc: doc)),
    );
    _refresh();
  }

  Future<void> _openSettings() async {
    await Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => SettingsScreen(
          auth: widget.auth,
          lock: widget.lock,
          onSignedOut: widget.onSignedOut,
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Important Documents'),
        actions: [
          UploadButton(
            driversBuilder: () => [
              ImportantDocsUploadDriver(
                api: _api,
                onAfterDownload: () async => _refresh(),
              ),
            ],
          ),
          IconButton(icon: const Icon(Icons.refresh), onPressed: _refresh),
          IconButton(icon: const Icon(Icons.settings_outlined), onPressed: _openSettings),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: _openCapture,
        icon: const Icon(Icons.add_a_photo),
        label: const Text('Add'),
      ),
      body: RefreshIndicator(
        onRefresh: () async => _refresh(),
        child: FutureBuilder<List<DocumentSummary>>(
          future: _future,
          builder: (context, snap) {
            if (snap.connectionState != ConnectionState.done) {
              return const Center(child: CircularProgressIndicator());
            }
            if (snap.hasError) {
              return _ErrorState(error: snap.error.toString(), onRetry: _refresh);
            }
            final docs = snap.data ?? const [];
            if (docs.isEmpty) {
              return ListView(children: const [
                SizedBox(height: 120),
                Center(child: Icon(Icons.description_outlined, size: 64, color: Colors.black26)),
                SizedBox(height: 12),
                Center(child: Text('No documents yet', style: TextStyle(fontSize: 18))),
                SizedBox(height: 6),
                Center(child: Text('Tap “Add” to scan or pick a file', style: TextStyle(color: Colors.black54))),
              ]);
            }
            return ListView.separated(
              padding: const EdgeInsets.symmetric(vertical: 8),
              itemCount: docs.length,
              separatorBuilder: (_, __) => const Divider(height: 0),
              itemBuilder: (_, i) => _DocTile(doc: docs[i], onTap: () => _openView(docs[i])),
            );
          },
        ),
      ),
    );
  }
}

class _DocTile extends StatelessWidget {
  const _DocTile({required this.doc, required this.onTap});
  final DocumentSummary doc;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat.yMMMd().add_jm();
    final icon = doc.hasPassword
        ? Icons.lock_outline
        : doc.contentType.startsWith('image/')
            ? Icons.image_outlined
            : doc.contentType == 'application/pdf'
                ? Icons.picture_as_pdf_outlined
                : Icons.insert_drive_file_outlined;
    return ListTile(
      leading: CircleAvatar(child: Icon(icon, size: 20)),
      title: Text(doc.description, maxLines: 2, overflow: TextOverflow.ellipsis),
      subtitle: Text('${fmt.format(doc.createdAt.toLocal())} · ${_formatSize(doc.sizeBytes)}'),
      trailing: doc.hasPassword
          ? const Icon(Icons.lock, size: 16, color: Colors.amber)
          : const Icon(Icons.chevron_right),
      onTap: onTap,
    );
  }
}

String _formatSize(int bytes) {
  if (bytes < 1024) return '$bytes B';
  if (bytes < 1024 * 1024) return '${(bytes / 1024).toStringAsFixed(1)} KB';
  return '${(bytes / 1024 / 1024).toStringAsFixed(1)} MB';
}

class _ErrorState extends StatelessWidget {
  const _ErrorState({required this.error, required this.onRetry});
  final String error;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Icon(Icons.error_outline, size: 48, color: Colors.red),
            const SizedBox(height: 12),
            Text(error, textAlign: TextAlign.center),
            const SizedBox(height: 16),
            FilledButton(onPressed: onRetry, child: const Text('Retry')),
          ],
        ),
      ),
    );
  }
}
