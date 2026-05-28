import type { Period, ExpenseFrequency } from '../types/models';

/** Convert any periodic amount to its monthly equivalent. One-time → 0. */
export function toMonthly(amount: number, period: Period | ExpenseFrequency): number {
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

/** Compact short ID for client-generated entities. Matches the Angular version. */
export function uid(): string {
  return Math.random().toString(36).slice(2);
}

const USD0 = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 });
const USD2 = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

/** $1,234 — no cents. */
export function fmt(n: number): string { return USD0.format(n); }

/** $1,234.56 — with cents. */
export function fmtFull(n: number): string { return USD2.format(n); }

const PERIOD_LABELS: Record<string, string> = {
  weekly: 'Weekly',
  biweekly: 'Bi-weekly',
  monthly: 'Monthly',
  quarterly: 'Quarterly',
  yearly: 'Yearly',
  'one-time': 'One-time',
};

export function periodLabel(p: Period | ExpenseFrequency): string {
  return PERIOD_LABELS[p] ?? p;
}

/** "3 months" / "1 yr 2 mo" / "5 years" */
export function monthsLabel(months: number): string {
  if (months < 12) return `${months} month${months !== 1 ? 's' : ''}`;
  const y = Math.floor(months / 12);
  const m = months % 12;
  return m > 0 ? `${y} yr ${m} mo` : `${y} year${y !== 1 ? 's' : ''}`;
}
