import 'dart:async';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../store/grillcook_store.dart';
import 'cook_page.dart';

class HomePage extends StatelessWidget {
  const HomePage({super.key});

  @override
  Widget build(BuildContext context) {
    final store = context.watch<GrillCookStore>();
    final active = store.activeSessions;
    final entries = store.entries;
    final userCount = entries.where((e) => e.source == KnowledgeSource.user).length;
    final sysCount  = entries.where((e) => e.source == KnowledgeSource.system).length;

    return SafeArea(
      child: RefreshIndicator(
        onRefresh: () async {
          await Future.wait([
            store.refreshEntries(),
            store.refreshSessions(),
          ]);
        },
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            if (active.isNotEmpty) ...[
              Text('In progress', style: Theme.of(context).textTheme.titleMedium),
              const SizedBox(height: 8),
              ...active.map((s) => _ActiveSessionTile(session: s)),
              const SizedBox(height: 16),
            ],
            Text('Library', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            Card(
              child: ListTile(
                title: Text('$sysCount curated cards'),
                subtitle: Text('$userCount of your own'),
                leading: const Icon(Icons.menu_book),
              ),
            ),
            const SizedBox(height: 16),
            if (store.loadingEntries || store.loadingSessions)
              const LinearProgressIndicator(),
            if (store.entriesError != null)
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 8),
                child: Text(store.entriesError!, style: const TextStyle(color: Colors.red)),
              ),
            if (store.sessionsError != null)
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 8),
                child: Text(store.sessionsError!, style: const TextStyle(color: Colors.red)),
              ),
            const SizedBox(height: 24),
            const _Hint(),
          ],
        ),
      ),
    );
  }
}

class _Hint extends StatelessWidget {
  const _Hint();
  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Theme.of(context).colorScheme.surfaceContainerHigh,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Tip', style: Theme.of(context).textTheme.labelLarge),
          const SizedBox(height: 4),
          const Text(
            'When you start a cook with a target time, the app will fire a '
            'local notification when you hit target — even if the screen is '
            'off and the app is in the background.',
            style: TextStyle(fontSize: 13),
          ),
        ],
      ),
    );
  }
}

/// Active session card with a live elapsed badge. Updates every second
/// while mounted; cleans up its own timer on dispose.
class _ActiveSessionTile extends StatefulWidget {
  const _ActiveSessionTile({required this.session});
  final CookSession session;
  @override
  State<_ActiveSessionTile> createState() => _ActiveSessionTileState();
}

class _ActiveSessionTileState extends State<_ActiveSessionTile> {
  Timer? _ticker;

  @override
  void initState() {
    super.initState();
    _ticker = Timer.periodic(const Duration(seconds: 1), (_) {
      if (mounted) setState(() {});
    });
  }

  @override
  void dispose() {
    _ticker?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final elapsed = DateTime.now().difference(widget.session.startedAt).inSeconds;
    return Card(
      child: ListTile(
        leading: const Icon(Icons.outdoor_grill, color: Color(0xffe65100)),
        title: Text(widget.session.title, style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text(methodLabel(widget.session.method)),
        trailing: Text(
          fmtClock(elapsed),
          style: const TextStyle(
            fontFeatures: [FontFeature.tabularFigures()],
            fontWeight: FontWeight.w700,
            fontSize: 18,
            color: Color(0xffe65100),
          ),
        ),
        onTap: () => Navigator.of(context).push(
          MaterialPageRoute(builder: (_) => CookPage(initialSessionId: widget.session.id)),
        ),
      ),
    );
  }
}
