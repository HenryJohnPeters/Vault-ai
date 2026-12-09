using System;
using System.Collections.Generic;
using System.Globalization;

namespace Area69
{
    /// <summary>Where save text lives. The Unity host implements this over files in persistentDataPath; tests use memory.</summary>
    public interface ISaveStore
    {
        string Read(string key);            // null when missing
        void Write(string key, string text);
        void Delete(string key);
    }

    public sealed class MemorySaveStore : ISaveStore
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        public string Read(string key) { string v; return Files.TryGetValue(key, out v) ? v : null; }
        public void Write(string key, string text) { Files[key] = text; }
        public void Delete(string key) { Files.Remove(key); }
    }

    public sealed class LoadResult
    {
        public GameState state;             // null when nothing usable was found
        public string source = "";          // "a" | "b" | "backup" | ""
        public bool recovered;              // the newest file was unreadable and an older one was used
        public bool fromNewerVersion;       // written by a newer build: loaded read-compatible, do not overwrite blindly
        public List<string> problems = new List<string>();
    }

    /// <summary>
    /// Save format, integrity checks, migration and repair.
    ///
    /// File layout: one header line, then the JSON payload.
    ///     A69SAVE 1 &lt;stateVersion&gt; &lt;sequence&gt; &lt;savedUtcMs&gt; &lt;fnv64 of payload&gt; &lt;payload length&gt;
    ///
    /// Durability: saves alternate between two slots ("a"/"b"), so a write interrupted by a crash or
    /// a dead battery can only ever damage the older copy. A third "backup" copy is refreshed at most
    /// once a day and is used if both live slots are unreadable.
    ///
    /// The checksum detects corruption. It is NOT tamper-proofing: saves are local files and a
    /// determined player can edit them or change the device clock. Nothing here claims otherwise.
    /// </summary>
    public static class SaveSystem
    {
        public const string Magic = "A69SAVE";
        public const int FormatVersion = 1;
        const long BackupEveryMs = 20 * 3600000L;

        // ------------------------------------------------------------------ encoding

        public static ulong Fnv64(string s)
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                for (int i = 0; i < s.Length; i++)
                {
                    char c = s[i];
                    h ^= (byte)(c & 0xFF); h *= 1099511628211UL;
                    h ^= (byte)(c >> 8); h *= 1099511628211UL;
                }
                return h;
            }
        }

        public static string Encode(GameState s, long sequence, long savedUtcMs)
        {
            string payload = Json.Write(s);
            return Magic + " " + FormatVersion + " " + s.version + " " + sequence + " " + savedUtcMs + " " + Fnv64(payload).ToString("x16", CultureInfo.InvariantCulture) + " " + payload.Length + "\n" + payload;
        }

        sealed class Header { public int format, version; public long sequence, savedUtc; public string checksum; public int length; }

        static Header ReadHeader(string text, out string payload, out string error)
        {
            payload = null; error = null;
            if (string.IsNullOrEmpty(text)) { error = "empty"; return null; }
            int nl = text.IndexOf('\n');
            if (nl <= 0) { error = "no header"; return null; }
            string[] p = text.Substring(0, nl).Trim().Split(' ');
            if (p.Length < 7 || p[0] != Magic) { error = "not a save file"; return null; }
            var h = new Header();
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out h.format)
                || !int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out h.version)
                || !long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out h.sequence)
                || !long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out h.savedUtc)
                || !int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out h.length))
            { error = "bad header"; return null; }
            h.checksum = p[5];
            payload = text.Substring(nl + 1);
            if (payload.Length != h.length) { error = "truncated (" + payload.Length + " of " + h.length + " characters)"; return null; }
            if (Fnv64(payload).ToString("x16", CultureInfo.InvariantCulture) != h.checksum) { error = "checksum mismatch"; return null; }
            return h;
        }

        /// <summary>Decodes, verifies, migrates and repairs a save. Returns null (with a reason) if it cannot be trusted.</summary>
        public static GameState Decode(string text, out string error, out long sequence, out bool newer)
        {
            sequence = -1; newer = false;
            string payload;
            var h = ReadHeader(text, out payload, out error);
            if (h == null) return null;
            if (h.format > FormatVersion) { error = "written by a newer version of the game"; return null; }
            GameState s;
            try { s = Json.Read<GameState>(payload); }
            catch (Exception e) { error = "unreadable: " + e.Message; return null; }
            if (s == null) { error = "empty payload"; return null; }
            sequence = h.sequence;
            newer = s.version > GameState.CurrentVersion;
            Migrate(s);
            Sanitise(s);
            return s;
        }

        // ------------------------------------------------------------------ migration

        /// <summary>
        /// Upgrades older states step by step. Each step converts version N to N+1 and must be safe to
        /// run on partially-filled data. Unknown JSON members are dropped and missing ones keep their
        /// defaults, so most additions need no step at all.
        /// </summary>
        public static void Migrate(GameState s)
        {
            if (s.version < 1) s.version = 1;
            // if (s.version == 1) { …convert…; s.version = 2; }
            if (s.version < GameState.CurrentVersion) s.version = GameState.CurrentVersion;
        }

        // ------------------------------------------------------------------ repair

        static double Clean(double v) { return double.IsNaN(v) || double.IsInfinity(v) || v < 0 ? 0 : v; }
        static float Clean(float v, float min, float max, float fallback) { return float.IsNaN(v) || float.IsInfinity(v) ? fallback : Math.Max(min, Math.Min(max, v)); }

        /// <summary>
        /// Makes any state safe to simulate: fills in missing collections, removes dangling references
        /// and clamps impossible numbers. Idempotent, and a no-op on a healthy state.
        /// </summary>
        public static void Sanitise(GameState s)
        {
            if (s == null) return;
            if (s.res == null) s.res = new Dictionary<string, double>();
            if (s.stock == null) s.stock = new Dictionary<string, int>();
            if (s.facility == null) s.facility = new Facility();
            if (s.facility.dug == null) s.facility.dug = new List<int>();
            if (s.facility.rooms == null) s.facility.rooms = new List<Room>();
            if (s.humans == null) s.humans = new List<Human>();
            if (s.aliens == null) s.aliens = new List<Alien>();
            if (s.robots == null) s.robots = new List<Robot>();
            if (s.applicants == null) s.applicants = new List<Human>();
            if (s.items == null) s.items = new List<Item>();
            if (s.jobs == null) s.jobs = new List<Job>();
            if (s.expeditions == null) s.expeditions = new List<Expedition>();
            if (s.research == null) s.research = new ResearchState();
            if (s.research.done == null) s.research.done = new List<string>();
            if (s.factionRep == null) s.factionRep = new Dictionary<string, int>();
            if (s.locVisits == null) s.locVisits = new Dictionary<string, int>();
            if (s.trades == null) s.trades = new List<TradeOffer>();
            if (s.day == null) s.day = new DayState();
            if (s.daily == null) s.daily = new DailyState();
            if (s.daily.objectives == null) s.daily.objectives = new List<Objective>();
            if (s.daily.hotLocs == null) s.daily.hotLocs = new List<string>();
            if (s.weekly == null) s.weekly = new WeeklyState();
            if (s.log == null) s.log = new List<LogEntry>();
            if (s.incidents == null) s.incidents = new List<Incident>();
            if (s.eventSeen == null) s.eventSeen = new Dictionary<string, int>();
            if (s.cooldowns == null) s.cooldowns = new Dictionary<string, long>();
            if (s.chains == null) s.chains = new List<ChainedEvent>();
            if (s.codex == null) s.codex = new Codex();
            if (s.codex.species == null) s.codex.species = new Dictionary<string, int>();
            if (s.codex.genes == null) s.codex.genes = new Dictionary<string, int>();
            if (s.codex.hybrids == null) s.codex.hybrids = new Dictionary<string, int>();
            if (s.codex.synergies == null) s.codex.synergies = new Dictionary<string, int>();
            if (s.codex.outcomes == null) s.codex.outcomes = new Dictionary<string, int>();
            if (s.codex.seenRooms == null) s.codex.seenRooms = new List<string>();
            if (s.codex.seenEnemies == null) s.codex.seenEnemies = new List<string>();
            if (s.records == null) s.records = new Records();
            if (s.records.runs == null) s.records.runs = new List<RunRecord>();
            if (s.achievements == null) s.achievements = new List<string>();
            if (s.stats == null) s.stats = new Dictionary<string, double>();
            if (s.xpFrac == null) s.xpFrac = new Dictionary<string, float>();
            if (s.dave == null) s.dave = new DaveState();
            if (s.dave.modules == null) s.dave.modules = new List<string>();
            if (s.dave.lastLine == null) s.dave.lastLine = "";
            if (s.settings == null) s.settings = new Settings();
            if (s.monet == null) s.monet = new MonetState();
            if (s.monet.owned == null) s.monet.owned = new List<string>();
            if (s.monet.grantedTokens == null) s.monet.grantedTokens = new List<string>();
            if (string.IsNullOrEmpty(s.monet.equippedTheme)) s.monet.equippedTheme = "default";
            if (string.IsNullOrEmpty(s.monet.equippedCard)) s.monet.equippedCard = "default";
            if (string.IsNullOrEmpty(s.facilityName)) s.facilityName = "AREA 69";
            if (s.mode != "hardcore") s.mode = "standard";
            if (s.clock < 0) s.clock = 0;
            if (s.playedMs < 0) s.playedMs = 0;
            if (s.day.survivalDay < 1) s.day.survivalDay = 1;
            if (s.day.lastExtinctionDay < 0) s.day.lastExtinctionDay = 0;
            if (s.tutorial < 0) s.tutorial = 0;
            if (s.facility.cols < 5 || s.facility.cols > 30) s.facility.cols = 9;
            if (string.IsNullOrEmpty(s.facility.theme)) s.facility.theme = "default";

            var keys = new List<string>(s.res.Keys);
            for (int i = 0; i < keys.Count; i++) s.res[keys[i]] = Clean(s.res[keys[i]]);
            keys = new List<string>(s.stock.Keys);
            for (int i = 0; i < keys.Count; i++) if (s.stock[keys[i]] < 0) s.stock[keys[i]] = 0;

            int maxId = 0;

            // ---- rooms
            s.facility.rooms.RemoveAll(r => r == null || RoomData.Get(r.def) == null);
            var roomIds = new HashSet<int>();
            for (int i = 0; i < s.facility.rooms.Count; i++)
            {
                var r = s.facility.rooms[i];
                if (r.id <= 0 || roomIds.Contains(r.id)) r.id = 0;      // re-issued below
                else roomIds.Add(r.id);
                maxId = Math.Max(maxId, r.id);
                if (r.staff == null) r.staff = new List<int>();
                if (r.guests == null) r.guests = new List<int>();
                if (r.bots == null) r.bots = new List<int>();
                if (r.spec == null) r.spec = "";
                if (r.theme == null) r.theme = "";
                if (r.level < 1) r.level = 1;
                if (r.level > Balance.Cur.maxRoomLevel) r.level = Balance.Cur.maxRoomLevel;
                if (r.state != "building" && r.state != "active" && r.state != "upgrading" && r.state != "damaged") r.state = "active";
                if (r.damage < 0) r.damage = 0; if (r.damage > 100) r.damage = 100;
                if (r.state == "damaged" && r.damage == 0) r.state = "active";
                r.buffer = Clean(r.buffer);
                r.breach = Clean(r.breach, 0, 100, 0);
            }

            // ---- units
            s.humans.RemoveAll(h => h == null);
            s.aliens.RemoveAll(a => a == null || SpeciesData.Get(a.species) == null);
            s.robots.RemoveAll(r => r == null || ItemData.Robot(r.model) == null);
            s.applicants.RemoveAll(h => h == null);
            s.items.RemoveAll(it => it == null || ItemData.Get(it.def) == null);

            s.jobs.RemoveAll(j => j == null || string.IsNullOrEmpty(j.kind));
            s.expeditions.RemoveAll(e => e == null || WorldData.Loc(e.loc) == null);
            s.incidents.RemoveAll(x => x == null || string.IsNullOrEmpty(x.ev));

            // Ids must be unique within each kind. A clash (a damaged or hand-edited file) is settled in favour of
            // the first holder; the other is issued a fresh id below. Nobody is deleted over paperwork.
            var humanIds = new HashSet<int>(); var alienIds = new HashSet<int>(); var robotIds = new HashSet<int>(); var itemIds = new HashSet<int>();
            var jobIds = new HashSet<int>(); var expIds = new HashSet<int>(); var incidentIds = new HashSet<int>();
            for (int i = 0; i < s.humans.Count; i++) { var h = s.humans[i]; if (h.id <= 0 || !humanIds.Add(h.id)) h.id = 0; maxId = Math.Max(maxId, h.id); }
            for (int i = 0; i < s.applicants.Count; i++) { var h = s.applicants[i]; if (h.id <= 0 || !humanIds.Add(h.id)) h.id = 0; maxId = Math.Max(maxId, h.id); }
            for (int i = 0; i < s.aliens.Count; i++) { var a = s.aliens[i]; if (a.id <= 0 || !alienIds.Add(a.id)) a.id = 0; maxId = Math.Max(maxId, a.id); }
            for (int i = 0; i < s.robots.Count; i++) { var r = s.robots[i]; if (r.id <= 0 || !robotIds.Add(r.id)) r.id = 0; maxId = Math.Max(maxId, r.id); }
            for (int i = 0; i < s.items.Count; i++) { var it = s.items[i]; if (it.id <= 0 || !itemIds.Add(it.id)) it.id = 0; maxId = Math.Max(maxId, it.id); }
            for (int i = 0; i < s.jobs.Count; i++) { var j = s.jobs[i]; if (j.id <= 0 || !jobIds.Add(j.id)) j.id = 0; maxId = Math.Max(maxId, j.id); }
            for (int i = 0; i < s.expeditions.Count; i++) { var e = s.expeditions[i]; if (e.id <= 0 || !expIds.Add(e.id)) e.id = 0; maxId = Math.Max(maxId, e.id); }
            for (int i = 0; i < s.incidents.Count; i++) { var x = s.incidents[i]; if (x.id <= 0 || !incidentIds.Add(x.id)) x.id = 0; maxId = Math.Max(maxId, x.id); }
            if (s.nextId <= maxId) s.nextId = maxId + 1;
            for (int i = 0; i < s.facility.rooms.Count; i++) if (s.facility.rooms[i].id == 0) { s.facility.rooms[i].id = s.nextId++; roomIds.Add(s.facility.rooms[i].id); }
            for (int i = 0; i < s.humans.Count; i++) if (s.humans[i].id == 0) { s.humans[i].id = s.nextId++; humanIds.Add(s.humans[i].id); }
            for (int i = 0; i < s.applicants.Count; i++) if (s.applicants[i].id == 0) s.applicants[i].id = s.nextId++;
            for (int i = 0; i < s.aliens.Count; i++) if (s.aliens[i].id == 0) { s.aliens[i].id = s.nextId++; alienIds.Add(s.aliens[i].id); }
            for (int i = 0; i < s.robots.Count; i++) if (s.robots[i].id == 0) { s.robots[i].id = s.nextId++; robotIds.Add(s.robots[i].id); }
            for (int i = 0; i < s.items.Count; i++) if (s.items[i].id == 0) { s.items[i].id = s.nextId++; itemIds.Add(s.items[i].id); }
            for (int i = 0; i < s.jobs.Count; i++) if (s.jobs[i].id == 0) s.jobs[i].id = s.nextId++;
            for (int i = 0; i < s.expeditions.Count; i++) if (s.expeditions[i].id == 0) s.expeditions[i].id = s.nextId++;
            for (int i = 0; i < s.incidents.Count; i++) if (s.incidents[i].id == 0) s.incidents[i].id = s.nextId++;
            // Applicants are not staff yet: nothing may refer to them.
            for (int i = 0; i < s.applicants.Count; i++) humanIds.Remove(s.applicants[i].id);

            // ---- jobs and expeditions (needed to validate "busy" markers)
            var jobsById = new Dictionary<int, Job>(); var expsById = new Dictionary<int, Expedition>();
            for (int i = s.jobs.Count - 1; i >= 0; i--)
            {
                var j = s.jobs[i];
                if (j.def == null) j.def = ""; if (j.unit == null) j.unit = ""; if (j.unit2 == null) j.unit2 = ""; if (j.arg == null) j.arg = "";
                // Excavation happens in the rock, and a robot may be assembled on any bench: every other job needs its room.
                bool needsRoom = j.kind != "dig" && j.kind != "robot";
                if (needsRoom && !roomIds.Contains(j.room)) { s.jobs.RemoveAt(i); continue; }
                if (j.unit != "" && !RefExists(j.unit, humanIds, alienIds, robotIds)) { s.jobs.RemoveAt(i); continue; }
                if (j.unit2 != "" && !RefExists(j.unit2, humanIds, alienIds, robotIds)) { s.jobs.RemoveAt(i); continue; }
                if (j.end < j.start) j.end = j.start;
                jobsById[j.id] = j;
            }
            // A report-less expedition that claims to be home has nothing to show and nobody to free: drop it.
            for (int i = 0; i < s.expeditions.Count; i++) { var e = s.expeditions[i]; if (e.state != "out" && e.state != "back" && e.state != "done") e.state = "out"; }
            s.expeditions.RemoveAll(e => e.state != "out" && e.report == null);
            for (int i = 0; i < s.expeditions.Count; i++)
            {
                var e = s.expeditions[i];
                if (e.squad == null) e.squad = new List<string>();
                if (e.gear == null) e.gear = new List<int>();
                e.squad.RemoveAll(r => !RefExists(r, humanIds, alienIds, robotIds));
                for (int k = e.squad.Count - 1; k >= 0; k--) if (e.squad.IndexOf(e.squad[k]) != k) e.squad.RemoveAt(k);
                if (e.report != null)
                {
                    var rep = e.report;
                    if (rep.lines == null) rep.lines = new List<string>();
                    if (rep.loot == null) rep.loot = new Dictionary<string, double>();
                    if (rep.stock == null) rep.stock = new Dictionary<string, int>();
                    if (rep.itemDefs == null) rep.itemDefs = new List<string>();
                    if (rep.itemRarity == null) rep.itemRarity = new List<int>();
                    if (rep.decisions == null) rep.decisions = new List<ExpDecision>();
                    if (rep.xp == null) rep.xp = new Dictionary<string, int>();
                    if (rep.hurt == null) rep.hurt = new Dictionary<string, int>();
                    rep.decisions.RemoveAll(d => d == null);
                    for (int k = 0; k < rep.decisions.Count; k++) if (rep.decisions[k].options == null) rep.decisions[k].options = new List<string>();
                }
                if (e.state == "out") expsById[e.id] = e;
            }

            // ---- humans
            for (int i = 0; i < s.humans.Count; i++) FixHuman(s.humans[i], s, roomIds, humanIds, itemIds, jobsById, expsById);
            for (int i = 0; i < s.applicants.Count; i++)
            {
                var ap = s.applicants[i];
                FixHuman(ap, s, roomIds, humanIds, itemIds, jobsById, expsById);
                ap.room = -1; ap.busy = ""; ap.weapon = -1; ap.armour = -1; ap.gadget = -1; ap.cyber = -1;
            }

            // ---- aliens
            for (int i = 0; i < s.aliens.Count; i++)
            {
                var a = s.aliens[i];
                if (a.name == null) a.name = "Specimen";
                if (a.species2 == null) a.species2 = ""; if (a.hybridName == null) a.hybridName = "";
                if (a.role == null) a.role = ""; if (a.persona == null) a.persona = ""; if (a.origin == null) a.origin = "";
                if (a.skills == null) a.skills = new List<string>();
                if (a.synergies == null) a.synergies = new List<string>();
                if (a.memories == null) a.memories = new List<string>();
                if (a.genome == null) a.genome = new Genome();
                if (a.genome.slots == null) a.genome.slots = new Dictionary<string, GenePair>();
                var sp = SpeciesData.Get(a.species);
                for (int k = 0; k < GeneData.Slots.Length; k++)
                {
                    string slot = GeneData.Slots[k];
                    GenePair gp;
                    if (!a.genome.slots.TryGetValue(slot, out gp) || gp == null) { gp = new GenePair(); a.genome.slots[slot] = gp; }
                    string fallback = sp.genes != null && k < sp.genes.Length ? sp.genes[k] : "";
                    if (string.IsNullOrEmpty(gp.a) || GeneData.Get(gp.a) == null) gp.a = fallback;
                    if (string.IsNullOrEmpty(gp.b) || GeneData.Get(gp.b) == null) gp.b = gp.a;
                }
                a.genome.size = Clean(a.genome.size, 0.5f, 2f, 1f);
                a.genome.hue = ((a.genome.hue % 360) + 360) % 360; a.genome.hue2 = ((a.genome.hue2 % 360) + 360) % 360;
                a.level = Math.Max(1, Math.Min(Balance.Cur.alienMaxLevel, a.level));
                if (a.xp < 0) a.xp = 0;
                a.hp = Clean(a.hp, 1, 100, 100); a.mood = Clean(a.mood, 0, 100, 60); a.instability = Clean(a.instability, 0, 100, 0);
                if (!roomIds.Contains(a.room)) a.room = -1;
                if (!roomIds.Contains(a.work)) a.work = -1;
                if (!itemIds.Contains(a.gear)) a.gear = -1;
                a.busy = FixBusy(a.busy, "a" + a.id, jobsById, expsById, true);
            }

            // ---- robots
            for (int i = 0; i < s.robots.Count; i++)
            {
                var r = s.robots[i];
                if (r.name == null) r.name = "Unit";
                if (r.chip == null) r.chip = "";
                if (r.parts == null) r.parts = new Dictionary<string, int>();
                if (r.memories == null) r.memories = new List<string>();
                r.level = Math.Max(1, Math.Min(Balance.Cur.robotMaxLevel, r.level));
                r.hp = Clean(r.hp, 1, 100, 100); r.glitch = Clean(r.glitch, 0, 100, 0);
                if (!roomIds.Contains(r.room)) r.room = -1;
                r.busy = FixBusy(r.busy, "r" + r.id, jobsById, expsById, false);
            }

            // ---- whoever a job or an expedition holds must know about it (and be held only once)
            for (int i = s.jobs.Count - 1; i >= 0; i--)
            {
                var j = s.jobs[i];
                if (j.kind == "clone") continue;            // cloning copies its subject without occupying them
                string marker = "job:" + j.id;
                bool ok = true;
                if (j.unit != "" && !Hold(s, j.unit, marker)) ok = false;
                if (ok && j.unit2 != "" && (j.unit2 == j.unit || !Hold(s, j.unit2, marker))) ok = false;
                if (ok) continue;
                Release(s, j.unit, marker); Release(s, j.unit2, marker);
                jobsById.Remove(j.id);
                s.jobs.RemoveAt(i);
            }
            for (int i = 0; i < s.expeditions.Count; i++)
            {
                var e = s.expeditions[i];
                if (e.state != "out") continue;
                for (int k = e.squad.Count - 1; k >= 0; k--) if (!Hold(s, e.squad[k], "exp:" + e.id)) e.squad.RemoveAt(k);
            }
            // An expedition that lost its whole squad to data damage simply comes home empty-handed.
            s.expeditions.RemoveAll(e => e.state == "out" && e.squad.Count == 0);

            // ---- a room cannot be "under construction" with no crew working on it
            for (int i = 0; i < s.facility.rooms.Count; i++)
            {
                var room = s.facility.rooms[i];
                if (room.state != "building" && room.state != "upgrading") continue;
                string kind = room.state == "building" ? "build" : "upgrade";
                bool crew = false;
                for (int k = 0; k < s.jobs.Count; k++) if (s.jobs[k].kind == kind && s.jobs[k].room == room.id) crew = true;
                if (!crew) room.state = "active";
            }

            // ---- room occupancy lists must agree with the units
            for (int i = 0; i < s.facility.rooms.Count; i++)
            {
                var room = s.facility.rooms[i];
                room.staff.RemoveAll(id => !humanIds.Contains(id));
                room.guests.RemoveAll(id => !alienIds.Contains(id));
                room.bots.RemoveAll(id => !robotIds.Contains(id));
            }
            for (int i = 0; i < s.humans.Count; i++)
            {
                var h = s.humans[i];
                if (h.room < 0) continue;
                Room room = null;
                for (int k = 0; k < s.facility.rooms.Count; k++) if (s.facility.rooms[k].id == h.room) room = s.facility.rooms[k];
                if (room == null) h.room = -1;
                else if (!room.staff.Contains(h.id))
                {
                    var rd = RoomData.Get(room.def);
                    int posts = rd == null || rd.slots <= 0 ? 0 : rd.slots + (room.level >= 3 ? 1 : 0) + (room.level >= 5 ? 1 : 0);
                    if (room.staff.Count < posts) room.staff.Add(h.id); else h.room = -1;
                }
            }
            for (int i = 0; i < s.facility.rooms.Count; i++)
            {
                var room = s.facility.rooms[i];
                for (int k = room.staff.Count - 1; k >= 0; k--) if (room.staff.IndexOf(room.staff[k]) != k) room.staff.RemoveAt(k);
                for (int k = room.guests.Count - 1; k >= 0; k--)
                {
                    Alien a = null;
                    for (int m = 0; m < s.aliens.Count; m++) if (s.aliens[m].id == room.guests[k]) a = s.aliens[m];
                    if (a == null || a.work != room.id || room.guests.IndexOf(room.guests[k]) != k) room.guests.RemoveAt(k);
                }
                for (int k = room.bots.Count - 1; k >= 0; k--)
                {
                    Robot b = null;
                    for (int m = 0; m < s.robots.Count; m++) if (s.robots[m].id == room.bots[k]) b = s.robots[m];
                    if (b == null || b.room != room.id || room.bots.IndexOf(room.bots[k]) != k) room.bots.RemoveAt(k);
                }
            }
            for (int i = 0; i < s.aliens.Count; i++)
            {
                var a = s.aliens[i];
                if (a.work < 0) continue;
                Room room = null;
                for (int k = 0; k < s.facility.rooms.Count; k++) if (s.facility.rooms[k].id == a.work) room = s.facility.rooms[k];
                if (room == null || !room.guests.Contains(a.id)) a.work = -1;
            }
            for (int i = 0; i < s.robots.Count; i++)
            {
                var b = s.robots[i];
                if (b.room < 0) continue;
                Room room = null;
                for (int k = 0; k < s.facility.rooms.Count; k++) if (s.facility.rooms[k].id == b.room) room = s.facility.rooms[k];
                if (room == null || !room.bots.Contains(b.id)) b.room = -1;
            }
            for (int i = 0; i < s.facility.rooms.Count; i++)
            {
                var room = s.facility.rooms[i];
                for (int k = room.staff.Count - 1; k >= 0; k--)
                {
                    Human h = null;
                    for (int m = 0; m < s.humans.Count; m++) if (s.humans[m].id == room.staff[k]) h = s.humans[m];
                    if (h == null || h.room != room.id) room.staff.RemoveAt(k);
                }
            }

            // ---- items: owners and the slots that point at them must agree
            for (int i = 0; i < s.items.Count; i++)
            {
                var it = s.items[i];
                if (it.affix == null) it.affix = "";
                if (it.owner == null) it.owner = "";
                it.rarity = Math.Max(0, Math.Min(4, it.rarity));
                if (it.level < 0) it.level = 0;
                if (it.owner == "") continue;
                bool held = false;
                if (it.owner.StartsWith("h"))
                {
                    for (int k = 0; k < s.humans.Count; k++)
                    {
                        var h = s.humans[k];
                        if ("h" + h.id == it.owner && (h.weapon == it.id || h.armour == it.id || h.gadget == it.id || h.cyber == it.id)) held = true;
                    }
                }
                else if (it.owner.StartsWith("a"))
                {
                    for (int k = 0; k < s.aliens.Count; k++) if ("a" + s.aliens[k].id == it.owner && s.aliens[k].gear == it.id) held = true;
                }
                if (!held) it.owner = "";
            }
            for (int i = 0; i < s.humans.Count; i++)
            {
                var h = s.humans[i];
                string r = "h" + h.id;
                if (!Owns(s, h.weapon, r)) h.weapon = -1;
                if (!Owns(s, h.armour, r)) h.armour = -1;
                if (!Owns(s, h.gadget, r)) h.gadget = -1;
                if (!Owns(s, h.cyber, r)) h.cyber = -1;
            }
            for (int i = 0; i < s.aliens.Count; i++) if (!Owns(s, s.aliens[i].gear, "a" + s.aliens[i].id)) s.aliens[i].gear = -1;

            // ---- the rest
            for (int i = 0; i < s.incidents.Count; i++)
            {
                var inc = s.incidents[i];
                if (inc.cast == null) inc.cast = new Dictionary<string, string>();
                if (inc.effects == null) inc.effects = new List<string>();
                if (inc.text == null) inc.text = ""; if (inc.outcome == null) inc.outcome = "";
                if (ContentRegistry.Event(inc.ev) == null && !inc.resolved) { inc.resolved = true; inc.outcome = "Filed under 'no longer applicable'."; }
            }
            s.chains.RemoveAll(c => c == null || ContentRegistry.Event(c.ev) == null);
            for (int i = 0; i < s.chains.Count; i++) if (s.chains[i].cast == null) s.chains[i].cast = new Dictionary<string, string>();
            s.log.RemoveAll(l => l == null);
            for (int i = 0; i < s.log.Count; i++) { if (s.log[i].text == null) s.log[i].text = ""; if (s.log[i].kind == null) s.log[i].kind = "info"; }
            s.trades.RemoveAll(t => t == null || WorldData.Faction(t.faction) == null);
            s.daily.objectives.RemoveAll(o => o == null || MetaData.Objective(o.def) == null);
            s.research.done.RemoveAll(id => ResearchData.Get(id) == null);
            s.dave.modules.RemoveAll(id => MetaData.Module(id) == null);
            if (MetaData.Weekly(s.weekly.ev) == null) { s.weekly.ev = ""; s.weekly.weekKey = 0; }
            if (s.battle != null)
            {
                if (s.battle.squad == null) s.battle.squad = new List<string>();
                s.battle.squad.RemoveAll(r => !RefExists(r, humanIds, alienIds, robotIds));
                if (s.battle.squad.Count == 0 || string.IsNullOrEmpty(s.battle.kind)) s.battle = null;
            }
            if (s.battle != null)
            {
                // Resume data (absent in saves from before it existed: those fights restart at round one).
                var pb = s.battle;
                if (pb.setup == null) pb.setup = new List<string>();
                pb.setup.RemoveAll(l => l == null);
                if (pb.journal == null) pb.journal = new BattleJournal();
                if (pb.journal.inputs == null) pb.journal.inputs = new List<string>();
                pb.journal.inputs.RemoveAll(l => l == null);
                if (pb.journal.acts < 0) pb.journal.acts = 0;
                if (pb.journal.inputs.Count > Battle.JournalCap) { pb.journal.inputs.RemoveRange(Battle.JournalCap, pb.journal.inputs.Count - Battle.JournalCap); pb.journal.full = true; }
                if (pb.doctrine != "aggressive" && pb.doctrine != "defensive") pb.doctrine = "balanced";
            }
            if (s.arrivals == null) s.arrivals = new List<PendingArrival>();
            s.arrivals.RemoveAll(a => a == null || SpeciesData.Get(a.species) == null);
            for (int i = 0; i < s.arrivals.Count; i++) { var a = s.arrivals[i]; if (a.level < 1) a.level = 1; if (a.origin == null) a.origin = ""; if (a.note == null) a.note = ""; }
            for (int i = 0; i < s.expeditions.Count; i++)
            {
                var e = s.expeditions[i];
                if (float.IsNaN(e.recallShare) || e.recallShare < 0) e.recallShare = 0;
                if (e.recallShare > 1) e.recallShare = 1;
            }
            if (s.away != null)
            {
                if (s.away.lines == null) s.away.lines = new List<string>();
                if (s.away.produced == null) s.away.produced = new Dictionary<string, double>();
                if (s.away.daveLine == null) s.away.daveLine = "";
            }
            if (s.tutorial > Tutorial.Steps.Count) s.tutorial = Tutorial.Steps.Count;

            // Part-points of experience: finite, below one, and only for units that exist.
            var fracKeys = new List<string>(s.xpFrac.Keys);
            for (int i = 0; i < fracKeys.Count; i++)
            {
                float f = s.xpFrac[fracKeys[i]];
                if (!RefExists(fracKeys[i], humanIds, alienIds, robotIds) || float.IsNaN(f) || f < 0 || f >= 1) s.xpFrac.Remove(fracKeys[i]);
            }
        }

        /// <summary>True when the slot is empty or points at an item that names this unit as its owner.</summary>
        static bool Owns(GameState s, int itemId, string unitRef)
        {
            if (itemId < 0) return true;
            for (int i = 0; i < s.items.Count; i++) if (s.items[i].id == itemId) return s.items[i].owner == unitRef;
            return false;
        }

        static string BusyOf(GameState s, string unitRef, out Human h, out Alien a, out Robot r)
        {
            h = null; a = null; r = null;
            int id;
            if (string.IsNullOrEmpty(unitRef) || unitRef.Length < 2 || !int.TryParse(unitRef.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) return null;
            switch (unitRef[0])
            {
                case 'h': for (int i = 0; i < s.humans.Count; i++) if (s.humans[i].id == id) { h = s.humans[i]; return h.busy; } break;
                case 'a': for (int i = 0; i < s.aliens.Count; i++) if (s.aliens[i].id == id) { a = s.aliens[i]; return a.busy; } break;
                case 'r': for (int i = 0; i < s.robots.Count; i++) if (s.robots[i].id == id) { r = s.robots[i]; return r.busy; } break;
            }
            return null;
        }

        /// <summary>Makes a unit's busy marker match the job/expedition that names it. False if it is committed elsewhere.</summary>
        static bool Hold(GameState s, string unitRef, string marker)
        {
            Human h; Alien a; Robot r;
            string busy = BusyOf(s, unitRef, out h, out a, out r);
            if (busy == null) return false;
            if (busy == marker) return true;
            if (busy != "") return false;
            if (h != null) h.busy = marker; else if (a != null) a.busy = marker; else if (r != null) r.busy = marker;
            return true;
        }

        static void Release(GameState s, string unitRef, string marker)
        {
            Human h; Alien a; Robot r;
            if (BusyOf(s, unitRef, out h, out a, out r) != marker) return;
            if (h != null) h.busy = ""; else if (a != null) a.busy = ""; else if (r != null) r.busy = "";
        }

        static bool RefExists(string r, HashSet<int> humans, HashSet<int> aliens, HashSet<int> robots)
        {
            if (string.IsNullOrEmpty(r) || r.Length < 2) return false;
            int id;
            if (!int.TryParse(r.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) return false;
            switch (r[0])
            {
                case 'h': return humans.Contains(id);
                case 'a': return aliens.Contains(id);
                case 'r': return robots.Contains(id);
                default: return false;
            }
        }

        /// <summary>A busy marker is only valid while the job or outbound expedition it names really includes the unit.</summary>
        static string FixBusy(string busy, string unitRef, Dictionary<int, Job> jobs, Dictionary<int, Expedition> exps, bool alien)
        {
            if (string.IsNullOrEmpty(busy)) return "";
            if (alien && busy == "loose") return busy;
            int id; Job j; Expedition e;
            if (busy.StartsWith("job:") && int.TryParse(busy.Substring(4), out id) && jobs.TryGetValue(id, out j) && j.kind != "clone" && (j.unit == unitRef || j.unit2 == unitRef)) return busy;
            if (busy.StartsWith("exp:") && int.TryParse(busy.Substring(4), out id) && exps.TryGetValue(id, out e) && e.squad.Contains(unitRef)) return busy;
            return "";
        }

        static void FixHuman(Human h, GameState s, HashSet<int> roomIds, HashSet<int> humanIds, HashSet<int> itemIds, Dictionary<int, Job> jobIds, Dictionary<int, Expedition> expIds)
        {
            if (string.IsNullOrEmpty(h.name)) h.name = "Somebody";
            if (h.sex != "m" && h.sex != "f") h.sex = "x";
            if (h.look == null) h.look = new HumanLook();
            if (h.attrs == null || h.attrs.Length != 8) { var fixedAttrs = new int[8]; for (int i = 0; i < 8; i++) fixedAttrs[i] = h.attrs != null && i < h.attrs.Length ? h.attrs[i] : 3; h.attrs = fixedAttrs; }
            for (int i = 0; i < 8; i++) h.attrs[i] = Math.Max(1, Math.Min(12, h.attrs[i]));
            if (h.cls == null) h.cls = ""; if (h.fear == null) h.fear = ""; if (h.ambition == null) h.ambition = ""; if (h.job == null) h.job = "";
            if (h.cls != "" && HumanData.Class(h.cls) == null) h.cls = "";
            if (h.skills == null) h.skills = new List<string>();
            if (h.traits == null) h.traits = new List<string>();
            if (h.memories == null) h.memories = new List<string>();
            if (h.rel == null) h.rel = new Dictionary<int, int>();
            h.traits.RemoveAll(t => HumanData.Trait(t) == null);
            h.skills.RemoveAll(k => HumanData.Skill(k) == null);
            var relKeys = new List<int>(h.rel.Keys);
            for (int i = 0; i < relKeys.Count; i++)
            {
                if (!humanIds.Contains(relKeys[i]) || relKeys[i] == h.id) h.rel.Remove(relKeys[i]);
                else h.rel[relKeys[i]] = Math.Max(-100, Math.Min(100, h.rel[relKeys[i]]));
            }
            h.level = Math.Max(1, Math.Min(Balance.Cur.humanMaxLevel, h.level));
            if (h.xp < 0) h.xp = 0; if (h.skillPts < 0) h.skillPts = 0;
            h.hp = Clean(h.hp, 1, 100, 100); h.morale = Clean(h.morale, 0, 100, 60);
            if (!roomIds.Contains(h.room)) h.room = -1;
            if (!humanIds.Contains(h.partner) || h.partner == h.id) h.partner = -1;
            if (!humanIds.Contains(h.mentor) || h.mentor == h.id) h.mentor = -1;
            if (!itemIds.Contains(h.weapon)) h.weapon = -1;
            if (!itemIds.Contains(h.armour)) h.armour = -1;
            if (!itemIds.Contains(h.gadget)) h.gadget = -1;
            if (!itemIds.Contains(h.cyber)) h.cyber = -1;
            h.busy = FixBusy(h.busy, "h" + h.id, jobIds, expIds, false);
        }

        // ------------------------------------------------------------------ slots

        static string KeyA(string slot) { return slot + "_a"; }
        static string KeyB(string slot) { return slot + "_b"; }
        static string KeyBackup(string slot) { return slot + "_backup"; }

        static long PeekSequence(string text, out long savedUtc)
        {
            savedUtc = 0;
            string payload, error;
            var h = ReadHeader(text, out payload, out error);
            if (h == null) return -1;
            savedUtc = h.savedUtc;
            return h.sequence;
        }

        /// <summary>Writes the state to whichever of the two live slots is older, and refreshes the daily backup when due.</summary>
        public static void Save(ISaveStore store, string slot, GameState s, long wallUtcMs)
        {
            long ua, ub, uk;
            long sa = PeekSequence(store.Read(KeyA(slot)), out ua);
            long sb = PeekSequence(store.Read(KeyB(slot)), out ub);
            long next = Math.Max(sa, sb) + 1;
            string text = Encode(s, next, wallUtcMs);
            bool writeA = sa <= sb;                 // overwrite the older (or missing/corrupt) copy
            store.Write(writeA ? KeyA(slot) : KeyB(slot), text);
            long sk = PeekSequence(store.Read(KeyBackup(slot)), out uk);
            if (sk < 0 || wallUtcMs - uk >= BackupEveryMs || wallUtcMs < uk) store.Write(KeyBackup(slot), text);
        }

        /// <summary>Loads the newest readable copy. Never throws; a damaged file is reported and skipped.</summary>
        public static LoadResult Load(ISaveStore store, string slot)
        {
            var res = new LoadResult();
            string[] names = { "a", "b", "backup" };
            string[] keys = { KeyA(slot), KeyB(slot), KeyBackup(slot) };
            var states = new GameState[3]; var seqs = new long[3]; var newer = new bool[3];
            bool anyFile = false;
            for (int i = 0; i < 3; i++)
            {
                seqs[i] = -1;
                string text = null;
                try { text = store.Read(keys[i]); } catch (Exception e) { res.problems.Add(names[i] + ": " + e.Message); }
                if (text == null) continue;
                anyFile = true;
                string error;
                try { states[i] = Decode(text, out error, out seqs[i], out newer[i]); }
                catch (Exception e) { states[i] = null; error = "crashed while reading: " + e.Message; }
                if (states[i] == null) { seqs[i] = -1; res.problems.Add(names[i] + ": " + error); }
            }
            int best = -1;
            for (int i = 0; i < 2; i++) if (states[i] != null && (best < 0 || seqs[i] > seqs[best])) best = i;
            if (best < 0 && states[2] != null) best = 2;
            if (best < 0) return res;
            res.state = states[best];
            res.source = names[best];
            res.fromNewerVersion = newer[best];
            res.recovered = anyFile && res.problems.Count > 0 && (best == 2 || seqs[best] < Math.Max(PeekHeaderSequenceLoose(store, keys[0]), PeekHeaderSequenceLoose(store, keys[1])));
            if (best == 2) res.recovered = true;
            return res;
        }

        /// <summary>Sequence number from a header even when the payload fails its checksum (to tell "newest copy was lost").</summary>
        static long PeekHeaderSequenceLoose(ISaveStore store, string key)
        {
            string text;
            try { text = store.Read(key); } catch (Exception) { return -1; }
            if (string.IsNullOrEmpty(text)) return -1;
            int nl = text.IndexOf('\n');
            string head = nl > 0 ? text.Substring(0, nl) : text;
            string[] p = head.Trim().Split(' ');
            long seq;
            if (p.Length >= 4 && p[0] == Magic && long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out seq)) return seq;
            return long.MaxValue;   // unreadable header: assume it was the newest
        }

        public static void DeleteSlot(ISaveStore store, string slot)
        {
            store.Delete(KeyA(slot)); store.Delete(KeyB(slot)); store.Delete(KeyBackup(slot));
        }

        public static bool SlotExists(ISaveStore store, string slot)
        {
            return store.Read(KeyA(slot)) != null || store.Read(KeyB(slot)) != null || store.Read(KeyBackup(slot)) != null;
        }
    }
}
