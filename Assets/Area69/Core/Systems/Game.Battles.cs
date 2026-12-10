using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>What a finished battle did to the game – shown on the result screen.</summary>
    public sealed class BattleOutcome
    {
        public string kind = "", title = "", headline = "";
        public bool won, retreated;
        /// <summary>The fight ran out of rounds with both sides still standing: a stalemate, neither a win nor a retreat.</summary>
        public bool timedOut;
        public List<string> lines = new List<string>();
        public Dictionary<string, double> loot = new Dictionary<string, double>();
        public Dictionary<string, int> stock = new Dictionary<string, int>();
        public Dictionary<string, int> xp = new Dictionary<string, int>();
        public List<string> injured = new List<string>();
        public List<string> levelled = new List<string>();
        public int capturedAlienId = -1;
        public string itemName = "", mvp = "";
        public int rounds;
    }

    public sealed class PatrolInfo
    {
        public string faction = "ai", title = "", desc = "";
        public int level = 1;
        public List<string> enemies = new List<string>();
        public Dictionary<string, double> reward = new Dictionary<string, double>();
    }

    public sealed partial class Game
    {
        /// <summary>The battle currently on screen (not persisted; rebuilt from S.battle after a restart).</summary>
        public Battle ActiveBattle;
        public BattleOutcome LastOutcome;

        // ------------------------------------------------------------------ fighters

        public Fighter ToFighter(string unitRef)
        {
            var st = StatsOf(unitRef);
            var f = new Fighter
            {
                refId = unitRef, name = UnitName(unitRef), kind = st.kind, element = st.element, side = 0, row = st.row, level = st.level,
                maxHp = Math.Max(10, st.hp), atk = st.atk, def = st.def, spd = st.spd, wits = st.wits, healPow = st.healPow,
                crit = B.critChance + st.Get("crit"), evade = Math.Max(0, st.Get("evade")), pen = st.Get("pen"),
            };
            f.abilities.AddRange(st.abilities);
            foreach (var kv in st.d) f.mods.Add(kv.Key, kv.Value);
            var h = HumanRef(unitRef);
            if (h != null) { f.defId = h.cls; f.fear = h.fear; f.name = First(h.name); f.hp = f.maxHp * Math.Max(0.3f, h.hp / 100f); }
            var a = AlienRef(unitRef);
            if (a != null)
            {
                f.defId = a.species; f.flying = st.Get("fly") > 0; f.hp = f.maxHp * Math.Max(0.3f, a.hp / 100f);
                foreach (var kv in a.genome.slots) f.mods.Add("gene." + kv.Value.a, 1f);
            }
            var r = RobotRef(unitRef);
            if (r != null) { f.defId = r.model; f.hp = f.maxHp * Math.Max(0.3f, r.hp / 100f); var rd = ItemData.Robot(r.model); f.flying = rd != null && (rd.role == "security" || rd.role == "scav" || rd.role == "recon"); }
            return f;
        }

        /// <summary>An opponent built from an enemy definition. Read-only: building one for a preview does not mark it
        /// as met (see <see cref="NoteEnemiesMet"/>, which the real encounters call).</summary>
        public Fighter EnemyFighter(string enemyId, int level)
        {
            var d = WorldData.Enemy(enemyId);
            if (d == null) return null;
            level = Math.Max(1, level);
            float L = (1f + B.levelStatGrowth * (level - 1)) * B.expEnemyScale;
            var f = new Fighter
            {
                defId = d.id, name = d.name, kind = d.kind == "boss" ? (d.element == "STEEL" ? "robot" : "beast") : d.kind, element = d.element, side = 1, row = d.row, level = level,
                maxHp = d.hp * L, atk = d.atk * L, def = d.def * L, spd = d.spd * (1f + 0.02f * (level - 1)),
                crit = 0.05f, boss = d.boss, flying = d.flying || d.id == "saucer" || d.id == "probe" || d.id == "secbot",
            };
            f.healPow = (8f + d.atk * 0.5f) * L;
            f.hp = f.maxHp;
            f.abilities.AddRange(d.abilities);
            if (f.abilities.Count == 0) f.abilities.Add("strike");
            return f;
        }

        /// <summary>Files every hostile on the field of a real fight in the codex (the only place they are marked as seen).</summary>
        void NoteEnemiesMet(Battle b)
        {
            if (b == null) return;
            for (int i = 0; i < b.units.Count; i++)
            {
                var f = b.units[i];
                if (f.side != 1 || f.summoned || WorldData.Enemy(f.defId) == null) continue;
                if (!S.codex.seenEnemies.Contains(f.defId)) S.codex.seenEnemies.Add(f.defId);
            }
        }

        /// <summary>A wild specimen as an opponent (capture fights and recaptures).</summary>
        public Fighter SpeciesFighter(string speciesId, int level, float scale = 1f)
        {
            var sp = SpeciesData.Get(speciesId);
            if (sp == null) return null;
            float L = (1f + B.levelStatGrowth * (Math.Max(1, level) - 1)) * scale;
            var f = new Fighter
            {
                defId = sp.id, name = "Wild " + LastWord(sp.name), kind = "alien", element = sp.element, side = 1, row = 0, level = level,
                maxHp = sp.hp * L * 1.5f, atk = sp.atk * L, def = sp.def * L, spd = sp.spd * (1f + 0.02f * (level - 1)), crit = 0.05f,
            };
            f.healPow = (8f + sp.wits) * L;
            f.hp = f.maxHp;
            f.abilities.Add("strike");
            if (sp.ability != "") f.abilities.Add(sp.ability);
            if (level >= 8 && sp.ability2 != "") f.abilities.Add(sp.ability2);
            return f;
        }

        static readonly Dictionary<string, object[]> structureTable = new Dictionary<string, object[]>
        {
            //                name                     hp   atk def spd row abilities
            { "guardpost", new object[] { "Guard Post", 110, 12, 12, 9, 1, new[] { "shoot", "alarm" } } },
            { "dronebay", new object[] { "Drone Bay", 90, 13, 8, 14, 1, new[] { "dronestrike", "scan" } } },
            { "ecm", new object[] { "ECM Array", 70, 8, 8, 12, 1, new[] { "zapbasic", "jam" } } },
            { "barricade", new object[] { "Checkpoint Barricade", 210, 6, 22, 3, 0, new[] { "strike", "holdline" } } },
            { "turret", new object[] { "Turret", 100, 17, 12, 11, 1, new[] { "turretfire" } } },
            { "laser", new object[] { "Laser Barrier", 85, 16, 10, 13, 0, new[] { "lasergrid" } } },
            { "shield", new object[] { "Shield Generator", 95, 6, 10, 10, 1, new[] { "zapbasic", "projectshield" } } },
            { "traps", new object[] { "Trap Corridor", 60, 15, 6, 16, 0, new[] { "springtrap" } } },
        };

        public Fighter StructureFighter(Room room)
        {
            var def = RoomData.Get(room.def);
            object[] row;
            if (def == null || def.defence == "" || !structureTable.TryGetValue(def.defence, out row)) return null;
            float scale = (1f + 0.45f * (room.level - 1)) * (1f + 0.25f * (CommandLevel - 1)) * (1f + Mod("defence.struct"));
            if (def.power > 0) scale *= 0.5f + 0.5f * PowerFactor();        // defences need electricity
            var f = new Fighter
            {
                defId = def.defence, name = (string)row[0], kind = "structure", element = def.defence == "laser" || def.defence == "ecm" ? "SPARK" : "STEEL", side = 0, row = (int)row[5], level = room.level,
                maxHp = (int)row[1] * scale, atk = (int)row[2] * scale, def = (int)row[3] * scale, spd = (int)row[4], crit = 0.05f, structure = true,
            };
            f.healPow = 14f * scale;
            f.hp = f.maxHp;
            f.abilities.AddRange((string[])row[6]);
            f.mods.Add("ismachine", 1f);
            return f;
        }

        /// <summary>Running defence structures, strongest first.</summary>
        public List<Room> DefenceRooms(int max = 4)
        {
            var list = new List<Room>();
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def != null && def.defence != "" && RoomRunning(room)) list.Add(room);
            }
            list.Sort((a, b) => b.level != a.level ? b.level.CompareTo(a.level) : a.id.CompareTo(b.id));
            // Prefer variety: one of each kind before doubling up.
            var picked = new List<Room>(); var kinds = new List<string>();
            for (int pass = 0; pass < 2 && picked.Count < max; pass++)
                for (int i = 0; i < list.Count && picked.Count < max; i++)
                {
                    if (picked.Contains(list[i])) continue;
                    if (pass == 0 && kinds.Contains(list[i].def)) continue;
                    picked.Add(list[i]); kinds.Add(list[i].def);
                }
            return picked;
        }

        // ------------------------------------------------------------------ squads

        public int SquadMax(string kind)
        {
            if (kind == "extinction") return B.defenceSquadMax + (int)Mod("slots.defence");
            return B.squadMax;
        }

        /// <summary>The strongest available units, for one-tap squad selection.</summary>
        public List<string> BestSquad(int max, bool includeRobots = true) { return BestSquad(max, includeRobots, false); }

        /// <summary>With countFighting, units committed to the pending battle still count: the strength of the
        /// facility does not change because some of it is busy defending it.</summary>
        List<string> BestSquad(int max, bool includeRobots, bool countFighting)
        {
            var all = new List<string>();
            for (int i = 0; i < S.humans.Count; i++) { string r = Ref(S.humans[i]); if (UnitReady(r) || (countFighting && UnitFit(r))) all.Add(r); }
            for (int i = 0; i < S.aliens.Count; i++) { string r = Ref(S.aliens[i]); if (UnitReady(r) || (countFighting && UnitFit(r))) all.Add(r); }
            if (includeRobots) for (int i = 0; i < S.robots.Count; i++) { string r = Ref(S.robots[i]); if (UnitReady(r) || (countFighting && UnitFit(r))) all.Add(r); }
            all.Sort((x, y) => StatsOf(y).Power.CompareTo(StatsOf(x).Power));
            if (all.Count > max) all.RemoveRange(max, all.Count - max);
            return all;
        }

        public float SquadPower(List<string> squad)
        {
            float p = 0;
            for (int i = 0; i < squad.Count; i++) p += StatsOf(squad[i]).Power;
            return p;
        }

        void ApplySquadAuras(Battle b)
        {
            float alienBuff = 0, robotBuff = 0, squadBuff = 0, mark = 0;
            var mine = b.Side(0);
            for (int i = 0; i < mine.Count; i++)
            {
                alienBuff = Math.Max(alienBuff, mine[i].mods.Get("alienbuff"));
                robotBuff = Math.Max(robotBuff, mine[i].mods.Get("robotbuff"));
                squadBuff = Math.Max(squadBuff, mine[i].mods.Get("squadbuff"));
                mark = Math.Max(mark, mine[i].mods.Get("markbonus"));
            }
            for (int i = 0; i < mine.Count; i++)
            {
                var f = mine[i];
                if (f.structure) continue;
                float m = 1f + squadBuff + (f.kind == "alien" ? alienBuff : 0f) + (f.kind == "robot" ? robotBuff : 0f);
                if (b.kind == "extinction") f.def *= 1f + Mod("defence.cover");
                if (m == 1f) continue;
                f.maxHp *= m; f.hp *= m; f.atk *= m; f.def *= m;
            }
            b.sideMods[0].Add("atk", Mod("combat.atk"));
            b.sideMods[0].Add("vsalien", Mod("combat.vsalien"));
            b.sideMods[0].Add("hack", Mod("combat.hack"));
            b.sideMods[0].Add("markbonus", mark);
            b.sideMods[0].Add("turretdouble", Mod("turretdouble"));
        }

        // ------------------------------------------------------------------ patrols

        public bool PatrolsUnlocked() { return HasRoom("security"); }

        public PatrolInfo CurrentPatrol()
        {
            int n = (int)Stat("patrols.fought");
            var rng = new Rng(Rng.Mix(S.seed, (uint)(n * 7919 + 1234)));
            var p = new PatrolInfo();
            int avg = 1, cnt = 0;
            var best = BestSquad(4, true, true);
            for (int i = 0; i < best.Count; i++) { avg += UnitLevel(best[i]); cnt++; }
            p.level = Math.Max(1, (int)Math.Round((cnt > 0 ? (avg - 1) / (float)cnt : 1) * 0.9f) + S.day.survivalDay / 12 + (int)Mod("enemy.level"));
            string[] factions = { "ai", "wild", "aliens", "humans" };
            p.faction = factions[rng.Range(0, S.day.survivalDay < 5 ? 2 : factions.Length)];
            string[] pool;
            switch (p.faction)
            {
                case "ai": pool = p.level < 6 ? new[] { "toasterfoe", "hoover", "trolley", "lawnbot" } : (p.level < 14 ? new[] { "secbot", "subbot", "lawnbot", "fridge", "hunter" } : new[] { "hunter", "optimiser", "warbot", "secbot" }); p.title = "OPTIMA Patrol"; p.desc = "A cluster of hostile machines is sweeping the car park above."; break;
                case "aliens": pool = p.level < 10 ? new[] { "grunt", "grunt", "zapper", "probe" } : new[] { "grunt", "zapper", "officer", "saucer" }; p.title = "Vrell Scouting Party"; p.desc = "Concordat scouts are poking about near the lift head."; break;
                case "humans": pool = p.level < 8 ? new[] { "raider", "raider", "pensioner" } : new[] { "raider", "rival", "cultist" }; p.title = "Unfriendly Visitors"; p.desc = "Armed strangers are trying the front door, and it isn't the post."; break;
                default: pool = p.level < 6 ? new[] { "glowrat", "glowrat", "corgi" } : (p.level < 14 ? new[] { "corgi", "bogthing", "cybermutant", "glowrat" } : new[] { "cybermutant", "wyrmling", "moleman", "bogthing" }); p.title = "Something In The Vents"; p.desc = "Wildlife has got in. Large, glowing wildlife."; break;
            }
            int count = Math.Max(2, Math.Min(4, 2 + rng.Range(0, 2) + (p.level > 6 ? 1 : 0)));
            for (int i = 0; i < count; i++) p.enemies.Add(pool[rng.Range(0, pool.Length)]);
            p.reward["scrap"] = 40 + p.level * 14;
            p.reward["vouchers"] = 60 + p.level * 20;
            p.reward["ammo"] = 3 + p.level / 2;
            if (p.faction == "ai") p.reward["circuits"] = 2 + p.level / 2;
            if (p.faction == "aliens") p.reward["dna"] = 12 + p.level * 4;
            if (p.faction == "wild") p.reward["biomass"] = 25 + p.level * 6;
            if (p.faction == "humans") p.reward["food"] = 40 + p.level * 8;
            return p;
        }

        public string PatrolBlocker()
        {
            if (!PatrolsUnlocked()) return "Build a Security Office.";
            if (OnCooldown("patrol")) return "The perimeter is quiet. Next sweep in " + Fmt.Time(CooldownLeft("patrol")) + ".";
            return null;
        }

        // ------------------------------------------------------------------ starting, resuming, finishing

        public string SquadBlocker(List<string> squad, string kind)
        {
            if (squad == null || squad.Count == 0) return "Choose at least one unit.";
            if (squad.Count > SquadMax(kind)) return "Too many units.";
            for (int i = 0; i < squad.Count; i++) if (!UnitReady(squad[i])) return UnitName(squad[i]) + " isn't available.";
            return null;
        }

        /// <summary>Starts a battle. kinds: patrol | extinction | capture (arg "expId:decisionIdx") | breach (arg alien id) | tutorial.</summary>
        public Battle StartBattle(string kind, string arg, List<string> squad)
        {
            // One battle at a time: starting another must never quietly discard one that is still pending
            // (an Extinction Event in particular cannot be dodged by starting a patrol instead).
            string why = S.battle != null ? "Finish the current battle first." : SquadBlocker(squad, kind);
            if (why == null && kind == "patrol") why = PatrolBlocker();
            if (why == null && kind == "extinction" && !ExtinctionDue()) why = "There's nothing to defend against. Yet.";
            if (why != null) { Toast(why, "bad"); return null; }
            // The pending record does not exist while the fight is being put together, so that the squad still
            // counts as available to everything BuildBattle asks.
            var pb = new PendingBattle { kind = kind, arg = arg ?? "", seed = R.NextU(), squad = new List<string>(squad), started = S.clock };
            var b = BuildBattle(pb);
            if (b == null) return null;
            // Both sides are written down as they stand now, and the engine journals every input into the saved
            // record: a fight interrupted by the app closing is replayed to the same position (ResumeBattle).
            pb.setup = b.Snapshot();
            b.journal = pb.journal;
            S.battle = pb;
            ActiveBattle = b;
            b.Begin();
            NoteEnemiesMet(b);
            Touch();
            Emit("music", kind == "extinction" ? "boss" : "battle");
            return b;
        }

        /// <summary>
        /// The battle that is pending, rebuilt after an app restart. The fighters come from the snapshot taken when
        /// the fight began (not from the facility as it is now, which may have healed or levelled since) and the
        /// player's recorded inputs are replayed, so the fight continues from exactly where it was left: same round,
        /// same health, same unit waiting for orders. A save from before fights were journalled, or one whose record
        /// cannot be read, falls back on a fresh fight from round one against the same seed.
        /// </summary>
        public Battle ResumeBattle()
        {
            var pb = S.battle;
            if (pb == null) return null;
            if (ActiveBattle != null) return ActiveBattle;
            if (pb.journal == null) pb.journal = new BattleJournal();
            if (pb.journal.inputs == null) pb.journal.inputs = new List<string>();
            Battle b = null;
            bool squadIntact = true;
            for (int i = 0; i < pb.squad.Count; i++) if (!UnitExists(pb.squad[i])) squadIntact = false;
            if (squadIntact && pb.setup != null && pb.setup.Count > 0)
            {
                b = Battle.Restore(pb.seed, pb.setup);
                if (b != null && !SameSquad(b, pb.squad)) b = null;
                if (b != null)
                {
                    b.Begin();
                    if (!b.Replay(pb.journal)) b = null;
                }
            }
            if (b == null)
            {
                for (int i = pb.squad.Count - 1; i >= 0; i--) if (!UnitExists(pb.squad[i])) pb.squad.RemoveAt(i);
                if (pb.squad.Count == 0) { S.battle = null; Touch(); return null; }
                S.battle = null;                    // as in StartBattle: the squad counts as available while the fight is built
                b = BuildBattle(pb);
                if (b == null) { Touch(); return null; }
                pb.setup = b.Snapshot();
                pb.journal = new BattleJournal();
                b.journal = pb.journal;
                S.battle = pb;
                b.Begin();
            }
            b.doctrine = NormalDoctrine(pb.doctrine);
            NoteEnemiesMet(b);
            ActiveBattle = b;
            return b;
        }

        static bool SameSquad(Battle b, List<string> squad)
        {
            int n = 0;
            for (int i = 0; i < b.units.Count; i++)
            {
                var f = b.units[i];
                if (f.side != 0 || f.refId == "") continue;
                if (!squad.Contains(f.refId)) return false;
                n++;
            }
            return n == squad.Count;
        }

        static string NormalDoctrine(string d) { return d == "aggressive" || d == "defensive" ? d : "balanced"; }

        /// <summary>Whether a unit is committed to the battle that is pending (it is then not available for anything else).</summary>
        public bool InFight(string unitRef) { return S.battle != null && S.battle.squad != null && S.battle.squad.Contains(unitRef); }

        /// <summary>The AUTO switch of the pending battle: whether the squad is fighting on its own judgement. Saved with the fight.</summary>
        public bool BattleAuto { get { return S.battle != null && S.battle.auto; } }

        public void SetBattleAuto(bool on)
        {
            if (S.battle == null || S.battle.auto == on) return;
            S.battle.auto = on;
            Touch();
        }

        /// <summary>How units left to themselves behave in the pending battle (aggressive | balanced | defensive). Saved with the fight.</summary>
        public string BattleDoctrine { get { return S.battle != null ? NormalDoctrine(S.battle.doctrine) : "balanced"; } }

        public void SetBattleDoctrine(string doctrine)
        {
            if (S.battle == null) return;
            S.battle.doctrine = NormalDoctrine(doctrine);
            if (ActiveBattle != null) ActiveBattle.doctrine = S.battle.doctrine;
            Touch();
        }

        Battle BuildBattle(PendingBattle pb)
        {
            var b = new Battle(pb.seed) { kind = pb.kind };
            for (int i = 0; i < pb.squad.Count; i++) b.Add(ToFighter(pb.squad[i]));
            var first = new List<Fighter>();
            switch (pb.kind)
            {
                case "patrol":
                {
                    var p = CurrentPatrol();
                    b.title = p.title;
                    for (int i = 0; i < p.enemies.Count; i++) { var e = EnemyFighter(p.enemies[i], p.level); if (e != null) first.Add(e); }
                    break;
                }
                case "tutorial":
                {
                    b.title = "Something In The Vents";
                    var g = SpeciesFighter("goblin", 1, 0.8f);
                    g.name = "The Wi-Fi Goblin";
                    first.Add(g);
                    break;
                }
                case "breach":
                {
                    var a = AlienById(ParseInt(pb.arg));
                    if (a == null) return null;
                    b.title = "Recapture: " + a.name;
                    var st = AlienStats(a);
                    var e = new Fighter
                    {
                        defId = a.species, name = a.name, kind = "alien", element = st.element, side = 1, row = 0, level = a.level,
                        maxHp = st.hp * 1.6f, atk = st.atk * 0.8f, def = st.def, spd = st.spd, crit = 0.05f, healPow = st.healPow,
                    };
                    e.hp = e.maxHp;
                    e.abilities.AddRange(st.abilities);
                    first.Add(e);
                    break;
                }
                case "capture":
                {
                    var ed = FindDecision(pb.arg);
                    if (ed == null) return null;
                    var sp = SpeciesData.Get(ed.arg);
                    if (sp == null) return null;
                    int lvl = DecisionLevel(pb.arg);
                    b.title = "Capture: " + sp.name;
                    {
                        // The fight happens where the squad found it, hazards and all.
                        var parts = (pb.arg ?? "").Split(':');
                        var ex = parts.Length > 0 ? ExpeditionById(ParseInt(parts[0])) : null;
                        var where = ex != null ? WorldData.Loc(ex.loc) : null;
                        if (where != null) b.hazard = where.hazard;
                    }
                    var e = SpeciesFighter(sp.id, lvl, 1f + sp.rarity * 0.12f);
                    first.Add(e);
                    break;
                }
                case "extinction":
                {
                    var ext = NextExtinction();
                    b.title = ext.name; b.modifier = ext.modifier;
                    int lvl = ExtinctionThreatLevel();
                    for (int w = 0; w < ext.waves.Count; w++)
                    {
                        var list = new List<Fighter>();
                        for (int i = 0; i < ext.waves[w].enemies.Length; i++) { var e = EnemyFighter(ext.waves[w].enemies[i], lvl); if (e != null) list.Add(e); }
                        if (ext.modifier == "swarm") { var extra = EnemyFighter(ext.waves[w].enemies[0], lvl); if (extra != null) list.Add(extra); }
                        if (w == 0) first = list; else b.AddWave(list);
                    }
                    var rooms = DefenceRooms();
                    float sabotage = ext.modifier == "sabotage" ? Math.Max(0.4f, Math.Min(1f, 0.6f - Mod("ai.sabotage"))) : 1f;
                    for (int i = 0; i < rooms.Count; i++)
                    {
                        var sf = StructureFighter(rooms[i]);
                        if (sf == null) continue;
                        sf.hp = sf.maxHp * sabotage;
                        b.Add(sf);
                    }
                    b.maxRounds = B.maxRounds + 10 * ext.waves.Count;
                    break;
                }
                default: return null;
            }
            if (first.Count == 0) return null;
            for (int i = 0; i < first.Count; i++) b.Add(first[i]);
            // Keep at least one body in the front row on each side so "melee" always has something to do.
            EnsureFrontRow(b, 0); EnsureFrontRow(b, 1);
            ApplySquadAuras(b);
            return b;
        }

        static void EnsureFrontRow(Battle b, int side)
        {
            var s = b.Side(side);
            if (s.Count == 0) return;
            for (int i = 0; i < s.Count; i++) if (s[i].row == 0) return;
            Fighter tough = s[0];
            for (int i = 1; i < s.Count; i++) if (s[i].maxHp * (s[i].def + 10) > tough.maxHp * (tough.def + 10)) tough = s[i];
            tough.row = 0;
        }

        static int ParseInt(string s) { int v; return int.TryParse(s, out v) ? v : -1; }

        /// <summary>Resolves the active battle instantly with the AI playing both sides, then applies the outcome.</summary>
        public BattleOutcome AutoResolve(string doctrine = "balanced")
        {
            var b = ActiveBattle ?? ResumeBattle();
            if (b == null) return null;
            SetBattleDoctrine(doctrine);
            SetBattleAuto(true);
            b.Run(true);
            return FinishBattle();
        }

        /// <summary>Applies the result of the active battle to the game. Call once it is over.</summary>
        public BattleOutcome FinishBattle()
        {
            var pb = S.battle;
            // After a restart the pending battle has no live Battle object. It is rebuilt (and, being unfinished,
            // counts as a withdrawal below) rather than silently forgotten: quitting the app is not a way out.
            var b = ActiveBattle ?? (pb != null ? ResumeBattle() : null);
            pb = S.battle;
            if (b == null || pb == null) { ActiveBattle = null; S.battle = null; return null; }
            if (!b.over) b.Retreat();
            NoteEnemiesMet(b);                  // later waves count once they have been on the field
            // Read before anybody is patched up, promoted or sent to the infirmary: what the patrol was worth is
            // fixed by the facility that met it, not by the one that walked away.
            var patrol = pb.kind == "patrol" ? CurrentPatrol() : null;
            var o = new BattleOutcome { kind = pb.kind, title = b.title, won = b.winner == 0, retreated = b.withdrew, timedOut = b.timedOut && !b.withdrew && b.winner != 0, rounds = b.round };
            int enemyLevel = 1; int enemyCount = 0;
            for (int i = 0; i < b.units.Count; i++) if (b.units[i].side == 1 && !b.units[i].summoned) { enemyLevel = Math.Max(enemyLevel, b.units[i].level); enemyCount++; }

            // Squad consequences: experience, condition, injuries.
            Fighter mvp = null;
            int kills = 0;
            for (int i = 0; i < b.units.Count; i++)
            {
                var f = b.units[i];
                if (f.side != 0 || f.refId == "") continue;
                kills += f.kills;
                if (mvp == null || f.dealt + f.healed * 0.7f > mvp.dealt + mvp.healed * 0.7f) mvp = f;
                int xp = (int)Math.Round((14 + enemyLevel * 7 + enemyCount * 3) * (o.won ? 1f : 0.4f) * (pb.kind == "extinction" ? 2.2f : 1f));
                o.xp[f.refId] = xp;
                if (GiveXp(f.refId, xp, true) > 0) o.levelled.Add(f.refId);
                var h = HumanRef(f.refId); var a = AlienRef(f.refId); var r = RobotRef(f.refId);
                float cond = Math.Max(5f, f.HpFrac * 100f);
                if (h != null) { h.battles++; h.kills += f.kills; h.hp = cond; }
                if (a != null) { a.battles++; a.kills += f.kills; a.hp = cond; }
                if (r != null) { r.battles++; r.kills += f.kills; r.hp = cond; r.glitch = Math.Min(100, r.glitch + 4); }
                if (f.hp <= 0 && !f.fled && pb.kind != "tutorial")
                {
                    Injure(f.refId, KnockoutMinutes(enemyLevel) * Math.Max(0.3, 1.0 - f.mods.Get("safety")));
                    o.injured.Add(f.refId);
                }
            }
            if (mvp != null) o.mvp = mvp.name;
            AddStat("kills", kills);
            AddStat("battles");
            if (o.won) AddStat("battles.won");

            switch (pb.kind)
            {
                case "patrol": FinishPatrol(b, o, patrol); break;
                case "tutorial": FinishTutorialBattle(b, o); break;
                case "breach": FinishBreachBattle(pb, o); break;
                case "capture": FinishCaptureBattle(pb, b, o); break;
                case "extinction": FinishExtinction(b, o); break;
            }
            if (o.headline == "") o.headline = o.won ? "Victory" : (o.retreated ? "Tactical Withdrawal" : (o.timedOut ? "Stalemate" : "Defeat"));
            if (pb.kind != "extinction" && pb.kind != "tutorial") Dave(o.won ? "battle_win" : "battle_lose");
            S.battle = null;
            ActiveBattle = null;
            LastOutcome = o;
            Touch();
            CheckAmbitions();
            Emit("music", "base");
            Emit("save", "battle");
            return o;
        }

        void GrantOutcome(BattleOutcome o)
        {
            Grant(o.loot, true);
            foreach (var kv in o.stock) AddStock(kv.Key, kv.Value);
        }

        /// <summary>Minutes in the infirmary for a unit knocked out by opposition of this level, before the unit's own
        /// safety gear and the global healing multiplier (which <see cref="Injure"/> applies).</summary>
        double KnockoutMinutes(int enemyLevel) { return (8 + Math.Max(1, enemyLevel) * 2.5) * (Hardcore ? 2.0 : 1.0); }

        /// <summary>Scrap a patrol helps itself to when the security team loses to it.</summary>
        double PatrolLoss(PatrolInfo p) { return Math.Min(Res("scrap"), 20 + p.level * 5); }

        void FinishPatrol(Battle b, BattleOutcome o, PatrolInfo p)
        {
            AddStat("patrols.fought");
            S.cooldowns["patrol"] = S.clock + Duration(o.won ? 2700 : 900);
            if (o.won)
            {
                foreach (var kv in p.reward) o.loot[kv.Key] = Math.Round(kv.Value * (1 + 0.15 * b.lootBonus));
                var rng = new Rng(Rng.Mix(S.battle.seed, 77));
                if (rng.Chance(0.18f)) { var it = RandomItem(1 + p.level / 6, 0, rng); if (it != null) o.itemName = ItemName(it); }
                AddStat("patrols.won");
                ChangeRep(p.faction, -2);
                o.headline = "Patrol Defeated";
                o.lines.Add(p.title + " has been seen off. " + (o.mvp != "" ? o.mvp + " did most of the seeing." : ""));
                AddLog("good", "Security saw off a hostile patrol (" + p.title + ").");
                GrantOutcome(o);
            }
            else if (o.timedOut)
            {
                // Nobody won: the patrol loses interest and takes nothing.
                o.headline = "Stand-Off";
                o.lines.Add("Neither side could finish it. After " + o.rounds + " rounds the patrol got bored and wandered off empty-handed.");
                AddLog("info", "Security fought a hostile patrol (" + p.title + ") to a standstill.");
            }
            else
            {
                o.headline = o.retreated ? "Tactical Withdrawal" : "Driven Back";
                o.lines.Add("The patrol held the car park. They've helped themselves to the recycling.");
                double lost = PatrolLoss(p);
                Lose("scrap", lost);
                if (lost > 0) o.lines.Add("Lost " + Fmt.Num(lost) + " scrap.");
                AddLog("bad", "A hostile patrol (" + p.title + ") got the better of the security team.");
            }
        }

        void FinishBreachBattle(PendingBattle pb, BattleOutcome o)
        {
            var a = AlienById(ParseInt(pb.arg));
            if (a == null) return;
            if (a.busy != "loose")
            {
                // It wandered home by itself while the fight was paused, and may have been sent out or put to work
                // since: "recapturing" it now would wipe that (an expedition member nobody thinks is away).
                o.lines.Add(a.name + " had already wandered back to containment on its own.");
                return;
            }
            if (o.won)
            {
                ReturnHome(a, a.name + " has been recaptured and returned to containment. It is sulking.");
                a.mood = Math.Max(0, a.mood - 10);
                o.headline = "Specimen Recaptured";
                o.lines.Add(a.name + " is back in its cell, pretending this was its idea.");
                Dave("breach_resolved", "a", a.name);
            }
            else
            {
                o.headline = "It Got Away (For Now)";
                o.lines.Add(a.name + " remains at large. It will wander home when it gets hungry. Try a Suspicious Treat.");
            }
        }

        public bool RecaptureBattle(Alien a, List<string> squad)
        {
            if (a == null || a.busy != "loose") return false;
            return StartBattle("breach", a.id.ToString(), squad) != null;
        }
    }
}
