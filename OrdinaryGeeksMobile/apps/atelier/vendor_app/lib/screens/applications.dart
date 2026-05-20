import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../theme.dart';
import '../widgets.dart';

class ApplicationsScreen extends StatefulWidget {
  final AtelierApi api;
  const ApplicationsScreen({super.key, required this.api});

  @override
  State<ApplicationsScreen> createState() => _ApplicationsScreenState();
}

class _ApplicationsScreenState extends State<ApplicationsScreen> {
  Future<List<Subscription>>? _future;
  String _filter = 'pending';

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  void _refresh() {
    setState(() {
      _future = widget.api.incomingSubscriptions(status: _filter);
    });
  }

  Future<void> _decide(Subscription sub, String decision) async {
    try {
      await widget.api.decideSubscription(sub.id, decision);
      _refresh();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          backgroundColor: AppTheme.ink,
          content:
              Text(e.toString(), style: AppTheme.sans(color: AppTheme.cream)),
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      color: AppTheme.ink,
      onRefresh: () async => _refresh(),
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 16, 20, 40),
        children: [
          Text(
            'CLIENT APPLICATIONS',
            style: AppTheme.mono(size: 10, letterSpacing: 1.5),
          ),
          const SizedBox(height: 10),
          RichText(
            text: TextSpan(
              style: AppTheme.serif(
                size: 42,
                weight: FontWeight.w300,
                letterSpacing: -1.2,
                height: 1.05,
              ),
              children: [
                const TextSpan(text: 'Who would like '),
                TextSpan(
                  text: 'in.',
                  style: AppTheme.serif(
                    size: 42,
                    style: FontStyle.italic,
                    color: AppTheme.inkSoft,
                    letterSpacing: -1.2,
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 28),
          _FilterTabs(
            value: _filter,
            onChanged: (v) {
              setState(() => _filter = v);
              _refresh();
            },
          ),
          const SizedBox(height: 24),
          FutureBuilder<List<Subscription>>(
            future: _future,
            builder: (context, snap) {
              if (snap.connectionState == ConnectionState.waiting) {
                return const LoadingView();
              }
              if (snap.hasError) {
                return ErrorView(
                  message: snap.error.toString(),
                  onRetry: _refresh,
                );
              }
              final subs = snap.data ?? [];
              if (subs.isEmpty) {
                return Container(
                  padding: const EdgeInsets.all(40),
                  alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: Colors.white,
                    border: Border.all(color: AppTheme.creamDeep),
                  ),
                  child: Text(
                    _filter == 'pending'
                        ? 'No applications waiting.'
                        : 'Nothing here yet.',
                    style: AppTheme.serif(
                      size: 16,
                      style: FontStyle.italic,
                      color: AppTheme.muted,
                    ),
                  ),
                );
              }
              return Column(
                children: subs
                    .map((s) => _ApplicationCard(
                          sub: s,
                          onDecide: _decide,
                        ))
                    .toList(),
              );
            },
          ),
        ],
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class _FilterTabs extends StatelessWidget {
  final String value;
  final ValueChanged<String> onChanged;
  const _FilterTabs({required this.value, required this.onChanged});

  @override
  Widget build(BuildContext context) {
    const tabs = [
      ('pending', 'Pending'),
      ('approved', 'Approved'),
      ('declined', 'Declined'),
    ];
    return Container(
      decoration: BoxDecoration(border: Border.all(color: AppTheme.creamDeep)),
      child: Row(
        children: tabs.map((t) {
          final active = t.$1 == value;
          return Expanded(
            child: GestureDetector(
              onTap: () => onChanged(t.$1),
              child: Container(
                padding: const EdgeInsets.symmetric(vertical: 12),
                color: active ? AppTheme.ink : Colors.transparent,
                alignment: Alignment.center,
                child: Text(
                  t.$2,
                  style: AppTheme.sans(
                    size: 12,
                    color: active ? AppTheme.cream : AppTheme.inkSoft,
                    letterSpacing: 0.3,
                  ),
                ),
              ),
            ),
          );
        }).toList(),
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class _ApplicationCard extends StatelessWidget {
  final Subscription sub;
  final Future<void> Function(Subscription, String) onDecide;
  const _ApplicationCard({required this.sub, required this.onDecide});

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat('MMM d, y');
    Color statusBg;
    Color statusFg;
    String statusLabel;

    switch (sub.status) {
      case SubStatus.approved:
        statusBg = AppTheme.ink;
        statusFg = AppTheme.cream;
        statusLabel = 'APPROVED';
        break;
      case SubStatus.declined:
        statusBg = AppTheme.declinedBg;
        statusFg = AppTheme.declinedText;
        statusLabel = 'DECLINED';
        break;
      case SubStatus.pending:
        statusBg = AppTheme.pendingBg;
        statusFg = AppTheme.pendingText;
        statusLabel = 'PENDING';
    }

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(
        color: Colors.white,
        border: Border(
          left: BorderSide(
            width: 3,
            color: sub.status == SubStatus.pending
                ? AppTheme.accent
                : AppTheme.ink,
          ),
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  sub.clientName.isEmpty ? 'Anonymous client' : sub.clientName,
                  style: AppTheme.serif(size: 22, letterSpacing: -0.3),
                ),
              ),
              StatusPill(label: statusLabel, bg: statusBg, fg: statusFg),
            ],
          ),
          const SizedBox(height: 6),
          Text(
            'Applied ${fmt.format(sub.createdAt.toLocal())}',
            style: AppTheme.mono(size: 11),
          ),
          if (sub.status == SubStatus.pending) ...[
            const SizedBox(height: 18),
            Row(
              children: [
                Expanded(
                  child: GestureDetector(
                    onTap: () => onDecide(sub, 'approve'),
                    child: Container(
                      padding: const EdgeInsets.symmetric(vertical: 14),
                      color: AppTheme.ink,
                      alignment: Alignment.center,
                      child: Text(
                        'Welcome them',
                        style: AppTheme.sans(
                          size: 13,
                          color: AppTheme.cream,
                          letterSpacing: 0.3,
                        ),
                      ),
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                GestureDetector(
                  onTap: () => onDecide(sub, 'decline'),
                  child: Container(
                    padding: const EdgeInsets.symmetric(
                        horizontal: 18, vertical: 14),
                    decoration:
                        BoxDecoration(border: Border.all(color: AppTheme.ink)),
                    child: Text(
                      'Decline',
                      style: AppTheme.sans(size: 13, letterSpacing: 0.3),
                    ),
                  ),
                ),
              ],
            ),
          ],
        ],
      ),
    );
  }
}
