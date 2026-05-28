import { create } from 'zustand';

/**
 * Weekly cash-flow planner persisted state. Kept in its own store to keep
 * budgetStore.ts focused on the core domain (incomes/bills/expenses/etc.)
 * and so the heavy weekly view's frequent updates don't cause re-renders
 * in the simpler pages that subscribe to the main store.
 *
 * Storage keys are intentionally identical to the Angular monolith's
 * `btm_wv_*` keys so existing exports load unchanged. (See
 * `lib/state-transfer.ts` ALL_KEYS list.)
 */

const K_BAL    = 'btm_wv_bal';
const K_START  = 'btm_wv_start';
const K_WEEKS  = 'btm_wv_weeks';
const K_BIREF  = 'btm_wv_biref';
const K_PLAN   = 'btm_wv_plan';
const K_LOCKS  = 'btm_wv_locks';
const K_PAID   = 'btm_wv_paid';
const K_DONE   = 'btm_wv_done';

function load<T>(key: string, fallback: T): T {
  try { const v = localStorage.getItem(key); return v ? (JSON.parse(v) as T) : fallback; }
  catch { return fallback; }
}
function save<T>(key: string, value: T): void {
  try { localStorage.setItem(key, JSON.stringify(value)); }
  catch { /* quota */ }
}

// Default start date: next Wednesday (ish). Weeks run Wednesday→Tuesday
// because payday lands on Wednesday. We compute "the Wednesday on or after
// today" so a fresh install lands on a sensible payday-aligned week.
function defaultStartDate(): string {
  const d = new Date();
  const day = d.getDay();             // 0=Sun … 3=Wed
  const offset = (3 - day + 7) % 7;   // days forward to next Wednesday (0 if today is Wed)
  const m = new Date(d.getFullYear(), d.getMonth(), d.getDate() + offset);
  const y  = m.getFullYear();
  const mo = String(m.getMonth() + 1).padStart(2, '0');
  const dd = String(m.getDate()).padStart(2, '0');
  return `${y}-${mo}-${dd}`;
}

// Default biweekly anchor: next Wednesday (paydays land on Wednesday).
function defaultBiAnchor(): string {
  const d = new Date();
  const day = d.getDay();             // 0=Sun … 3=Wed
  const offset = (3 - day + 7) % 7;   // days forward to next Wednesday
  const m = new Date(d.getFullYear(), d.getMonth(), d.getDate() + offset);
  const y  = m.getFullYear();
  const mo = String(m.getMonth() + 1).padStart(2, '0');
  const dd = String(m.getDate()).padStart(2, '0');
  return `${y}-${mo}-${dd}`;
}

export interface WeeklyViewState {
  startingBalance: number;
  startDateStr: string;
  numWeeks: number;
  biAnchorStr: string;

  /** weekKey → itemKey → willPay (defaults true if absent) */
  weekPlan: Record<string, Record<string, boolean>>;

  /** weekKey → itemKey[] of locked decisions (can't be toggled) */
  lockedItems: Record<string, string[]>;

  /** weekKey → itemKey[] of items confirmed paid */
  markedPaid: Record<string, string[]>;

  /** weekKey → itemKey[] of items handled outside cash flow */
  markedDone: Record<string, string[]>;

  setStartingBalance: (n: number) => void;
  setStartDateStr: (s: string) => void;
  setNumWeeks: (n: number) => void;
  setBiAnchorStr: (s: string) => void;

  toggleItem: (weekKey: string, itemKey: string) => void;
  setItemPlanned: (weekKey: string, itemKey: string, planned: boolean) => void;
  payAllUnlocked: (weekKey: string, candidateKeys: string[]) => void;
  deferAllUnlocked: (weekKey: string, candidateKeys: string[]) => void;

  isLocked: (weekKey: string, itemKey: string) => boolean;
  lockItem: (weekKey: string, itemKey: string) => void;
  unlockItem: (weekKey: string, itemKey: string) => void;
  lockWeek: (weekKey: string, itemKeys: string[]) => void;
  unlockWeek: (weekKey: string) => void;

  isPaid: (weekKey: string, itemKey: string) => boolean;
  markItemPaid: (weekKey: string, itemKey: string) => void;
  unmarkItemPaid: (weekKey: string, itemKey: string) => void;

  isDone: (weekKey: string, itemKey: string) => boolean;
  markItemDone: (weekKey: string, itemKey: string) => void;
  unmarkItemDone: (weekKey: string, itemKey: string) => void;

  resetAllPlans: () => void;
  reloadFromStorage: () => void;
}

export const useWeeklyViewStore = create<WeeklyViewState>((set, get) => ({
  startingBalance: load<number>(K_BAL,   0),
  startDateStr:    load<string>(K_START, defaultStartDate()),
  numWeeks:        load<number>(K_WEEKS, 26),
  biAnchorStr:     load<string>(K_BIREF, defaultBiAnchor()),

  weekPlan:    load<Record<string, Record<string, boolean>>>(K_PLAN, {}),
  lockedItems: load<Record<string, string[]>>(K_LOCKS, {}),
  markedPaid:  load<Record<string, string[]>>(K_PAID,  {}),
  markedDone:  load<Record<string, string[]>>(K_DONE,  {}),

  setStartingBalance: (n) => { save(K_BAL,   +n || 0);    set({ startingBalance: +n || 0 }); },
  setStartDateStr:    (s) => { save(K_START, s);           set({ startDateStr: s }); },
  setNumWeeks:        (n) => { save(K_WEEKS, Math.max(1, Math.floor(+n || 1))); set({ numWeeks: Math.max(1, Math.floor(+n || 1)) }); },
  setBiAnchorStr:     (s) => { save(K_BIREF, s);           set({ biAnchorStr: s }); },

  toggleItem: (weekKey, itemKey) => {
    if (get().isLocked(weekKey, itemKey)) return;
    set(s => {
      const cur = s.weekPlan[weekKey]?.[itemKey] !== false;
      const next = { ...s.weekPlan, [weekKey]: { ...(s.weekPlan[weekKey] ?? {}), [itemKey]: !cur } };
      save(K_PLAN, next);
      return { weekPlan: next };
    });
  },

  setItemPlanned: (weekKey, itemKey, planned) => set(s => {
    const next = { ...s.weekPlan, [weekKey]: { ...(s.weekPlan[weekKey] ?? {}), [itemKey]: planned } };
    save(K_PLAN, next);
    return { weekPlan: next };
  }),

  payAllUnlocked: (weekKey, keys) => set(s => {
    const locks = new Set(s.lockedItems[weekKey] ?? []);
    const candidates = keys.filter(k => !locks.has(k));
    const next = { ...s.weekPlan, [weekKey]: { ...(s.weekPlan[weekKey] ?? {}), ...Object.fromEntries(candidates.map(k => [k, true])) } };
    save(K_PLAN, next);
    return { weekPlan: next };
  }),

  deferAllUnlocked: (weekKey, keys) => set(s => {
    const locks = new Set(s.lockedItems[weekKey] ?? []);
    const candidates = keys.filter(k => !locks.has(k));
    const next = { ...s.weekPlan, [weekKey]: { ...(s.weekPlan[weekKey] ?? {}), ...Object.fromEntries(candidates.map(k => [k, false])) } };
    save(K_PLAN, next);
    return { weekPlan: next };
  }),

  isLocked: (weekKey, itemKey) => (get().lockedItems[weekKey] ?? []).includes(itemKey),

  lockItem: (weekKey, itemKey) => set(s => {
    const next = { ...s.lockedItems, [weekKey]: [...new Set([...(s.lockedItems[weekKey] ?? []), itemKey])] };
    save(K_LOCKS, next);
    return { lockedItems: next };
  }),

  unlockItem: (weekKey, itemKey) => set(s => {
    const next = { ...s.lockedItems, [weekKey]: (s.lockedItems[weekKey] ?? []).filter(k => k !== itemKey) };
    save(K_LOCKS, next);
    return { lockedItems: next };
  }),

  lockWeek: (weekKey, itemKeys) => set(s => {
    const next = { ...s.lockedItems, [weekKey]: itemKeys };
    save(K_LOCKS, next);
    return { lockedItems: next };
  }),

  unlockWeek: (weekKey) => set(s => {
    const next = { ...s.lockedItems };
    delete next[weekKey];
    save(K_LOCKS, next);
    return { lockedItems: next };
  }),

  isPaid: (weekKey, itemKey) => (get().markedPaid[weekKey] ?? []).includes(itemKey),

  markItemPaid: (weekKey, itemKey) => {
    get().setItemPlanned(weekKey, itemKey, true);
    get().lockItem(weekKey, itemKey);
    set(s => {
      const next = { ...s.markedPaid, [weekKey]: [...new Set([...(s.markedPaid[weekKey] ?? []), itemKey])] };
      save(K_PAID, next);
      return { markedPaid: next };
    });
  },

  unmarkItemPaid: (weekKey, itemKey) => {
    get().unlockItem(weekKey, itemKey);
    set(s => {
      const next = { ...s.markedPaid, [weekKey]: (s.markedPaid[weekKey] ?? []).filter(k => k !== itemKey) };
      save(K_PAID, next);
      return { markedPaid: next };
    });
  },

  isDone: (weekKey, itemKey) => (get().markedDone[weekKey] ?? []).includes(itemKey),

  markItemDone: (weekKey, itemKey) => {
    get().lockItem(weekKey, itemKey);
    set(s => {
      const next = { ...s.markedDone, [weekKey]: [...new Set([...(s.markedDone[weekKey] ?? []), itemKey])] };
      save(K_DONE, next);
      return { markedDone: next };
    });
  },

  unmarkItemDone: (weekKey, itemKey) => {
    get().unlockItem(weekKey, itemKey);
    set(s => {
      const next = { ...s.markedDone, [weekKey]: (s.markedDone[weekKey] ?? []).filter(k => k !== itemKey) };
      save(K_DONE, next);
      return { markedDone: next };
    });
  },

  resetAllPlans: () => {
    save(K_PLAN, {}); save(K_LOCKS, {}); save(K_PAID, {}); save(K_DONE, {});
    set({ weekPlan: {}, lockedItems: {}, markedPaid: {}, markedDone: {} });
  },

  reloadFromStorage: () => set({
    startingBalance: load<number>(K_BAL,   0),
    startDateStr:    load<string>(K_START, defaultStartDate()),
    numWeeks:        load<number>(K_WEEKS, 26),
    biAnchorStr:     load<string>(K_BIREF, defaultBiAnchor()),
    weekPlan:        load<Record<string, Record<string, boolean>>>(K_PLAN, {}),
    lockedItems:     load<Record<string, string[]>>(K_LOCKS, {}),
    markedPaid:      load<Record<string, string[]>>(K_PAID,  {}),
    markedDone:      load<Record<string, string[]>>(K_DONE,  {}),
  }),
}));
