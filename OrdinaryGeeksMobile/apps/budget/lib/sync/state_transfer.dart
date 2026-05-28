// ─────────────────────────────────────────────────────────────────────────────
// Snapshot shape used for cross-device sync.
//
// CONTRACT — this MUST match `OrdinaryGeeksFrontend/src/sections/budget/lib/state-transfer.ts`.
// The web client decrypts a mobile upload and feeds it through its own
// `applyState()`, which expects exactly this shape:
//
//   {
//     "version":  1,
//     "exported": "2026-05-25T20:30:00.000Z",
//     "data": {
//       "btm_incomes":     [ {id,name,amount,period}, ... ],
//       "btm_bills":       [ {id,name,amount,interestRate,balance,frequency,dueDay?,startDate?}, ... ],
//       "btm_expenses":    [ {id,name,amount,type,frequency,dueDate?}, ... ],
//       "btm_goal":        number,
//       "btm_allocs":      [ {id,debtId,date,amount,label}, ... ],
//       "btm_accountability": [ {id,date,amount,category,note}, ... ],
//       // Optional weekly-view keys — mobile does not edit these but
//       // round-trips them if it pulled them from the cloud first:
//       "btm_wv_bal":      number,
//       "btm_wv_start":    string,
//       "btm_wv_weeks":    number,
//       "btm_wv_biref":    string,
//       "btm_wv_plan":     {weekKey: {itemKey: bool}},
//       "btm_wv_locks":    {weekKey: [string]},
//       "btm_wv_paid":     {weekKey: [string]},
//       "btm_wv_done":     {weekKey: [string]},
//       "btm_wv_balance_overrides": {weekKey: {billId: number}},
//       "btm_wv_cash_overrides":    {weekKey: number},
//       "btm_fico_state":  {...},
//     }
//   }
//
// Each top-level `btm_*` key is the localStorage key the web app uses. Mobile
// holds the same shape in memory (see BudgetStore) and only serializes the
// subset it understands. Unknown keys are preserved through the round trip
// when present (i.e. if the user loaded a snapshot from the cloud, the
// FICO state survives the trip even though mobile has no FICO UI).
// ─────────────────────────────────────────────────────────────────────────────

import 'dart:convert';

class AppStateSnapshot {
  const AppStateSnapshot({
    required this.version,
    required this.exported,
    required this.data,
  });

  final int version;
  final String exported;
  final Map<String, dynamic> data;

  Map<String, dynamic> toJson() => {
    'version':  version,
    'exported': exported,
    'data':     data,
  };

  String toJsonString() => jsonEncode(toJson());

  factory AppStateSnapshot.fromJson(Map<String, dynamic> j) {
    final v = j['version'];
    if (v != 1) {
      throw FormatException('Unsupported snapshot version: $v');
    }
    final data = j['data'];
    if (data is! Map) {
      throw const FormatException('Snapshot is missing the `data` map.');
    }
    final exported = j['exported'];
    if (exported is! String) {
      throw const FormatException('Snapshot is missing `exported` timestamp.');
    }
    return AppStateSnapshot(
      version:  v as int,
      exported: exported,
      data:     Map<String, dynamic>.from(data),
    );
  }

  factory AppStateSnapshot.fromJsonString(String s) =>
    AppStateSnapshot.fromJson(jsonDecode(s) as Map<String, dynamic>);
}

// Known storage keys — kept in sync with the web client's ALL_KEYS list.
const String kIncomes        = 'btm_incomes';
const String kBills          = 'btm_bills';
const String kExpenses       = 'btm_expenses';
const String kGoal           = 'btm_goal';
const String kAllocs         = 'btm_allocs';
const String kAccountability = 'btm_accountability';
// Weekly-view keys — mobile preserves on round-trip but doesn't edit:
const String kWvBal              = 'btm_wv_bal';
const String kWvStart            = 'btm_wv_start';
const String kWvWeeks            = 'btm_wv_weeks';
const String kWvBiRef            = 'btm_wv_biref';
const String kWvPlan             = 'btm_wv_plan';
const String kWvLocks            = 'btm_wv_locks';
const String kWvPaid             = 'btm_wv_paid';
const String kWvDone             = 'btm_wv_done';
const String kWvBalanceOverrides = 'btm_wv_balance_overrides';
const String kWvCashOverrides    = 'btm_wv_cash_overrides';
const String kFicoState          = 'btm_fico_state';
