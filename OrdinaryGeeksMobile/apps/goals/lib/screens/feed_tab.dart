import 'package:flutter/material.dart';
import '../models/goal_models.dart';
import '../services/api_service.dart';
import '../widgets/post_card.dart';
import 'update_detail_screen.dart';

class FeedTab extends StatefulWidget {
  const FeedTab({super.key, required this.api});
  final ApiService api;

  @override
  State<FeedTab> createState() => _FeedTabState();
}

class _FeedTabState extends State<FeedTab> {
  late Future<List<GoalUpdate>> _future;

  @override
  void initState() {
    super.initState();
    _future = widget.api.feed();
  }

  Future<void> _refresh() async {
    setState(() => _future = widget.api.feed());
    await _future;
  }

  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      onRefresh: _refresh,
      child: FutureBuilder<List<GoalUpdate>>(
        future: _future,
        builder: (context, snap) {
          if (snap.connectionState == ConnectionState.waiting) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snap.hasError) {
            return ListView(children: [
              const SizedBox(height: 80),
              Center(child: Text('Could not load feed.\n${snap.error}', textAlign: TextAlign.center)),
            ]);
          }
          final items = snap.data ?? [];
          if (items.isEmpty) {
            return ListView(children: const [
              SizedBox(height: 80),
              Center(child: Text('Nothing here yet.\nPost an update or add friends.', textAlign: TextAlign.center)),
            ]);
          }
          return ListView.builder(
            itemCount: items.length,
            itemBuilder: (_, i) => PostCard(
              update: items[i],
              onTap: () => Navigator.push(context, MaterialPageRoute(
                builder: (_) => UpdateDetailScreen(api: widget.api, updateId: items[i].id),
              )).then((_) => _refresh()),
            ),
          );
        },
      ),
    );
  }
}
