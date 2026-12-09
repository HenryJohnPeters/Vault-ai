using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>Something the presentation layer should react to (sound, toast, DAVE line, reveal…).</summary>
    public sealed class Signal
    {
        public string kind;     // toast | dave | sfx | music | haptic | reveal | save | analytics
        public string text = "";
        public string arg = "";
    }

    /// <summary>
    /// The simulation façade. One instance wraps one GameState. All behaviour is split across
    /// partial-class files in this folder by domain; this file owns time, modifiers, logging and
    /// the small helpers everything else uses. The class has no engine dependencies and is fully
    /// deterministic given (state, wall-clock inputs, player actions).
    /// </summary>
    public sealed partial class Game
    {
        public GameState S;
        public Rng R;
        public readonly List<Signal> Signals = new List<Signal>();
        public Balance B { get { return Balance.Cur; } }
        public long Now { get { return S.clock; } }

        Dictionary<string, float> mods;
        bool modsDirty = true;
        long modsAt = -1;
        bool quiet;                                 // suppress signals during offline catch-up
        List<string> awayLines;                     // collected while catching up

        public Game(GameState state)
        {
            S = state;
            R = Rng.FromState(S.rng);
            // Keep the saved PRNG state current after every draw: player actions between two Ticks use the
            // generator too, and a save written at that moment must not rewind it.
            S.rng = R.State;
            R.OnAdvance = st => S.rng = st;
            SaveSystem.Sanitise(S);
        }

        // ------------------------------------------------------------------ creation

        public static Game New(uint seed, long wallUtcMs, DateTime localNow, string mode = "standard")
        {
            var s = new GameState();
            s.seed = seed;
            s.rng = new Rng(seed).State;
            s.mode = mode == "hardcore" ? "hardcore" : "standard";
            s.createdUtc = wallUtcMs;
            s.lastWallUtc = wallUtcMs;
            s.clock = 0;
            var g = new Game(s);
            g.SetupNewFacility(localNow);
            return g;
        }

        void SetupNewFacility(DateTime localNow)
        {
            // Starting stock: enough to act immediately, not enough to skip the early game.
            S.res["food"] = 120; S.res["water"] = 120; S.res["scrap"] = 190; S.res["materials"] = 100; S.res["vouchers"] = 150;
            S.res["data"] = 30; S.res["dna"] = 30; S.res["biomass"] = 40; S.res["circuits"] = 0; S.res["medicine"] = 6; S.res["ammo"] = 10;
            S.stock["limbs"] = 1; S.stock["eyedrops"] = 1; S.stock["sludge"] = 1; S.stock["net"] = 2;
            foreach (var f in WorldData.Factions) S.factionRep[f.id] = f.startRep;

            // Two excavated rows. Row 0 holds the lift head and the pre-war rooms; the rest is rubble to dig.
            var fac = S.facility;
            fac.dug.Add(MaskRange(0, 8));
            fac.dug.Add(MaskRange(1, 7));
            AddStartRoom("command", 1, 0, "active");
            AddStartRoom("quarters", 5, 0, "active");
            var reactor = AddStartRoom("reactor", 2, 1, "damaged");
            reactor.damage = 60;
            AddStartRoom("hydro", 5, 1, "active");

            // The first three ridiculous survivors. Keith is a constant of the universe.
            var keith = GenerateHuman(R, "m", "Keith");
            keith.traits.Clear(); keith.traits.Add("stupid"); keith.traits.Add("button");
            keith.attrs[(int)Attr.Int] = 1; keith.attrs[(int)Attr.Res] = 7; keith.attrs[(int)Attr.Str] = 6; keith.attrs[(int)Attr.Tec] = 4;
            keith.job = "Car Park Attendant"; keith.fear = "none"; keith.ambition = "promotion";
            AddHuman(keith, false);
            var sci = GenerateHuman(R, "f", null);
            sci.attrs[(int)Attr.Int] = Math.Max(sci.attrs[(int)Attr.Int], 7);
            if (!sci.traits.Contains("curious")) { sci.traits.Clear(); sci.traits.Add("curious"); }
            sci.job = "Nuclear Physicist (Honest)";
            AddHuman(sci, false);
            var third = GenerateHuman(R, null, null);
            third.attrs[(int)Attr.Sur] = Math.Max(third.attrs[(int)Attr.Sur], 6);
            third.attrs[(int)Attr.Com] = Math.Max(third.attrs[(int)Attr.Com], 5);
            AddHuman(third, false);
            Assign(sci.id, RoomOfDef("hydro").id);
            Assign(third.id, RoomOfDef("command").id);

            S.day.survivalDay = 1;
            S.day.lastAdvanceKey = Fmt.DateKey(localNow);
            S.day.maxDateKeySeen = S.day.lastAdvanceKey;
            EnsureDaily(localNow);
            AddLog("dave", "Facility systems online. Director detected. Lowering expectations.");
            modsDirty = true;
        }

        static int MaskRange(int from, int to) { int m = 0; for (int x = from; x <= to; x++) m |= 1 << x; return m; }

        Room AddStartRoom(string def, int x, int y, string state)
        {
            var r = new Room { id = S.nextId++, def = def, x = x, y = y, level = 1, state = state };
            S.facility.rooms.Add(r);
            return r;
        }

        // ------------------------------------------------------------------ time

        /// <summary>
        /// Advances the simulation to the given wall-clock time. Safe to call every frame, after a
        /// suspend, or after three weeks. Backwards clock changes freeze time instead of rewinding it.
        /// </summary>
        public void Tick(long wallUtcMs, DateTime localNow)
        {
            if (S.runOver) { S.lastWallUtc = wallUtcMs; return; }
            if (S.lastWallUtc <= 0) S.lastWallUtc = wallUtcMs;
            long dt = wallUtcMs - S.lastWallUtc;
            if (dt < 0)
            {
                if (-dt > (long)(B.rollbackToleranceSec * 1000)) S.clockRollbacks++;
                dt = 0;
            }
            long maxJump = (long)(B.maxJumpDays * 86400000.0);
            if (dt > maxJump) dt = maxJump;
            S.lastWallUtc = wallUtcMs;

            bool away = dt >= 5 * 60 * 1000;
            if (away) BeginAway(dt);
            Advance(dt);
            if (away) EndAway(dt);
            else if (dt > 0) { S.playedMs += dt; OnlineIncidentTick(dt); }

            EnsureDaily(localNow);
            ProcessChains();
            S.rng = R.State;
        }

        /// <summary>Moves the game clock forward, stepping production and completing timed jobs in order.</summary>
        void Advance(long dtMs)
        {
            if (dtMs <= 0) { CompleteDueWork(); return; }
            long target = S.clock + dtMs;
            long capMs = (long)(OfflineCapHours() * 3600000.0);
            long simulated = 0;
            // Long absences integrate in coarser steps so returning to a big facility stays quick on a phone.
            long stepMs = (long)((dtMs > 30 * 60 * 1000 ? B.offlineStepSec * B.offlineCoarseFactor : B.offlineStepSec) * 1000);
            while (S.clock < target)
            {
                if (simulated >= capMs)
                {
                    // Past the production cap only timers keep running: jump from job to job.
                    long next = NextDueTime(target);
                    S.clock = next;
                    CompleteDueWork();
                    continue;
                }
                long step = Math.Min(stepMs, target - S.clock);
                step = Math.Min(step, capMs - simulated);
                if (step <= 0) step = 1;
                S.clock += step;
                simulated += step;
                CompleteDueWork();
                SimulateMinutes(step / 60000.0);
            }
            if (awayReport != null && dtMs > capMs) awayReport.capped = true;
        }

        long NextDueTime(long limit)
        {
            long best = limit;
            for (int i = 0; i < S.jobs.Count; i++) { var j = S.jobs[i]; if (!j.done && j.end > S.clock && j.end < best) best = j.end; }
            for (int i = 0; i < S.expeditions.Count; i++) { var e = S.expeditions[i]; if (e.state == "out" && e.end > S.clock && e.end < best) best = e.end; }
            return best;
        }

        void CompleteDueWork()
        {
            CompleteDueJobs();
            ResolveDueExpeditions();
            if (S.arrivals.Count > 0) DeliverArrivals();
        }

        public float OfflineCapHours() { return B.offlineCapHours + Mod("offline.hours"); }

        /// <summary>Scales every timer: very fast during the tutorial, fast early on, normal later.</summary>
        public float TimeScale()
        {
            float t = B.globalTimeScale;
            if (!TutorialDone) t *= B.tutorialTimeScale;
            else if (CommandLevel < 2) t *= B.earlyTimeScale;
            return t;
        }

        /// <summary>Final duration in milliseconds for a base duration and an optional "x.speed" modifier key.</summary>
        public long Duration(double baseSec, string speedKey = null)
        {
            double sec = baseSec * TimeScale();
            if (speedKey != null) sec /= Math.Max(0.2, 1.0 + Mod(speedKey));
            if (sec < 3) sec = 3;
            return (long)(sec * 1000);
        }

        // ------------------------------------------------------------------ away handling

        AwayReport awayReport;
        Dictionary<string, double> awayBefore;

        void BeginAway(long dtMs)
        {
            quiet = true;
            breachedThisAway = false;
            awayLines = new List<string>();
            awayReport = new AwayReport { seconds = dtMs / 1000 };
            awayBefore = new Dictionary<string, double>(S.res);
        }

        void EndAway(long dtMs)
        {
            // Incidents that happened while away are part of what changed while away, so count them too.
            GenerateOfflineIncidents(dtMs);
            foreach (var kv in S.res)
            {
                double before;
                awayBefore.TryGetValue(kv.Key, out before);
                double delta = kv.Value - before;
                if (Math.Abs(delta) >= 1) awayReport.produced[kv.Key] = Math.Round(delta);
            }
            awayReport.lines.AddRange(awayLines);
            quiet = false;
            var vars = new Dictionary<string, string> { { "time", Fmt.Time(dtMs / 1000.0) } };
            awayReport.daveLine = DaveLine(dtMs > 4 * 3600000L ? "return_long" : "return_short", vars);
            S.away = awayReport;
            awayReport = null; awayLines = null; awayBefore = null;
            Emit("save", "away");
        }

        void AwayNote(string line)
        {
            if (awayLines != null && awayLines.Count < 14) awayLines.Add(line);
        }

        public void DismissAway() { S.away = null; }

        // ------------------------------------------------------------------ modifiers

        /// <summary>Marks cached modifiers stale. Call after anything that changes rooms, staff, research or modules.</summary>
        public void Touch() { modsDirty = true; statVer++; }

        /// <summary>Sum of a global modifier from research, rooms, specialisations, DAVE modules, weekly events and staff.</summary>
        public float Mod(string key)
        {
            if (modsDirty || mods == null || modsAt != S.clock / 5000)
            {
                RebuildMods();
                modsDirty = false;
                modsAt = S.clock / 5000;
            }
            float v;
            return mods.TryGetValue(key, out v) ? v : 0f;
        }

        void AddMods(Dictionary<string, float> target, Dictionary<string, float> src, float scale)
        {
            if (src == null) return;
            foreach (var kv in src)
            {
                float cur;
                target.TryGetValue(kv.Key, out cur);
                target[kv.Key] = cur + kv.Value * scale;
            }
        }

        void RebuildMods()
        {
            var m = new Dictionary<string, float>();
            for (int i = 0; i < S.research.done.Count; i++)
            {
                var r = ResearchData.Get(S.research.done[i]);
                if (r != null) AddMods(m, r.mods, 1f);
            }
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                if (!RoomRunning(room)) continue;
                var def = RoomData.Get(room.def);
                if (def == null) continue;
                float staffed = def.slots > 0 && room.staff.Count == 0 ? 0.5f : 1f;
                AddMods(m, def.mods, room.level * staffed);
                var spec = RoomData.Spec(room.spec);
                if (spec != null)
                    foreach (var kv in spec.mods)
                    {
                        bool perLevel = kv.Key == "pop.cap" || kv.Key.StartsWith("flat.");
                        float cur; m.TryGetValue(kv.Key, out cur);
                        m[kv.Key] = cur + kv.Value * (perLevel ? room.level : 1f);
                    }
                if (def.morale != 0)
                {
                    float cur; m.TryGetValue("morale", out cur);
                    m["morale"] = cur + def.morale * (1f + 0.5f * (room.level - 1)) * staffed;
                }
            }
            for (int i = 0; i < S.dave.modules.Count; i++)
            {
                var d = MetaData.Module(S.dave.modules[i]);
                if (d != null) AddMods(m, d.mods, 1f);
            }
            var wk = MetaData.Weekly(S.weekly.ev);
            if (wk != null) AddMods(m, wk.mods, 1f);
            // Staff with facility-wide ("g.") skills only contribute while actually at a post.
            for (int i = 0; i < S.humans.Count; i++)
            {
                var h = S.humans[i];
                if (h.room < 0 || !IsHumanAvailable(h)) continue;
                for (int k = 0; k < h.skills.Count; k++)
                {
                    var sk = HumanData.Skill(h.skills[k]);
                    if (sk == null) continue;
                    foreach (var kv in sk.mods)
                        if (kv.Key.StartsWith("g."))
                        {
                            string key = kv.Key.Substring(2);
                            float cur; m.TryGetValue(key, out cur);
                            m[key] = cur + kv.Value;
                        }
                }
            }
            for (int i = 0; i < S.robots.Count; i++)
            {
                var bot = S.robots[i];
                if (bot.busy != "" || bot.injuredUntil > S.clock) continue;
                var def = ItemData.Robot(bot.model);
                if (def != null) AddMods(m, def.mods, 1f + 0.1f * (bot.level - 1));
                var chip = ItemData.Chip(bot.chip);
                if (chip != null && chip.mods.ContainsKey("morale")) { float cur; m.TryGetValue("morale", out cur); m["morale"] = cur + chip.mods["morale"]; }
            }
            mods = m;
        }

        // ------------------------------------------------------------------ small shared helpers

        public void Emit(string kind, string text, string arg = "")
        {
            if (quiet && kind != "save") return;
            if (Signals.Count > 200) Signals.RemoveAt(0);
            Signals.Add(new Signal { kind = kind, text = text ?? "", arg = arg ?? "" });
        }

        public void Toast(string text, string tone = "info") { Emit("toast", text, tone); }
        public void Sfx(string id) { Emit("sfx", id); }

        public void AddLog(string kind, string text)
        {
            S.log.Add(new LogEntry { t = S.clock, day = S.day.survivalDay, kind = kind, text = text });
            if (S.log.Count > 160) S.log.RemoveRange(0, S.log.Count - 160);
            AwayNote(text);
        }

        public double Stat(string key)
        {
            double v;
            return S.stats.TryGetValue(key, out v) ? v : 0;
        }

        public void AddStat(string key, double n = 1)
        {
            double v;
            S.stats.TryGetValue(key, out v);
            S.stats[key] = v + n;
        }

        public bool HasFeat(string feat)
        {
            for (int i = 0; i < S.research.done.Count; i++)
            {
                var r = ResearchData.Get(S.research.done[i]);
                if (r == null) continue;
                for (int k = 0; k < r.feats.Length; k++) if (r.feats[k] == feat) return true;
            }
            return false;
        }

        public bool Researched(string id) { return string.IsNullOrEmpty(id) || S.research.done.Contains(id); }

        public bool Hardcore { get { return S.mode == "hardcore"; } }

        public int NewId() { return S.nextId++; }

        /// <summary>Checks an event/objective style requirement string (see EventDef.needs).</summary>
        public bool Meets(string needs)
        {
            if (string.IsNullOrEmpty(needs)) return true;
            string[] parts = needs.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                if (p.Length == 0) continue;
                if (!MeetsOne(p)) return false;
            }
            return true;
        }

        bool MeetsOne(string p)
        {
            if (p.StartsWith("room:")) { var r = RoomOfDef(p.Substring(5)); return r != null && r.state != "building"; }
            if (p.StartsWith("feat:")) return HasFeat(p.Substring(5));
            if (p.StartsWith("tech:")) return Researched(p.Substring(5));
            if (p.StartsWith("day:")) { int d; return int.TryParse(p.Substring(4), out d) && S.day.survivalDay >= d; }
            if (p.StartsWith("weekly:")) return S.weekly.ev == p.Substring(7);
            int lt = p.IndexOf('<'), gt = p.IndexOf('>');
            int op = lt >= 0 ? lt : gt;
            if (op > 0)
            {
                string lhs = p.Substring(0, op).Trim();
                double rhs;
                if (!double.TryParse(p.Substring(op + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out rhs)) return false;
                double val;
                if (lhs.StartsWith("res:")) val = Res(lhs.Substring(4));
                else if (lhs == "morale") val = FacilityMorale();
                else if (lhs == "pop") val = S.humans.Count;
                else if (lhs == "aliens") val = S.aliens.Count;
                else if (lhs == "robots") val = S.robots.Count;
                else if (lhs == "day") val = S.day.survivalDay;
                else if (lhs == "power") val = PowerFactor();
                else if (lhs == "depth") val = S.facility.dug.Count;
                else return false;
                return lt >= 0 ? val < rhs : val > rhs;
            }
            return false;
        }
    }
}
