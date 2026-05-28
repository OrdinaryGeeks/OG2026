import 'package:flutter/material.dart';
import '../api/casino_api.dart';
import '../models/models.dart';
import '../models/format.dart';

class StatsPage extends StatefulWidget {
  const StatsPage({super.key, required this.api});
  final CasinoApi api;

  @override
  State<StatsPage> createState() => _StatsPageState();
}

class _StatsPageState extends State<StatsPage> {
  StatsResponse? _stats;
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
      final s = await widget.api.getStats();
      if (mounted) setState(() { _stats = s; _error = null; });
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

  @override
  Widget build(BuildContext context) {
    if (_loading && _stats == null) {
      return const Center(child: CircularProgressIndicator());
    }
    if (_error != null && _stats == null) {
      return _ErrorRetry(error: _error!, onRetry: _load);
    }
    final s = _stats!;
    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          if (s.sessionCount == 0)
            const Padding(
              padding: EdgeInsets.symmetric(vertical: 48),
              child: Center(child: Text('No sessions yet.')),
            )
          else ...[
            GridView.count(
              crossAxisCount: 2,
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              childAspectRatio: 2.2,
              mainAxisSpacing: 12,
              crossAxisSpacing: 12,
              children: [
                _StatCard(label: 'Net result', value: signedMoney(s.netResult), color: _netColor(s.netResult)),
                _StatCard(label: 'Brought (buy-in)', value: money(s.totalBuyIn)),
                _StatCard(label: 'Cashed out', value: money(s.totalCashOut)),
                _StatCard(label: 'Sessions', value: '${s.sessionCount}'),
                _StatCard(label: 'Time at tables', value: duration(s.totalTimeMinutes)),
                _StatCard(label: 'Points', value: '${s.totalPoints}'),
              ],
            ),
            const SizedBox(height: 24),
            Text('By game', style: Theme.of(context).textTheme.titleMedium),
            const Divider(),
            if (s.byGame.isEmpty)
              const Padding(padding: EdgeInsets.all(8), child: Text('No table events logged yet.'))
            else
              ...s.byGame.map((g) => ListTile(
                    dense: true,
                    title: Text(g.game),
                    subtitle: Text('${g.count} play(s) · ${g.points} pts'),
                    trailing: Text(signedMoney(g.net),
                        style: TextStyle(color: _netColor(g.net), fontWeight: FontWeight.bold)),
                  )),
            const SizedBox(height: 16),
            Text('By casino', style: Theme.of(context).textTheme.titleMedium),
            const Divider(),
            ...s.byCasino.map((c) => ListTile(
                  dense: true,
                  title: Text(c.casinoName),
                  subtitle: Text('${c.sessions} session(s)'),
                  trailing: Text(signedMoney(c.net),
                      style: TextStyle(color: _netColor(c.net), fontWeight: FontWeight.bold)),
                )),
          ],
        ],
      ),
    );
  }
}

class _StatCard extends StatelessWidget {
  const _StatCard({required this.label, required this.value, this.color});
  final String label;
  final String value;
  final Color? color;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Text(label, style: Theme.of(context).textTheme.bodySmall),
            const SizedBox(height: 4),
            Text(value,
                style: Theme.of(context).textTheme.titleLarge?.copyWith(color: color)),
          ],
        ),
      ),
    );
  }
}

class _ErrorRetry extends StatelessWidget {
  const _ErrorRetry({required this.error, required this.onRetry});
  final String error;
  final VoidCallback onRetry;
  @override
  Widget build(BuildContext context) {
    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(error, textAlign: TextAlign.center),
          const SizedBox(height: 12),
          FilledButton(onPressed: onRetry, child: const Text('Retry')),
        ],
      ),
    );
  }
}
