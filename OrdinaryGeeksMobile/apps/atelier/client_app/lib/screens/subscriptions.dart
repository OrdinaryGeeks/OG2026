import 'package:flutter/material.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../theme.dart';
import '../vendor_card.dart';
import '../widgets.dart';
import 'vendor.dart';

class SubscriptionsScreen extends StatefulWidget {
  final AtelierApi api;
  const SubscriptionsScreen({super.key, required this.api});

  @override
  State<SubscriptionsScreen> createState() => _SubscriptionsScreenState();
}

class _SubscriptionsScreenState extends State<SubscriptionsScreen> {
  Future<List<Vendor>>? _vendorsFuture;
  Future<List<Subscription>>? _subsFuture;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  void _refresh() {
    setState(() {
      _subsFuture = widget.api.mySubscriptions();
      _vendorsFuture = widget.api.listVendors();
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
          Text(
            'YOUR MEMBERSHIPS',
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
                const TextSpan(text: 'The '),
                TextSpan(
                  text: 'list',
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
          const SizedBox(height: 36),
          FutureBuilder<List<Subscription>>(
            future: _subsFuture,
            builder: (context, subSnap) {
              if (subSnap.connectionState == ConnectionState.waiting) {
                return const LoadingView();
              }
              if (subSnap.hasError) {
                return ErrorView(
                  message: subSnap.error.toString(),
                  onRetry: _refresh,
                );
              }
              return FutureBuilder<List<Vendor>>(
                future: _vendorsFuture,
                builder: (context, vSnap) {
                  if (vSnap.connectionState == ConnectionState.waiting) {
                    return const LoadingView();
                  }
                  final vendors = {for (final v in (vSnap.data ?? [])) v.id: v};
                  final subs = subSnap.data ?? [];
                  if (subs.isEmpty) {
                    return Container(
                      padding: const EdgeInsets.all(40),
                      alignment: Alignment.center,
                      decoration: BoxDecoration(
                        color: Colors.white,
                        border: Border.all(color: AppTheme.creamDeep),
                      ),
                      child: Text(
                        "You haven't subscribed to any ateliers yet.",
                        textAlign: TextAlign.center,
                        style: AppTheme.serif(
                          size: 16,
                          style: FontStyle.italic,
                          color: AppTheme.muted,
                          height: 1.5,
                        ),
                      ),
                    );
                  }
                  return Column(
                    children: subs
                        .where((s) => vendors[s.vendorId] != null)
                        .map(
                          (s) => Padding(
                            padding: const EdgeInsets.only(bottom: 16),
                            child: VendorCard(
                              vendor: vendors[s.vendorId]!,
                              sub: s,
                              onTap: () => Navigator.of(context)
                                  .push(
                                    MaterialPageRoute(
                                      builder: (_) => VendorScreen(
                                        api: widget.api,
                                        vendorId: s.vendorId,
                                      ),
                                    ),
                                  )
                                  .then((_) => _refresh()),
                            ),
                          ),
                        )
                        .toList(),
                  );
                },
              );
            },
          ),
        ],
      ),
    );
  }
}
