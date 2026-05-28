# Stage 2b — GrillCook React (the live Cook page)

**Incremental package.** Apply on top of Stage 2a — unzip into the same `OrdinaryGeeksFrontend/` tree and let the six new/updated files merge with the Stage 2a section. The `CookPage.tsx` file overwrites the Stage 2a stub.

## What ships in 2b

```
src/sections/grillcook/
  pages/
    CookPage.tsx                     # OVERWRITES 2a stub — full orchestrator
  components/
    CookStartPanel.tsx               # NEW — pre-cook setup, quick-pick grid + manual form
    CookActivePanel.tsx              # NEW — live session UI (clock, target/actual, mark done)
    PostCookPrompt.tsx               # NEW — two-stage prompt after marking done
  lib/
    useDebouncedEffect.ts            # NEW — debounced auto-save hook
    useElapsedSeconds.ts             # NEW — 1Hz wall-clock-aligned ticker
  README-Stage2b.md
```

Six new files. No new npm dependencies — everything reuses Stage 2a's MUI + Zustand + Axios stack.

## Install steps

1. **Unzip** this archive into your OrdinaryGeeksFrontend tree. The `pages/CookPage.tsx` file overwrites the Stage 2a stub.
2. **`npm run dev`** → sign in → navigate to `/grillcook/cook` (or click "Cook this" on any card from the Knowledge tab).

That's it. No config changes — the `@grillcook/*` alias and the App.tsx route from Stage 2a already cover the new files.

## What the Cook page does

### Routing

| URL | Behavior |
|---|---|
| `/grillcook/cook` (no active cooks) | Shows the start panel — quick-pick grid + manual form. |
| `/grillcook/cook` (exactly 1 active cook) | Auto-redirects to `/grillcook/cook/{id}` of that cook. |
| `/grillcook/cook` (2+ active cooks) | Shows a picker list of active cooks with live elapsed-time badges. |
| `/grillcook/cook` with router `state.fromEntryId` | Forces the start panel and pre-selects that card. |
| `/grillcook/cook/:id` | Loads the session and renders the active panel. |

### Start panel (no active cook)

- **Quick picks**: top 12 cards filterable by method (All / Grill / Oven / Stovetop). Tap one to pre-fill the form below. Selected card gets a 2px secondary border.
- **Manual form**: Food (autocomplete from your library), Cut, Method dropdown, target time / temp / internal-temp triple, notes. All optional except Food.
- "Start cooking" → POST `/api/grillcook/sessions` → navigate to `/grillcook/cook/{newId}`.

### Active panel (live session)

- **Big clock**: 1Hz ticker aligned to wall-clock seconds. Renders elapsed time as `h:mm:ss` or `mm:ss`, color-coded by tier:
  - Green (cool) — under 85% of target
  - Amber (near) — 85%–100% of target
  - Red (past) — past target time
- **Countdown text** under the clock — "X:XX until target" or "X:XX past target".
- **Progress bar** to 100% of target (capped at 100% visually but elapsed keeps counting up).
- **Targets panel** (left): read-only by default. Tap "Edit" to make food/cut/method/targets editable mid-cook (e.g. "actually the grill is hotter than I expected, target temp is really 425 not 400").
- **Actuals panel** (right): always editable while the session is live. Surface temp, internal temp, free-form notes. Delta hint below each input shows "+/- N °F vs target" — turns red when more than 25°F off.
- **Auto-save**: any edit triggers a debounced PATCH 1.5s after typing stops. The `SaveBadge` in the header shows "Saving…" / "Saved" / "Failed" with a tooltip for the error message.
- **Mark done** button (large, red, bottom-right): asks for confirmation, then:
  1. Computes `ActualTimeMinutes` from the elapsed time (overrideable by any value the user already typed).
  2. POSTs `/api/grillcook/sessions/{id}/end` with the final actuals.
  3. Triggers the post-cook prompt.

### Post-cook prompt

Two-stage modal that fires after "Mark done":

1. **Choose**: shows summary of the cook (time, temps), offers three actions:
   - "No thanks" — close, navigate to history.
   - "Update my card" — only shown if the cook started from a *user-owned* card. Opens the editor pre-filled with the linked card's values overlaid by the session's actuals where they differ.
   - "Save as new card" — opens the editor pre-filled from the session's actuals.

2. **Editor** (reuses `KnowledgeEditor` from Stage 2a): user can tweak before saving. POST creates a new card, PUT updates the linked one.

This is the core "learn your own way" loop the user asked for. Every cook is an opportunity to write down what worked.

## Auto-save semantics

`useDebouncedEffect` watches a dependency array; runs the effect 1.5s after the deps stop changing. Skips the initial mount so loading a session doesn't fire a redundant PATCH.

When the user hits "Mark done" before the debounce fires, the end-session PATCH includes the latest values in a single round-trip — no race condition where the debounced PATCH and the end POST stomp each other.

If the network is offline:
- The clock keeps ticking (it's local arithmetic on the server-recorded `startedAt`).
- The `SaveBadge` flips to "Save failed" with a tooltip.
- Subsequent edits keep trying (the debounce fires fresh on every change).
- "Mark done" surfaces the error inline; user can retry.

We're not building an offline-queue here — the cook page is interactive and the user can see if it's not saving. If they walk away from a grill with a dead phone, the last successful PATCH is what survives, which is fine for cooking guidance data.

## Notes on the port

- **Server-of-truth, optimistic UI.** Patches go straight to the server; the Zustand store rewrites the local cache on success. Same pattern as Stage 2a's update/delete.
- **No localStorage for cook state.** Everything is server-side — the elapsed clock just reads `Date.now() - new Date(session.startedAt).getTime()`. Refresh the page mid-cook and the timer picks up correctly.
- **One opinionated default**: "Mark done" auto-computes `ActualTimeMinutes` from elapsed time. You can override by typing into the actuals panel first, but for the common case ("I started, I cooked, I'm done"), it just works.

## What's NOT in this stage

- Browser push notifications when target time hits — flagged for Stage 3 (mobile, where notifications actually fire when the phone is locked at the grill).
- Bluetooth probe integration — flagged for Stage 3 v2 if you want it.
- Multi-stage cooks (e.g. "reverse sear: smoke to 115°F then sear at 600°F for 90 seconds per side") — would need a different schema (sub-stages on a session). Add later if you find yourself reaching for it.
