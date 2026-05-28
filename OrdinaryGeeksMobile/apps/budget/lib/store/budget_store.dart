// Mobile-side store. Holds the same domain data the web client holds in its
// Zustand store. Persists each slice to shared_preferences under the same
// `btm_*` keys the web client uses, so a snapshot built from the store has
// the same JSON shape as one captured from web localStorage.
//
// The store also retains any unknown `btm_*` blobs it received from a cloud
// snapshot (e.g. FICO state, weekly-view settings) so a round trip preserves
// them — even though mobile has no UI to read or edit those keys.

import 'dart:async';
import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../models/models.dart';
import '../models/format.dart';
import '../sync/state_transfer.dart';

class BudgetStore extends ChangeNotifier {
  BudgetStore._(this._prefs);

  static Future<BudgetStore> load() async {
    final prefs = await SharedPreferences.getInstance();
    final s = BudgetStore._(prefs);
    s._hydrate();
    return s;
  }

  final SharedPreferences _prefs;

  // Local-only key tracking the cloud revision this device last synced, for
  // optimistic concurrency on upload. Not part of the snapshot (never synced).
  static const String _kRevision = 'btm_sync_revision';

  // Keys mobile carries through sync but has no UI to edit (weekly view, FICO,
  // allocations). Used both when hydrating and when applying a cloud snapshot.
  static const List<String> _passthroughKeys = [
    kAllocs, kWvBal, kWvStart, kWvWeeks, kWvBiRef, kWvPlan, kWvLocks,
    kWvPaid, kWvDone, kWvBalanceOverrides, kWvCashOverrides, kFicoState,
  ];

  // ── In-memory state ──
  List<Income>              _incomes  = [];
  List<Bill>                _bills    = [];
  List<Expense>             _expenses = [];
  List<AccountabilityEntry> _accountability = [];
  double _savingsGoal = 0;
  int?   _cloudRevision;

  // Opaque blobs we don't edit but want to round-trip through sync:
  final Map<String, dynamic> _passthrough = {};

  // ── Read access ──
  List<Income>              get incomes        => List.unmodifiable(_incomes);
  List<Bill>                get bills          => List.unmodifiable(_bills);
  List<Expense>             get expenses       => List.unmodifiable(_expenses);
  List<AccountabilityEntry> get accountability => List.unmodifiable(_accountability);
  double                    get savingsGoal    => _savingsGoal;

  /// The cloud revision this device last loaded/saved, or null if it has never
  /// synced. Sent as `expectedRevision` on upload for optimistic concurrency.
  int? get cloudRevision => _cloudRevision;

  Future<void> setCloudRevision(int? rev) async {
    _cloudRevision = rev;
    if (rev == null) {
      await _prefs.remove(_kRevision);
    } else {
      await _prefs.setInt(_kRevision, rev);
    }
  }

  // ── Derived selectors ──

  double get monthlyIncome => _incomes.fold(0, (s, i) => s + toMonthlyFromPeriod(i.amount, i.period));
  double get monthlyBills  => _bills.fold(0, (s, b) => s + toMonthlyFromPeriod(b.amount, b.frequency));
  double get monthlyPlanned => _expenses.where((e) => e.type == ExpenseType.planned)
                                .fold(0, (s, e) => s + toMonthlyFromExpense(e.amount, e.frequency));
  double get monthlyUnplanned => _expenses.where((e) => e.type == ExpenseType.unplanned)
                                  .fold(0, (s, e) => s + toMonthlyFromExpense(e.amount, e.frequency));
  double get monthlySavings  => monthlyIncome - monthlyBills - monthlyPlanned - monthlyUnplanned;
  double get monthlyInterest => _bills.fold(0.0, (s, b) {
    if (b.balance > 0 && b.interestRate > 0) {
      return s + (b.balance * (b.interestRate / 100)) / 12;
    }
    return s;
  });

  // ── Hydrate from prefs ──

  void _hydrate() {
    _incomes        = _readList(kIncomes,        Income.fromJson);
    _bills          = _readList(kBills,          Bill.fromJson);
    _expenses       = _readList(kExpenses,       Expense.fromJson);
    _accountability = _readList(kAccountability, AccountabilityEntry.fromJson);
    _savingsGoal    = _readDouble(kGoal);
    _cloudRevision  = _prefs.getInt(_kRevision);

    // Pull through anything stored under known but unhandled keys
    for (final key in _passthroughKeys) {
      final raw = _prefs.getString(key);
      if (raw != null) {
        try { _passthrough[key] = jsonDecode(raw); } catch (_) {}
      }
    }
  }

  List<T> _readList<T>(String key, T Function(Map<String, dynamic>) fromJson) {
    final raw = _prefs.getString(key);
    if (raw == null) return [];
    try {
      final decoded = jsonDecode(raw);
      if (decoded is List) {
        return decoded.whereType<Map>()
          .map((m) => fromJson(Map<String, dynamic>.from(m)))
          .toList();
      }
    } catch (_) {}
    return [];
  }

  double _readDouble(String key) {
    final raw = _prefs.getString(key);
    if (raw == null) return 0;
    try {
      final decoded = jsonDecode(raw);
      if (decoded is num) return decoded.toDouble();
    } catch (_) {}
    return 0;
  }

  // ── Per-slice persistence (matches web client keys) ──

  Future<void> _saveIncomes()  async => _saveJson(kIncomes,        _incomes.map((i) => i.toJson()).toList());
  Future<void> _saveBills()    async => _saveJson(kBills,          _bills.map((b) => b.toJson()).toList());
  Future<void> _saveExpenses() async => _saveJson(kExpenses,       _expenses.map((e) => e.toJson()).toList());
  Future<void> _saveAccount()  async => _saveJson(kAccountability, _accountability.map((e) => e.toJson()).toList());
  Future<void> _saveGoal()     async => _saveJson(kGoal,           _savingsGoal);

  Future<void> _saveJson(String key, Object? value) async {
    await _prefs.setString(key, jsonEncode(value));
  }

  // ── Mutations ──

  void addIncome(Income i)    { _incomes.add(i);    _saveIncomes();  notifyListeners(); }
  void updateIncome(Income i) { final idx = _incomes.indexWhere((x) => x.id == i.id); if (idx >= 0) { _incomes[idx] = i; _saveIncomes(); notifyListeners(); } }
  void removeIncome(String id){ _incomes.removeWhere((x) => x.id == id); _saveIncomes(); notifyListeners(); }

  void addBill(Bill b)    { _bills.add(b);    _saveBills(); notifyListeners(); }
  void updateBill(Bill b) { final idx = _bills.indexWhere((x) => x.id == b.id); if (idx >= 0) { _bills[idx] = b; _saveBills(); notifyListeners(); } }
  void removeBill(String id){ _bills.removeWhere((x) => x.id == id); _saveBills(); notifyListeners(); }

  void addExpense(Expense e)    { _expenses.add(e);    _saveExpenses(); notifyListeners(); }
  void updateExpense(Expense e) { final idx = _expenses.indexWhere((x) => x.id == e.id); if (idx >= 0) { _expenses[idx] = e; _saveExpenses(); notifyListeners(); } }
  void removeExpense(String id){ _expenses.removeWhere((x) => x.id == id); _saveExpenses(); notifyListeners(); }

  void addAccountability(AccountabilityEntry e)    { _accountability.add(e);    _saveAccount(); notifyListeners(); }
  void updateAccountability(AccountabilityEntry e) { final idx = _accountability.indexWhere((x) => x.id == e.id); if (idx >= 0) { _accountability[idx] = e; _saveAccount(); notifyListeners(); } }
  void removeAccountability(String id){ _accountability.removeWhere((x) => x.id == id); _saveAccount(); notifyListeners(); }

  void setSavingsGoal(double n) { _savingsGoal = n; _saveGoal(); notifyListeners(); }

  // ── Snapshot ──

  /// Build the cross-platform snapshot. Includes the data this app edits PLUS
  /// any passthrough keys (e.g. FICO state) that came in from a prior cloud load,
  /// so we don't accidentally wipe them when the user uploads.
  AppStateSnapshot toSnapshot() {
    final data = <String, dynamic>{
      kIncomes:        _incomes.map((i) => i.toJson()).toList(),
      kBills:          _bills.map((b) => b.toJson()).toList(),
      kExpenses:       _expenses.map((e) => e.toJson()).toList(),
      kAccountability: _accountability.map((e) => e.toJson()).toList(),
      kGoal:           _savingsGoal,
      ..._passthrough,
    };
    return AppStateSnapshot(
      version:  1,
      exported: DateTime.now().toUtc().toIso8601String(),
      data:     data,
    );
  }

  /// Replace all local data with a snapshot pulled from the cloud. Mirrors the
  /// web client's `applyState`: known keys are cleared first, then repopulated
  /// from whatever the snapshot carried (so a key absent in the snapshot ends
  /// up absent here too). Persists every slice so the change survives a restart.
  Future<void> applySnapshot(AppStateSnapshot snap) async {
    final data = snap.data;

    _incomes        = _listFromData(data, kIncomes,        Income.fromJson);
    _bills          = _listFromData(data, kBills,          Bill.fromJson);
    _expenses       = _listFromData(data, kExpenses,       Expense.fromJson);
    _accountability = _listFromData(data, kAccountability, AccountabilityEntry.fromJson);
    _savingsGoal    = (data[kGoal] is num) ? (data[kGoal] as num).toDouble() : 0;

    _passthrough.clear();
    for (final key in _passthroughKeys) {
      if (data.containsKey(key) && data[key] != null) _passthrough[key] = data[key];
    }

    await Future.wait([
      _saveIncomes(),
      _saveBills(),
      _saveExpenses(),
      _saveAccount(),
      _saveGoal(),
    ]);
    for (final key in _passthroughKeys) {
      if (_passthrough.containsKey(key)) {
        await _prefs.setString(key, jsonEncode(_passthrough[key]));
      } else {
        await _prefs.remove(key);
      }
    }

    notifyListeners();
  }

  List<T> _listFromData<T>(
      Map<String, dynamic> data, String key, T Function(Map<String, dynamic>) fromJson) {
    final v = data[key];
    if (v is List) {
      return v.whereType<Map>()
          .map((m) => fromJson(Map<String, dynamic>.from(m)))
          .toList();
    }
    return [];
  }
}
