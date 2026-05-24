import 'dart:io';
import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:open_filex/open_filex.dart';
import 'package:path_provider/path_provider.dart';
import '../models/document.dart';
import '../services/api_client.dart';

class ViewScreen extends StatefulWidget {
  const ViewScreen({super.key, required this.api, required this.doc});

  final DocumentsApi api;
  final DocumentSummary doc;

  @override
  State<ViewScreen> createState() => _ViewScreenState();
}

class _ViewScreenState extends State<ViewScreen> {
  DocumentContent? _content;
  String? _error;
  bool _busy = false;
  final _passwordCtrl = TextEditingController();
  final _editCtrl = TextEditingController();
  late String _description;

  @override
  void initState() {
    super.initState();
    _description = widget.doc.description;
    _editCtrl.text = _description;
    if (!widget.doc.hasPassword) {
      _load(null);
    }
  }

  @override
  void dispose() {
    _passwordCtrl.dispose();
    _editCtrl.dispose();
    super.dispose();
  }

  Future<void> _load(String? password) async {
    setState(() { _busy = true; _error = null; });
    try {
      final content = await widget.api.downloadContent(widget.doc.id, password: password);
      setState(() => _content = content);
    } on WrongPasswordException {
      setState(() => _error = 'Wrong password. Try again.');
    } catch (e) {
      setState(() => _error = e.toString().replaceFirst('Exception: ', ''));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _openExternal() async {
    final c = _content;
    if (c == null) return;
    final dir = await getTemporaryDirectory();
    final ext = switch (c.contentType) {
      'application/pdf' => '.pdf',
      'image/jpeg' => '.jpg',
      'image/png' => '.png',
      'image/webp' => '.webp',
      _ => '.bin',
    };
    final file = File('${dir.path}/idt_${widget.doc.id}$ext');
    await file.writeAsBytes(c.bytes);
    await OpenFilex.open(file.path);
  }

  Future<void> _saveDescription() async {
    final d = _editCtrl.text.trim();
    if (d.isEmpty) return;
    try {
      await widget.api.updateDescription(widget.doc.id, d);
      if (!mounted) return;
      setState(() => _description = d);
      Navigator.of(context).pop();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
    }
  }

  Future<void> _confirmDelete() async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Delete document?'),
        content: const Text('This removes the document from cloud storage and cannot be undone.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
          FilledButton(
            style: FilledButton.styleFrom(backgroundColor: Colors.red),
            onPressed: () => Navigator.pop(context, true),
            child: const Text('Delete'),
          ),
        ],
      ),
    );
    if (ok != true) return;
    try {
      await widget.api.delete(widget.doc.id);
      if (!mounted) return;
      Navigator.of(context).pop();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
    }
  }

  Future<void> _editDescription() async {
    _editCtrl.text = _description;
    await showDialog(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Edit description'),
        content: TextField(
          controller: _editCtrl,
          minLines: 2,
          maxLines: 5,
          decoration: const InputDecoration(border: OutlineInputBorder()),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context), child: const Text('Cancel')),
          FilledButton(onPressed: _saveDescription, child: const Text('Save')),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Document'),
        actions: [
          IconButton(icon: const Icon(Icons.edit_outlined), onPressed: _editDescription),
          IconButton(icon: const Icon(Icons.delete_outline), onPressed: _confirmDelete),
        ],
      ),
      body: SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              _DescriptionCard(
                description: _description,
                createdAt: widget.doc.createdAt,
                hasPassword: widget.doc.hasPassword,
              ),
              const SizedBox(height: 16),
              if (widget.doc.hasPassword && _content == null) _PasswordPrompt(
                controller: _passwordCtrl,
                busy: _busy,
                error: _error,
                onSubmit: () => _load(_passwordCtrl.text),
              ) else if (_busy) const Center(child: Padding(
                padding: EdgeInsets.all(24),
                child: CircularProgressIndicator(),
              )) else if (_error != null) Text(_error!, style: const TextStyle(color: Colors.red)) else if (_content != null) _ContentPreview(
                content: _content!,
                fileName: widget.doc.fileName ?? 'document',
                onOpenExternal: _openExternal,
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _DescriptionCard extends StatelessWidget {
  const _DescriptionCard({
    required this.description,
    required this.createdAt,
    required this.hasPassword,
  });
  final String description;
  final DateTime createdAt;
  final bool hasPassword;

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat.yMMMd().add_jm();
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: const BorderSide(color: Colors.black12),
      ),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(children: [
              const Text('Business reason', style: TextStyle(fontWeight: FontWeight.w600)),
              const Spacer(),
              if (hasPassword) const Chip(
                visualDensity: VisualDensity.compact,
                avatar: Icon(Icons.lock, size: 16),
                label: Text('Protected'),
              ),
            ]),
            const SizedBox(height: 8),
            Text(description),
            const SizedBox(height: 8),
            Text('Saved ${fmt.format(createdAt.toLocal())}', style: const TextStyle(color: Colors.black54)),
          ],
        ),
      ),
    );
  }
}

class _PasswordPrompt extends StatelessWidget {
  const _PasswordPrompt({
    required this.controller,
    required this.busy,
    required this.error,
    required this.onSubmit,
  });
  final TextEditingController controller;
  final bool busy;
  final String? error;
  final VoidCallback onSubmit;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const Text('This document is protected by a password.'),
        const SizedBox(height: 12),
        TextField(
          controller: controller,
          obscureText: true,
          onSubmitted: (_) => onSubmit(),
          decoration: const InputDecoration(
            labelText: 'Document password',
            border: OutlineInputBorder(),
          ),
        ),
        if (error != null) ...[
          const SizedBox(height: 8),
          Text(error!, style: const TextStyle(color: Colors.red)),
        ],
        const SizedBox(height: 12),
        FilledButton(
          onPressed: busy ? null : onSubmit,
          child: busy
              ? const SizedBox(height: 16, width: 16, child: CircularProgressIndicator(strokeWidth: 2))
              : const Text('Unlock'),
        ),
      ],
    );
  }
}

class _ContentPreview extends StatelessWidget {
  const _ContentPreview({
    required this.content,
    required this.fileName,
    required this.onOpenExternal,
  });
  final DocumentContent content;
  final String fileName;
  final VoidCallback onOpenExternal;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Container(
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(12),
            border: Border.all(color: Colors.black12),
          ),
          clipBehavior: Clip.antiAlias,
          child: content.isImage
              ? InteractiveViewer(
                  child: Image.memory(content.bytes, fit: BoxFit.contain),
                )
              : Container(
                  height: 220,
                  alignment: Alignment.center,
                  color: Colors.black12,
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      Icon(
                        content.isPdf
                            ? Icons.picture_as_pdf
                            : Icons.insert_drive_file_outlined,
                        size: 64,
                        color: Colors.black54,
                      ),
                      const SizedBox(height: 8),
                      Text(fileName, maxLines: 1, overflow: TextOverflow.ellipsis),
                    ],
                  ),
                ),
        ),
        const SizedBox(height: 12),
        OutlinedButton.icon(
          onPressed: onOpenExternal,
          icon: const Icon(Icons.open_in_new),
          label: const Text('Open in external app'),
        ),
      ],
    );
  }
}
