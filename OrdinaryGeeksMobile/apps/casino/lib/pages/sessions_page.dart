import 'package:flutter/material.dart';
import '../api/casino_api.dart';
import '../models/models.dart';
import '../models/format.dart';
import 'session_detail_page.dart';

class SessionsPage extends StatefulWidget {
  const SessionsPage({super.key, required this.api});
  final CasinoApi api;

  @override
  State<SessionsPage> createState() => _SessionsPageState();
}

class _SessionsPageState extends State<SessionsPage> {
  List<SessionSummary> _sessions = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    try {
      final rows = await widget.api.listSessions(limit: 100);
      if (mounted) setState(() { _sessions = rows; _error = null; });
    } catch (e) {
      if (mounted) setState(() => _error = '$e');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Color _netColor(num n) => n > 0
      ? Colors.green.shade400
      : n < 0
          ? Colors.red.shade400
          : Theme.of(context).colorScheme.onSurfaceVariant;

  Future<void> _openDetail(String id) async {
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => SessionDetailPage(api: widget.api, sessionId: id),
    ));
    _load(); // refresh after returning (events/close/delete may have changed it)
  }

  Future<void> _newSession() async {
    final created = await showDialog<SessionSummary>(
      context: context,
      builder: (_) => _NewSessionDialog(api: widget.api),
    );
    if (created != null && mounted) {
      _openDetail(created.id);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: _loading && _sessions.isEmpty
          ? const Center(child: CircularProgressIndicator())
          : _error != null && _sessions.isEmpty
              ? Center(child: Text(_error!))
              : RefreshIndicator(
                  onRefresh: _load,
                  child: _sessions.isEmpty
                      ? ListView(children: const [
                          SizedBox(height: 120),
                          Center(child: Text('No sessions yet. Tap + to start one.')),
                        ])
                      : ListView.separated(
                          itemCount: _sessions.length,
                          separatorBuilder: (_, _) => const Divider(height: 1),
                          itemBuilder: (_, i) {
                            final s = _sessions[i];
                            return ListTile(
                              title: Text('${s.casinoName}${s.primaryGame != null ? ' · ${s.primaryGame}' : ''}'),
                              subtitle: Text(
                                  '${s.startedAt.toLocal().toString().split('.').first} · ${duration(s.durationMinutes)} · ${s.pointsEarned} pts'),
                              trailing: Column(
                                mainAxisAlignment: MainAxisAlignment.center,
                                crossAxisAlignment: CrossAxisAlignment.end,
                                children: [
                                  Text(signedMoney(s.net),
                                      style: TextStyle(color: _netColor(s.net), fontWeight: FontWeight.bold)),
                                  Text(s.status,
                                      style: TextStyle(
                                          fontSize: 11,
                                          color: s.isOpen
                                              ? Theme.of(context).colorScheme.primary
                                              : Theme.of(context).colorScheme.onSurfaceVariant)),
                                ],
                              ),
                              onTap: () => _openDetail(s.id),
                            );
                          },
                        ),
                ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: _newSession,
        icon: const Icon(Icons.add),
        label: const Text('New session'),
      ),
    );
  }
}

class _NewSessionDialog extends StatefulWidget {
  const _NewSessionDialog({required this.api});
  final CasinoApi api;

  @override
  State<_NewSessionDialog> createState() => _NewSessionDialogState();
}

class _NewSessionDialogState extends State<_NewSessionDialog> {
  final _casino = TextEditingController();
  final _buyIn = TextEditingController();
  final _notes = TextEditingController();
  String? _game;
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _casino.dispose();
    _buyIn.dispose();
    _notes.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final amount = double.tryParse(_buyIn.text.trim());
    if (_casino.text.trim().isEmpty) { setState(() => _error = 'Casino name is required.'); return; }
    if (amount == null || amount < 0) { setState(() => _error = 'Buy-in must be a positive number.'); return; }
    setState(() { _busy = true; _error = null; });
    try {
      final created = await widget.api.startSession(
        casinoName: _casino.text.trim(),
        buyIn: amount,
        primaryGame: _game,
        notes: _notes.text.trim().isEmpty ? null : _notes.text.trim(),
      );
      if (mounted) Navigator.of(context).pop(created);
    } catch (e) {
      if (mounted) setState(() => _error = '$e');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Start a session'),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (_error != null) ...[
              Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error)),
              const SizedBox(height: 8),
            ],
            TextField(
              controller: _casino,
              autofocus: true,
              decoration: const InputDecoration(labelText: 'Casino', border: OutlineInputBorder()),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _buyIn,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: const InputDecoration(
                  labelText: 'Buy-in (how much you brought)', prefixText: '\$ ', border: OutlineInputBorder()),
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<String>(
              initialValue: _game,
              decoration: const InputDecoration(labelText: 'Primary game', border: OutlineInputBorder()),
              items: [
                const DropdownMenuItem(value: null, child: Text('(none)')),
                ...kCommonGames.map((g) => DropdownMenuItem(value: g, child: Text(g))),
              ],
              onChanged: (v) => setState(() => _game = v),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _notes,
              maxLines: 2,
              decoration: const InputDecoration(labelText: 'Notes', border: OutlineInputBorder()),
            ),
          ],
        ),
      ),
      actions: [
        TextButton(onPressed: _busy ? null : () => Navigator.of(context).pop(), child: const Text('Cancel')),
        FilledButton(onPressed: _busy ? null : _submit, child: const Text('Start')),
      ],
    );
  }
}
