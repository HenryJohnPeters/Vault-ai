# AREA 69 – Save System

Code: `Assets/Area69/Core/Save/SaveSystem.cs` (format, integrity, migration, repair), `Core/Model/State.cs` (what is saved), `Core/Util/Json.cs` (serialiser). Tests: `Assets/Area69/Tests/SaveTests.cs` (format, fallback, repair) and `ClockTests.cs` (clock and offline rules).

The game is fully offline. A save is local text written through `ISaveStore` (`Read`, `Write`, `Delete` by key). Tests use `MemorySaveStore`. A file-backed store, `FileSaveStore` (`Assets/Area69/Unity/Logic/FileSaveStore.cs`), was being added while this was written (9 December 2026): one file per key, written to `name.tmp`, flushed, then renamed over the old file. The rest of the Unity host (the component that owns the store and decides when to save) does not exist yet.

## 1. What is saved

One `GameState` object: the whole simulation, settings, purchases (`MonetState`) and lifetime records. `Game` holds no other persistent state; `new Game(state)` resumes exactly where the state left off, including the random stream (`S.rng`).

Serialisation is a reflection mapper over **public fields**: `bool`, `int`, `uint`, `long`, `float`, `double`, `string`, enums (by name), `List<T>`, arrays, dictionaries keyed by string or int, and nested classes with a public parameterless constructor. Unknown JSON members are ignored; missing members keep the field's default.

## 2. On-disk format

One header line, a line feed, then the JSON payload:

```
A69SAVE 1 <stateVersion> <sequence> <savedUtcMs> <checksum> <length>\n
{ ...JSON... }
```

| Field | Meaning |
|---|---|
| `A69SAVE` | Magic (`SaveSystem.Magic`) |
| `1` | File format version (`SaveSystem.FormatVersion`) |
| `stateVersion` | `GameState.version` when written |
| `sequence` | Increases by one on every save of the slot |
| `savedUtcMs` | Wall clock at save, milliseconds since the Unix epoch |
| `checksum` | FNV-1a 64-bit of the payload, 16 lower-case hex digits |
| `length` | Payload length in UTF-16 code units (characters), not bytes |

`Fnv64` hashes each UTF-16 code unit as two bytes, low byte first, so the checksum is independent of the file's text encoding. `Encode(state, sequence, savedUtcMs)` produces the text.

A file is rejected when: it is empty; it has no header line; the magic or any number is wrong; the payload length differs (truncation); the checksum differs; the format version is newer than this build; or the JSON does not parse.

## 3. Slots, alternation and backup

For a slot name `s` the store holds three keys: `s_a`, `s_b`, `s_backup`.

`SaveSystem.Save(store, slot, state, wallUtcMs)`:

1. Reads the header sequence of `a` and `b` (an unreadable copy counts as −1).
2. Writes the new save, with sequence `max + 1`, over whichever copy is older or unreadable (`a` when tied).
3. Rewrites `backup` with the same text when there is no readable backup, when the backup is at least 20 hours old, or when the wall clock is earlier than the backup's timestamp.

An interrupted write can therefore only damage the older of the two live copies.

**When to save** is the host's decision. The simulation asks for one by emitting a `save` signal (after absences, battles, purchases, rewards, resolved incidents and similar). The host should also save on pause and on quit.

## 4. Loading and fallback order

`SaveSystem.Load(store, slot)` never throws.

1. Read and decode `a`, `b` and `backup`. Each failure is recorded in `LoadResult.problems`.
2. Use the readable copy of `a` or `b` with the higher sequence.
3. If neither is readable, use `backup`.
4. If nothing is readable, `LoadResult.state` is `null`.

| `LoadResult` field | Meaning |
|---|---|
| `state` | The loaded state, already migrated and sanitised |
| `source` | `a`, `b`, `backup` or empty |
| `recovered` | The newest copy was lost and an older one was used; tell the player |
| `fromNewerVersion` | The state was written by a newer build |
| `problems` | One line per unreadable copy |

`fromNewerVersion` is only a flag. `Save` does not check it, so the host must decide whether to refuse to overwrite a newer save. A file with a newer *file format* is not loaded at all and is reported in `problems`.

`DeleteSlot` removes all three copies; `SlotExists` reports whether any exists.

## 5. Versioning and migration

`GameState.CurrentVersion` is 1. There are no migration steps yet.

Rules (from the header of `State.cs`):

- **Only add fields.** Never rename or remove one, and never change its type.
- Give every new field a default that is correct for old saves. Most additions need nothing else: `GameState.xpFrac` was added after version 1 this way, with no version bump.
- Bump `CurrentVersion` and add a step **only when the meaning of existing data changes**.

Writing a migration:

1. Increase `GameState.CurrentVersion` (for example to 2).
2. In `SaveSystem.Migrate`, add a step before the final line:
   ```csharp
   if (s.version == 1) { /* convert old data in place */ s.version = 2; }
   ```
3. Steps run in order, one version at a time, **before** `Sanitise`. They must cope with null collections and partially filled objects.
4. Add a test beside `OlderOrMissingVersion_IsMigrated_Up` in `SaveTests.cs` that decodes a version-1 payload and checks the result.

`FormatVersion` changes only if the header or checksum scheme changes.

## 6. Sanitise

`SaveSystem.Sanitise(state)` runs on every decode. It is idempotent and does nothing to a healthy state. It:

- creates any missing collection or sub-object;
- replaces NaN, infinite or negative resource amounts with 0 and clamps levels, attributes (1–12), morale, health and instability to their legal ranges;
- removes rooms, traits, skills, research, DAVE modules, objectives, trades and chained events whose definition no longer exists, and files unresolved incidents for deleted events as resolved;
- gives a fresh id to any unit, item, job, expedition or incident whose id is missing or duplicated (nothing is deleted for a clash);
- repairs dangling references (room occupants, equipped items and their owners, partners, mentors, relationship keys, battle squads) and makes every `busy` marker agree with the job or outbound expedition that holds the unit;
- returns a room marked as building or upgrading to active when no job is working on it;
- resets an unknown mode to `standard`, an empty facility name to "AREA 69", and a tutorial index beyond the last step.

Consequence: deleting content from the data tables deletes it from players' saves on next load.

## 7. Offline catch-up

On the first `Tick` after loading, the simulation sees the wall-clock gap since `S.lastWallUtc`:

- a gap of five minutes or more is an absence; production is simulated in 60-second steps for at most `OfflineCapHours()` (10 hours by default; DAVE modules extend it);
- beyond the cap only timers advance, so builds, research, training and expeditions still finish;
- at most two incidents and one containment breach occur, with clamped effects; Extinction Events are never fought;
- the summary is stored in `S.away` and a `save` signal is emitted.

Loading itself does not advance the game (`Loading_DoesNotAdvanceTheGame`), and saving then loading at any moment does not change later outcomes (`SaveAndLoad_AtAnyMoment_DoesNotChangeTheFuture`).

## 8. Clock handling

| Mechanism | Where | Effect |
|---|---|---|
| Monotonic game clock | `Tick` in `Game.cs` | `S.clock` only moves forward. A backwards wall-clock step adds zero time; steps larger than 120 s are counted in `S.clockRollbacks` |
| Jump clamp | `maxJumpDays` | A single step is limited to 60 days |
| Production cap | `OfflineCapHours()` | A forward jump yields at most the offline cap of production |
| Date-key guard | `EnsureDaily` in `Game.Meta.cs` | The survival day advances only for a local date later than `S.day.maxDateKeySeen`. Winding the date back and forward again gains nothing |
| Daily resets | `EnsureDaily` | Objectives and advert caps reset only on a date not earlier than the latest seen |
| Backup guard | `Save` | A wall clock earlier than the backup's timestamp refreshes the backup rather than leaving a "future" one in place |

All timers are stored on `S.clock`, not on wall time.

## 9. Limits of local anti-tamper

This section is deliberately blunt.

- **The game is fully offline.** Saves, purchases mirrored in the save, records and scores all live on the player's device. There is no server and no account.
- **The checksum detects corruption, not tampering.** FNV-1a is not a signature: there is no secret. Anyone who edits the JSON can recompute the checksum with the algorithm above.
- **Clock manipulation is mitigated, not prevented.** The date-key guard stops winding the date back and forward again from advancing the survival day or resetting daily objectives and advert caps. It does not stop the same trick for timers and production: a backwards step adds no time but becomes the new reference, so moving the clock forward again counts as an absence (every due timer completes, and production is paid up to the offline cap). This is deliberate: refusing to accept the earlier time would freeze the game for an honest player whose clock is corrected backwards (`ClockTests.WindingBack_NeverRewindsTheGameClock_OrGrantsTime`). Nor do the guards stop a player who simply moves the date forward and keeps it there: each new date advances the survival day, resets daily objectives and advert caps, and completes every timer. Conversely, a device that once reported a date in the future stalls survival days and daily resets until that date really arrives.
- **Entitlements in the save are a mirror.** The store is the authority; the host must reconcile on launch with `GrantProduct` and `RevokeProduct`. A hand-edited save can claim a cosmetic.
- **`S.clockRollbacks` and `records.assisted` are diagnostics**, not enforcement. They can be edited like anything else.
- **Scores are for fun.** `Score()` is computed on the device from the save. If leaderboards are ever added, results would need server-side validation (for example replaying from a seed and an action log, or at minimum plausibility checks). Nothing in this repository does that.
- **Nothing here is cheat-proof**, and no part of the game should be described as such.

What the system does guarantee: a crash, a dead battery or a corrupted file costs the player at most the progress since the previous save, and a damaged save never crashes the game.
