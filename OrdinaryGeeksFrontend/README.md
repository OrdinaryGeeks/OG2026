# OrdinaryGeeksFrontend

One Vite + React 18 SPA that fronts the consolidated `OrdinaryGeeksBackend`. Six sections under `src/sections/{arcade,atelier,tlife,priceproof,wardrobe,canvasvoices}` reachable from a shared navbar. Auth is unified; per-section styling is kept (hybrid).

## Stack

- Vite + React 18 + TypeScript
- Zustand for shared auth state (`src/auth/authStore.ts`)
- Axios for the unified API client (`src/api/client.ts`)
- React Router v6
- `@microsoft/signalr` for the TLife group-chat live channel (mounted only inside the Community feature)
- Per-section styling:
  - **arcade**: plain CSS + TanStack React Query + RJSF + three.js + @xyflow (imported verbatim from ArcadeForge admin)
  - **tlife**: MUI v6 + Context API (ported via shim) — now spans four pillars (Body / Community / Spirit / Mind) with their own routes (see TLife routes below)
  - **atelier**: MUI v6 (new)
  - **priceproof**: plain CSS (new)
  - **canvasvoices**: MUI v6 (new — groups, locations, events, check-ins with browser-geolocation)

MUI is mounted *inside* TLife and Atelier shells (`ThemeProvider` + `CssBaseline` scoped to those routes only) so it doesn't bleed into Arcade or PriceProof which use plain CSS.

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
| `@shared/` | `src/shared/` |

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
