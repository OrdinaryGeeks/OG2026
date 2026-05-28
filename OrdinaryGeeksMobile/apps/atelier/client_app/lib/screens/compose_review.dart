import 'package:flutter/material.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../services/pending_action_queue.dart';
import '../theme.dart';
import '../widgets.dart';
import '../widgets_reviews.dart';

class ComposeReviewScreen extends StatefulWidget {
  final AtelierApi api;
  final Booking booking;
  final Review? existing;

  const ComposeReviewScreen({
    super.key,
    required this.api,
    required this.booking,
    this.existing,
  });

  @override
  State<ComposeReviewScreen> createState() => _ComposeReviewScreenState();
}

class _ComposeReviewScreenState extends State<ComposeReviewScreen> {
  late int _rating = widget.existing?.rating ?? 5;
  late final _body = TextEditingController(text: widget.existing?.body ?? '');
  bool _saving = false;

  @override
  void dispose() {
    _body.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    setState(() => _saving = true);

    final body = _body.text.trim().isEmpty ? null : _body.text.trim();
    final pending = widget.existing == null
        ? PendingAction(
            id: '',
            kind: PendingActionKind.reviewCreate,
            queuedAt: DateTime.now(),
            bookingId: widget.booking.id,
            rating: _rating,
            body: body,
          )
        : PendingAction(
            id: '',
            kind: PendingActionKind.reviewUpdate,
            queuedAt: DateTime.now(),
            reviewId: widget.existing!.id,
            rating: _rating,
            body: body,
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
      setState(() => _saving = false);
      return;
    }

    try {
      if (widget.existing == null) {
        await widget.api.createReview(
          bookingId: widget.booking.id,
          rating: _rating,
          body: body,
        );
      } else {
        await widget.api.updateReview(
          id: widget.existing!.id,
          rating: _rating,
          body: body,
        );
      }
      await PendingActionQueue.instance.remove(queueId);
      if (!mounted) return;
      Navigator.of(context).pop(true);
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
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final b = widget.booking;
    return Scaffold(
      appBar: AppBar(
        leading: IconButton(
          icon: const Icon(Icons.arrow_back, size: 20),
          onPressed: () => Navigator.of(context).pop(),
        ),
        title: Text(
          (widget.existing == null ? 'WRITE REVIEW' : 'EDIT REVIEW'),
          style: AppTheme.mono(size: 10, letterSpacing: 1.4),
        ),
      ),
      body: ListView(
        padding: const EdgeInsets.fromLTRB(20, 16, 20, 40),
        children: [
          Text(b.vendorName.toUpperCase(),
              style: AppTheme.mono(size: 10, letterSpacing: 1.5)),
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
                const TextSpan(text: 'How was '),
                TextSpan(
                  text: b.serviceName,
                  style: AppTheme.serif(
                    size: 36,
                    style: FontStyle.italic,
                    color: AppTheme.inkSoft,
                    letterSpacing: -1.0,
                  ),
                ),
                const TextSpan(text: '?'),
              ],
            ),
          ),
          const SizedBox(height: 32),
          Text('YOUR RATING',
              style: AppTheme.mono(size: 10, letterSpacing: 1.4)),
          const SizedBox(height: 12),
          StarsRow(
            rating: _rating,
            size: 32,
            onChanged: (n) => setState(() => _rating = n),
          ),
          const SizedBox(height: 28),
          Text('A FEW WORDS  (OPTIONAL)',
              style: AppTheme.mono(size: 10, letterSpacing: 1.4)),
          const SizedBox(height: 8),
          Container(
            decoration: BoxDecoration(
              color: Colors.white,
              border: Border.all(color: AppTheme.ink),
            ),
            padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 4),
            child: TextField(
              controller: _body,
              maxLines: 6,
              minLines: 4,
              maxLength: 2000,
              style: AppTheme.serif(
                size: 16,
                style: FontStyle.italic,
                height: 1.5,
              ),
              decoration: InputDecoration(
                border: InputBorder.none,
                hintText: 'What stood out?',
                hintStyle: AppTheme.serif(
                  size: 16,
                  style: FontStyle.italic,
                  color: AppTheme.muted,
                ),
                counterStyle: AppTheme.mono(size: 10),
              ),
            ),
          ),
          const SizedBox(height: 28),
          PrimaryButton(
            label: _saving
                ? 'Saving…'
                : (widget.existing == null ? 'Publish review' : 'Save changes'),
            onPressed: _saving ? null : _save,
            expand: true,
          ),
        ],
      ),
    );
  }
}
