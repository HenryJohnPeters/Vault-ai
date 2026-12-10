# AREA 69 – Design System

The visual language of the game, its tokens and its components. Everything here is implemented in code:
tokens and classes in `Assets/Area69/UI/Theme.cs`, components in `Assets/Area69/UI/Kit*.cs`, drawn chrome in
`Assets/Area69/UI/UiDraw.cs`, and brand art in `Assets/Area69/Art/BrandArt.cs` and `KeyArt.cs`. When this file and
the code disagree, the code wins: fix this file.

## 1. Creative direction: government surplus apocalypse

A Cold War bunker run on paperwork, narrated by a smug CRT. The joke is that the end of the world is being
handled through the proper channels. The look takes that literally: everything is a piece of issued equipment
or a form.

Four materials, each with one job, so a screenshot reads as AREA 69 without the logo:

| Material | What it is | Used for |
|---|---|---|
| **Steel** | Enamel-painted bunker plate in charcoal teal. Raised plates have a lit top edge and a shadowed bottom edge; wells are recessed (the reverse) | Every surface: panels, cards, headers, rails, dialogs |
| **Keys** | Chunky console keys with a darker skirt along the bottom that sinks when pressed | Everything pressable |
| **Manila** | Typewritten dossiers, rubber stamps, paperclips, form numbers | Reports, results, briefings, the share card, the title menu |
| **Phosphor** | DAVE's CRT cyan on near-black glass, in the terminal face | Anything DAVE says or does |

Brand personality: deadpan, bureaucratic, quietly incompetent and fond of its staff. The copy does the joking;
the chrome plays it straight.

Rules that keep it professional:

- **One hazard-yellow key per view.** Hazard yellow marks the main action and "you are here" (the selected tab,
  the selected rail item, the active card ring). A second yellow key on the same screen is a bug.
- **Status colours carry meaning and nothing else.** Alien green = good, stamp red = danger, hazard = warning,
  cyan = DAVE. Each status also has an icon (`Theme.ToneIcon`), so colour is never the only signal.
- **The chrome stays muted so the creatures pop.** The creatures are the only saturated, rounded things on
  screen. Do not add saturated decoration to panels.
- **Lit from above, never blurred.** Every UI surface is a short vertical gradient (lighter at the top) with a
  bevel (two-tone borders) and, on keys, a skirt. Light in the art is built from nested translucent shapes
  (`Art/Light.cs`: glows, beams, vignettes, edge shading), so every backend draws the same picture; true
  gradients (`FillLinear`, `FillRadial`) are used only in export-only art such as the store graphics. No
  blurred drop shadows: display titles get a hard offset shadow (`Kit.Shadowed`).
- **Hazard tape is structural.** It marks the edge between the header and the world (`Kit.HazardEdge`), sheet
  heads, and hazard fixtures in the art. It is not used as decoration inside panels.

## 2. Colour

All values are sRGB and assigned in `Theme.BuildPalette`. Contrast ratios are WCAG 2.x, measured on the surface
named.

### Steel (surfaces)

| Token | Hex | Role |
|---|---|---|
| `Bg0` | `#0a1013` | The deepest layer: HUD, header, wells, screen edges, splash background |
| `Bg1` | `#111b1f` | Screen ground |
| `Bg2` | `#19272c` | Panels and cards |
| `Bg3` | `#243840` | Raised keys, selected rows |
| `Line` | `#3b5760` | Plate rims |
| `LineSoft` | `#283c43` | Quiet rims, dividers, wells |
| `Hi` / `HiSoft` | `#47666f` / `#324a52` | Bevel light: the top edge of a plate, the bottom lip of a well |
| `Lo` | `#060a0c` | Bevel shadow, engraved grooves, the hard shadow under display titles |
| `Scrim` | `#04080a` at 78 % | Behind dialogs |

### Text

| Token | Hex | Contrast |
|---|---|---|
| `Text` | `#f1f4ec` | 15.7:1 on `Bg1`, 11.0:1 on `Bg3` |
| `Dim` | `#acc0bd` | 8.1:1 on `Bg2` (secondary text) |
| `Faint` | `#768d8e` | 4.4:1 on `Bg2`, 5.4:1 on `Bg0` (tertiary text, captions, disabled) |

### Accents and status

| Token | Hex | Notes |
|---|---|---|
| `Hazard` | `#f7c325` | The main action and "you are here". `HazardInk` `#1d1702` on it: 10.9:1. Premium facility themes replace this trim colour |
| `Good` | `#86e05c` | 9.4:1 on `Bg2`. Ink on a green key `#10240a`: 10.0:1 |
| `Bad` | `#e5533c` | Fills: danger keys, badges, bars. White label on a danger key 3.7:1 (labels are 20 px bold, which counts as large text) |
| `BadText` | `#ef6450` | Red **text and status icons** on steel: 4.8:1 on `Bg2`. Class `c-bad`, `Theme.Tone("bad")` |
| `BadInk` | `#a8301f` | Red text on manila, like stamp ink: 4.8:1 on `Paper`. Class `c-bad-ink` |
| `Cyan` | `#67e8f2` | DAVE. 8.6:1 on `CyanDark` `#0d3940` |

### Manila

| Token | Hex | Notes |
|---|---|---|
| `Paper` / `PaperDark` | `#ebd9a9` / `#d6bf86` | Dossier stock and its darker tabs and chips |
| `PaperLine` | `#b39b63` | Rules and rims on paper |
| `Ink` / `InkDim` | `#2a2217` / `#6a5a3f` | 11.2:1 and 4.8:1 on `Paper` |

## 3. Typography

Four families, all bundled and licensed for commercial use (see `ASSET_LICENCES.md`). Sizes are logical pixels on
the 720-tall canvas and are multiplied by the large-text setting: inline sizes must go through `Theme.Fs(px)`.

| Class | Face | Size | Use |
|---|---|---|---|
| `t-display` | Bangers | 84 | Hero numbers, run-over titles |
| `t-h1` | Bangers | 50 | Screen-level headlines on paper |
| `t-h2` | Bangers | 33 | Screen titles in the header, dialog titles (through `Kit.Shadowed`) |
| `t-h3` | Chakra Petch Bold | 23 | Card titles |
| `t-bold` / `t-num` | Chakra Petch Bold | 19 / 20 | Names, values, numbers |
| `t-body` | Chakra Petch | 19 | Body text (the root default) |
| `t-sm` | Chakra Petch | 17 | Secondary text (the floor for readable copy) |
| `t-cap` | Chakra Petch Bold | 15, tracked 1.6 | Labels and section heads (upper case) |
| `t-type` / `t-type-sm` | Special Elite | 18 / 16.5 | Anything typed on a form |
| `t-term` / `t-term-sm` | VT323 | 26 / 21 | DAVE |

Section heads use `Kit.Label(text)`: a 4 × 14 hazard tick and a `t-cap` label. This is the one heading pattern
on steel; do not hand-roll `t-cap c-hazard` headings.

## 4. Space, shape and touch

| Token | Value | Use |
|---|---|---|
| `S1`…`S6` | 4, 8, 12, 16, 24, 32 | Spacing scale (multiples of 4). `Pad` = 16 is the screen gutter |
| `RChip` | 6 | Chips and tags |
| `RCard` | 8 | Cards, wells, portraits |
| `RKey` / `RPanel` | 10 | Keys and panels |
| `RDialog` | 14 | Dialogs and popovers |
| `Skirt` | 5 | Height of a key's bottom skirt |
| `Touch` | 64 | Minimum touch target (about 48 dp on a phone) – every key, tab and icon key |
| `HudH`, `RailW`, `SheetW` | 72, 96, 452 | HUD bar height, navigation rail width, side-sheet width |

Layout: landscape only, a 720-tall canvas whose width follows the device (1280 at 16:9 to 1680 at 21:9). Safe
areas are applied by the screen wrapper (`Kit.Screen`) and the HUD, never by individual screens. The tour script
(section 9) checks every screen at 1280, 1560 and 1680.

## 5. Surfaces

| Class | Recipe | Use |
|---|---|---|
| `panel`, `panel-raised`, `card` | `Plate`: top-lit gradient, rim, lit top edge, shadowed bottom edge | Containers. Cards are plates you can press |
| `card-on` | 3 px hazard ring | The selected card |
| `panel-inset`, `chip`, `bar`, `tabs`, `input` | `Well`: gradient darkest at the top, shadow on top, faint light on the bottom lip | Anything recessed: tracks, wells, inputs, tab slots, empty bays |
| `divider` | 3 px groove (`Lo` over a `HiSoft` hairline) | Engraved separators |
| `paper` | Manila with a bevel and a heavier bottom edge | Dossiers (`Kit.Paper`, `Kit.PaperHead`, `Kit.PaperFact`) |
| `dialog`, `popover` | Plate, radius 14, riveted corners (`Kit.Rivets`) | Modal content |
| `sheet` | Steel side sheet with a hazard-tape head | Detail views from the right |
| `toast` + `toast-good/bad/warn/info` | Raised plate with a 6 px status edge on the left | Notifications (bottom of screen, never over the header or tab bar) |
| `dave-bubble`, `coach` | Cyan-bevelled glass | DAVE's remarks and the tutorial coach |

The recipes live in `Theme.cs` (`Plate`, `Well`, `Key`) and are built from two style calls: `Style.Grad(top,
bottom)` for the material and `Style.Bevel(top, sides, bottom, width, bottomWidth)` for the edges (`EdgeCols` sets
the four edge colours directly, as the toasts do).

Chrome is painted once per size and cached by its draw key (`Kit.cs`, drawn by `UiDraw.cs`): every screen sits on
the riveted bunker wall (`Kit.Backdrop`: plates with engraved seams under a faint ceiling light, falling into a
vignette); the HUD and headers sit on a console strip (`Kit.ConsoleBack`), the rail on its own panel
(`Kit.RailBack`), and a painted hazard band (`Kit.HazardEdge`) closes every top bar.

## 6. Keys (buttons) and controls

| Class | Face | Use |
|---|---|---|
| `btn-primary` | Hazard | The one main action (`Kit.Primary`). Every key face is a top-lit gradient over its skirt |
| `btn-secondary` | Steel `Bg3` | Everything else (`Kit.Secondary`) |
| `btn-danger` | Red | Destructive or risky actions (`Kit.Danger`) |
| `btn-good` | Green | Collecting and accepting rewards |
| `btn-paper` | Manila | Keys that sit on a dossier |
| `btn-ghost` | Rim only | Tertiary actions, "Close" |
| `btn-icon` | Square steel keycap | Icon-only actions (`Kit.IconBtn`); give each an id |
| `tab` / `tab-on` | Well slot / hazard key | Tabs (`Kit.Tabs`, `Kit.TabsBadged`) |
| `is-off`, `is-off-paper` | Unlit key: faint ink, no colour | Disabled keys. `Kit.Btn` applies it when given a reason (`off`); tapping the key toasts that reason |

Press feedback: a pressed key brightens, scales to 96 % and sinks 2 px into its skirt (`UiRenderer.PressSink`,
`.bt:active` in the preview). Disabled keys render at 62 % opacity on top of the unlit face. Never nest keys.

Other controls: segmented volume bars and `ON`/`OFF` toggles (Settings), `Kit.Bar` progress bars in wells,
`badge` counters (red, with a `Bg0` ring so they read on any surface), `tag` outlines for categories,
`Kit.Tag` / `Kit.RarityTag` / `Kit.ElementTag` for typed labels, currency chips (`ResStrip`, `HeaderChip`).

## 7. Motion

Durations live in `Theme` (`MotionFast` 0.12 s, `MotionBase` 0.2 s, `MotionSlow` 0.35 s) and the host tweens in
`Assets/Area69/Unity/Logic/TweenMath.cs`. Motion is transform and opacity only, so it never causes layout.

| Kind | Where |
|---|---|
| boot card | A cold start: the picture opens out of a hot line, the sign arrives, DAVE's boot meter fills, then it fades to the title (`BootCard.cs`; a tap skips it; still and brief with reduced motion) |
| `fade` | A screen's content when you arrive on it (`Kit.Screen`, keyed by screen id so tabs and details do not replay it) |
| `slideleft` | Side sheets; squad rows on the battle report |
| `slideup` | DAVE's bubble on the title |
| `pop` | The logo on the title; reward chips; new arrivals |
| `stamp` | Rubber stamps (CLASSIFIED, VICTORY), level-up chips |
| loops: `pulse`, `wobble`, `bob`, `float`, `blink`, `shake` | Ready-to-collect, hatching eggs, attention, alarms |

Cascades: `node.Enter(kind, delay)` holds the start pose for `delay` seconds (clamped to 1.5 s). Reward reveals
use 70 ms steps after the stamp lands, list rows 60 ms. Keep a cascade under about 0.8 s in total.

Reduced motion (Settings) turns every entrance, loop and press scale off; code that sets `enter` directly checks
`Theme.ReducedMotion` first. Haptics and screen shake have their own switches in Settings.

## 8. Iconography and illustration

- Icons: `Kit.Icon(name, size, colour)`, one family of rounded line icons drawn in code (`IconArt`). Sizes 14–30
  in text and chips, 40 in empty states.
- Characters, rooms, enemies, items and maps are procedural vector art (`Assets/Area69/Art`): flat fills, a dark
  ink outline, a form shadow, top light and gloss from translucent shapes, and a soft ground shadow. Rooms are
  dioramas in one perspective, each department with its own palette and trim; the rock changes with depth
  through the named strata.
- Empty states show the thing that is missing (an empty bay with its parking pad, incubator cradles, a redacted
  codex card) plus one line of copy, centred in the space. A big blank panel is a bug.

## 9. Brand assets

| Asset | Source | Output |
|---|---|---|
| Logo plate (AREA 69, the lidded "9", saucer, hazard band) | `BrandArt.DrawLogo` | `Branding/splash-logo-1280x600.png` (the Unity splash logo) |
| App icon: the starter alien climbing out of a hazard-ringed hatch; its lidded right eye matches the logo's "9" | `BrandArt.DrawAppIcon`, `DrawIconLayer` | `icon-512.png`, `icon-192.png`, `icon-legacy.png`, `icon-round.png`, `icon-adaptive-{background,foreground,monochrome}.png` |
| Key art: the facility in cut-away under the wasteland at dusk | `BrandArt.DrawTitleScene` | The title screen backdrop |
| Boot card and Unity splash: night sky, radar and hazard floor behind the sign | `BrandArt.DrawSplash` | In game (`BootCard.cs`); `splash-back-1920x1080.png` behind the Unity splash |
| Key art poster: the title scene with the logo plate, for store promo and press | `BrandArt.DrawKeyArt` | `keyart-1920x1080.png` |
| Feature graphic: the bunker wall, the logo and a line-up of the residents | `ArtDump` `Feature()` | `feature-1024x500.png` |
| Store screenshots | `tools/playtest/store.js` | `docs/store/*.jpg` |

Regenerate the PNGs with `dotnet run --project dotnet/Area69.ArtDump -- --icons`. `Editor/ProjectSetup.cs` wires
them into Unity: the default icon, the Android adaptive (background + foreground), round and legacy icon kinds,
and the Unity splash screen (the boot card's night sky as the background, the logo plate over it, the Unity logo
below as required on Unity Personal), so the hand-over to the in-game boot card does not jump.

The icon's foreground is drawn inside the adaptive safe zone (the central 66 % circle), so every launcher mask
(circle, squircle, teardrop) keeps the whole character.

## 10. Checking the look

- `node tools/playtest/tour.js [1280 1560 1680]` photographs every screen, overlay family and the main game
  moments (title, tutorial, facility, every department, a battle from prep to report, an incident, the run-over
  report) at each width.
- `node tools/playtest/store.js` regenerates the store screenshots from real game states.
- `dotnet run --project dotnet/Area69.ArtDump` writes a gallery of every drawing.
- The test suite enforces the structural rules (unique ids and keys, draw keys on art, art stays inside its box,
  the icon is opaque and recognisably the alien in green and hazard yellow).
