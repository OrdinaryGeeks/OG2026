import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import '../models/event.dart';
import '../models/signup.dart';
import '../state/events_controller.dart';
import 'rating_dialog.dart';

class EventDetailScreen extends StatefulWidget {
  const EventDetailScreen({super.key, required this.eventId});
  final int eventId;

  @override
  State<EventDetailScreen> createState() => _EventDetailScreenState();
}

class _EventDetailScreenState extends State<EventDetailScreen> {
  EventDetail? _detail;
  bool _busy = true;
  String? _error;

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
      _detail = await context.read<EventsController>().getDetail(widget.eventId);
    } catch (e) {
      _error = e.toString();
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _setStatus(int status) async {
    final controller = context.read<EventsController>();
    try {
      if (status == 20) {
        await controller.withdraw(widget.eventId);
      } else {
        await controller.join(widget.eventId, status);
      }
      await _load();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  Future<void> _rateEvent() async {
    final controller = context.read<EventsController>();
    final messenger = ScaffoldMessenger.of(context);
    final saved = await showDialog<({int? stars, String? comment})>(
      context: context,
      builder: (_) => const RatingDialog(kind: RatingKind.event),
    );
    if (saved == null || saved.stars == null) return;
    try {
      await controller.rateEvent(widget.eventId, saved.stars!, comment: saved.comment);
      await _load();
    } catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  Future<void> _ratePlayer(EventSignupView s) async {
    final controller = context.read<EventsController>();
    final messenger = ScaffoldMessenger.of(context);
    final saved = await showDialog<({int? stars, int? reliability, int? fun, String? comment})>(
      context: context,
      builder: (_) => RatingDialog(kind: RatingKind.player, playerName: s.displayName),
    );
    if (saved == null || saved.reliability == null || saved.fun == null) return;
    try {
      await controller.ratePlayer(
        widget.eventId,
        s.userId,
        saved.reliability!,
        saved.fun!,
        comment: saved.comment,
      );
      await _load();
      messenger.showSnackBar(const SnackBar(content: Text('Rating saved')));
    } catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_busy) {
      return Scaffold(
        appBar: AppBar(),
        body: const Center(child: CircularProgressIndicator()),
      );
    }
    if (_error != null || _detail == null) {
      return Scaffold(
        appBar: AppBar(),
        body: Padding(
          padding: const EdgeInsets.all(16),
          child: Text(_error ?? 'Not found.'),
        ),
      );
    }
    final d = _detail!;
    final fmt = DateFormat.yMMMd().add_jm();
    return Scaffold(
      appBar: AppBar(title: Text(d.summary.title)),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Text('${kGameTypeLabel[d.summary.gameType] ?? ''}'
              '${d.summary.gameLabel != null ? ' · ${d.summary.gameLabel}' : ''} · '
              '${kEventModeLabel[d.summary.mode] ?? ''}'),
          const SizedBox(height: 4),
          Text(fmt.format(d.summary.startsAt.toLocal())),
          if (d.summary.venueName != null) Text(d.summary.venueName!),
          if (d.summary.address != null)
            Text(d.summary.address!, style: const TextStyle(color: Colors.grey)),
          const SizedBox(height: 12),
          if (d.description != null) Text(d.description!),
          const SizedBox(height: 16),
          Wrap(spacing: 8, children: [
            FilledButton(
              onPressed: d.summary.status == 0 ? () => _setStatus(0) : null,
              child: Text(d.mySignupStatus == 0 ? 'You\'re going ✓' : 'I\'m going'),
            ),
            OutlinedButton(
              onPressed: d.summary.status == 0 ? () => _setStatus(1) : null,
              child: const Text('Maybe'),
            ),
            if (d.mySignupStatus != null)
              TextButton(onPressed: () => _setStatus(20), child: const Text('Withdraw')),
            if (d.iCanRate)
              OutlinedButton(
                onPressed: _rateEvent,
                child: Text(d.myEventRating != null
                    ? 'Update rating (${d.myEventRating!.toStringAsFixed(0)}★)'
                    : 'Rate event'),
              ),
          ]),
          const SizedBox(height: 24),
          Text('Players (${d.signups.length})', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          ...d.signups.map((s) => Card(
                child: ListTile(
                  leading: CircleAvatar(
                    backgroundImage: s.avatarUrl != null ? NetworkImage(s.avatarUrl!) : null,
                    child: s.avatarUrl == null ? Text(s.displayName.characters.first) : null,
                  ),
                  title: Text(s.displayName),
                  subtitle: Text(kSignupStatusLabel[s.status] ?? '${s.status}'),
                  trailing: d.iCanRate && s.userId != d.summary.hostUserId
                      ? TextButton(onPressed: () => _ratePlayer(s), child: const Text('Rate'))
                      : null,
                ),
              )),
        ],
      ),
    );
  }
}
