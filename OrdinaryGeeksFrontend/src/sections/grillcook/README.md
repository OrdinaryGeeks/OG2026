# Stage 2a — GrillCook React section (scaffold + simple pages)

Drops the React port into `OrdinaryGeeksFrontend/src/sections/grillcook/`. Conforms to architecture doc §2.2 — section shell with absolute paths, MUI theme + CssBaseline mounted inside the shell, lazy-loaded routes, shared Axios client, `@grillcook/*` path alias.

## What ships in 2a

```
src/sections/grillcook/
  GrillCookShell.tsx                  # lazy-loaded shell with MUI theme + tab nav
  theme.ts                            # smoky charcoal + ember orange palette
  api/
    client.ts                         # thin wrappers around shared Axios → /api/grillcook/*
  components/
    KnowledgeEditor.tsx               # reusable add/edit dialog for cards
  lib/
    format.ts                         # fmtTemp, fmtMinutes, fmtClock, entryTitle, entrySummary
  pages/
    HomePage.tsx                      # ✅ overview + active-session banner + quick links
    KnowledgePage.tsx                 # ✅ full browser with filters + grid + add/edit/delete
    HistoryPage.tsx                   # ✅ completed sessions table with target/actual deltas
    CookPage.tsx                      # ⏳ stub — full implementation in Stage 2b
  store/
    grillcookStore.ts                 # Zustand store; server-of-truth cache with explicit refresh
  types/
    models.ts                         # wire types matching the backend DTOs
  INTEGRATION-App.tsx.txt
  INTEGRATION-build-config.txt
  README.md
```

## Conventions followed (architecture doc §2.2)

| Convention | Status |
|---|---|
| `export function GrillCookShell` lazy-loaded in App.tsx | ✓ |
| Absolute `<Link to="/grillcook/...">` only, never relative | ✓ — all tab URLs in `GrillCookShell.tsx` are absolute |
| Auth via `useAuthStore` — no per-section auth store | n/a — this section makes no auth-store calls itself; shared Axios already attaches the bearer |
| API via shared Axios → `/api/<section>/*` proxy | ✓ — `api/client.ts` uses `api` from `src/api/client`; no `baseURL`, no manual bearer |
| Path alias `@grillcook/*` | ✓ — see INTEGRATION-build-config.txt |
| `ThemeProvider + CssBaseline` mounted inside the shell | ✓ — `GrillCookShell.tsx` |
| Section mounted under `<ProtectedRoute>` in App.tsx | ✓ — shown in INTEGRATION-App.tsx.txt |

## Integration steps

1. **Drop the folder** into `OrdinaryGeeksFrontend/src/sections/grillcook/`.
2. **Patch `App.tsx`** per `INTEGRATION-App.tsx.txt` — three edits.
3. **Patch `vite.config.ts` and `tsconfig.app.json`** per `INTEGRATION-build-config.txt` — `@grillcook/*` alias.
4. **Install deps** — if Budget is already integrated, nothing new is needed. Otherwise:
   ```
   npm install zustand @mui/icons-material
   ```
5. **Add a navbar link** to the shared shell — `<NavLink to="/grillcook">Grill-Cook</NavLink>`.
6. **`npm run dev`** → sign in → navigate to `/grillcook`.

## Integration assumption (same as Budget Stage 2a)

The shared Axios client is at `src/api/client.ts` and exports `api`. If your host's path differs, fix the import in `api/client.ts` — one line.

## Gotchas worth knowing before extending

- **`api` not `apiClient`.** Shared Axios is exported as `api` (see `src/api/client.ts`). Don't reintroduce an `apiClient` alias — every section in this repo imports `{ api }`.
- **MUI Grid → use `Grid2 as Grid`.** MUI v6's default `Grid` export is the legacy v1 API (`<Grid item xs={6}>`). This codebase uses the v2 API (`<Grid size={{ xs: 6 }}>`), which lives at `@mui/material/Grid2`. Import alias:
  ```ts
  import { Grid2 as Grid } from '@mui/material';
  ```
  If you forget, you get ~10 `TS2769: No overload matches this call` errors per file.
- **Auth store method names.** The shared `useAuthStore` exposes `clear()`, **not** `logout()`. Other sections may have wrapped it locally — don't assume.
- **`CookSession` has no `updatedAt`.** The DTO carries `startedAt` and `endedAt`; if you need a "session changed" trigger, key on those plus the id.

## What the simple pages do

### HomePage (`/grillcook`)
- **Active sessions banner** at top — pinned card per in-progress cook with quick-open button. Disappears when no cooks are live.
- Four entry-point cards: Cook Now, Knowledge, History, Library stats (counts of curated vs your own cards).
- Loading + error surface from both stores.

### KnowledgePage (`/grillcook/knowledge`)
- Filter bar: free-text search across food + cut, method dropdown, source toggle (All / Curated / Mine).
- Grid of cards — each shows title, method chip, source badge (curated = checkmark, yours = person icon), summary line (temp · time · internal target), notes preview.
- "Cook this" button per card → navigates to `/grillcook/cook` with `state.fromEntryId`.
- Edit/delete buttons only on your own cards. Tapping a curated card opens the dialog in read-only mode.
- "Add card" → KnowledgeEditor in add mode.

### HistoryPage (`/grillcook/history`)
- Table of completed sessions, newest first.
- Target vs actual columns show small trending icons when the actual diverges from the target — visual flag without being alarmist.
- Per-row delete.
- Refresh button — sessions are server-of-truth so other devices may have logged cooks.

### CookPage (stub for now)
Lands a placeholder Alert in 2a. Stage 2b replaces it with the live session picker, target/actual tracking, live timer with countdown to target, post-cook summary, and "save as my version" affordance for one-off learnings.

## Notes on the port

- **Server is source of truth.** Unlike Budget (where localStorage owned the data), GrillCook re-fetches from the server on page mount. Cached lists are intentionally cleared on sign-out — the store never persists to localStorage.
- **Optimistic updates** on delete and update (UI changes first, reverts on failure). Pessimistic on create — we wait for the server-assigned id before adding to the cache.
- **Filters are local.** The server endpoint also accepts `food` / `method` / `source` params, but since the visible card count is bounded (curated ~30 + a user's own), filtering client-side is snappier and avoids a round-trip per keystroke.
- **No encryption layer.** Per your decision, cooking data is server-readable. Skips the entire crypto stack from Budget.

## What's NOT in this stage

Stage 2b will add:

- **`CookPage`** full implementation:
  - Pick a knowledge card (or improvise) → pre-fills targets.
  - Start session → server creates a `CookSession` with `EndedAt = null`.
  - Live timer panel: elapsed clock, countdown-to-target with color-coded urgency, target/actual side-by-side with edit-on-the-fly.
  - "Mark done" → posts to `/sessions/{id}/end` with the final actual values.
  - Optional post-cook prompt: "Save what you learned as a new card?" → opens KnowledgeEditor pre-filled with the session values.
- **Quick-look session detail** route (`/grillcook/history/:id`) with all the captured values, notes, and a "cook this again" shortcut.
