using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed partial class Game
    {
        static readonly string[] robotNames =
        {
            "Bleep", "Sir Clanks", "Unit 9", "Toasty", "Rusty", "Bolt", "Widget", "Ping", "Mr Sparks", "Cog", "Beryl Mk II", "Clunk", "Whirr", "Gasket", "Dynamo",
            "Fuse", "Nigel 2.0", "Sprocket", "Rivet", "Buzz-Buzz", "Ratchet Jim", "Pixel", "Old Reliable", "Tin Lid", "Zip", "Brenda (Robot)", "Hubcap", "Servo", "Dot Matrix", "Flange",
        };

        public const int MaxPartTier = 4;

        // ------------------------------------------------------------------ stats

        public UnitStats RobotStats(Robot r)
        {
            string key = "r" + r.id;
            var s = Cached(key);
            if (s != null) return s;
            s = new UnitStats { kind = "robot", level = r.level };
            var def = ItemData.Robot(r.model);
            if (def == null) { s.hp = 60; s.atk = 8; s.def = 8; s.spd = 8; s.abilities.Add("strike"); return s; }
            s.element = def.element;
            var chip = ItemData.Chip(r.chip);
            if (chip != null) s.AddAll(chip.mods);
            int proc = Part(r, "processor"), arm = Part(r, "armour"), wep = Part(r, "weapon"), soft = Part(r, "software"), sens = Part(r, "sensors"), bat = Part(r, "battery");
            s.Add("xp", 0.06f * proc); s.Add("crit", 0.03f * proc + 0.03f * sens); s.Add("detect", 2f * sens);
            s.Add("def", 0.12f * arm); s.Add("hp", 0.08f * arm); s.Add("atk", 0.12f * wep); s.Add("spd", 0.08f * soft + 0.04f * bat);
            s.Add("ismachine", 1f);
            if (def.role == "scav") s.Add("gather", 6f);
            if (def.role == "recon") s.Add("detect", 5f);
            if (def.role == "medical") s.Add("heal", 0.3f);
            float boost = 1f + Mod("robot.power");
            float L = 1f + B.levelStatGrowth * (r.level - 1);
            s.hp = def.hp * L * (1f + s.Get("hp")) * boost;
            s.atk = def.atk * L * (1f + s.Get("atk")) * boost;
            s.def = def.def * L * (1f + s.Get("def")) * boost;
            s.spd = def.spd * (1f + 0.02f * (r.level - 1)) * (1f + s.Get("spd"));
            s.wits = 5 + proc * 2;
            s.healPow = (10f + def.atk * 0.6f) * L * (1f + s.Get("heal"));
            for (int i = 0; i < def.abilities.Length; i++) s.abilities.Add(def.abilities[i]);
            var first = AbilityData.Get(s.abilities.Count > 0 ? s.abilities[0] : "");
            s.row = first != null && first.reach == "melee" ? 0 : 1;
            if (def.role == "combat" || def.role == "construction") s.row = 0;
            Store(key, s);
            return s;
        }

        public static int Part(Robot r, string part)
        {
            int v;
            return r.parts.TryGetValue(part, out v) ? v : 0;
        }

        public int GiveRobotXp(Robot r, int amount, bool silent = false)
        {
            if (amount <= 0 || r.level >= B.robotMaxLevel) return 0;
            r.xp += Math.Max(1, (int)Math.Round(amount * (1f + Mod("xp.robot") + RobotStats(r).Get("xp"))));
            int gained = 0;
            while (r.level < B.robotMaxLevel && r.xp >= XpToNext(r.level)) { r.xp -= XpToNext(r.level); r.level++; gained++; r.hp = 100; }
            if (gained > 0)
            {
                Touch();
                AddStat("levelups.robot", gained);
                AddLog("good", r.name + " has been upgraded to level " + r.level + " (it did it itself; we're choosing not to worry).");
                if (!silent) { Toast(r.name + " is now level " + r.level + "!", "good"); Sfx("levelup"); }
            }
            return gained;
        }

        // ------------------------------------------------------------------ construction

        public bool RobotsUnlocked() { return HasRoom("robotics") || S.robots.Count > 0; }

        public string RobotBuildBlocker(RobotDef def)
        {
            if (def == null) return "Unknown model.";
            var room = RoomWithFunc("robots");
            if (def.id != "toaster" && room == null) return "Build a Robotics Factory.";
            if (def.id == "toaster" && room == null && RoomWithFunc("craft") == null) return "Build a Maintenance Workshop.";
            if (!Researched(def.unlock)) { var r = ResearchData.Get(def.unlock); return "Needs research: " + (r != null ? r.name : def.unlock) + "."; }
            if (S.robots.Count + CountJobs("robot") >= RobotCap()) return "No free robot bays. Build a Robotics Factory or Drone Hangar.";
            if (CountJobs("robot") >= 1 + (room != null ? room.level / 3 : 0)) return "The assembly line is busy.";
            if (!CanAfford(def.cost)) return "Not enough " + CostText(def.cost) + ".";
            return null;
        }

        public bool StartRobot(string model)
        {
            var def = ItemData.Robot(model);
            string why = RobotBuildBlocker(def);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(def.cost);
            var room = RoomWithFunc("robots") ?? RoomWithFunc("craft");
            S.jobs.Add(new Job { id = NewId(), kind = "robot", room = room != null ? room.id : -1, def = model, start = S.clock, end = S.clock + Duration(def.buildSec, "robot.speed"), seed = R.NextU() });
            Sfx("build_start");
            return true;
        }

        void FinishRobot(Job j)
        {
            var def = ItemData.Robot(j.def);
            if (def == null) return;
            var r = AddRobot(j.def, new Rng(j.seed));
            AddLog("good", "The assembly line has produced " + r.name + ", a " + def.name + ".");
            Dave("robot_built", "r", r.name);
            if (!quiet) { Toast(r.name + " is operational.", "good"); Sfx("robot_boot"); }
        }

        public Robot AddRobot(string model, Rng rng)
        {
            var r = new Robot { id = NewId(), model = model };
            for (int guard = 0; guard < 40; guard++)
            {
                r.name = robotNames[rng.Range(0, robotNames.Length)];
                if (!RobotNameTaken(r.name)) break;
            }
            r.name = UniqueName(r.name, RobotNameTaken);     // every name on the list in use: "Clank II"
            S.robots.Add(r);
            S.stats["robots"] = Math.Max(Stat("robots"), S.robots.Count);
            Touch();
            return r;
        }

        bool RobotNameTaken(string name)
        {
            for (int i = 0; i < S.robots.Count; i++) if (S.robots[i].name == name) return true;
            return false;
        }

        /// <summary>Renames a robot (trimmed, at most 18 characters). An empty name is ignored.</summary>
        public void RenameRobot(Robot r, string name)
        {
            name = (name ?? "").Trim();
            if (r == null || name.Length == 0) return;
            if (name.Length > 18) name = name.Substring(0, 18);
            r.name = name;
            Touch();
        }

        // ------------------------------------------------------------------ upgrades & upkeep

        public Dictionary<string, double> PartCost(Robot r, string part)
        {
            int tier = Part(r, part) + 1;
            return new Dictionary<string, double> { { "circuits", 8 * tier * tier }, { "scrap", 60 * tier }, { "materials", 40 * tier } };
        }

        public string PartBlocker(Robot r, string part)
        {
            if (Array.IndexOf(ItemData.RobotParts, part) < 0) return "Unknown part.";
            if (Part(r, part) >= MaxPartTier) return "Fully upgraded.";
            if (r.busy != "") return r.name + " is busy.";
            if (RoomWithFunc("robots") == null) return "Needs a Robotics Factory.";
            if (!CanAfford(PartCost(r, part))) return "Not enough " + CostText(PartCost(r, part)) + ".";
            return null;
        }

        public bool UpgradePart(Robot r, string part)
        {
            string why = PartBlocker(r, part);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(PartCost(r, part));
            r.parts[part] = Part(r, part) + 1;
            Sfx("upgrade_done");
            Touch();
            return true;
        }

        public Dictionary<string, double> ChipCost() { return new Dictionary<string, double> { { "circuits", 10 }, { "vouchers", 150 } }; }

        public bool InstallChip(Robot r, string chipId)
        {
            if (ItemData.Chip(chipId) == null || r.chip == chipId || r.busy != "") return false;
            if (!Pay(ChipCost())) { Toast("Not enough " + CostText(ChipCost()) + ".", "bad"); return false; }
            r.chip = chipId;
            r.glitch = Math.Min(100, r.glitch + 10);
            r.memories.Add("Day " + S.day.survivalDay + ": Personality replaced. Says it feels 'like a new appliance'.");
            Sfx("robot_boot");
            Touch();
            return true;
        }

        public Dictionary<string, double> ServiceCost(Robot r) { return new Dictionary<string, double> { { "scrap", 15 + r.level * 4 } }; }

        public bool Service(Robot r)
        {
            if (r.glitch < 1) return false;
            if (!Pay(ServiceCost(r))) { Toast("Not enough scrap.", "bad"); return false; }
            r.glitch = 0;
            Sfx("repair");
            return true;
        }

        public bool ScrapRobot(Robot r)
        {
            if (r == null || r.busy != "" || r.favourite) return false;
            if (!S.robots.Contains(r)) return false;      // already scrapped (stale reference): no second refund
            if (InFight(Ref(r))) return false;            // still in a pending battle's squad (see ScrapBlocker)
            if (r.room >= 0) PostRobot(r.id, -1);
            S.xpFrac.Remove(Ref(r));
            var def = ItemData.Robot(r.model);
            S.robots.Remove(r);
            if (def != null) Grant(Scale(def.cost, 0.4), true);
            AddLog("info", r.name + " has been respectfully dismantled. It asked us to tell the toaster it was sorry.");
            Touch();
            return true;
        }

        void SimulateRobots(double minutes)
        {
            if (S.robots.Count == 0) return;
            float global = Math.Max(0.1f, 1f + Mod("robot.glitch"));
            for (int i = 0; i < S.robots.Count; i++)
            {
                var r = S.robots[i];
                if (r.busy.StartsWith("exp") || r.injuredUntil > S.clock) continue;
                float rate = r.room >= 0 ? 0.035f : 0.008f;       // working robots wear faster
                rate *= global * (1f + RobotStats(r).Get("glitch")) / (1f + 0.25f * Part(r, "software"));
                r.glitch = Math.Min(100f, r.glitch + (float)(rate * minutes));
                if (r.room >= 0)
                {
                    string key = "r" + r.id;
                    float f; xpFrac.TryGetValue(key, out f);
                    f += (float)(B.workXpPerMin * 0.6 * minutes);
                    if (f >= 1f) { int whole = (int)f; f -= whole; GiveRobotXp(r, whole, true); }
                    xpFrac[key] = f;
                }
                if (r.glitch >= 100f)
                {
                    // A malfunction: the robot reboots itself. Annoying, funny, never destructive.
                    r.glitch = 25f;
                    r.injuredUntil = S.clock + 20 * 60000L;
                    var chip = ItemData.Chip(r.chip) ?? ItemData.Chip("");
                    string quirk = chip != null && chip.quirk != null ? chip.quirk.Replace("{r}", r.name) : r.name + " has stopped responding.";
                    AddLog("bad", "MALFUNCTION: " + quirk + " It is rebooting.");
                    AddStat("glitches");
                    if (!quiet) { Dave("robot_glitch", "r", r.name); Sfx("glitch"); }
                    Touch();
                }
            }
        }
    }
}
