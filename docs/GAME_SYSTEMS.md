# AREA 69 – Game Systems Reference

Written from the source on 9 December 2026. Everything here describes code that exists in the repository; where something is a stub or missing, it says so.

## 1. Architecture in one page

| Layer | Folder | State on 9 Dec 2026 |
|---|---|---|
| Simulation (`Area69.Core`, no engine references) | `Assets/Area69/Core` | Complete; everything in this document |
| Procedural audio | `Assets/Area69/Audio` | Implemented (`SfxBank`, `MusicBank`, `VoiceSynth`) |
| Procedural art | `Assets/Area69/Art` | `Painter`, SVG and raster back ends implemented; the `ArtApi.cs` entry points still draw `ArtFallback` placeholders |
| UI | `Assets/Area69/UI` | In progress (`VNode`, `Kit`, `Theme`, `App/`, `Screens/`); `IPlatform` is a contract with no implementation |
| Unity host | `Assets/Area69/Unity` | In progress: `Logic/` helpers (including `FileSaveStore`), `HostFonts`, `UnityPainterBackend`; no scenes and no store, advert or notification adapters |
| Headless build and tools | `dotnet/` | Compiles the same sources; `a69` balance console, `Area69.AudioDump` |

- `Game` (`Core/Systems/Game*.cs`) is one `sealed partial class` over a serialisable `GameState S` (`Core/Model/State.cs`). All rules are methods on `Game`; all data tables are static classes in `Core/Data`.
- The host calls `Game.New(seed, wallUtcMs, localNow, mode)` or loads a state, then calls `Tick(wallUtcMs, localNow)` regularly and `BeginSession()` when the app opens.
- Most actions come as a pair: a `...Blocker(...)` method returns a human-readable reason or `null` (for example `BuildBlocker`), and a `Start...(...)` method performs the action (for example `StartBuild`).
- Randomness is `Rng` (`Core/Util/Rng.cs`, xorshift32). Outcome seeds are stored on the job or expedition when it starts, so reloading cannot re-roll a result.
- Modifiers: `Mod(key)` sums research, running rooms (per level, halved when a room with staff slots is empty), room specialisations, DAVE modules, the weekly event, staff skills prefixed `g.`, and robots. `Touch()` invalidates the cache and bumps `StateVersion`.
- Unit references are strings: `h3` (human), `a2` (alien), `r1` (robot). `Game.Ref(...)`, `UnitName`, `UnitLevel`, `UnitReady`, `StatsOf` work on any of them.

### Signals

The simulation never calls the presentation layer. It appends `Signal { kind, text, arg }` to `Game.Signals` (at most 200) through `Emit`; the host drains the list each frame.

| kind | text / arg | Emitted when |
|---|---|---|
| `toast` | message / tone (`info`, `good`, `bad`) | `Toast(...)` |
| `dave` | filled DAVE line | `Dave(context, ...)` |
| `sfx` | sound id | `Sfx(id)` |
| `music` | `base` or battle kind | Battles start and finish |
| `haptic` | `light`, `medium`, `heavy` | Combat and results |
| `save` | reason (`away`, `battle`, `calendar`, `incident`, `module`, `objective`, `purchase`, `rewarded`, `runover`, `trade`, `tutorial`, `weekly`) | The host should write a save now |
| `incident` | incident id / tone | A new incident is filed |
| `notifydone` | `mutation`, `breed`, `clone`, `research`, `training`, `expedition` | A timed job completes |
| `tutorial` | step id or `done` | Tutorial advances |
| `theme` | theme id | `EquipTheme` |
| `runover` | reason | Hardcore run ends |

While the game is catching up after an absence, `Emit` suppresses everything except `save`.

## 2. Time, clock and offline catch-up

Code: `Game.cs` – `Tick`, `TimeScale`, `Duration`, `OfflineCapHours`.

- `S.clock` is the game clock in milliseconds. It only moves forward, by the wall-clock time between ticks.
- A negative step is treated as zero; if it exceeds `rollbackToleranceSec` (120 s) `S.clockRollbacks` is incremented. A single step is clamped to `maxJumpDays` (60).
- A step of five minutes or more is an absence: production is simulated in 60-second steps up to `OfflineCapHours()` (10 h plus `offline.hours` modifiers; DAVE modules add 4 h and 8 h). Beyond the cap only timers run. The result is an `AwayReport` in `S.away` (dismiss with `DismissAway`), a `save` signal, and a `return_long` (over 4 h) or `return_short` DAVE line.
- Shorter steps count as play time (`S.playedMs`) and feed the online incident roll.
- `Duration(baseSec, speedKey)` is the only place timers are scaled: × `TimeScale()` (0.12 during the tutorial, 0.5 until Command Centre level 2, then 1), ÷ `max(0.2, 1 + Mod(speedKey))`, minimum 3 s.
- Away rules: breaches are limited to one and cause no damage; incidents are limited to two; Extinction Events are never fought.

## 3. Resources and economy

Code: `Game.Economy.cs` – `Res`, `Cap`, `Gain`, `Lose`, `CanAfford`, `Pay`, `Grant`, `NetRate`, `RoomOutput`, `Efficiency`, `StaffFactor`, `Adjacency`, `PowerSupply`, `PowerDemand`, `PowerFactor`, `CollectAll`.

- Eleven resources (`RoomData.Resources`): food, water, scrap, materials, vouchers, data, dna, biomass, circuits, medicine, ammo. Consumable stock (catalysts, nets, repair kits, treats) is separate: `Stock`, `AddStock`.
- Storage: base cap by kind plus room `caps` per level plus `cap.<id>` and `cap.all` modifiers. `Gain(id, amount, ignoreCap)` may overfill rewards to `overflowCap` × capacity.
- Room output per minute = `rate` × `Efficiency(room)`. Efficiency multiplies staff factor, power factor, adjacency, specialisation, global production modifiers, input availability and level (`1 + 0.55 × (level − 1)`). An overdue Extinction Event removes 10%.
- Staff factor: each worker contributes `(0.55 + attribute × 0.07)` × work modifiers × a morale term; posted aliens and robots add to it. An unstaffed room still runs at 15% (40% for food, water and power).
- Power: base supply 8; reactors supply, most rooms demand (demand grows 30% per level). `PowerFactor` is clamped to 0.25–1.
- Adjacency: ±10% per distinct neighbouring room that the room `likes` or `dislikes`, plus cell features (ore, spring, fungus, crystal, ruin, hot rock, void) from `CellFeature`.
- Upkeep per minute: 0.30 food and 0.30 water per human, 0.25 biomass per alien (a biomass shortfall is taken from food at 1.5×).
- Crates: a staffed producer accumulates a bonus crate every 6 minutes (worth 3.5 minutes of output, at most 3 per room); `Collect`/`CollectAll` claims them.

## 4. Facility

Code: `Game.Facility.cs`.

| Action | Methods | Key rules |
|---|---|---|
| Dig | `DigBlocker`, `DigCost`, `DigDuration`, `StartDig` | Grid 9 columns wide, lift shaft at column 4. Cost `15 × 1.45^(depth−1)` scrap; time `20 s × 1.45^(depth−1)`. `MaxDepth` 5, 9 with `deepdig1`, 16 with `deepdig2` |
| Build | `RoomLocked`, `PlaceBlocker`, `BuildBlocker`, `StartBuild` | `RoomCap = 6 + 8 × CommandLevel + Mod("rooms.cap")`; per-room `max`; research `unlock`; Command Centre level `cmd` |
| Upgrade | `UpgradeCost`, `UpgradeBlocker`, `StartUpgrade` | Max level 5; cost × 1.85 per level, time × 2.3 per level; a room may be at most one level above the Command Centre. Command Centre upgrades use a fixed table and need `4 + level × 4` rooms |
| Specialise | `CanSpecialise`, `ChooseSpec` | From level 3; 12 specialisations in `RoomData` |
| Repair | `RepairCost`, `RepairDuration`, `RepairBlocker`, `StartRepair(room, useKit)` | Damaged rooms stop working; `DamageRoom` is how they get damaged |
| Demolish / move | `Demolish`, `Move` | 50% refund per level; the Command Centre cannot be demolished |
| Staff | `AssignBlocker`, `Assign`, `Unassign`, `AutoAssign`, `PostAlien`, `PostRobot` | Slots +1 at level 3 and 5 (`SlotsOf`); at most two alien guests and two robots per room |
| Jobs | `JobById`, `JobFor`, `Progress`, `Remaining`, `TrimJob` | Build crews: `BuildCrews = 2 + Mod("slots.build")` |

Signals: `sfx`, `toast`, DAVE `build_done`, `upgrade_done`, `repair_done`, `room_damaged`.

## 5. Humans

Code: `Game.Humans.cs`, `Game.Units.cs`; data `Core/Data/Humans.cs`.

- Eight attributes (`Attr`: Str, Tec, Int, Sur, Com, Soc, Dex, Res), generated around 3 with a bonus for the old-world job; cap 12. One attribute point every even level.
- 32 traits, 12 fears, 11 ambitions. Fears apply the `fear` status in battle when triggered (`Battle.FearTriggered`).
- Level cap 40. `XpToNext(L) = round(90 × L^1.4)`. Work earns 0.15 XP per minute.
- Class at level 3: `CanChooseClass`, `ClassOptions`, `ChooseClass`; 14 classes, each with two three-tier skill branches (`SkillBlocker`, `LearnSkill`, `Respec`).
- Morale: `FacilityMorale`, `MoraleTarget`; relationships: `Affinity`, `ChangeAffinity`, `Romance`.
- Recruitment: applicants arrive roughly every `recruitEveryMin` (720) minutes when there is a free bed, up to `MaxApplicants` (3): `AcceptApplicant`, `DeclineApplicant`. None during the tutorial.
- Training: `Courses`, `StartTraining`; needs a training room (`TrainingSlots`).
- Injury, never death: `Injure`, `Treat`, `TreatCost`. Human cloning: `CloneBlocker`, `StartClone`, `RevealClone` (no clones of clones).

Signals: DAVE `recruit`, `level_up_human`, `class_chosen`, `clone`, `keith`.

## 6. Aliens

Code: `Game.Aliens.cs`; data `Core/Data/Species.cs`.

- 26 species, eight elements, 15 personas, 11 roles. A `Genome` holds a `GenePair` for each of ten slots (`GeneData.Slots`: body, skin, eyes, mouth, arms, legs, back, head, brain, core): the expressed allele and a hidden carried allele (`Expressed`, `Carried`).
- `AlienStats` combines species base stats, level, expressed genes, synergies, persona, role and gear. Second ability at level 8. Skill points at levels 4, 8 and 12 (`LearnAlienSkill`, `ChangeRole`).
- Containment: `ContainDifficulty`, `ContainSecurity`, `ContainLoad`, `ContainStatus`, `MoveAlien`. When load exceeds security, pressure rises (`breachPressurePerMin`); at 100 the worst specimen escapes (`Breach`).
- A loose alien is never lost. It is recaptured through `RecaptureBattle` or returns by itself (120 minutes online, 20 offline).
- `AlienCap` comes from containment rooms; `ReleaseAlien` frees a slot.

Signals: DAVE `new_species`, `breach`, `breach_resolved`.

## 7. Genetics

Code: `Game.Genetics.cs`; data `Core/Data/Genes.cs` (82 genes, 13 catalysts, 18 synergies).

- **Mutation**: `PreviewMutation(alien, catalystId)` returns a `MutationPreview` with the exact odds, side-effect chance, rare chance, instability gain, time and cost. `StartMutation` commits and stores the seed. Blocked at instability 90 or more.
- **Stabilisation**: `Stabilise(job, score)` once per job; a perfect score removes 70% of the instability gain and adds 4 points of rare chance.
- **Reveal**: finished jobs wait as `done` until `RevealMutation(job)` returns a `MutationResult` (new gene, side effects, synergies found).
- **Rare chance** = 0.07 + `mutate.rare` + instability / 400, capped at 0.6. **Side-effect chance** = (0.10 + instability / 200 + `mutate.side`, +0.08 for rare catalysts) × (1 − 0.6 × stabilisation), clamped 0.01–0.85.
- **Synergies**: a set of genes all expressed at once grants an ability and/or modifiers.
- **Breeding** (feat `breeding`): `PreviewBreeding`, `StartBreeding`, `HatchBlocker`, `Hatch`. Both parents level 3 or more; species must share a group unless feat `hybrids` is researched (`SpeciesCompatible`). Each slot inherits 60/40 from the parents' expressed/carried alleles; the higher `dom` is expressed.
- **Catalyst synthesis**: `SynthBlocker`, `Synthesise`.

Signals: `notifydone`, DAVE `mutation_started`, `mutation_done`, `mutation_rare`, `mutation_side`, `new_synergy`, `breed_done`.

## 8. Robots

Code: `Game.Robots.cs`; data `ItemData.Robots` (8 models), `ItemData.RobotParts` (6 parts), `ItemData.Chips`.

`RobotBuildBlocker`, `StartRobot`, `UpgradePart` (tier cap `MaxPartTier` 4), `InstallChip`, `Service`, `ScrapRobot`. Robots build up a glitch meter; at 100 they reboot for 20 minutes. Level cap 30.

## 9. Equipment, crafting and research

Code: `Game.Research.cs`, `Game.Units.cs`.

- Items (39 definitions; slots weapon, armour, gadget, cyber, gear): `CraftBlocker`, `StartCraft`, `Equip`, `Unequip`, `UpgradeItem` (`MaxItemLevel` 5), `SalvageItem`. Rarity 2+ rolls an affix.
- Supplies (net, repair kit, training manual, treat): `SupplyBlocker`, `StartSupply`.
- Research (57 projects in 12 branches): `ResearchBlocker`, `ResearchState`, `StartResearch`, `ResearchCost`, `ResearchSeconds`. Tier 2+ costs × 3 data; durations use `researchTierTime`. Projects grant modifiers and feats (`HasFeat`).

## 10. Expeditions

Code: `Game.Expeditions.cs`; data `WorldData.Locations` (17), `ContentRegistry.Stories` (102).

- `PlanExpedition(locId, squad, tier, objective, risk)` returns an `ExpPlan` (duration, supplies, enemy level, success estimate, warnings, blocker). `tier` 0–2 selects the short, medium or long duration from `LocDef.secs`.
- `SendExpedition(...)` with an objective from `ExpObjectives` (scavenge, specimens, intel, hunt) and a risk from `ExpRisks` (cautious, balanced, reckless). Squad of up to 4; slots `ExpeditionSlots()` (2 plus research).
- The outcome is resolved from the stored seed when the timer ends: hazards, encounters fought with the real battle engine, story beats, loot, finds and up to two decisions (`ResolveDecision`).
- `ClaimExpedition` banks the report; `Resend` repeats it. Regions are gated by `MapTier()` (feats `maptier2`–`maptier5`).

Signals: `notifydone`, DAVE `expedition_sent`, `expedition_back_good`, `expedition_back_bad`.

## 11. Combat

Code: `Core/Systems/Combat.cs` (`Battle`, `Fighter`, `BattleEvent`), `Game.Battles.cs`; data `Core/Data/Abilities.cs` (154 abilities, 21 statuses), `WorldData.Enemies` (35).

- `StartBattle(kind, arg, squad)` with kind `patrol`, `extinction`, `capture`, `breach` or `tutorial`. The pending battle is saved (`S.battle`) and `ResumeBattle` replays it from its seed.
- `Battle` is a deterministic turn engine: `Options`, `Targets`, `Act`, `AutoAct`, `Run`, `Retreat`. It emits `BattleEvent` records for the UI to animate. Round limit `maxRounds` (40).
- Elements: `AbilityData.Matchup` returns 1.4 (strong), 0.72 (weak) or 1. Crits: 8% base, × 1.6.
- `AutoResolve(doctrine)` (aggressive, defensive, balanced) and `FinishBattle` produce a `BattleOutcome`. Units reduced to zero are injured, never killed.
- Defence battles field rooms as structures (`StructureFighter`, `DefenceRooms`). Patrols need a Security Office (`CurrentPatrol`, `PatrolBlocker`).

## 12. Incidents

Code: `Game.Events.cs`; schema `Core/Data/EventDefs.cs`; content `Core/Data/Content/Events*.cs` (164 events).

- An `EventDef` is eligible when its day range, cooldown, `needs` and every `CastReq` can be satisfied. Selection weight is divided by `1 + timesSeen`.
- Online: roughly one per 12 minutes of play, never during the tutorial or a battle. Offline: one per 120 minutes away, at most 2. Never more than 6 pending.
- `ResolveIncident(incident, choiceIndex)`: optional cost, optional check (attribute + d10 against `dc`), then effects. `ChoiceBlocker`, `ChoiceOdds`, `DismissIncident`.
- Chains: `Fx.Chain` schedules a follow-up with the same cast (`ProcessChains`).
- Unresolved incidents expire after 36 hours with no penalty. Offline effects are clamped (resource loss ≤ 10% of stock, injuries ≤ 60 minutes, room damage ≤ 25, the Command Centre is never damaged).

## 13. Daily cycle

Code: `Game.Meta.cs`.

- **Survival day**: advances by one the first time the app is opened on a calendar date later than any date seen before (`S.day.maxDateKeySeen`). Missed days do not accumulate.
- **Objectives**: three per day from 22 definitions (`ObjectiveProgress`, `ObjectiveReady`, `ClaimObjective`), plus one or two "hot" locations with +50% loot.
- **Calendar**: 28 steps, one claim per day, never resets (`CalendarAvailable`, `ClaimCalendar`).
- **Weekly event**: one of 9, chosen by `Fmt.WeekKey`; applies modifiers all week and has a target (`WeeklyProgress`, `ClaimWeekly`).
- **Daily report**: `BuildDailyReport`, `DismissDailyReport`.

## 14. Extinction Events

Code: `Game.Extinction.cs`; data `WorldData.Extinctions` (8 authored: days 7, 14, 21, 28, 35, 49, 70, 105).

- Due every 7 survival days (`NextExtinctionDay`, `DaysToExtinction`, `ExtinctionDue`, `ExtinctionOverdue`). Other weeks are generated by `GenerateExtinction` from the save seed.
- The Director starts the fight (`StartBattle("extinction", ...)`); it is never fought while away. While overdue, production drops 10% and expeditions are blocked.
- Squad of 5 plus `slots.defence`, plus defence rooms. `ExtinctionIntel` gives a full roster only with DAVE's `forecast` module.
- Win: resources, an item, sometimes a specimen, +12 morale. Loss (standard): 25% of basic resources, 2–4 rooms damaged, −12 morale. Loss (hardcore): `EndRun`.

## 15. Factions and trade

`Rep`, `ChangeRep`, `RepName`, `TradePrice`, `TradeBlocker`, `DoTrade` in `Game.Meta.cs`. Three factions (`WorldData.Factions`: ai, aliens, humans). Trading needs a Communications Centre and reputation above −60; price factor is `1.25 − rep / 200`.

## 16. DAVE

Code: `Game.Dave.cs`; lines in `Core/Data/Content/DaveLines.cs` (66 contexts, 563 lines when counted).

- `Dave(context, key, value, ...)` picks a line and emits a `dave` signal, with a 3.5-second gap between ordinary lines. `DaveLine` returns one without emitting; `DaveLinePeek` is side-effect free.
- 11 modules (`MetaData.DaveModules`) bought with `BuyModule`: automation (`auto.collect`, `auto.assign`, `auto.repair`, `auto.research`), forecasting, and longer offline production.

## 17. Notifications

`PlannedNotifications(wallUtcMs, localNow)` in `Game.Notify.cs` returns up to six `PlannedNote`s (channels expeditions, lab, build, training, extinction, daily). It is pure, respects the per-channel settings and quiet hours (default 22:00–08:00), and schedules nothing sooner than two minutes ahead. Delivering them is the host's job (`IPlatform.ScheduleNotifications`), which is not implemented.

## 18. Tutorial

`Game.Tutorial.cs`. Twelve steps: `intro`, `repair`, `genelab`, `dig`, `contain`, `capture`, `mutate`, `reveal`, `exphq`, `expedition`, `claim`, `extinction`. `TutorialStep`, `TutorialDone`, `AckTutorial`, `SkipTutorial`. Timers run at 12% during the tutorial.

## 19. Achievements, records and score

`CheckAchievements` (31 definitions, each a stat threshold), `Score()`, `UpdateRecords`, `EndRun`, `Game.Restart` in `Game.Meta.cs`. Score is a weighted sum of days, Extinction wins, discoveries, research, rooms, levels and achievements, × 1.5 in hardcore. `S.records.assisted` is set once any rewarded advert has been used.

## 20. Monetisation hooks

`Game.Monet.cs`: `GrantProduct`, `RevokeProduct`, `ProductOwned`, `EquipTheme`, `CanShowInterstitial`, `NoteInterstitialShown`, `RewardedBlocker`, `RewardedDescription`, `GrantRewarded`, `RewardedLeftToday`. See `MONETISATION_AND_PRIVACY.md`.

## 21. Known gaps

See the "Known risks" section of `ECONOMY_AND_BALANCE.md` for data that is defined but not yet consumed by any system.
