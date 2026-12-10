# Branches

Last checked: 2026-12-10. `main` was created on that date as the trunk, with every feature branch merged into it. Before then the repository had no `main`; GitHub's default branch was `ccr-3275242e-awbhv5`.

To see what has changed since, run `git fetch origin && git branch -r --no-merged origin/main`. Anything listed there is new work to merge.

## In `main` (nothing left to merge)

| Branch | Tip | What it brought |
| --- | --- | --- |
| `ccr-3275242e-awbhv5` | `ddcd3e0` | The game up to the integration pass: core, UI framework and screens, procedural art, Unity host, tests and docs. `main` started here. |
| `ccr-ef621b7f-48sf8i` | `8c797e0` | Fixes after the integration pass (battles, expeditions, tutorial, saves, staff, Android back key, PanelSettings created by setup), playtests brought up to date, README. |
| `ccr-0ee5107b-oai3vb` | `4ba7dbb` | Graphics revamp and pass two: lit art, bevelled UI chrome, new app icon, branded splash and boot card, diorama rooms, strata, lift landings, gradient UI material. |

### How they were merged

The two branches from `ccr-3275242e` overlapped in one place: each added a step to `Editor/ProjectSetup.cs` (the UI panel settings asset; the branded splash and adaptive icons) and each raised `SetupVersion` to 2. Both steps are kept and `SetupVersion` is 3, so a project that ran either version of the setup runs it again and gets the other step.

## Default branch

GitHub's default branch is still `ccr-3275242e-awbhv5`, which is now behind `main`. To make `main` the default: Settings > General > Default branch on GitHub.

## Checked at this merge

- `dotnet test Area69.Tests` (from `dotnet/`): 721 tests passed.
- Every file under `Assets/Area69` (Editor and Tests included) type-checked against Unity module assemblies, with the errors compared against both branches: the merge added none. The errors that remain are Unity 2022 APIs that the available 2021.3 reference assemblies lack (`Painter2D` and the like); `Area69.UnityCheck` needs the 2022.3 assemblies to pass.
- Not opened in Unity.
