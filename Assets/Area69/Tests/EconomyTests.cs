using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>Resources, storage, production, staffing, and everything the build menu can do to a room.</summary>
    [TestFixture]
    public class EconomyTests
    {
        static Balance B { get { return Balance.Cur; } }

        static double Sum(Dictionary<string, double> d) { double t = 0; foreach (var kv in d) t += kv.Value; return t; }

        /// <summary>A quiet facility: no pending incidents can fire and stores sit at half capacity.</summary>
        static Sim Quiet(uint seed)
        {
            var sim = TestKit.RichWorld(seed);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            foreach (var r in RoomData.Resources) sim.S.res[r.id] = Math.Floor(sim.g.Cap(r.id) / 2);
            return sim;
        }

        // ------------------------------------------------------------------ stores

        [Test]
        public void Gain_IsClampedToStorage_AndReportsWhatWasStored()
        {
            var g = TestKit.Open(1).g;
            double cap = g.Cap("food");
            g.S.res["food"] = cap - 10;
            Assert.AreEqual(10, g.Gain("food", 500), 1e-9);
            Assert.AreEqual(cap, g.Res("food"), 1e-9);
            Assert.AreEqual(0, g.Gain("food", 500), 1e-9);
            Assert.AreEqual(0, g.Gain("food", -5), 1e-9);
            Assert.AreEqual(cap, g.Res("food"), 1e-9);
        }

        [Test]
        public void Rewards_MayOverfillStorage_ButOnlyUpToTheOverflowCap()
        {
            var g = TestKit.Open(2).g;
            foreach (var r in RoomData.Resources)
            {
                double cap = g.Cap(r.id);
                g.S.res[r.id] = 0;
                g.Gain(r.id, 1e12, true);
                Assert.AreEqual(cap * B.overflowCap, g.Res(r.id), 1e-6, r.id);
                g.Grant(new Dictionary<string, double> { { r.id, 1e12 } }, true);
                Assert.AreEqual(cap * B.overflowCap, g.Res(r.id), 1e-6, r.id);
                // Ordinary income never adds to an overfull store, and never takes the surplus away either.
                Assert.AreEqual(0, g.Gain(r.id, 50), 1e-9);
                Assert.AreEqual(cap * B.overflowCap, g.Res(r.id), 1e-6, r.id);
            }
        }

        [Test]
        public void Lose_NeverGoesBelowZero_AndRubbishAmountsAreIgnored()
        {
            var g = TestKit.Open(3).g;
            g.S.res["scrap"] = 25;
            g.Lose("scrap", 1000);
            Assert.AreEqual(0, g.Res("scrap"), 1e-9);
            g.S.res["scrap"] = 25;
            g.Lose("scrap", -5);
            g.Lose("scrap", double.NaN);
            g.Gain("scrap", double.NaN);
            g.Gain("scrap", double.NaN, true);
            Assert.AreEqual(25, g.Res("scrap"), 1e-9, "NaN must never reach the stores");
            g.Gain("scrap", double.PositiveInfinity, true);
            Assert.AreEqual(g.Cap("scrap") * B.overflowCap, g.Res("scrap"), 1e-6);
        }

        [Test]
        public void Pay_IsAllOrNothing_AcrossResourcesAndStock()
        {
            var g = TestKit.Open(4).g;
            g.S.res["scrap"] = 100; g.S.res["materials"] = 5; g.S.stock["net"] = 1;
            var cost = new Dictionary<string, double> { { "scrap", 60 }, { "materials", 10 } };
            Assert.IsFalse(g.CanAfford(cost));
            Assert.IsFalse(g.Pay(cost));
            Assert.AreEqual(100, g.Res("scrap"), 1e-9, "a failed payment must not take anything");
            g.S.res["materials"] = 10;
            Assert.IsTrue(g.Pay(cost));
            Assert.AreEqual(40, g.Res("scrap"), 1e-9);
            Assert.AreEqual(0, g.Res("materials"), 1e-9);
            var withStock = new Dictionary<string, double> { { "net", 2 } };
            Assert.IsFalse(g.Pay(withStock));
            Assert.AreEqual(1, g.Stock("net"));
            g.AddStock("net", 1);
            Assert.IsTrue(g.Pay(withStock));
            Assert.AreEqual(0, g.Stock("net"));
            g.AddStock("net", -5);
            Assert.AreEqual(0, g.Stock("net"), "stock never goes negative");
            Assert.IsTrue(g.CanAfford(null));
        }

        [Test]
        public void Storage_GrowsWithStorageRooms_ButNotWhileTheyAreStillBeingBuilt()
        {
            var sim = TestKit.Open(5);
            var g = sim.g;
            double before = g.Cap("scrap");
            var wh = TestKit.AddRoom(g, "warehouse");
            double with1 = g.Cap("scrap");
            Assert.Greater(with1, before);
            wh.level = 3; g.Touch();
            Assert.AreEqual(before + (with1 - before) * 3, g.Cap("scrap"), 1.0);
            wh.state = "building"; g.Touch();
            Assert.AreEqual(before, g.Cap("scrap"), 1e-6);
        }

        // ------------------------------------------------------------------ production

        [Test]
        public void Production_MatchesTheRateShownToThePlayer()
        {
            var sim = Quiet(10);
            var g = sim.g;
            var rate = new Dictionary<string, double>();
            var start = new Dictionary<string, double>(g.S.res);
            foreach (var r in RoomData.Resources) rate[r.id] = g.NetRate(r.id);
            const double minutes = 3;
            sim.Run(minutes * 60, 5);
            int moving = 0;
            foreach (var r in RoomData.Resources)
            {
                double expected = rate[r.id] * minutes;
                double actual = g.Res(r.id) - start[r.id];
                if (Math.Abs(expected) > 0.5) moving++;
                Assert.AreEqual(expected, actual, Math.Max(0.6, Math.Abs(expected) * 0.06), r.id + ": HUD says " + rate[r.id].ToString("0.###") + "/min");
            }
            Assert.GreaterOrEqual(moving, 6, "the test facility should be producing most things");
        }

        [Test]
        public void EveryProducer_ProducesItsResource_AtItsStatedRate()
        {
            foreach (var def in RoomData.Rooms)
            {
                if (def.prod == "" || def.func == "contain") continue;
                var sim = TestKit.Open(20);
                var g = sim.g;
                TestKit.ResearchAll(g);
                TestKit.Need(g, "reactor", 5);
                var room = g.RoomOfDef(def.id) ?? TestKit.AddRoom(g, def.id);
                room.state = "active"; room.damage = 0;
                foreach (var r in RoomData.Resources) g.S.res[r.id] = Math.Floor(g.Cap(r.id) / 2);
                g.Touch();
                var eff = g.Efficiency(room);
                Assert.IsTrue(eff.running, def.id);
                double perMin = g.RoomOutput(room);
                Assert.AreEqual(def.rate * eff.total, perMin, 1e-6, def.id);
                Assert.Greater(perMin, 0, def.id + " produces nothing when running");
                Assert.AreEqual(eff.staff * eff.power * eff.adjacency * eff.spec * eff.global * eff.input * g.LevelMult(room), eff.total, 1e-4, def.id);
            }
        }

        [Test]
        public void Production_StopsAtTheStorageCap()
        {
            var sim = Quiet(11);
            var g = sim.g;
            foreach (var r in RoomData.Resources) g.S.res[r.id] = g.Cap(r.id) - 0.5;
            sim.Run(600, 10);
            foreach (var r in RoomData.Resources)
                Assert.LessOrEqual(g.Res(r.id), g.Cap(r.id) + 1e-6, r.id + " was produced past its cap");
        }

        [Test]
        public void Production_ScalesWithRoomLevel()
        {
            var sim = Quiet(12);
            var g = sim.g;
            var hydro = g.RoomOfDef("hydro");
            hydro.level = 1; g.Touch();
            double l1 = g.RoomOutput(hydro);
            hydro.level = 3; g.Touch();
            double l3 = g.RoomOutput(hydro);
            Assert.Greater(l1, 0);
            // Level also adds posts, so the staff factor may drop; the level multiplier itself is exact.
            Assert.AreEqual(1 + 2 * B.levelProdBonus, g.LevelMult(hydro), 1e-6);
            Assert.Greater(l3, l1);
        }

        [Test]
        public void ARoomThatIsDamaged_Building_OrSwitchedOff_ProducesNothing()
        {
            var sim = Quiet(13);
            var g = sim.g;
            var hydro = g.RoomOfDef("hydro");
            Assert.Greater(g.RoomOutput(hydro), 0);
            hydro.state = "damaged"; hydro.damage = 40;
            Assert.AreEqual(0, g.RoomOutput(hydro), 1e-9);
            hydro.state = "building"; hydro.damage = 0;
            Assert.AreEqual(0, g.RoomOutput(hydro), 1e-9);
            hydro.state = "active"; hydro.offlineUntil = g.S.clock + 60000;
            Assert.AreEqual(0, g.RoomOutput(hydro), 1e-9);
            Assert.IsFalse(g.RoomRunning(hydro));
            sim.Jump(61);
            Assert.IsTrue(g.RoomRunning(hydro));
            hydro.state = "upgrading";
            Assert.Greater(g.RoomOutput(hydro), 0, "a room keeps working while it is being upgraded");
        }

        [Test]
        public void AProcessor_WithoutItsInput_ProducesNothing_AndNeverDrivesTheInputNegative()
        {
            var sim = Quiet(14);
            var g = sim.g;
            g.S.res["scrap"] = 0; g.S.res["biomass"] = 0;
            var workshop = g.RoomOfDef("workshop");
            Assert.AreEqual(0, g.RoomOutput(workshop), 1e-9);
            double mats = g.Res("materials");
            foreach (var room in g.S.facility.rooms) if (room.def == "waste") room.state = "damaged";   // nothing refills the scrap
            g.Touch();
            sim.Run(120);
            Assert.GreaterOrEqual(g.Res("scrap"), 0);
            Assert.LessOrEqual(g.Res("materials"), mats + 1e-6);
        }

        [Test]
        public void Upkeep_FollowsHeadcount()
        {
            var sim = TestKit.Open(15);
            var g = sim.g;
            double food = g.Upkeep("food"), water = g.Upkeep("water");
            Assert.Greater(food, 0); Assert.Greater(water, 0);
            TestKit.AddHuman(g, 77);
            Assert.Greater(g.Upkeep("food"), food);
            Assert.Greater(g.Upkeep("water"), water);
            Assert.AreEqual(0, g.Upkeep("biomass"), 1e-9);
            TestKit.AddAlien(g, SpeciesData.All[0].id, 5);
            Assert.Greater(g.Upkeep("biomass"), 0);
        }

        [Test]
        public void Shortages_HurtMorale_ButNeverKillAnyone()
        {
            var sim = TestKit.Open(16);
            var g = sim.g;
            foreach (var room in g.S.facility.rooms) if (room.def == "hydro") room.state = "damaged";
            g.S.res["food"] = 0; g.S.res["water"] = 0; g.Touch();
            int pop = g.S.humans.Count;
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            sim.Run(3600, 30);
            sim.Jump(48 * 3600);
            Assert.AreEqual(pop, g.S.humans.Count);
            foreach (var h in g.S.humans) { Assert.Greater(h.hp, 0); Assert.GreaterOrEqual(h.morale, 5f); Assert.Less(h.morale, B.moraleBase); }
            Assert.AreEqual(0, g.Res("food"), 1e-9);
        }

        /// <summary>The per-person morale target as it was written before SimulateMorale shared its facility-wide sums.</summary>
        static float ReferenceMoraleTarget(Game g, Human h)
        {
            var hm = g.HumanMods(h);
            float t = B.moraleBase + g.Mod("morale") + hm.Get("moraleSelf");
            float aura = 0, cute = 0;
            foreach (var o in g.S.humans) if (o.id != h.id) aura += g.HumanMods(o).Get("aura");
            foreach (var a in g.S.aliens) cute += g.AlienStats(a).Get("cute") * 0.35f;
            t += Math.Max(-6f, Math.Min(6f, aura)) + Math.Max(-4f, Math.Min(8f, cute));
            if (h.partner >= 0) t += 4f;
            int friends = 0, rivals = 0;
            foreach (var kv in h.rel) { if (kv.Value >= 40) friends++; else if (kv.Value <= -40) rivals++; }
            t += Math.Min(6, friends * 2) - Math.Min(6, rivals * 2);
            if (g.Res("food") <= 0) t -= 22f;
            if (g.Res("water") <= 0) t -= 26f;
            if (g.S.humans.Count > g.PopCap()) t -= 10f;
            if (g.PowerFactor() < 0.6f) t -= 8f;
            if (h.room < 0 && h.busy == "") t -= 3f;
            float floor = Math.Max(g.Mod("morale.floor") + 20f, hm.Get("moralefloor"));
            return Math.Max(Math.Max(5f, floor), Math.Min(100f, t));
        }

        [Test]
        public void SimulateMorale_StepsEveryoneTowardsTheirPublicMoraleTarget()
        {
            var sim = Quiet(18);
            var g = sim.g;
            string[] auras = { "optimist", "unionrep", "pessimist", "manager", "whistler", "unionrep" };
            for (int i = 0; i < g.S.humans.Count; i++)
            {
                var h = g.S.humans[i];
                if (i < auras.Length && !h.traits.Contains(auras[i])) h.traits.Add(auras[i]);
                h.morale = (i * 37) % 100;
            }
            g.Unassign(g.S.humans[1].id);
            g.S.humans[2].partner = g.S.humans[3].id;
            g.S.humans[4].rel[g.S.humans[5].id] = 60; g.S.humans[4].rel[g.S.humans[6].id] = -60;
            g.Touch();
            Assert.Greater(g.S.humans.Count, 8);
            foreach (bool shortage in new[] { false, true })
            {
                if (shortage) { g.S.res["food"] = 0; g.S.res["water"] = 0; g.Touch(); }
                foreach (double minutes in new[] { 3.0, 1e5 })
                {
                    float step = (float)(B.moraleDriftPerMin * minutes);
                    var expect = new List<float>();
                    foreach (var h in g.S.humans)
                    {
                        float t = g.MoraleTarget(h);
                        Assert.AreEqual(ReferenceMoraleTarget(g, h), t, 0f, h.name + ": the public target keeps its meaning");
                        expect.Add(h.morale < t ? Math.Min(t, h.morale + step) : h.morale > t ? Math.Max(t, h.morale - step) : h.morale);
                    }
                    TestKit.Call(g, "SimulateMorale", minutes);
                    for (int i = 0; i < g.S.humans.Count; i++) Assert.AreEqual(expect[i], g.S.humans[i].morale, 0f, g.S.humans[i].name + (shortage ? " (shortage)" : ""));
                }
            }
        }

        [Test]
        public void Crates_AccumulateUpToTheirCap_AndCollectingPaysOnce()
        {
            var sim = Quiet(17);
            var g = sim.g;
            var hydro = g.RoomOfDef("hydro");
            hydro.buffer = 0;
            g.S.res["food"] = 10;
            sim.Run(3 * 3600, 60);
            int cap = B.crateCap + hydro.level / 2;
            Assert.AreEqual(cap, g.CratesIn(hydro));
            g.S.res["food"] = 10;
            double got = g.Collect(hydro);
            Assert.Greater(got, 0);
            Assert.AreEqual(10 + got, g.Res("food"), 1e-6);
            Assert.AreEqual(0, g.CratesIn(hydro));
            Assert.AreEqual(0, g.Collect(hydro), 1e-9, "an empty room has nothing more to give");
            Assert.AreEqual(cap, g.Stat("crates"), 1e-9);
        }

        // ------------------------------------------------------------------ staffing

        [Test]
        public void AnUnstaffedRoom_StillTicksOver_AtTheFloor()
        {
            var sim = TestKit.Open(30);
            var g = sim.g;
            var hydro = g.RoomOfDef("hydro");
            foreach (int id in new List<int>(hydro.staff)) g.Unassign(id);
            Assert.AreEqual(B.essentialFloor, g.StaffFactor(hydro), 1e-6, "food is an essential");
            var reactor = g.RoomOfDef("reactor");
            reactor.state = "active"; reactor.damage = 0;
            Assert.AreEqual(B.essentialFloor, g.StaffFactor(reactor), 1e-6, "power is an essential");
            var water = TestKit.AddRoom(g, "water");
            Assert.AreEqual(B.essentialFloor, g.StaffFactor(water), 1e-6, "water is an essential");
            var workshop = TestKit.AddRoom(g, "workshop");
            Assert.AreEqual(B.understaffedFloor, g.StaffFactor(workshop), 1e-6);
            var lab = TestKit.AddRoom(g, "lab");
            Assert.AreEqual(B.understaffedFloor, g.StaffFactor(lab), 1e-6);
            Assert.Greater(g.RoomOutput(hydro), 0, "an empty post never starves anyone");
        }

        [Test]
        public void StaffFactor_RisesWithEveryPostFilled_AndIsCapped()
        {
            var sim = TestKit.Open(31);
            var g = sim.g;
            var lab = TestKit.AddRoom(g, "lab");
            float last = g.StaffFactor(lab);
            for (int i = 0; i < g.SlotsOf(lab); i++)
            {
                var h = TestKit.AddHuman(g, (uint)(900 + i));
                for (int k = 0; k < 8; k++) h.attrs[k] = 8;
                h.morale = 80;
                Assert.IsTrue(g.Assign(h.id, lab.id));
                float f = g.StaffFactor(lab);
                Assert.Greater(f, last, "post " + (i + 1));
                last = f;
            }
            Assert.LessOrEqual(last, 2.2f);
            Assert.Greater(last, 1.0f, "a full complement of able staff beats the nominal rate");
            // A member of staff who is hurt, or away, does not count.
            var one = g.HumanById(lab.staff[0]);
            one.injuredUntil = g.S.clock + 60000;
            Assert.Less(g.StaffFactor(lab), last);
            one.injuredUntil = 0; one.busy = "exp:999";
            Assert.Less(g.StaffFactor(lab), last);
        }

        [Test]
        public void Posts_GrowAtLevelThreeAndFive_AndRoomsWithoutPostsTakeNobody()
        {
            var sim = TestKit.Open(32);
            var g = sim.g;
            var lab = TestKit.AddRoom(g, "lab");
            int basePosts = RoomData.Get("lab").slots;
            int[] expect = { basePosts, basePosts, basePosts + 1, basePosts + 1, basePosts + 2 };
            for (int lvl = 1; lvl <= 5; lvl++) { lab.level = lvl; Assert.AreEqual(expect[lvl - 1], g.SlotsOf(lab), "level " + lvl); }
            var quarters = g.RoomOfDef("quarters");
            Assert.AreEqual(0, g.SlotsOf(quarters));
            Assert.AreEqual(1f, g.StaffFactor(quarters), 1e-6);
            Assert.IsNotNull(g.AssignBlocker(g.S.humans[0], quarters));
            Assert.IsFalse(g.Assign(g.S.humans[0].id, quarters.id));
        }

        [Test]
        public void Assigning_MovesThePerson_RespectsPosts_AndRefusesBusyPeople()
        {
            var sim = TestKit.Open(33);
            var g = sim.g;
            var lab = TestKit.AddRoom(g, "lab");
            var hydro = g.RoomOfDef("hydro");
            var keith = g.S.humans[0];
            g.Unassign(keith.id);
            Assert.IsTrue(g.Assign(keith.id, lab.id));
            Assert.AreEqual(lab.id, keith.room);
            Assert.IsFalse(g.Assign(keith.id, lab.id), "already working here");
            Assert.IsTrue(g.Assign(keith.id, hydro.id) || hydro.staff.Count >= g.SlotsOf(hydro));
            if (keith.room == hydro.id) { CollectionAssert.DoesNotContain(lab.staff, keith.id); CollectionAssert.Contains(hydro.staff, keith.id); }
            // Fill the lab, then one more.
            foreach (int id in new List<int>(lab.staff)) g.Unassign(id);
            for (int i = 0; i < g.SlotsOf(lab); i++) Assert.IsTrue(g.Assign(TestKit.AddHuman(g, (uint)(50 + i)).id, lab.id));
            var extra = TestKit.AddHuman(g, 99);
            Assert.AreEqual("No free posts.", g.AssignBlocker(extra, lab));
            Assert.IsFalse(g.Assign(extra.id, lab.id));
            Assert.AreEqual(-1, extra.room);
            var busy = g.HumanById(lab.staff[0]);
            g.Unassign(busy.id);
            busy.busy = "job:1";
            Assert.IsFalse(g.Assign(busy.id, lab.id));
            Assert.IsFalse(g.Assign(123456, lab.id));
            Assert.IsFalse(g.Assign(extra.id, 123456));
            g.Unassign(123456);
            busy.busy = "";
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void AutoAssign_FillsFreePosts_WithoutOverfillingOrMovingAnyone()
        {
            var sim = TestKit.RichWorld(34);
            var g = sim.g;
            var before = new Dictionary<int, int>();
            foreach (var h in g.S.humans) if (h.room >= 0) before[h.id] = h.room;
            for (int i = 0; i < 12; i++) TestKit.AddHuman(g, (uint)(700 + i));
            int placed = g.AutoAssign();
            Assert.Greater(placed, 0);
            foreach (var kv in before) Assert.AreEqual(kv.Value, g.HumanById(kv.Key).room, "auto-assign moved someone who already had a post");
            foreach (var room in g.S.facility.rooms) Assert.LessOrEqual(room.staff.Count, g.SlotsOf(room), room.def);
            Assert.AreEqual(0, g.AutoAssign(), "a second pass has nothing left to do");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void HelpersAreLimitedToTwoPerRoom_AndPostedOnlyOnce()
        {
            var sim = TestKit.RichWorld(35);
            var g = sim.g;
            var lab = g.RoomOfDef("lab");
            var other = g.RoomOfDef("hydro");
            foreach (var r in g.S.facility.rooms) { foreach (int id in new List<int>(r.guests)) g.AlienById(id).work = -1; r.guests.Clear(); foreach (int id in new List<int>(r.bots)) g.RobotById(id).room = -1; r.bots.Clear(); }
            Assert.IsTrue(g.PostAlien(g.S.aliens[0].id, lab.id));
            Assert.IsTrue(g.PostAlien(g.S.aliens[1].id, lab.id));
            Assert.IsFalse(g.PostAlien(g.S.aliens[2].id, lab.id), "two helpers a room");
            Assert.AreEqual(-1, g.S.aliens[2].work);
            Assert.IsTrue(g.PostAlien(g.S.aliens[0].id, other.id));
            CollectionAssert.DoesNotContain(lab.guests, g.S.aliens[0].id);
            Assert.IsTrue(g.PostRobot(g.S.robots[0].id, lab.id));
            Assert.IsTrue(g.PostRobot(g.S.robots[0].id, other.id));
            CollectionAssert.DoesNotContain(lab.bots, g.S.robots[0].id);
            Assert.IsFalse(g.PostAlien(g.S.aliens[3].id, g.RoomOfDef("quarters").id), "rooms without posts take no helpers");
            Assert.IsFalse(g.PostAlien(999999, lab.id));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void Power_ShortfallSlowsPoweredRooms_ButNeverBelowAQuarter()
        {
            var sim = Quiet(36);
            var g = sim.g;
            for (int i = 0; i < 8 && g.PowerFactor() < 1f; i++) { TestKit.AddRoom(g, "reactor", 5); g.Touch(); }
            Assert.AreEqual(1f, g.PowerFactor(), 1e-6, "eight more reactors should cover any facility");
            double lit = g.RoomOutput(g.RoomOfDef("lab"));
            foreach (var room in g.S.facility.rooms) if (room.def == "reactor") { room.state = "damaged"; room.damage = 50; }
            g.Touch();
            Assert.Less(g.PowerSupply(), g.PowerDemand());
            float pf = g.PowerFactor();
            Assert.GreaterOrEqual(pf, 0.25f);
            Assert.Less(pf, 1f);
            Assert.AreEqual(lit * pf, g.RoomOutput(g.RoomOfDef("lab")), lit * 0.02);
        }

        // ------------------------------------------------------------------ capacities

        [Test]
        public void RoomCap_FollowsTheCommandCentre()
        {
            var sim = TestKit.Open(40);
            var g = sim.g;
            var cmd = g.RoomOfDef("command");
            for (int lvl = 1; lvl <= B.maxRoomLevel; lvl++)
            {
                cmd.level = lvl; g.Touch();
                Assert.AreEqual(B.roomCapBase + B.roomCapPerCommand * lvl, g.RoomCap(), "command level " + lvl);
            }
            cmd.level = 1; g.Touch();
            TestKit.Rich(g, 1e6);
            int cap = g.RoomCap();
            string[] filler = { "corridor", "waste", "warehouse", "checkpoint", "security" };
            for (int i = 0; g.S.facility.rooms.Count < cap; i++) TestKit.AddRoom(g, filler[i % filler.Length]);
            var corridor = RoomData.Get("lab");
            int x, y;
            Assert.IsTrue(TestKit.FindSpace(g, corridor, out x, out y));
            StringAssert.Contains("at capacity", g.BuildBlocker(corridor, x, y));
            Assert.IsNull(g.StartBuild("lab", x, y));
            Assert.AreEqual(cap, g.S.facility.rooms.Count);
            cmd.level = 2; g.Touch();
            Assert.IsNull(g.BuildBlocker(corridor, x, y));
            Assert.IsNotNull(g.StartBuild("lab", x, y));
        }

        [Test]
        public void Beds_Cells_AndChargingDocks_ComeFromFinishedRooms()
        {
            var sim = TestKit.Open(41);
            var g = sim.g;
            int pop = g.PopCap(), aliens = g.AlienCap(), robots = g.RobotCap();
            Assert.AreEqual(1, robots, "there is always room for one questionable appliance");
            Assert.AreEqual(0, aliens);
            var q = TestKit.AddRoom(g, "quarters");
            Assert.AreEqual(pop + RoomData.Get("quarters").pop, g.PopCap());
            q.state = "building"; g.Touch();
            Assert.AreEqual(pop, g.PopCap(), "beds still being built do not count");
            var c = TestKit.AddRoom(g, "contain", 2);
            Assert.AreEqual(RoomData.Get("contain").alienCap * 2, g.AlienCap());
            int docks = g.RobotCap();
            TestKit.AddRoom(g, "robotics");
            Assert.AreEqual(docks + RoomData.Get("robotics").robotCap, g.RobotCap());
            Assert.IsTrue(g.HasRoom("contain"));
            c.state = "building";
            Assert.IsFalse(g.HasRoom("contain"));
        }

        // ------------------------------------------------------------------ digging

        [Test]
        public void Dig_Blockers()
        {
            var sim = TestKit.Open(50);
            var g = sim.g;
            TestKit.Rich(g, 1e5);
            var f = g.S.facility;
            Assert.AreEqual("Out of bounds.", g.DigBlocker(-1, 0));
            Assert.AreEqual("Out of bounds.", g.DigBlocker(f.cols, 0));
            Assert.AreEqual("Out of bounds.", g.DigBlocker(3, -1));
            Assert.AreEqual("Already excavated.", g.DigBlocker(3, 0));
            Assert.AreEqual("Dig the level above first.", g.DigBlocker(f.shaftX, 3));
            Assert.AreEqual("Sink the lift shaft to this level first.", g.DigBlocker(3, 2));
            Assert.IsNull(g.DigBlocker(f.shaftX, 2));
            Assert.AreEqual("Dig outwards from the lift shaft.", g.DigBlocker(8, 1) ?? "Dig outwards from the lift shaft.");
            g.S.res["scrap"] = 0;
            StringAssert.StartsWith("Not enough", g.DigBlocker(f.shaftX, 2));
            Assert.IsFalse(g.StartDig(f.shaftX, 2));
            Assert.AreEqual(0, g.S.jobs.Count);
            Assert.Less(g.MaxDepth, 16);
            Assert.IsNotNull(g.DigBlocker(f.shaftX, g.MaxDepth), "depth is gated by research");
        }

        [Test]
        public void Dig_CostsExactlyTheQuote_TakesTheQuotedTime_AndOpensTheCell()
        {
            var sim = TestKit.Open(51);
            var g = sim.g;
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            int sx = g.S.facility.shaftX;
            g.S.res["scrap"] = 300;
            var cost = g.DigCost(2);
            long dur = g.DigDuration(2);
            Assert.IsTrue(g.StartDig(sx, 2));
            Assert.AreEqual(300 - cost["scrap"], g.Res("scrap"), 1e-9);
            Assert.AreEqual("Already being excavated.", g.DigBlocker(sx, 2));
            var job = g.S.jobs.Find(j => j.kind == "dig");
            Assert.AreEqual(dur, job.end - job.start);
            Assert.IsFalse(g.IsDug(sx, 2));
            sim.Jump(dur / 1000.0 - 1);
            Assert.IsFalse(g.IsDug(sx, 2));
            sim.Jump(2);
            Assert.IsTrue(g.IsDug(sx, 2));
            Assert.AreEqual(0, g.CountJobs("dig"));
            Assert.AreEqual(1, g.Stat("dug"), 1e-9);
            // Deeper is dearer and slower.
            Assert.Greater(Sum(g.DigCost(4)), Sum(g.DigCost(2)));
            Assert.Greater(g.DigDuration(4), g.DigDuration(2));
        }

        [Test]
        public void ConstructionCrews_AreLimited()
        {
            var sim = TestKit.Open(52);
            var g = sim.g;
            TestKit.Rich(g, 1e5);
            int sx = g.S.facility.shaftX;
            Assert.AreEqual(2, g.BuildCrews);
            Assert.IsTrue(g.StartDig(sx, 2));
            Assert.IsTrue(g.StartDig(0, 1));
            Assert.AreEqual(2, g.BusyCrews);
            Assert.AreEqual("All construction crews are busy.", g.DigBlocker(8, 1));
            var corridor = RoomData.Get("corridor");
            int x, y;
            Assert.IsTrue(TestKit.FindSpace(g, corridor, out x, out y));
            Assert.AreEqual("All construction crews are busy.", g.BuildBlocker(corridor, x, y));
            Assert.AreEqual("All construction crews are busy.", g.UpgradeBlocker(g.RoomOfDef("hydro")));
            var reactor = g.RoomOfDef("reactor");
            g.DamageRoom(reactor, 40);
            Assert.AreEqual("All construction crews are busy.", g.RepairBlocker(reactor));
        }

        // ------------------------------------------------------------------ building

        [Test]
        public void Build_Blockers()
        {
            var sim = TestKit.Open(60);
            var g = sim.g;
            TestKit.Rich(g, 1e5);
            var lab = RoomData.Get("lab");
            Assert.AreEqual("Occupied.", g.BuildBlocker(lab, 1, 0));
            Assert.AreEqual("The lift shaft is in the way.", g.BuildBlocker(RoomData.Get("corridor"), g.S.facility.shaftX, 0));
            Assert.AreEqual("Doesn't fit.", g.BuildBlocker(lab, g.S.facility.cols - 1, 0));
            Assert.AreEqual("Doesn't fit.", g.BuildBlocker(lab, -1, 0));
            Assert.AreEqual("Excavate here first.", g.BuildBlocker(lab, 0, 3));
            foreach (var def in RoomData.Rooms)
            {
                if (def.unlock != "" && !g.Researched(def.unlock)) StringAssert.StartsWith("Needs", g.RoomLocked(def), def.id);
                else if (def.cmd > 1) StringAssert.StartsWith("Needs Command Centre level", g.RoomLocked(def), def.id);
            }
            Assert.AreEqual("Only one allowed.", g.RoomLocked(RoomData.Get("command")));
            int x, y;
            Assert.IsTrue(TestKit.FindSpace(g, lab, out x, out y));
            Assert.IsNull(g.BuildBlocker(lab, x, y));
            foreach (var kv in lab.cost) g.S.res[kv.Key] = kv.Value - 1;
            Assert.AreEqual("Not enough resources.", g.BuildBlocker(lab, x, y));
            Assert.IsNull(g.StartBuild("lab", x, y));
            Assert.IsNull(g.StartBuild("no-such-room", x, y));
        }

        [Test]
        public void Build_CostsExactlyTheQuote_AndFinishesOnTime()
        {
            var sim = TestKit.Open(61);
            var g = sim.g;
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            var def = RoomData.Get("lab");
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 300;
            int x, y;
            Assert.IsTrue(TestKit.FindSpace(g, def, out x, out y));
            long dur = g.Duration(def.buildSec, "build.speed");
            int rooms = g.S.facility.rooms.Count;
            var room = g.StartBuild("lab", x, y);
            Assert.IsNotNull(room);
            foreach (var r in RoomData.Resources)
            {
                double c; def.cost.TryGetValue(r.id, out c);
                Assert.AreEqual(300 - c, g.Res(r.id), 1e-9, r.id);
            }
            Assert.AreEqual("building", room.state);
            Assert.AreEqual(rooms + 1, g.S.facility.rooms.Count);
            Assert.AreEqual("Occupied.", g.BuildBlocker(def, x, y), "the plot is taken as soon as work starts");
            Assert.IsNull(g.RoomWithFunc("research"), "a room under construction offers nothing");
            Assert.AreEqual("Wait for the crew to finish.", g.DemolishBlocker(room));
            sim.Jump(dur / 1000.0 - 1);
            Assert.AreEqual("building", room.state);
            sim.Jump(2);
            Assert.AreEqual("active", room.state);
            Assert.AreEqual(0, g.CountJobs("build"));
            Assert.IsNotNull(g.RoomWithFunc("research"));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void EveryRoom_CanBeBuilt_InAnUnlockedFacility()
        {
            foreach (var def in RoomData.Rooms)
            {
                if (def.id == "command") continue;
                var sim = TestKit.Open(62);
                var g = sim.g;
                TestKit.ResearchAll(g);
                g.RoomOfDef("command").level = 5;
                foreach (var room in new List<Room>(g.S.facility.rooms)) if (room.def == def.id && def.max == 1) g.S.facility.rooms.Remove(room);
                g.Touch();
                TestKit.Rich(g, 1e6);
                int x, y;
                Assert.IsTrue(TestKit.FindSpace(g, def, out x, out y), def.id);
                Assert.IsNull(g.BuildBlocker(def, x, y), def.id);
                var built = g.StartBuild(def.id, x, y);
                Assert.IsNotNull(built, def.id);
                sim.Jump(def.buildSec + 5);
                Assert.AreEqual("active", built.state, def.id + " did not finish within its nominal build time");
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)), def.id);
            }
        }

        [Test]
        public void RoomLimits_AreEnforced()
        {
            var sim = TestKit.Open(63);
            var g = sim.g;
            TestKit.ResearchAll(g);
            g.RoomOfDef("command").level = 5; g.Touch();
            foreach (var def in RoomData.Rooms)
            {
                if (def.max > 3) continue;
                while (g.CountRooms(def.id) < def.max) TestKit.AddRoom(g, def.id);
                Assert.IsNotNull(g.RoomLocked(def), def.id + " allows more than its limit of " + def.max);
            }
        }

        // ------------------------------------------------------------------ upgrading

        [Test]
        public void Upgrade_Blockers()
        {
            var sim = TestKit.Open(70);
            var g = sim.g;
            TestKit.Rich(g, 1e6);
            var hydro = g.RoomOfDef("hydro");
            var reactor = g.RoomOfDef("reactor");
            g.DamageRoom(reactor, 40);
            Assert.AreEqual("Repair it first.", g.UpgradeBlocker(reactor));
            Assert.IsNull(g.UpgradeBlocker(hydro));
            hydro.level = 2;
            Assert.AreEqual("Upgrade the Command Centre first.", g.UpgradeBlocker(hydro), "ordinary rooms may only be one level ahead of the Command Centre");
            var corridor = TestKit.AddRoom(g, "corridor");
            Assert.AreEqual("It's a corridor.", g.UpgradeBlocker(corridor));
            var cmd = g.RoomOfDef("command");
            StringAssert.StartsWith("Needs 8 rooms", g.UpgradeBlocker(cmd));
            while (g.S.facility.rooms.Count < 8) TestKit.AddRoom(g, "corridor");
            Assert.IsNull(g.UpgradeBlocker(cmd));
            cmd.level = B.maxRoomLevel;
            Assert.AreEqual("Fully upgraded.", g.UpgradeBlocker(cmd));
            cmd.level = 1; hydro.level = 1;
            TestKit.Rich(g, 0);
            Assert.AreEqual("Not enough resources.", g.UpgradeBlocker(hydro));
            Assert.IsFalse(g.StartUpgrade(hydro));
            Assert.AreEqual("active", hydro.state);
        }

        [Test]
        public void Upgrade_CostsExactlyTheQuote_RaisesTheLevelOnce_AndKeepsTheRoomWorking()
        {
            var sim = TestKit.Open(71);
            var g = sim.g;
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            var hydro = g.RoomOfDef("hydro");
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 400;
            var cost = g.UpgradeCost(hydro);
            long dur = g.UpgradeDuration(hydro);
            var staff = new List<int>(hydro.staff);
            Assert.IsTrue(g.StartUpgrade(hydro));
            foreach (var r in RoomData.Resources)
            {
                double c; cost.TryGetValue(r.id, out c);
                Assert.AreEqual(400 - c, g.Res(r.id), 1e-9, r.id);
            }
            Assert.AreEqual("upgrading", hydro.state);
            Assert.AreEqual("Busy.", g.UpgradeBlocker(hydro));
            Assert.IsFalse(g.StartUpgrade(hydro));
            Assert.AreEqual("Wait for the crew to finish.", g.DemolishBlocker(hydro));
            Assert.IsTrue(g.RoomRunning(hydro));
            sim.Jump(dur / 1000.0 + 1);
            Assert.AreEqual(2, hydro.level);
            Assert.AreEqual("active", hydro.state);
            CollectionAssert.AreEqual(staff, hydro.staff);
            Assert.AreEqual(1, g.Stat("upgraded"), 1e-9);
        }

        [Test]
        public void UpgradeCosts_AndTimes_GrowWithEveryLevel()
        {
            var g = TestKit.RichWorld(72).g;
            foreach (var def in RoomData.Rooms)
            {
                if (def.id == "corridor") continue;
                var room = g.RoomOfDef(def.id);
                double lastCost = 0; long lastTime = 0;
                for (int lvl = 1; lvl < B.maxRoomLevel; lvl++)
                {
                    room.level = lvl;
                    var cost = g.UpgradeCost(room);
                    foreach (var kv in cost) Assert.Greater(kv.Value, 0, def.id + " " + kv.Key);
                    double total = Sum(cost); long time = g.UpgradeDuration(room);
                    Assert.Greater(total, lastCost, def.id + " level " + lvl + " upgrade is not dearer than the last");
                    Assert.GreaterOrEqual(time, lastTime, def.id + " level " + lvl);
                    lastCost = total; lastTime = time;
                }
            }
        }

        [Test]
        public void Specialising_NeedsLevelThree_AndCanBeDoneOnce()
        {
            var sim = TestKit.Open(73);
            var g = sim.g;
            var hydro = g.RoomOfDef("hydro");
            Assert.IsFalse(g.CanSpecialise(hydro));
            Assert.IsFalse(g.ChooseSpec(hydro, "potatoes"));
            hydro.level = 3;
            Assert.IsTrue(g.CanSpecialise(hydro));
            Assert.IsFalse(g.ChooseSpec(hydro, "overclock"), "that belongs to the reactor");
            Assert.IsFalse(g.ChooseSpec(hydro, "nonsense"));
            double before = g.RoomOutput(hydro);
            Assert.IsTrue(g.ChooseSpec(hydro, "potatoes"));
            Assert.AreEqual(before * 1.30, g.RoomOutput(hydro), before * 0.01);
            Assert.IsFalse(g.ChooseSpec(hydro, "mushrooms"), "a specialisation is for keeps");
            Assert.AreEqual("potatoes", hydro.spec);
        }

        // ------------------------------------------------------------------ repair

        [Test]
        public void Repair_CostsExactlyTheQuote_AndRestoresTheRoom()
        {
            var sim = TestKit.Open(80);
            var g = sim.g;
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            var reactor = g.RoomOfDef("reactor");
            Assert.AreEqual("Nothing to repair.", g.RepairBlocker(reactor));
            g.DamageRoom(reactor, 60);
            Assert.AreEqual("damaged", reactor.state);
            Assert.AreEqual("Nothing to repair.", g.RepairBlocker(g.RoomOfDef("hydro")));
            g.S.res["materials"] = 0;
            StringAssert.StartsWith("Not enough", g.RepairBlocker(reactor));
            Assert.IsFalse(g.StartRepair(reactor));
            g.S.res["materials"] = 200; g.S.res["scrap"] = 200;
            var cost = g.RepairCost(reactor);
            double repairsBefore = g.Stat("repairs");
            Assert.AreEqual(Math.Ceiling(reactor.damage * 0.5), cost["materials"], 1e-9);
            long dur = g.RepairDuration(reactor);
            Assert.IsTrue(g.StartRepair(reactor));
            Assert.AreEqual(200 - cost["materials"], g.Res("materials"), 1e-9);
            Assert.AreEqual(200 - cost["scrap"], g.Res("scrap"), 1e-9);
            Assert.AreEqual("Already being repaired.", g.RepairBlocker(reactor));
            Assert.IsFalse(g.StartRepair(reactor));
            Assert.AreEqual("There's work in progress here.", g.DemolishBlocker(reactor));
            sim.Jump(dur / 1000.0 + 1);
            Assert.AreEqual("active", reactor.state);
            Assert.AreEqual(0, reactor.damage);
            Assert.AreEqual(repairsBefore + 1, g.Stat("repairs"), 1e-9);
        }

        [Test]
        public void ARepairKit_FixesARoomAtOnce_AndIsUsedUp()
        {
            var sim = TestKit.Open(81);
            var g = sim.g;
            var reactor = g.RoomOfDef("reactor");
            g.DamageRoom(reactor, 60);
            g.S.res["materials"] = 0; g.S.res["scrap"] = 0;
            Assert.IsFalse(g.StartRepair(reactor, true), "no kit, no resources");
            g.S.stock["repairkit"] = 1;
            Assert.IsTrue(g.StartRepair(reactor, true));
            Assert.AreEqual("active", reactor.state);
            Assert.AreEqual(0, g.Stock("repairkit"));
            g.S.stock["repairkit"] = 1;
            Assert.IsFalse(g.StartRepair(reactor, true), "nothing to repair");
            Assert.AreEqual(1, g.Stock("repairkit"), "a kit must not be wasted on a healthy room");
        }

        [Test]
        public void Damage_AccumulatesToAHundred_NeverDestroysARoom_AndSparesBuildingSites()
        {
            var sim = TestKit.Open(82);
            var g = sim.g;
            var hydro = g.RoomOfDef("hydro");
            int rooms = g.S.facility.rooms.Count;
            g.DamageRoom(hydro, 30);
            Assert.AreEqual("damaged", hydro.state); Assert.AreEqual(30, hydro.damage);
            g.DamageRoom(hydro, 500);
            Assert.AreEqual(100, hydro.damage);
            g.DamageRoom(hydro, -20); g.DamageRoom(null, 20);
            Assert.AreEqual(100, hydro.damage);
            Assert.AreEqual(rooms, g.S.facility.rooms.Count);
            var site = TestKit.AddRoom(g, "lab"); site.state = "building";
            g.DamageRoom(site, 50);
            Assert.AreEqual("building", site.state); Assert.AreEqual(0, site.damage);
            // Dearer the worse it is.
            hydro.damage = 20; double a = Sum(g.RepairCost(hydro));
            hydro.damage = 80; double b = Sum(g.RepairCost(hydro));
            Assert.Greater(b, a);
        }

        // ------------------------------------------------------------------ demolish / move

        [Test]
        public void Demolish_Blockers()
        {
            var sim = TestKit.RichWorld(90);
            var g = sim.g;
            StringAssert.StartsWith("You can't demolish the Command Centre", g.DemolishBlocker(g.RoomOfDef("command")));
            Assert.IsFalse(g.Demolish(g.RoomOfDef("command")));
            Room cell = null;
            foreach (var room in g.S.facility.rooms) if (room.def == "contain" && g.S.aliens.Exists(a => a.room == room.id)) cell = room;
            Assert.IsNotNull(cell);
            Assert.AreEqual("Move the specimens out first.", g.DemolishBlocker(cell));
            Assert.IsFalse(g.Demolish(cell));
            Assert.IsNotNull(g.RoomById(cell.id));
        }

        [Test]
        public void Demolish_RefundsHalfTheBuildCostPerLevel_FreesTheStaff_AndPaysOnlyOnce()
        {
            var sim = TestKit.Open(91);
            var g = sim.g;
            var lab = TestKit.AddRoom(g, "lab", 2);
            var h = TestKit.AddHuman(g, 5);
            Assert.IsTrue(g.Assign(h.id, lab.id));
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 10;
            var def = RoomData.Get("lab");
            int rooms = g.S.facility.rooms.Count;
            Assert.IsTrue(g.Demolish(lab));
            Assert.AreEqual(rooms - 1, g.S.facility.rooms.Count);
            Assert.IsNull(g.RoomById(lab.id));
            Assert.AreEqual(-1, h.room);
            var after = new Dictionary<string, double>(g.S.res);
            foreach (var kv in def.cost)
                Assert.AreEqual(Math.Min(g.Cap(kv.Key), 10 + Math.Ceiling(kv.Value * B.demolishRefund * 2)), g.Res(kv.Key), 1e-6, kv.Key);
            // A stale reference (a double tap, a menu left open) must not refund the room again.
            Assert.IsFalse(g.Demolish(lab), "the same room was demolished twice");
            foreach (var kv in after) Assert.AreEqual(kv.Value, g.Res(kv.Key), 1e-9, kv.Key + " was refunded twice");
            Assert.AreEqual(rooms - 1, g.S.facility.rooms.Count);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void BuildingAndDemolishing_IsNeverProfitable()
        {
            foreach (var def in RoomData.Rooms)
            {
                if (def.id == "command") continue;
                var sim = TestKit.Open(92);
                var g = sim.g;
                TestKit.ResearchAll(g); g.RoomOfDef("command").level = 5; g.Touch();
                foreach (var room in new List<Room>(g.S.facility.rooms)) if (room.def == def.id && def.max == 1) g.S.facility.rooms.Remove(room);
                g.Touch();
                foreach (var r in RoomData.Resources) g.S.res[r.id] = 100;
                foreach (var kv in def.cost) g.S.res[kv.Key] = Math.Max(g.Res(kv.Key), kv.Value);
                double before = Sum(g.S.res);
                int x, y;
                Assert.IsTrue(TestKit.FindSpace(g, def, out x, out y));
                var built = g.StartBuild(def.id, x, y);
                Assert.IsNotNull(built, def.id);
                built.state = "active"; g.S.jobs.Clear();
                Assert.IsTrue(g.Demolish(built), def.id);
                Assert.LessOrEqual(Sum(g.S.res), before + 1e-6, def.id + " can be flipped for a profit");
            }
        }

        [Test]
        public void Move_IsNeverFree_EvenForTheCommandCentre()
        {
            var g = TestKit.Open(94).g;
            foreach (var room in g.S.facility.rooms)
            {
                var cost = g.MoveCost(room);
                Assert.Greater(Sum(cost), 0, room.def + " can be relocated for nothing");
                foreach (var kv in cost) Assert.Greater(kv.Value, 0, room.def + " quotes a zero " + kv.Key);
            }
        }

        [Test]
        public void Move_ChargesTheQuote_KeepsTheStaff_AndRefusesBadPlots()
        {
            var sim = TestKit.Open(93);
            var g = sim.g;
            var hydro = g.RoomOfDef("hydro");
            var staff = new List<int>(hydro.staff);
            TestKit.AddRoom(g, "corridor");       // make sure the grid has a spare row dug
            int x, y;
            Assert.IsTrue(TestKit.FindSpace(g, RoomData.Get("hydro"), out x, out y));
            Assert.AreEqual("Occupied.", g.MoveBlocker(hydro, 1, 0));
            Assert.AreEqual("The lift shaft is in the way.", g.MoveBlocker(hydro, g.S.facility.shaftX, 0));
            Assert.IsNull(g.MoveBlocker(hydro, hydro.x, hydro.y), "moving onto its own footprint is harmless");
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            StringAssert.StartsWith("Relocation costs", g.MoveBlocker(hydro, x, y));
            Assert.IsFalse(g.Move(hydro, x, y));
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 200;
            var cost = g.MoveCost(hydro);
            Assert.Greater(Sum(cost), 0);
            Assert.IsTrue(g.Move(hydro, x, y));
            Assert.AreEqual(x, hydro.x); Assert.AreEqual(y, hydro.y);
            foreach (var kv in cost) Assert.AreEqual(200 - kv.Value, g.Res(kv.Key), 1e-9, kv.Key);
            CollectionAssert.AreEqual(staff, hydro.staff);
            var reactor = g.RoomOfDef("reactor");
            g.DamageRoom(reactor, 30);
            Assert.AreEqual("Only working rooms can be relocated.", g.MoveBlocker(reactor, 0, 0));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        // ------------------------------------------------------------------ durations

        [Test]
        public void Timers_AreFasterEarlyOn_AndNeverShorterThanThreeSeconds()
        {
            var sim = new Sim(100);
            var g = sim.g;
            Assert.IsFalse(g.TutorialDone);
            Assert.AreEqual(B.globalTimeScale * B.tutorialTimeScale, g.TimeScale(), 1e-6);
            Assert.AreEqual(3000, g.Duration(1), "the floor");
            Assert.AreEqual(1000 * B.tutorialTimeScale * 1000, g.Duration(1000), 1.0);
            g.SkipTutorial();
            Assert.AreEqual(B.globalTimeScale * B.earlyTimeScale, g.TimeScale(), 1e-6);
            g.RoomOfDef("command").level = 2; g.Touch();
            Assert.AreEqual(B.globalTimeScale, g.TimeScale(), 1e-6);
            Assert.AreEqual(1000000, g.Duration(1000), 1.0);
        }
    }
}
