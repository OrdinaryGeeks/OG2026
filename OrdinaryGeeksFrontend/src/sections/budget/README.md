# Stage 2a — Budget React section (scaffold + simple tabs)

This stage drops the React port into `OrdinaryGeeksFrontend/src/sections/budget/`. It conforms to every convention in architecture doc §2.2 and ports the simpler half of the Angular monolith. The heavy components (debt chart, weekly cash flow planner, FICO calculator, XLSX export) are stubbed and ship in Stage 2b.

## What ships in 2a

```
src/sections/budget/
  BudgetShell.tsx                     # lazy-loaded shell with MUI theme + tab nav
  theme.ts                            # section-scoped MUI theme
  api/
    client.ts                         # thin wrappers over shared Axios → /api/budget/*
  lib/
    amortize.ts                       # pure debt-math helpers (verbatim port)
    format.ts                         # money/period formatters
    state-transfer.ts                 # captureState / applyState / downloadState (port)
  store/
    budgetStore.ts                    # Zustand store + selectors (replaces signals + service)
  sync/
    crypto.ts                         # WebCrypto AES-GCM (verbatim port)
    cloudSync.ts                      # save/load/delete + encrypted backup file
  pages/
    DashboardPage.tsx                 # ✅ full port
    IncomePage.tsx                    # ✅ full port (add + inline-edit table)
    BillsPage.tsx                     # ✅ full port (frequency, APR, balance, due day, start date)
    ExpensesPage.tsx                  # ✅ full port (planned + unplanned)
    GoalsPage.tsx                     # ✅ full port (goal + milestones + interest insight)
    AccountabilityPage.tsx            # ✅ full port (calendar + add + entries + history)
    SyncPage.tsx                      # ✅ full port + new mobile-captures panel
    ReportsPage.tsx                   # ⏳ JSON backup/restore only; full reports in 2b
    DebtPage.tsx                      # ⏳ stub
    FicoPage.tsx                      # ⏳ stub
    CashFlowPage.tsx                  # ⏳ stub
  types/
    models.ts                         # Income / Bill / Expense / etc.
  INTEGRATION-App.tsx.txt             # paste-in instructions
  INTEGRATION-build-config.txt        # vite + tsconfig patches
  README.md                           # this file
```

## Conventions followed (architecture doc §2.2 checklist)

| Convention | Status |
|---|---|
| `export function <Section>Shell` lazy-loaded in `App.tsx` | ✓ — `BudgetShell` |
| Absolute `<Link to="/budget/x">`, never relative | ✓ — all tab URLs in `BudgetShell.tsx` are absolute |
| Auth via `useAuthStore` — no per-section auth store | ✓ — `SyncPage` imports `useAuthStore`; this section has only a sync-state store |
| API calls via shared Axios → `/api/<section>/*` proxy | ✓ — `api/client.ts` uses `api` from `src/api/client`; no `baseURL`, no manual bearer |
| Path alias `@budget/*` → `src/sections/budget/*` | ✓ — see INTEGRATION-build-config.txt for the vite/tsconfig snippet |
| `ThemeProvider + CssBaseline` mounted inside the shell, not at app root | ✓ — `BudgetShell.tsx` |
| Role-gating reads from `useAuthStore` | n/a — Budget has no admin-only surfaces yet |
| Section mounted under `<ProtectedRoute>` in App.tsx | ✓ — shown in INTEGRATION-App.tsx.txt |
| SignalR mounted only inside the feature that uses it | n/a — no real-time features |

## Integration steps

1. **Drop the section folder.** Copy `src/sections/budget/` into `OrdinaryGeeksFrontend/src/sections/budget/` in the host repo.
2. **Patch `App.tsx`** per `INTEGRATION-App.tsx.txt` — three edits.
3. **Patch `vite.config.ts` and `tsconfig.app.json`** per `INTEGRATION-build-config.txt` — the `@budget/*` alias.
4. **Install deps** — most are already there; `zustand` and `@mui/icons-material` may not be:
   ```
   npm install zustand @mui/icons-material
   ```
5. **Add a navbar link** to the shared shell per `INTEGRATION-App.tsx.txt` step 3.
6. **`npm run dev`** → navigate to `/budget`. Sign in and you should see the dashboard.

## Two integration assumptions to double-check

These two import paths are the only places the code makes assumptions about the host repo's file layout. Architecture doc names both but doesn't show their file paths.

1. **Shared Axios client** — `src/sections/budget/api/client.ts` imports `{ api }` from `'../../../api/client'`, resolving to `src/api/client.ts`. Architecture doc §2.2: "the shared Axios client ([src/api/client.ts](OrdinaryGeeksFrontend/src/api/client.ts))." If your host's file is elsewhere, fix this one line.
2. **Shared auth store** — `src/sections/budget/pages/SyncPage.tsx` imports `useAuthStore` from `'../../../auth/authStore'`, resolving to `src/auth/authStore.ts`. Architecture doc §2.2: "`useAuthStore` ([src/auth/authStore.ts](OrdinaryGeeksFrontend/src/auth/authStore.ts))." Fix one line if it differs.

The shape assumptions about `useAuthStore`:
```ts
type AuthStore = {
  user: { email: string; ...} | null;
  clear: () => void;   // signs out — *not* named `logout` in this repo
  // (plus whatever the host already has — login/register/etc., used elsewhere in the app)
}
```
If the user shape uses `email` differently, only `SyncPage.tsx` needs the tweak.

## Gotchas worth knowing before extending

- **`api` not `apiClient`.** Shared Axios is exported as `api`. Don't reintroduce an `apiClient` alias — every section in this repo imports `{ api }` from `src/api/client`.
- **MUI Grid → use `Grid2 as Grid`.** MUI v6's default `Grid` export is the legacy v1 API (`<Grid item xs={6}>`). This codebase uses the v2 API (`<Grid size={{ xs: 6 }}>`), which lives at `@mui/material/Grid2`. Import alias:
  ```ts
  import { Grid2 as Grid } from '@mui/material';
  ```
  If you forget, you get ~10 `TS2769: No overload matches this call` errors per file.
- **Auth store method names.** `useAuthStore` exposes `clear()`, **not** `logout()`. Don't bind `s.logout` — it does not exist on `AuthState`.
- **`validateStatus` callback needs an explicit param type.** Axios v1.16's stricter typing makes `(s) => s === 204` an implicit-any error; write `(s: number) => s === 204`.
- **TypeScript `noUnusedLocals` is on.** Don't leave dead imports or `(set, get) => ...` signatures where `get` isn't read.

## What's NOT in this stage

Stage 2b will add:

- **`DebtPage`** — Chart.js with the four strategy plots (current / min / avalanche / snowball) over time, per-debt stats, one-time extra-payment allocations with date-picker, allocation list & impact summary. ~580 lines Angular + 360 lines template.
- **`CashFlowPage`** — week-by-week planner. Computes weeks forward from a start date, places bills using `dueDay` (monthly) / `startDate` (biweekly/quarterly/yearly), places one-time expenses by `dueDate`, threads allocations through. Per-week balance overrides, per-week cash-balance corrections, lock/paid/deferred state for each row, debt-balance projection after each payment. ~900 lines Angular.
- **`FicoPage`** — FICO 8/9/10 and VantageScore 3.0/4.0 models, factor sliders for payment history / amounts owed / age of credit / new credit / credit mix, positive/negative insight strings, score gauge. ~930 lines Angular.
- **`ReportsPage`** — full monthly cash flow table, debt-by-strategy comparison table (60-month grid), XLSX export with strategy picker, print-friendly layout. ~650 lines Angular.

The pure logic these depend on (`weekly-compute.ts`, the export math) will also ship in 2b.

## Notes on the port

- **Storage compatibility.** All `localStorage` keys are `btm_*`, identical to the Angular monolith. JSON backup files exported from the old Angular app load cleanly here without any migration step.
- **Allocation migration.** The Angular `BudgetDataService` quietly migrated old `{month: number}` allocations to `{date: string}` on first load. That same migration is in `store/budgetStore.ts` (`migrateAllocations`).
- **Encrypted backup file format.** Unchanged — 4-byte magic `BTM1` + raw AES-GCM blob. PBKDF2 iterations, salt length, nonce length identical. Files round-trip between old Angular ↔ new React ↔ future Flutter without re-export.
- **Optimistic concurrency.** The sync flow still passes `expectedRevision` so a concurrent save from another device returns 409 and the user sees "Cloud data is newer than your local copy. Load first, then save."
- **MUI theme is intentionally conservative.** If the monorepo later standardizes on a shared OG theme, replace `theme.ts` with a re-export — every page reads from `useTheme` not from this file directly.
