/**
 * Pure (non-Angular, non-React) functions for weekly cash flow computation.
 * Used by the CashFlowPage component and the Reports XLSX export.
 *
 * Verbatim port of the Angular monolith's weekly-compute.ts — only the
 * import paths have changed (types come from this section's own files).
 */
import type { Bill, Income, Expense, Allocation, AccountabilityEntry } from '../types/models';

// ── Exported interfaces ───────────────────────────────────────────────────────

export interface IncomeItem {
  key: string;
  incomeId: string;
  name: string;
  amount: number;
  date: Date;
}

export interface DueItem {
  key: string;
  sourceId: string;
  name: string;
  amount: number;
  itemType: 'bill' | 'expense' | 'accountability';
  dueDate: Date;
  isDebt: boolean;
  isDeferred: boolean;
  originalWeek: string;
  debtId?: string;            // bill.id for debt bills; allocation's debtId for extra payments
  debtBalanceAfter?: number;  // projected remaining balance after this payment
  paidOff?: boolean;          // true when debt was already $0 — amount is also 0
  doneOutside?: boolean;      // handled outside cash flow — debt reduces but cash does not
}

export interface WeekRow {
  weekKey: string;
  weekStart: Date;
  weekEnd: Date;
  payday: Date;
  label: string;
  monthLabel: string;
  incomes: IncomeItem[];
  dues: DueItem[];
  totalIncome: number;
  totalPlanned: number;
  totalDeferred: number;
  netThisWeek: number;
  runningBalance: number;
}

// ── Pure date helpers ─────────────────────────────────────────────────────────

export function addDays(d: Date, n: number): Date {
  return new Date(d.getFullYear(), d.getMonth(), d.getDate() + n);
}

export function toISO(d: Date): string {
  const y  = d.getFullYear();
  const m  = String(d.getMonth() + 1).padStart(2, '0');
  const dd = String(d.getDate()).padStart(2, '0');
  return `${y}-${m}-${dd}`;
}

export function parseISO(s: string): Date {
  const [y, m, d] = s.split('-').map(Number);
  return new Date(y, m - 1, d);
}

/** Returns the Wednesday on or before `d`. Weeks start on payday (Wednesday). */
export function getWeekStart(d: Date): Date {
  const copy = new Date(d.getFullYear(), d.getMonth(), d.getDate());
  const dow  = copy.getDay();        // 0=Sun … 3=Wed … 6=Sat
  const diff = (dow - 3 + 7) % 7;    // days back to the most recent Wednesday
  copy.setDate(copy.getDate() - diff);
  return copy;
}

/**
 * If `dueDay` falls within [weekStart, weekEnd] for any month that overlaps
 * the week, return that Date, else null.
 */
export function dueDateInWeek(weekStart: Date, weekEnd: Date, dueDay: number): Date | null {
  const seen = new Set<string>();
  const cur  = new Date(weekStart);
  while (cur <= weekEnd) {
    const key = `${cur.getFullYear()}-${cur.getMonth()}`;
    if (!seen.has(key)) {
      seen.add(key);
      const lastDay    = new Date(cur.getFullYear(), cur.getMonth() + 1, 0).getDate();
      const clampedDay = Math.min(dueDay, lastDay);
      const due        = new Date(cur.getFullYear(), cur.getMonth(), clampedDay);
      if (due >= weekStart && due <= weekEnd) return due;
    }
    cur.setDate(cur.getDate() + 1);
  }
  return null;
}

/**
 * Check if a bill that recurs every `intervalMonths` months, anchored at
 * `startYearMonth` (= year*12 + month), has a due date in the given week.
 */
export function dueDateInWeekFromInterval(
  weekStart:       Date,
  weekEnd:         Date,
  dueDay:          number,
  intervalMonths:  number,
  startYearMonth:  number,
): Date | null {
  const seen = new Set<string>();
  const cur  = new Date(weekStart);
  while (cur <= weekEnd) {
    const key = `${cur.getFullYear()}-${cur.getMonth()}`;
    if (!seen.has(key)) {
      seen.add(key);
      const curYM = cur.getFullYear() * 12 + cur.getMonth();
      const diff  = curYM - startYearMonth;
      if (diff >= 0 && diff % intervalMonths === 0) {
        const lastDay    = new Date(cur.getFullYear(), cur.getMonth() + 1, 0).getDate();
        const clampedDay = Math.min(dueDay, lastDay);
        const due        = new Date(cur.getFullYear(), cur.getMonth(), clampedDay);
        if (due >= weekStart && due <= weekEnd) return due;
      }
    }
    cur.setDate(cur.getDate() + 1);
  }
  return null;
}

export function dueDateInWeekQuarterly(weekStart: Date, weekEnd: Date, dueDay: number): Date | null {
  const seen = new Set<string>();
  const cur  = new Date(weekStart);
  while (cur <= weekEnd) {
    const key = `${cur.getFullYear()}-${cur.getMonth()}`;
    if (!seen.has(key)) {
      seen.add(key);
      if (cur.getMonth() % 3 === 0) {
        const lastDay    = new Date(cur.getFullYear(), cur.getMonth() + 1, 0).getDate();
        const clampedDay = Math.min(dueDay, lastDay);
        const due        = new Date(cur.getFullYear(), cur.getMonth(), clampedDay);
        if (due >= weekStart && due <= weekEnd) return due;
      }
    }
    cur.setDate(cur.getDate() + 1);
  }
  return null;
}

export function weeksSince(weekStart: Date, anchorWeekStart: Date): number {
  return Math.round(
    (weekStart.getTime() - anchorWeekStart.getTime()) / (7 * 24 * 3600 * 1000),
  );
}

// ── Formatting helpers ────────────────────────────────────────────────────────

export function fmtDate(d: Date): string {
  return d.toLocaleDateString('en-US', { weekday: 'short', month: 'short', day: 'numeric' });
}
export function fmtShort(d: Date): string {
  return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
}
export function fmtWeekLabel(s: Date, e: Date): string {
  const start = s.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
  const end   = e.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  return `${start} – ${end}`;
}
export function fmtMonthLabel(d: Date): string {
  return d.toLocaleDateString('en-US', { month: 'long', year: 'numeric' });
}

// ── Income for one week ───────────────────────────────────────────────────────

function computeIncome(
  incomes: Income[],
  weekStart: Date,
  payday: Date,
  biAnchorWeekStart: Date,
): IncomeItem[] {
  const weekKey = toISO(weekStart);
  const weekEnd = addDays(weekStart, 6);
  const items: IncomeItem[] = [];

  incomes.forEach(inc => {
    if (inc.period === 'weekly') {
      items.push({ key: `${weekKey}_inc_${inc.id}`, incomeId: inc.id, name: inc.name, amount: inc.amount, date: payday });
    }
    if (inc.period === 'biweekly') {
      const wks = weeksSince(weekStart, biAnchorWeekStart);
      if (wks >= 0 && wks % 2 === 0) {
        items.push({ key: `${weekKey}_inc_${inc.id}`, incomeId: inc.id, name: inc.name, amount: inc.amount, date: payday });
      }
    }
    if (inc.period === 'monthly') {
      const due = dueDateInWeek(weekStart, weekEnd, 1);
      if (due) {
        items.push({ key: `${weekKey}_inc_${inc.id}`, incomeId: inc.id, name: inc.name, amount: inc.amount, date: payday });
      }
    }
    if (inc.period === 'yearly') {
      const jan1 = new Date(weekStart.getFullYear(), 0, 1);
      if (jan1 >= weekStart && jan1 <= weekEnd) {
        items.push({ key: `${weekKey}_inc_${inc.id}`, incomeId: inc.id, name: inc.name, amount: inc.amount, date: jan1 });
      }
    }
  });
  return items;
}

// ── Bills / expenses due in one week ─────────────────────────────────────────

function computeDues(
  bills: Bill[],
  expenses: Expense[],
  weekStart: Date,
  weekEnd: Date,
  weekKey: string,
  biAnchorWeekStart: Date,
  payday: Date,
): DueItem[] {
  const items: DueItem[] = [];

  bills.forEach(bill => {
    const freq   = bill.frequency;
    const isDebt = bill.balance > 0 && bill.interestRate > 0;

    if (freq === 'monthly') {
      const dueDay = bill.dueDay ?? 1;
      const due    = dueDateInWeek(weekStart, weekEnd, dueDay);
      if (due) {
        items.push({
          key: `${weekKey}_bill_${bill.id}`, sourceId: bill.id,
          name: bill.name, amount: bill.amount, itemType: 'bill',
          dueDate: due, isDebt, isDeferred: false, originalWeek: weekKey,
          debtId: isDebt ? bill.id : undefined,
        });
      }
    }

    if (freq === 'weekly') {
      items.push({
        key: `${weekKey}_bill_${bill.id}`, sourceId: bill.id,
        name: bill.name, amount: bill.amount, itemType: 'bill',
        dueDate: payday, isDebt, isDeferred: false, originalWeek: weekKey,
        debtId: isDebt ? bill.id : undefined,
      });
    }

    if (freq === 'biweekly') {
      const anchor = bill.startDate ? getWeekStart(parseISO(bill.startDate)) : biAnchorWeekStart;
      const wks    = weeksSince(weekStart, anchor);
      if (wks >= 0 && wks % 2 === 0) {
        items.push({
          key: `${weekKey}_bill_${bill.id}`, sourceId: bill.id,
          name: bill.name, amount: bill.amount, itemType: 'bill',
          dueDate: payday, isDebt, isDeferred: false, originalWeek: weekKey,
          debtId: isDebt ? bill.id : undefined,
        });
      }
    }

    if (freq === 'quarterly') {
      const start  = bill.startDate ? parseISO(bill.startDate) : null;
      const dueDay = bill.dueDay ?? (start ? start.getDate() : 1);
      let due: Date | null;
      if (start) {
        const startYM = start.getFullYear() * 12 + start.getMonth();
        due = dueDateInWeekFromInterval(weekStart, weekEnd, dueDay, 3, startYM);
      } else {
        due = dueDateInWeekQuarterly(weekStart, weekEnd, dueDay);
      }
      if (due) {
        items.push({
          key: `${weekKey}_bill_${bill.id}`, sourceId: bill.id,
          name: bill.name, amount: bill.amount, itemType: 'bill',
          dueDate: due, isDebt, isDeferred: false, originalWeek: weekKey,
          debtId: isDebt ? bill.id : undefined,
        });
      }
    }

    if (freq === 'yearly') {
      let month: number | null = null;
      let day:   number | null = null;
      if (bill.startDate) {
        const s = parseISO(bill.startDate);
        month = s.getMonth();
        day   = s.getDate();
      } else if (bill.dueDay) {
        month = 0;          // January (legacy behaviour)
        day   = bill.dueDay;
      }
      if (month !== null && day !== null) {
        for (const yr of [weekStart.getFullYear(), weekEnd.getFullYear()]) {
          const due = new Date(yr, month, day);
          if (due >= weekStart && due <= weekEnd) {
            items.push({
              key: `${weekKey}_bill_${bill.id}`, sourceId: bill.id,
              name: bill.name, amount: bill.amount, itemType: 'bill',
              dueDate: due, isDebt, isDeferred: false, originalWeek: weekKey,
              debtId: isDebt ? bill.id : undefined,
            });
            break;
          }
        }
      }
    }
  });

  expenses.forEach(exp => {
    if (exp.frequency === 'one-time') {
      if (exp.dueDate) {
        const due = parseISO(exp.dueDate);
        if (due >= weekStart && due <= weekEnd) {
          items.push({
            key: `${weekKey}_exp_${exp.id}`, sourceId: exp.id,
            name: exp.name, amount: exp.amount, itemType: 'expense',
            dueDate: due, isDebt: false, isDeferred: false, originalWeek: weekKey,
          });
        }
      }
    }
    if (exp.frequency === 'weekly') {
      items.push({
        key: `${weekKey}_exp_${exp.id}`, sourceId: exp.id,
        name: exp.name, amount: exp.amount, itemType: 'expense',
        dueDate: payday, isDebt: false, isDeferred: false, originalWeek: weekKey,
      });
    }
    if (exp.frequency === 'monthly') {
      const due = dueDateInWeek(weekStart, weekEnd, 1);
      if (due) {
        items.push({
          key: `${weekKey}_exp_${exp.id}`, sourceId: exp.id,
          name: exp.name, amount: exp.amount, itemType: 'expense',
          dueDate: due, isDebt: false, isDeferred: false, originalWeek: weekKey,
        });
      }
    }
    if (exp.frequency === 'biweekly') {
      const wks = weeksSince(weekStart, biAnchorWeekStart);
      if (wks >= 0 && wks % 2 === 0) {
        items.push({
          key: `${weekKey}_exp_${exp.id}`, sourceId: exp.id,
          name: exp.name, amount: exp.amount, itemType: 'expense',
          dueDate: payday, isDebt: false, isDeferred: false, originalWeek: weekKey,
        });
      }
    }
  });

  return items;
}

// ── Main computation ──────────────────────────────────────────────────────────

export function computeWeekRows(
  bills:                 Bill[],
  incomes:               Income[],
  expenses:              Expense[],
  allocations:           Allocation[],
  weekPlan:              Record<string, Record<string, boolean>>,
  startingBalance:       number,
  startDateStr:          string,
  numWeeks:              number,
  biAnchorStr:           string,
  accountabilityEntries: AccountabilityEntry[] = [],
  markedDone:            Record<string, string[]> = {},
  /** Optional per-week debt beginning-balance overrides: weekKey -> billId -> balance */
  balanceOverrides:      Record<string, Record<string, number>> = {},
  /** Optional per-week cash balance corrections: weekKey -> exact running balance to use at start of that week */
  cashOverrides:         Record<string, number> = {},
): WeekRow[] {
  const startWeekStart = getWeekStart(parseISO(startDateStr));
  const biAnchorWeekStart = getWeekStart(parseISO(biAnchorStr));

  const debtBalMap = new Map<string, { balance: number; rate: number; payment: number }>();
  bills.filter(b => b.balance > 0 && b.interestRate > 0).forEach(b => {
    debtBalMap.set(b.id, { balance: b.balance, rate: b.interestRate / 100 / 12, payment: b.amount });
  });

  let runBal    = startingBalance;
  let deferred: DueItem[] = [];
  const rows: WeekRow[] = [];

  for (let w = 0; w < numWeeks; w++) {
    const weekStart = addDays(startWeekStart, w * 7);
    const weekEnd   = addDays(weekStart, 6);   // Wed start → Tue end
    const payday    = weekStart;               // payday is the Wednesday the week starts on
    const weekKey   = toISO(weekStart);

    if (cashOverrides[weekKey] !== undefined) {
      runBal = cashOverrides[weekKey];
    }

    const incomeItems = computeIncome(incomes, weekStart, payday, biAnchorWeekStart);
    const totalIncome = incomeItems.reduce((s, i) => s + i.amount, 0);

    const original = computeDues(bills, expenses, weekStart, weekEnd, weekKey, biAnchorWeekStart, payday);

    allocations.forEach(a => {
      const due = parseISO(a.date);
      if (due >= weekStart && due <= weekEnd) {
        const bill = bills.find(b => b.id === a.debtId);
        const name = a.label
          ? `${a.label} → ${bill?.name ?? 'Debt'}`
          : `Extra: ${bill?.name ?? 'Debt'}`;
        original.push({
          key: `${weekKey}_alloc_${a.id}`,
          sourceId: a.id,
          name,
          amount: a.amount,
          itemType: 'expense',
          dueDate: due,
          isDebt: true,
          isDeferred: false,
          originalWeek: weekKey,
          debtId: a.debtId,
        });
      }
    });

    accountabilityEntries.forEach(e => {
      const due = parseISO(e.date);
      if (due >= weekStart && due <= weekEnd) {
        const label = [e.category, e.note.slice(0, 40)].filter(Boolean).join(': ');
        original.push({
          key:          `${weekKey}_acct_${e.id}`,
          sourceId:     e.id,
          name:         label || 'Accountability',
          amount:       e.amount,
          itemType:     'accountability',
          dueDate:      due,
          isDebt:       false,
          isDeferred:   false,
          originalWeek: weekKey,
        });
      }
    });

    const overridesForWeek = balanceOverrides[weekKey] ?? {};
    for (const [bid, bal] of Object.entries(overridesForWeek)) {
      const prev = debtBalMap.get(bid);
      if (prev) prev.balance = bal;
    }

    original.forEach(item => {
      const trackId = item.debtId;
      if (!trackId) return;
      const debt = debtBalMap.get(trackId);
      if (!debt || debt.balance <= 0) {
        item.debtBalanceAfter = 0;
        item.amount  = 0;
        item.paidOff = true;
        return;
      }
      let newBal: number;
      if (item.itemType === 'bill') {
        const interest = debt.balance * debt.rate;
        newBal = Math.max(0, debt.balance + interest - item.amount);
      } else {
        newBal = Math.max(0, debt.balance - item.amount);
      }
      item.debtBalanceAfter = newBal;
      debt.balance = newBal;
    });

    const deferredThisWeek: DueItem[] = deferred.map(d => ({
      ...d, isDeferred: true, key: `${weekKey}_dfr_${d.sourceId}`,
    }));
    const allDues = [...deferredThisWeek, ...original];

    const weekPlanRow    = weekPlan[weekKey] ?? {};
    const doneSet        = new Set(markedDone[weekKey] ?? []);

    allDues.forEach(i => { if (doneSet.has(i.key)) i.doneOutside = true; });

    const totalPlanned   = allDues.filter(i => !i.doneOutside && (i.itemType === 'accountability' || weekPlanRow[i.key] !== false)).reduce((s, i) => s + i.amount, 0);
    const totalDeferred  = allDues.filter(i => !i.doneOutside && i.itemType !== 'accountability' && weekPlanRow[i.key] === false).reduce((s, i) => s + i.amount, 0);
    const netThisWeek    = totalIncome - totalPlanned;
    runBal              += netThisWeek;
    deferred             = allDues.filter(i => !i.doneOutside && i.itemType !== 'accountability' && weekPlanRow[i.key] === false);

    rows.push({
      weekKey, weekStart, weekEnd, payday,
      label:      fmtWeekLabel(weekStart, weekEnd),
      monthLabel: fmtMonthLabel(weekStart),
      incomes:    incomeItems,
      dues:       allDues,
      totalIncome,
      totalPlanned,
      totalDeferred,
      netThisWeek,
      runningBalance: runBal,
    });
  }
  return rows;
}
