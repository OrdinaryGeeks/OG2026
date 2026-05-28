import 'package:flutter/material.dart';
import '../api/casino_api.dart';
import '../models/models.dart';
import '../models/format.dart';

class SessionDetailPage extends StatefulWidget {
  const SessionDetailPage({super.key, required this.api, required this.sessionId});
  final CasinoApi api;
  final String sessionId;

  @override
  State<SessionDetailPage> createState() => _SessionDetailPageState();
}

class _SessionDetailPageState extends State<SessionDetailPage> {
  SessionDetail? _detail;
  bool _loading = true;
  String? _error;
  bool _busy = false;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    try {
      final d = await widget.api.getSession(widget.sessionId);
      if (mounted) setState(() { _detail = d; _error = null; });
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

  Future<void> _addEvent() async {
    final added = await showDialog<bool>(
      context: context,
      builder: (_) => _AddEventDialog(api: widget.api, sessionId: widget.sessionId),
    );
    if (added == true) _load();
  }

  Future<void> _closeSession() async {
    final s = _detail!.session;
    final controller = TextEditingController();
    final value = await showDialog<double>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Cash out & close'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text('Buy-in was ${money(s.buyIn)}. Enter how much you\'re leaving with.'),
            const SizedBox(height: 12),
            TextField(
              controller: controller,
              autofocus: true,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: const InputDecoration(prefixText: '\$ ', border: OutlineInputBorder()),
            ),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Cancel')),
          FilledButton(
            onPressed: () {
              final v = double.tryParse(controller.text.trim());
              if (v != null && v >= 0) Navigator.pop(ctx, v);
            },
            child: const Text('Close'),
          ),
        ],
      ),
    );
    if (value == null) return;
    setState(() => _busy = true);
    try {
      await widget.api.closeSession(widget.sessionId, value);
      await _load();
    } catch (e) {
      _snack('$e');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _deleteSession() async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete session?'),
        content: const Text('This removes the session and all its events.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Delete')),
        ],
      ),
    );
    if (ok != true) return;
    try {
      await widget.api.deleteSession(widget.sessionId);
      if (mounted) Navigator.of(context).pop();
    } catch (e) {
      _snack('$e');
    }
  }

  Future<void> _deleteEvent(String eventId) async {
    try {
      await widget.api.deleteEvent(widget.sessionId, eventId);
      _load();
    } catch (e) {
      _snack('$e');
    }
  }

  void _snack(String msg) {
    if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(msg)));
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(_detail?.session.casinoName ?? 'Session'),
        actions: [
          IconButton(onPressed: _busy ? null : _deleteSession, icon: const Icon(Icons.delete_outline)),
        ],
      ),
      floatingActionButton: (_detail?.session.isOpen ?? false)
          ? FloatingActionButton.extended(
              onPressed: _addEvent, icon: const Icon(Icons.add), label: const Text('Log outcome'))
          : null,
      body: _loading && _detail == null
          ? const Center(child: CircularProgressIndicator())
          : _error != null && _detail == null
              ? Center(child: Text(_error!))
              : RefreshIndicator(onRefresh: _load, child: _body()),
    );
  }

  Widget _body() {
    final s = _detail!.session;
    final events = _detail!.events;
    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Text(signedMoney(s.net),
                        style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                            color: _netColor(s.net), fontWeight: FontWeight.bold)),
                    const Spacer(),
                    Chip(label: Text(s.status)),
                  ],
                ),
                const SizedBox(height: 8),
                Wrap(spacing: 8, runSpacing: 4, children: [
                  _pill('Buy-in ${money(s.buyIn)}'),
                  if (s.cashOut != null) _pill('Cash-out ${money(s.cashOut!)}'),
                  _pill(duration(s.durationMinutes)),
                  _pill('${s.pointsEarned} pts'),
                  if (s.primaryGame != null) _pill(s.primaryGame!),
                ]),
              ],
            ),
          ),
        ),
        const SizedBox(height: 16),
        if (s.isOpen)
          OutlinedButton.icon(
            onPressed: _busy ? null : _closeSession,
            icon: const Icon(Icons.logout),
            label: const Text('Cash out & close'),
          ),
        const SizedBox(height: 8),
        Text('Timeline (${events.length})', style: Theme.of(context).textTheme.titleMedium),
        const Divider(),
        if (events.isEmpty)
          const Padding(padding: EdgeInsets.all(16), child: Text('No outcomes logged yet.'))
        else
          ...events.map((ev) => ListTile(
                dense: true,
                title: Text(signedMoney(ev.amount),
                    style: TextStyle(color: _netColor(ev.amount), fontWeight: FontWeight.bold)),
                subtitle: Text(
                    '${ev.game} · ${ev.at.toLocal().toString().split('.').first}${ev.points != 0 ? ' · +${ev.points} pts' : ''}${ev.note != null ? ' · ${ev.note}' : ''}'),
                trailing: s.isOpen
                    ? IconButton(
                        icon: const Icon(Icons.delete_outline, size: 20),
                        onPressed: () => _deleteEvent(ev.id))
                    : null,
              )),
      ],
    );
  }

  Widget _pill(String text) => Chip(
        label: Text(text),
        visualDensity: VisualDensity.compact,
        materialTapTargetSize: MaterialTapTargetSize.shrinkWrap,
      );
}

class _AddEventDialog extends StatefulWidget {
  const _AddEventDialog({required this.api, required this.sessionId});
  final CasinoApi api;
  final String sessionId;

  @override
  State<_AddEventDialog> createState() => _AddEventDialogState();
}

class _AddEventDialogState extends State<_AddEventDialog> {
  String _game = 'Roulette';
  final _amount = TextEditingController();
  final _points = TextEditingController();
  bool _isWin = true;
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _amount.dispose();
    _points.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final a = double.tryParse(_amount.text.trim());
    if (a == null || a <= 0) { setState(() => _error = 'Enter a positive amount.'); return; }
    setState(() { _busy = true; _error = null; });
    try {
      await widget.api.addEvent(
        widget.sessionId,
        game: _game,
        amount: _isWin ? a.abs() : -a.abs(),
        points: int.tryParse(_points.text.trim()) ?? 0,
      );
      if (mounted) Navigator.pop(context, true);
    } catch (e) {
      if (mounted) setState(() => _error = '$e');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Log an outcome'),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (_error != null) ...[
              Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error)),
              const SizedBox(height: 8),
            ],
            DropdownButtonFormField<String>(
              initialValue: _game,
              decoration: const InputDecoration(labelText: 'Game', border: OutlineInputBorder()),
              items: kCommonGames.map((g) => DropdownMenuItem(value: g, child: Text(g))).toList(),
              onChanged: (v) => setState(() => _game = v ?? _game),
            ),
            const SizedBox(height: 12),
            SegmentedButton<bool>(
              segments: const [
                ButtonSegment(value: true, label: Text('Win'), icon: Icon(Icons.trending_up)),
                ButtonSegment(value: false, label: Text('Loss'), icon: Icon(Icons.trending_down)),
              ],
              selected: {_isWin},
              onSelectionChanged: (s) => setState(() => _isWin = s.first),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _amount,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: const InputDecoration(labelText: 'Amount', prefixText: '\$ ', border: OutlineInputBorder()),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _points,
              keyboardType: TextInputType.number,
              decoration: const InputDecoration(labelText: 'Points (optional)', border: OutlineInputBorder()),
            ),
          ],
        ),
      ),
      actions: [
        TextButton(onPressed: _busy ? null : () => Navigator.pop(context), child: const Text('Cancel')),
        FilledButton(onPressed: _busy ? null : _submit, child: const Text('Add')),
      ],
    );
  }
}
