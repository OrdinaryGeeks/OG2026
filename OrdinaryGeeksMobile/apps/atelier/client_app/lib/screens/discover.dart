import 'package:flutter/material.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../theme.dart';
import '../vendor_card.dart';
import '../widgets.dart';
import 'vendor.dart';

class DiscoverScreen extends StatefulWidget {
  final AtelierApi api;
  const DiscoverScreen({super.key, required this.api});

  @override
  State<DiscoverScreen> createState() => _DiscoverScreenState();
}

class _DiscoverScreenState extends State<DiscoverScreen> {
  String _query = '';
  Future<List<Vendor>>? _vendorsFuture;
  Future<List<Subscription>>? _subsFuture;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  void _refresh() {
    setState(() {
      _vendorsFuture = widget.api.listVendors(query: _query);
      _subsFuture = widget.api.mySubscriptions();
    });
  }

  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      color: AppTheme.ink,
      onRefresh: () async => _refresh(),
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 16, 20, 40),
        children: [
          _hero(),
          const SizedBox(height: 28),
          _searchBar(),
          const SizedBox(height: 40),
          FutureBuilder<List<Vendor>>(
            future: _vendorsFuture,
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
              final vendors = snap.data ?? [];
              return FutureBuilder<List<Subscription>>(
                future: _subsFuture,
                builder: (context, subSnap) {
                  final subMap = <String, Subscription>{
                    for (final s in (subSnap.data ?? <Subscription>[]))
                      s.vendorId: s,
                  };
                  return Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      SectionHead(
                        number: '01',
                        title: 'The Directory',
                        meta: '${vendors.length} ateliers',
                      ),
                      ...vendors.map(
                        (v) => Padding(
                          padding: const EdgeInsets.only(bottom: 16),
                          child: VendorCard(
                            vendor: v,
                            sub: subMap[v.id],
                            onTap: () => _open(v),
                          ),
                        ),
                      ),
                    ],
                  );
                },
              );
            },
          ),
        ],
      ),
    );
  }

  Widget _hero() {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Container(
              width: 6,
              height: 6,
              decoration: const BoxDecoration(
                color: AppTheme.ink,
                shape: BoxShape.circle,
              ),
            ),
            const SizedBox(width: 10),
            Text(
              'VOL. 04 · AUTUMN ISSUE',
              style: AppTheme.mono(size: 10, letterSpacing: 1.5),
            ),
          ],
        ),
        const SizedBox(height: 24),
        RichText(
          text: TextSpan(
            style: AppTheme.serif(
              size: 44,
              weight: FontWeight.w300,
              height: 1.05,
              letterSpacing: -1.2,
            ),
            children: [
              const TextSpan(text: 'Time, '),
              TextSpan(
                text: 'considered.\n',
                style: AppTheme.serif(
                  size: 44,
                  style: FontStyle.italic,
                  color: AppTheme.inkSoft,
                  height: 1.05,
                  letterSpacing: -1.2,
                ),
              ),
              const TextSpan(text: 'Booked, '),
              TextSpan(
                text: 'with care.',
                style: AppTheme.serif(
                  size: 44,
                  style: FontStyle.italic,
                  color: AppTheme.inkSoft,
                  height: 1.05,
                  letterSpacing: -1.2,
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 22),
        Text(
          'A private directory of independent craftspeople — barbers, stylists, bodyworkers — who book by subscription.',
          style: AppTheme.sans(
            size: 15,
            color: AppTheme.inkSoft,
            height: 1.55,
          ),
        ),
      ],
    );
  }

  Widget _searchBar() {
    return Container(
      decoration: BoxDecoration(
        color: Colors.white,
        border: Border.all(color: AppTheme.ink),
      ),
      padding: const EdgeInsets.symmetric(horizontal: 16),
      child: TextField(
        onChanged: (v) {
          _query = v;
          _refresh();
        },
        style: AppTheme.sans(size: 14),
        decoration: InputDecoration(
          border: InputBorder.none,
          icon: const Icon(Icons.search, size: 18, color: AppTheme.muted),
          hintText: 'Search by craft, name, or neighborhood…',
          hintStyle: AppTheme.sans(size: 14, color: AppTheme.muted),
          contentPadding: const EdgeInsets.symmetric(vertical: 16),
        ),
      ),
    );
  }

  void _open(Vendor v) {
    Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => VendorScreen(api: widget.api, vendorId: v.id),
      ),
    ).then((_) => _refresh());
  }
}
