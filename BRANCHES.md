# Branches

Last checked: 2026-12-10. `main` was created on that date as the trunk, with every feature branch merged into it. Before then the repository had no `main`; GitHub's default branch was `ccr-3275242e-awbhv5`.

To see what has changed since, run `git fetch origin && git branch -r --no-merged origin/main`. Anything listed there is new work to merge.

## In `main` (nothing left to merge)

| Branch | Tip | What it brought |
| --- | --- | --- |
| `ccr-3275242e-awbhv5` | `ddcd3e0` | The game up to the integration pass: core, UI framework and screens, procedural art, Unity host, tests and docs. `main` started here. |
| `ccr-ef621b7f-48sf8i` | `8c797e0` | Fixes after the integration pass (battles, expeditions, tutorial, saves, staff, Android back key, PanelSettings created by setup), playtests brought up to date, README. |
| `ccr-0ee5107b-oai3vb` | `4ba7dbb` | Graphics revamp and pass two: lit art, bevelled UI chrome, new app icon, branded splash and boot card, diorama rooms, strata, lift landings, gradient UI material. |
| `ccr-b47ec703-1x4evx` | `14acc44` | Visual overhaul: the design system (`docs/DESIGN_SYSTEM.md`), key-art title, the character app icon in every Android form, screen layout fixes, battle report cascade, red-text contrast fixes, store screenshots, `docs/VISUAL_OVERHAUL.md`. |

### How they were merged

The two branches from `ccr-3275242e` overlapped in one place: each added a step to `Editor/ProjectSetup.cs` (the UI panel settings asset; the branded splash and adaptive icons) and each raised `SetupVersion` to 2. Both steps are kept and `SetupVersion` is 3, so a project that ran either version of the setup runs it again and gets the other step.

`ccr-b47ec703-1x4evx` was a second visual overhaul made alongside `ccr-0ee5107b`, and the two overlapped in 16 files.
Both had added the same pieces under the same names: per-side border colours, a bevel helper, a hazard edge, a
wall backdrop, an app icon, a title and a splash. One version of each was kept; the table is in
`docs/VISUAL_OVERHAUL.md` section 6. In short:
- From `ccr-0ee5107b`: the gradient material, the chrome art, the lighting and room art, the boot card and Unity
  splash, the logo and the feature graphic.
- From `ccr-b47ec703`: the theme tokens and recipes (now drawn with the gradient material), the key-art title, the
  app icon, the screen layouts and the docs.

`SetupVersion` is 4, so the new icon set is wired into projects already set up at version 3.

## Default branch

GitHub's default branch is still `ccr-3275242e-awbhv5`, which is now behind `main`. To make `main` the default: Settings > General > Default branch on GitHub.

## Checked at the `ccr-b47ec703` merge

- `dotnet test Area69.Tests` (from `dotnet/`): 721 tests passed.
- The screenshot tour (`tools/playtest/tour.js`) at 1280 and 1680 wide, reviewed screen by screen; no errors were
  logged.
- Branding images and store screenshots regenerated from the merged code.
- The Unity layer against the 2021.1 reference assemblies: the same 29 errors as `main` before the merge, all Unity
  2022 APIs. `Editor/ProjectSetup.cs`: 4 errors, against 7 before. The 3 that went were the Android icon kinds;
  the 4 left are UI Toolkit panel types.
- Not opened in Unity.

## Checked at the first merges

- `dotnet test Area69.Tests` (from `dotnet/`): 721 tests passed.
- Every file under `Assets/Area69` (Editor and Tests included) type-checked against Unity module assemblies, with the errors compared against both branches: the merge added none. The errors that remain are Unity 2022 APIs that the available 2021.3 reference assemblies lack (`Painter2D` and the like); `Area69.UnityCheck` needs the 2022.3 assemblies to pass.
- Not opened in Unity.
