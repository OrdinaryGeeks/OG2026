import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import '../models/event.dart';
import '../state/events_controller.dart';
import 'event_detail_screen.dart';

class MineScreen extends StatefulWidget {
  const MineScreen({super.key});

  @override
  State<MineScreen> createState() => _MineScreenState();
}

class _MineScreenState extends State<MineScreen> {
  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => context.read<EventsController>().loadMine());
  }

  @override
  Widget build(BuildContext context) {
    final events = context.watch<EventsController>();
    final fmt = DateFormat.yMMMd().add_jm();
    return Scaffold(
      appBar: AppBar(
        title: const Text('My events'),
        actions: [
          IconButton(
            onPressed: events.busy ? null : () => events.loadMine(),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: events.loadMine,
        child: ListView(
          padding: const EdgeInsets.all(12),
          children: [
            if (events.busy) const LinearProgressIndicator(),
            if (events.error != null) Card(color: Colors.red.shade50, child: Padding(padding: const EdgeInsets.all(12), child: Text(events.error!))),
            if (!events.busy && events.mine.isEmpty)
              const Padding(
                padding: EdgeInsets.all(16),
                child: Text('Nothing on your calendar. Find one on the Nearby tab, or host one.'),
              ),
            ...events.mine.map((e) => _Row(event: e, fmt: fmt)),
          ],
        ),
      ),
    );
  }
}

class _Row extends StatelessWidget {
  const _Row({required this.event, required this.fmt});
  final EventSummary event;
  final DateFormat fmt;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: ListTile(
        title: Text(event.title),
        subtitle: Text(
          '${kGameTypeLabel[event.gameType] ?? ''} · ${fmt.format(event.startsAt.toLocal())}'
          '${event.venueName != null ? '\n${event.venueName}' : ''}',
        ),
        isThreeLine: event.venueName != null,
        trailing: const Icon(Icons.chevron_right),
        onTap: () => Navigator.of(context).push(MaterialPageRoute(
          builder: (_) => EventDetailScreen(eventId: event.eventId),
        )),
      ),
    );
  }
}
