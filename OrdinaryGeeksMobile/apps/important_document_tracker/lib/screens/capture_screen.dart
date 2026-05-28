import 'dart:io';
import 'dart:typed_data';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:path/path.dart' as p;
import '../services/api_client.dart';
import '../services/upload_queue.dart';

class CaptureScreen extends StatefulWidget {
  const CaptureScreen({super.key, required this.api});
  final DocumentsApi api;

  @override
  State<CaptureScreen> createState() => _CaptureScreenState();
}

class _CaptureScreenState extends State<CaptureScreen> {
  final _picker = ImagePicker();
  final _descCtrl = TextEditingController();
  final _passwordCtrl = TextEditingController();
  Uint8List? _bytes;
  String? _fileName;
  String? _contentType;
  bool _busy = false;
  String? _error;
  bool _setPassword = false;

  @override
  void dispose() {
    _descCtrl.dispose();
    _passwordCtrl.dispose();
    super.dispose();
  }

  Future<void> _pickCamera() async {
    final f = await _picker.pickImage(source: ImageSource.camera, imageQuality: 90);
    if (f == null) return;
    await _loadFile(File(f.path), 'image/jpeg');
  }

  Future<void> _pickGallery() async {
    final f = await _picker.pickImage(source: ImageSource.gallery, imageQuality: 90);
    if (f == null) return;
    await _loadFile(File(f.path), 'image/jpeg');
  }

  Future<void> _pickFile() async {
    final result = await FilePicker.platform.pickFiles(
      type: FileType.custom,
      allowedExtensions: const ['pdf', 'jpg', 'jpeg', 'png', 'heic', 'webp'],
      withData: true,
    );
    if (result == null || result.files.isEmpty) return;
    final picked = result.files.first;
    final bytes = picked.bytes ??
        (picked.path != null ? await File(picked.path!).readAsBytes() : null);
    if (bytes == null) {
      setState(() => _error = 'Could not read file.');
      return;
    }
    final ext = (picked.extension ?? '').toLowerCase();
    final contentType = switch (ext) {
      'pdf' => 'application/pdf',
      'png' => 'image/png',
      'webp' => 'image/webp',
      'heic' => 'image/heic',
      _ => 'image/jpeg',
    };
    setState(() {
      _bytes = bytes;
      _fileName = picked.name;
      _contentType = contentType;
      _error = null;
    });
  }

  Future<void> _loadFile(File file, String fallbackContentType) async {
    final bytes = await file.readAsBytes();
    setState(() {
      _bytes = bytes;
      _fileName = p.basename(file.path);
      _contentType = fallbackContentType;
      _error = null;
    });
  }

  Future<void> _save() async {
    final desc = _descCtrl.text.trim();
    if (_bytes == null) {
      setState(() => _error = 'Pick or capture a document first.');
      return;
    }
    if (desc.isEmpty) {
      setState(() => _error = 'Description is required.');
      return;
    }
    if (_setPassword && _passwordCtrl.text.isEmpty) {
      setState(() => _error = 'Password is empty — uncheck or enter one.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });

    // Queue first, upload second. This way a network failure mid-upload
    // doesn't lose the captured bytes — the user can retry from the list
    // screen via the unified Upload button, even after they navigate
    // away or kill the app.
    final fileName = _fileName ?? 'document';
    final contentType = _contentType ?? 'application/octet-stream';
    final password = _setPassword ? _passwordCtrl.text : null;
    String? queueId;
    try {
      queueId = await UploadQueue.instance.enqueue(
        bytes: _bytes!,
        fileName: fileName,
        contentType: contentType,
        description: desc,
        password: password,
      );
    } catch (e) {
      setState(() {
        _error = 'Could not save locally: $e';
        _busy = false;
      });
      return;
    }

    try {
      await widget.api.upload(
        bytes: _bytes!,
        fileName: fileName,
        contentType: contentType,
        description: desc,
        password: password,
      );
      await UploadQueue.instance.remove(queueId);
      if (mounted) Navigator.of(context).pop(true);
    } catch (e) {
      // Upload failed — but the bytes are safely on disk. Tell the user
      // and bail back to the list, where they can retry via Upload.
      if (!mounted) return;
      setState(() {
        _error = 'Saved offline. Tap Upload on the list to retry.\n'
            '${e.toString().replaceFirst('Exception: ', '')}';
        _busy = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Add document')),
      body: SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (_bytes == null) ...[
                _SourceCard(
                  icon: Icons.camera_alt_outlined,
                  label: 'Take a photo',
                  description: 'Scan a paper receipt or contract with the camera',
                  onTap: _pickCamera,
                ),
                const SizedBox(height: 8),
                _SourceCard(
                  icon: Icons.photo_library_outlined,
                  label: 'Pick from gallery',
                  description: 'Use an existing image from your phone',
                  onTap: _pickGallery,
                ),
                const SizedBox(height: 8),
                _SourceCard(
                  icon: Icons.attach_file,
                  label: 'Pick a file',
                  description: 'PDF or image from device storage',
                  onTap: _pickFile,
                ),
              ] else ...[
                _PreviewCard(
                  bytes: _bytes!,
                  fileName: _fileName ?? 'document',
                  contentType: _contentType ?? '',
                  onRemove: () => setState(() {
                    _bytes = null;
                    _fileName = null;
                    _contentType = null;
                  }),
                ),
                const SizedBox(height: 16),
                TextField(
                  controller: _descCtrl,
                  minLines: 2,
                  maxLines: 4,
                  decoration: const InputDecoration(
                    labelText: 'Description / business reason',
                    hintText: 'e.g. client lunch with Acme, NDA signed 2026-03',
                    border: OutlineInputBorder(),
                  ),
                ),
                const SizedBox(height: 12),
                CheckboxListTile(
                  contentPadding: EdgeInsets.zero,
                  controlAffinity: ListTileControlAffinity.leading,
                  value: _setPassword,
                  onChanged: (v) => setState(() => _setPassword = v ?? false),
                  title: const Text('Protect with a password'),
                  subtitle: const Text('Required again to view this document'),
                ),
                if (_setPassword)
                  TextField(
                    controller: _passwordCtrl,
                    obscureText: true,
                    decoration: const InputDecoration(
                      labelText: 'Document password',
                      border: OutlineInputBorder(),
                    ),
                  ),
                if (_error != null) ...[
                  const SizedBox(height: 12),
                  Text(_error!, style: const TextStyle(color: Colors.red)),
                ],
                const SizedBox(height: 16),
                FilledButton.icon(
                  onPressed: _busy ? null : _save,
                  icon: _busy
                      ? const SizedBox(height: 16, width: 16, child: CircularProgressIndicator(strokeWidth: 2))
                      : const Icon(Icons.cloud_upload_outlined),
                  label: Text(_busy ? 'Uploading…' : 'Save document'),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class _SourceCard extends StatelessWidget {
  const _SourceCard({
    required this.icon,
    required this.label,
    required this.description,
    required this.onTap,
  });
  final IconData icon;
  final String label;
  final String description;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: const BorderSide(color: Colors.black12),
      ),
      child: ListTile(
        leading: Icon(icon, size: 32),
        title: Text(label, style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text(description),
        trailing: const Icon(Icons.chevron_right),
        onTap: onTap,
      ),
    );
  }
}

class _PreviewCard extends StatelessWidget {
  const _PreviewCard({
    required this.bytes,
    required this.fileName,
    required this.contentType,
    required this.onRemove,
  });
  final Uint8List bytes;
  final String fileName;
  final String contentType;
  final VoidCallback onRemove;

  @override
  Widget build(BuildContext context) {
    final isImage = contentType.startsWith('image/');
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: const BorderSide(color: Colors.black12),
      ),
      child: Column(
        children: [
          AspectRatio(
            aspectRatio: 4 / 3,
            child: ClipRRect(
              borderRadius: const BorderRadius.vertical(top: Radius.circular(12)),
              child: isImage
                  ? Image.memory(bytes, fit: BoxFit.cover)
                  : Container(
                      color: Colors.black12,
                      alignment: Alignment.center,
                      child: const Icon(Icons.picture_as_pdf, size: 64, color: Colors.black54),
                    ),
            ),
          ),
          ListTile(
            title: Text(fileName, maxLines: 1, overflow: TextOverflow.ellipsis),
            subtitle: Text('${(bytes.lengthInBytes / 1024).toStringAsFixed(1)} KB · $contentType'),
            trailing: TextButton(onPressed: onRemove, child: const Text('Replace')),
          ),
        ],
      ),
    );
  }
}
