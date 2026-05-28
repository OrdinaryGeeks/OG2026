import { create } from 'zustand';
import type {
  Income, Bill, Expense,
  AccountabilityEntry, Allocation,
} from '../types/models';
import { uid, toMonthly } from '../lib/format';

/**
 * Single source of truth for the Budget section. Replaces the Angular monolith's
 * BudgetDataService + the per-component signals scattered across app.ts.
 *
 * Persistence: each top-level slice is persisted to its own localStorage key
 * (matching the Angular app's keys exactly — `btm_incomes`, `btm_bills`, etc.)
 * so existing exports / cloud backups load unchanged. We do this manually
 * inside actions rather than using zustand's `persist` middleware for the
 * whole store, because the latter would write one combined key like
 * `btm-store` and break backup-file compatibility.
 *
 * Derived values (monthlyIncome, monthlyBills, …) are NOT stored — they're
 * computed via selectors so subscribers re-render only on real changes.
 */

// ── Storage keys (must match Angular monolith) ─────────────────────────────
const K_INCOMES   = 'btm_incomes';
const K_BILLS     = 'btm_bills';
const K_EXPENSES  = 'btm_expenses';
const K_GOAL      = 'btm_goal';
const K_ALLOCS    = 'btm_allocs';
const K_ACCT      = 'btm_accountability';
const K_BAL_OV    = 'btm_wv_balance_overrides';
const K_CASH_OV   = 'btm_wv_cash_overrides';

function load<T>(key: string, fallback: T): T {
  try {
    const raw = localStorage.getItem(key);
    return raw ? (JSON.parse(raw) as T) : fallback;
  } catch {
    return fallback;
  }
}

function save<T>(key: string, value: T): void {
  try { localStorage.setItem(key, JSON.stringify(value)); }
  catch { /* quota / private mode — silent */ }
}

/** Old format had {month: number}; convert to a date anchored at month-start. */
function migrateAllocations(raw: unknown): Allocation[] {
  if (!Array.isArray(raw)) return [];
  const now = new Date();
  return raw.map((a: any) => {
    if (typeof a.date === 'string') return a as Allocation;
    const month = typeof a.month === 'number' ? a.month : 1;
    const d = new Date(now.getFullYear(), now.getMonth() + month - 1, 1);
    const iso = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-01`;
    const { month: _m, ...rest } = a;
    return { ...rest, date: iso } as Allocation;
  });
}

// ── Store shape ────────────────────────────────────────────────────────────
export interface BudgetState {
  incomes: Income[];
  bills: Bill[];
  expenses: Expense[];
  savingsGoal: number;

  allocations: Allocation[];
  accountabilityEntries: AccountabilityEntry[];

  /** weekKey → billId → balance */
  balanceOverrides: Record<string, Record<string, number>>;
  /** weekKey → exact cash balance to use at start of that week */
  cashOverrides: Record<string, number>;

  // ── Income ──
  addIncome:    (i: Omit<Income, 'id'>) => void;
  updateIncome: (id: string, patch: Partial<Income>) => void;
  removeIncome: (id: string) => void;

  // ── Bills ──
  addBill:    (b: Omit<Bill, 'id'>) => void;
  updateBill: (id: string, patch: Partial<Bill>) => void;
  removeBill: (id: string) => void;

  // ── Expenses ──
  addExpense:    (e: Omit<Expense, 'id'>) => void;
  updateExpense: (id: string, patch: Partial<Expense>) => void;
  removeExpense: (id: string) => void;

  // ── Goal ──
  setSavingsGoal: (n: number) => void;

  // ── Allocations (extra debt payments) ──
  addAllocation:    (a: Omit<Allocation, 'id'>) => void;
  updateAllocation: (id: string, patch: Partial<Allocation>) => void;
  removeAllocation: (id: string) => void;

  // ── Accountability ──
  addAccountability:    (e: Omit<AccountabilityEntry, 'id'>) => void;
  updateAccountability: (id: string, patch: Partial<AccountabilityEntry>) => void;
  removeAccountability: (id: string) => void;

  // ── Weekly view overrides ──
  saveBalanceOverride:  (weekKey: string, billId: string, balance: number) => void;
  clearBalanceOverride: (weekKey: string, billId: string) => void;
  saveCashOverride:     (weekKey: string, balance: number) => void;
  clearCashOverride:    (weekKey: string) => void;

  /** Force a re-read from localStorage — used after a cloud-sync import. */
  reloadFromStorage: () => void;
}

export const useBudgetStore = create<BudgetState>((set) => ({
  // ── Initial state, hydrated from localStorage ──
  incomes:    load<Income[]>(K_INCOMES,  []),
  bills:      load<Bill[]>(K_BILLS,      []),
  expenses:   load<Expense[]>(K_EXPENSES, []),
  savingsGoal: load<number>(K_GOAL,       0),

  allocations:           migrateAllocations(load<unknown>(K_ALLOCS, [])),
  accountabilityEntries: load<AccountabilityEntry[]>(K_ACCT, []),

  balanceOverrides: load<Record<string, Record<string, number>>>(K_BAL_OV, {}),
  cashOverrides:    load<Record<string, number>>(K_CASH_OV, {}),

  // ── Income ──
  addIncome: (i) => set(s => {
    const next = [...s.incomes, { id: uid(), ...i }];
    save(K_INCOMES, next);
    return { incomes: next };
  }),
  updateIncome: (id, patch) => set(s => {
    const next = s.incomes.map(x => x.id === id ? { ...x, ...patch } : x);
    save(K_INCOMES, next);
    return { incomes: next };
  }),
  removeIncome: (id) => set(s => {
    const next = s.incomes.filter(x => x.id !== id);
    save(K_INCOMES, next);
    return { incomes: next };
  }),

  // ── Bills ──
  addBill: (b) => set(s => {
    const next = [...s.bills, { id: uid(), ...b }];
    save(K_BILLS, next);
    return { bills: next };
  }),
  updateBill: (id, patch) => set(s => {
    const next = s.bills.map(x => x.id === id ? { ...x, ...patch } : x);
    save(K_BILLS, next);
    return { bills: next };
  }),
  removeBill: (id) => set(s => {
    const next = s.bills.filter(x => x.id !== id);
    save(K_BILLS, next);
    return { bills: next };
  }),

  // ── Expenses ──
  addExpense: (e) => set(s => {
    const next = [...s.expenses, { id: uid(), ...e }];
    save(K_EXPENSES, next);
    return { expenses: next };
  }),
  updateExpense: (id, patch) => set(s => {
    const next = s.expenses.map(x => x.id === id ? { ...x, ...patch } : x);
    save(K_EXPENSES, next);
    return { expenses: next };
  }),
  removeExpense: (id) => set(s => {
    const next = s.expenses.filter(x => x.id !== id);
    save(K_EXPENSES, next);
    return { expenses: next };
  }),

  // ── Goal ──
  setSavingsGoal: (n) => set(() => {
    const value = +n || 0;
    save(K_GOAL, value);
    return { savingsGoal: value };
  }),

  // ── Allocations ──
  addAllocation: (a) => set(s => {
    const next = [...s.allocations, { id: uid(), ...a }];
    save(K_ALLOCS, next);
    return { allocations: next };
  }),
  updateAllocation: (id, patch) => set(s => {
    const next = s.allocations.map(x => x.id === id ? { ...x, ...patch } : x);
    save(K_ALLOCS, next);
    return { allocations: next };
  }),
  removeAllocation: (id) => set(s => {
    const next = s.allocations.filter(x => x.id !== id);
    save(K_ALLOCS, next);
    return { allocations: next };
  }),

  // ── Accountability ──
  addAccountability: (e) => set(s => {
    const next = [...s.accountabilityEntries, { id: uid(), ...e }];
    save(K_ACCT, next);
    return { accountabilityEntries: next };
  }),
  updateAccountability: (id, patch) => set(s => {
    const next = s.accountabilityEntries.map(x => x.id === id ? { ...x, ...patch } : x);
    save(K_ACCT, next);
    return { accountabilityEntries: next };
  }),
  removeAccountability: (id) => set(s => {
    const next = s.accountabilityEntries.filter(x => x.id !== id);
    save(K_ACCT, next);
    return { accountabilityEntries: next };
  }),

  // ── Weekly overrides ──
  saveBalanceOverride: (weekKey, billId, balance) => set(s => {
    const next = { ...s.balanceOverrides, [weekKey]: { ...(s.balanceOverrides[weekKey] ?? {}), [billId]: balance } };
    save(K_BAL_OV, next);
    return { balanceOverrides: next };
  }),
  clearBalanceOverride: (weekKey, billId) => set(s => {
    const wkMap = { ...(s.balanceOverrides[weekKey] ?? {}) };
    delete wkMap[billId];
    const next = { ...s.balanceOverrides };
    if (Object.keys(wkMap).length) next[weekKey] = wkMap;
    else delete next[weekKey];
    save(K_BAL_OV, next);
    return { balanceOverrides: next };
  }),
  saveCashOverride: (weekKey, balance) => set(s => {
    const next = { ...s.cashOverrides, [weekKey]: balance };
    save(K_CASH_OV, next);
    return { cashOverrides: next };
  }),
  clearCashOverride: (weekKey) => set(s => {
    const next = { ...s.cashOverrides };
    delete next[weekKey];
    save(K_CASH_OV, next);
    return { cashOverrides: next };
  }),

  // ── Reload after a cloud import ──
  reloadFromStorage: () => set(() => ({
    incomes:               load<Income[]>(K_INCOMES,  []),
    bills:                 load<Bill[]>(K_BILLS,      []),
    expenses:              load<Expense[]>(K_EXPENSES, []),
    savingsGoal:           load<number>(K_GOAL,       0),
    allocations:           migrateAllocations(load<unknown>(K_ALLOCS, [])),
    accountabilityEntries: load<AccountabilityEntry[]>(K_ACCT, []),
    balanceOverrides:      load<Record<string, Record<string, number>>>(K_BAL_OV, {}),
    cashOverrides:         load<Record<string, number>>(K_CASH_OV, {}),
  })),
}));

// ── Selectors (derived state) ──────────────────────────────────────────────

export const selectMonthlyIncome = (s: BudgetState) =>
  s.incomes.reduce((sum, i) => sum + toMonthly(i.amount, i.period), 0);

export const selectMonthlyBills = (s: BudgetState) =>
  s.bills.reduce((sum, b) => sum + toMonthly(b.amount, b.frequency), 0);

export const selectMonthlyInterest = (s: BudgetState) =>
  s.bills.reduce((sum, b) =>
    b.balance > 0 && b.interestRate > 0
      ? sum + (b.balance * (b.interestRate / 100)) / 12
      : sum
  , 0);

export const selectMonthlyPlanned = (s: BudgetState) =>
  s.expenses
    .filter(e => e.type === 'planned')
    .reduce((sum, e) => sum + toMonthly(e.amount, e.frequency), 0);

export const selectMonthlyUnplanned = (s: BudgetState) =>
  s.expenses
    .filter(e => e.type === 'unplanned')
    .reduce((sum, e) => sum + toMonthly(e.amount, e.frequency), 0);

export const selectMonthlySavings = (s: BudgetState) =>
  selectMonthlyIncome(s)
    - selectMonthlyBills(s)
    - selectMonthlyPlanned(s)
    - selectMonthlyUnplanned(s);

export const selectSavingsRate = (s: BudgetState) => {
  const inc = selectMonthlyIncome(s);
  return inc > 0 ? (selectMonthlySavings(s) / inc) * 100 : 0;
};

export const selectMonthsToGoal = (s: BudgetState): number | null => {
  const sv = selectMonthlySavings(s);
  return sv > 0 && s.savingsGoal > 0 ? Math.ceil(s.savingsGoal / sv) : null;
};

