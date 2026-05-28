import 'dart:io';
import 'package:flutter/material.dart';
import '../api/casino_api.dart';
import '../models/models.dart';
import '../models/format.dart';
import '../sync/event_queue.dart';

const _quick = [5, 10, 25, 50, 100];

class TableModePage extends StatefulWidget {
  const TableModePage({super.key, required this.api, required this.queue});
  final CasinoApi api;
  final EventQueue queue;

  @override
  State<TableModePage> createState() => _TableModePageState();
}

class _TableModePageState extends State<TableModePage> {
  SessionSummary? _session;
  bool _loading = true;
  String? _error;
  bool _busy = false;

  String _game = 'Roulette';
  double _amount = 25;

  // Local optimistic figures so offline taps update the display immediately.
  double _net = 0;
  int _points = 0;
  int _count = 0;

  @override
  void initState() {
    super.initState();
    _findOpen();
  }

  Future<void> _findOpen() async {
    setState(() => _loading = true);
    try {
      final open = await widget.api.listSessions(status: 'Open', limit: 1);
      final s = open.isNotEmpty ? open.first : null;
      if (mounted) {
        setState(() {
          _session = s;
          _net = s?.net ?? 0;
          _points = s?.pointsEarned ?? 0;
          _count = s?.eventCount ?? 0;
          _error = null;
        });
      }
    } catch (e) {
      if (mounted) setState(() => _error = '$e');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _refreshFromServer() async {
    final s = _session;
    if (s == null) return;
    try {
      final d = await widget.api.getSession(s.id);
      if (mounted) {
        setState(() {
          _session = d.session;
          _net = d.session.net;
          _points = d.session.pointsEarned;
          _count = d.session.eventCount;
        });
      }
    } catch (_) {/* keep optimistic figures */}
  }

  Future<void> _tap(int sign) async {
    final s = _session;
    if (s == null) return;
    final signed = sign * _amount.abs();
    setState(() => _busy = true);
    try {
      await widget.api.addEvent(s.id, game: _game, amount: signed, points: 0);
      await _refreshFromServer();
    } on SocketException {
      await _queueOffline(s.id, signed);
    } catch (e) {
      // A 4xx means the event can never succeed (session closed/gone) — surface
      // it. Anything else is treated as network-class and queued for later.
      if (e is CasinoApiException && e.statusCode >= 400 && e.statusCode < 500) {
        _snack(e.message);
      } else {
        await _queueOffline(s.id, signed);
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _queueOffline(String sessionId, double signed) async {
    final at = DateTime.now();
    await widget.queue.add(QueuedEvent(
      id: EventQueue.newId(at),
      sessionId: sessionId,
      game: _game,
      amount: signed,
      points: 0,
      at: at,
    ));
    if (mounted) {
      setState(() {
        _net += signed;
        _count += 1;
      });
      _snack('Offline — saved locally. Use "Upload to Web" later.');
    }
  }

  Future<void> _cashOut() async {
    final s = _session!;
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
      await widget.api.closeSession(s.id, value);
      await _findOpen(); // no more open session → shows the empty state
    } catch (e) {
      _snack('$e');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  void _snack(String msg) {
    if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(msg)));
  }

  Color _netColor(num n) => n > 0
      ? Colors.green.shade400
      : n < 0
          ? Colors.red.shade400
          : Theme.of(context).colorScheme.onSurfaceVariant;

  @override
  Widget build(BuildContext context) {
    if (_loading && _session == null) {
      return const Center(child: CircularProgressIndicator());
    }
    if (_error != null && _session == null) {
      return Center(child: Text(_error!));
    }
    if (_session == null) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Text('No open session',
                  style: TextStyle(fontSize: 20, fontWeight: FontWeight.bold)),
              const SizedBox(height: 8),
              const Text('Start a session on the Sessions tab, then come back to log wins and losses at the table.',
                  textAlign: TextAlign.center),
              const SizedBox(height: 16),
              FilledButton(onPressed: _findOpen, child: const Text('Refresh')),
            ],
          ),
        ),
      );
    }

    final s = _session!;
    return SingleChildScrollView(
      padding: const EdgeInsets.all(16),
      child: Column(
        children: [
          Text(s.casinoName, style: Theme.of(context).textTheme.bodyMedium),
          Text(signedMoney(_net),
              style: Theme.of(context).textTheme.displayMedium?.copyWith(
                  color: _netColor(_net), fontWeight: FontWeight.bold)),
          Wrap(spacing: 8, alignment: WrapAlignment.center, children: [
            Chip(label: Text('Buy-in ${money(s.buyIn)}')),
            Chip(label: Text('$_points pts')),
            Chip(label: Text('$_count plays')),
          ]),
          const SizedBox(height: 16),
          DropdownButtonFormField<String>(
            initialValue: _game,
            decoration: const InputDecoration(labelText: 'Game', border: OutlineInputBorder()),
            items: kCommonGames.map((g) => DropdownMenuItem(value: g, child: Text(g))).toList(),
            onChanged: (v) => setState(() => _game = v ?? _game),
          ),
          const SizedBox(height: 12),
          Wrap(
            spacing: 8,
            children: _quick
                .map((q) => ChoiceChip(
                      label: Text('\$$q'),
                      selected: _amount == q.toDouble(),
                      onSelected: (_) => setState(() => _amount = q.toDouble()),
                    ))
                .toList(),
          ),
          const SizedBox(height: 12),
          TextField(
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: const InputDecoration(labelText: 'Bet amount', prefixText: '\$ ', border: OutlineInputBorder()),
            controller: TextEditingController(text: _amount.toStringAsFixed(_amount == _amount.roundToDouble() ? 0 : 2)),
            onSubmitted: (v) => setState(() => _amount = double.tryParse(v) ?? _amount),
            onChanged: (v) => _amount = double.tryParse(v) ?? _amount,
          ),
          const SizedBox(height: 16),
          Row(
            children: [
              Expanded(
                child: SizedBox(
                  height: 88,
                  child: FilledButton(
                    onPressed: _busy ? null : () => _tap(1),
                    style: FilledButton.styleFrom(backgroundColor: Colors.green.shade600),
                    child: Text('WIN\n+${money(_amount)}',
                        textAlign: TextAlign.center,
                        style: const TextStyle(fontSize: 20, fontWeight: FontWeight.bold)),
                  ),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: SizedBox(
                  height: 88,
                  child: FilledButton(
                    onPressed: _busy ? null : () => _tap(-1),
                    style: FilledButton.styleFrom(backgroundColor: Colors.red.shade600),
                    child: Text('LOSS\n-${money(_amount)}',
                        textAlign: TextAlign.center,
                        style: const TextStyle(fontSize: 20, fontWeight: FontWeight.bold)),
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 16),
          OutlinedButton.icon(
            onPressed: _busy ? null : _cashOut,
            icon: const Icon(Icons.logout),
            label: const Text('Cash out & close'),
          ),
        ],
      ),
    );
  }
}