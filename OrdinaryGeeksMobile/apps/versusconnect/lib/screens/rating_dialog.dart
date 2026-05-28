import 'package:flutter/material.dart';

enum RatingKind { event, player }

class RatingDialog extends StatefulWidget {
  const RatingDialog({super.key, required this.kind, this.playerName});
  final RatingKind kind;
  final String? playerName;

  @override
  State<RatingDialog> createState() => _RatingDialogState();
}

class _RatingDialogState extends State<RatingDialog> {
  int? _stars;
  int? _reliability;
  int? _fun;
  final _comment = TextEditingController();

  @override
  void dispose() {
    _comment.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final title = widget.kind == RatingKind.event
        ? 'Rate this event'
        : 'Rate ${widget.playerName ?? 'player'}';
    return AlertDialog(
      title: Text(title),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (widget.kind == RatingKind.event)
              _StarRow(label: 'Stars', value: _stars, onChanged: (v) => setState(() => _stars = v))
            else ...[
              _StarRow(
                  label: 'Reliability (showed up?)',
                  value: _reliability,
                  onChanged: (v) => setState(() => _reliability = v)),
              const SizedBox(height: 8),
              _StarRow(label: 'Fun', value: _fun, onChanged: (v) => setState(() => _fun = v)),
            ],
            const SizedBox(height: 12),
            TextField(
              controller: _comment,
              decoration: const InputDecoration(labelText: 'Comment (optional)'),
              maxLines: 3,
            ),
          ],
        ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.of(context).pop(), child: const Text('Cancel')),
        FilledButton(
          onPressed: () {
            Navigator.of(context).pop((
              stars: _stars,
              reliability: _reliability,
              fun: _fun,
              comment: _comment.text.trim().isEmpty ? null : _comment.text.trim(),
            ));
          },
          child: const Text('Save'),
        ),
      ],
    );
  }
}

class _StarRow extends StatelessWidget {
  const _StarRow({required this.label, required this.value, required this.onChanged});
  final String label;
  final int? value;
  final ValueChanged<int> onChanged;

  @override
  Widget build(BuildContext context) {
    return Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
      Text(label),
      Row(
        children: List.generate(5, (i) {
          final star = i + 1;
          return IconButton(
            onPressed: () => onChanged(star),
            icon: Icon(value != null && value! >= star ? Icons.star : Icons.star_border,
                color: Colors.amber),
          );
        }),
      ),
    ]);
  }
}
