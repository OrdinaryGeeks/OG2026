# Project notes for Claude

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
