// ── Pure amortization math ─────────────────────────────────────────────────
// Verbatim port of the Angular monolith's amortize.ts. No framework code.

export interface DebtInput {
  id: string;
  balance: number;
  apr: number;      // annual %, e.g. 19.99
  payment: number;  // monthly payment
}

export interface OneTimeAlloc {
  debtId: string;
  month: number;  // 1-based from now
  amount: number;
}

/** Monthly compound interest amortization for a single debt.
 *  Returns array of end-of-month balances: index 0 = starting balance. */
export function amortizeSingle(
  balance: number,
  apr: number,
  monthlyPayment: number,
  allocations: OneTimeAlloc[] = [],
  maxMonths = 600,
): number[] {
  const rate = apr / 100 / 12;
  const out = [balance];
  for (let m = 1; m <= maxMonths; m++) {
    const prev = out[m - 1];
    if (prev <= 0) break;
    const interest = prev * rate;
    const extra = allocations
      .filter(a => a.month === m)
      .reduce((s, a) => s + a.amount, 0);
    const payment = Math.min(monthlyPayment + extra, prev + interest);
    const next = Math.max(0, prev + interest - payment);
    out.push(next);
    if (next === 0) break;
  }
  return out;
}

/** Minimum-payment amortization. minPayment = null → auto (2% of balance or $25).
 *  Re-calculates minimum each month so it shrinks as balance does. */
export function amortizeMin(
  balance: number,
  apr: number,
  minPayment: number | null = null,
  maxMonths = 600,
): number[] {
  const rate = apr / 100 / 12;
  const out = [balance];
  for (let m = 1; m <= maxMonths; m++) {
    const prev = out[m - 1];
    if (prev <= 0) break;
    const interest = prev * rate;
    const pmt = minPayment != null
      ? minPayment
      : Math.max(25, prev * 0.02);
    const payment = Math.min(pmt, prev + interest);
    const next = Math.max(0, prev + interest - payment);
    out.push(next);
    if (next === 0) break;
  }
  return out;
}

/** Multi-debt avalanche or snowball strategy simulation.
 *  Extra pool is a recurring monthly amount on top of each debt's own payment.
 *  When a debt is paid off its freed-up payment is added to the pool (snowball effect).
 *  Returns a map of debtId → balance array. */
export function amortizeStrategy(
  debts: DebtInput[],
  strategy: 'avalanche' | 'snowball',
  extraPoolPerMonth: number,
  allocations: OneTimeAlloc[] = [],
  maxMonths = 600,
): Map<string, number[]> {
  const balances = new Map(debts.map(d => [d.id, d.balance]));
  const result   = new Map(debts.map(d => [d.id, [d.balance]]));
  let pool = extraPoolPerMonth;

  for (let m = 1; m <= maxMonths; m++) {
    const active = debts
      .filter(d => (balances.get(d.id) ?? 0) > 0)
      .sort((a, b) =>
        strategy === 'avalanche'
          ? b.apr - a.apr
          : (balances.get(a.id) ?? 0) - (balances.get(b.id) ?? 0),
      );
    if (active.length === 0) break;
    const target = active[0];
    let freed = 0;

    for (const d of debts) {
      const bal  = balances.get(d.id) ?? 0;
      const hist = result.get(d.id)!;
      if (bal <= 0) { hist.push(0); continue; }

      const interest = bal * (d.apr / 100 / 12);
      const oneTime  = allocations
        .filter(a => a.debtId === d.id && a.month === m)
        .reduce((s, a) => s + a.amount, 0);
      const payment  = Math.min(
        d.payment + oneTime + (d.id === target.id ? pool : 0),
        bal + interest,
      );
      const next = Math.max(0, bal + interest - payment);
      balances.set(d.id, next);
      hist.push(next);
      if (bal > 0 && next === 0) freed += d.payment;
    }
    pool += freed;

    if ([...balances.values()].every(b => b <= 0)) break;
  }

  // Pad all arrays to equal length
  const maxLen = Math.max(...[...result.values()].map(a => a.length));
  result.forEach(arr => { while (arr.length < maxLen) arr.push(0); });
  return result;
}

/** Total interest paid, derived from the balance history. */
export function interestFromBalances(balances: number[], apr: number): number {
  const rate = apr / 100 / 12;
  let total = 0;
  for (let m = 1; m < balances.length; m++) {
    total += balances[m - 1] * rate;
  }
  return total;
}

/** Month index at which balance first reaches 0. Returns null if never paid off. */
export function payoffMonth(balances: number[]): number | null {
  const idx = balances.findIndex(b => b <= 0);
  return idx === -1 ? null : idx;
}

/**
 * Convert an ISO date string to an amortization month number (1-based from now).
 * Month 1 = current or past dates (apply immediately).
 * Month 2 = one calendar month from now, etc.
 */
export function dateToAmortMonth(dateStr: string): number {
  const d   = new Date(dateStr + 'T00:00:00');
  const now = new Date();
  const diff = (d.getFullYear() - now.getFullYear()) * 12
             + (d.getMonth()   - now.getMonth());
  return Math.max(1, diff + 1);
}
