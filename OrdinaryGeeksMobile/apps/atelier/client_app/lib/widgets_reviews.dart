import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../theme.dart';
import '../widgets.dart';

class VendorReviewsSection extends StatefulWidget {
  final AtelierApi api;
  final String vendorId;
  const VendorReviewsSection({
    super.key,
    required this.api,
    required this.vendorId,
  });

  @override
  State<VendorReviewsSection> createState() => _VendorReviewsSectionState();
}

class _VendorReviewsSectionState extends State<VendorReviewsSection> {
  Future<List<Review>>? _future;

  @override
  void initState() {
    super.initState();
    _future = widget.api.vendorReviews(widget.vendorId, take: 5);
  }

  @override
  Widget build(BuildContext context) {
    return FutureBuilder<List<Review>>(
      future: _future,
      builder: (context, snap) {
        if (snap.connectionState == ConnectionState.waiting) {
          return const Padding(
            padding: EdgeInsets.symmetric(vertical: 32),
            child: LoadingView(),
          );
        }
        if (snap.hasError) return const SizedBox.shrink();
        final reviews = snap.data ?? const <Review>[];
        if (reviews.isEmpty) {
          return Container(
            padding: const EdgeInsets.all(24),
            decoration: BoxDecoration(
              color: Colors.white,
              border: Border.all(color: AppTheme.creamDeep),
            ),
            child: Text(
              'No reviews yet. Be the first to write one after your appointment.',
              style: AppTheme.serif(
                size: 16,
                style: FontStyle.italic,
                color: AppTheme.muted,
                height: 1.4,
              ),
            ),
          );
        }
        return Column(
          children: reviews.map((r) => _ReviewCard(review: r)).toList(),
        );
      },
    );
  }
}

class _ReviewCard extends StatelessWidget {
  final Review review;
  const _ReviewCard({required this.review});

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat('MMM d, y');
    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(
        color: Colors.white,
        border: Border.all(color: AppTheme.creamDeep),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              StarsRow(rating: review.rating, size: 14),
              const Spacer(),
              Text(
                fmt.format(review.createdAt.toLocal()),
                style: AppTheme.mono(size: 10),
              ),
            ],
          ),
          if (review.body != null && review.body!.isNotEmpty) ...[
            const SizedBox(height: 14),
            Text(
              review.body!,
              style: AppTheme.serif(
                size: 16,
                style: FontStyle.italic,
                color: AppTheme.inkSoft,
                height: 1.5,
              ),
            ),
          ],
          const SizedBox(height: 12),
          Text(
            '— ${review.clientName.isEmpty ? 'A client' : review.clientName}',
            style: AppTheme.mono(size: 11),
          ),
        ],
      ),
    );
  }
}

class StarsRow extends StatelessWidget {
  final int rating;
  final double size;
  final ValueChanged<int>? onChanged;
  const StarsRow({
    super.key,
    required this.rating,
    this.size = 18,
    this.onChanged,
  });

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: List.generate(5, (i) {
        final filled = i < rating;
        final star = Icon(
          filled ? Icons.star : Icons.star_border,
          size: size,
          color: filled ? AppTheme.ink : AppTheme.muted,
        );
        if (onChanged == null) {
          return Padding(
            padding: const EdgeInsets.only(right: 2),
            child: star,
          );
        }
        return GestureDetector(
          onTap: () => onChanged!(i + 1),
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 3),
            child: star,
          ),
        );
      }),
    );
  }
}
