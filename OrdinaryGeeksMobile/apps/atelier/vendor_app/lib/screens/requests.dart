import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../theme.dart';
import '../widgets.dart';

class RequestsScreen extends StatefulWidget {
  final AtelierApi api;
  const RequestsScreen({super.key, required this.api});

  @override
  State<RequestsScreen> createState() => _RequestsScreenState();
}

class _RequestsScreenState extends State<RequestsScreen> {
  Future<List<Booking>>? _future;
  String _filter = 'pending';

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  void _refresh() {
    setState(() {
      _future = widget.api.incomingBookings(status: _filter);
    });
  }

  Future<void> _confirm(Booking b, {DateTime? suggestedStartsAt}) async {
    try {
      await widget.api.decideBooking(
        id: b.id,
        decision: 'confirm',
        suggestedStartsAt: suggestedStartsAt,
      );
      _refresh();
    } catch (e) {
      _showError(e.toString());
    }
  }

  Future<void> _decline(Booking b) async {
    try {
      await widget.api.decideBooking(id: b.id, decision: 'decline');
      _refresh();
    } catch (e) {
      _showError(e.toString());
    }
  }

  void _showError(String msg) {
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        backgroundColor: AppTheme.ink,
        content: Text(msg, style: AppTheme.sans(color: AppTheme.cream)),
      ),
    );
  }

  Future<void> _counterOfferFlow(Booking b) async {
    final picked = await showDatePicker(
      context: context,
      initialDate: b.startsAt.toLocal(),
      firstDate: DateTime.now(),
      lastDate: DateTime.now().add(const Duration(days: 60)),
      builder: (ctx, child) => Theme(
        data: Theme.of(ctx).copyWith(
          colorScheme: const ColorScheme.light(
            primary: AppTheme.ink,
            onPrimary: AppTheme.cream,
            surface: AppTheme.cream,
            onSurface: AppTheme.ink,
          ),
        ),
        child: child!,
      ),
    );
    if (picked == null || !mounted) return;

    final time = await showTimePicker(
      context: context,
      initialTime: TimeOfDay.fromDateTime(b.startsAt.toLocal()),
      builder: (ctx, child) => Theme(
        data: Theme.of(ctx).copyWith(
          colorScheme: const ColorScheme.light(
            primary: AppTheme.ink,
            onPrimary: AppTheme.cream,
            surface: AppTheme.cream,
            onSurface: AppTheme.ink,
          ),
        ),
        child: child!,
      ),
    );
    if (time == null) return;

    final newStart = DateTime(
      picked.year,
      picked.month,
      picked.day,
      time.hour,
      time.minute,
    ).toUtc();
    await _confirm(b, suggestedStartsAt: newStart);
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
            'BOOKING REQUESTS',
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
                const TextSpan(text: 'Your '),
                TextSpan(
                  text: 'queue.',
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
          FutureBuilder<List<Booking>>(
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
              final bookings = snap.data ?? [];
              if (bookings.isEmpty) {
                return Container(
                  padding: const EdgeInsets.all(40),
                  alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: Colors.white,
                    border: Border.all(color: AppTheme.creamDeep),
                  ),
                  child: Text(
                    _filter == 'pending'
                        ? 'No requests waiting on you.'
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
                children: bookings
                    .map((b) => _BookingCard(
                          booking: b,
                          onConfirm: () => _confirm(b),
                          onDecline: () => _decline(b),
                          onCounterOffer: () => _counterOfferFlow(b),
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
      ('confirmed', 'Confirmed'),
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
class _BookingCard extends StatelessWidget {
  final Booking booking;
  final VoidCallback onConfirm;
  final VoidCallback onDecline;
  final VoidCallback onCounterOffer;

  const _BookingCard({
    required this.booking,
    required this.onConfirm,
    required this.onDecline,
    required this.onCounterOffer,
  });

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat('EEE, MMM d');
    final timeFmt = DateFormat('HH:mm');
    final local = booking.startsAt.toLocal();

    Color statusBg;
    Color statusFg;
    String statusLabel;
    Color leftBar;

    switch (booking.status) {
      case BookingStatus.confirmed:
        statusBg = AppTheme.ink;
        statusFg = AppTheme.cream;
        statusLabel = 'CONFIRMED';
        leftBar = AppTheme.ink;
        break;
      case BookingStatus.declined:
        statusBg = AppTheme.declinedBg;
        statusFg = AppTheme.declinedText;
        statusLabel = 'DECLINED';
        leftBar = AppTheme.muted;
        break;
      case BookingStatus.cancelled:
        statusBg = AppTheme.creamDeep;
        statusFg = AppTheme.muted;
        statusLabel = 'CANCELLED';
        leftBar = AppTheme.muted;
        break;
      case BookingStatus.pending:
        statusBg = AppTheme.pendingBg;
        statusFg = AppTheme.pendingText;
        statusLabel = 'PENDING';
        leftBar = AppTheme.accent;
    }

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(
        color: Colors.white,
        border: Border(left: BorderSide(width: 3, color: leftBar)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  booking.clientName.isEmpty ? 'Client' : booking.clientName,
                  style: AppTheme.mono(size: 11),
                ),
              ),
              StatusPill(label: statusLabel, bg: statusBg, fg: statusFg),
            ],
          ),
          const SizedBox(height: 8),
          Text(
            booking.serviceName,
            style: AppTheme.serif(size: 22, letterSpacing: -0.3),
          ),
          const SizedBox(height: 6),
          Text(
            '${fmt.format(local)} · ${timeFmt.format(local)}',
            style: AppTheme.sans(size: 14, color: AppTheme.inkSoft),
          ),
          if (booking.clientNote != null && booking.clientNote!.isNotEmpty) ...[
            const SizedBox(height: 10),
            Container(
              padding: const EdgeInsets.all(12),
              color: AppTheme.creamDeep,
              child: Text(
                '"${booking.clientNote}"',
                style: AppTheme.serif(
                  size: 13,
                  style: FontStyle.italic,
                  color: AppTheme.inkSoft,
                  height: 1.4,
                ),
              ),
            ),
          ],
          if (booking.status == BookingStatus.pending) ...[
            const SizedBox(height: 18),
            Row(
              children: [
                Expanded(
                  child: GestureDetector(
                    onTap: onConfirm,
                    child: Container(
                      padding: const EdgeInsets.symmetric(vertical: 14),
                      color: AppTheme.ink,
                      alignment: Alignment.center,
                      child: Text(
                        'Confirm',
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
                  onTap: onCounterOffer,
                  child: Container(
                    padding: const EdgeInsets.symmetric(
                        horizontal: 14, vertical: 14),
                    decoration: BoxDecoration(
                      border: Border.all(color: AppTheme.ink),
                    ),
                    child: Text(
                      'Suggest time',
                      style: AppTheme.sans(size: 13, letterSpacing: 0.3),
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                GestureDetector(
                  onTap: onDecline,
                  child: Container(
                    padding: const EdgeInsets.symmetric(
                        horizontal: 14, vertical: 14),
                    decoration: BoxDecoration(
                      border: Border.all(color: AppTheme.muted),
                    ),
                    child: Text(
                      'Decline',
                      style: AppTheme.sans(
                        size: 13,
                        color: AppTheme.muted,
                        letterSpacing: 0.3,
                      ),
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
