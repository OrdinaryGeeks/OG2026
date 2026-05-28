// Domain models for the Budget mobile app.
//
// IMPORTANT: the JSON shape of these classes — field names, types, optional-vs-required
// — MUST match `OrdinaryGeeksFrontend/src/sections/budget/types/models.ts`. The mobile
// app captures the same snapshot the web app produces, encrypts it, and ships it up;
// the web side decrypts and applies it. Any drift in field names breaks sync.

enum Period { weekly, biweekly, monthly, quarterly, yearly }
enum ExpenseFrequency { weekly, biweekly, monthly, yearly, oneTime }

/// Wire-format string for [Period]. Matches the web client exactly.
String periodToJson(Period p) {
  switch (p) {
    case Period.weekly:    return 'weekly';
    case Period.biweekly:  return 'biweekly';
    case Period.monthly:   return 'monthly';
    case Period.quarterly: return 'quarterly';
    case Period.yearly:    return 'yearly';
  }
}

Period periodFromJson(String? s) {
  switch (s) {
    case 'weekly':    return Period.weekly;
    case 'biweekly':  return Period.biweekly;
    case 'quarterly': return Period.quarterly;
    case 'yearly':    return Period.yearly;
    case 'monthly':
    default:          return Period.monthly;
  }
}

String expenseFrequencyToJson(ExpenseFrequency f) {
  switch (f) {
    case ExpenseFrequency.weekly:   return 'weekly';
    case ExpenseFrequency.biweekly: return 'biweekly';
    case ExpenseFrequency.monthly:  return 'monthly';
    case ExpenseFrequency.yearly:   return 'yearly';
    case ExpenseFrequency.oneTime:  return 'one-time';
  }
}

ExpenseFrequency expenseFrequencyFromJson(String? s) {
  switch (s) {
    case 'weekly':   return ExpenseFrequency.weekly;
    case 'biweekly': return ExpenseFrequency.biweekly;
    case 'yearly':   return ExpenseFrequency.yearly;
    case 'one-time': return ExpenseFrequency.oneTime;
    case 'monthly':
    default:         return ExpenseFrequency.monthly;
  }
}

String periodLabel(Period p) {
  switch (p) {
    case Period.weekly:    return 'Weekly';
    case Period.biweekly:  return 'Bi-weekly';
    case Period.monthly:   return 'Monthly';
    case Period.quarterly: return 'Quarterly';
    case Period.yearly:    return 'Yearly';
  }
}

String expenseFrequencyLabel(ExpenseFrequency f) {
  switch (f) {
    case ExpenseFrequency.weekly:   return 'Weekly';
    case ExpenseFrequency.biweekly: return 'Bi-weekly';
    case ExpenseFrequency.monthly:  return 'Monthly';
    case ExpenseFrequency.yearly:   return 'Yearly';
    case ExpenseFrequency.oneTime:  return 'One-time';
  }
}

// ── Income ───────────────────────────────────────────────────────────────────

class Income {
  Income({required this.id, required this.name, required this.amount, required this.period});

  final String id;
  String  name;
  double  amount;
  Period  period;

  Map<String, dynamic> toJson() => {
    'id':     id,
    'name':   name,
    'amount': amount,
    'period': periodToJson(period),
  };

  factory Income.fromJson(Map<String, dynamic> j) => Income(
    id:     (j['id'] ?? '').toString(),
    name:   (j['name'] ?? '').toString(),
    amount: (j['amount'] as num?)?.toDouble() ?? 0.0,
    period: periodFromJson(j['period'] as String?),
  );

  Income copyWith({String? name, double? amount, Period? period}) =>
    Income(id: id, name: name ?? this.name, amount: amount ?? this.amount, period: period ?? this.period);
}

// ── Bill ─────────────────────────────────────────────────────────────────────

class Bill {
  Bill({
    required this.id, required this.name, required this.amount,
    required this.interestRate, required this.balance, required this.frequency,
    this.dueDay, this.startDate,
  });

  final String id;
  String  name;
  double  amount;
  double  interestRate;
  double  balance;
  Period  frequency;
  int?    dueDay;       // 1–31
  String? startDate;    // ISO YYYY-MM-DD; anchors quarterly/yearly/biweekly

  Map<String, dynamic> toJson() => {
    'id':           id,
    'name':         name,
    'amount':       amount,
    'interestRate': interestRate,
    'balance':      balance,
    'frequency':    periodToJson(frequency),
    if (dueDay    != null) 'dueDay':    dueDay,
    if (startDate != null) 'startDate': startDate,
  };

  factory Bill.fromJson(Map<String, dynamic> j) => Bill(
    id:           (j['id'] ?? '').toString(),
    name:         (j['name'] ?? '').toString(),
    amount:       (j['amount']       as num?)?.toDouble() ?? 0.0,
    interestRate: (j['interestRate'] as num?)?.toDouble() ?? 0.0,
    balance:      (j['balance']      as num?)?.toDouble() ?? 0.0,
    frequency:    periodFromJson(j['frequency'] as String?),
    dueDay:       (j['dueDay'] as num?)?.toInt(),
    startDate:    j['startDate'] as String?,
  );

  Bill copyWith({
    String? name, double? amount, double? interestRate, double? balance,
    Period? frequency, int? dueDay, String? startDate,
  }) => Bill(
    id: id,
    name: name ?? this.name,
    amount: amount ?? this.amount,
    interestRate: interestRate ?? this.interestRate,
    balance: balance ?? this.balance,
    frequency: frequency ?? this.frequency,
    dueDay: dueDay ?? this.dueDay,
    startDate: startDate ?? this.startDate,
  );
}

// ── Expense ──────────────────────────────────────────────────────────────────

enum ExpenseType { planned, unplanned }

String expenseTypeToJson(ExpenseType t) => t == ExpenseType.planned ? 'planned' : 'unplanned';
ExpenseType expenseTypeFromJson(String? s) => s == 'unplanned' ? ExpenseType.unplanned : ExpenseType.planned;

class Expense {
  Expense({
    required this.id, required this.name, required this.amount,
    required this.type, required this.frequency, this.dueDate,
  });

  final String id;
  String           name;
  double           amount;
  ExpenseType      type;
  ExpenseFrequency frequency;
  String?          dueDate;    // ISO date, only relevant for one-time

  Map<String, dynamic> toJson() => {
    'id':        id,
    'name':      name,
    'amount':    amount,
    'type':      expenseTypeToJson(type),
    'frequency': expenseFrequencyToJson(frequency),
    if (dueDate != null) 'dueDate': dueDate,
  };

  factory Expense.fromJson(Map<String, dynamic> j) => Expense(
    id:        (j['id'] ?? '').toString(),
    name:      (j['name'] ?? '').toString(),
    amount:    (j['amount'] as num?)?.toDouble() ?? 0.0,
    type:      expenseTypeFromJson(j['type'] as String?),
    frequency: expenseFrequencyFromJson(j['frequency'] as String?),
    dueDate:   j['dueDate'] as String?,
  );

  Expense copyWith({
    String? name, double? amount, ExpenseType? type,
    ExpenseFrequency? frequency, String? dueDate,
  }) => Expense(
    id: id,
    name: name ?? this.name,
    amount: amount ?? this.amount,
    type: type ?? this.type,
    frequency: frequency ?? this.frequency,
    dueDate: dueDate ?? this.dueDate,
  );
}

// ── Accountability entry ─────────────────────────────────────────────────────

class AccountabilityEntry {
  AccountabilityEntry({
    required this.id, required this.date, required this.amount,
    required this.category, required this.note,
  });

  final String id;
  String date;       // ISO YYYY-MM-DD
  double amount;
  String category;
  String note;

  Map<String, dynamic> toJson() => {
    'id':       id,
    'date':     date,
    'amount':   amount,
    'category': category,
    'note':     note,
  };

  factory AccountabilityEntry.fromJson(Map<String, dynamic> j) => AccountabilityEntry(
    id:       (j['id'] ?? '').toString(),
    date:     (j['date'] ?? '').toString(),
    amount:   (j['amount'] as num?)?.toDouble() ?? 0.0,
    category: (j['category'] ?? '').toString(),
    note:     (j['note'] ?? '').toString(),
  );

  AccountabilityEntry copyWith({String? date, double? amount, String? category, String? note}) =>
    AccountabilityEntry(
      id: id,
      date: date ?? this.date,
      amount: amount ?? this.amount,
      category: category ?? this.category,
      note: note ?? this.note,
    );
}
