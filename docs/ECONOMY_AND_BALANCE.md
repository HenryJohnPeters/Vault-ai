# AREA 69 – Economy and Balance

Source of truth: `Assets/Area69/Core/Data/Balance.cs` (class `Balance`, live instance `Balance.Cur`, reached in systems as `B`). Values below were read from the file on 9 December 2026.

> **Changing a value means recompiling.** The header comment in `Balance.cs` says `Resources/Config/balance.json` is overlaid at boot. That is not implemented: the folder is empty and nothing calls `Json.Overlay`. The helper exists (`Core/Util/Json.cs`), so the host can add the overlay later with one call.

## 1. Tunables

### Time and offline

| Field | Value | Meaning |
|---|---|---|
| `offlineCapHours` | 10 | Hours of production simulated after an absence (plus `offline.hours` modifiers) |
| `offlineStepSec` | 60 | Integration step for catch-up |
| `maxJumpDays` | 60 | Clamp on a single clock jump |
| `rollbackToleranceSec` | 120 | Backwards clock changes smaller than this are not counted |
| `maxOfflineIncidents` | 2 | Incidents generated per absence, at most |
| `offlineIncidentEveryMin` | 120 | One offline incident per this many minutes away |
| `onlineIncidentEveryMin` | 12 | Average gap while playing |
| `maxPendingIncidents` | 6 | Inbox limit |
| `tutorialTimeScale` | 0.12 | Timer multiplier during the tutorial |
| `earlyTimeScale` | 0.5 | Timer multiplier until Command Centre level 2 |
| `globalTimeScale` | 1 | Master dial for every timer |

### Upkeep and storage

| Field | Value | Meaning |
|---|---|---|
| `humanFood`, `humanWater` | 0.30 | Per human per minute |
| `alienBiomass` | 0.25 | Per alien per minute |
| `robotPower` | 2 | **Not read by any system** (robots use `RobotDef.power`) |
| `baseCapBasic` | 400 | Food, water |
| `baseCapBuild` | 500 | Scrap, materials |
| `baseCapScience` | 250 | Data, DNA, biomass |
| `baseCapAdvanced` | 150 | Circuits, medicine, ammo |
| `baseCapVouchers` | 2000 | Vouchers |
| `overflowCap` | 2 | Rewards may overfill storage to this multiple of capacity |

### Rooms

| Field | Value | Meaning |
|---|---|---|
| `maxRoomLevel` | 5 | |
| `upgradeCostGrowth` | 1.85 | Cost multiplier per level (×1.85, 3.42, 6.33, 11.71) |
| `upgradeTimeGrowth` | 2.3 | Time multiplier per level (×2.3, 5.29, 12.17, 27.98) |
| `levelProdBonus` | 0.55 | +55% of base output per level above 1 |
| `crateEveryMin` / `crateValueMin` / `crateCap` | 6 / 3.5 / 3 | Bonus crate cadence, worth in minutes of output, per-room limit |
| `understaffedFloor` | 0.15 | Output of an empty room |
| `essentialFloor` | 0.40 | The same, for food, water and power |
| `adjacencyBonus` / `adjacencyPenalty` | 0.10 / 0.10 | Per liked or disliked neighbour |
| `digBaseSec` / `digDepthGrowth` / `digBaseCost` | 20 / 1.45 / 15 | Dig time and scrap cost grow ×1.45 per level of depth |
| `demolishRefund` | 0.5 | Share of cost returned |
| `roomCapBase` / `roomCapPerCommand` | 6 / 8 | Rooms allowed = 6 + 8 × Command Centre level (14, 22, 30, 38, 46) |

### People

| Field | Value | Meaning |
|---|---|---|
| `humanMaxLevel` / `alienMaxLevel` / `robotMaxLevel` | 40 / 40 / 30 | |
| `xpBase` / `xpPower` | 90 / 1.4 | XP for level L→L+1 = round(90 × L^1.4) |
| `workXpPerMin` | 0.15 | XP per minute at a post |
| `classLevel` | 3 | Level at which a human specialises |
| `moraleBase` / `moraleDriftPerMin` | 58 / 0.6 | Resting morale and drift speed |
| `injuryHealMult` | 1 | Multiplier on recovery times |
| `startPopCap` | 4 | Beds before any quarters upgrades |
| `recruitEveryMin` | 720 | Applicant cadence |

### Genetics and containment

| Field | Value | Meaning |
|---|---|---|
| `mutateBaseSec` | 900 | Base mutation time (× catalyst `timeMult`) |
| `mutateInstabilityGain` | 9 | **Not read by any system** (each catalyst has its own `instab`) |
| `sideEffectBase` | 0.10 | Plus instability / 200 |
| `rareGeneBase` | 0.07 | Plus instability / 400 and modifiers; capped at 0.6 |
| `breedBaseSec` / `breedMutationChance` | 900 / 0.06 | |
| `stabiliseMaxReduce` | 0.7 | Share of instability gain removed by a perfect stabilisation |
| `breachPressurePerMin` | 0.35 | Pressure growth when containment is overloaded |
| `instabilityDecayPerMin` | 0.01 | Passive recovery |

### Expeditions, combat, Extinction Events

| Field | Value | Meaning |
|---|---|---|
| `expXpPerMinute` | 0.9 | |
| `expLootScale` / `expEnemyScale` | 1 / 1 | Global dials |
| `expMaxActive` / `squadMax` | 2 / 4 | Base expedition slots; squad size |
| `critChance` / `critMult` | 0.08 / 1.6 | |
| `elementStrong` / `elementWeak` | 1.4 / 0.72 | Element matchup multipliers |
| `maxRounds` | 40 | Battle round limit |
| `levelStatGrowth` | 0.085 | +8.5% of base stats per level |
| `extinctionEvery` | 7 | Survival days between events |
| `extinctionScalePerEvent` | 0.34 | **Not read by any system** (generated events hard-code level `1 + day × 0.42` and reward scale `1 + day × 0.22` in `Game.Extinction.cs`) |
| `extinctionLossPct` | 0.25 | Share of basic resources lost on a standard-mode defeat |
| `defenceSquadMax` | 5 | |

### Research pacing and monetisation guard rails

| Field | Value | Meaning |
|---|---|---|
| `researchTierTime` | 5, 10, 10, 8, 5, 4 | Per-tier multiplier on durations in the research table |
| `researchCostScale` | 3 | Data cost multiplier for tier 2+ |
| `interstitialMinSessions` | 3 | No interstitials before this many sessions |
| `interstitialCooldownMin` / `interstitialDailyCap` | 12 / 4 | |
| `rewardedDailyCap` | 8 | |
| `adSkipFraction` / `adSkipMaxMin` | 0.25 / 30 | A rewarded advert trims 25% of the remaining time plus 30 s, at most 30 minutes |

Numbers that are **not** in `Balance.cs` and need a code or data edit: Command Centre upgrade costs (`commandUpgrades` in `Game.Facility.cs`), the score weights (`Score()` in `Game.Meta.cs`), loot points (`14 × minutes^0.8` in `Game.Expeditions.cs`), all per-room rates and costs (`Core/Data/Rooms.cs`), and research costs (`Core/Data/Research.cs`).

## 2. XP curve

`XpToNext(L) = round(90 × L^1.4)` for humans, aliens and robots.

| Level L | XP for L→L+1 | Cumulative XP to reach L+1 |
|---|---|---|
| 1 | 90 | 90 |
| 2 | 238 | 328 |
| 3 | 419 | 747 |
| 5 | 857 | 2,231 |
| 10 | 2,261 | 10,575 |
| 15 | 3,988 | 26,949 |
| 20 | 5,966 | 52,733 |
| 30 | 10,525 | 136,862 |
| 39 | 15,196 | 254,578 |

## 3. Resource sources and sinks

Producing rooms (per minute at level 1, fully staffed; from `Core/Data/Rooms.cs`):

| Resource | Rooms (rate) | Inputs consumed |
|---|---|---|
| Food | `hydro` 3.0, `foodproc` 4.5 | `foodproc` eats 1.2 biomass |
| Water | `water` 3.2 | |
| Scrap | `waste` 1.6 | |
| Materials | `workshop` 2.4 | 2.0 scrap |
| Vouchers | `command` 0.7, `nightclub` 0.8, `giftshop` 0.65, `pub` 0.45, `traps` 0.3 | |
| Data | `lab` 1.4, `server` 1.1, `interro` 1.0, `edu` 0.5 | |
| DNA | `contain`: 0.08 per specimen at home | |
| Biomass | `breeding` 0.8 | |
| Circuits | `airesearch` 0.45, `hacking` 0.3 | `airesearch` eats 1.5 scrap |
| Medicine | `medbay` 0.5 | 0.4 biomass |
| Ammo | `weapons` 0.9 | 1.2 scrap |

| Resource | Other sources | Sinks |
|---|---|---|
| Food, water | Expedition loot, trade, calendar, rewarded supply drop, tutorial | Human upkeep; expedition supplies; alien feed fallback (food at 1.5×) |
| Scrap, materials | Expeditions, Extinction rewards, demolition refunds, supply drop | Digging, building, upgrades, repairs, crafting, item upgrades, robot parts and servicing, room inputs |
| Vouchers | Objectives, weekly, calendar, achievements, Extinction rewards | Command Centre upgrades, DAVE modules, respec, robot chips, trade |
| Data | Expeditions (intel), calendar, incidents | Research, supplies |
| DNA | Expeditions, Extinction rewards, weekly | Mutation, breeding, cloning, catalyst synthesis |
| Biomass | Expeditions, Extinction rewards | Alien upkeep, breeding, cloning, catalysts, room inputs |
| Circuits | Expeditions, Extinction rewards | Command Centre level 3+, robot parts, chips, robot repairs |
| Medicine | Expeditions, trade | Treating injuries, cloning, expedition meds |
| Ammo | Expeditions, patrol rewards, trade | Item and room costs; lost on Extinction defeat. Battles do not consume ammo |

A standard-mode Extinction defeat removes 25% of food, water, scrap, materials, vouchers, ammo, medicine and biomass. Offline incidents can remove at most 10% of a stockpile each.

## 4. Pacing reference points

The repository records no numeric pacing targets. The fixed points that the data encodes are:

| Point | Where | Value |
|---|---|---|
| Tutorial timers | `tutorialTimeScale` | 12% of normal |
| Early game | `earlyTimeScale` | Half-length timers until Command Centre 2 |
| Command Centre 1→2, 2→3, 3→4, 4→5 | `commandUpgrades` | 10 min, 4 h, 16 h, 48 h (before time scale) |
| Authored Extinction levels | `WorldData.Extinctions` | Day 7: 4; 14: 8; 21: 12; 28: 16; 35: 20; 49: 26; 70: 34; 105: 44 |
| Generated Extinction level | `GenerateExtinction` | `round(1 + day × 0.42)` |
| Room cap | `RoomCap` | 14 / 22 / 30 / 38 / 46 by Command Centre level |

Agree targets (for example "Command Centre 3 by day N for a casual player") before retuning, then measure them with the tool below.

## 5. Measuring with `a69`

`a69` is the developer console in `dotnet/Area69.Tools` (never shipped). It drives the game through the public API with `SimBot` (`Assets/Area69/Tests/SimBot.cs`), a scripted player on a simulated clock starting 1 January 2026 09:00.

```
dotnet build dotnet/Area69.Tools
dotnet dotnet/Area69.Tools/bin/Debug/net8.0/a69.dll <command> [arguments]
```

| Command | Arguments (defaults) | Output |
|---|---|---|
| `play` | `days` (14), `sessions` per day (3), `minutes` per session (8), `seed` (12345), `skill` (1), `mode` (`standard`) | One summary line per day, then rooms, resources with caps and net rates, power, staff, specimens, the last 25 log lines, the bot's journal and its action counters |
| `sweep` | `days` (21), `runs` (6) | One averaged row per play style |
| `content` | none | Content counts |
| `fight` | `days` (6), `seed` (1154), event print limit (60) | Plays the days without fighting Extinction Events, then prints the best squad, the next event's roster and an auto-resolved battle log |

`skill`: 0 does the bare minimum (no training, crafting, robots, modules, trades or stabilisation), 1 is sensible, 2 optimises (near-perfect stabilisation, avoids risky expeditions). The bot never uses rewarded adverts unless `useAds` is set in code.

Reading `play`: each line is `day | cmd, rooms, depth | pop/cap (average level) aliens/cap (average level) robots | research, genes, species | morale | stock levels`. A resource whose net rate is negative for many days, or pinned at its cap, is the usual sign of a problem.

Reading `sweep`: styles are `minimal` (1 session × 6 min, skill 0), `casual` (2 × 8, skill 1), `regular` (3 × 10, skill 1) and `keen` (5 × 12, skill 2). Seeds are `1000 + run × 77 + style`. Columns are averages over the runs at the end of the period: Command Centre level, rooms, humans, average human level, aliens, average alien level, research projects done, genes known, species known, Extinction wins/losses and score. The `day` column prints `days + 1`.

### Recorded run: `sweep 30 3`

Run on 9 December 2026, 16:49–16:52 UTC, from a Debug build of the working tree at that time (2 min 24 s). **These numbers come from the scripted bot, not from human players**, and from three seeds per style, so treat differences of a few per cent as noise.

| style | day | cmd | rooms | pop | hLvl | aliens | aLvl | research | genes | species | ext W/L | score |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| minimal 1x6m | 31 | 2.7 | 25.0 | 13.7 | 5.5 | 4.3 | 4.3 | 19.3 | 41.3 | 3.0 | 1.7/2.3 | 10570 |
| casual 2x8m | 31 | 3.0 | 30.0 | 35.7 | 8.6 | 18.0 | 9.1 | 25.3 | 66.7 | 10.3 | 4.0/0.0 | 20370 |
| regular 3x10m | 31 | 3.0 | 30.0 | 40.3 | 9.7 | 23.0 | 10.2 | 33.7 | 76.7 | 9.3 | 4.0/0.0 | 23627 |
| keen 5x12m | 31 | 3.3 | 32.0 | 48.0 | 10.1 | 24.0 | 13.0 | 38.3 | 80.7 | 9.7 | 4.0/0.0 | 26323 |

What it shows:

- Casual and regular bots sit exactly on the Command Centre 3 room cap (30) at day 31; the cap, not resources, is what limits them.
- Every non-minimal bot won all four Extinction Events with no losses.
- The keen bot knows about 81 of 82 genes by day 31, while only about 10 of 26 species have been found.
- The minimal bot loses more Extinction Events than it wins.

## 6. Known risks and open questions

1. **Gene discovery runs out early.** 67–81 of 82 genes known by day 31 for engaged bots. The genetics loop may have little left to reveal after a month.
2. **Extinction Events may be too easy for engaged players** (12 wins, 0 losses across 9 runs) and too hard for minimal ones. The bot uses `AutoResolve`; human results will differ.
3. **Room cap is the binding constraint** in weeks 3–4. Command Centre 4 takes 16 hours and 3,000 vouchers.
4. **Species discovery is slow** relative to genes (about 10 of 26 at day 31).
5. **Mutation slots**: `MutationSlots()` (`Game.Genetics.cs:80`) counts running labs and then adds the `slots.mutate` modifier that each lab also provides, so one staffed Genetics Laboratory gives two slots. Confirm this is intended.
6. **Three `Balance` fields do nothing**: `robotPower` (line 33), `mutateInstabilityGain` (73), `extinctionScalePerEvent` (99). Editing them has no effect.
7. **Data that no system reads** (the player is told about an effect that does not exist):
   - `reactor.fault` on the Safe-ish Mode specialisation (`Rooms.cs:302`);
   - `dave.power` (`Rooms.cs:171`), `exp.scout` (`Rooms.cs:209`, `Items.cs:161`);
   - `incident` on traits such as Dangerously Curious (`Humans.cs:70`, `72`, `83`);
   - `auto.repeat` on the Standing Orders module (`Meta.cs:78`): `Resend` works without the module and training never repeats;
   - the Training Manual supply (`Items.cs:135`) can be crafted and awarded but there is no method to use it;
   - `stealth` on genes is never consumed (only `detect` is).
8. **Expedition story effect `time+`** is used by about 20 stories in `ExpStories.cs` but has no case in the switch at `Game.Expeditions.cs:338`; those beats are flavour only.
9. **Siege modifier text does not match behaviour** (`Game.Extinction.cs:128`, `130`): "Air Raid" actually deals 6% maximum health to the defenders' back row every third round (`Combat.cs:294`); "Blackout" actually slows defenders by 15% for three turns (`Combat.cs:132`).
10. **Achievement `research_all`** needs 58 projects (`Meta.cs:217`); only 57 exist, so it cannot be earned.
11. **Fears "The dark" and "The open sky"** (`Humans.cs:107`, `112`) use a `haz:` trigger that `FearTriggered` (`Combat.cs:147`) does not handle; they never fire.
12. **Clock-forward play** advances survival days and resets daily advert caps. This is by design a soft guard only; see `SAVE_SYSTEM.md`.
13. The bot is not a player: it never idles, never forgets to collect, and plays at fixed times. All pacing conclusions need confirming with real play-tests.
