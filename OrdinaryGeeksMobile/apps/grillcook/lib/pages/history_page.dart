import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../store/grillcook_store.dart';
import 'cook_active.dart';

class HistoryPage extends StatelessWidget {
  const HistoryPage({super.key});

  @override
  Widget build(BuildContext context) {
    final store = context.watch<GrillCookStore>();
    final completed = store.completedSessions;

    return Scaffold(
      body: SafeArea(
        child: RefreshIndicator(
          onRefresh: store.refreshSessions,
          child: completed.isEmpty
            ? ListView(children: const [
                SizedBox(height: 80),
                Center(child: Padding(
                  padding: EdgeInsets.all(24),
                  child: Text(
                    'No completed cooks yet.\nStart one from the Cook tab — when you mark it done it shows up here.',
                    textAlign: TextAlign.center, style: TextStyle(color: Colors.grey),
                  ),
                )),
              ])
            : ListView.separated(
                padding: const EdgeInsets.fromLTRB(8, 8, 8, 16),
                itemCount: completed.length,
                separatorBuilder: (_, __) => const SizedBox(height: 4),
                itemBuilder: (ctx, i) => _SessionTile(session: completed[i]),
              ),
        ),
      ),
    );
  }
}

class _SessionTile extends StatelessWidget {
  const _SessionTile({required this.session});
  final CookSession session;

  @override
  Widget build(BuildContext context) {
    final store = context.read<GrillCookStore>();
    final timeDelta = session.targetTimeMinutes != null && session.actualTimeMinutes != null
      ? session.actualTimeMinutes! - session.targetTimeMinutes! : null;
    final tempDelta = session.targetTempF != null && session.actualTempF != null
      ? session.actualTempF! - session.targetTempF! : null;

    return Dismissible(
      key: ValueKey(session.id),
      direction: DismissDirection.endToStart,
      background: Container(
        alignment: Alignment.centerRight,
        padding: const EdgeInsets.symmetric(horizontal: 24),
        color: Colors.red,
        child: const Icon(Icons.delete, color: Colors.white),
      ),
      confirmDismiss: (_) async {
        final ok = await showDialog<bool>(
          context: context,
          builder: (c) => AlertDialog(
            title: const Text('Delete this session from history?'),
            actions: [
              TextButton(onPressed: () => Navigator.pop(c, false), child: const Text('Cancel')),
              FilledButton(onPressed: () => Navigator.pop(c, true), child: const Text('Delete')),
            ],
          ),
        );
        return ok ?? false;
      },
      onDismissed: (_) async {
        try { await store.removeSession(session.id); }
        catch (e) {
          if (context.mounted) {
            ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
          }
        }
      },
      child: Card(
        margin: EdgeInsets.zero,
        child: ListTile(
          title: Text(session.title, maxLines: 1, overflow: TextOverflow.ellipsis),
          subtitle: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(DateFormat.yMMMd().add_jm().format(session.startedAt.toLocal()),
                style: const TextStyle(fontSize: 12)),
              const SizedBox(height: 2),
              Wrap(
                spacing: 8, runSpacing: 4,
                children: [
                  _chip(methodLabel(session.method)),
                  if (session.actualTimeMinutes != null)
                    _chip('${fmtMinutes(session.actualTimeMinutes)}'
                      '${timeDelta != null && timeDelta != 0 ? " (${timeDelta > 0 ? "+" : ""}$timeDelta)" : ""}',
                      color: timeDelta != null && timeDelta.abs() > 5 ? Colors.orange.shade100 : null),
                  if (session.actualTempF != null)
                    _chip('${session.actualTempF}°F'
                      '${tempDelta != null && tempDelta != 0 ? " (${tempDelta > 0 ? "+" : ""}$tempDelta)" : ""}'),
                  if (session.actualInternalF != null)
                    _chip('int ${session.actualInternalF}°F'),
                ],
              ),
            ],
          ),
          isThreeLine: true,
          onTap: () => Navigator.of(context).push(
            MaterialPageRoute(builder: (_) => CookActivePanel(session: session)),
          ),
        ),
      ),
    );
  }

  Widget _chip(String text, {Color? color}) => Container(
    padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
    decoration: BoxDecoration(
      color: color ?? Colors.grey.shade200,
      borderRadius: BorderRadius.circular(4),
    ),
    child: Text(text, style: const TextStyle(fontSize: 11)),
  );
}
