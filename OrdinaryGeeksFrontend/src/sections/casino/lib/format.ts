const usd = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

export function money(n: number): string {
  return usd.format(n);
}

/** Signed money for net values: "+$60.00" / "-$25.00". */
export function signedMoney(n: number): string {
  const s = usd.format(Math.abs(n));
  return n < 0 ? `-${s}` : `+${s}`;
}

export function duration(minutes: number): string {
  if (minutes < 60) return `${minutes}m`;
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  return m === 0 ? `${h}h` : `${h}h ${m}m`;
}

/** Color token for a net value — green up, red down, neutral at zero. */
export function netColor(n: number): 'success.main' | 'error.main' | 'text.secondary' {
  if (n > 0) return 'success.main';
  if (n < 0) return 'error.main';
  return 'text.secondary';
}
