import 'package:flutter/material.dart';
import 'theme.dart';

// ──────────────────────────────────────────────────────────────
class SectionHead extends StatelessWidget {
  final String number;
  final String title;
  final String? meta;
  const SectionHead({
    super.key,
    required this.number,
    required this.title,
    this.meta,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.only(bottom: 14),
      margin: const EdgeInsets.only(bottom: 20),
      decoration: const BoxDecoration(
        border: Border(bottom: BorderSide(color: AppTheme.creamDeep)),
      ),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.end,
        children: [
          Padding(
            padding: const EdgeInsets.only(right: 12, bottom: 6),
            child: Text(number, style: AppTheme.mono(size: 11)),
          ),
          Expanded(
            child: Text(
              title,
              style: AppTheme.serif(
                size: 24,
                style: FontStyle.italic,
                letterSpacing: -0.4,
              ),
            ),
          ),
          if (meta != null)
            Padding(
              padding: const EdgeInsets.only(bottom: 6),
              child: Text(meta!, style: AppTheme.mono(size: 11)),
            ),
        ],
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class PrimaryButton extends StatelessWidget {
  final String label;
  final VoidCallback? onPressed;
  final IconData? trailing;
  final bool expand;

  const PrimaryButton({
    super.key,
    required this.label,
    required this.onPressed,
    this.trailing = Icons.chevron_right,
    this.expand = false,
  });

  @override
  Widget build(BuildContext context) {
    final disabled = onPressed == null;
    final btn = GestureDetector(
      onTap: onPressed,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 22, vertical: 14),
        color: disabled ? AppTheme.muted : AppTheme.ink,
        child: Row(
          mainAxisAlignment:
              expand ? MainAxisAlignment.center : MainAxisAlignment.start,
          mainAxisSize: expand ? MainAxisSize.max : MainAxisSize.min,
          children: [
            Text(
              label,
              style: AppTheme.sans(
                size: 13,
                color: AppTheme.cream,
                letterSpacing: 0.3,
              ),
            ),
            if (trailing != null) ...[
              const SizedBox(width: 8),
              Icon(trailing, size: 16, color: AppTheme.cream),
            ],
          ],
        ),
      ),
    );
    return expand ? SizedBox(width: double.infinity, child: btn) : btn;
  }
}

// ──────────────────────────────────────────────────────────────
class OutlineButton extends StatelessWidget {
  final String label;
  final VoidCallback? onPressed;
  const OutlineButton({super.key, required this.label, this.onPressed});

  @override
  Widget build(BuildContext context) {
    final disabled = onPressed == null;
    return GestureDetector(
      onTap: onPressed,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 10),
        decoration: BoxDecoration(
          border: Border.all(color: disabled ? AppTheme.muted : AppTheme.ink),
        ),
        child: Text(
          label,
          style: AppTheme.sans(
            size: 12,
            color: disabled ? AppTheme.muted : AppTheme.ink,
            letterSpacing: 0.3,
          ),
        ),
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class StatusPill extends StatelessWidget {
  final String label;
  final Color bg;
  final Color fg;
  const StatusPill({
    super.key,
    required this.label,
    required this.bg,
    required this.fg,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
      color: bg,
      child: Text(
        label.toUpperCase(),
        style: AppTheme.mono(size: 9, color: fg, letterSpacing: 1.4),
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class LoadingView extends StatelessWidget {
  const LoadingView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Center(
      child: Padding(
        padding: EdgeInsets.all(40),
        child: SizedBox(
          width: 28,
          height: 28,
          child: CircularProgressIndicator(
            strokeWidth: 1.5,
            color: AppTheme.ink,
          ),
        ),
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class ErrorView extends StatelessWidget {
  final String message;
  final VoidCallback? onRetry;
  const ErrorView({super.key, required this.message, this.onRetry});

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.all(32),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            'COULDN\'T LOAD',
            style: AppTheme.mono(size: 10, letterSpacing: 1.5),
          ),
          const SizedBox(height: 8),
          Text(
            message,
            style: AppTheme.serif(
              size: 18,
              style: FontStyle.italic,
              color: AppTheme.inkSoft,
              height: 1.4,
            ),
          ),
          if (onRetry != null) ...[
            const SizedBox(height: 16),
            OutlineButton(label: 'Try again', onPressed: onRetry),
          ],
        ],
      ),
    );
  }
}
