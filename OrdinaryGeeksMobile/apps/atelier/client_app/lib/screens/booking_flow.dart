import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../services/pending_action_queue.dart';
import '../theme.dart';
import '../widgets.dart';

class BookingFlowScreen extends StatefulWidget {
  final AtelierApi api;
  final Vendor vendor;
  final Service service;

  const BookingFlowScreen({
    super.key,
    required this.api,
    required this.vendor,
    required this.service,
  });

  @override
  State<BookingFlowScreen> createState() => _BookingFlowScreenState();
}

class _BookingFlowScreenState extends State<BookingFlowScreen> {
  Future<List<AvailabilityDay>>? _future;
  DateTime? _selectedDate;     // local date
  DateTime? _selectedSlot;     // UTC slot start
  bool _submitting = false;

  @override
  void initState() {
    super.initState();
    _load();
  }

  void _load() {
    final today = DateTime.now();
    final from = DateTime(today.year, today.month, today.day);
    final to = from.add(const Duration(days: 13));
    setState(() {
      _future = widget.api.availability(
        vendorId: widget.vendor.id,
        serviceId: widget.service.id,
        from: from,
        to: to,
      );
    });
  }

  Future<void> _confirm() async {
    if (_selectedSlot == null) return;
    setState(() => _submitting = true);

    // Queue first, send second — same pattern as the other apps. A
    // booking attempt that fails midway through (server hiccup, lost
    // signal between tap and response) survives so the user can retry
    // from the Upload button without re-picking the slot.
    final pending = PendingAction(
      id: '',
      kind: PendingActionKind.booking,
      queuedAt: DateTime.now(),
      vendorId: widget.vendor.id,
      serviceId: widget.service.id,
      startsAtUtc: _selectedSlot!,
    );

    String? queueId;
    try {
      queueId = await PendingActionQueue.instance.enqueue(pending);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          backgroundColor: AppTheme.ink,
          content: Text('Could not save locally: $e',
              style: AppTheme.sans(color: AppTheme.cream)),
        ),
      );
      setState(() => _submitting = false);
      return;
    }

    try {
      await widget.api.createBooking(
        vendorId: widget.vendor.id,
        serviceId: widget.service.id,
        startsAtUtc: _selectedSlot!,
      );
      await PendingActionQueue.instance.remove(queueId);
      if (!mounted) return;
      Navigator.of(context).pushReplacement(
        MaterialPageRoute(
          builder: (_) => ConfirmationScreen(vendor: widget.vendor),
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          backgroundColor: AppTheme.ink,
          content: Text('Saved offline — retry from the Upload button. '
              '${e.toString()}',
              style: AppTheme.sans(color: AppTheme.cream)),
        ),
      );
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final v = widget.vendor;
    final s = widget.service;

    return Scaffold(
      appBar: AppBar(
        leading: IconButton(
          icon: const Icon(Icons.arrow_back, size: 20),
          onPressed: () => Navigator.of(context).pop(),
        ),
        title: Text(
          v.name.toUpperCase(),
          style: AppTheme.mono(size: 10, letterSpacing: 1.4),
        ),
      ),
      body: FutureBuilder<List<AvailabilityDay>>(
        future: _future,
        builder: (context, snap) {
          if (snap.connectionState == ConnectionState.waiting) {
            return const LoadingView();
          }
          if (snap.hasError) {
            return ErrorView(
              message: snap.error.toString(),
              onRetry: _load,
            );
          }
          final days = (snap.data ?? [])
              .where((d) => d.slots.isNotEmpty)
              .toList();
          return _content(v, s, days);
        },
      ),
    );
  }

  Widget _content(Vendor v, Service s, List<AvailabilityDay> days) {
    final dayFmt = DateFormat('E');
    final monthFmt = DateFormat('MMM');
    final fullFmt = DateFormat('EEE, MMM d');

    final selectedDay = _selectedDate == null
        ? null
        : days.firstWhere(
            (d) =>
                d.date.year == _selectedDate!.year &&
                d.date.month == _selectedDate!.month &&
                d.date.day == _selectedDate!.day,
            orElse: () => AvailabilityDay(date: _selectedDate!, slots: const []),
          );

    return ListView(
      padding: const EdgeInsets.fromLTRB(20, 8, 20, 40),
      children: [
        Text(
          v.craft.toUpperCase(),
          style: AppTheme.mono(size: 10, letterSpacing: 1.5),
        ),
        const SizedBox(height: 10),
        RichText(
          text: TextSpan(
            style: AppTheme.serif(
              size: 36,
              weight: FontWeight.w300,
              letterSpacing: -1.0,
              height: 1.1,
            ),
            children: [
              const TextSpan(text: 'Request '),
              TextSpan(
                text: s.name,
                style: AppTheme.serif(
                  size: 36,
                  style: FontStyle.italic,
                  color: AppTheme.inkSoft,
                  letterSpacing: -1.0,
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 8),
        Text(
          '${s.durationMinutes} min · \$${s.priceDollars} · with ${v.name}',
          style: AppTheme.mono(size: 12),
        ),
        const SizedBox(height: 40),
        if (days.isEmpty)
          Container(
            padding: const EdgeInsets.all(28),
            decoration: BoxDecoration(
              color: Colors.white,
              border: Border.all(color: AppTheme.creamDeep),
            ),
            child: Text(
              '${v.name} has no openings in the next two weeks. Try again soon.',
              style: AppTheme.serif(
                size: 17,
                style: FontStyle.italic,
                color: AppTheme.muted,
                height: 1.4,
              ),
            ),
          )
        else ...[
          _StepLabel(num: 'i.', text: 'Choose a date'),
          const SizedBox(height: 14),
          SizedBox(
            height: 86,
            child: ListView.separated(
              scrollDirection: Axis.horizontal,
              itemCount: days.length,
              separatorBuilder: (_, __) => const SizedBox(width: 8),
              itemBuilder: (_, i) {
                final d = days[i].date;
                final active = _selectedDate?.day == d.day &&
                    _selectedDate?.month == d.month &&
                    _selectedDate?.year == d.year;
                return GestureDetector(
                  onTap: () => setState(() {
                    _selectedDate = d;
                    _selectedSlot = null;
                  }),
                  child: Container(
                    width: 70,
                    decoration: BoxDecoration(
                      color: active ? AppTheme.ink : Colors.white,
                      border: Border.all(
                        color: active ? AppTheme.ink : AppTheme.creamDeep,
                      ),
                    ),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        Text(
                          dayFmt.format(d).toUpperCase(),
                          style: AppTheme.mono(
                            size: 10,
                            color: active
                                ? AppTheme.cream.withOpacity(0.6)
                                : AppTheme.muted,
                          ),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          '${d.day}',
                          style: AppTheme.serif(
                            size: 24,
                            weight: FontWeight.w300,
                            color: active ? AppTheme.cream : AppTheme.ink,
                          ),
                        ),
                        const SizedBox(height: 2),
                        Text(
                          monthFmt.format(d).toUpperCase(),
                          style: AppTheme.mono(
                            size: 9,
                            color: active
                                ? AppTheme.cream.withOpacity(0.6)
                                : AppTheme.muted,
                          ),
                        ),
                      ],
                    ),
                  ),
                );
              },
            ),
          ),
        ],
        if (selectedDay != null && selectedDay.slots.isNotEmpty) ...[
          const SizedBox(height: 36),
          _StepLabel(num: 'ii.', text: 'Choose a time'),
          const SizedBox(height: 14),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: selectedDay.slots.map((slotUtc) {
              final local = slotUtc.toLocal();
              final timeFmt = DateFormat('HH:mm');
              final active = _selectedSlot?.isAtSameMomentAs(slotUtc) ?? false;
              return GestureDetector(
                onTap: () => setState(() => _selectedSlot = slotUtc),
                child: Container(
                  width: (MediaQuery.of(context).size.width - 40 - 16) / 3,
                  padding: const EdgeInsets.symmetric(vertical: 16),
                  decoration: BoxDecoration(
                    color: active ? AppTheme.ink : Colors.white,
                    border: Border.all(
                      color: active ? AppTheme.ink : AppTheme.creamDeep,
                    ),
                  ),
                  child: Center(
                    child: Text(
                      timeFmt.format(local),
                      style: AppTheme.serif(
                        size: 16,
                        color: active ? AppTheme.cream : AppTheme.ink,
                      ),
                    ),
                  ),
                ),
              );
            }).toList(),
          ),
        ],
        if (_selectedSlot != null) ...[
          const SizedBox(height: 36),
          Container(
            padding: const EdgeInsets.all(24),
            color: AppTheme.ink,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'YOUR REQUEST',
                  style: AppTheme.mono(
                    size: 10,
                    color: AppTheme.cream.withOpacity(0.6),
                    letterSpacing: 1.6,
                  ),
                ),
                const SizedBox(height: 8),
                Text(
                  '${s.name} · ${fullFmt.format(_selectedSlot!.toLocal())} · ${DateFormat('HH:mm').format(_selectedSlot!.toLocal())}',
                  style: AppTheme.serif(
                    size: 20,
                    weight: FontWeight.w300,
                    color: AppTheme.cream,
                  ),
                ),
                const SizedBox(height: 10),
                Text(
                  v.requiresApproval
                      ? '${v.name} will confirm or suggest an alternative within 24 hours.'
                      : 'Confirmed immediately upon submission.',
                  style: AppTheme.sans(
                    size: 12,
                    color: AppTheme.cream.withOpacity(0.7),
                    height: 1.5,
                  ),
                ),
                const SizedBox(height: 20),
                GestureDetector(
                  onTap: _submitting ? null : _confirm,
                  child: Container(
                    padding: const EdgeInsets.symmetric(
                        horizontal: 22, vertical: 14),
                    color: _submitting
                        ? AppTheme.cream.withOpacity(0.4)
                        : AppTheme.cream,
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(
                          _submitting
                              ? 'Sending…'
                              : (v.requiresApproval
                                  ? 'Send request'
                                  : 'Confirm booking'),
                          style: AppTheme.sans(
                            size: 13,
                            color: AppTheme.ink,
                            letterSpacing: 0.3,
                          ),
                        ),
                        const SizedBox(width: 8),
                        const Icon(Icons.chevron_right,
                            size: 16, color: AppTheme.ink),
                      ],
                    ),
                  ),
                ),
              ],
            ),
          ),
        ],
      ],
    );
  }
}

class _StepLabel extends StatelessWidget {
  final String num;
  final String text;
  const _StepLabel({required this.num, required this.text});

  @override
  Widget build(BuildContext context) {
    return Row(
      crossAxisAlignment: CrossAxisAlignment.baseline,
      textBaseline: TextBaseline.alphabetic,
      children: [
        Text(num, style: AppTheme.mono(size: 12)),
        const SizedBox(width: 10),
        Text(text, style: AppTheme.serif(size: 18, style: FontStyle.italic)),
      ],
    );
  }
}

// ──────────────────────────────────────────────────────────────
class ConfirmationScreen extends StatelessWidget {
  final Vendor vendor;
  const ConfirmationScreen({super.key, required this.vendor});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(28),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Container(
                width: 72,
                height: 72,
                decoration: const BoxDecoration(
                  color: AppTheme.ink,
                  shape: BoxShape.circle,
                ),
                child:
                    const Icon(Icons.check, color: AppTheme.cream, size: 32),
              ),
              const SizedBox(height: 28),
              RichText(
                textAlign: TextAlign.center,
                text: TextSpan(
                  style: AppTheme.serif(
                    size: 36,
                    weight: FontWeight.w300,
                    letterSpacing: -1.0,
                    height: 1.1,
                  ),
                  children: [
                    const TextSpan(text: 'Sent to '),
                    TextSpan(
                      text: vendor.name,
                      style: AppTheme.serif(
                        size: 36,
                        style: FontStyle.italic,
                        color: AppTheme.inkSoft,
                        letterSpacing: -1.0,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 18),
              Text(
                vendor.requiresApproval
                    ? "Your request is in their queue. You'll get a notification the moment they reply."
                    : "Your booking is confirmed. We've added it to your calendar.",
                textAlign: TextAlign.center,
                style: AppTheme.sans(
                  size: 14,
                  color: AppTheme.inkSoft,
                  height: 1.6,
                ),
              ),
              const SizedBox(height: 28),
              PrimaryButton(
                label: 'View my bookings',
                onPressed: () =>
                    Navigator.of(context).popUntil((r) => r.isFirst),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
