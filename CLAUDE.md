# Project notes for Claude

## Monorepo layout — OrdinaryGeeks platform

This repo is a three-tier monorepo. When the user asks for a "new project",
"new app", or "new section" of OrdinaryGeeks, slot it into these existing
projects — do **not** create a new top-level folder.

| Tier | Goes in | Stack |
|---|---|---|
| Backend | [OrdinaryGeeksBackend/](OrdinaryGeeksBackend/) | ASP.NET Core 9 Web API, EF Core, **SQL Server** |
| Frontend | [OrdinaryGeeksFrontend/](OrdinaryGeeksFrontend/) | Vite + React 18 + TypeScript |
| Mobile | [OrdinaryGeeksMobile/](OrdinaryGeeksMobile/) | **Flutter** (Dart 3.11+), Melos workspace |

The unifying idea is the **section module**: one product = one
`OrdinaryGeeks.<Section>` class library on the backend, one
`src/sections/<section>/` folder on the frontend, one `apps/<section>/`
Flutter app on mobile. All three share a single Identity user + JWT issuer.

**Always read [ARCHITECTURE.md](ARCHITECTURE.md) before scaffolding a new
section.** It documents the hard conventions (schema names, migrations
history table per section, `IUserDataPurger`, `Add<Section>Module`
wiring, lazy-loaded React shells, `ordinarygeeks_auth` Dart package,
URL prefix `/api/<section>/*`, bundle id `com.ordinarygeeks.<section>`,
etc.) — every existing section follows them and the new one should too.

**Mobile sync is bidirectional by default.** When you scaffold a mobile
app that holds user data, the driver must `extends SyncDriver` (not
`implements` — `implements` breaks the opt-in download defaults), and
unless the data is server-canonical (real-time multiplayer, vendor
admin tools), you should also override `supportsDownload => true` /
`download()` AND add the matching `GET /api/<section>/backup`
controller. The shared `UploadButton` sheet renders a Download button
beside Upload automatically when any driver opts in. See ARCHITECTURE.md
§3 "Phone ↔ Web sync" for the snapshot-restore vs. data-takeout-to-disk
flavours and the backend backup-endpoint convention.

Section READMEs and the architecture notes in this repo MUST identify
the stack as: **Flutter (mobile), React/Vite (frontend), ASP.NET Core
Web API + SQL Server (backend)** — do not propose alternatives.

## Unity 3D — input system

**All Unity 3D work in this repo must use the new Input System package
(`com.unity.inputsystem`), not the legacy `UnityEngine.Input` API.**

Applies to:
- New Unity prototypes and games started in this repo.
- Conversions of 2D HTML/JS prototypes to Unity (e.g. anything under
  `riff-raisers-prototype/unity/`).

What this means concretely:
- Use `InputAction` / `InputActionAsset` / `PlayerInput`. Bind via
  `.inputactions` assets, not `Input.GetKey` / `Input.GetMouseButton`.
- The `InputProfile` envelope's binding paths (`<Keyboard>/w`,
  `<Mouse>/leftButton`, composites like `2DVector`) map directly to the
  new system — no path translation needed.
- Add `"com.unity.inputsystem": "<version>"` to the project's
  `Packages/manifest.json` and enable the new system in
  `Project Settings → Player → Active Input Handling` (set to "Input
  System Package" or "Both" — never "Input Manager (Old)" alone).

The Riff Raisers Unity prototype at `riff-raisers-prototype/unity/` has
been migrated and is safe to use as a starting point — `InputBindings`
builds `InputAction`s from the `InputProfile` envelope at boot, and the
`InputSystemSetup` Editor script installs the package + sets Active Input
Handling automatically on first load.
