import * as XLSX from 'xlsx';
import type {
  Income, Bill, Expense, Period, ExpenseFrequency,
  Allocation, AccountabilityEntry,
} from '../types/models';
import {
  amortizeSingle, amortizeMin, amortizeStrategy,
  interestFromBalances, payoffMonth, dateToAmortMonth,
  type DebtInput, type OneTimeAlloc,
} from './amortize';
import { computeWeekRows } from './weeklyCompute';

/**
 * XLSX report builder. Port of the Angular monolith's export.ts. The two
 * data-shape builders (`buildMonthlyRows`, `buildDebtPayoffRows`) are
 * exported so the in-app preview tables can render the same numbers.
 *
 * One change from the Angular version: instead of reading `btm_allocs` /
 * `btm_min_overrides` / weekly-view settings from `localStorage` directly,
 * these are passed in explicitly. Keeps the module pure and React-friendly
 * (the page reads them once and passes them in).
 */

export type ExportStrategy = 'current' | 'min' | 'avalanche' | 'snowball';

// ── Internal helpers ──────────────────────────────────────────────────────

function toMonthly(amount: number, period: Period | ExpenseFrequency): number {
  switch (period) {
    case 'weekly':    return (amount * 52) / 12;
    case 'biweekly':  return (amount * 26) / 12;
    case 'monthly':   return amount;
    case 'quarterly': return amount / 3;
    case 'yearly':    return amount / 12;
    case 'one-time':  return 0;
    default:          return amount;
  }
}

function currCell(v: number): XLSX.CellObject { return { v, t: 'n', z: '"$"#,##0.00' }; }
function pctCell(v: number):  XLSX.CellObject { return { v: v / 100, t: 'n', z: '0.00%' }; }
function numCell(v: number):  XLSX.CellObject { return { v, t: 'n', z: '#,##0' }; }
function hdr(v: string):      XLSX.CellObject { return { v, t: 's' }; }

function setColWidths(ws: XLSX.WorkSheet, widths: number[]) {
  ws['!cols'] = widths.map(w => ({ wch: w }));
}

function sortByAPR(debts: Bill[]): Bill[] {
  return [...debts].sort((a, b) => b.interestRate - a.interestRate);
}

function extraAppliedArr(balances: number[], apr: number, regularPayment: number): number[] {
  const rate = apr / 100 / 12;
  const out: number[] = [0];
  for (let m = 1; m < balances.length; m++) {
    const prev = balances[m - 1];
    if (prev <= 0) { out.push(0); continue; }
    const interest = prev * rate;
    const totalPaid = prev + interest - balances[m];
    out.push(Math.max(0, totalPaid - regularPayment));
  }
  return out;
}

function pad(arr: number[], len: number): number[] {
  const r = [...arr];
  while (r.length < len) r.push(0);
  return r;
}

function strategyLabel(s: ExportStrategy): string {
  return { current: 'Current Plan', min: 'Minimum Payment', avalanche: 'Avalanche', snowball: 'Snowball' }[s];
}

function monthsLabel(m: number | null): string {
  if (m === null) return 'Never';
  if (m < 12) return `${m} mo`;
  const y = Math.floor(m / 12), mo = m % 12;
  return mo > 0 ? `${y} yr ${mo} mo` : `${y} yr`;
}

function allocsToOneTime(allocations: Allocation[]): OneTimeAlloc[] {
  return allocations.map(a => ({
    debtId: a.debtId,
    month: dateToAmortMonth(a.date),
    amount: a.amount,
  }));
}

// ── Public data types ─────────────────────────────────────────────────────

export interface MonthlyRow {
  month:            number;
  income:           number;
  billPayments:     number;
  plannedExpenses:  number;
  unplannedBuffer:  number;
  savings:          number;
  cumSavings:       number;
  totalDebt:        number;
}

export interface DebtPayoffRow {
  month:    number;
  debts:    { id: string; name: string; current: number; min: number; avalanche: number; snowball: number }[];
  totals:   { current: number; min: number; avalanche: number; snowball: number };
}

export interface WeeklyViewSnapshot {
  startingBalance: number;
  startDateStr: string;
  numWeeks: number;
  biAnchorStr: string;
  weekPlan: Record<string, Record<string, boolean>>;
  markedDone: Record<string, string[]>;
  balanceOverrides: Record<string, Record<string, number>>;
  cashOverrides: Record<string, number>;
}

// ── Core computation ──────────────────────────────────────────────────────

export function buildMonthlyRows(
  incomes:  Income[],
  bills:    Bill[],
  expenses: Expense[],
  allocations: Allocation[] = [],
): MonthlyRow[] {
  const allocs = allocsToOneTime(allocations);

  const debtBills  = bills.filter(b => b.balance > 0 && b.interestRate > 0);
  const fixedBills = bills.filter(b => !(b.balance > 0 && b.interestRate > 0));

  const debtSchedules = new Map<string, number[]>();
  debtBills.forEach(b => {
    debtSchedules.set(b.id, amortizeSingle(b.balance, b.interestRate, b.amount,
      allocs.filter(a => a.debtId === b.id)));
  });

  const maxDebtMonths = Math.max(0, ...[...debtSchedules.values()].map(a => a.length));
  const totalMonths   = Math.min(360, Math.max(24, maxDebtMonths + 12));

  const monthlyIncome  = incomes.reduce((s, i) => s + toMonthly(i.amount, i.period), 0);
  const fixedBillTotal = fixedBills.reduce((s, b) => s + toMonthly(b.amount, b.frequency), 0);
  const plannedTotal   = expenses.filter(e => e.type === 'planned')
    .reduce((s, e) => s + toMonthly(e.amount, e.frequency), 0);
  const unplannedTotal = expenses.filter(e => e.type === 'unplanned')
    .reduce((s, e) => s + toMonthly(e.amount, e.frequency), 0);

  const rows: MonthlyRow[] = [];
  let cumSavings = 0;

  for (let m = 0; m <= totalMonths; m++) {
    let debtPayments = 0;
    let totalDebt    = 0;
    debtBills.forEach(b => {
      const sch = debtSchedules.get(b.id)!;
      const bal = sch[m] ?? 0;
      totalDebt += bal;
      if (m > 0) {
        const prevBal = sch[m - 1] ?? 0;
        if (prevBal > 0) {
          const interest = prevBal * (b.interestRate / 100 / 12);
          debtPayments += Math.min(b.amount, prevBal + interest);
        }
      }
    });

    const billPayments = fixedBillTotal + debtPayments;
    const savings      = monthlyIncome - billPayments - plannedTotal - unplannedTotal;
    cumSavings += m === 0 ? 0 : savings;

    rows.push({
      month: m, income: monthlyIncome, billPayments,
      plannedExpenses: plannedTotal, unplannedBuffer: unplannedTotal,
      savings, cumSavings, totalDebt,
    });
  }
  return rows;
}

export function buildDebtPayoffRows(
  bills: Bill[],
  monthlySavings: number,
  allocations: Allocation[] = [],
  minOverrides: Record<string, number> = {},
): DebtPayoffRow[] {
  const debts = sortByAPR(bills.filter(b => b.balance > 0 && b.interestRate > 0));
  if (debts.length === 0) return [];

  const savingsPool = monthlySavings > 0 ? monthlySavings : 0;
  const debtInputs: DebtInput[] = debts.map(b => ({
    id: b.id, balance: b.balance, apr: b.interestRate, payment: b.amount,
  }));
  const allocs = allocsToOneTime(allocations);

  const currMap = new Map<string, number[]>();
  const minMap  = new Map<string, number[]>();
  debtInputs.forEach(d => {
    currMap.set(d.id, amortizeSingle(d.balance, d.apr, d.payment, allocs.filter(a => a.debtId === d.id)));
    minMap.set(d.id,  amortizeMin(d.balance, d.apr, minOverrides[d.id] ?? null));
  });
  const avalancheMap = amortizeStrategy(debtInputs, 'avalanche', savingsPool, allocs);
  const snowballMap  = amortizeStrategy(debtInputs, 'snowball',  savingsPool, allocs);

  const maxLen = Math.max(
    ...[...currMap.values(), ...minMap.values(),
        ...avalancheMap.values(), ...snowballMap.values()].map(a => a.length),
  );

  const rows: DebtPayoffRow[] = [];
  for (let m = 0; m < maxLen; m++) {
    const debtRows = debts.map(b => ({
      id:        b.id,
      name:      b.name,
      current:   currMap.get(b.id)?.[m]       ?? 0,
      min:       minMap.get(b.id)?.[m]        ?? 0,
      avalanche: avalancheMap.get(b.id)?.[m]  ?? 0,
      snowball:  snowballMap.get(b.id)?.[m]   ?? 0,
    }));
    rows.push({
      month: m, debts: debtRows,
      totals: {
        current:   debtRows.reduce((s, d) => s + d.current,   0),
        min:       debtRows.reduce((s, d) => s + d.min,       0),
        avalanche: debtRows.reduce((s, d) => s + d.avalanche, 0),
        snowball:  debtRows.reduce((s, d) => s + d.snowball,  0),
      },
    });
  }
  return rows;
}

// ── Sheet builders ────────────────────────────────────────────────────────

function buildOverviewSheet(rows: MonthlyRow[]): XLSX.WorkSheet {
  const header = ['Month', 'Monthly Income', 'Bill Payments', 'Planned Expenses',
                  'Unplanned Buffer', 'Net Savings', 'Cumulative Savings', 'Total Debt Remaining'];
  const data: XLSX.CellObject[][] = [header.map(hdr)];
  rows.forEach(r => {
    data.push([
      numCell(r.month), currCell(r.income), currCell(r.billPayments),
      currCell(r.plannedExpenses), currCell(r.unplannedBuffer),
      currCell(r.savings), currCell(r.cumSavings), currCell(r.totalDebt),
    ]);
  });
  const ws = XLSX.utils.aoa_to_sheet(data);
  setColWidths(ws, [8, 16, 16, 18, 16, 14, 18, 20]);
  return ws;
}

function buildSingleStrategySheet(
  bills: Bill[],
  strategy: ExportStrategy,
  savingsPool: number,
  allocations: Allocation[],
  minOverrides: Record<string, number>,
): XLSX.WorkSheet {
  const debts = sortByAPR(bills.filter(b => b.balance > 0 && b.interestRate > 0));
  if (debts.length === 0) {
    return XLSX.utils.aoa_to_sheet([[hdr('No debts with balance and interest rate entered.')]]);
  }

  const debtInputs: DebtInput[] = debts.map(b => ({
    id: b.id, balance: b.balance, apr: b.interestRate, payment: b.amount,
  }));
  const allocs = allocsToOneTime(allocations);

  const balanceMap = new Map<string, number[]>();
  const minMap     = new Map<string, number[]>();

  if (strategy === 'current') {
    debtInputs.forEach(d => balanceMap.set(d.id,
      amortizeSingle(d.balance, d.apr, d.payment, allocs.filter(a => a.debtId === d.id))));
  } else if (strategy === 'min') {
    debtInputs.forEach(d => balanceMap.set(d.id,
      amortizeMin(d.balance, d.apr, minOverrides[d.id] ?? null)));
  } else {
    const stratMap = amortizeStrategy(debtInputs, strategy, savingsPool, allocs);
    debtInputs.forEach(d => balanceMap.set(d.id, stratMap.get(d.id)!));
  }
  debtInputs.forEach(d => minMap.set(d.id, amortizeMin(d.balance, d.apr, minOverrides[d.id] ?? null)));

  const maxLen = Math.max(...[...balanceMap.values()].map(a => a.length), 2);
  const paddedBal = new Map(debtInputs.map(d => [d.id, pad(balanceMap.get(d.id)!, maxLen)]));
  const extraMap  = new Map(debtInputs.map(d => [
    d.id, pad(extraAppliedArr(balanceMap.get(d.id)!, d.apr, d.payment), maxLen),
  ]));

  const data: XLSX.CellObject[][] = [];
  data.push([hdr('BudgetToTheMax — Debt Payoff Export')]);
  data.push([hdr(`Strategy: ${strategyLabel(strategy)}`)]);
  if (strategy === 'avalanche' || strategy === 'snowball') {
    data.push([hdr(`Monthly savings applied as extra pool: $${savingsPool.toFixed(2)}/month`)]);
    data.push([hdr('Debts targeted highest-APR first (Avalanche) or smallest-balance first (Snowball).')]);
  } else if (strategy === 'current') {
    data.push([hdr('Regular monthly payments only — no extra pool applied.')]);
  } else {
    data.push([hdr('Minimum payments only — balance decreases slowly.')]);
  }
  data.push([hdr(`Debts sorted by APR (highest first). Generated ${new Date().toLocaleDateString()}.`)]);
  data.push([]);

  const h1: XLSX.CellObject[] = [hdr('Month')];
  const h2: XLSX.CellObject[] = [hdr('')];
  debts.forEach(b => {
    h1.push(hdr(`${b.name} (${b.interestRate}% APR)`), hdr(''));
    h2.push(hdr('Balance'), hdr('Savings Applied'));
  });
  h1.push(hdr('Total Balance'), hdr('Total Savings Applied'));
  h2.push(hdr(''), hdr(''));
  data.push(h1); data.push(h2);

  for (let m = 0; m < maxLen; m++) {
    const row: XLSX.CellObject[] = [numCell(m)];
    let totBal = 0, totExtra = 0;
    debtInputs.forEach(d => {
      const bal   = paddedBal.get(d.id)![m];
      const extra = extraMap.get(d.id)![m];
      row.push(currCell(bal), extra > 0 ? currCell(extra) : { v: '—', t: 's' });
      totBal += bal; totExtra += extra;
    });
    row.push(currCell(totBal), totExtra > 0 ? currCell(totExtra) : { v: '—', t: 's' });
    data.push(row);
  }

  data.push([]);
  data.push([hdr('INTEREST & PAYOFF SUMMARY')]);
  data.push([
    hdr('Debt'), hdr('APR'), hdr('Starting Balance'), hdr('Monthly Payment'),
    hdr(`Interest Paid (${strategyLabel(strategy)})`), hdr('Payoff'),
    hdr('Interest Paid (Min Payment)'), hdr('Payoff (Min)'),
    hdr('Interest Saved vs Min Payment'), hdr('Total Savings Applied'),
  ]);

  let sumIntStrat = 0, sumIntMin = 0, sumExtra = 0;
  debtInputs.forEach(d => {
    const bill      = debts.find(b => b.id === d.id)!;
    const intStrat  = interestFromBalances(balanceMap.get(d.id)!, d.apr);
    const intMin    = interestFromBalances(minMap.get(d.id)!,     d.apr);
    const pmStrat   = payoffMonth(balanceMap.get(d.id)!);
    const pmMin     = payoffMonth(minMap.get(d.id)!);
    const totalExtra = (extraMap.get(d.id) ?? []).reduce((s, v) => s + v, 0);
    sumIntStrat += intStrat; sumIntMin += intMin; sumExtra += totalExtra;
    data.push([
      hdr(bill.name), pctCell(d.apr), currCell(d.balance), currCell(d.payment),
      currCell(intStrat), hdr(monthsLabel(pmStrat)),
      currCell(intMin),   hdr(monthsLabel(pmMin)),
      currCell(intMin - intStrat), currCell(totalExtra),
    ]);
  });
  data.push([
    hdr('TOTALS'), hdr(''), hdr(''), hdr(''),
    currCell(sumIntStrat), hdr(''),
    currCell(sumIntMin),   hdr(''),
    currCell(sumIntMin - sumIntStrat), currCell(sumExtra),
  ]);

  if (strategy === 'avalanche' || strategy === 'snowball') {
    data.push([]);
    data.push([hdr('HOW SAVINGS ARE APPLIED')]);
    data.push([hdr(
      strategy === 'avalanche'
        ? 'Each month the full savings pool is directed to the debt with the HIGHEST APR. When that debt is paid off, its freed payment is added to the pool.'
        : 'Each month the full savings pool is directed to the debt with the LOWEST BALANCE. When that debt is paid off, its freed payment is added to the pool.',
    )]);
    data.push([hdr(`Starting pool: $${savingsPool.toFixed(2)}/month — grows automatically as debts are eliminated.`)]);
  }

  const ws = XLSX.utils.aoa_to_sheet(data);
  setColWidths(ws, [8, ...debts.flatMap(() => [18, 18]), 18, 18]);
  return ws;
}

function buildIncomeSheet(incomes: Income[]): XLSX.WorkSheet {
  const rows: XLSX.CellObject[][] = [['Source', 'Amount', 'Period', 'Monthly Equivalent'].map(hdr)];
  let total = 0;
  incomes.forEach(i => {
    const mo = toMonthly(i.amount, i.period);
    total += mo;
    rows.push([hdr(i.name), currCell(i.amount), hdr(i.period), currCell(mo)]);
  });
  rows.push([hdr('TOTAL'), hdr(''), hdr('Monthly'), currCell(total)]);
  const ws = XLSX.utils.aoa_to_sheet(rows);
  setColWidths(ws, [24, 14, 14, 18]);
  return ws;
}

function buildBillsSheet(bills: Bill[]): XLSX.WorkSheet {
  const rows: XLSX.CellObject[][] = [
    ['Name', 'Payment', 'Frequency', 'Monthly', 'APR %', 'Balance', 'Mo. Interest'].map(hdr),
  ];
  const sorted = [
    ...sortByAPR(bills.filter(b => b.balance > 0 && b.interestRate > 0)),
    ...bills.filter(b => !(b.balance > 0 && b.interestRate > 0)),
  ];
  sorted.forEach(b => {
    const mo    = toMonthly(b.amount, b.frequency);
    const moInt = b.balance > 0 && b.interestRate > 0
      ? (b.balance * b.interestRate / 100) / 12 : 0;
    rows.push([
      hdr(b.name), currCell(b.amount), hdr(b.frequency), currCell(mo),
      b.interestRate > 0 ? pctCell(b.interestRate) : hdr('—'),
      b.balance > 0      ? currCell(b.balance)     : hdr('—'),
      moInt > 0          ? currCell(moInt)         : hdr('—'),
    ]);
  });
  const ws = XLSX.utils.aoa_to_sheet(rows);
  setColWidths(ws, [24, 14, 12, 14, 10, 14, 14]);
  return ws;
}

function buildExpensesSheet(expenses: Expense[]): XLSX.WorkSheet {
  const rows: XLSX.CellObject[][] = [
    ['Name', 'Amount', 'Type', 'Frequency', 'Monthly Equivalent'].map(hdr),
  ];
  expenses.forEach(e => {
    rows.push([
      hdr(e.name), currCell(e.amount), hdr(e.type), hdr(e.frequency),
      e.frequency !== 'one-time' ? currCell(toMonthly(e.amount, e.frequency)) : hdr('One-time'),
    ]);
  });
  const ws = XLSX.utils.aoa_to_sheet(rows);
  setColWidths(ws, [24, 14, 12, 14, 18]);
  return ws;
}

function fmtD(d: Date): string {
  return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
}
function negCell(v: number): XLSX.CellObject {
  return { v: -Math.abs(v), t: 'n', z: '"$"#,##0.00_);[Red]("$"#,##0.00)' };
}

function buildCashFlowSheet(
  bills: Bill[], incomes: Income[], expenses: Expense[],
  allocations: Allocation[],
  weeklyView: WeeklyViewSnapshot,
  accountabilityEntries: AccountabilityEntry[],
): XLSX.WorkSheet {
  const weeks = computeWeekRows(
    bills, incomes, expenses, allocations,
    weeklyView.weekPlan, weeklyView.startingBalance, weeklyView.startDateStr,
    weeklyView.numWeeks, weeklyView.biAnchorStr,
    accountabilityEntries, weeklyView.markedDone,
    weeklyView.balanceOverrides, weeklyView.cashOverrides,
  );

  const data: XLSX.CellObject[][] = [];
  data.push([hdr('BudgetToTheMax — Weekly Cash Flow')]);
  data.push([hdr(`${weeklyView.numWeeks} weeks shown  |  Starting balance: $${weeklyView.startingBalance.toLocaleString()}  |  Generated ${new Date().toLocaleDateString()}`)]);
  data.push([]);
  data.push([
    hdr('Week'), hdr('Type'), hdr('Name'), hdr('Due Date'),
    hdr('Amount'), hdr('Debt Balance After'), hdr('Notes'),
  ]);

  for (const week of weeks) {
    const planRow = weeklyView.weekPlan[week.weekKey] ?? {};
    const netSign  = week.netThisWeek >= 0 ? '+' : '';
    const netStr   = `${netSign}$${Math.round(week.netThisWeek).toLocaleString()}`;
    const balStr   = `$${Math.round(week.runningBalance).toLocaleString()}`;
    data.push([
      hdr(week.label), hdr(''), hdr(''), hdr(''), hdr(''), hdr(''),
      hdr(`Net ${netStr}  |  Balance ${balStr}`),
    ]);
    for (const item of week.incomes) {
      data.push([
        hdr(''), hdr('Income'), hdr(item.name), hdr(fmtD(item.date)),
        currCell(item.amount), hdr(''), hdr(''),
      ]);
    }
    for (const item of week.dues) {
      let type: string;
      if (item.paidOff)                                  type = 'Paid Off';
      else if (item.debtId && item.itemType === 'expense') type = 'Extra Payment';
      else if (item.isDebt)                              type = 'Debt Payment';
      else if (item.itemType === 'bill')                 type = 'Bill';
      else                                                type = 'Expense';

      const notes: string[] = [];
      if (item.isDeferred) notes.push('Deferred');
      if (item.paidOff)    notes.push('Paid off');
      if (!item.paidOff && planRow[item.key] === false) notes.push('Skipped this week');

      const amountCell: XLSX.CellObject = item.paidOff
        ? hdr('—')
        : item.amount > 0 ? negCell(item.amount) : hdr('$0');
      const balCell: XLSX.CellObject =
        item.debtBalanceAfter !== undefined && !item.paidOff
          ? currCell(item.debtBalanceAfter) : hdr('');

      data.push([
        hdr(''), hdr(type), hdr(item.name), hdr(fmtD(item.dueDate)),
        amountCell, balCell, hdr(notes.join(', ')),
      ]);
    }
    data.push([
      hdr(''), hdr('── TOTALS ──'),
      hdr(`Income +$${Math.round(week.totalIncome).toLocaleString()}`),
      hdr(`Outgoing -$${Math.round(week.totalPlanned).toLocaleString()}`),
      { v: week.netThisWeek, t: 'n', z: '"$"#,##0.00_);[Red]("$"#,##0.00)' },
      hdr(''),
      hdr(`Running balance: $${Math.round(week.runningBalance).toLocaleString()}`),
    ]);
    data.push([]);
  }

  const ws = XLSX.utils.aoa_to_sheet(data);
  setColWidths(ws, [30, 16, 32, 16, 14, 18, 34]);
  return ws;
}

// ── Public entry point ────────────────────────────────────────────────────

export interface ExportInputs {
  incomes: Income[];
  bills: Bill[];
  expenses: Expense[];
  allocations: Allocation[];
  accountabilityEntries: AccountabilityEntry[];
  minOverrides: Record<string, number>;
  weeklyView: WeeklyViewSnapshot;
  savingsGoal: number;
  monthlySavings: number;
}

export function exportToExcel(strategy: ExportStrategy, inputs: ExportInputs): void {
  const wb = XLSX.utils.book_new();
  const date = new Date().toISOString().slice(0, 10);

  const monthlyRows = buildMonthlyRows(inputs.incomes, inputs.bills, inputs.expenses, inputs.allocations);
  XLSX.utils.book_append_sheet(wb, buildOverviewSheet(monthlyRows), 'Monthly Overview');

  XLSX.utils.book_append_sheet(
    wb,
    buildSingleStrategySheet(inputs.bills, strategy, inputs.monthlySavings, inputs.allocations, inputs.minOverrides),
    strategyLabel(strategy).replace(' ', '_'),
  );

  XLSX.utils.book_append_sheet(
    wb,
    buildCashFlowSheet(inputs.bills, inputs.incomes, inputs.expenses, inputs.allocations, inputs.weeklyView, inputs.accountabilityEntries),
    'Cash Flow',
  );

  XLSX.utils.book_append_sheet(wb, buildIncomeSheet(inputs.incomes),   'Income');
  XLSX.utils.book_append_sheet(wb, buildBillsSheet(inputs.bills),      'Bills');
  XLSX.utils.book_append_sheet(wb, buildExpensesSheet(inputs.expenses), 'Expenses');

  XLSX.writeFile(wb, `BudgetToTheMax_${strategy}_${date}.xlsx`);
}
