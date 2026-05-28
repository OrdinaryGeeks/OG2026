import 'dart:math';
import 'package:intl/intl.dart';
import '../models/models.dart';

final _usd0 = NumberFormat.currency(locale: 'en_US', symbol: r'$', decimalDigits: 0);
final _usd2 = NumberFormat.currency(locale: 'en_US', symbol: r'$', decimalDigits: 2);

String fmt(num n)     => _usd0.format(n);
String fmtFull(num n) => _usd2.format(n);

final _random = Random.secure();

/// Compact short ID. Same shape as the JS `Math.random().toString(36).slice(2)`
/// the web client uses, so generated IDs feel consistent across platforms.
String uid() {
  // 9 alphanumeric chars — collision-safe at the scale of a personal app.
  const chars = 'abcdefghijklmnopqrstuvwxyz0123456789';
  return List<String>.generate(11, (_) => chars[_random.nextInt(chars.length)]).join();
}

/// Convert any periodic amount to monthly equivalent. One-time → 0.
double toMonthlyFromPeriod(double amount, Period p) {
  switch (p) {
    case Period.weekly:    return (amount * 52) / 12;
    case Period.biweekly:  return (amount * 26) / 12;
    case Period.monthly:   return amount;
    case Period.quarterly: return amount / 3;
    case Period.yearly:    return amount / 12;
  }
}

double toMonthlyFromExpense(double amount, ExpenseFrequency f) {
  switch (f) {
    case ExpenseFrequency.weekly:   return (amount * 52) / 12;
    case ExpenseFrequency.biweekly: return (amount * 26) / 12;
    case ExpenseFrequency.monthly:  return amount;
    case ExpenseFrequency.yearly:   return amount / 12;
    case ExpenseFrequency.oneTime:  return 0;
  }
}

/// Convert a [DateTime] to an ISO `YYYY-MM-DD` string.
String toIsoDate(DateTime d) {
  final y  = d.year.toString().padLeft(4, '0');
  final m  = d.month.toString().padLeft(2, '0');
  final dd = d.day.toString().padLeft(2, '0');
  return '$y-$m-$dd';
}

/// Today as an ISO `YYYY-MM-DD` string (local time).
String todayIso() => toIsoDate(DateTime.now());

/// Parse an ISO `YYYY-MM-DD` date safely. Returns null on bad input.
DateTime? tryParseIsoDate(String? s) {
  if (s == null || s.isEmpty) return null;
  return DateTime.tryParse(s);
}
