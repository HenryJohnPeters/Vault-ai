using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>Why a room is producing what it is producing – shown in the room inspector.</summary>
    public struct RoomEff
    {
        public float staff, power, adjacency, spec, global, input, total;
        public bool running;
    }

    public sealed partial class Game
    {
        // ------------------------------------------------------------------ stockpile

        public double Res(string id)
        {
            double v;
            return S.res.TryGetValue(id, out v) ? v : 0;
        }

        public int Stock(string id)
        {
            int v;
            return S.stock.TryGetValue(id, out v) ? v : 0;
        }

        public void AddStock(string id, int n)
        {
            int v;
            S.stock.TryGetValue(id, out v);
            S.stock[id] = Math.Max(0, v + n);
        }

        public double Cap(string id)
        {
            var def = RoomData.Res(id);
            if (def == null) return 999999;
            double cap;
            switch (def.capKind)
            {
                case "basic": cap = B.baseCapBasic; break;
                case "build": cap = B.baseCapBuild; break;
                case "science": cap = B.baseCapScience; break;
                case "advanced": cap = B.baseCapAdvanced; break;
                default: cap = B.baseCapVouchers; break;
            }
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                if (room.state == "building") continue;
                var rd = RoomData.Get(room.def);
                double c;
                if (rd != null && rd.caps.TryGetValue(id, out c)) cap += c * room.level;
            }
            return Math.Floor(cap * (1.0 + Mod("cap.all")) + Mod("cap." + id));
        }

        /// <summary>Adds a resource, clamped to storage. Returns the amount actually stored.</summary>
        public double Gain(string id, double amount, bool ignoreCap = false)
        {
            if (!(amount > 0)) return 0;            // also rejects NaN, which would otherwise poison the store
            double cur = Res(id);
            // "ignoreCap" rewards (loot, objectives) may overfill storage, but only so far.
            double cap = Math.Max(ignoreCap ? Cap(id) * B.overflowCap : Cap(id), cur);
            double next = Math.Min(cap, cur + amount);
            S.res[id] = next;
            return next - cur;
        }

        public void Lose(string id, double amount)
        {
            if (!(amount > 0)) return;              // also rejects NaN
            S.res[id] = Math.Max(0, Res(id) - amount);
        }

        public bool CanAfford(Dictionary<string, double> cost)
        {
            if (cost == null) return true;
            foreach (var kv in cost)
            {
                if (RoomData.Res(kv.Key) != null) { if (Res(kv.Key) + 1e-6 < kv.Value) return false; }
                else if (Stock(kv.Key) < kv.Value) return false;
            }
            return true;
        }

        public bool Pay(Dictionary<string, double> cost)
        {
            if (!CanAfford(cost)) return false;
            if (cost == null) return true;
            foreach (var kv in cost)
            {
                if (RoomData.Res(kv.Key) != null) Lose(kv.Key, kv.Value);
                else AddStock(kv.Key, -(int)kv.Value);
            }
            return true;
        }

        /// <summary>Grants a reward dictionary that may mix resources and stock items.</summary>
        public void Grant(Dictionary<string, double> reward, bool ignoreCap = true)
        {
            if (reward == null) return;
            foreach (var kv in reward)
            {
                if (RoomData.Res(kv.Key) != null) Gain(kv.Key, kv.Value, ignoreCap);
                else AddStock(kv.Key, (int)kv.Value);
            }
        }

        public static Dictionary<string, double> Scale(Dictionary<string, double> cost, double f)
        {
            var d = new Dictionary<string, double>();
            if (cost != null) foreach (var kv in cost) d[kv.Key] = Math.Ceiling(kv.Value * f);
            return d;
        }

        public static string CostText(Dictionary<string, double> cost)
        {
            if (cost == null || cost.Count == 0) return "Free";
            var sb = new System.Text.StringBuilder();
            foreach (var kv in cost)
            {
                if (kv.Value <= 0) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(Fmt.Num(kv.Value)).Append(' ').Append(RoomData.ResName(kv.Key));
            }
            return sb.Length == 0 ? "Free" : sb.ToString();
        }

        // ------------------------------------------------------------------ rooms: running state & efficiency

        public bool RoomRunning(Room room)
        {
            return (room.state == "active" || room.state == "upgrading") && room.offlineUntil <= S.clock;
        }

        public float LevelMult(Room room) { return 1f + B.levelProdBonus * (room.level - 1); }

        public int SlotsOf(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null || def.slots <= 0) return 0;
            return def.slots + (room.level >= 3 ? 1 : 0) + (room.level >= 5 ? 1 : 0);
        }

        /// <summary>0..2: how well the room's posts are filled, weighted by each worker's relevant attribute.</summary>
        public float StaffFactor(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null) return 0;
            int slots = SlotsOf(room);
            if (slots == 0) return 1f;
            float sum = 0;
            for (int i = 0; i < room.staff.Count; i++)
            {
                var h = HumanById(room.staff[i]);
                if (h == null || !IsHumanAvailable(h)) continue;
                sum += WorkerValue(h, def, room);
            }
            float f = sum / slots;
            // Helpers: aliens and robots posted to the room.
            for (int i = 0; i < room.guests.Count; i++)
            {
                var a = AlienById(room.guests[i]);
                if (a == null || a.busy != "" || a.injuredUntil > S.clock) continue;
                var st = AlienStats(a);
                float skill = def.func == "research" || HasTag(def, "lab") ? st.Get("research") : (def.prod == "scrap" || def.prod == "materials" ? st.Get("dig") + st.Get("gather") : st.Get("gather"));
                f += Math.Min(0.6f, 0.08f + skill * 0.025f);
            }
            for (int i = 0; i < room.bots.Count; i++)
            {
                var b = RobotById(room.bots[i]);
                if (b == null || b.busy != "" || b.injuredUntil > S.clock) continue;
                f += 0.2f + 0.02f * b.level + ItemChipMod(b, "work");
            }
            // Automatic systems keep things ticking over with nobody at the controls; essentials more so.
            bool essential = def.prod == "food" || def.prod == "water" || def.power < 0;
            float floor = Mod("auto.floor") + (essential ? B.essentialFloor : B.understaffedFloor);
            if (f < floor) f = floor;
            return Math.Min(2.2f, f);
        }

        float ItemChipMod(Robot b, string key)
        {
            var chip = ItemData.Chip(b.chip);
            float v;
            return chip != null && chip.mods.TryGetValue(key, out v) ? v : 0f;
        }

        static bool HasTag(RoomDef def, string tag)
        {
            for (int i = 0; i < def.tags.Length; i++) if (def.tags[i] == tag) return true;
            return false;
        }

        /// <summary>One worker's contribution to a room (1.0 = a solid, average employee).</summary>
        public float WorkerValue(Human h, RoomDef def, Room room)
        {
            var hm = HumanMods(h);
            float attr = EffectiveAttr(h, def.attr);
            float v = 0.55f + attr * 0.07f;
            float work = 1f + hm.Get("work");
            for (int i = 0; i < def.tags.Length; i++) work += hm.Get("work." + def.tags[i]);
            if (def.func == "research" || HasTag(def, "science") || HasTag(def, "lab")) work += hm.Get("research");
            if (hm.Get("teapowered") > 0 && Res("water") < 20) work -= 0.06f;
            v *= Math.Max(0.3f, work);
            v *= 0.75f + Math.Max(0, Math.Min(100, h.morale)) / 100f * 0.4f;
            if (Res("food") <= 0 || Res("water") <= 0) v *= 0.6f;
            return Math.Min(2.2f, v);
        }

        /// <summary>Layout matters: liked neighbours help, disliked neighbours and missing links hurt.</summary>
        public float Adjacency(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null) return 1f;
            float f = 1f;
            var seen = new List<int>();
            for (int dx = 0; dx < def.w; dx++)
            {
                CheckNeighbour(room, def, room.x + dx, room.y - 1, seen, ref f);
                CheckNeighbour(room, def, room.x + dx, room.y + 1, seen, ref f);
            }
            CheckNeighbour(room, def, room.x - 1, room.y, seen, ref f);
            CheckNeighbour(room, def, room.x + def.w, room.y, seen, ref f);
            // Geological features under the room.
            for (int dx = 0; dx < def.w; dx++) f += FeatureBonus(def, CellFeature(room.x + dx, room.y));
            return Math.Max(0.5f, Math.Min(1.8f, f));
        }

        void CheckNeighbour(Room room, RoomDef def, int x, int y, List<int> seen, ref float f)
        {
            var n = RoomAt(x, y);
            if (n == null || n.id == room.id || seen.Contains(n.id) || n.state == "building") return;
            seen.Add(n.id);
            var nd = RoomData.Get(n.def);
            if (nd == null) return;
            for (int i = 0; i < def.likes.Length; i++) if (HasTag(nd, def.likes[i])) { f += B.adjacencyBonus; break; }
            for (int i = 0; i < def.dislikes.Length; i++) if (HasTag(nd, def.dislikes[i])) { f -= B.adjacencyPenalty; break; }
        }

        static float FeatureBonus(RoomDef def, string feature)
        {
            switch (feature)
            {
                case "ore": return def.prod == "scrap" || def.prod == "materials" || def.prod == "ammo" ? 0.12f : 0f;
                case "crystal": return def.power < 0 || HasTag(def, "server") || HasTag(def, "shield") ? 0.12f : 0f;
                case "fungus": return HasTag(def, "bio") || def.prod == "biomass" || def.prod == "medicine" ? 0.15f : 0f;
                case "ruin": return def.func == "research" || HasTag(def, "lab") ? 0.12f : 0f;
                case "spring": return def.prod == "water" || HasTag(def, "hydro") ? 0.15f : 0f;
                case "hotrock": return def.power < 0 ? 0.18f : (HasTag(def, "living") ? -0.05f : 0f);
                case "void": return HasTag(def, "portal") || HasTag(def, "forbidden") || HasTag(def, "mutation") ? 0.15f : 0f;
                default: return 0f;
            }
        }

        public RoomEff Efficiency(Room room)
        {
            var e = new RoomEff();
            var def = RoomData.Get(room.def);
            e.running = def != null && RoomRunning(room);
            if (!e.running) return e;
            e.staff = StaffFactor(room);
            e.power = def.power > 0 ? PowerFactor() : 1f;
            e.adjacency = Adjacency(room);
            var spec = RoomData.Spec(room.spec);
            e.spec = spec != null ? spec.prodMult : 1f;
            e.global = 1f;
            if (def.prod != "") e.global += Mod("prod." + def.prod) + Mod("prod.all");
            if (ExtinctionOverdue()) e.global -= SiegePenalty;     // under siege: everyone is a bit distracted
            e.input = 1f;
            if (def.eat != "" && Res(def.eat) <= 0.01) e.input = 0f;
            e.total = e.staff * e.power * e.adjacency * e.spec * e.global * e.input * LevelMult(room);
            return e;
        }

        /// <summary>Units of the room's product per minute right now.</summary>
        public double RoomOutput(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null || def.prod == "" || !RoomRunning(room)) return 0;
            double rate = def.rate;
            if (def.func == "contain") rate = 0.08 * room.guestsInContainment(this);
            return rate * Efficiency(room).total;
        }

        // ------------------------------------------------------------------ power

        float powerSupply, powerDemand;
        long powerAt = -1;

        void ComputePower()
        {
            if (powerAt == S.clock && !modsDirty) return;
            powerAt = S.clock;
            float supply = 8f; // the emergency generator: always enough to keep the kettle on
            float demand = 0f;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                if (!RoomRunning(room)) continue;
                var def = RoomData.Get(room.def);
                if (def == null) continue;
                if (def.power < 0)
                {
                    var spec = RoomData.Spec(room.spec);
                    supply += (float)(-def.power) * LevelMult(room) * Math.Max(0.15f, StaffFactor(room)) * Adjacency(room) * (spec != null ? spec.prodMult : 1f);
                }
                else demand += (float)def.power * (1f + 0.3f * (room.level - 1));
            }
            for (int i = 0; i < S.aliens.Count; i++)
            {
                var a = S.aliens[i];
                if (a.busy.StartsWith("exp")) continue;
                float p = AlienStats(a).Get("power");
                if (p > 0) supply += p * (1f + 0.04f * (a.level - 1));
                else demand += -p;
            }
            for (int i = 0; i < S.robots.Count; i++)
            {
                var b = S.robots[i];
                var def = ItemData.Robot(b.model);
                if (def == null || b.busy.StartsWith("exp")) continue;
                int bat; b.parts.TryGetValue("battery", out bat);
                demand += def.power * Math.Max(0.4f, 1f - 0.15f * bat);
            }
            supply *= 1f + Mod("power.supply");
            demand *= Math.Max(0.3f, 1f + Mod("power.demand"));
            powerSupply = supply; powerDemand = demand;
        }

        public float PowerSupply() { ComputePower(); return powerSupply; }
        public float PowerDemand() { ComputePower(); return powerDemand; }

        /// <summary>1 when supply covers demand; falls towards 0.25 in a brown-out.</summary>
        public float PowerFactor()
        {
            ComputePower();
            if (powerDemand <= 0.01f) return 1f;
            return Math.Max(0.25f, Math.Min(1f, powerSupply / powerDemand));
        }

        // ------------------------------------------------------------------ rates for the HUD

        public double Upkeep(string res)
        {
            double u = 0;
            if (res == "food" || res == "water")
            {
                for (int i = 0; i < S.humans.Count; i++)
                {
                    var h = S.humans[i];
                    if (h.busy.StartsWith("exp")) continue;
                    float eat = 1f + HumanMods(h).Get("eat");
                    u += (res == "food" ? B.humanFood : B.humanWater) * Math.Max(0.3f, eat);
                }
                if (res == "food") u *= Math.Max(0.3, 1.0 + Mod("upkeep.food"));
            }
            else if (res == "biomass")
            {
                for (int i = 0; i < S.aliens.Count; i++)
                {
                    var a = S.aliens[i];
                    if (a.busy.StartsWith("exp")) continue;
                    u += B.alienBiomass * Math.Max(0.2f, 1f + AlienStats(a).Get("food"));
                }
            }
            return u;
        }

        /// <summary>Net change per minute of a resource (production − room inputs − upkeep).</summary>
        public double NetRate(string res)
        {
            double net = 0;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || !RoomRunning(room)) continue;
                if (def.prod == res) net += RoomOutput(room);
                if (def.eat == res && def.prod != "") net -= def.eatRate * LevelMult(room) * Math.Min(1f, StaffFactor(room));
            }
            net += Mod("flat." + res);
            net -= Upkeep(res);
            return net;
        }

        // ------------------------------------------------------------------ the production step

        /// <summary>Integrates production, upkeep, morale, experience and containment over a slice of time.</summary>
        void SimulateMinutes(double minutes)
        {
            if (minutes <= 0) return;
            float pf = PowerFactor();
            bool autoCollect = Mod("auto.collect") > 0;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || !RoomRunning(room)) continue;
                if (def.prod != "")
                {
                    double outPerMin = RoomOutput(room);
                    double amount = outPerMin * minutes;
                    if (def.eat != "" && amount > 0)
                    {
                        double need = def.eatRate * LevelMult(room) * Math.Min(1f, StaffFactor(room)) * minutes;
                        double have = Res(def.eat);
                        if (have < need) { amount *= need <= 0 ? 0 : have / need; need = have; }
                        Lose(def.eat, need);
                    }
                    if (amount > 0)
                    {
                        double stored = Gain(def.prod, amount);
                        AddStat("produced." + def.prod, stored);
                        // Bonus crates: a little extra that waits to be collected.
                        if (outPerMin > 0)
                        {
                            int cap = B.crateCap + room.level / 2;
                            if (room.buffer < cap) room.buffer = Math.Min(cap, room.buffer + minutes / B.crateEveryMin);
                        }
                    }
                }
                // Staff learn on the job.
                if (room.staff.Count > 0)
                {
                    float xp = (float)(B.workXpPerMin * minutes);
                    for (int k = 0; k < room.staff.Count; k++)
                    {
                        var h = HumanById(room.staff[k]);
                        if (h != null && IsHumanAvailable(h)) GiveHumanXpFraction(h, xp);
                    }
                }
            }
            if (autoCollect) CollectAll(true);

            double flatBio = Mod("flat.biomass") * minutes;
            if (flatBio > 0) Gain("biomass", flatBio);

            // Upkeep. Shortages hurt morale and output but never kill anyone.
            Lose("food", Upkeep("food") * minutes);
            Lose("water", Upkeep("water") * minutes);
            double bio = Upkeep("biomass") * minutes;
            if (Res("biomass") >= bio) Lose("biomass", bio);
            else
            {
                double missing = bio - Res("biomass");
                Lose("biomass", bio);
                Lose("food", missing * 1.5);   // hungry specimens raid the canteen
            }

            SimulateMorale(minutes);
            SimulateContainment(minutes);
            SimulateRelationships(minutes);
            SimulateRobots(minutes);
            SimulateRecruitment(minutes);
            SimulateHealing(minutes);
        }

        // ------------------------------------------------------------------ crates

        public int CratesIn(Room room) { return (int)Math.Floor(room.buffer + 1e-6); }

        public int TotalCrates()
        {
            int n = 0;
            for (int i = 0; i < S.facility.rooms.Count; i++) n += CratesIn(S.facility.rooms[i]);
            return n;
        }

        /// <summary>Collects a room's bonus crates. Returns the amount of its resource gained.</summary>
        public double Collect(Room room, bool silent = false)
        {
            var def = RoomData.Get(room.def);
            int crates = CratesIn(room);
            if (def == null || crates <= 0 || def.prod == "") return 0;
            double per = Math.Max(1, RoomOutputForCrate(room, def) * B.crateValueMin);
            double got = Gain(def.prod, per * crates);
            room.buffer = Math.Max(0, room.buffer - crates);     // CratesIn rounds up within 1e-6: never leave a negative crumb
            AddStat("crates", crates);
            for (int k = 0; k < room.staff.Count; k++)
            {
                var h = HumanById(room.staff[k]);
                if (h != null) GiveHumanXp(h, 2 * crates, true);
            }
            if (!silent) { Sfx(crates >= 3 ? "collect_big" : "collect"); Emit("haptic", "light"); }
            return got;
        }

        double RoomOutputForCrate(Room room, RoomDef def)
        {
            double o = RoomOutput(room);
            if (o > 0) return o;
            return def.rate * LevelMult(room) * 0.5;
        }

        public Dictionary<string, double> CollectAll(bool silent = false)
        {
            var total = new Dictionary<string, double>();
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || CratesIn(room) <= 0) continue;
                double got = Collect(room, true);
                if (got <= 0) continue;
                double cur; total.TryGetValue(def.prod, out cur);
                total[def.prod] = cur + got;
            }
            if (!silent && total.Count > 0) { Sfx("collect_big"); Emit("haptic", "medium"); }
            return total;
        }

        // ------------------------------------------------------------------ morale

        public float FacilityMorale()
        {
            if (S.humans.Count == 0) return B.moraleBase;
            float sum = 0;
            for (int i = 0; i < S.humans.Count; i++) sum += S.humans[i].morale;
            return sum / S.humans.Count;
        }

        /// <summary>The facility-wide inputs to everybody's morale target, gathered once instead of once per person.</summary>
        struct MoraleCommon
        {
            public float baseT, aura, cute, floor;
            public bool noFood, noWater, crowded, dark;
        }

        MoraleCommon MoraleInputs()
        {
            var c = new MoraleCommon();
            c.baseT = B.moraleBase + Mod("morale");
            for (int i = 0; i < S.humans.Count; i++) c.aura += HumanMods(S.humans[i]).Get("aura");
            float cute = 0;
            for (int i = 0; i < S.aliens.Count; i++) cute += AlienStats(S.aliens[i]).Get("cute") * 0.35f;
            c.cute = Math.Max(-4f, Math.Min(8f, cute));
            c.noFood = Res("food") <= 0;
            c.noWater = Res("water") <= 0;
            c.crowded = S.humans.Count > PopCap();
            c.dark = PowerFactor() < 0.6f;
            c.floor = Mod("morale.floor") + 20f;
            return c;
        }

        /// <summary>One person's target, given the shared inputs. Everybody else's aura counts: the total less their own.</summary>
        float MoraleTarget(Human h, UnitStats hm, ref MoraleCommon c, bool onRoster)
        {
            float aura = onRoster ? c.aura - hm.Get("aura") : c.aura;
            float t = c.baseT + hm.Get("moraleSelf");
            t += Math.Max(-6f, Math.Min(6f, aura)) + c.cute;
            if (h.partner >= 0) t += 4f;
            int friends = 0, rivals = 0;
            foreach (var kv in h.rel) { if (kv.Value >= 40) friends++; else if (kv.Value <= -40) rivals++; }
            t += Math.Min(6, friends * 2) - Math.Min(6, rivals * 2);
            if (c.noFood) t -= 22f;
            if (c.noWater) t -= 26f;
            if (c.crowded) t -= 10f;
            if (c.dark) t -= 8f;
            if (h.room < 0 && h.busy == "") t -= 3f;      // nobody likes being surplus
            float floor = Math.Max(c.floor, hm.Get("moralefloor"));
            return Math.Max(Math.Max(5f, floor), Math.Min(100f, t));
        }

        public float MoraleTarget(Human h)
        {
            var c = MoraleInputs();
            return MoraleTarget(h, HumanMods(h), ref c, HumanById(h.id) != null);
        }

        void SimulateMorale(double minutes)
        {
            float step = (float)(B.moraleDriftPerMin * minutes);
            // Runs every frame: the facility-wide sums are taken once here, not once per person (that was quadratic).
            var c = MoraleInputs();
            for (int i = 0; i < S.humans.Count; i++)
            {
                var h = S.humans[i];
                float t = MoraleTarget(h, HumanMods(h), ref c, true);
                if (h.morale < t) h.morale = Math.Min(t, h.morale + step);
                else if (h.morale > t) h.morale = Math.Max(t, h.morale - step);
            }
        }

        // ------------------------------------------------------------------ capacities

        public int PopCap()
        {
            int cap = B.startPopCap;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                if (room.state == "building") continue;
                var def = RoomData.Get(room.def);
                if (def != null && def.pop > 0) cap += def.pop + (room.level - 1) * Math.Max(1, def.pop / 2);
            }
            return cap + (int)Mod("pop.cap") - B.startPopCap * (HasRoom("quarters") ? 1 : 0);
        }

        public int AlienCap()
        {
            int cap = 0;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                if (room.state == "building") continue;
                var def = RoomData.Get(room.def);
                if (def != null) cap += def.alienCap * room.level;
            }
            return cap + (int)Mod("alien.cap");
        }

        public int RobotCap()
        {
            int cap = 1;    // there is always room for one questionable appliance
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                if (room.state == "building") continue;
                var def = RoomData.Get(room.def);
                if (def != null) cap += def.robotCap * room.level;
            }
            return cap + (int)Mod("robot.cap");
        }

        public bool HasRoom(string def)
        {
            var r = RoomOfDef(def);
            return r != null && r.state != "building";
        }
    }

    public static class RoomExt
    {
        /// <summary>Number of specimens housed in this containment room that are currently at home.</summary>
        public static int guestsInContainment(this Room room, Game g)
        {
            int n = 0;
            for (int i = 0; i < g.S.aliens.Count; i++) { var a = g.S.aliens[i]; if (a.room == room.id && !a.busy.StartsWith("exp") && a.busy != "loose") n++; }
            return n;
        }
    }
}
