import 'package:flutter/material.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../theme.dart';
import '../widgets.dart';
import '../widgets_reviews.dart';
import 'booking_flow.dart';

class VendorScreen extends StatefulWidget {
  final AtelierApi api;
  final String vendorId;

  const VendorScreen({
    super.key,
    required this.api,
    required this.vendorId,
  });

  @override
  State<VendorScreen> createState() => _VendorScreenState();
}

class _VendorScreenState extends State<VendorScreen> {
  Vendor? _vendor;
  Subscription? _sub;
  bool _loading = true;
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final results = await Future.wait([
        widget.api.getVendor(widget.vendorId),
        widget.api.mySubscriptions(),
      ]);
      final vendor = results[0] as Vendor;
      final subs = results[1] as List<Subscription>;
      Subscription? sub;
      for (final s in subs) {
        if (s.vendorId == widget.vendorId) {
          sub = s;
          break;
        }
      }
      setState(() {
        _vendor = vendor;
        _sub = sub;
        _loading = false;
      });
    } catch (e) {
      setState(() {
        _error = e.toString();
        _loading = false;
      });
    }
  }

  Future<void> _subscribe() async {
    setState(() => _busy = true);
    try {
      final sub = await widget.api.subscribe(widget.vendorId);
      setState(() => _sub = sub);
    } catch (e) {
      _showError(e.toString());
    } finally {
      setState(() => _busy = false);
    }
  }

  void _showError(String msg) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        backgroundColor: AppTheme.ink,
        content: Text(msg, style: AppTheme.sans(color: AppTheme.cream)),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final v = _vendor;
    return Scaffold(
      appBar: AppBar(
        leading: IconButton(
          icon: const Icon(Icons.arrow_back, size: 20),
          onPressed: () => Navigator.of(context).pop(),
        ),
        title: Text(
          v?.craft.toUpperCase() ?? '',
          style: AppTheme.mono(size: 10, letterSpacing: 1.4),
        ),
      ),
      body: _loading
          ? const LoadingView()
          : _error != null
              ? ErrorView(message: _error!, onRetry: _load)
              : _content(v!),
    );
  }

  Widget _content(Vendor v) {
    final canBook = _sub?.status == SubStatus.approved || !v.requiresApproval;
    return ListView(
      padding: const EdgeInsets.fromLTRB(20, 8, 20, 40),
      children: [
        Container(
          width: double.infinity,
          height: 160,
          color: AppTheme.colorFromHex(v.paletteBg),
          alignment: Alignment.center,
          child: Icon(
            AppTheme.iconFromKey(v.iconKey),
            size: 56,
            color: AppTheme.colorFromHex(v.paletteAccent),
          ),
        ),
        const SizedBox(height: 28),
        Text(
          v.craft.toUpperCase(),
          style: AppTheme.mono(size: 10, letterSpacing: 1.5),
        ),
        const SizedBox(height: 10),
        Text(
          v.name,
          style: AppTheme.serif(
            size: 44,
            weight: FontWeight.w300,
            letterSpacing: -1.2,
            height: 1.0,
          ),
        ),
        const SizedBox(height: 10),
        Text('@${v.handle}', style: AppTheme.mono(size: 12)),
        const SizedBox(height: 18),
        Text(
          v.bio,
          style: AppTheme.sans(
            size: 15,
            color: AppTheme.inkSoft,
            height: 1.55,
          ),
        ),
        const SizedBox(height: 26),
        IntrinsicHeight(
          child: Row(
            children: [
              _Stat(value: v.rating.toString(), label: '${v.reviewCount} reviews'),
              const _StatDivider(),
              _Stat(
                value: v.location.split(',').first,
                label: v.location.split(',').last.trim(),
              ),
              const _StatDivider(),
              _Stat(
                value: v.requiresApproval ? 'Private' : 'Open',
                label: v.requiresApproval ? 'By approval' : 'Anyone may book',
              ),
            ],
          ),
        ),
        const SizedBox(height: 36),
        _subscribePanel(v),
        const SizedBox(height: 40),
        const SectionHead(number: '02', title: 'Services'),
        ...v.services.map(
          (s) => _ServiceRow(
            service: s,
            canBook: canBook,
            onBook: () => _openBooking(v, s),
          ),
        ),
        const SizedBox(height: 40),
        SectionHead(
          number: '03',
          title: 'Reviews',
          meta: v.reviewCount > 0
              ? '${v.rating.toStringAsFixed(1)} · ${v.reviewCount}'
              : null,
        ),
        VendorReviewsSection(api: widget.api, vendorId: v.id),
      ],
    );
  }

  Widget _subscribePanel(Vendor v) {
    String title;
    String subtitle;
    Widget action;

    if (_sub == null) {
      title = v.requiresApproval ? 'Request membership' : 'Subscribe to book';
      subtitle = v.requiresApproval
          ? '${v.name} reviews each application personally. Typically replies within 48 hours.'
          : "Get a notice when new times open up. No approval needed — book whenever you'd like.";
      action = PrimaryButton(
        label: v.requiresApproval ? 'Request to join' : 'Subscribe',
        onPressed: _busy ? null : _subscribe,
        expand: true,
      );
    } else if (_sub!.status == SubStatus.pending) {
      title = '◌ Application received';
      subtitle =
          "You're on the waitlist. We'll notify you the moment ${v.name} responds.";
      action = Container(
        padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
        alignment: Alignment.center,
        decoration: BoxDecoration(border: Border.all(color: AppTheme.creamDeep)),
        child: Text(
          'PENDING REVIEW',
          style: AppTheme.mono(size: 11, letterSpacing: 1.5),
        ),
      );
    } else if (_sub!.status == SubStatus.approved) {
      title = '◉ You\'re a member';
      subtitle = 'Choose a service below to request your time.';
      action = Container(
        padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
        alignment: Alignment.center,
        color: AppTheme.ink,
        child: Text(
          'MEMBER',
          style: AppTheme.mono(
            size: 11,
            color: AppTheme.cream,
            letterSpacing: 1.5,
          ),
        ),
      );
    } else {
      title = '✕ Application declined';
      subtitle = '${v.name} isn\'t taking new clients at the moment.';
      action = Container(
        padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
        alignment: Alignment.center,
        color: AppTheme.declinedBg,
        child: Text(
          'CLOSED',
          style: AppTheme.mono(
            size: 11,
            color: AppTheme.declinedText,
            letterSpacing: 1.5,
          ),
        ),
      );
    }

    return Container(
      padding: const EdgeInsets.all(24),
      decoration: BoxDecoration(
        color: Colors.white,
        border: Border.all(color: AppTheme.ink),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(title, style: AppTheme.serif(size: 20)),
          const SizedBox(height: 8),
          Text(
            subtitle,
            style: AppTheme.sans(
              size: 13,
              color: AppTheme.inkSoft,
              height: 1.5,
            ),
          ),
          const SizedBox(height: 18),
          action,
        ],
      ),
    );
  }

  void _openBooking(Vendor v, Service s) {
    Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => BookingFlowScreen(
          api: widget.api,
          vendor: v,
          service: s,
        ),
      ),
    );
  }
}

class _Stat extends StatelessWidget {
  final String value;
  final String label;
  const _Stat({required this.value, required this.label});

  @override
  Widget build(BuildContext context) {
    return Expanded(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(value, style: AppTheme.serif(size: 20, style: FontStyle.italic)),
          const SizedBox(height: 4),
          Text(label, style: AppTheme.mono(size: 10)),
        ],
      ),
    );
  }
}

class _StatDivider extends StatelessWidget {
  const _StatDivider();
  @override
  Widget build(BuildContext context) => Container(
        width: 1,
        color: AppTheme.creamDeep,
        margin: const EdgeInsets.symmetric(horizontal: 12),
      );
}

class _ServiceRow extends StatelessWidget {
  final Service service;
  final bool canBook;
  final VoidCallback onBook;

  const _ServiceRow({
    required this.service,
    required this.canBook,
    required this.onBook,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 22),
      decoration: const BoxDecoration(
        border: Border(bottom: BorderSide(color: AppTheme.creamDeep)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            service.name,
            style: AppTheme.serif(size: 22, letterSpacing: -0.3),
          ),
          const SizedBox(height: 6),
          Row(
            children: [
              const Icon(Icons.access_time, size: 11, color: AppTheme.muted),
              const SizedBox(width: 5),
              Text(
                '${service.durationMinutes} minutes',
                style: AppTheme.mono(size: 11),
              ),
            ],
          ),
          const SizedBox(height: 16),
          Row(
            children: [
              Text(
                '\$${service.priceDollars}',
                style: AppTheme.serif(size: 22, style: FontStyle.italic),
              ),
              const Spacer(),
              OutlineButton(
                label: canBook ? 'Request time' : 'Join to book',
                onPressed: canBook ? onBook : null,
              ),
            ],
          ),
        ],
      ),
    );
  }
}
