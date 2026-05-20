import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../../models/watchlist_models.dart';
import '../../services/api_client.dart';
import '../../services/auth_service.dart';

class NotificationsScreen extends StatefulWidget {
  final AuthService auth;
  const NotificationsScreen({super.key, required this.auth});

  @override
  State<NotificationsScreen> createState() => _NotificationsScreenState();
}

class _NotificationsScreenState extends State<NotificationsScreen> {
  late final ApiClient _api = ApiClient(widget.auth);
  late Future<List<NotificationItem>> _future;
  final _dateFmt = DateFormat.MMMd().add_jm();

  @override
  void initState() {
    super.initState();
    _future = _api.getNotifications();
  }

  Future<void> _refresh() async {
    setState(() => _future = _api.getNotifications());
    await _future;
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Notifications')),
      body: FutureBuilder<List<NotificationItem>>(
        future: _future,
        builder: (context, snap) {
          if (snap.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          final items = snap.data ?? [];
          if (items.isEmpty) {
            return const Center(
              child: Padding(
                padding: EdgeInsets.all(32),
                child: Text(
                  'Nothing here yet.\n\nAdd items to your watchlist to start receiving alerts.',
                  textAlign: TextAlign.center,
                  style: TextStyle(color: Colors.black54, fontSize: 16),
                ),
              ),
            );
          }
          return RefreshIndicator(
            onRefresh: _refresh,
            child: ListView.separated(
              itemCount: items.length,
              separatorBuilder: (_, __) => const Divider(height: 1),
              itemBuilder: (_, i) {
                final n = items[i];
                return ListTile(
                  leading: _iconFor(n.eventType),
                  title: Text(n.title, style: const TextStyle(fontWeight: FontWeight.w600)),
                  subtitle: Text('${n.body}\n${_dateFmt.format(n.sentAt.toLocal())}'),
                  isThreeLine: true,
                  trailing: n.deepLinkSlug != null
                      ? const Icon(Icons.chevron_right, color: Colors.black38)
                      : null,
                );
              },
            ),
          );
        },
      ),
    );
  }

  Widget _iconFor(String eventType) {
    switch (eventType) {
      case 'TargetHit':
        return const CircleAvatar(backgroundColor: Color(0xFF2A7AE2),
          child: Icon(Icons.flag, color: Colors.white));
      case 'GenuineDeal':
      case 'RealLow':
        return const CircleAvatar(backgroundColor: Color(0xFF1F9B5E),
          child: Icon(Icons.verified, color: Colors.white));
      case 'FakeSale':
        return const CircleAvatar(backgroundColor: Color(0xFFD9322F),
          child: Icon(Icons.warning_amber_rounded, color: Colors.white));
      default:
        return const CircleAvatar(backgroundColor: Colors.black26,
          child: Icon(Icons.notifications, color: Colors.white));
    }
  }
}
