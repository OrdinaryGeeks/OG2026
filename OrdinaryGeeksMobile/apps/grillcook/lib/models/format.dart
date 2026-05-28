/// Display helpers, matching the React section's lib/format.ts.

String fmtTemp(int? f) => f == null ? '—' : '$f°F';

String fmtMinutes(int? m) {
  if (m == null) return '—';
  if (m < 60) return '$m min';
  final h = m ~/ 60;
  final rem = m % 60;
  return rem > 0 ? '${h}h ${rem}min' : '${h}h';
}

/// Seconds → "h:mm:ss" or "mm:ss" (always two-digit seconds).
String fmtClock(int seconds) {
  final total = seconds < 0 ? 0 : seconds;
  final s = total % 60;
  final m = (total ~/ 60) % 60;
  final h = total ~/ 3600;
  String pad(int n) => n.toString().padLeft(2, '0');
  return h > 0 ? '$h:${pad(m)}:${pad(s)}' : '$m:${pad(s)}';
}
