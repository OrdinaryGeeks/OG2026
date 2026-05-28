import 'dart:io';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:intl/intl.dart';

import '../models/progress_photo.dart';
import '../services/progress_photos_service.dart';

const _poseOptions = ['front', 'side', 'back'];

class ProgressPhotosScreen extends StatefulWidget {
  const ProgressPhotosScreen({super.key});

  @override
  State<ProgressPhotosScreen> createState() => _ProgressPhotosScreenState();
}

class _ProgressPhotosScreenState extends State<ProgressPhotosScreen> {
  final _svc = ProgressPhotosService.instance;
  final _picker = ImagePicker();

  String _filter = '';
  bool _busy = false;
  String? _error;
  List<ProgressPhoto> _photos = [];

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final rows = await _svc.list(pose: _filter.isEmpty ? null : _filter);
      if (!mounted) return;
      setState(() => _photos = rows);
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _pickAndUpload(ImageSource source) async {
    final picked = await _picker.pickImage(source: source, imageQuality: 85);
    if (picked == null) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await _svc.upload(File(picked.path), capturedAt: DateTime.now());
      await _load();
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _openDetail(ProgressPhoto photo) async {
    final changed = await Navigator.push<bool>(
      context,
      MaterialPageRoute(builder: (_) => _PhotoDetailScreen(photo: photo)),
    );
    if (changed == true) await _load();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Progress Photos'),
        actions: [
          PopupMenuButton<String>(
            icon: const Icon(Icons.add_a_photo),
            tooltip: 'Add photo',
            onSelected: (val) => _pickAndUpload(
                val == 'camera' ? ImageSource.camera : ImageSource.gallery),
            itemBuilder: (_) => const [
              PopupMenuItem(value: 'camera', child: Text('Take photo')),
              PopupMenuItem(value: 'gallery', child: Text('Pick from library')),
            ],
          ),
        ],
      ),
      body: Column(
        children: [
          _FilterBar(
            value: _filter,
            onChanged: (v) {
              setState(() => _filter = v);
              _load();
            },
          ),
          if (_error != null)
            Container(
              width: double.infinity,
              padding: const EdgeInsets.all(12),
              color: Theme.of(context).colorScheme.errorContainer,
              child: Text(_error!,
                  style: TextStyle(
                      color: Theme.of(context).colorScheme.onErrorContainer)),
            ),
          Expanded(
            child: _busy
                ? const Center(child: CircularProgressIndicator())
                : _photos.isEmpty
                    ? const Center(
                        child: Padding(
                          padding: EdgeInsets.all(24),
                          child: Text(
                            'No progress photos yet. Tap the camera icon to add one.',
                            textAlign: TextAlign.center,
                          ),
                        ),
                      )
                    : GridView.builder(
                        padding: const EdgeInsets.all(8),
                        gridDelegate:
                            const SliverGridDelegateWithFixedCrossAxisCount(
                          crossAxisCount: 2,
                          mainAxisSpacing: 8,
                          crossAxisSpacing: 8,
                          childAspectRatio: 0.78,
                        ),
                        itemCount: _photos.length,
                        itemBuilder: (_, i) {
                          final p = _photos[i];
                          return _PhotoTile(
                            photo: p,
                            onTap: () => _openDetail(p),
                          );
                        },
                      ),
          ),
        ],
      ),
    );
  }
}

class _FilterBar extends StatelessWidget {
  const _FilterBar({required this.value, required this.onChanged});
  final String value;
  final ValueChanged<String> onChanged;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      child: SingleChildScrollView(
        scrollDirection: Axis.horizontal,
        child: Row(
          children: [
            _chip(context, 'All', ''),
            for (final p in _poseOptions) _chip(context, _capitalize(p), p),
          ],
        ),
      ),
    );
  }

  Widget _chip(BuildContext context, String label, String forValue) {
    return Padding(
      padding: const EdgeInsets.only(right: 8),
      child: ChoiceChip(
        label: Text(label),
        selected: value == forValue,
        onSelected: (_) => onChanged(forValue),
      ),
    );
  }

  String _capitalize(String s) =>
      s.isEmpty ? s : '${s[0].toUpperCase()}${s.substring(1)}';
}

class _PhotoTile extends StatelessWidget {
  const _PhotoTile({required this.photo, required this.onTap});
  final ProgressPhoto photo;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final captured = photo.capturedAt ?? photo.createdAt;
    return GestureDetector(
      onTap: onTap,
      child: ClipRRect(
        borderRadius: BorderRadius.circular(8),
        child: Stack(
          fit: StackFit.expand,
          children: [
            Image.network(photo.viewUrl, fit: BoxFit.cover,
                errorBuilder: (_, __, ___) =>
                    Container(color: Colors.grey.shade300,
                        child: const Icon(Icons.broken_image))),
            Positioned(
              left: 0, right: 0, bottom: 0,
              child: Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                decoration: const BoxDecoration(
                  gradient: LinearGradient(
                    colors: [Colors.transparent, Colors.black87],
                    begin: Alignment.topCenter,
                    end: Alignment.bottomCenter,
                  ),
                ),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      photo.pose == null
                          ? 'Untagged'
                          : '${photo.pose![0].toUpperCase()}${photo.pose!.substring(1)}',
                      style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold),
                    ),
                    Text(
                      photo.bodyweightLbs != null
                          ? '${photo.bodyweightLbs!.toStringAsFixed(1)} lbs · ${DateFormat.yMMMd().format(captured)}'
                          : DateFormat.yMMMd().format(captured),
                      style: const TextStyle(color: Colors.white70, fontSize: 12),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _PhotoDetailScreen extends StatefulWidget {
  const _PhotoDetailScreen({required this.photo});
  final ProgressPhoto photo;

  @override
  State<_PhotoDetailScreen> createState() => _PhotoDetailScreenState();
}

class _PhotoDetailScreenState extends State<_PhotoDetailScreen> {
  late String _pose = widget.photo.pose ?? '';
  late TextEditingController _bodyweight = TextEditingController(
      text: widget.photo.bodyweightLbs?.toStringAsFixed(1) ?? '');
  late TextEditingController _notes =
      TextEditingController(text: widget.photo.notes ?? '');
  bool _saving = false;

  @override
  void dispose() {
    _bodyweight.dispose();
    _notes.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      final bw = double.tryParse(_bodyweight.text.trim());
      await ProgressPhotosService.instance.update(
        widget.photo.progressPhotoId,
        pose: _pose.isEmpty ? '' : _pose,
        bodyweightLbs: bw,
        notes: _notes.text.trim().isEmpty ? '' : _notes.text.trim(),
      );
      if (!mounted) return;
      Navigator.pop(context, true);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Future<void> _delete() async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Delete photo?'),
        content: const Text('This removes the photo from cloud storage too.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
          TextButton(onPressed: () => Navigator.pop(context, true), child: const Text('Delete')),
        ],
      ),
    );
    if (ok != true) return;
    try {
      await ProgressPhotosService.instance.delete(widget.photo.progressPhotoId);
      if (!mounted) return;
      Navigator.pop(context, true);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Progress Photo'),
        actions: [
          IconButton(
            icon: const Icon(Icons.delete_outline),
            tooltip: 'Delete',
            onPressed: _delete,
          ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          AspectRatio(
            aspectRatio: 3 / 4,
            child: ClipRRect(
              borderRadius: BorderRadius.circular(8),
              child: Image.network(widget.photo.viewUrl, fit: BoxFit.contain),
            ),
          ),
          const SizedBox(height: 16),
          DropdownButtonFormField<String>(
            value: _pose.isEmpty ? null : _pose,
            decoration: const InputDecoration(labelText: 'Pose'),
            items: const [
              DropdownMenuItem(value: '', child: Text('(none)')),
              DropdownMenuItem(value: 'front', child: Text('Front')),
              DropdownMenuItem(value: 'side', child: Text('Side')),
              DropdownMenuItem(value: 'back', child: Text('Back')),
            ],
            onChanged: (v) => setState(() => _pose = v ?? ''),
          ),
          const SizedBox(height: 12),
          TextField(
            controller: _bodyweight,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: const InputDecoration(labelText: 'Bodyweight (lbs)'),
          ),
          const SizedBox(height: 12),
          TextField(
            controller: _notes,
            decoration: const InputDecoration(labelText: 'Notes'),
            maxLines: 3,
          ),
          const SizedBox(height: 24),
          FilledButton(
            onPressed: _saving ? null : _save,
            child: Text(_saving ? 'Saving…' : 'Save'),
          ),
        ],
      ),
    );
  }
}
