using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed partial class Game
    {
        // ------------------------------------------------------------------ grid queries

        public int Depth { get { return S.facility.dug.Count; } }

        public int MaxDepth { get { return HasFeat("deepdig2") ? 16 : (HasFeat("deepdig1") ? 9 : 5); } }

        public bool IsDug(int x, int y)
        {
            var f = S.facility;
            if (y < 0 || y >= f.dug.Count || x < 0 || x >= f.cols) return false;
            return (f.dug[y] & (1 << x)) != 0;
        }

        public Room RoomAt(int x, int y)
        {
            var rooms = S.facility.rooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                if (r.y != y) continue;
                var def = RoomData.Get(r.def);
                int w = def != null ? def.w : 1;
                if (x >= r.x && x < r.x + w) return r;
            }
            return null;
        }

        public Room RoomById(int id)
        {
            var rooms = S.facility.rooms;
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].id == id) return rooms[i];
            return null;
        }

        public Room RoomOfDef(string def)
        {
            var rooms = S.facility.rooms;
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].def == def) return rooms[i];
            return null;
        }

        public int CountRooms(string def)
        {
            int n = 0;
            var rooms = S.facility.rooms;
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].def == def) n++;
            return n;
        }

        public int CommandLevel
        {
            get { var r = RoomOfDef("command"); return r == null ? 1 : r.level; }
        }

        /// <summary>Best room (highest level, running) offering a gameplay function such as "mutate" or "train".</summary>
        public Room RoomWithFunc(string func)
        {
            Room best = null;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var r = S.facility.rooms[i];
                var def = RoomData.Get(r.def);
                if (def == null || def.func != func || !RoomRunning(r)) continue;
                if (best == null || r.level > best.level) best = r;
            }
            return best;
        }

        public bool JobInRoom(int roomId, string kind)
        {
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].room == roomId && S.jobs[i].kind == kind) return true;
            return false;
        }

        /// <summary>Geological feature of a cell: "" | ore | spring | fungus | crystal | ruin | hotrock | void. Deterministic per save.</summary>
        public string CellFeature(int x, int y)
        {
            if (y < 1 || x == S.facility.shaftX) return "";
            uint h = Rng.Mix(Rng.Mix(S.seed, (uint)(x * 7919 + 13)), (uint)(y * 104729 + 7));
            float r = (h % 10000) / 10000f;
            float acc = 0;
            if ((acc += 0.07f) > r) return "ore";
            if (y >= 2 && y <= 7 && (acc += 0.05f) > r) return "spring";
            if (y >= 3 && (acc += 0.06f) > r) return "fungus";
            if (y >= 5 && (acc += 0.06f) > r) return "crystal";
            if (y >= 7 && (acc += 0.06f) > r) return "ruin";
            if (y >= 8 && (acc += 0.06f) > r) return "hotrock";
            if (y >= 11 && (acc += 0.06f) > r) return "void";
            return "";
        }

        public static string FeatureName(string f)
        {
            switch (f)
            {
                case "ore": return "Ore seam: +12% to scrap, materials and ammunition rooms";
                case "spring": return "Underground spring: +15% to water and hydroponics";
                case "fungus": return "Fungal grotto: +15% to biological rooms";
                case "crystal": return "Crystal vein: +12% to reactors, servers and shields";
                case "ruin": return "Alien ruin: +12% to laboratories";
                case "hotrock": return "Geothermal vent: +18% to reactors";
                case "void": return "Reality thin-spot: +15% to portals and forbidden science";
                default: return "";
            }
        }

        public static string StratumName(int y)
        {
            if (y <= 1) return "Pre-war concrete";
            if (y <= 4) return "Clay and rubble";
            if (y <= 8) return "Bedrock";
            if (y <= 12) return "Crystal caverns";
            return "The Bit Nobody Mapped";
        }

        // ------------------------------------------------------------------ construction crews

        public int BuildCrews { get { return 2 + (int)Mod("slots.build"); } }

        public int BusyCrews
        {
            get
            {
                int n = 0;
                for (int i = 0; i < S.jobs.Count; i++)
                {
                    string k = S.jobs[i].kind;
                    if (k == "build" || k == "upgrade" || k == "dig" || k == "repair") n++;
                }
                return n;
            }
        }

        // ------------------------------------------------------------------ excavation

        public string DigBlocker(int x, int y)
        {
            var f = S.facility;
            if (x < 0 || x >= f.cols || y < 0) return "Out of bounds.";
            if (IsDug(x, y)) return "Already excavated.";
            if (y >= MaxDepth) return y >= 16 ? "That's as deep as anyone should go." : "Too deep. Research better excavation first.";
            if (y > f.dug.Count) return "Dig the level above first.";
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].kind == "dig" && S.jobs[i].x == x && S.jobs[i].y == y) return "Already being excavated.";
            if (x == f.shaftX)
            {
                if (y > 0 && !IsDug(x, y - 1)) return "Extend the lift shaft from above.";
            }
            else
            {
                if (y >= f.dug.Count) return "Sink the lift shaft to this level first.";
                if (!IsDug(x - 1, y) && !IsDug(x + 1, y)) return "Dig outwards from the lift shaft.";
            }
            if (BusyCrews >= BuildCrews) return "All construction crews are busy.";
            if (!CanAfford(DigCost(y))) return "Not enough " + CostText(DigCost(y)) + ".";
            return null;
        }

        public Dictionary<string, double> DigCost(int y)
        {
            double c = Math.Round(B.digBaseCost * Math.Pow(B.digDepthGrowth, Math.Max(0, y - 1)));
            var d = new Dictionary<string, double> { { "scrap", c } };
            if (y >= 5) d["materials"] = Math.Round(c * 0.5);
            return d;
        }

        public long DigDuration(int y)
        {
            float dig = 0;
            for (int i = 0; i < S.aliens.Count; i++) if (S.aliens[i].busy == "") dig = Math.Max(dig, AlienStats(S.aliens[i]).Get("dig"));
            double sec = B.digBaseSec * Math.Pow(B.digDepthGrowth, Math.Max(0, y - 1)) / (1.0 + dig * 0.04);
            return Duration(sec, "dig.speed");
        }

        public bool StartDig(int x, int y)
        {
            string why = DigBlocker(x, y);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(DigCost(y));
            S.jobs.Add(new Job { id = NewId(), kind = "dig", start = S.clock, end = S.clock + DigDuration(y), x = x, y = y, seed = R.NextU() });
            Sfx("dig");
            return true;
        }

        void FinishDig(Job j)
        {
            var f = S.facility;
            while (f.dug.Count <= j.y) f.dug.Add(0);
            f.dug[j.y] |= 1 << j.x;
            AddStat("dug");
            AddStat("depth", 0);
            S.stats["depth"] = Math.Max(Stat("depth"), f.dug.Count);
            var rng = new Rng(j.seed);
            string feat = CellFeature(j.x, j.y);
            float find = 0.22f + 0.02f * j.y;
            for (int i = 0; i < S.aliens.Count; i++) find += AlienStats(S.aliens[i]).Get("dig.find") * 0.5f;
            if (feat != "")
            {
                AddLog("discovery", "Excavation at level " + (j.y + 1) + " uncovered something. " + FeatureName(feat) + ".");
                Toast("Discovery! " + FeatureName(feat), "good");
            }
            else if (rng.Chance(find))
            {
                string res = j.y >= 9 ? rng.Pick("circuits", "data", "dna", "materials") : (j.y >= 4 ? rng.Pick("materials", "scrap", "data", "biomass") : rng.Pick("scrap", "materials", "vouchers"));
                double amt = Math.Round((20 + j.y * 12) * (res == "circuits" ? 0.25 : 1.0));
                Gain(res, amt, true);
                Toast("The diggers struck " + Fmt.Num(amt) + " " + RoomData.ResName(res) + ".", "good");
            }
            if (j.x == f.shaftX && j.y >= 2) AddLog("info", "The lift shaft now reaches level " + (j.y + 1) + ": " + StratumName(j.y) + ".");
            Sfx("build_done");
        }

        // ------------------------------------------------------------------ building

        /// <summary>Why a room type cannot be built at all right now (null = available in the catalogue).</summary>
        public string RoomLocked(RoomDef def)
        {
            if (def.cmd > CommandLevel) return "Needs Command Centre level " + def.cmd + ".";
            if (!Researched(def.unlock)) { var r = ResearchData.Get(def.unlock); return "Needs research: " + (r != null ? r.name : def.unlock) + "."; }
            if (CountRooms(def.id) >= def.max) return def.max == 1 ? "Only one allowed." : "Limit of " + def.max + " reached.";
            if (S.facility.rooms.Count >= RoomCap()) return "The facility is at capacity (" + RoomCap() + " rooms). Upgrade the Command Centre.";
            return null;
        }

        /// <summary>How many rooms the facility can support. Grows with the Command Centre.</summary>
        public int RoomCap() { return B.roomCapBase + B.roomCapPerCommand * CommandLevel + (int)Mod("rooms.cap"); }

        public string PlaceBlocker(RoomDef def, int x, int y, int ignoreRoomId = -1)
        {
            var f = S.facility;
            for (int dx = 0; dx < def.w; dx++)
            {
                int cx = x + dx;
                if (cx < 0 || cx >= f.cols) return "Doesn't fit.";
                if (cx == f.shaftX) return "The lift shaft is in the way.";
                if (!IsDug(cx, y)) return "Excavate here first.";
                var other = RoomAt(cx, y);
                if (other != null && other.id != ignoreRoomId) return "Occupied.";
                for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].kind == "dig" && S.jobs[i].x == cx && S.jobs[i].y == y) return "Still being excavated.";
            }
            return null;
        }

        public string BuildBlocker(RoomDef def, int x, int y)
        {
            string locked = RoomLocked(def);
            if (locked != null) return locked;
            string place = PlaceBlocker(def, x, y);
            if (place != null) return place;
            if (BusyCrews >= BuildCrews) return "All construction crews are busy.";
            if (!CanAfford(def.cost)) return "Not enough resources.";
            return null;
        }

        public Room StartBuild(string defId, int x, int y)
        {
            var def = RoomData.Get(defId);
            if (def == null) return null;
            string why = BuildBlocker(def, x, y);
            if (why != null) { Toast(why, "bad"); return null; }
            Pay(def.cost);
            var room = new Room { id = NewId(), def = defId, x = x, y = y, level = 1, state = "building" };
            S.facility.rooms.Add(room);
            S.jobs.Add(new Job { id = NewId(), kind = "build", room = room.id, def = defId, start = S.clock, end = S.clock + Duration(def.buildSec, "build.speed"), x = x, y = y });
            if (!S.codex.seenRooms.Contains(defId)) S.codex.seenRooms.Add(defId);
            Sfx("build_start");
            Touch();
            return room;
        }

        void FinishBuild(Job j)
        {
            var room = RoomById(j.room);
            if (room == null) return;
            room.state = "active";
            var def = RoomData.Get(room.def);
            AddStat("built");
            S.stats["rooms"] = S.facility.rooms.Count;
            string name = def != null ? def.name : room.def;
            AddLog("good", "Construction complete: " + name + ".");
            Dave("build_done", "room", name);
            Sfx("build_done");
            Emit("haptic", "medium");
            Touch();
            if (Mod("auto.assign") > 0) AutoAssign();
        }

        // ------------------------------------------------------------------ upgrades

        static readonly double[][] commandUpgrades =
        {
            // scrap, materials, circuits, vouchers, seconds   (index = current level - 1)
            new double[] { 220, 160, 0, 200, 600 },
            new double[] { 900, 800, 40, 1000, 14400 },
            new double[] { 2600, 2400, 160, 3000, 57600 },
            new double[] { 7000, 7000, 500, 9000, 172800 },
        };

        public Dictionary<string, double> UpgradeCost(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null) return new Dictionary<string, double>();
            if (def.id == "command")
            {
                var row = commandUpgrades[Math.Min(commandUpgrades.Length - 1, room.level - 1)];
                var d = new Dictionary<string, double> { { "scrap", row[0] }, { "materials", row[1] }, { "vouchers", row[3] } };
                if (row[2] > 0) d["circuits"] = row[2];
                return d;
            }
            double f = Math.Pow(B.upgradeCostGrowth, room.level) * Math.Max(0.5, 1.0 + Mod("upgrade.cost"));
            var cost = Scale(def.cost, f);
            if (!cost.ContainsKey("materials")) cost["materials"] = Math.Ceiling(15 * f);
            return cost;
        }

        public long UpgradeDuration(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null) return 1000;
            if (def.id == "command") return Duration(commandUpgrades[Math.Min(commandUpgrades.Length - 1, room.level - 1)][4], "build.speed");
            return Duration(Math.Max(20, def.buildSec) * Math.Pow(B.upgradeTimeGrowth, room.level), "build.speed");
        }

        public string UpgradeBlocker(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null) return "Unknown room.";
            if (room.state != "active") return room.state == "damaged" ? "Repair it first." : "Busy.";
            if (room.level >= B.maxRoomLevel) return "Fully upgraded.";
            if (def.id == "corridor") return "It's a corridor.";
            if (def.id != "command" && room.level >= CommandLevel + 1) return "Upgrade the Command Centre first.";
            if (def.id == "command")
            {
                int need = 4 + room.level * 4;
                if (S.facility.rooms.Count < need) return "Needs " + need + " rooms in the facility.";
            }
            if (BusyCrews >= BuildCrews) return "All construction crews are busy.";
            if (!CanAfford(UpgradeCost(room))) return "Not enough resources.";
            return null;
        }

        public bool StartUpgrade(Room room)
        {
            string why = UpgradeBlocker(room);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(UpgradeCost(room));
            room.state = "upgrading";
            S.jobs.Add(new Job { id = NewId(), kind = "upgrade", room = room.id, def = room.def, start = S.clock, end = S.clock + UpgradeDuration(room) });
            Sfx("build_start");
            return true;
        }

        void FinishUpgrade(Job j)
        {
            var room = RoomById(j.room);
            if (room == null) return;
            room.level = Math.Min(B.maxRoomLevel, room.level + 1);
            room.state = "active";
            var def = RoomData.Get(room.def);
            string name = def != null ? def.name : room.def;
            AddStat("built"); AddStat("upgraded");
            AddLog("good", name + " upgraded to level " + room.level + ".");
            Dave("upgrade_done", "room", name, "level", room.level.ToString());
            Sfx("upgrade_done");
            Emit("haptic", "medium");
            Touch();
            if (def != null && def.id == "command") Toast("Command Centre level " + room.level + ": new rooms available.", "good");
        }

        public bool CanSpecialise(Room room)
        {
            var def = RoomData.Get(room.def);
            return def != null && def.specs.Length > 0 && room.level >= 3 && room.spec == "";
        }

        public bool ChooseSpec(Room room, string specId)
        {
            var spec = RoomData.Spec(specId);
            if (spec == null || spec.room != room.def || !CanSpecialise(room)) return false;
            room.spec = specId;
            AddLog("info", RoomData.Get(room.def).name + " is now specialised: " + spec.name + ".");
            Sfx("ui_stamp");
            Touch();
            return true;
        }

        // ------------------------------------------------------------------ demolish / relocate / repair

        public string DemolishBlocker(Room room)
        {
            // A stale reference (double tap, a menu left open): the room has already gone, and must not be refunded again.
            if (room == null || !S.facility.rooms.Contains(room)) return "That room is no longer there.";
            if (room.def == "command") return "You can't demolish the Command Centre. DAVE lives there.";
            if (room.state == "building" || room.state == "upgrading") return "Wait for the crew to finish.";
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].room == room.id) return "There's work in progress here.";
            for (int i = 0; i < S.aliens.Count; i++) if (S.aliens[i].room == room.id) return "Move the specimens out first.";
            return null;
        }

        public bool Demolish(Room room)
        {
            string why = DemolishBlocker(room);
            if (why != null) { Toast(why, "bad"); return false; }
            var def = RoomData.Get(room.def);
            ClearRoomStaff(room);
            if (def != null) Grant(Scale(def.cost, B.demolishRefund * room.level), false);
            S.facility.rooms.Remove(room);
            S.stats["rooms"] = S.facility.rooms.Count;
            Sfx("boom");
            Touch();
            return true;
        }

        public Dictionary<string, double> MoveCost(Room room)
        {
            var def = RoomData.Get(room.def);
            var c = Scale(def != null ? def.cost : null, 0.2 * room.level);
            // a room that cost nothing to build (the Command Centre's cost is a zero-scrap entry) still costs a removal crew
            var paid = new List<string>();
            foreach (var kv in c) if (kv.Value <= 0) paid.Add(kv.Key);
            foreach (var k in paid) c.Remove(k);
            if (c.Count == 0) c["scrap"] = 20;
            return c;
        }

        public string MoveBlocker(Room room, int x, int y)
        {
            var def = RoomData.Get(room.def);
            if (def == null) return "Unknown room.";
            if (room.state != "active") return "Only working rooms can be relocated.";
            string place = PlaceBlocker(def, x, y, room.id);
            if (place != null) return place;
            if (!CanAfford(MoveCost(room))) return "Relocation costs " + CostText(MoveCost(room)) + ".";
            return null;
        }

        public bool Move(Room room, int x, int y)
        {
            string why = MoveBlocker(room, x, y);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(MoveCost(room));
            room.x = x; room.y = y;
            Sfx("build_done");
            Touch();
            return true;
        }

        public Dictionary<string, double> RepairCost(Room room)
        {
            return new Dictionary<string, double> { { "materials", Math.Ceiling(room.damage * 0.5 * room.level) }, { "scrap", Math.Ceiling(room.damage * 0.4 * room.level) } };
        }

        public long RepairDuration(Room room)
        {
            float best = 0;
            for (int i = 0; i < S.humans.Count; i++) if (IsHumanAvailable(S.humans[i])) best = Math.Max(best, HumanMods(S.humans[i]).Get("repair"));
            return Duration(room.damage * 2.4 * Math.Sqrt(room.level) / (1.0 + best), "repair.speed");
        }

        public string RepairBlocker(Room room)
        {
            if (room.state != "damaged") return "Nothing to repair.";
            if (JobInRoom(room.id, "repair")) return "Already being repaired.";
            if (BusyCrews >= BuildCrews) return "All construction crews are busy.";
            if (!CanAfford(RepairCost(room))) return "Not enough " + CostText(RepairCost(room)) + ".";
            return null;
        }

        public bool StartRepair(Room room, bool useKit = false)
        {
            if (useKit && room.state == "damaged" && Stock("repairkit") > 0 && !JobInRoom(room.id, "repair"))
            {
                AddStock("repairkit", -1);
                FinishRepairRoom(room);
                return true;
            }
            string why = RepairBlocker(room);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(RepairCost(room));
            S.jobs.Add(new Job { id = NewId(), kind = "repair", room = room.id, start = S.clock, end = S.clock + RepairDuration(room) });
            Sfx("repair");
            return true;
        }

        void FinishRepairRoom(Room room)
        {
            room.state = "active";
            room.damage = 0;
            AddStat("repairs");
            // Credit the handiest available engineer: it's their ambition fuel.
            Human best = null; float bv = -1;
            for (int i = 0; i < S.humans.Count; i++)
            {
                var h = S.humans[i];
                if (!IsHumanAvailable(h)) continue;
                float v = EffectiveAttr(h, Attr.Tec) + HumanMods(h).Get("repair") * 10;
                if (v > bv) { bv = v; best = h; }
            }
            if (best != null) { best.repairs++; GiveHumanXp(best, 20); }
            var def = RoomData.Get(room.def);
            string name = def != null ? def.name : room.def;
            AddLog("good", name + " has been repaired.");
            Dave("repair_done", "room", name);
            Sfx("build_done");
            Touch();
        }

        /// <summary>Damages a room (used by incidents and lost defences). Never destroys it.</summary>
        public void DamageRoom(Room room, int amount)
        {
            if (room == null || room.state == "building" || amount <= 0) return;
            if (room.state == "upgrading") return;
            room.damage = Math.Min(100, room.damage + amount);
            room.state = "damaged";
            Touch();
            if (Mod("auto.repair") > 0 && RepairBlocker(room) == null) StartRepair(room);
        }

        // ------------------------------------------------------------------ staffing

        public string AssignBlocker(Human h, Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null || SlotsOf(room) == 0) return "This room doesn't need staff.";
            if (room.state == "building") return "Still under construction.";
            if (room.staff.Contains(h.id)) return "Already working here.";
            if (room.staff.Count >= SlotsOf(room)) return "No free posts.";
            if (h.busy != "") return h.name + " is busy.";
            return null;
        }

        public bool Assign(int humanId, int roomId)
        {
            var h = HumanById(humanId);
            var room = RoomById(roomId);
            if (h == null || room == null) return false;
            if (AssignBlocker(h, room) != null) return false;
            Unassign(humanId);
            room.staff.Add(humanId);
            h.room = roomId;
            Touch();
            return true;
        }

        public void Unassign(int humanId)
        {
            var h = HumanById(humanId);
            if (h == null) return;
            if (h.room >= 0)
            {
                var old = RoomById(h.room);
                if (old != null) old.staff.Remove(humanId);
            }
            h.room = -1;
            Touch();
        }

        void ClearRoomStaff(Room room)
        {
            for (int i = 0; i < room.staff.Count; i++) { var h = HumanById(room.staff[i]); if (h != null) h.room = -1; }
            room.staff.Clear();
            for (int i = 0; i < room.guests.Count; i++) { var a = AlienById(room.guests[i]); if (a != null) a.work = -1; }
            room.guests.Clear();
            for (int i = 0; i < room.bots.Count; i++) { var b = RobotById(room.bots[i]); if (b != null) b.room = -1; }
            room.bots.Clear();
        }

        /// <summary>
        /// Puts every idle, available human into the free post where they are worth the most. Keeping people alive
        /// comes first: while food or water is being used faster than it is made, or the reactors cannot carry the
        /// load, a free post in a room that makes the short essential outranks every other post. The shortage is
        /// read again after each placement, so one extra pair of hands in Hydroponics does not drag everybody else
        /// in after it. Nobody who already has a post is moved.
        /// </summary>
        public int AutoAssign()
        {
            int placed = 0;
            for (int guard = 0; guard < 64; guard++)
            {
                bool anyIdle = false;
                for (int i = 0; i < S.humans.Count && !anyIdle; i++) { var h = S.humans[i]; anyIdle = h.room < 0 && h.busy == "" && IsHumanAvailable(h); }
                if (!anyIdle) break;
                bool foodShort = NetRate("food") < 0, waterShort = NetRate("water") < 0, powerShort = PowerSupply() < PowerDemand();
                Human bestH = null; Room bestR = null; float bestV = 0;
                for (int i = 0; i < S.humans.Count; i++)
                {
                    var h = S.humans[i];
                    if (h.room >= 0 || h.busy != "" || !IsHumanAvailable(h)) continue;
                    for (int k = 0; k < S.facility.rooms.Count; k++)
                    {
                        var room = S.facility.rooms[k];
                        if (room.state == "building" || room.staff.Count >= SlotsOf(room)) continue;
                        var def = RoomData.Get(room.def);
                        if (def == null) continue;
                        // Essentials first: empty food/water/power rooms outrank everything.
                        float urgency = room.staff.Count == 0 ? 1.5f : 1f;
                        if (def.prod == "food" || def.prod == "water" || def.power < 0) urgency *= 1.4f;
                        if ((foodShort && def.prod == "food") || (waterShort && def.prod == "water") || (powerShort && def.power < 0)) urgency *= ShortageUrgency;
                        float v = WorkerValue(h, def, room) * urgency;
                        if (v > bestV) { bestV = v; bestH = h; bestR = room; }
                    }
                }
                if (bestH == null) break;
                Assign(bestH.id, bestR.id);
                placed++;
            }
            return placed;
        }

        /// <summary>How much a free post in a room that makes an essential in deficit is worth compared with the same post in plenty.</summary>
        const float ShortageUrgency = 6f;

        public bool PostAlien(int alienId, int roomId)
        {
            var a = AlienById(alienId);
            if (a == null) return false;
            if (a.work >= 0) { var old = RoomById(a.work); if (old != null) old.guests.Remove(alienId); a.work = -1; }
            var room = RoomById(roomId);
            if (room != null && room.state != "building" && room.guests.Count < 2 && SlotsOf(room) > 0)
            {
                room.guests.Add(alienId); a.work = roomId;
            }
            Touch();
            return a.work == roomId;
        }

        public bool PostRobot(int robotId, int roomId)
        {
            var b = RobotById(robotId);
            if (b == null) return false;
            if (b.room >= 0) { var old = RoomById(b.room); if (old != null) old.bots.Remove(robotId); b.room = -1; }
            var room = RoomById(roomId);
            if (room != null && room.state != "building" && room.bots.Count < 2 && SlotsOf(room) > 0)
            {
                room.bots.Add(robotId); b.room = roomId;
            }
            Touch();
            return b.room == roomId;
        }

        // ------------------------------------------------------------------ timed jobs

        public Job JobById(int id)
        {
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].id == id) return S.jobs[i];
            return null;
        }

        public Job JobFor(int roomId)
        {
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].room == roomId) return S.jobs[i];
            return null;
        }

        public Job JobOfUnit(string unitRef)
        {
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].unit == unitRef || S.jobs[i].unit2 == unitRef) return S.jobs[i];
            return null;
        }

        public int CountJobs(string kind)
        {
            int n = 0;
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].kind == kind) n++;
            return n;
        }

        /// <summary>0..1 progress of a job.</summary>
        public float Progress(Job j)
        {
            if (j.done || j.end <= j.start) return 1f;
            return Math.Max(0f, Math.Min(1f, (S.clock - j.start) / (float)(j.end - j.start)));
        }

        public double Remaining(Job j) { return j.done ? 0 : Math.Max(0, (j.end - S.clock) / 1000.0); }

        /// <summary>Jobs that have finished and are waiting for the player (reveals, hatchings…).</summary>
        public int ReadyCount()
        {
            int n = 0;
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].done) n++;
            for (int i = 0; i < S.expeditions.Count; i++) if (S.expeditions[i].state == "back") n++;
            return n;
        }

        void CompleteDueJobs()
        {
            // Finish in chronological order so chained effects are stable regardless of step size.
            for (int guard = 0; guard < 500; guard++)
            {
                Job next = null;
                for (int i = 0; i < S.jobs.Count; i++)
                {
                    var j = S.jobs[i];
                    if (j.done || j.end > S.clock) continue;
                    if (next == null || j.end < next.end) next = j;
                }
                if (next == null) break;
                FinishJob(next);
            }
        }

        void FinishJob(Job j)
        {
            bool remove = true;
            switch (j.kind)
            {
                case "dig": FinishDig(j); break;
                case "build": FinishBuild(j); break;
                case "upgrade": FinishUpgrade(j); break;
                case "repair": { var room = RoomById(j.room); if (room != null) FinishRepairRoom(room); break; }
                case "research": FinishResearch(j); break;
                case "train": FinishTraining(j); break;
                case "craft": FinishCraft(j); break;
                case "robot": FinishRobot(j); break;
                case "mutate":
                case "breed":
                case "clone":
                    // These wait for the player: the reveal is the reward.
                    j.done = true; remove = false;
                    OnLabJobReady(j);
                    break;
                default: break;
            }
            if (remove) S.jobs.Remove(j);
        }

        /// <summary>Rewarded-ad style trim: knocks a capped fraction off a running timer. Returns seconds removed.</summary>
        public double TrimJob(Job j)
        {
            if (j == null || j.done || j.adBoosted) return 0;
            double remaining = (j.end - S.clock) / 1000.0;
            double cut = Math.Min(remaining * B.adSkipFraction + 30, B.adSkipMaxMin * 60);
            cut = Math.Min(cut, remaining);
            j.end -= (long)(cut * 1000);
            j.adBoosted = true;
            CompleteDueJobs();
            return cut;
        }
    }
}
