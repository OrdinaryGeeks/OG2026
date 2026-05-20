import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../../models/watchlist_models.dart';
import '../../services/api_client.dart';
import '../../services/auth_service.dart';

class WatchlistScreen extends StatefulWidget {
  final AuthService auth;
  const WatchlistScreen({super.key, required this.auth});

  @override
  State<WatchlistScreen> createState() => _WatchlistScreenState();
}

class _WatchlistScreenState extends State<WatchlistScreen> {
  late final ApiClient _api = ApiClient(widget.auth);
  late Future<List<WatchlistEntry>> _future;
  final _money = NumberFormat.simpleCurrency();

  @override
  void initState() {
    super.initState();
    _future = _api.getWatchlist();
  }

  Future<void> _refresh() async {
    setState(() => _future = _api.getWatchlist());
    await _future;
  }

  Future<void> _remove(WatchlistEntry w) async {
    try {
      await _api.removeFromWatchlist(w.watchlistId);
      await _refresh();
    } catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Watchlist')),
      body: FutureBuilder<List<WatchlistEntry>>(
        future: _future,
        builder: (context, snap) {
          if (snap.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snap.hasError) {
            return Center(child: Padding(
              padding: const EdgeInsets.all(24),
              child: Text('Could not load watchlist:\n${snap.error}'),
            ));
          }
          final entries = snap.data ?? [];
          if (entries.isEmpty) {
            return const Center(
              child: Padding(
                padding: EdgeInsets.all(32),
                child: Text(
                  'No items on your watchlist yet.\n\n'
                  'Tap "Watch" on any item to get alerts when there\'s a real deal.',
                  textAlign: TextAlign.center,
                  style: TextStyle(color: Colors.black54, fontSize: 16),
                ),
              ),
            );
          }
          return RefreshIndicator(
            onRefresh: _refresh,
            child: ListView.separated(
              padding: const EdgeInsets.all(12),
              itemCount: entries.length,
              separatorBuilder: (_, __) => const SizedBox(height: 8),
              itemBuilder: (_, i) {
                final w = entries[i];
                return Dismissible(
                  key: ValueKey('watch-${w.watchlistId}'),
                  background: Container(
                    color: const Color(0xFFD9322F),
                    alignment: Alignment.centerRight,
                    padding: const EdgeInsets.only(right: 24),
                    child: const Icon(Icons.delete, color: Colors.white),
                  ),
                  direction: DismissDirection.endToStart,
                  onDismissed: (_) => _remove(w),
                  child: _WatchCard(entry: w, money: _money),
                );
              },
            ),
          );
        },
      ),
    );
  }
}

class _WatchCard extends StatelessWidget {
  final WatchlistEntry entry;
  final NumberFormat money;
  const _WatchCard({required this.entry, required this.money});

  @override
  Widget build(BuildContext context) {
    final hasGoodLow = entry.currentLowest != null
        && entry.median90 != null
        && entry.median90! > 0
        && entry.currentLowest! < entry.median90! * 0.9;

    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(
          color: hasGoodLow ? const Color(0xFF1F9B5E) : const Color(0xFFE3E3E0),
        ),
      ),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Row(children: [
          if (entry.image != null)
            ClipRRect(
              borderRadius: BorderRadius.circular(8),
              child: Image.network(entry.image!, width: 56, height: 56, fit: BoxFit.cover),
            )
          else
            Container(
              width: 56, height: 56,
              decoration: BoxDecoration(color: Colors.black12, borderRadius: BorderRadius.circular(8)),
              child: const Icon(Icons.inventory_2, color: Colors.black38),
            ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(entry.name, maxLines: 2, overflow: TextOverflow.ellipsis,
                    style: const TextStyle(fontWeight: FontWeight.w600)),
                if (entry.brand != null)
                  Text(entry.brand!, style: const TextStyle(fontSize: 12, color: Colors.black54)),
                const SizedBox(height: 6),
                Row(children: [
                  if (entry.currentLowest != null)
                    Padding(
                      padding: const EdgeInsets.only(right: 10),
                      child: RichText(text: TextSpan(
                        style: const TextStyle(color: Colors.black87),
                        children: [
                          TextSpan(
                            text: money.format(entry.currentLowest),
                            style: TextStyle(
                              fontWeight: FontWeight.bold,
                              color: hasGoodLow ? const Color(0xFF1F9B5E) : Colors.black87,
                            ),
                          ),
                          const TextSpan(text: '  now', style: TextStyle(fontSize: 11, color: Colors.black54)),
                        ],
                      )),
                    ),
                  if (entry.median90 != null)
                    Text('typ ${money.format(entry.median90)}',
                      style: const TextStyle(fontSize: 12, color: Colors.black54)),
                ]),
                if (entry.targetPrice != null)
                  Padding(
                    padding: const EdgeInsets.only(top: 4),
                    child: Text('Target: ${money.format(entry.targetPrice)}',
                      style: const TextStyle(fontSize: 12, color: Color(0xFF2A7AE2))),
                  ),
              ],
            ),
          ),
        ]),
      ),
    );
  }
}
