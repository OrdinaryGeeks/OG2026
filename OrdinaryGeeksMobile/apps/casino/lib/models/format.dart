import 'package:intl/intl.dart';

final NumberFormat _usd = NumberFormat.currency(locale: 'en_US', symbol: '\$');

String money(num n) => _usd.format(n);

/// Signed money for net values: "+$60.00" / "-$25.00".
String signedMoney(num n) {
  final s = _usd.format(n.abs());
  return n < 0 ? '-$s' : '+$s';
}

String duration(int minutes) {
  if (minutes < 60) return '${minutes}m';
  final h = minutes ~/ 60;
  final m = minutes % 60;
  return m == 0 ? '${h}h' : '${h}h ${m}m';
}
