using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Area69.Tests
{
    /// <summary>
    /// A game plus the simulated wall clock that drives it. Core tests never read the real time:
    /// everything is advanced explicitly, so every test is repeatable to the millisecond.
    /// </summary>
    public sealed class Sim
    {
        public const long StartWall = 1767258000000L;                       // 2026-01-01 09:00 UTC
        public static readonly DateTime StartLocal = new DateTime(2026, 1, 1, 9, 0, 0);

        public Game g;
        public long wall = StartWall;
        public DateTime local = StartLocal;

        public Sim(uint seed, string mode = "standard") { g = Game.New(seed, wall, local, mode); }
        public Sim(Game game, long wallUtcMs, DateTime localNow) { g = game; wall = wallUtcMs; local = localNow; }

        public GameState S { get { return g.S; } }

        /// <summary>Moves wall and local time together (negative values wind the clock back) and ticks once.</summary>
        public void Jump(double seconds)
        {
            wall += (long)(seconds * 1000);
            local = local.AddSeconds(seconds);
            g.Tick(wall, local);
        }

        /// <summary>Foreground play: small ticks, as the host does every frame or so.</summary>
        public void Run(double seconds, double step = 5)
        {
            double left = seconds;
            while (left > 1e-9) { double d = Math.Min(step, left); Jump(d); left -= d; }
        }

        public void Tick() { g.Tick(wall, local); }

        /// <summary>Runs until the predicate holds (or the limit passes). Returns whether it held.</summary>
        public bool RunUntil(Func<bool> done, double maxSeconds, double step = 5)
        {
            double used = 0;
            while (!done() && used < maxSeconds) { Jump(step); used += step; }
            return done();
        }
    }

    /// <summary>Shared fixtures and checks for the Core test suite. Depends on Area69.Core only.</summary>
    public static class TestKit
    {
        public const string Slot = "test";

        // ------------------------------------------------------------------ construction

        /// <summary>A fresh facility with the tutorial skipped: the open game, minute one.</summary>
        public static Sim Open(uint seed, string mode = "standard")
        {
            var sim = new Sim(seed, mode);
            sim.g.SkipTutorial();
            sim.Jump(1);
            sim.g.Signals.Clear();
            return sim;
        }

        public static void Fill(Game g, double amount = 1e6)
        {
            foreach (var r in RoomData.Resources) g.S.res[r.id] = Math.Min(amount, g.Cap(r.id) * g.B.overflowCap);
        }

        /// <summary>Sets resources to an exact amount regardless of storage (test set-up only).</summary>
        public static void Rich(Game g, double amount = 50000)
        {
            foreach (var r in RoomData.Resources) g.S.res[r.id] = amount;
        }

        public static void ResearchAll(Game g)
        {
            foreach (var r in ResearchData.All) if (!g.S.research.done.Contains(r.id)) g.S.research.done.Add(r.id);
            g.Touch();
        }

        static int FullRow(Game g) { int m = 0; for (int x = 0; x < g.S.facility.cols; x++) m |= 1 << x; return m; }

        /// <summary>First free run of cells wide enough for the room, excavating new rows as needed.</summary>
        public static bool FindSpace(Game g, RoomDef def, out int px, out int py)
        {
            var fac = g.S.facility;
            for (int y = 0; y < 64; y++)
            {
                while (fac.dug.Count <= y) fac.dug.Add(FullRow(g));
                for (int x = 0; x + def.w <= fac.cols; x++)
                {
                    bool free = true;
                    for (int dx = 0; dx < def.w && free; dx++)
                    {
                        int cx = x + dx;
                        if (cx == fac.shaftX || !g.IsDug(cx, y) || g.RoomAt(cx, y) != null) free = false;
                    }
                    if (free) { px = x; py = y; return true; }
                }
            }
            px = py = -1;
            return false;
        }

        /// <summary>Drops a finished room straight into the grid (set-up shortcut: no cost, no timer, no research).</summary>
        public static Room AddRoom(Game g, string defId, int level = 1)
        {
            var def = RoomData.Get(defId);
            if (def == null) throw new ArgumentException("unknown room " + defId);
            int x, y;
            if (!FindSpace(g, def, out x, out y)) throw new InvalidOperationException("no space for " + defId);
            var room = new Room { id = g.NewId(), def = defId, x = x, y = y, level = level, state = "active" };
            g.S.facility.rooms.Add(room);
            g.Touch();
            return room;
        }

        public static Room Need(Game g, string defId, int level = 1)
        {
            var r = g.RoomOfDef(defId);
            if (r == null) return AddRoom(g, defId, level);
            if (r.state == "building" || r.state == "damaged") { r.state = "active"; r.damage = 0; }
            if (r.level < level) r.level = level;
            g.Touch();
            return r;
        }

        public static Human AddHuman(Game g, uint seed, int level = 1, string cls = "")
        {
            var h = g.GenerateHuman(new Rng(seed), null, null);
            g.AddHuman(h, false);
            h.level = level;
            h.cls = cls;
            g.Touch();
            return h;
        }

        public static Alien AddAlien(Game g, string species, uint seed, int level = 1)
        {
            if (g.RoomOfDef("contain") == null) AddRoom(g, "contain");
            var a = g.NewAlien(species, new Rng(seed), "test", level);
            g.AddAlien(a, false);
            return a;
        }

        /// <summary>
        /// A large, fully unlocked facility: one of every room, every research project, a varied staff,
        /// one specimen of every species, one robot of every model, deep pockets. Built directly, in
        /// about a millisecond, so tests that need "a world where anything can happen" stay fast.
        /// </summary>
        public static Sim RichWorld(uint seed, string mode = "standard")
        {
            var sim = Open(seed, mode);
            var g = sim.g;
            ResearchAll(g);
            g.RoomOfDef("command").level = 5;
            foreach (var def in RoomData.Rooms)
            {
                if (g.RoomOfDef(def.id) == null) AddRoom(g, def.id, 2);
            }
            AddRoom(g, "contain", 3); AddRoom(g, "contain", 3); AddRoom(g, "contain", 3);
            AddRoom(g, "quarters", 5); AddRoom(g, "quarters", 5); AddRoom(g, "quarters", 5);
            foreach (var room in g.S.facility.rooms) { if (room.state != "active") { room.state = "active"; room.damage = 0; } }
            g.Touch();
            uint n = 100;
            for (int i = 0; i < HumanData.Classes.Count; i++) AddHuman(g, seed * 31 + n++, 6 + i % 5, HumanData.Classes[i].id);
            for (int i = 0; i < 4; i++) AddHuman(g, seed * 31 + n++, 2 + i, "");
            for (int i = 0; i < SpeciesData.All.Count; i++) AddAlien(g, SpeciesData.All[i].id, seed * 17 + n++, 4 + i % 6);
            for (int i = 0; i < ItemData.Robots.Count; i++) g.AddRobot(ItemData.Robots[i].id, new Rng(seed * 13 + n++));
            Rich(g);
            foreach (var c in GeneData.Catalysts) g.S.stock[c.id] = 5;
            foreach (var s in ItemData.Supplies) g.S.stock[s.id] = 5;
            g.AutoAssign();
            sim.Jump(1);
            g.Signals.Clear();
            return sim;
        }

        // ------------------------------------------------------------------ mid-game snapshots

        sealed class Snapshot { public string text; public long wall; public DateTime local; }
        static readonly Dictionary<string, Snapshot> snapshots = new Dictionary<string, Snapshot>();

        /// <summary>
        /// A facility that a bot has really played for the given number of days (two short sessions a day).
        /// The play-through runs once per seed and is cached as save text; every caller gets a private copy.
        /// </summary>
        public static SimBot MidGame(uint seed = 4242, int days = 4, string mode = "standard")
        {
            string key = seed + ":" + days + ":" + mode;
            Snapshot snap;
            lock (snapshots)
            {
                if (!snapshots.TryGetValue(key, out snap))
                {
                    var bot = new SimBot(seed, mode);
                    for (int d = 0; d < days; d++) bot.PlayDay(2, 6);
                    snap = new Snapshot { text = SaveSystem.Encode(bot.g.S, 1, bot.wall), wall = bot.wall, local = bot.local };
                    snapshots[key] = snap;
                }
            }
            string err; long seq; bool newer;
            var state = SaveSystem.Decode(snap.text, out err, out seq, out newer);
            if (state == null) throw new InvalidOperationException("snapshot failed to load: " + err);
            var copy = new SimBot(new Game(state), snap.wall, snap.local);
            copy.g.Tick(copy.wall, copy.local);
            copy.g.Signals.Clear();
            return copy;
        }

        public static Sim AsSim(SimBot bot) { return new Sim(bot.g, bot.wall, bot.local); }

        // ------------------------------------------------------------------ saves

        /// <summary>The state exactly as it would be written to disk (payload only, so two states can be compared).</summary>
        public static string Json(GameState s) { return Area69.Json.Write(s); }

        public static GameState Clone(GameState s)
        {
            string err; long seq; bool newer;
            var copy = SaveSystem.Decode(SaveSystem.Encode(s, 1, 0), out err, out seq, out newer);
            if (copy == null) throw new InvalidOperationException("clone failed: " + err);
            return copy;
        }

        /// <summary>Saves through the real save system and loads the result into a brand-new Game.</summary>
        public static Sim SaveAndReload(Sim sim)
        {
            var store = new MemorySaveStore();
            SaveSystem.Save(store, Slot, sim.S, sim.wall);
            var res = SaveSystem.Load(store, Slot);
            if (res.state == null) throw new InvalidOperationException("reload failed: " + string.Join("; ", res.problems.ToArray()));
            return new Sim(new Game(res.state), sim.wall, sim.local);
        }

        /// <summary>Index of the first difference between two strings with a little context, for readable failures.</summary>
        public static string Diff(string a, string b)
        {
            if (a == b) return "";
            int i = 0;
            while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
            int from = Math.Max(0, i - 90);
            return "first difference at " + i + ":\n  A: …" + a.Substring(from, Math.Min(200, a.Length - from)) + "\n  B: …" + b.Substring(from, Math.Min(200, b.Length - from));
        }

        // ------------------------------------------------------------------ text

        static readonly Regex placeholder = new Regex(@"\{[A-Za-z0-9_.]*\}");

        /// <summary>Placeholders left in a piece of finished text ("" when it is clean).</summary>
        public static string Unfilled(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var m = placeholder.Match(text);
            return m.Success ? m.Value : "";
        }

        public static List<string> Placeholders(string template)
        {
            var l = new List<string>();
            if (template == null) return l;
            foreach (Match m in placeholder.Matches(template)) l.Add(m.Value.Substring(1, m.Value.Length - 2));
            return l;
        }

        // ------------------------------------------------------------------ private access (only where the public API cannot reach)

        static readonly BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static object Call(Game g, string method, params object[] args)
        {
            var m = typeof(Game).GetMethod(method, Priv);
            if (m == null) throw new MissingMethodException("Game." + method);
            try { return m.Invoke(g, args); }
            catch (TargetInvocationException e) { throw e.InnerException ?? e; }
        }

        public static void SetField(Game g, string field, object value)
        {
            var f = typeof(Game).GetField(field, Priv);
            if (f == null) throw new MissingFieldException("Game." + field);
            f.SetValue(g, value);
        }

        // ------------------------------------------------------------------ invariants

        static bool Bad(double v) { return double.IsNaN(v) || double.IsInfinity(v); }

        /// <summary>
        /// Everything that must be true of a healthy save at any moment. Returns the violations found
        /// (empty = healthy). Used after every simulated day of the play-through tests.
        /// </summary>
        public static List<string> Violations(Game g)
        {
            var v = new List<string>();
            var S = g.S;

            // ---- numbers
            foreach (var kv in S.res)
            {
                if (Bad(kv.Value) || kv.Value < 0) v.Add("resource " + kv.Key + " = " + kv.Value);
                if (RoomData.Res(kv.Key) != null && kv.Value > g.Cap(kv.Key) * g.B.overflowCap + 1e-6 && kv.Value > 1e9) v.Add("resource " + kv.Key + " is absurd: " + kv.Value);
            }
            foreach (var kv in S.stock) if (kv.Value < 0) v.Add("stock " + kv.Key + " = " + kv.Value);
            foreach (var kv in S.stats) if (Bad(kv.Value)) v.Add("stat " + kv.Key + " = " + kv.Value);
            if (S.clock < 0) v.Add("clock negative");
            if (S.day.survivalDay < 1) v.Add("survival day " + S.day.survivalDay);
            if (S.day.lastExtinctionDay % g.B.extinctionEvery != 0) v.Add("lastExtinctionDay " + S.day.lastExtinctionDay + " is not a multiple of " + g.B.extinctionEvery);

            // ---- ids
            var ids = new Dictionary<int, string>();
            Action<int, string> claim = (id, what) =>
            {
                if (id <= 0) { v.Add(what + " has id " + id); return; }
                string other;
                if (ids.TryGetValue(id, out other)) v.Add("id " + id + " shared by " + other + " and " + what);
                else ids[id] = what;
                if (id >= S.nextId) v.Add(what + " id " + id + " >= nextId " + S.nextId);
            };
            foreach (var r in S.facility.rooms) claim(r.id, "room " + r.def);
            foreach (var h in S.humans) claim(h.id, "human " + h.name);
            foreach (var a in S.aliens) claim(a.id, "alien " + a.name);
            foreach (var r in S.robots) claim(r.id, "robot " + r.name);
            foreach (var it in S.items) claim(it.id, "item " + it.def);
            foreach (var j in S.jobs) claim(j.id, "job " + j.kind);
            foreach (var e in S.expeditions) claim(e.id, "expedition " + e.loc);
            foreach (var h in S.applicants) claim(h.id, "applicant " + h.name);

            // ---- rooms: known defs, inside the dug grid, no overlaps, off the lift shaft
            var cells = new Dictionary<int, int>();
            foreach (var room in S.facility.rooms)
            {
                var def = RoomData.Get(room.def);
                if (def == null) { v.Add("room with unknown def " + room.def); continue; }
                if (room.level < 1 || room.level > g.B.maxRoomLevel) v.Add(room.def + " level " + room.level);
                if (room.state != "building" && room.state != "active" && room.state != "upgrading" && room.state != "damaged") v.Add(room.def + " state '" + room.state + "'");
                if (room.damage < 0 || room.damage > 100) v.Add(room.def + " damage " + room.damage);
                if (Bad(room.buffer) || room.buffer < 0) v.Add(room.def + " buffer " + room.buffer);
                if (float.IsNaN(room.breach) || room.breach < 0 || room.breach > 100.001f) v.Add(room.def + " breach " + room.breach);
                for (int dx = 0; dx < def.w; dx++)
                {
                    int cx = room.x + dx;
                    if (!g.IsDug(cx, room.y)) v.Add(room.def + " #" + room.id + " sits on undug cell " + cx + "," + room.y);
                    if (cx == S.facility.shaftX) v.Add(room.def + " #" + room.id + " blocks the lift shaft");
                    int key = room.y * 100 + cx, other;
                    if (cells.TryGetValue(key, out other)) v.Add("rooms #" + other + " and #" + room.id + " overlap at " + cx + "," + room.y);
                    else cells[key] = room.id;
                }
                if (room.staff.Count > g.SlotsOf(room)) v.Add(room.def + " has " + room.staff.Count + " staff for " + g.SlotsOf(room) + " posts");
                foreach (int hid in room.staff)
                {
                    var h = g.HumanById(hid);
                    if (h == null) v.Add(room.def + " lists missing human " + hid);
                    else if (h.room != room.id) v.Add(h.name + " is listed in " + room.def + " but thinks they are in room " + h.room);
                }
                foreach (int aid in room.guests) { var a = g.AlienById(aid); if (a == null) v.Add(room.def + " lists missing alien " + aid); else if (a.work != room.id) v.Add(a.name + " guest list mismatch"); }
                foreach (int rid in room.bots) { var b = g.RobotById(rid); if (b == null) v.Add(room.def + " lists missing robot " + rid); else if (b.room != room.id) v.Add(b.name + " bot list mismatch"); }
            }
            if (g.RoomOfDef("command") == null) v.Add("no Command Centre");

            // ---- where everybody is: at most one place at a time
            var jobUnits = new Dictionary<string, int>();
            foreach (var j in S.jobs)
            {
                if (j.end < j.start) v.Add("job " + j.kind + " ends before it starts");
                if (j.kind != "dig" && j.kind != "robot" && g.RoomById(j.room) == null) v.Add("job " + j.kind + " #" + j.id + " points at missing room " + j.room);
                foreach (string u in new[] { j.unit, j.unit2 })
                {
                    if (string.IsNullOrEmpty(u)) continue;
                    if (!g.UnitExists(u)) { v.Add("job " + j.kind + " #" + j.id + " refers to missing unit " + u); continue; }
                    // A clone job copies its subject without occupying them; everything else holds the unit.
                    if (j.kind == "clone") continue;
                    int other;
                    if (jobUnits.TryGetValue(u, out other)) v.Add(g.UnitName(u) + " is in two jobs (#" + other + ", #" + j.id + ")");
                    jobUnits[u] = j.id;
                    if (g.UnitBusy(u) != "job:" + j.id) v.Add(g.UnitName(u) + " is in job #" + j.id + " (" + j.kind + ") but busy='" + g.UnitBusy(u) + "'");
                }
                if (j.kind == "research" && ResearchData.Get(j.def) == null) v.Add("research job for unknown project " + j.def);
                if (j.kind == "mutate" && GeneData.Catalyst(j.def) == null) v.Add("mutation job with unknown catalyst " + j.def);
            }
            var expUnits = new Dictionary<string, int>();
            foreach (var e in S.expeditions)
            {
                if (WorldData.Loc(e.loc) == null) v.Add("expedition to unknown location " + e.loc);
                if (e.state != "out" && e.state != "back" && e.state != "done") v.Add("expedition state '" + e.state + "'");
                if (e.state != "out" && e.report == null) v.Add("returned expedition without a report");
                if (e.state != "out") continue;
                foreach (string u in e.squad)
                {
                    if (!g.UnitExists(u)) { v.Add("expedition #" + e.id + " includes missing unit " + u); continue; }
                    int other;
                    if (expUnits.TryGetValue(u, out other)) v.Add(g.UnitName(u) + " is on two expeditions");
                    expUnits[u] = e.id;
                    if (jobUnits.ContainsKey(u)) v.Add(g.UnitName(u) + " is on an expedition and in a job");
                    if (g.UnitBusy(u) != "exp:" + e.id) v.Add(g.UnitName(u) + " is on expedition #" + e.id + " but busy='" + g.UnitBusy(u) + "'");
                }
            }
            Action<string, string> busyOk = (unitRef, busy) =>
            {
                if (busy == "" || busy == "loose") return;
                if (busy.StartsWith("job:")) { int id; if (!int.TryParse(busy.Substring(4), out id) || g.JobById(id) == null) v.Add(g.UnitName(unitRef) + " busy with missing " + busy); return; }
                if (busy.StartsWith("exp:")) { int id; if (!int.TryParse(busy.Substring(4), out id) || g.ExpeditionById(id) == null || g.ExpeditionById(id).state != "out") v.Add(g.UnitName(unitRef) + " busy with missing/returned " + busy); return; }
                v.Add(g.UnitName(unitRef) + " has unknown busy marker '" + busy + "'");
            };

            foreach (var h in S.humans)
            {
                string r = Game.Ref(h);
                busyOk(r, h.busy);
                if (h.busy == "loose") v.Add(h.name + " (a human) is 'loose'");
                if (h.level < 1 || h.level > g.B.humanMaxLevel) v.Add(h.name + " level " + h.level);
                if (h.xp < 0 || h.skillPts < 0) v.Add(h.name + " xp/skill points negative");
                if (float.IsNaN(h.hp) || h.hp <= 0 || h.hp > 100.001f) v.Add(h.name + " hp " + h.hp);
                if (float.IsNaN(h.morale) || h.morale < 0 || h.morale > 100.001f) v.Add(h.name + " morale " + h.morale);
                if (h.attrs == null || h.attrs.Length != 8) v.Add(h.name + " attrs malformed");
                else for (int i = 0; i < 8; i++) if (h.attrs[i] < 1 || h.attrs[i] > 12) v.Add(h.name + " attr " + i + " = " + h.attrs[i]);
                if (h.room >= 0)
                {
                    var room = g.RoomById(h.room);
                    if (room == null) v.Add(h.name + " assigned to missing room " + h.room);
                    else if (!room.staff.Contains(h.id)) v.Add(h.name + " thinks they work in " + room.def + " but is not on its rota");
                }
                if (h.partner >= 0) { var p = g.HumanById(h.partner); if (p == null) v.Add(h.name + " partner missing"); else if (p.partner != h.id) v.Add(h.name + " partner is not mutual"); }
                foreach (int itemId in new[] { h.weapon, h.armour, h.gadget, h.cyber })
                {
                    if (itemId < 0) continue;
                    var it = g.ItemById(itemId);
                    if (it == null) v.Add(h.name + " holds missing item " + itemId);
                    else if (it.owner != r) v.Add(h.name + " holds item " + itemId + " owned by '" + it.owner + "'");
                }
                if (h.cls != "" && HumanData.Class(h.cls) == null) v.Add(h.name + " unknown class " + h.cls);
            }
            foreach (var a in S.aliens)
            {
                string r = Game.Ref(a);
                busyOk(r, a.busy);
                if (SpeciesData.Get(a.species) == null) v.Add(a.name + " unknown species " + a.species);
                if (a.level < 1 || a.level > g.B.alienMaxLevel) v.Add(a.name + " level " + a.level);
                if (float.IsNaN(a.hp) || a.hp <= 0 || a.hp > 100.001f) v.Add(a.name + " hp " + a.hp);
                if (float.IsNaN(a.instability) || a.instability < 0 || a.instability > 100.001f) v.Add(a.name + " instability " + a.instability);
                if (float.IsNaN(a.mood) || a.mood < 0 || a.mood > 100.001f) v.Add(a.name + " mood " + a.mood);
                if (float.IsNaN(a.genome.size) || a.genome.size < 0.5f || a.genome.size > 2f) v.Add(a.name + " size " + a.genome.size);
                foreach (string slot in GeneData.Slots)
                {
                    GenePair gp;
                    if (!a.genome.slots.TryGetValue(slot, out gp)) { v.Add(a.name + " has no " + slot + " slot"); continue; }
                    var gd = GeneData.Get(gp.a);
                    if (gd == null) v.Add(a.name + " expresses unknown gene '" + gp.a + "' in " + slot);
                    else if (gd.slot != slot) v.Add(a.name + " expresses " + gp.a + " in the wrong slot " + slot);
                    if (gp.b != "" && GeneData.Get(gp.b) == null) v.Add(a.name + " carries unknown gene '" + gp.b + "'");
                }
                if (a.room >= 0 && g.RoomById(a.room) == null) v.Add(a.name + " housed in missing room " + a.room);
                if (a.work >= 0) { var w = g.RoomById(a.work); if (w == null) v.Add(a.name + " posted to missing room"); else if (!w.guests.Contains(a.id)) v.Add(a.name + " posted to " + w.def + " but not on its guest list"); }
                if (a.gear >= 0) { var it = g.ItemById(a.gear); if (it == null) v.Add(a.name + " wears missing item"); else if (it.owner != r) v.Add(a.name + " wears item owned by '" + it.owner + "'"); }
            }
            foreach (var b in S.robots)
            {
                busyOk(Game.Ref(b), b.busy);
                if (ItemData.Robot(b.model) == null) v.Add(b.name + " unknown model " + b.model);
                if (float.IsNaN(b.glitch) || b.glitch < 0 || b.glitch > 100.001f) v.Add(b.name + " glitch " + b.glitch);
                if (b.room >= 0) { var w = g.RoomById(b.room); if (w == null) v.Add(b.name + " posted to missing room"); else if (!w.bots.Contains(b.id)) v.Add(b.name + " not on bot list of " + w.def); }
            }
            foreach (var it in S.items)
            {
                if (ItemData.Get(it.def) == null) v.Add("item with unknown def " + it.def);
                if (it.owner == "") continue;
                var h = g.HumanRef(it.owner); var a = g.AlienRef(it.owner);
                bool held = (h != null && (h.weapon == it.id || h.armour == it.id || h.gadget == it.id || h.cyber == it.id)) || (a != null && a.gear == it.id);
                if (!held) v.Add("item " + it.def + " #" + it.id + " claims owner " + it.owner + " who does not hold it");
            }

            // ---- the rest
            foreach (string id in S.research.done) if (ResearchData.Get(id) == null) v.Add("unknown research " + id);
            var doneSet = new HashSet<string>();
            foreach (string id in S.research.done) if (!doneSet.Add(id)) v.Add("research " + id + " recorded twice");
            foreach (var inc in S.incidents) if (!inc.resolved && ContentRegistry.Event(inc.ev) == null) v.Add("pending incident for unknown event " + inc.ev);
            if (g.PendingIncidentCount() > g.B.maxPendingIncidents + 4) v.Add("pending incidents piled up: " + g.PendingIncidentCount());
            if (S.battle != null) foreach (string u in S.battle.squad) if (!g.UnitExists(u)) v.Add("pending battle includes missing unit " + u);
            if (!g.TutorialDone && S.tutorial < 0) v.Add("tutorial index " + S.tutorial);
            return v;
        }

        public static string Report(List<string> violations)
        {
            return violations.Count == 0 ? "" : violations.Count + " violation(s):\n  " + string.Join("\n  ", violations.GetRange(0, Math.Min(20, violations.Count)).ToArray());
        }
    }
}
