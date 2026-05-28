# OrdinaryGeeksFrontend

One Vite + React 18 SPA that fronts the consolidated `OrdinaryGeeksBackend`. **14 sections** under `src/sections/{arcade,atelier,tlife,priceproof,wardrobe,canvasvoices,importantdocs,versusconnect,grillcook,budget,groupnotetake,casino,shuffleup,admin}` reachable from a shared navbar. Auth is unified; per-section styling is kept (hybrid). Every section is a lazy-loaded route in [src/App.tsx](src/App.tsx).

## Stack

- Vite + React 18 + TypeScript
- React Router **v7** (relative-`<Link>` semantics → see [Routing discipline](#routing-discipline) below)
- Zustand for shared auth state (`src/auth/authStore.ts`)
- Axios for the unified API client (`src/api/client.ts`)
- `@microsoft/signalr` for live channels — the TLife group-chat (mounted only inside the Community feature) and ShuffleUp's card-game tables (one hub per game)
- Per-section styling:
  - **arcade**: plain CSS + TanStack React Query + RJSF + three.js + @xyflow (imported verbatim from ArcadeForge admin)
  - **tlife**: MUI v6 + Context API (ported via shim) — now spans four pillars (Body / Community / Spirit / Mind) with their own routes (see TLife routes below)
  - **atelier**: MUI v6
  - **priceproof**: plain CSS
  - **wardrobe**: MUI v6 — also exposes a "From cloud" button in the section AppBar that hydrates the Zustand store from `/api/wardrobe/backup` (the blob the mobile app uploads)
  - **canvasvoices**: MUI v6 (groups, locations, events, check-ins with browser-geolocation)
  - **importantdocs**: MUI v6 + an `AppLockGate` (PIN unlock before the section content renders) — list, view-with-password-prompt, download decrypted bytes
  - **versusconnect**: MUI v6 — nearby events, host/sign-up/attendance, friends, player ratings (the web companion to the `versusconnect` mobile app)
  - **grillcook**: MUI v6 — knowledge cards CRUD + a Cook page with debounced auto-save and history
  - **budget**: income / bills / expenses dashboard plus a `/budget/sync` page — "Load from cloud" decrypts the snapshot the mobile app uploaded (`sync/crypto.ts` must stay byte-compatible with the Flutter `crypto.dart`)
  - **groupnotetake**: MUI v6 — class study groups: notes, Q&A, quiz alerts, assignment updates
  - **casino**: MUI v6 — spending sessions + win/loss stats (viewer for data the casino mobile app pushes)
  - **shuffleup**: real-time card games (Blackjack / Spades / Hearts / Gin Rummy / Poker) over `@microsoft/signalr` — lobby + live table, shared chip wallet
  - **admin**: MUI v6 + `@mui/x-data-grid` — platform-wide user management; only rendered when `user.roles.includes('Admin')`. Promote / demote / delete with confirm dialogs. After delete, a result dialog shows the per-section row + R2-object counts returned by the backend `IUserDataPurger` chain.

MUI is mounted *inside* the per-section shells (`ThemeProvider` + `CssBaseline` scoped to those routes only) so it doesn't bleed into Arcade or PriceProof which use plain CSS.

## TLife routes

The TLife section ships the four-pillar transformative-life UI. All routes live under `/tlife`:

| Route | Pillar | Page |
|---|---|---|
| `/tlife` | — | Dashboard |
| `/tlife/foods`, `/tlife/global-foods`, `/tlife/meals`, `/tlife/workouts`, `/tlife/meal-plans`, `/tlife/meal-plans/:id`, `/tlife/grocery-lists`, `/tlife/grocery-lists/:id`, `/tlife/backup` | Body | Existing fitness + meal-planning pages |
| `/tlife/groups`, `/tlife/groups/:id` | Community | Accountability groups (list + create dialog, detail page with Feed/Chat/Members tabs; SignalR-backed live chat) |
| `/tlife/steeple`, `/tlife/steeple/traditions/:slug`, `/tlife/steeple/tracks/:id`, `/tlife/steeple/lessons/:id` | Spirit | The Steeple — landing, tradition detail, track detail (day list), and the lesson reader with the private reflection journal |
| `/tlife/mind`, `/tlife/mind/word-search/:wordListId`, `/tlife/mind/word-scramble/:wordListId`, `/tlife/mind/brain-teasers`, `/tlife/mind/crosswords`, `/tlife/mind/crosswords/:id` | Mind | Mental Challenges — landing, the four game modes (word-search, word-scramble, brain-teasers, crosswords) |
| `/tlife/admin/users`, `/tlife/admin/users/:userId`, `/tlife/admin/crosswords`, `/tlife/admin/crosswords/new` | Admin | Admin user list + Crossword Builder (paste word/clue pairs, click Generate to lay them out, preview, save+publish) |

The Community nav item, Steeple nav item, Mental Challenges nav item, and (admin-only) "Admin: Crosswords" nav item are added to `sections/tlife/components/Layout.tsx`.

## Path aliases

| Alias | Resolves to |
|---|---|
| `@/` | `src/` |
| `@arcade/` | `src/sections/arcade/` |
| `@tlife/` | `src/sections/tlife/` |
| `@atelier/` | `src/sections/atelier/` |
| `@priceproof/` | `src/sections/priceproof/` |
| `@canvasvoices/` | `src/sections/canvasvoices/` |
| `@groupnotetake/` | `src/sections/groupnotetake/` |
| `@casino/` | `src/sections/casino/` |
| `@shuffleup/` | `src/sections/shuffleup/` |
| `@shared/` | `src/shared/` |

(Sections added without a dedicated alias — `budget`, `grillcook`, `versusconnect`, `importantdocs`, `admin` — use relative imports.)

## Section pattern (read before adding a new section)

Every section under `src/sections/<name>/` follows the same conventions. When you
copy-paste from another section as a starting point, these are the cliffs the
type-checker will push you off if you skip them:

- **Shared Axios is named `api`.** Import it as `import { api } from '@/api/client'`
  (or relative path). Do **not** alias to `apiClient` — the shared module exports
  `api`, and every existing section consistently uses that name. Sections that
  reach the API through the section's own `api/client.ts` wrapper should re-export
  helpers but still pull from the shared `api`.
- **No per-section Axios instance.** The shared `api` already attaches the bearer
  and handles 401s. Don't recreate `axios.create({...})` per section unless you
  genuinely need a different baseURL / interceptor chain (tlife is the one
  legacy exception, and it still routes through the shared auth store).
- **Auth store method names.** `useAuthStore` (`src/auth/authStore.ts`) exposes
  `clear()` to sign the user out — there is no `logout`. Bind `s.clear` in any
  per-section sign-out button.
- **MUI Grid v6: use `Grid2 as Grid`.** The default `Grid` export from
  `@mui/material` is still the legacy v1 API (`<Grid item xs={6}>`). This repo
  uses the v2 API (`<Grid size={{ xs: 6 }}>`), which is at `@mui/material/Grid2`.
  Import it everywhere with the alias:
  ```ts
  import { Grid2 as Grid, /* ...other MUI ... */ } from '@mui/material';
  ```
  Mixing v1 `Grid` with `size={{...}}` produces a wall of
  `TS2769: No overload matches this call` errors with `Property 'size' does not
  exist`. Sections that scaffold without this alias (budget, grillcook) hit
  ~80+ errors per section — this is the single most common new-section bug.
- **`validateStatus` needs a typed param.** Axios v1.16's stricter typing flags
  `validateStatus: s => s === 204` as `implicit any`. Always write
  `validateStatus: (s: number) => s === 204`.
- **`noUnusedLocals` is on.** Don't leave dead imports, unused destructured
  args (e.g. `(set, get) =>` when `get` isn't read), or `void X` workarounds
  for "kept for the future" symbols. Delete them — they'll fail the build.

## Routing discipline

**Section shells must use absolute paths in `<Link to=...>`.**

React Router 7 resolves relative `to=` values against the **current URL pathname**, not against the parent route. So `<Link to="clothing">` rendered at `/wardrobe/clothing` resolves to `/wardrobe/clothing/clothing`. Click again and you get `/wardrobe/clothing/clothing/clothing`. This is a footgun unique to v7 and applies to every section shell that builds a nav bar.

All four section shells that had the relative-link pattern have been switched to absolute paths: `WardrobeShell`, `AtelierShell`, `PriceProofShell`, `CanvasVoicesShell`. The Arcade `Shell.tsx` was already using absolute paths (`<NavLink to="/arcade/games">`). TLife uses its own per-pillar nav components that don't render top-level section links. **When adding a new section shell, follow the same convention** — `<Link to="/foo/whatever">`, not `<Link to="whatever">`.

## Env vars

| Var | Default | Notes |
|---|---|---|
| `VITE_API_BASE` | _(empty — same origin)_ | Override only when hosting the SPA on a different origin from the API. Default is empty so requests are relative: in prod the SPA is served from the API's `wwwroot` (same origin); in dev Vite proxies `/api/*` and `/hubs/*` to `http://localhost:5080`. |

## Build & dev

```
npm install
npm run dev      # http://localhost:5173
npm run build
```

## Known follow-ups

1. ~~**TLife auth shim**: TLife pages still use `useAuth()` from `sections/tlife/contexts/AuthContext.tsx`…~~ **Already a bridge.** `AuthContext.tsx` reads `token`/`expiresAt`/`user`/`status` from `useAuthStore` (the unified store) and exposes them under the legacy Context API shape that TLife pages consume. `signIn`/`register` deliberately throw and instruct the caller to use the main `/login` and `/register` so there's only one auth entry point. `signOut` calls the unified `clear()`. The README description was stale — this followup was already closed before this round.
2. ~~**ArcadeForge auth store**: same as TLife — `sections/arcade/auth/store.ts` is the original Zustand store with its own localStorage key (`arcadeforge.admin.token`).~~ **Rewritten as a bridge.** `useAuthStore` is now a thin zustand mirror over the unified store: reads project the unified user into the legacy `MeResponse` shape (`playerId`/`displayName`/`isAdmin`/`avatarRef:null`), writes go through `useUnifiedStore.setSession`/`clear`. A subscription on the unified store keeps the mirror in sync so a login that happens on the main `/login` page is visible to arcade pages immediately. The legacy `arcadeforge.admin.token` localStorage key is gone — the unified store owns persistence under `ordinarygeeks.auth`. The admin-required gate (login a non-admin → reverted with the same error banner) is preserved.
3. ~~**Bundle size**: bundle weighs ~1.8MB minified due to three.js + RJSF + MUI all loaded eagerly.~~ **Section shells lazy-loaded.** `App.tsx` wraps every section route (`arcade/*`, `atelier/*`, `tlife/*`, `priceproof/*`, `wardrobe/*`) in `React.lazy` + `Suspense`. Each section now ships as a separate Vite chunk fetched only when the user navigates into it; Arcade's three.js + RJSF + xyflow no longer load on the landing page. Suspense fallback is a small "Loading…" placeholder. Caveat: not measured in this session — actual bundle impact depends on the section a user opens first, but the initial route should drop substantially.
4. ~~**Atelier UI**: 4 of 6 pages are functional, 2 are stubs (`VendorCalendarPage`, `VendorSchedulePage`)…~~ **Both pages now functional.** `VendorCalendarPage` renders pending + upcoming-confirmed bookings for the caller's vendor (read from `profiles.atelier.vendorId` on the auth store), with confirm/decline + counter-offer-time via the new `POST /bookings/{id}/decide` endpoint. `VendorSchedulePage` provides full CRUD against weekly rules and time-off via the new vendor-schedule controller. Both shipping under existing routes; navbar updated with separate "Vendor calendar" / "Vendor schedule" links. Reads `vendorId` directly from the auth store — multi-vendor owners would need a picker (follow-up).
5. **Wardrobe page hydration is one-way today.** `WardrobeShell`'s "From cloud" button calls `loadFromCloud()` which GETs `/api/wardrobe/backup` and seeds the Zustand store. The web-side mutations (`addItem`/`addOutfit`/`addTag`) still only persist to `localStorage` — nothing pushes back to the server. The intended split is "phone is the writer, web is a viewer," but if you want to make the web a writer too, the upload path needs to mirror the backup POST. The store-shape mapping in `loadFromCloud()` (Flutter `categoryName` → web `type`, etc.) is the only place the two shapes meet today; mirror it in any future writer.
6. **Admin audit log.** The `/admin/users` page surfaces per-section row counts on delete, but there's no historical log of admin actions on the page. Backend follow-up #9 covers the persistence; the UI would need a small `/admin/audit` route reading from that table.
7. **Bundle impact of the admin section.** `@mui/x-data-grid` is heavy (~250 KB minified). The admin shell is lazy-loaded so non-admin users never pay for it, but if more admin pages add the DataGrid, consider extracting a single chunk for the grid via Vite manualChunks instead of pulling it into every admin page's lazy chunk.
