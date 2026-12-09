# AREA 69 – Content Guide

How to add content without touching the systems. All content is C# data in `Assets/Area69/Core/Data`; there are no asset files to edit. After any change run:

```
dotnet build dotnet/Area69.Tools
dotnet dotnet/Area69.Tools/bin/Debug/net8.0/a69.dll content
dotnet dotnet/Area69.Tools/bin/Debug/net8.0/a69.dll play 14
```

`play` drives a scripted player through two weeks; an exception there usually means a bad id.

## 1. Current content

Output of `a69 content` on 9 December 2026:

| Type | Count | Type | Count |
|---|---|---|---|
| Rooms | 52 | Research projects | 57 |
| Species | 26 | Locations | 17 |
| Genes | 82 | Enemies | 35 |
| Catalysts | 13 | Authored Extinction Events | 8 |
| Synergies | 18 | Incidents (events) | 164 |
| Abilities | 154 | Expedition stories | 102 |
| Items | 39 | DAVE contexts / lines | 66 / 563 |
| Robots | 8 | Traits / classes | 32 / 14 |
| Achievements | 31 | | |

Also in the data (counted by hand from the tables): 22 daily objectives, 9 weekly events, 28 calendar steps, 11 DAVE modules, 12 room specialisations, 12 fears, 11 ambitions, 15 personas, 11 alien roles, 10 store products, 9 themes.

## 2. Rules for every id

The integrity rules below are what the code relies on. On 9 December 2026 the test folder (`Assets/Area69/Tests`) contains `SaveTests.cs`, `ClockTests.cs`, `SynthTests.cs`, `SimBot.cs` and `CoreTestKit.cs`; **there is no dedicated content-integrity test yet**, so treat this list as the checklist such a test must enforce.

- Ids are lower-case ASCII, unique within their table, and **permanent**: saves store them. Never rename or reuse one.
- Gene ids are unique across all slots (`GeneData.Get(id)` ignores the slot).
- Research ids must be `<branch>_<tier>`, for example `gen_3`. The helper `R(...)` parses the branch and tier from the id and throws on anything else.
- Every cross-reference must resolve: `unlock` → research id; `ability` → `AbilityData`; species `genes` → ten gene ids in `GeneData.Slots` order; catalyst targets → slot and gene; location `enemies`, `specimens`, `stock`; wave enemy ids; event `Fx` arguments (resource, stock, trait, persona, species, faction ids; chained event ids); objective and achievement `stat` keys.
- Removing content is destructive. `SaveSystem.Sanitise` silently deletes rooms, traits, skills, research, modules, objectives, trades and pending incidents whose definition no longer exists.
- Text placeholders use `{name}`. `Fmt.Fill` leaves an unknown placeholder in the text exactly as written, braces included, so a typo is visible to the player. Use only the placeholders listed in sections 10–12.
- Modifier keys are free-form strings. A key that no system reads does nothing and raises no error (several exist today; see `ECONOMY_AND_BALANCE.md`). Search `Core/Systems` for the key before relying on it.
- Write British English. Units never die in authored content: use `Fx.Hurt`, not removal.

## 3. Room

File `Core/Data/Rooms.cs`, list `RoomData.Rooms`, type `RoomDef`.

| Field | Meaning |
|---|---|
| `id`, `name`, `cat`, `desc` | Identity; `cat` groups the build menu |
| `w` | Width in cells (default 2) |
| `cost`, `buildSec` | Use `C("scrap", 70, "materials", 40)` |
| `unlock`, `cmd`, `max` | Research id, minimum Command Centre level, how many may exist |
| `slots`, `attr` | Staff slots at level 1 and the attribute that drives work |
| `prod`, `rate`, `eat`, `eatRate` | Output and input per minute at level 1 |
| `power` | Demand; negative is supply |
| `mods` | Global modifiers **per level**: `M("mutate.speed", 0.08f)` |
| `caps`, `pop`, `alienCap`, `robotCap`, `morale`, `security` | Per level |
| `func` | Gameplay flag looked up by systems (`mutate`, `research`, …). A new function needs code |
| `tags`, `likes`, `dislikes` | Adjacency: a neighbour whose tags match `likes` gives +10% |
| `specs` | Ids from `RoomData.Specs` offered at level 3 |
| `defence` | Structure id fielded in sieges (must be one `StructureFighter` knows) |

A room that only produces, stores or modifies needs no code. Add an entry to `SimBot.buildOrder` if the bot should build it.

## 4. Species

File `Core/Data/Species.cs`, list `SpeciesData.All`, type `SpeciesDef`.

Set `id`, `name`, `element` (RAD, MOIST, SPARK, MIND, FLESH, STEEL, VOID, ADMIN), `rarity` (0–4), base `hp`/`atk`/`def`/`spd`/`wits`, `ability`, `ability2` (learned at level 8), `contain` (containment difficulty), `group` (species in the same group breed naturally), `role`, `personas`, and `genes = Gn(body, skin, eyes, mouth, arms, legs, back, head, brain, core)`. `sig`, `hue`, `hue2` and `size` drive the art. `quirk` may use `{a}`.

A species is obtainable only if it appears in a location's `specimens` weights, an Extinction `specimen` reward, a calendar reward or an `Fx.Specimen`.

## 5. Gene, catalyst, synergy

File `Core/Data/Genes.cs`.

- **Gene**: `G(slot, id, name, dom, tier, ability, pro, con, mods...)` in `GeneData.Genes`. `dom` decides which allele of a pair is expressed; `tier` 0–3 (common to exotic). Mod keys read by `AlienStats`: `hp atk def spd int` (fractions), `gather research detect dig heal` (flat), `food`, `contain`, `power`, `instab`, `fly`, `radres toxres darkres aires`, `evade crit`.
- A gene can only appear if a species has it by default or a catalyst targets it.
- **Catalyst**: `Cat(id, name, kind, instab, dna, unlock, desc, K(craft cost...), slot, gene, weight, ...)` in `GeneData.Catalysts`. An empty craft cost means "found only"; list the id in a location's `stock`.
- **Synergy**: `new SynergyDef { id, name, desc, genes = new[] { ... }, ability, mods }` in `GeneData.Synergies`. All listed genes must be expressed together.

## 6. Ability and enemy

- **Ability** (`Core/Data/Abilities.cs`, `AbilityData.All`): `A(id, name, type, reach, target, power, cooldown, desc)` then chain `.St(status, chance, turns, value)`, `.Self(...)`, `.El(element)`, `.Sp(special)`, `.Hits(n)`, `.Pen(p)`, `.Sfx(id)`. `type`: attack, heal, shield, buff, debuff, summon, passive. `special` values are engine hooks in `Combat.cs`; an unknown one is ignored.
- **Enemy** (`Core/Data/World.cs`, `WorldData.Enemies`): `E(id, name, kind, element, hp, atk, def, spd, row, sig, hue, desc, abilities...)`. `kind`: robot, alien, human, beast, boss. Stats are for level 1 and scale 8.5% per level. Bosses use the object initialiser with `boss = true`.

## 7. Item, supply, robot

File `Core/Data/Items.cs`.

- **Item**: `I(id, name, slot, tier, unlock, craftSec, C(cost...), desc, mods...)`, optionally `.With(ability, reach)`. `slot`: weapon, armour, gadget, cyber, gear (aliens). `tier` 1–4 sets drop tables.
- **Supply**: `SupplyDef` in `ItemData.Supplies`. A new supply needs code to consume it.
- **Robot**: `RobotDef` in `ItemData.Robots`; `mods` are passive facility or expedition effects.

## 8. Research node

File `Core/Data/Research.cs`, list `ResearchData.All`.

`R("exp_3", "Long Range Patrols", 420, 9000, "exp_1", "description", "slots.exp", 1f).F("maptier3").Cmd(3)`

Arguments: id, name, data cost, base seconds, comma-separated prerequisites, description, then modifier pairs. `.F(...)` grants feats (checked with `HasFeat`), `.X(resource, amount)` adds an extra cost, `.Cmd(n)` requires a Command Centre level. Data cost is tripled for tier 2+ and the duration is multiplied by `researchTierTime[tier − 1]`. A new branch needs a row in `ResearchData.Branches`. Update the `research_all` achievement target when the count changes.

## 9. Expedition location and story beat

- **Location** (`WorldData.Locations`, `LocDef`): `tier` 1–5 (needs feat `maptier<N>` above 1), `faction`, `hazard` (rad, tox, dark, ai, open, void or empty), `danger` (base enemy level), `enemies`, `loot = W(resource, weight, ...)`, `specimens = W(species, weight, ...)`, `stock`, `secs` (three durations in seconds), `biome`, map position `x`, `y`.
- **Story beat** (`Core/Data/Content/ExpStories.cs`): `new ExpStoryDef(text, where, needs, effect)`.
  - `where`: a location `biome`, a faction id, or `"any"`.
  - `needs`: letters `h`, `a`, `r` for each placeholder used. Placeholders are `{h}`, `{a}`, `{r}` only; refer to units by name, never by pronoun.
  - `effect`: `none`, `loot+` (+15%), `loot-` (−10%), `xp` (+20%), `hurt`, `data`, `dna`, `morale`. `time+` is accepted but currently does nothing.

## 10. Incident (event)

Files `Core/Data/Content/Events*.cs`; each exposes `static readonly List<EventDef> All`. A new file must be added to `ContentRegistry.Events`.

```csharp
new EventDef("fac_reactor_fault", "A Less Reassuring Hum", "The {room} has swapped its hum… {h1} …")
{
    tone = "bad", weight = 10, cast = { Ev.Room("room", room: "reactor"), Ev.H("h1") },
    choices =
    {
        Ev.Check("Send {h1} in with a spanner", "h1", Attr.Tec, 11,
            "Success text.", Ev.Do(Fx.Xp("h1", 35), Fx.Morale(2)),
            "Failure text.", Ev.Do(Fx.Hurt("h1", 45), Fx.RoomDamage("room", 15))),
        Ev.Ch("Shut it down", "Result text.", Fx.RoomOff("room", 30)).Cost("materials", 120),
        Ev.Ch("It's probably fine", "Result text.", Fx.Chain("fac_reactor_fault_worse", 90)),
    },
},
```

### Event fields

`tone` (story, good, bad, weird), `weight` (default 10), `minDay`, `maxDay`, `cooldownHours` (default 72), `once`, `offline`, `online`, `chainOnly`, `needs`, `cast`, `choices`, `auto` (effects applied when it fires).

`needs` is a comma-separated list, all of which must hold: `room:<id>`, `feat:<id>`, `tech:<research id>`, `day:<n>`, `weekly:<id>`, and comparisons with `<` or `>` on `res:<id>`, `morale`, `pop`, `aliens`, `robots`, `day`, `power`, `depth` (for example `res:food<50`).

### Cast

| Helper | Binds |
|---|---|
| `Ev.H(role, trait, cls, room, notTrait)` | A human not on an expedition |
| `Ev.Keith(role = "keith")` | The human named Keith |
| `Ev.A(role, species, gene, persona)` | An idle alien |
| `Ev.R(role, model)` | An idle robot |
| `Ev.Room(role, room, tag)` | A finished room |

Each role binds a different unit; if any role cannot be bound the event is not eligible. A chained event inherits the cast, so it should declare the same roles.

### Choices and checks

- `Ev.Ch(label, text, fx...)` – plain choice. Chain `.Cost(resource, amount)` and `.Needs(needs)`.
- `Ev.Check(label, role, attr, dc, okText, Ev.Do(...), failText, Ev.Do(...))` – the role's attribute + d10 must reach `dc`. Role `"best"` uses the best human in the facility. Attributes run 1–12, so `dc` 8–14 is the useful range.

### Effects (`Fx`)

| Call | Effect |
|---|---|
| `Fx.Res(id, amount)` | Add or remove a resource (a stock id is also accepted) |
| `Fx.ResPct(id, fraction)` | Change by a fraction of the current stockpile |
| `Fx.Stock(id, n)` | Add stock items |
| `Fx.Morale(n)` | Every human's morale |
| `Fx.Mood(role, n)` | One human's morale or one alien's mood |
| `Fx.Xp(role, n)` | Experience, +15% per level of the unit |
| `Fx.Hurt(role, minutes)` / `Fx.Heal(role)` | Injure or fully heal |
| `Fx.Rel(roleA, roleB, n)` / `Fx.Romance(roleA, roleB)` | Relationship between two humans |
| `Fx.Trait(role, traitId)` / `Fx.Untrait(role, traitId)` | Add or remove a trait (five at most) |
| `Fx.AttrUp(role, Attr.X, n)` | Permanent attribute change (Keith's Intelligence never rises) |
| `Fx.RoomOff(role, minutes)` / `Fx.RoomDamage(role, pct)` | Room out of action or damaged |
| `Fx.Rep(faction, n)` | `ai`, `aliens` or `humans` |
| `Fx.Instab(role, n)` / `Fx.Gene(role)` / `Fx.Persona(role, id)` / `Fx.Breach(role)` | Alien effects |
| `Fx.Recruit()` / `Fx.Specimen(speciesId)` / `Fx.Item(rarity)` / `Fx.Clone(role)` | New arrivals (space permitting) |
| `Fx.Glitch(role, n)` | Robot malfunction meter |
| `Fx.Research(minutes)` | Speeds up (or, if negative, delays) the active project |
| `Fx.Stat(key, n)` | Bump a statistics counter |
| `Fx.Chain(eventId, delayMinutes)` | Schedule a follow-up with the same cast |
| `Fx.Memory(role, text)` | Add a line to a unit's history (placeholders allowed) |

Offline limits apply automatically: resource loss ≤ 10% of stock, injuries ≤ 60 minutes, `RoomOff` ≤ 30 minutes (Command Centre ≤ 10), `RoomDamage` ≤ 25.

### Placeholders

`{role}` (first name, alien or robot name, or room name), `{role.name}`, `{role.job}`, `{role.he}`, `{role.him}`, `{role.his}`, `{role.He}`, `{role.His}` (humans); `{role.species}` (aliens); `{role.model}` (robots); `{facility}`, `{day}`, `{dave}`.

## 11. DAVE line or context

File `Core/Data/Content/DaveLines.cs`, dictionary `DaveLines.Lines` (context → lines).

- Add a line to an existing context freely. The comment above each group lists its placeholders; `{facility}`, `{day}`, `{dave}` and `{director}` always work.
- A new context needs one call in code: `Dave("my_context", "key", value)`.
- `notify_*` contexts are notification bodies: describe something that has finished, with no urgency.
- Contexts `dig_done`, `level_up_alien`, `incident`, `calendar` and `ad_offer` have lines but nothing in `Core` triggers them yet.

## 12. Objective, weekly, calendar, achievement

File `Core/Data/Meta.cs`.

- **Objective**: `O(id, text, stat, target, needs, stock, reward pairs...)`. Progress is the increase in `stat` since the day began.
- **Weekly**: `new WeeklyDef { id, name, desc, stat, target, stock, mods, reward }`; `mods` apply all week.
- **Calendar**: `Cal(line, stock, stockN, special, resource pairs...)`; `special` is empty, `item:<rarity>` or `specimen:<rarity>`.
- **Achievement**: `Ac(id, name, stat, target, vouchers, desc)`.

Stat keys come from `AddStat(...)` calls in `Core/Systems` (for example `exp.done`, `mutations`, `battles.won`, `produced.<resource>`) plus derived keys refreshed in `Game.Meta.cs` (`genes.known`, `species.known`, `hybrids.known`, `synergies.known`, `rooms`, `population`, `robots`, `keith.level`, `day`). A misspelt key simply never progresses.

## 13. Extinction Event

`WorldData.Extinctions` in `Core/Data/World.cs`:

```csharp
new ExtinctionDef { day = 14, name = "The Welcome Party", level = 8, faction = "aliens", modifier = "",
    intro = "…", waves = { new WaveDef("grunt", "grunt", "grunt"), new WaveDef("officer", "zapper") },
    reward = Rw("dna", 150, "vouchers", 500), specimen = "screamer" },
```

`day` must be a multiple of 7. `modifier`: `sabotage`, `tunnels`, `airraid`, `regenerate`, `blackout`, `swarm` or empty. Days without an authored entry are generated. Check the result with `a69 fight`.

## 14. What needs code

A new resource, room `func`, ability `special`, status, siege modifier, supply, `Fx` op, cast kind or tutorial step needs a change in `Core/Systems`. Any new saved field must follow the rules in `SAVE_SYSTEM.md`.
