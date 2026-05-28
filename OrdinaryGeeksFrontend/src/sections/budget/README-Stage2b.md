# Stage 2b — Budget React section (heavy components)

This is an **incremental** package — apply on top of Stage 2a. Unzip this archive into the same `OrdinaryGeeksFrontend/` location and let the new files overwrite the four stubs from Stage 2a. Nothing else from 2a is touched.

## What ships in 2b

```
src/sections/budget/
  lib/
    weeklyCompute.ts         # NEW — week-by-week scheduler (verbatim port)
    ficoCompute.ts           # NEW — FICO/VantageScore engine (verbatim port)
    export.ts                # NEW — XLSX builder + monthly/debt row builders
  store/
    weeklyViewStore.ts       # NEW — per-page weekly view state (settings, plan, locks, paid/done)
  pages/
    DebtPage.tsx             # REPLACES stub — full Chart.js implementation
    CashFlowPage.tsx         # REPLACES stub — full week-by-week planner
    FicoPage.tsx             # REPLACES stub — full scoring estimator
    ReportsPage.tsx          # REPLACES stub — monthly + debt preview tables, XLSX export, print, JSON backup/restore
  INTEGRATION-build-config-2b.txt   # the three new deps to install
```

The four overwritten stub files used to contain a single `<Alert>` saying "coming in Stage 2b" — those are now the real implementations.

## Install steps

1. **Unzip** this archive into your OrdinaryGeeksFrontend tree. The four pages overwrite the Stage 2a stubs; the four new files in `lib/` and `store/` are added.
2. **Install three new dependencies:**
   ```
   npm install chart.js@^4 react-chartjs-2@^5 xlsx@^0.18
   ```
   No other config changes needed — `vite.config.ts` and `tsconfig.app.json` patches from Stage 2a still cover everything.
3. **`npm run dev`** → the four tabs now work.

## What each new page does

### DebtPage
- Strategy toggle (Current / Avalanche / Snowball) and extra-payment pool (auto-defaulted to monthly savings).
- Chart.js line graph with up to four series per debt: current plan (solid), no-extras baseline (dotted, only if allocations exist), min-payment baseline (dashed), strategy plan (bold dotted).
- Debt chip selector — click to toggle which debts appear on the chart.
- Per-debt stats table with payoff time, total interest, savings vs min, "unpayable" warning when payment ≤ interest, and inline-edit minimum-payment override.
- One-time extra payment editor (add/edit/remove allocations with date + amount + optional label).

### CashFlowPage
- Controls: starting balance, start date, biweekly pay anchor, # weeks (with 3mo/6mo/1yr/2yr/5yr presets), weekly/monthly view toggle, reset plans.
- Year + month jump nav (sticky) — click any month chip to jump.
- Months as collapsible cards with weeks inside; each week card shows:
  - Income summary line.
  - Active dues table — each row: planned toggle, lock, mark paid, mark done outside.
  - Running balance with inline "Correct" form for actual-cash override.
  - Bulk actions: Pay all, Defer all, Lock week, Extra payment form, Correct debt balance form.
  - Collapsible "Paid" and "Done outside cash flow" sections with undo buttons.
- Monthly view: summary table with income, planned, net, end balance per month.

### FicoPage
- FICO ↔ VantageScore toggle with grouped model picker (FICO has 5 groups including Mortgage, Auto, Bankcard, Specialty incl. Resilience Index and NextGen).
- Accordion sections for every input category — payment history (including bankruptcy chapter + months-since with live phase description), amounts owed, length + mix, new credit, trended data (only shown when model uses it — FICO 10T or VS 4.0).
- On "Calculate Score": large band-colored score, range chip, gauge bar, per-factor health bars with weights, positive/negative insight lists.
- State persisted to `btm_fico_state`; handles both the new shape and the old flat Angular shape on load.

### ReportsPage
- Two preview tabs: Monthly Overview (income/bills/planned/unplanned/savings/cum savings/total debt — first 60 months) and Debt Strategy Comparison (current vs min vs avalanche vs snowball totals — first 60 months).
- XLSX export with strategy picker — generates the same six-sheet workbook the Angular app made (Monthly Overview / chosen strategy / Cash Flow / Income / Bills / Expenses).
- Print button with print stylesheet (hides controls, expands tables).
- Plain JSON backup/restore (unchanged from Stage 2a).

## Notes on the port

- **Verbatim where possible.** `weeklyCompute.ts` is a line-for-line port of the Angular `weekly-compute.ts` — only the import paths differ. `ficoCompute.ts` keeps every calibration number (the scaled-hit function, the bankruptcy aging curve, all the per-factor point caps, the feedback strings) exactly as the Angular monolith.
- **One internal API change in `export.ts`.** The original read `btm_allocs`, `btm_min_overrides`, and the weekly-view settings directly from `localStorage` inside each sheet builder. In this port, the page reads them once and passes them in via an `ExportInputs` object. The XLSX output is identical.
- **Storage compatibility.** All `btm_*` keys are unchanged. The new `weeklyViewStore.ts` reads from `btm_wv_bal`, `btm_wv_start`, `btm_wv_weeks`, `btm_wv_biref`, `btm_wv_plan`, `btm_wv_locks`, `btm_wv_paid`, `btm_wv_done` — the same keys the Angular component used. Existing exports load unchanged.
- **New default start date.** The Angular default was the hardcoded `2026-03-23`. New installs now default to "the next Monday from today" so a fresh install lands on a sensible week. Existing users see their persisted value, unchanged.
- **Two minor formatting helpers reused.** `lib/format.ts` from Stage 2a already exported `fmt`, `fmtFull`, `monthsLabel`, `uid` — Stage 2b uses them as-is.

## Sanity check

After installing and starting the dev server, walk through this list:

1. Open `/budget/cashflow` with some bills and incomes already in place. Week cards should render, income lines should appear in green, the running balance should compound forward.
2. Open `/budget/debt`. Add at least one bill with a balance > 0 and APR > 0 first. The chart should render and show one solid line per selected debt.
3. Open `/budget/fico`. Tweak any input and click "Calculate Score" — the score panel should appear at the bottom and scroll into view. Refresh the page — your inputs should still be there.
4. Open `/budget/reports`. The Monthly Overview tab should show 61 rows. The XLSX download should produce a workbook with six tabs.

If the chart doesn't render, the most likely cause is that `chart.js` and `react-chartjs-2` weren't installed yet — see step 2 of "Install steps" above.
