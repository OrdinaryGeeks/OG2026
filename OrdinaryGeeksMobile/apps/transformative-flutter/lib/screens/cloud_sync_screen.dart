import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../providers/app_provider.dart';
import '../services/api_service.dart';
import '../services/cloud_sync_service.dart';
import 'admin_users_screen.dart';
import 'login_screen.dart';

/// Manage cloud nutrition sync: sign in, download the global library,
/// upload the user's personal foods. Admins also see a button into the
/// admin user-management screen.
class CloudSyncScreen extends StatefulWidget {
  const CloudSyncScreen({super.key});

  @override
  State<CloudSyncScreen> createState() => _CloudSyncScreenState();
}

class _CloudSyncScreenState extends State<CloudSyncScreen> {
  bool _busy = false;
  String? _stage;
  String? _statusMessage;

  @override
  Widget build(BuildContext context) {
    return AnimatedBuilder(
      animation: ApiService.instance,
      builder: (context, _) {
        final api = ApiService.instance;
        final cs = Theme.of(context).colorScheme;
        return Scaffold(
          appBar: AppBar(title: const Text('Cloud Sync')),
          body: ListView(
            padding: const EdgeInsets.all(16),
            children: [
              Card(
                color: cs.primaryContainer.withOpacity(0.4),
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Icon(Icons.cloud_sync, color: cs.primary, size: 28),
                          const SizedBox(width: 12),
                          const Expanded(
                            child: Text(
                              'Nutrition Cloud',
                              style: TextStyle(
                                  fontWeight: FontWeight.bold,
                                  fontSize: 18),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),
                      const Text(
                        'Backs up the foods you create on this phone, '
                        'pulls down a curated public list, and lets admins '
                        'review and promote entries.',
                        style: TextStyle(fontSize: 13),
                      ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 16),

              if (api.isLoggedIn)
                _signedInCard(context, api)
              else
                _signInPrompt(context),

              if (_busy) ...[
                const SizedBox(height: 12),
                const LinearProgressIndicator(),
                const SizedBox(height: 4),
                Text(_stage ?? 'Working…',
                    textAlign: TextAlign.center,
                    style: const TextStyle(fontSize: 12)),
              ],

              if (_statusMessage != null) ...[
                const SizedBox(height: 16),
                Card(
                  color: cs.secondaryContainer,
                  child: Padding(
                    padding: const EdgeInsets.all(12),
                    child: Row(
                      children: [
                        Icon(Icons.info_outline,
                            color: cs.onSecondaryContainer, size: 20),
                        const SizedBox(width: 8),
                        Expanded(
                          child: Text(_statusMessage!,
                              style: TextStyle(
                                  color: cs.onSecondaryContainer)),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
            ],
          ),
        );
      },
    );
  }

  // ── UI fragments ──────────────────────────────────────────────────────────

  Widget _signInPrompt(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            const Text('Not signed in.',
                style: TextStyle(fontWeight: FontWeight.bold)),
            const SizedBox(height: 8),
            const Text(
              'Sign in to your Transformative Life server to enable cloud sync.',
              style: TextStyle(fontSize: 13),
            ),
            const SizedBox(height: 12),
            FilledButton.icon(
              onPressed: () async {
                final ok = await Navigator.push<bool>(
                  context,
                  MaterialPageRoute(
                      builder: (_) => const LoginScreen()),
                );
                if (ok == true && mounted) setState(() {});
              },
              icon: const Icon(Icons.login),
              label: const Text('Sign In or Register'),
            ),
          ],
        ),
      ),
    );
  }

  Widget _signedInCard(BuildContext context, ApiService api) {
    final cs = Theme.of(context).colorScheme;
    final auth = api.auth!;
    return Column(
      children: [
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  children: [
                    CircleAvatar(
                      backgroundColor: cs.primary,
                      foregroundColor: cs.onPrimary,
                      child: Text(
                        (auth.displayName?.isNotEmpty == true
                                ? auth.displayName![0]
                                : auth.email[0])
                            .toUpperCase(),
                      ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(auth.displayName ?? auth.email,
                              style: const TextStyle(
                                  fontWeight: FontWeight.bold,
                                  fontSize: 15)),
                          Text(auth.email,
                              style: TextStyle(
                                  fontSize: 12,
                                  color: cs.onSurfaceVariant)),
                          if (auth.isAdmin)
                            Container(
                              margin: const EdgeInsets.only(top: 4),
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 6, vertical: 2),
                              decoration: BoxDecoration(
                                color: Colors.amber.shade100,
                                borderRadius: BorderRadius.circular(4),
                              ),
                              child: Text('ADMIN',
                                  style: TextStyle(
                                      fontSize: 10,
                                      fontWeight: FontWeight.bold,
                                      color: Colors.amber.shade800)),
                            ),
                        ],
                      ),
                    ),
                    IconButton(
                      icon: const Icon(Icons.logout),
                      tooltip: 'Sign out',
                      onPressed: _busy
                          ? null
                          : () async {
                              await api.logout();
                              if (mounted) setState(() {});
                            },
                    ),
                  ],
                ),
                const SizedBox(height: 4),
                Text(
                    'Server: ${api.baseUrl.isEmpty ? "(not set)" : api.baseUrl}',
                    style: TextStyle(
                        fontSize: 11, color: cs.onSurfaceVariant)),
              ],
            ),
          ),
        ),
        const SizedBox(height: 12),
        FilledButton.icon(
          onPressed: _busy ? null : _download,
          icon: const Icon(Icons.cloud_download),
          label: const Text('Download Nutrition from Cloud'),
          style: FilledButton.styleFrom(
              minimumSize: const Size(double.infinity, 48)),
        ),
        const SizedBox(height: 8),
        FilledButton.icon(
          onPressed: _busy ? null : _upload,
          icon: const Icon(Icons.cloud_upload),
          label: const Text('Upload My Foods to Cloud'),
          style: FilledButton.styleFrom(
            backgroundColor: cs.secondary,
            foregroundColor: cs.onSecondary,
            minimumSize: const Size(double.infinity, 48),
          ),
        ),
        if (api.isAdmin) ...[
          const SizedBox(height: 16),
          const Divider(),
          const SizedBox(height: 8),
          OutlinedButton.icon(
            onPressed: _busy
                ? null
                : () => Navigator.push(
                    context,
                    MaterialPageRoute(
                        builder: (_) => const AdminUsersScreen())),
            icon: const Icon(Icons.admin_panel_settings),
            label: const Text('Admin: Manage Users & Promote Foods'),
            style: OutlinedButton.styleFrom(
                minimumSize: const Size(double.infinity, 48)),
          ),
        ],
      ],
    );
  }

  // ── Actions ───────────────────────────────────────────────────────────────

  Future<void> _download() async {
    setState(() {
      _busy = true;
      _stage = 'Connecting…';
      _statusMessage = null;
    });
    try {
      final result = await CloudSyncService.instance.downloadAll(
        onProgress: (s) => setState(() => _stage = s),
      );
      // Refresh the in-memory library cache.
      if (mounted) await context.read<AppProvider>().reload();
      if (mounted) {
        setState(() => _statusMessage =
            'Downloaded ${result.globalAdded} global + '
            '${result.personalAdded} personal foods.');
      }
    } catch (e) {
      if (mounted) setState(() => _statusMessage = 'Download failed: $e');
    } finally {
      if (mounted) setState(() {
        _busy = false;
        _stage = null;
      });
    }
  }

  Future<void> _upload() async {
    setState(() {
      _busy = true;
      _stage = 'Uploading…';
      _statusMessage = null;
    });
    try {
      final n = await CloudSyncService.instance.uploadAll(
        onProgress: (s) => setState(() => _stage = s),
      );
      if (mounted) {
        setState(() => _statusMessage = 'Uploaded $n foods to your cloud library.');
      }
    } catch (e) {
      if (mounted) setState(() => _statusMessage = 'Upload failed: $e');
    } finally {
      if (mounted) setState(() {
        _busy = false;
        _stage = null;
      });
    }
  }
}
