import 'package:flutter/material.dart';
import '../models/models.dart';

class VerdictCard extends StatelessWidget {
  final DetectionResult detection;
  const VerdictCard({super.key, required this.detection});

  @override
  Widget build(BuildContext context) {
    final palette = _palette(detection.verdict);
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: palette.border, width: 1),
      ),
      color: palette.background,
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(children: [
              Icon(palette.icon, color: palette.foreground, size: 32),
              const SizedBox(width: 12),
              Text(
                _verdictLabel(detection.verdict),
                style: TextStyle(
                  fontSize: 22, fontWeight: FontWeight.bold,
                  color: palette.foreground,
                ),
              ),
            ]),
            const SizedBox(height: 12),
            Text(detection.headline, style: const TextStyle(fontSize: 16)),
            if (detection.advertisedDiscountPercent != null ||
                detection.trueDiscountPercent != null) ...[
              const SizedBox(height: 16),
              Row(children: [
                if (detection.advertisedDiscountPercent != null)
                  Expanded(child: _Stat(
                    label: 'Advertised',
                    value: '${detection.advertisedDiscountPercent!.toStringAsFixed(0)}% off',
                    strikethrough: true,
                  )),
                if (detection.trueDiscountPercent != null)
                  Expanded(child: _Stat(
                    label: 'Real discount',
                    value: '${detection.trueDiscountPercent!.toStringAsFixed(0)}% off',
                    color: palette.foreground,
                  )),
              ]),
            ],
            if (detection.flags.isNotEmpty) ...[
              const SizedBox(height: 16),
              const Text('What we found:',
                style: TextStyle(fontWeight: FontWeight.w600)),
              const SizedBox(height: 4),
              ...detection.flags.map((f) => Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
                  const Text('• '),
                  Expanded(child: Text(f, style: const TextStyle(fontSize: 13))),
                ]),
              )),
            ],
          ],
        ),
      ),
    );
  }

  String _verdictLabel(SaleVerdict v) => switch (v) {
        SaleVerdict.genuine => 'Real deal',
        SaleVerdict.marginal => 'Marginal',
        SaleVerdict.fake => 'Fake sale',
        SaleVerdict.insufficient => 'Need more data',
      };

  _VerdictPalette _palette(SaleVerdict v) => switch (v) {
        SaleVerdict.genuine => _VerdictPalette(
            background: const Color(0xFFE3F5EC),
            foreground: const Color(0xFF1F9B5E),
            border: const Color(0xFFB6E4CA),
            icon: Icons.verified,
          ),
        SaleVerdict.fake => _VerdictPalette(
            background: const Color(0xFFFDE6E6),
            foreground: const Color(0xFFD9322F),
            border: const Color(0xFFF5B5B3),
            icon: Icons.warning_amber_rounded,
          ),
        SaleVerdict.marginal => _VerdictPalette(
            background: const Color(0xFFFFF6E0),
            foreground: const Color(0xFFB8800F),
            border: const Color(0xFFE6CE92),
            icon: Icons.info_outline,
          ),
        SaleVerdict.insufficient => _VerdictPalette(
            background: const Color(0xFFF5F5F3),
            foreground: const Color(0xFF6B6B6B),
            border: const Color(0xFFE3E3E0),
            icon: Icons.help_outline,
          ),
      };
}

class _VerdictPalette {
  final Color background, foreground, border;
  final IconData icon;
  _VerdictPalette({required this.background, required this.foreground, required this.border, required this.icon});
}

class _Stat extends StatelessWidget {
  final String label, value;
  final bool strikethrough;
  final Color? color;
  const _Stat({required this.label, required this.value, this.strikethrough = false, this.color});

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(label, style: const TextStyle(fontSize: 11, color: Colors.black54, letterSpacing: 0.5)),
        const SizedBox(height: 4),
        Text(
          value,
          style: TextStyle(
            fontSize: 18,
            fontWeight: FontWeight.bold,
            color: color ?? Colors.black87,
            decoration: strikethrough ? TextDecoration.lineThrough : null,
          ),
        ),
      ],
    );
  }
}
