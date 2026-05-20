import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:intl/intl.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../theme.dart';
import '../widgets.dart';
import 'compose_review.dart';

class BookingsScreen extends StatefulWidget {
  final AtelierApi api;
  const BookingsScreen({super.key, required this.api});

  @override
  State<BookingsScreen> createState() => _BookingsScreenState();
}

class _BookingsScreenState extends State<BookingsScreen> {
  Future<_BookingsBundle>? _future;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  void _refresh() {
    setState(() {
      _future = _fetch();
    });
  }

  Future<_BookingsBundle> _fetch() async {
    final results = await Future.wait([
      widget.api.myBookings(),
      widget.api.myReviews(),
    ]);
    final reviews = results[1] as List<Review>;
    return _BookingsBundle(
      bookings: results[0] as List<Booking>,
      reviewsByBookingId: {for (final r in reviews) r.bookingId: r},
    );
  }

  Future<void> _writeReview(Booking b, Review? existing) async {
    final saved = await Navigator.of(context).push<bool>(
      MaterialPageRoute(
        builder: (_) => ComposeReviewScreen(
          api: widget.api,
          booking: b,
          existing: existing,
        ),
      ),
    );
    if (saved == true) _refresh();
  }

  Future<void> _shareCalendar() async {
    try {
      final feed = await widget.api.createCalendarFeed();
      if (!mounted) return;
      await showModalBottomSheet<void>(
        context: context,
        backgroundColor: AppTheme.cream,
        isScrollControlled: true,
        builder: (_) => _CalendarSheet(url: feed.url),
      );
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
      child: FutureBuilder<_BookingsBundle>(
        future: _future,
        builder: (context, snap) {
          if (snap.connectionState == ConnectionState.waiting) {
            return ListView(children: const [LoadingView()]);
          }
          if (snap.hasError) {
            return ListView(children: [
              ErrorView(message: snap.error.toString(), onRetry: _refresh),
            ]);
          }
          final data = snap.data!;
          final pending = data.bookings
              .where((b) => b.status == BookingStatus.pending)
              .toList();
          final confirmed = data.bookings
              .where((b) => b.status == BookingStatus.confirmed)
              .toList();
          final now = DateTime.now().toUtc();
          final past = confirmed.where((b) => b.startsAt.isBefore(now)).toList();
          final upcoming = confirmed
              .where((b) => !b.startsAt.isBefore(now))
              .toList();

          return ListView(
            padding: const EdgeInsets.fromLTRB(20, 16, 20, 40),
            children: [
              Text('YOUR CALENDAR',
                  style: AppTheme.mono(size: 10, letterSpacing: 1.5)),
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
                    const TextSpan(text: 'Bookings '),
                    TextSpan(
                      text: '& ',
                      style: AppTheme.serif(
                        size: 42,
                        style: FontStyle.italic,
                        color: AppTheme.inkSoft,
                        letterSpacing: -1.2,
                      ),
                    ),
                    const TextSpan(text: 'requests'),
                  ],
                ),
              ),
              const SizedBox(height: 18),
              Align(
                alignment: Alignment.centerLeft,
                child: OutlineButton(
                  label: 'Subscribe in your calendar app',
                  onPressed: _shareCalendar,
                ),
              ),
              const SizedBox(height: 28),
              if (pending.isNotEmpty) ...[
                SectionHead(
                  number: '◌',
                  title: 'Awaiting reply',
                  meta: '${pending.length}',
                ),
                ...pending.map((b) => _BookingRow(
                      booking: b,
                      isPending: true,
                      review: null,
                      onWriteReview: null,
                    )),
                const SizedBox(height: 28),
              ],
              if (upcoming.isNotEmpty) ...[
                SectionHead(
                  number: '◉',
                  title: 'Upcoming',
                  meta: '${upcoming.length}',
                ),
                ...upcoming.map((b) => _BookingRow(
                      booking: b,
                      isPending: false,
                      review: null,
                      onWriteReview: null,
                    )),
                const SizedBox(height: 28),
              ],
              SectionHead(
                number: '✦',
                title: 'Past',
                meta: '${past.length}',
              ),
              if (past.isEmpty)
                Container(
                  padding: const EdgeInsets.all(40),
                  alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: Colors.white,
                    border: Border.all(color: AppTheme.creamDeep),
                  ),
                  child: Text(
                    'No past appointments yet.',
                    style: AppTheme.serif(
                      size: 16,
                      style: FontStyle.italic,
                      color: AppTheme.muted,
                    ),
                  ),
                )
              else
                ...past.map((b) => _BookingRow(
                      booking: b,
                      isPending: false,
                      review: data.reviewsByBookingId[b.id],
                      onWriteReview: () =>
                          _writeReview(b, data.reviewsByBookingId[b.id]),
                    )),
            ],
          );
        },
      ),
    );
  }
}

class _BookingsBundle {
  final List<Booking> bookings;
  final Map<String, Review> reviewsByBookingId;
  _BookingsBundle({required this.bookings, required this.reviewsByBookingId});
}

class _BookingRow extends StatelessWidget {
  final Booking booking;
  final bool isPending;
  final Review? review;
  final VoidCallback? onWriteReview;
  const _BookingRow({
    required this.booking,
    required this.isPending,
    required this.review,
    required this.onWriteReview,
  });

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat('EEE, MMM d · HH:mm');
    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.fromLTRB(18, 18, 18, 18),
      decoration: BoxDecoration(
        color: Colors.white,
        border: Border(
          left: BorderSide(
            width: 3,
            color: isPending ? AppTheme.accent : AppTheme.ink,
          ),
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(booking.serviceName,
                    style: AppTheme.serif(size: 18)),
              ),
              StatusPill(
                label: isPending ? 'PENDING' : 'CONFIRMED',
                bg: isPending ? AppTheme.pendingBg : AppTheme.ink,
                fg: isPending ? AppTheme.pendingText : AppTheme.cream,
              ),
            ],
          ),
          const SizedBox(height: 6),
          Text(
            '${booking.vendorName} · ${fmt.format(booking.startsAt.toLocal())}',
            style: AppTheme.mono(size: 11),
          ),
          if (onWriteReview != null) ...[
            const SizedBox(height: 14),
            Row(
              children: [
                Expanded(
                  child: Text(
                    review == null ? 'No review yet' : 'You rated this ${review!.rating}/5',
                    style: AppTheme.mono(size: 11),
                  ),
                ),
                OutlineButton(
                  label: review == null ? 'Write a review' : 'Edit review',
                  onPressed: onWriteReview,
                ),
              ],
            ),
          ],
        ],
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class _CalendarSheet extends StatelessWidget {
  final String url;
  const _CalendarSheet({required this.url});

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.fromLTRB(
        24, 24, 24, MediaQuery.of(context).viewInsets.bottom + 28,
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('CALENDAR FEED',
              style: AppTheme.mono(size: 10, letterSpacing: 1.5)),
          const SizedBox(height: 10),
          Text(
            'Your Atelier bookings, in any calendar app.',
            style: AppTheme.serif(
              size: 26,
              weight: FontWeight.w300,
              letterSpacing: -0.8,
              height: 1.1,
            ),
          ),
          const SizedBox(height: 14),
          Text(
            'Subscribe to this URL from Apple Calendar, Google Calendar, '
            'Outlook, or Fantastical. Updates flow automatically.',
            style: AppTheme.sans(
              size: 13,
              color: AppTheme.inkSoft,
              height: 1.5,
            ),
          ),
          const SizedBox(height: 20),
          Container(
            padding: const EdgeInsets.all(14),
            decoration: BoxDecoration(
              color: Colors.white,
              border: Border.all(color: AppTheme.ink),
            ),
            child: SelectableText(
              url,
              style: AppTheme.mono(size: 12, color: AppTheme.ink),
            ),
          ),
          const SizedBox(height: 18),
          PrimaryButton(
            label: 'Copy URL',
            trailing: Icons.content_copy,
            expand: true,
            onPressed: () async {
              await Clipboard.setData(ClipboardData(text: url));
              if (context.mounted) {
                ScaffoldMessenger.of(context).showSnackBar(
                  SnackBar(
                    backgroundColor: AppTheme.ink,
                    content: Text('Copied',
                        style: AppTheme.sans(color: AppTheme.cream)),
                  ),
                );
              }
            },
          ),
        ],
      ),
    );
  }
}
