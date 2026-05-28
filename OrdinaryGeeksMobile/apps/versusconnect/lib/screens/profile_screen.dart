import 'dart:io';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:provider/provider.dart';

import '../state/auth_controller.dart';
import '../state/profile_controller.dart';

class ProfileScreen extends StatefulWidget {
  const ProfileScreen({super.key});

  @override
  State<ProfileScreen> createState() => _ProfileScreenState();
}

class _ProfileScreenState extends State<ProfileScreen> {
  final _displayName = TextEditingController();
  final _bio = TextEditingController();
  bool _loaded = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) async {
      await context.read<ProfileController>().load();
      if (!mounted) return;
      final p = context.read<ProfileController>().profile;
      if (p != null) {
        _displayName.text = p.displayName;
        _bio.text = p.bio ?? '';
      }
      setState(() => _loaded = true);
    });
  }

  @override
  void dispose() {
    _displayName.dispose();
    _bio.dispose();
    super.dispose();
  }

  Future<void> _pickAvatar() async {
    // Grab the controller and messenger up-front so we never dereference
    // BuildContext after an async gap.
    final ctrl = context.read<ProfileController>();
    final messenger = ScaffoldMessenger.of(context);

    final picker = ImagePicker();
    final picked = await picker.pickImage(
      source: ImageSource.gallery,
      imageQuality: 85,
      maxWidth: 1024,
    );
    if (picked == null) return;
    try {
      await ctrl.uploadAvatar(File(picked.path));
    } catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  Future<void> _save() async {
    final ctrl = context.read<ProfileController>();
    final p = ctrl.profile;
    if (p == null) return;
    try {
      await ctrl.save(
        displayName: _displayName.text.trim(),
        bio: _bio.text.trim().isEmpty ? null : _bio.text.trim(),
        homeLatitude: p.homeLatitude,
        homeLongitude: p.homeLongitude,
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Saved')));
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    final p = context.watch<ProfileController>().profile;
    final auth = context.read<AuthController>();
    if (!_loaded || p == null) {
      return Scaffold(
        appBar: AppBar(title: const Text('Profile')),
        body: const Center(child: CircularProgressIndicator()),
      );
    }
    return Scaffold(
      appBar: AppBar(
        title: const Text('Profile'),
        actions: [
          IconButton(
            tooltip: 'Sign out',
            icon: const Icon(Icons.logout),
            onPressed: () => auth.signOut(),
          ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Center(
            child: Stack(
              alignment: Alignment.bottomRight,
              children: [
                CircleAvatar(
                  radius: 56,
                  backgroundImage: p.avatarUrl != null ? NetworkImage(p.avatarUrl!) : null,
                  child: p.avatarUrl == null
                      ? Text(p.displayName.characters.first,
                          style: const TextStyle(fontSize: 36))
                      : null,
                ),
                Material(
                  color: Theme.of(context).colorScheme.primary,
                  shape: const CircleBorder(),
                  child: IconButton(
                    icon: const Icon(Icons.camera_alt, color: Colors.white),
                    onPressed: _pickAvatar,
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),
          Center(
            child: Wrap(spacing: 8, children: [
              Chip(label: Text('Reliability ${p.avgReliability.toStringAsFixed(1)}/5')),
              Chip(label: Text('Fun ${p.avgFun.toStringAsFixed(1)}/5')),
              Chip(label: Text('${p.ratingCount} ratings')),
              Chip(label: Text('${p.eventsHosted} hosted')),
              Chip(label: Text('${p.eventsAttended} attended')),
            ]),
          ),
          const SizedBox(height: 24),
          TextField(
            controller: _displayName,
            decoration: const InputDecoration(labelText: 'Display name'),
          ),
          const SizedBox(height: 12),
          TextField(
            controller: _bio,
            decoration: const InputDecoration(labelText: 'Bio'),
            maxLines: 3,
          ),
          const SizedBox(height: 20),
          FilledButton(onPressed: _save, child: const Text('Save')),
          const SizedBox(height: 24),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('Your user id', style: TextStyle(fontWeight: FontWeight.bold)),
                  const SizedBox(height: 4),
                  SelectableText(p.userId, style: const TextStyle(fontFamily: 'monospace')),
                  const SizedBox(height: 4),
                  const Text(
                    'Share this with people you meet at events so they can friend you.',
                    style: TextStyle(fontSize: 12, color: Colors.grey),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
