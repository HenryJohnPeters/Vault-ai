using System;
using System.Collections.Generic;
using Area69.UI;

namespace Area69.Preview
{
    /// <summary>
    /// Preview-only shortcuts for play-testing the staff screens (people, robots, workshop, research): they put the
    /// save into a state that would otherwise take hours to reach. Nothing here ships with the game.
    ///   kit=rooms   the rooms those screens need, built and staffed
    ///   kit=mid     rooms + resources, a levelled roster, a few items, one robot, somebody hurt, applicants waiting
    ///   kit=late    45 staff (some with very long names), a full store room, every robot bay used, most research done
    ///   kit=hurt    injures the first member of staff
    ///   kit=xp      enough experience for the first unclassed member of staff to choose a class
    ///   kit=knock   somebody new at the blast door
    /// </summary>
    static class CheatsStaff
    {
        static readonly string[] longNames =
        {
            "Bartholomew Featherstonehaugh-Cholmondeley", "Wilhelmina Postlethwaite-Gainsborough", "Montgomery Throckmorton-Abernathy",
            "Persephone Wolstenholme-Fitzwilliam", "Maximilian Ravenscroft-Higginbottom", "Clementine Satterthwaite-Molyneux",
        };

        public static void Kit(UiApp app, string kit, Action<long> tick)
        {
            var g = app.G;
            if (g == null) return;
            switch (kit)
            {
                case "rooms": Rooms(g, tick, false); break;
                case "mid": Mid(g, tick); break;
                case "late": Late(g, tick); break;
                case "hurt": if (g.S.humans.Count > 0) g.Injure(Game.Ref(g.S.humans[0]), 45); break;
                case "xp":
                    for (int i = 0; i < g.S.humans.Count; i++)
                        if (g.S.humans[i].cls == "" && !Game.IsKeith(g.S.humans[i])) { LevelTo(g, g.S.humans[i], 3); break; }
                    break;
                case "knock": Knock(g); break;
            }
            g.Touch();
            app.Version++;
        }

        static void Knock(Game g)
        {
            if (g.S.applicants.Count >= Game.MaxApplicants) return;
            var h = g.GenerateHuman(g.R, null, null, 1);
            h.id = 900000 + g.S.applicants.Count + (int)(g.S.clock % 50000);
            g.S.applicants.Add(h);
        }

        static void LevelTo(Game g, Human h, int level)
        {
            for (int guard = 0; guard < 400 && h.level < level; guard++) g.GiveHumanXp(h, 60, true);
        }

        static void Unlock(Game g, string research)
        {
            if (string.IsNullOrEmpty(research) || g.S.research.done.Contains(research)) return;
            var d = ResearchData.Get(research);
            if (d != null) for (int i = 0; i < d.req.Length; i++) Unlock(g, d.req[i]);
            g.S.research.done.Add(research);
        }

        /// <summary>Builds one room through the real API, then lets the construction job finish at once.</summary>
        static bool Build(Game g, string defId, Action<long> tick)
        {
            var def = RoomData.Get(defId);
            if (def == null) return false;
            Unlock(g, def.unlock);
            var cmd = g.RoomOfDef("command");
            if (cmd != null && cmd.level < def.cmd) cmd.level = def.cmd;
            for (int guard = 0; guard < 6 && cmd != null && g.S.facility.rooms.Count >= g.RoomCap(); guard++) cmd.level++;
            foreach (var r in RoomData.Resources) if (g.Res(r.id) < 4000) g.Gain(r.id, 4000, true);
            var fac = g.S.facility;
            for (int pass = 0; pass < 3; pass++)
            {
                for (int y = 0; y < fac.dug.Count; y++)
                    for (int x = 0; x < fac.cols; x++)
                        if (g.BuildBlocker(def, x, y) == null)
                        {
                            var room = g.StartBuild(defId, x, y);
                            if (room == null) continue;
                            for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == "build" && g.S.jobs[i].room == room.id) g.S.jobs[i].end = g.S.clock;
                            tick(1000);
                            return true;
                        }
                fac.dug.Add((1 << fac.cols) - 1);       // no room anywhere: the preview digs a whole new floor instantly
            }
            return false;
        }

        static void Rooms(Game g, Action<long> tick, bool everything)
        {
            string[] want = everything
                ? new[] { "quarters", "quarters", "quarters", "lab", "workshop", "training", "armoury", "medbay", "robotics", "weapons", "cyber", "quarters", "quarters", "quarters", "quarters", "quarters", "canteen", "contain" }
                : new[] { "quarters", "quarters", "quarters", "lab", "workshop", "training", "armoury", "medbay", "robotics" };
            var have = new Dictionary<string, int>();
            for (int i = 0; i < want.Length; i++)
            {
                int n; have.TryGetValue(want[i], out n); have[want[i]] = n + 1;
                if (g.CountRooms(want[i]) < n + 1) Build(g, want[i], tick);
            }
            g.AutoAssign();
        }

        static void Mid(Game g, Action<long> tick)
        {
            Rooms(g, tick, false);
            foreach (var r in RoomData.Resources) g.Gain(r.id, 3000, true);
            var rng = new Rng(4242);
            while (g.S.humans.Count < Math.Min(9, g.PopCap()) && g.RecruitNow(rng) != null) { }
            for (int i = 0; i < g.S.humans.Count; i++) LevelTo(g, g.S.humans[i], 2 + i % 4);
            // two people already specialised, the rest left for the player
            for (int i = 0, picked = 0; i < g.S.humans.Count && picked < 2; i++)
            {
                var h = g.S.humans[i];
                if (!g.CanChooseClass(h) || Game.IsKeith(h)) continue;
                var opts = g.ClassOptions(h);
                if (opts.Count > 0 && g.ChooseClass(h, opts[picked % opts.Count].id)) picked++;
            }
            string[] items = { "pistol", "vest", "multitool", "pistol", "vest" };
            for (int i = 0; i < 8; i++)
            {
                Item it = i < items.Length && ItemData.Get(items[i]) != null ? g.AddItem(items[i], i % 3, rng) : g.RandomItem(2, i % 4, rng);
                if (it != null && i % 2 == 0) it.isNew = false;
            }
            if (g.S.robots.Count == 0 && ItemData.Robots.Count > 0) g.AddRobot(ItemData.Robots[0].id, rng);
            if (g.S.humans.Count > 2) g.Injure(Game.Ref(g.S.humans[2]), 40);
            Knock(g); Knock(g);
            g.AutoAssign();
        }

        static void Late(Game g, Action<long> tick)
        {
            Rooms(g, tick, true);
            var rng = new Rng(6969);
            // most of the tree: everything except the last tier of four fields
            for (int i = 0; i < ResearchData.All.Count; i++)
            {
                var d = ResearchData.All[i];
                bool keep = (d.branch == "xt" && d.tier >= 3) || d.id == "phy_5" || d.id == "ai_5" || d.id == "gen_6" || d.id == "exp_5" || d.id == "mil_5";
                if (!keep) Unlock(g, d.id);
            }
            foreach (var r in RoomData.Resources) g.Gain(r.id, 60000, true);
            for (int i = 0; i < ItemData.Supplies.Count; i++) g.AddStock(ItemData.Supplies[i].id, 3 + i);
            for (int i = 0; i < GeneData.Catalysts.Count && i < 5; i++) g.AddStock(GeneData.Catalysts[i].id, 2 + i);

            // 45 staff; raise the quarters until there are beds for them
            var cmd = g.RoomOfDef("command");
            for (int guard = 0; guard < 40 && g.PopCap() < 45; guard++)
            {
                bool grew = false;
                for (int i = 0; i < g.S.facility.rooms.Count; i++)
                {
                    var room = g.S.facility.rooms[i];
                    if (room.def == "quarters" && room.level < 5 && g.PopCap() < 45) { room.level++; grew = true; }
                }
                if (!grew && !Build(g, "quarters", tick)) break;
            }
            while (g.S.humans.Count < 45 && g.RecruitNow(rng, rng.Range(0, 5)) != null) { }
            int ln = 0;
            for (int i = 0; i < g.S.humans.Count; i++)
            {
                var h = g.S.humans[i];
                if (Game.IsKeith(h)) { LevelTo(g, h, 9); continue; }
                if (i % 7 == 3 && ln < longNames.Length) h.name = longNames[ln++];
                LevelTo(g, h, 1 + (i * 7) % 19);
                if (i % 6 != 5 && g.CanChooseClass(h))
                {
                    var opts = g.ClassOptions(h);
                    if (opts.Count > 0) g.ChooseClass(h, opts[i % opts.Count].id);
                }
                if (i % 11 == 4) g.Injure(Game.Ref(h), 20 + i);
                if (i % 9 == 2) g.SetFavourite(Game.Ref(h), true);
            }

            // a full store room, about half of it issued
            while (g.S.items.Count < 72)
            {
                var it = g.RandomItem(4, 0, rng);
                if (it == null) break;
                it.isNew = g.S.items.Count % 9 == 0;
                it.level = Math.Min(Game.MaxItemLevel, g.S.items.Count % 7);
            }
            for (int i = 0; i < g.S.items.Count; i += 2)
            {
                var it = g.S.items[i];
                var def = ItemData.Get(it.def);
                if (def == null || it.owner != "" || def.slot == "gear") continue;
                for (int k = 0; k < g.S.humans.Count; k++)
                {
                    string r = Game.Ref(g.S.humans[(k + i) % g.S.humans.Count]);
                    if (g.EquipBlocker(r, it) == null && g.Equip(r, it.id)) break;
                }
            }

            // every robot bay used, some of them the worse for wear
            for (int guard = 0; guard < 30 && g.S.robots.Count < g.RobotCap(); guard++)
            {
                var r = g.AddRobot(ItemData.Robots[guard % ItemData.Robots.Count].id, rng);
                if (r == null) break;
                r.glitch = (guard * 23) % 90;
                r.level = 1 + guard % 6;
            }
            if (g.S.robots.Count > 1) g.S.robots[1].name = "Unit 7 (Formerly A Lift)";
            Knock(g); Knock(g); Knock(g);
            g.AutoAssign();
            // something on every production line
            for (int i = 0; i < ItemData.All.Count; i++) if (g.CraftBlocker(ItemData.All[i]) == null) { g.StartCraft(ItemData.All[i].id); if (g.CountJobs("craft") >= g.CraftSlots()) break; }
            for (int i = 0; i < ResearchData.All.Count; i++) if (g.ResearchBlocker(ResearchData.All[i]) == null) { g.StartResearch(ResearchData.All[i].id); break; }
            for (int i = 0; i < g.S.humans.Count; i++)
            {
                string r = Game.Ref(g.S.humans[i]);
                var courses = g.Courses(r);
                if (courses.Count > 0 && courses[0].blocker == null && g.StartTraining(r, courses[0].id)) { if (g.CountJobs("train") >= g.TrainingSlots()) break; }
            }
            tick(1000);
        }

        /// <summary>What the staff play-test asserts on: the parts of the save the generic /api/state does not carry.</summary>
        public static string StateJson(UiApp app)
        {
            var g = app.G;
            var d = new Dictionary<string, object>();
            if (g == null) return System.Text.Json.JsonSerializer.Serialize(d);
            var S = g.S;
            var humans = new List<object>();
            foreach (var h in S.humans)
                humans.Add(new Dictionary<string, object> { { "id", h.id }, { "name", h.name }, { "level", h.level }, { "xp", h.xp }, { "cls", h.cls }, { "skillPts", h.skillPts },
                    { "skills", h.skills.Count }, { "busy", h.busy }, { "hurt", h.injuredUntil > S.clock }, { "hurtFor", Math.Max(0, (h.injuredUntil - S.clock) / 1000.0) }, { "room", h.room }, { "weapon", h.weapon }, { "armour", h.armour },
                    { "gadget", h.gadget }, { "cyber", h.cyber }, { "fav", h.favourite }, { "trained", h.trained }, { "canClass", g.CanChooseClass(h) }, { "keith", Game.IsKeith(h) } });
            d["humans"] = humans;
            var apps = new List<object>();
            foreach (var h in S.applicants) apps.Add(new Dictionary<string, object> { { "id", h.id }, { "name", h.name } });
            d["applicants"] = apps;
            d["popCap"] = g.PopCap();
            var items = new List<object>();
            foreach (var it in S.items) items.Add(new Dictionary<string, object> { { "id", it.id }, { "def", it.def }, { "rarity", it.rarity }, { "level", it.level }, { "owner", it.owner } });
            d["items"] = items;
            var robots = new List<object>();
            foreach (var r in S.robots)
            {
                int tiers = 0; foreach (var kv in r.parts) tiers += kv.Value;
                robots.Add(new Dictionary<string, object> { { "id", r.id }, { "name", r.name }, { "model", r.model }, { "level", r.level }, { "glitch", r.glitch }, { "tiers", tiers }, { "chip", r.chip }, { "room", r.room } });
            }
            d["robots"] = robots;
            d["robotCap"] = g.RobotCap();
            d["research"] = S.research.done;
            var jobs = new List<object>();
            foreach (var j in S.jobs) jobs.Add(new Dictionary<string, object> { { "id", j.id }, { "kind", j.kind }, { "def", j.def }, { "unit", j.unit }, { "left", g.Remaining(j) } });
            d["jobs"] = jobs;
            d["stock"] = S.stock;
            d["craftSlots"] = g.CraftSlots(); d["researchSlots"] = g.ResearchSlots(); d["trainSlots"] = g.TrainingSlots();
            return System.Text.Json.JsonSerializer.Serialize(d);
        }
    }
}
