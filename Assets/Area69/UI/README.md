# Area69.UI

Engine-independent UI for AREA 69. It builds a declarative `VNode` tree (`VNode.cs`); a host renders it. Hosts: the
Unity UI Toolkit host (`Assets/Area69/Unity`) and the headless HTML preview (`dotnet/Area69.Preview`). No UnityEngine
here, C# 9 only. The UI never decides game rules: it asks `Game` (`XxxBlocker()` returns null or a reason to show).

## Map

| File | What lives there |
| --- | --- |
| `UiApp.cs` | `Start`, `Frame(dt)`, `Render()`, `OnBack`, `OnPause`, `OnQuit`; the final tree walk (click wrapping, tutorial highlight) |
| `App/Nav.cs` | screen registry and stack, modal stack, toasts, DAVE's bubble, music context |
| `App/Session.cs` | prefs, the three save files, new/load/leave, autosave, signals, notifications, away report |
| `App/Hud.cs` | resource bar, day and Extinction chips, nav rail, More menu, stores popover |
| `App/Dialogs.cs` | `Confirm`, `Info`, `PickUnit`, `PickOption`, `OfferRewarded` |
| `App/Tutorial.cs` | the coach, and mapping `Game.TutorialStep.target` to the node id to point at |
| `Theme.cs` | palette, tokens (spacing, radii, motion), every style class. `Kit.cs`, `Kit.Game.cs`: widgets. `Kit.Chrome.cs`: rivets and section labels (the painted chrome is in `Kit.cs`). `UiDraw.cs`: UI-owned vector bits. The look and its rules: `docs/DESIGN_SYSTEM.md` |
| `UiArt.cs` | the doorway to the art layer, with stand-ins while an Art function is still unpainted |
| `Screens/Registry.cs` | **the one list of screens** (id, title, icon, music, lock reason) |
| `Screens/*Screen.cs` | one screen per file, each a `partial class UiApp` method returning a `VNode` |
| `Screens/StubScreens.cs` | screens not written yet (`TODO(screen)`) |

## Adding or finishing a screen

1. Create `Screens/<Name>Screen.cs` with `public sealed partial class UiApp { VNode <Name>Screen() { ... } }`.
   Finishing a stub: move its method out of `StubScreens.cs`.
2. Wrap the body in `Kit.Screen(title, subtitle, body, headerRight...)`: it supplies the header and Back.
3. It is already listed in `Registry.cs`. A new one: `Register("id", "Title", "icon", "base", <Name>Screen, () => lockReasonOrNull)`.
4. Navigate with `Go("id", arg)` (refused with a toast while locked), `Reset`, `Home()`, `Back()`. Read `Arg` / `ArgInt`.
5. If a tutorial step happens there: `TutorialTarget("mutate", "genetics", () => "btn.mutate.start")` in `Registry.cs`.
6. Screen state is plain fields on the partial class. Anything that counts down calls `Kit.Timer` / `Kit.JobBar`
   (they call `Live()`, which keeps the screen refreshing twice a second). Otherwise idle frames must not bump `Version`.

## Modals, toasts, DAVE

- `OpenDialog(id, render)`: centred, dark scrim. `OpenSheet(id, render, passthrough)`: right-hand side sheet.
  `OpenPopover(id, render, "tl"|"tc"|"tr")`: under the HUD. `CloseModal(id)`. Back closes the top one.
- Bodies: `Kit.Dialog(title, body, buttons...)`, `Kit.Sheet(title, subtitle, body, footer)`, `Kit.Paper(tab, kids)`.
- `Toast(text, "info"|"good"|"bad"|"warn")`. `Say(line, context)` queues a DAVE line (typed, voiced, tap to dismiss).
- Stingers are plain sound ids: `P.Sfx("victory_big")`, `P.Sfx("defeat")`, `P.Sfx("discovery")`.

## Host rules the UI must respect

- **Only nodes with `onClick` receive taps** (plus Scroll and Input). A panel drawn over other content needs
  `Kit.Swallow(panel)` or taps fall through it. Modal bodies get this automatically; overlays you place yourself do not.
- Only `V.Button` has press feedback and the click sound. Anything pressable is a Button. Never nest Buttons: make them siblings.
- Art is not clipped: put `Clip()` on the parent if it may overshoot. Every `V.Art` needs a `drawKey` that changes
  exactly when the picture should (include level, state, genome); a null key repaints every render.
- No `gap`: space with margins. Text does not wrap unless `t-wrap`; `t-cut` gives one line with an ellipsis (rows only).

## Kit and theme

`Kit.Text/Para/H1..H3/Cap`, `Row/Stack/Gap/Grow/Divider/ScrollY/ScrollX`, `Panel/Raised/Inset/Card/Paper/Stamp`,
`Btn/Primary/Secondary/Danger/Ghost/IconBtn`, `Tabs`, `Toggle`, `Stepper`, `Slider`, `Bar/StatBar/Pips`, `Badge/Tag/RarityTag`,
`KeyVal/ListRow/Empty`, `Icon/ResIcon/Dave/Logo`; game-aware: `ResChip/ResRow/CostRow/Blocker/Timer/JobBar/Portrait/UnitTile`.
Section heads on steel: `Kit.Label(text)` (hazard tick + `t-cap`), never a hand-made `t-cap c-hazard` heading.
Chrome: `Kit.HazardEdge`, `Kit.Backdrop`, `Kit.ConsoleBack`, `Kit.RailBack` (`Kit.cs`), `Kit.Rivets`, `Kit.Label` (`Kit.Chrome.cs`). One `btn-primary` (hazard yellow) per view.
Red text on steel is `c-bad`; on manila it is `c-bad-ink`. Entrances: `node.Enter(kind, delay)` – check `Theme.ReducedMotion`.
A button that cannot act takes a reason (`off:`): it goes unlit (`is-off` / `is-off-paper`) and a tap explains why. Sizes go through `Theme.Fs(px)` so
Large Text scales them; body text is at least 19 units; touch targets at least `Theme.Touch` (64). Colour is never the only signal.

## Look: materials, chrome and light

- **Surfaces are bevelled, not flat**: `Style.Bevel(top, sides, bottom, width, bottomWidth)` gives a lit top edge and a
  darker lip (per-side border colours; a later uniform `Border()`/`borderCol` clears them). Raised things (panels, cards,
  buttons) are light on top; wells (`panel-inset`, `tabs`, `bar`, `chip`, `input`) are dark on top. Palette roles:
  `Theme.Hi` for catch-lights, `Theme.Lo` for shadow lines.
- **Surfaces have a material, not a flat colour**: `Style.Grad(top, bottom)` is a vertical gradient background (`bg` to
  `bg2`). Raised things go light to dark, wells dark to light; the theme puts it on panels, cards, buttons, tabs, chips,
  badges, bars, dialogs, toasts and inputs. A later plain `Bg()` (a state class, an inline style) replaces the gradient
  outright. Hosts: the preview writes a CSS `linear-gradient`; Unity stretches a cached 1 x 32 texture
  (`Unity/GradientTextures.cs`) as the background image, and shows a press by darkening its tint instead of
  making a new texture.
- **Room name plates** on the facility are gunmetal with a stripe in the department colour (`Theme.DeptCol(cat)`:
  infrastructure amber, science cyan, military red, quality of life pink).
- **Chrome comes from Kit, drawn once per size**: `Kit.Backdrop()` (riveted wall under a ceiling light, first child of
  every `Kit.Screen`), `Kit.ConsoleBack(h)` (HUD and header bars), `Kit.RailBack(w, h)` (nav rail) and
  `Kit.HazardEdge(w, h)` (the painted band under every top bar; replaces the old `hud-edge` box).
  All are absolutely placed: put them first.
- **Display text** uses `Kit.Shadowed(text, cls)`: a hard drop shadow made from a second label, so hosts need nothing.
- **Light in the art** is nested translucent shapes from `Art/Light.cs` (`Glow`, `Beams`, `Vignette`, `EdgeShade`,
  `VRamp`, `Gloss`), so the SVG preview, the raster exporter and Unity's Painter2D all show the same picture. Smooth
  gradients (`FillLinear/FillRadial`) exist only where a backend supports them; use them in export-only art (icon,
  store graphics), never in anything drawn in-game.
- **The facility is one structure**: rooms are dioramas in a single perspective (back wall, side walls, ceiling and
  floor, a concrete frame whose slabs line up with the next room's), each department with its own palette and wall,
  floor and trim (`RoomArt.LookOf`). Cavities and lift landings use the same perspective and slabs. Rock, cavities and
  the lift take the row as `depth`: the ground changes through the strata `Game.StratumName` names (rubble and old
  concrete, clay, bedrock, crystal slate, the unmapped dark), its colour runs on from row to row without a seam, and
  the bedding and the deep glowing seams run on from cell to cell. The lift shows the level on a counter over each
  landing's doors, and the car waits at the top.
- **Boot card** (`Screens/BootCard.cs`): on a cold start an overlay over the title powers up the sign and DAVE's boot
  meter (`BrandArt.DrawSplash`), then fades; a tap skips it, reduced motion shows it still and briefly. It never
  covers a game. The exported Unity splash uses the same art, so the engine splash hands over without a jump.

## Ids and keys

- `id` is unique on screen and stable: tests, the playtest and the tutorial find nodes by it. Prefixes: `btn.` actions,
  `nav.` rail, `hud.` and `res.` top bar, `tab.<group>.<value>`, `set.` settings, `room.<id>`, `cell.<x>.<y>`,
  `card.build.<def>`, `staff.add.<i>`, `pick.<unitRef>`, `input.`, `pop.`, `tut.`, `toast.<i>`, `scrim.<i>`, `boot.skip`.
- `key` identifies siblings in lists and remembers scroll position. Every list item and every Scroll has one.

## Preview and playtest

    cd dotnet
    dotnet run --project Area69.Preview -- --port 5069 --fresh        # then open http://localhost:5069/
    dotnet run --project Area69.Preview -- --shot facility --out facility.html [--width 1560] [--skiptutorial]

Debug endpoints (POST or GET): `/api/skip?seconds=N[&away=1]`, `/api/give?res=scrap|all&n=100`, `/api/state`, `/api/log`,
`/api/tree`, `/api/reset[?wipe=1][&boot=1]` (scripted resets skip the boot card unless `boot=1`), `/api/cheat?do=skiptutorial|save|go&screen=..|home|damage|recruit|alien|event|say|toast`.
Esc is the Android Back button. Saves are files under `dotnet/out/preview/`.

    node tools/playtest/tutorial.js            # fresh save, plays by clicking data-ids at 1280 and 1560 wide
                                               # screenshots in dotnet/out/shots/, exit code 1 on any problem
    node tools/playtest/tour.js 1280 1560 1680 # visual QA: every screen, overlay and a battle, per width (dotnet/out/tour/)
    node tools/playtest/store.js               # store screenshots from real game states, captioned (docs/store/)

Unit tests: `Assets/Area69/Tests/UiTests.cs` (part of `dotnet/Area69.Tests`).
