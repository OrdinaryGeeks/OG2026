/**
 * Credit-score estimation engine. Verbatim port of the Angular monolith's
 * FicoCalculatorComponent scoring logic — only the class wrapper, change
 * detection, and DOM bits are stripped. All the calibration numbers,
 * bankruptcy aging curve, scaled-hit function, factor weights, and
 * positive/negative feedback strings are identical.
 *
 * Pure functions only — no localStorage, no React.
 */

export type ScoreSystem = 'fico' | 'vantage';

export interface ScoreFactor {
  label: string;
  /** 0–100 health score for the factor */
  score: number;
  /** Decimal weight, e.g. 0.35 */
  weight: number;
  color: string;
}

export interface ScoreBand { label: string; color: string; }

export interface ScoreResult {
  score: number;
  band: ScoreBand;
  gaugePct: number;
  rangeMin: number;
  rangeMax: number;
  factors: ScoreFactor[];
  positives: string[];
  negatives: string[];
  scoreSystem: ScoreSystem;
}

export interface FicoInputs {
  // Payment history
  totalPayments: number;
  onTimePayments: number;
  late30: number;
  late60: number;
  late90: number;
  monthsSinceLate: number;
  collections: number;
  bankruptcies: number;
  bankruptcyChapter: 7 | 13;
  monthsSinceBankruptcy: number;
  foreclosures: number;
  medCollections: number;
  // Amounts owed
  totalLimit: number;
  totalBalance: number;
  cardsWithBalance: number;
  totalCards: number;
  installBalance: number;
  installOriginal: number;
  // VantageScore extras
  availableCredit: number;
  totalDebt: number;
  // History length
  oldestAccount: number;
  avgAge: number;
  newestAccount: number;
  openAccounts: number;
  // Credit mix
  mixCards: number;
  mixInstall: number;
  mixMortgage: number;
  // New credit
  inquiries12: number;
  inquiries24: number;
  newAccounts: number;
  monthsSinceNew: number;
  // Trended
  balanceTrend: 'decreasing' | 'stable' | 'increasing';
  paymentPattern: 'transactor' | 'revolver';
}

export const DEFAULT_FICO_INPUTS: FicoInputs = {
  totalPayments: 24, onTimePayments: 24,
  late30: 0, late60: 0, late90: 0, monthsSinceLate: 0,
  collections: 0, bankruptcies: 0, bankruptcyChapter: 7, monthsSinceBankruptcy: 0,
  foreclosures: 0, medCollections: 0,
  totalLimit: 10000, totalBalance: 2000, cardsWithBalance: 1, totalCards: 3,
  installBalance: 0, installOriginal: 0,
  availableCredit: 8000, totalDebt: 2000,
  oldestAccount: 5, avgAge: 3, newestAccount: 12, openAccounts: 5,
  mixCards: 2, mixInstall: 1, mixMortgage: 0,
  inquiries12: 0, inquiries24: 0, newAccounts: 0, monthsSinceNew: 12,
  balanceTrend: 'stable', paymentPattern: 'revolver',
};

// ── FICO model catalog ────────────────────────────────────────────────────
export interface FicoModel { value: string; label: string; }
export interface FicoModelGroup { label: string; models: FicoModel[]; }

export const FICO_MODEL_GROUPS: FicoModelGroup[] = [
  {
    label: 'General purpose (most common)',
    models: [
      { value: 'FICO Score 8',  label: 'FICO Score 8 — most widely used by lenders' },
      { value: 'FICO Score 9',  label: 'FICO Score 9 — ignores paid collections, weighs medical debt less' },
      { value: 'FICO Score 10', label: 'FICO Score 10 — latest base model' },
      { value: 'FICO Score 10T', label: 'FICO Score 10T — uses 24-month trended data' },
      { value: 'FICO Score 3',  label: 'FICO Score 3 — older general purpose model' },
      { value: 'FICO Score 4 (Equifax)',    label: 'FICO Score 4 — Equifax version' },
      { value: 'FICO Score 4 (TransUnion)', label: 'FICO Score 4 — TransUnion version' },
      { value: 'FICO Score 5 (Experian)',   label: 'FICO Score 5 — Experian version' },
    ],
  },
  {
    label: 'Mortgage (required by Fannie Mae / Freddie Mac)',
    models: [
      { value: 'FICO Score 2 (Experian)',             label: 'FICO Score 2 — Experian/Fair Isaac Risk Model v2' },
      { value: 'FICO Score 4 (TransUnion) Mortgage',  label: 'FICO Score 4 — TransUnion FICO Risk Score 04' },
      { value: 'FICO Score 5 (Equifax) Mortgage',     label: 'FICO Score 5 — Equifax Beacon 5.0' },
    ],
  },
  {
    label: 'Auto lending',
    models: [
      { value: 'FICO Auto Score 2',  label: 'FICO Auto Score 2' },
      { value: 'FICO Auto Score 4',  label: 'FICO Auto Score 4' },
      { value: 'FICO Auto Score 8',  label: 'FICO Auto Score 8 — emphasizes auto loan history' },
      { value: 'FICO Auto Score 9',  label: 'FICO Auto Score 9 — latest auto model' },
      { value: 'FICO Auto Score 10', label: 'FICO Auto Score 10' },
      { value: 'FICO Auto Score 10T', label: 'FICO Auto Score 10T — trended auto' },
    ],
  },
  {
    label: 'Credit cards / bankcard',
    models: [
      { value: 'FICO Bankcard Score 2', label: 'FICO Bankcard Score 2' },
      { value: 'FICO Bankcard Score 4', label: 'FICO Bankcard Score 4' },
      { value: 'FICO Bankcard Score 8', label: 'FICO Bankcard Score 8 — emphasizes credit card history' },
      { value: 'FICO Bankcard Score 9', label: 'FICO Bankcard Score 9' },
      { value: 'FICO Bankcard Score 10', label: 'FICO Bankcard Score 10' },
      { value: 'FICO Bankcard Score 10T', label: 'FICO Bankcard Score 10T — trended bankcard' },
    ],
  },
  {
    label: 'Specialty models',
    models: [
      { value: 'FICO Score XD 2',       label: 'FICO Score XD 2 — thin/no credit file (uses utility/telecom data)' },
      { value: 'FICO Resilience Index', label: 'FICO Resilience Index — economic stress resilience (1–99, lower = more resilient)' },
      { value: 'FICO Score NextGen',    label: 'FICO Score NextGen — 150–950 range' },
    ],
  },
];

export const VANTAGE_MODELS: FicoModel[] = [
  { value: 'VantageScore 4.0', label: 'VantageScore 4.0 — latest model, used by many free services' },
  { value: 'VantageScore 3.0', label: 'VantageScore 3.0 — widely used, range 300–850' },
];

// ── Helpers (identical to Angular) ────────────────────────────────────────

export function getUtilization(i: FicoInputs): number {
  return i.totalLimit > 0 ? (i.totalBalance / i.totalLimit) * 100 : 0;
}

export function getOnTimeRate(i: FicoInputs): number {
  return i.totalPayments > 0
    ? Math.min(100, Math.round((i.onTimePayments / i.totalPayments) * 100))
    : 100;
}

/** Scaled point deduction — bigger when running score is higher. */
function scaledHit(currentScore: number, baseHit: number): number {
  const ratio = Math.max(0, (currentScore - 450) / 400);
  return baseHit * Math.pow(ratio, 0.85);
}

/** Bankruptcy aging multiplier — same piecewise curve as Angular. */
export function bankruptcyAgingMultiplier(monthsSince: number, chapter: number): number {
  const ch13Limit = 84, ch7Limit = 120;
  if (chapter === 13 && monthsSince >= ch13Limit) return 0;
  if (monthsSince >= ch7Limit) return 0;
  if      (monthsSince <  12) return 1.00;
  else if (monthsSince <  24) return 0.85;
  else if (monthsSince <  36) return 0.65;
  else if (monthsSince <  48) return 0.45;
  else if (monthsSince <  60) return 0.28;
  else if (monthsSince <  72) return 0.16;
  else if (monthsSince <  84) return 0.08;
  else if (monthsSince <  96) return 0.05;
  else if (monthsSince < 108) return 0.03;
  else                        return 0.01;
}

function getRange(model: string): [number, number] {
  if (model === 'FICO Resilience Index') return [1, 99];
  if (model === 'FICO Score NextGen')    return [150, 950];
  return [300, 850];
}

function getScoreColor(pct: number): string {
  if (pct < 0.35) return '#E24B4A';
  if (pct < 0.55) return '#EF9F27';
  if (pct < 0.75) return '#639922';
  return '#1D9E75';
}

function getBand(score: number, model: string): ScoreBand {
  if (model === 'FICO Resilience Index') {
    if (score <= 30) return { label: 'Very resilient',              color: '#1D9E75' };
    if (score <= 50) return { label: 'Resilient',                   color: '#639922' };
    if (score <= 70) return { label: 'Moderately sensitive',        color: '#EF9F27' };
    return            { label: 'Sensitive to economic stress',      color: '#E24B4A' };
  }
  if (score >= 800) return { label: 'Exceptional', color: '#1D9E75' };
  if (score >= 740) return { label: 'Very good',   color: '#639922' };
  if (score >= 670) return { label: 'Good',        color: '#8fbe3a' };
  if (score >= 580) return { label: 'Fair',        color: '#EF9F27' };
  return             { label: 'Poor',              color: '#E24B4A' };
}

// ── FICO scoring ──────────────────────────────────────────────────────────

export function calculateFicoScore(i: FicoInputs, model: string): ScoreResult {
  const [rangeMin, rangeMax] = getRange(model);
  const isResi = model === 'FICO Resilience Index';
  const isNextGen = model === 'FICO Score NextGen';

  const onTimeRate = getOnTimeRate(i);
  const util = getUtilization(i);
  const isTrendedModel = model.includes('10T');

  let payLoss = 0, utilLoss = 0, histLoss = 0, mixLoss = 0, newLoss = 0;
  let s = 850;

  // ── 1. Payment history ──
  const hasExplicitLates = (i.late30 + i.late60 + i.late90) > 0;
  if (onTimeRate < 100 && !hasExplicitLates) {
    const missed = 100 - onTimeRate;
    const hit = scaledHit(s, missed * 1.2);
    s -= hit; payLoss += hit;
  }

  const isMortgage = model.includes('Mortgage') || /Score [245]/.test(model);
  const lateMultiplier = isMortgage ? 1.4 : 1.0;

  for (let n = 0; n < i.late30; n++) { const h = scaledHit(s, 70)  * lateMultiplier; s -= h; payLoss += h; }
  for (let n = 0; n < i.late60; n++) { const h = scaledHit(s, 95)  * lateMultiplier; s -= h; payLoss += h; }
  for (let n = 0; n < i.late90; n++) { const h = scaledHit(s, 125) * lateMultiplier; s -= h; payLoss += h; }

  const totalLates = i.late30 + i.late60 + i.late90;
  if (totalLates > 0 && i.monthsSinceLate > 0) {
    const recoveryRate = Math.min(i.monthsSinceLate / 84, 1);
    const recovered = payLoss * 0.6 * recoveryRate * 0.5;
    s += recovered; payLoss -= recovered;
  }

  for (let n = 0; n < i.collections; n++) { const h = scaledHit(s, 40); s -= h; payLoss += h; }

  const bkMult = bankruptcyAgingMultiplier(i.monthsSinceBankruptcy, i.bankruptcyChapter);
  for (let n = 0; n < i.bankruptcies; n++) { const h = scaledHit(s, 220) * bkMult; s -= h; payLoss += h; }

  for (let n = 0; n < i.foreclosures; n++) { const h = scaledHit(s, 160); s -= h; payLoss += h; }

  const isNewModel = model.includes('9') || model.includes('10');
  for (let n = 0; n < i.medCollections; n++) {
    const h = scaledHit(s, isNewModel ? 12 : 35);
    s -= h; payLoss += h;
  }

  // ── 2. Amounts owed ──
  let utilHitBase = 0;
  if      (util <= 1)  utilHitBase = 0;
  else if (util <= 9)  utilHitBase = 0;
  else if (util <= 19) utilHitBase = 8;
  else if (util <= 29) utilHitBase = 22;
  else if (util <= 49) utilHitBase = 50;
  else if (util <= 74) utilHitBase = 95;
  else if (util <= 89) utilHitBase = 130;
  else                 utilHitBase = 165;
  if (model.includes('Bankcard')) utilHitBase *= 1.2;
  if (utilHitBase > 0) { const h = scaledHit(s, utilHitBase); s -= h; utilLoss += h; }

  if (i.totalCards > 0 && i.cardsWithBalance > 0) {
    const ratio = i.cardsWithBalance / i.totalCards;
    if (ratio > 0.5) { const h = scaledHit(s, 12); s -= h; utilLoss += h; }
  }

  if (i.installOriginal > 0) {
    const installRatio = i.installBalance / i.installOriginal;
    if (installRatio > 0.7) { const h = scaledHit(s, 10); s -= h; utilLoss += h; }
  }

  // ── 3. Length of credit history ──
  let histHitBase = 0;
  if      (i.oldestAccount >= 15) histHitBase = 0;
  else if (i.oldestAccount >= 10) histHitBase = 8;
  else if (i.oldestAccount >= 7)  histHitBase = 18;
  else if (i.oldestAccount >= 5)  histHitBase = 32;
  else if (i.oldestAccount >= 3)  histHitBase = 50;
  else if (i.oldestAccount >= 2)  histHitBase = 70;
  else if (i.oldestAccount >= 1)  histHitBase = 95;
  else                            histHitBase = 130;
  if (i.avgAge < 2 && i.oldestAccount >= 2) histHitBase += 15;
  if (i.newestAccount < 6) histHitBase += 8;
  if (histHitBase > 0) { const h = scaledHit(s, histHitBase); s -= h; histLoss += h; }

  // ── 4. Credit mix ──
  let mixHitBase = 0;
  if (i.mixCards === 0)    mixHitBase += 18;
  if (i.mixInstall === 0 && i.mixMortgage === 0) mixHitBase += 22;
  if (i.openAccounts < 3)  mixHitBase += 12;
  if (mixHitBase > 0) { const h = scaledHit(s, mixHitBase); s -= h; mixLoss += h; }

  // ── 5. New credit ──
  for (let n = 0; n < i.inquiries12; n++) { const h = scaledHit(s, 7); s -= h; newLoss += h; }
  const olderInq = Math.max(0, i.inquiries24 - i.inquiries12);
  if (olderInq > 0) { const h = scaledHit(s, olderInq * 2); s -= h; newLoss += h; }
  for (let n = 0; n < i.newAccounts; n++) { const h = scaledHit(s, 6); s -= h; newLoss += h; }
  if (i.monthsSinceNew >= 12 && i.newAccounts === 0 && i.inquiries12 === 0) {
    s = Math.min(850, s + 5);
  }

  // Trended data
  if (isTrendedModel) {
    if (i.balanceTrend   === 'decreasing')  s = Math.min(850, s + 12);
    else if (i.balanceTrend === 'increasing') { s -= 18; utilLoss += 18; }
    if (i.paymentPattern === 'transactor')  s = Math.min(850, s + 8);
    else if (i.paymentPattern === 'revolver') { s -= 6; utilLoss += 6; }
  }

  let score: number;
  if (isResi)        score = Math.round(99 - ((s - 300) / 550) * 98);
  else if (isNextGen) score = Math.round(150 + ((s - 300) / 550) * 800);
  else                score = Math.max(rangeMin, Math.min(rangeMax, Math.round(s)));

  const gaugePct = isResi
    ? ((score - 1) / 98) * 100
    : ((score - rangeMin) / (rangeMax - rangeMin)) * 100;

  const cap = (loss: number, max: number) => Math.max(0, Math.round(100 - (loss / max) * 100));
  const factors: ScoreFactor[] = [
    { label: 'Payment history',             score: cap(payLoss,  280), weight: 0.35, color: getScoreColor(cap(payLoss,  280)/100) },
    { label: 'Amounts owed / utilization',  score: cap(utilLoss, 200), weight: model.includes('Bankcard') ? 0.32 : 0.30, color: getScoreColor(cap(utilLoss, 200)/100) },
    { label: 'Length of credit history',    score: cap(histLoss, 160), weight: 0.15, color: getScoreColor(cap(histLoss, 160)/100) },
    { label: 'Credit mix',                  score: cap(mixLoss,   60), weight: 0.10, color: getScoreColor(cap(mixLoss,   60)/100) },
    { label: 'New credit',                  score: cap(newLoss,   80), weight: 0.10, color: getScoreColor(cap(newLoss,   80)/100) },
  ];

  const positives: string[] = [];
  const negatives: string[]  = [];

  if (onTimeRate >= 99 && totalLates === 0)
    positives.push('Perfect on-time payment record — the largest single factor (35%)');
  else if (onTimeRate >= 95)
    positives.push(`Strong on-time rate (${onTimeRate}%)`);
  else if (onTimeRate < 90)
    negatives.push(`On-time rate of ${onTimeRate}% is severely impacting your score (~${Math.round(payLoss)} pts lost)`);

  if (totalLates > 0) {
    negatives.push(`${totalLates} late payment(s) — costing approximately ${Math.round(payLoss - (onTimeRate < 100 ? scaledHit(850, (100 - onTimeRate) * 1.2) : 0))} pts; recency matters most`);
  }
  if (i.bankruptcies > 0) {
    if (bkMult >= 0.85)      negatives.push(`Bankruptcy (Ch.${i.bankruptcyChapter}, ~${(i.monthsSinceBankruptcy/12).toFixed(1)} yrs) — full impact phase, ~${Math.round(220 * bkMult * i.bankruptcies)} pts at this score level`);
    else if (bkMult >= 0.40) negatives.push(`Bankruptcy ~${(i.monthsSinceBankruptcy/12).toFixed(1)} yrs ago — currently costing ~${Math.round(220 * bkMult)} pts; will continue improving as it ages`);
    else if (bkMult > 0)     positives.push(`Bankruptcy has aged significantly — only ~${Math.round(220 * bkMult)} pts of impact remain`);
    else                     positives.push('Bankruptcy has aged off — no remaining penalty');
  }
  if (i.foreclosures > 0) negatives.push('Foreclosure on record — major derogatory event');
  if (i.collections > 0) negatives.push(`${i.collections} collection(s) — each ~25-50 pts at this score level`);

  if (util > 0 && util <= 9)       positives.push(`Excellent utilization (${Math.round(util)}%) — under 10% is the FICO sweet spot`);
  else if (util <= 29 && util > 9) positives.push(`Reasonable utilization (${Math.round(util)}%) — getting under 10% would help further`);
  else if (util > 29 && util <= 49) negatives.push(`Utilization at ${Math.round(util)}% — costing ~${Math.round(utilLoss)} pts; aim for under 30%`);
  else if (util > 49 && util <= 74) negatives.push(`High utilization (${Math.round(util)}%) — costing ~${Math.round(utilLoss)} pts`);
  else if (util > 74)               negatives.push(`Very high utilization (${Math.round(util)}%) — paying down balances is the fastest score boost`);

  if (i.oldestAccount >= 10)     positives.push(`Long credit history (${i.oldestAccount} years on oldest account) — strong foundation`);
  else if (i.oldestAccount < 2)  negatives.push('Thin credit history — needs time to mature; keep accounts open');

  if (i.mixCards > 0 && (i.mixInstall > 0 || i.mixMortgage > 0))
    positives.push('Healthy mix of revolving + installment credit');
  else if (i.mixCards === 0)
    negatives.push('No revolving accounts (credit cards) on file — adding one helps');

  if (i.inquiries12 >= 3) negatives.push(`${i.inquiries12} hard inquiries in the last 12 months — costing ~${i.inquiries12 * 7} pts`);
  else if (i.inquiries12 === 0 && i.monthsSinceNew >= 12) positives.push('No recent credit-seeking activity — score has stabilized');

  if (i.medCollections > 0 && isNewModel)
    positives.push(`${model} weighs medical collections less heavily than older models`);

  return { score, band: getBand(score, model), gaugePct, rangeMin, rangeMax, factors, positives, negatives, scoreSystem: 'fico' };
}

// ── VantageScore scoring ──────────────────────────────────────────────────

export function calculateVantageScore(i: FicoInputs, model: string): ScoreResult {
  const is40 = model === 'VantageScore 4.0';
  const onTimeRate = getOnTimeRate(i);
  const util = getUtilization(i);

  let payLoss = 0, depthLoss = 0, utilLoss = 0, balLoss = 0, recentLoss = 0, availLoss = 0;
  let s = 850;

  const hasExplicitLatesVs = (i.late30 + i.late60 + i.late90) > 0;
  if (onTimeRate < 100 && !hasExplicitLatesVs) {
    const missed = 100 - onTimeRate;
    const h = scaledHit(s, missed * 1.4);
    s -= h; payLoss += h;
  }
  for (let n = 0; n < i.late30; n++) { const h = scaledHit(s, 60);  s -= h; payLoss += h; }
  for (let n = 0; n < i.late60; n++) { const h = scaledHit(s, 88);  s -= h; payLoss += h; }
  for (let n = 0; n < i.late90; n++) { const h = scaledHit(s, 115); s -= h; payLoss += h; }

  const totalLates = i.late30 + i.late60 + i.late90;
  if (totalLates > 0 && i.monthsSinceLate > 0) {
    const recoveryRate = Math.min(i.monthsSinceLate / 84, 1);
    const recovered = payLoss * 0.55 * recoveryRate * 0.5;
    s += recovered; payLoss -= recovered;
  }
  for (let n = 0; n < i.collections; n++) { const h = scaledHit(s, 38); s -= h; payLoss += h; }

  const bkMult = bankruptcyAgingMultiplier(i.monthsSinceBankruptcy, i.bankruptcyChapter);
  for (let n = 0; n < i.bankruptcies; n++) { const h = scaledHit(s, 230) * bkMult; s -= h; payLoss += h; }
  for (let n = 0; n < i.foreclosures; n++) { const h = scaledHit(s, 165); s -= h; payLoss += h; }
  for (let n = 0; n < i.medCollections; n++) {
    const h = scaledHit(s, is40 ? 8 : 28);
    s -= h; payLoss += h;
  }

  // Depth of credit
  let depthHit = 0;
  if      (i.oldestAccount >= 15) depthHit = 0;
  else if (i.oldestAccount >= 10) depthHit = 10;
  else if (i.oldestAccount >= 7)  depthHit = 22;
  else if (i.oldestAccount >= 5)  depthHit = 38;
  else if (i.oldestAccount >= 3)  depthHit = 58;
  else if (i.oldestAccount >= 2)  depthHit = 78;
  else if (i.oldestAccount >= 1)  depthHit = 100;
  else                            depthHit = 135;
  if (i.avgAge < 2 && i.oldestAccount >= 2) depthHit += 12;
  if (i.mixCards === 0)    depthHit += 15;
  if (i.mixInstall === 0 && i.mixMortgage === 0) depthHit += 18;
  if (i.openAccounts < 3)  depthHit += 10;
  if (depthHit > 0) { const h = scaledHit(s, depthHit); s -= h; depthLoss += h; }

  // Utilization
  let utilHitBase = 0;
  if      (util <= 1)  utilHitBase = 0;
  else if (util <= 9)  utilHitBase = 0;
  else if (util <= 19) utilHitBase = 10;
  else if (util <= 29) utilHitBase = 28;
  else if (util <= 49) utilHitBase = 62;
  else if (util <= 74) utilHitBase = 115;
  else if (util <= 89) utilHitBase = 155;
  else                 utilHitBase = 195;
  if (utilHitBase > 0) { const h = scaledHit(s, utilHitBase); s -= h; utilLoss += h; }
  if (i.totalCards > 0 && i.cardsWithBalance > 0) {
    const ratio = i.cardsWithBalance / i.totalCards;
    if (ratio > 0.5) { const h = scaledHit(s, 10); s -= h; utilLoss += h; }
  }

  // Balances
  const totalCreditLine = i.totalLimit + (i.installOriginal || 0);
  const debtRatio = totalCreditLine > 0 ? (i.totalDebt / totalCreditLine) : 0;
  let balHitBase = 0;
  if      (debtRatio <= 0.10) balHitBase = 0;
  else if (debtRatio <= 0.20) balHitBase = 8;
  else if (debtRatio <= 0.35) balHitBase = 22;
  else if (debtRatio <= 0.50) balHitBase = 42;
  else if (debtRatio <= 0.70) balHitBase = 65;
  else                        balHitBase = 95;
  if (is40) {
    if      (i.balanceTrend === 'decreasing') balHitBase = Math.max(0, balHitBase - 18);
    else if (i.balanceTrend === 'increasing') balHitBase += 22;
  }
  if (balHitBase > 0) { const h = scaledHit(s, balHitBase); s -= h; balLoss += h; }

  // Recent credit
  for (let n = 0; n < i.inquiries12; n++) { const h = scaledHit(s, 6); s -= h; recentLoss += h; }
  for (let n = 0; n < i.newAccounts; n++) { const h = scaledHit(s, 5); s -= h; recentLoss += h; }
  if (i.monthsSinceNew >= 12 && i.newAccounts === 0 && i.inquiries12 === 0) {
    s = Math.min(850, s + 4);
  }

  // Available credit
  if (i.totalLimit < 5000 && i.openAccounts > 0) { const h = scaledHit(s, 12); s -= h; availLoss += h; }
  if (i.availableCredit < 1000 && i.totalLimit > 0) { const h = scaledHit(s, 18); s -= h; availLoss += h; }

  const score = Math.max(300, Math.min(850, Math.round(s)));
  const gaugePct = ((score - 300) / 550) * 100;

  const cap = (loss: number, max: number) => Math.max(0, Math.round(100 - (loss / max) * 100));
  const factors: ScoreFactor[] = [
    { label: 'Payment history',     score: cap(payLoss,    300), weight: 0.40, color: getScoreColor(cap(payLoss,    300)/100) },
    { label: 'Depth of credit',     score: cap(depthLoss,  170), weight: 0.21, color: getScoreColor(cap(depthLoss,  170)/100) },
    { label: 'Credit utilization',  score: cap(utilLoss,   220), weight: 0.20, color: getScoreColor(cap(utilLoss,   220)/100) },
    { label: 'Balances',            score: cap(balLoss,    100), weight: 0.11, color: getScoreColor(cap(balLoss,    100)/100) },
    { label: 'Recent credit',       score: cap(recentLoss,  50), weight: 0.05, color: getScoreColor(cap(recentLoss,  50)/100) },
    { label: 'Available credit',    score: cap(availLoss,   30), weight: 0.03, color: getScoreColor(cap(availLoss,   30)/100) },
  ];

  const positives: string[] = [];
  const negatives: string[]  = [];

  if (onTimeRate >= 99 && totalLates === 0)
    positives.push('Perfect on-time record — VantageScore weights this at 40% of your score');
  else if (onTimeRate >= 95)
    positives.push(`Strong on-time rate (${onTimeRate}%)`);
  else
    negatives.push(`On-time rate of ${onTimeRate}% costs ~${Math.round(payLoss)} pts on VantageScore (40% weight)`);

  if (i.bankruptcies > 0) {
    if (bkMult >= 0.85) negatives.push(`Bankruptcy (Ch.${i.bankruptcyChapter}, ~${(i.monthsSinceBankruptcy/12).toFixed(1)} yrs) — full impact: ~${Math.round(230 * bkMult)} pts`);
    else if (bkMult > 0) negatives.push(`Bankruptcy ~${(i.monthsSinceBankruptcy/12).toFixed(1)} yrs ago — currently ~${Math.round(230 * bkMult)} pts impact`);
    else positives.push('Bankruptcy has aged off — no remaining penalty');
  }
  if (i.collections > 0) negatives.push(`${i.collections} collection(s)`);
  if (util > 0 && util <= 9) positives.push(`Excellent utilization (${Math.round(util)}%)`);
  else if (util > 29) negatives.push(`Utilization at ${Math.round(util)}% — VantageScore reacts harder to this than FICO; ~${Math.round(utilLoss)} pts lost`);

  if (i.oldestAccount >= 10) positives.push(`Long credit history (${i.oldestAccount} yrs) — strong depth`);
  else if (i.oldestAccount < 2) negatives.push('Thin credit history — VS rewards depth heavily');

  if (is40 && i.balanceTrend === 'decreasing')
    positives.push('Decreasing balance trend — VS 4.0 rewards this with trended data');
  else if (is40 && i.balanceTrend === 'increasing')
    negatives.push('Rising balance trend — VS 4.0 penalizes this with trended data');

  if (is40 && i.medCollections > 0)
    positives.push('VS 4.0 weighs medical collections less than older models');
  if (i.inquiries12 >= 3) negatives.push(`${i.inquiries12} recent inquiries`);

  return { score, band: getBand(score, model), gaugePct, rangeMin: 300, rangeMax: 850, factors, positives, negatives, scoreSystem: 'vantage' };
}
