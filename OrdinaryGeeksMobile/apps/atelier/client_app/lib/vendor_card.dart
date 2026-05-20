import 'package:flutter/material.dart';
import 'api_models.dart';
import 'theme.dart';

class VendorCard extends StatelessWidget {
  final Vendor vendor;
  final Subscription? sub;
  final VoidCallback onTap;

  const VendorCard({
    super.key,
    required this.vendor,
    this.sub,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        decoration: BoxDecoration(
          color: Colors.white,
          border: Border.all(color: AppTheme.creamDeep),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Container(
              height: 130,
              color: AppTheme.colorFromHex(vendor.paletteBg),
              padding: const EdgeInsets.all(20),
              child: Stack(
                children: [
                  Align(
                    alignment: Alignment.bottomLeft,
                    child: Icon(
                      AppTheme.iconFromKey(vendor.iconKey),
                      size: 28,
                      color: AppTheme.colorFromHex(vendor.paletteAccent),
                    ),
                  ),
                  Align(
                    alignment: Alignment.topRight,
                    child: Transform.rotate(
                      angle: -0.5,
                      child: Icon(
                        Icons.north_east,
                        size: 18,
                        color: AppTheme.colorFromHex(vendor.paletteAccent),
                      ),
                    ),
                  ),
                  if (sub != null)
                    Align(
                      alignment: Alignment.topLeft,
                      child: _SubPill(status: sub!.status),
                    ),
                ],
              ),
            ),
            Padding(
              padding: const EdgeInsets.all(20),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    vendor.craft.toUpperCase(),
                    style: AppTheme.mono(size: 10, letterSpacing: 1.4),
                  ),
                  const SizedBox(height: 8),
                  Text(
                    vendor.name,
                    style: AppTheme.serif(
                      size: 24,
                      height: 1.1,
                      letterSpacing: -0.3,
                    ),
                  ),
                  const SizedBox(height: 10),
                  Text(
                    vendor.bio,
                    style: AppTheme.sans(
                      size: 13,
                      color: AppTheme.inkSoft,
                      height: 1.5,
                    ),
                  ),
                  const SizedBox(height: 16),
                  Container(
                    padding: const EdgeInsets.only(top: 14),
                    decoration: const BoxDecoration(
                      border:
                          Border(top: BorderSide(color: AppTheme.creamDeep)),
                    ),
                    child: Wrap(
                      spacing: 14,
                      runSpacing: 6,
                      children: [
                        _Meta(icon: Icons.place_outlined, text: vendor.location),
                        _Meta(icon: Icons.star, text: vendor.rating.toString()),
                        if (vendor.waitlist > 0)
                          _Meta(
                            icon: Icons.hourglass_empty,
                            text: '${vendor.waitlist} waiting',
                          ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _SubPill extends StatelessWidget {
  final SubStatus status;
  const _SubPill({required this.status});

  @override
  Widget build(BuildContext context) {
    final approved = status == SubStatus.approved;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      color: approved ? const Color(0xFFE8E4D8) : AppTheme.pendingBg,
      child: Text(
        approved ? '◉ MEMBER' : '◌ PENDING',
        style: AppTheme.mono(
          size: 9,
          color: approved ? AppTheme.ink : AppTheme.pendingText,
          letterSpacing: 1.2,
        ),
      ),
    );
  }
}

class _Meta extends StatelessWidget {
  final IconData icon;
  final String text;
  const _Meta({required this.icon, required this.text});

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(icon, size: 11, color: AppTheme.muted),
        const SizedBox(width: 4),
        Text(text, style: AppTheme.mono(size: 10)),
      ],
    );
  }
}
