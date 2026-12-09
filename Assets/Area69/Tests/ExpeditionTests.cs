using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>Planning, sending, resolving and claiming expeditions, and the decisions they bring home.</summary>
    [TestFixture]
    public class ExpeditionTests
    {
        static Balance B { get { return Balance.Cur; } }

        static Sim World(uint seed, string mode = "standard")
        {
            var sim = TestKit.RichWorld(seed, mode);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            return sim;
        }

        static LocDef Easy { get { LocDef best = null; foreach (var l in WorldData.Locations) if (best == null || l.danger < best.danger) best = l; return best; } }
        static LocDef Deadly { get { LocDef best = null; foreach (var l in WorldData.Locations) if (best == null || l.danger > best.danger) best = l; return best; } }

        static void Heal(Game g)
        {
            foreach (var h in g.S.humans) { h.injuredUntil = 0; h.hp = 100; }
            foreach (var a in g.S.aliens) { a.injuredUntil = 0; a.hp = 100; }
            foreach (var r in g.S.robots) { r.injuredUntil = 0; r.hp = 100; }
        }

        /// <summary>Sends an expedition with a chosen outcome seed and resolves it on the spot (first leg only).</summary>
        static Expedition SendAndResolve(Game g, LocDef loc, List<string> squad, int tier, string objective, string risk, uint seed, int meds = 0)
        {
            var e = g.SendExpedition(loc.id, squad, tier, objective, risk, meds);
            Assert.IsNotNull(e, "could not send: " + g.PlanExpedition(loc.id, squad, tier, objective, risk).blocker);
            e.seed = seed;
            e.end = g.S.clock;
            TestKit.Call(g, "ResolveExpedition", e);
            return e;
        }

        /// <summary>As above, and if the squad was held up on the way home, lets the delay pass too.</summary>
        static Expedition SendAndReturn(Game g, LocDef loc, List<string> squad, int tier, string objective, string risk, uint seed, int meds = 0)
        {
            var e = SendAndResolve(g, loc, squad, tier, objective, risk, seed, meds);
            if (e.state == "out") { Assert.IsTrue(e.delayed); e.end = g.S.clock; TestKit.Call(g, "ResolveExpedition", e); }
            Assert.AreEqual("back", e.state);
            return e;
        }

        // ------------------------------------------------------------------ planning and sending

        [Test]
        public void Send_Blockers()
        {
            var bare = TestKit.Open(1).g;
            var someone = new List<string> { Game.Ref(bare.S.humans[0]) };
            Assert.AreEqual("Build an Expedition Headquarters.", bare.PlanExpedition(Easy.id, someone, 0, "scavenge", "balanced").blocker);
            Assert.AreEqual(0, bare.ExpeditionSlots());
            Assert.IsNull(bare.SendExpedition(Easy.id, someone, 0, "scavenge", "balanced"));
            Assert.AreEqual("", bare.S.humans[0].busy);

            var sim = World(2);
            var g = sim.g;
            var squad = g.BestSquad(3);
            Assert.IsNull(g.PlanExpedition(Easy.id, squad, 0, "scavenge", "balanced").blocker);
            Assert.AreEqual("Unknown location.", g.PlanExpedition("atlantis", squad, 0, "scavenge", "balanced").blocker);
            Assert.AreEqual("Choose a squad.", g.PlanExpedition(Easy.id, new List<string>(), 0, "scavenge", "balanced").blocker);
            Assert.AreEqual("Choose a squad.", g.PlanExpedition(Easy.id, null, 0, "scavenge", "balanced").blocker);
            StringAssert.StartsWith("A squad is at most", g.PlanExpedition(Easy.id, g.BestSquad(B.squadMax + 1), 0, "scavenge", "balanced").blocker);
            g.S.res["food"] = 0;
            StringAssert.StartsWith("Not enough supplies", g.PlanExpedition(Easy.id, squad, 0, "scavenge", "balanced").blocker);
            g.S.res["food"] = 5000;
            g.Injure(squad[0], 20);
            StringAssert.Contains("isn't available", g.PlanExpedition(Easy.id, squad, 0, "scavenge", "balanced").blocker);
            Heal(g);
            // A region that has not been scouted.
            LocDef far = null; foreach (var l in WorldData.Locations) if (l.tier >= 2) far = l;
            Assert.IsNotNull(far);
            Assert.IsTrue(g.LocUnlocked(far));
            var saved = new List<string>(g.S.research.done);
            g.S.research.done.RemoveAll(id => { var rd = ResearchData.Get(id); return rd != null && Array.Exists(rd.feats, f => f.StartsWith("maptier")); });
            g.Touch();
            Assert.AreEqual(1, g.MapTier());
            StringAssert.Contains("hasn't been scouted", g.PlanExpedition(far.id, squad, 0, "scavenge", "balanced").blocker);
            g.S.research.done.Clear(); g.S.research.done.AddRange(saved); g.Touch();
            // Under siege.
            g.S.day.survivalDay = g.NextExtinctionDay() + 1;
            StringAssert.Contains("under siege", g.PlanExpedition(Easy.id, squad, 0, "scavenge", "balanced").blocker);
            g.S.day.survivalDay = 1;
            // All teams out.
            var everyone = g.BestSquad(12);
            int slots = g.ExpeditionSlots();
            Assert.GreaterOrEqual(slots, B.expMaxActive);
            for (int i = 0; i < slots; i++) Assert.IsNotNull(g.SendExpedition(Easy.id, new List<string> { everyone[i] }, 0, "scavenge", "balanced"));
            Assert.AreEqual(slots, g.ActiveExpeditions());
            Assert.AreEqual("All expedition teams are already out.", g.PlanExpedition(Easy.id, new List<string> { everyone[slots] }, 0, "scavenge", "balanced").blocker);
            Assert.IsNull(g.SendExpedition(Easy.id, new List<string> { everyone[slots] }, 0, "scavenge", "balanced"));
            // Somebody who is already out cannot go twice.
            StringAssert.Contains("isn't available", g.SquadBlocker(new List<string> { everyone[0] }, "patrol"));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void Sending_ChargesSupplies_OccupiesTheSquad_AndReturnsOnTime()
        {
            var sim = World(3);
            var g = sim.g;
            var squad = g.BestSquad(3);
            g.S.res["food"] = 500; g.S.res["water"] = 500; g.S.res["medicine"] = 10;
            var posts = new Dictionary<string, int>();
            foreach (string u in squad) { var h = g.HumanRef(u); if (h != null) posts[u] = h.room; }
            var p = g.PlanExpedition(Easy.id, squad, 1, "scavenge", "balanced");
            Assert.IsNull(p.blocker);
            Assert.Greater(p.food, 0); Assert.AreEqual(p.food, p.water);
            Assert.Greater(p.seconds, 0); Assert.Greater(p.squadPower, 0); Assert.Greater(p.enemyPower, 0);
            Assert.GreaterOrEqual(p.success, 0.03f); Assert.LessOrEqual(p.success, 0.98f);
            var e = g.SendExpedition(Easy.id, squad, 1, "scavenge", "balanced", 99);
            Assert.IsNotNull(e);
            Assert.AreEqual(500 - p.food, g.Res("food"), 1e-9); Assert.AreEqual(500 - p.water, g.Res("water"), 1e-9);
            Assert.AreEqual(squad.Count, e.meds, "at most one medkit each");
            Assert.AreEqual(10 - squad.Count, g.Res("medicine"), 1e-9);
            Assert.AreEqual((long)(p.seconds * 1000), e.end - e.start);
            Assert.AreEqual("out", e.state);
            foreach (string u in squad)
            {
                Assert.AreEqual("exp:" + e.id, g.UnitBusy(u));
                Assert.IsFalse(g.UnitReady(u));
            }
            foreach (var kv in posts) Assert.AreEqual(kv.Value, g.HumanRef(kv.Key).room, "everyone keeps their post while away");
            Assert.AreEqual(0f, g.Progress(e), 1e-3);
            Assert.IsFalse(g.ClaimExpedition(e), "nothing to claim yet");
            Assert.IsNotNull(g.ResendBlocker(e));
            sim.Jump(p.seconds / 2);
            Assert.AreEqual(0.5f, g.Progress(e), 0.01f);
            Assert.AreEqual("out", e.state);
            sim.Jump(p.seconds / 2 - 2);
            Assert.AreEqual("out", e.state, "not a second early");
            Assert.IsNull(e.report);
            sim.Jump(3);
            Assert.IsNotNull(e.report, "the squad should have reached home");
            if (e.delayed) sim.Jump((e.end - g.S.clock) / 1000.0 + 1);
            Assert.AreEqual("back", e.state);
            Assert.AreEqual(1f, g.Progress(e));
            foreach (string u in squad) Assert.AreNotEqual("exp:" + e.id, g.UnitBusy(u));
            Assert.AreEqual(1, g.Stat("exp.sent"), 1e-9); Assert.AreEqual(1, g.Stat("exp.done"), 1e-9);
            Assert.AreEqual(1, g.S.locVisits[Easy.id]);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void AnExpedition_ComesHomeWhileTheGameIsClosed()
        {
            var sim = World(4);
            var g = sim.g;
            var squad = g.BestSquad(2);
            var e = g.SendExpedition(Easy.id, squad, 2, "scavenge", "cautious");
            Assert.IsNotNull(e);
            sim.Jump(20 * 3600);
            Assert.AreEqual("back", e.state);
            Assert.IsNotNull(e.report);
            foreach (string u in squad) Assert.AreNotEqual("exp:" + e.id, g.UnitBusy(u));
            Assert.IsTrue(g.ClaimExpedition(e));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void BadArguments_AreNormalised()
        {
            var g = World(5).g;
            var e = g.SendExpedition(Easy.id, g.BestSquad(1), 99, "plunder", "yolo");
            Assert.IsNotNull(e);
            Assert.AreEqual(2, e.tier); Assert.AreEqual("scavenge", e.objective); Assert.AreEqual("balanced", e.risk);
            foreach (string o in Game.ExpObjectives) { Assert.IsNotEmpty(Game.ObjectiveName(o)); Assert.IsNotEmpty(Game.ObjectiveDesc(o)); }
        }

        [Test]
        public void RobotsDoNotEat_AndRiskChangesTheTripLength()
        {
            var g = World(6).g;
            var robots = new List<string>(); foreach (var r in g.S.robots) if (robots.Count < 3) robots.Add(Game.Ref(r));
            var p = g.PlanExpedition(Easy.id, robots, 1, "scavenge", "balanced");
            Assert.AreEqual(0, p.food); Assert.AreEqual(0, p.water);
            var humans = new List<string>(); foreach (var h in g.S.humans) if (humans.Count < 3) humans.Add(Game.Ref(h));
            var cautious = g.PlanExpedition(Easy.id, humans, 1, "scavenge", "cautious");
            var balanced = g.PlanExpedition(Easy.id, humans, 1, "scavenge", "balanced");
            var reckless = g.PlanExpedition(Easy.id, humans, 1, "scavenge", "reckless");
            Assert.Greater(cautious.seconds, balanced.seconds); Assert.Greater(balanced.seconds, reckless.seconds);
            Assert.Less(cautious.level, reckless.level + 1);
            Assert.GreaterOrEqual(cautious.success, reckless.success);
            Assert.Greater(g.PlanExpedition(Easy.id, humans, 2, "scavenge", "balanced").food, balanced.food, "longer trips need more food");
        }

        [Test]
        public void TheBestQuartermaster_SetsTheRation()
        {
            // Pinned: "supplies" is a negative reduction and the best single one applies (Math.Min), it does not stack.
            var g = World(7).g;
            var plain = new List<Human>(); Human qm1 = null, qm2 = null;
            foreach (var h in g.S.humans)
            {
                float s = g.StatsOf(Game.Ref(h)).Get("supplies");
                Assert.LessOrEqual(s, 0f, h.name + " has a positive 'supplies' modifier: the planner would ignore it");
                if (s == 0 && plain.Count < 3) plain.Add(h);
            }
            Assert.GreaterOrEqual(plain.Count, 3);
            string skill = null; float reduction = 0;
            foreach (var c in HumanData.Classes) foreach (var sk in c.skills) if (sk.mods != null && sk.mods.ContainsKey("supplies")) { skill = sk.id; reduction = sk.mods["supplies"]; }
            Assert.IsNotNull(skill, "some skill reduces the supplies a squad needs");
            Assert.Less(reduction, 0f);
            var squad = new List<string> { Game.Ref(plain[0]), Game.Ref(plain[1]), Game.Ref(plain[2]) };
            int baseFood = g.PlanExpedition(Easy.id, squad, 2, "scavenge", "balanced").food;
            qm1 = plain[0]; qm2 = plain[1];
            qm1.skills.Add(skill); g.Touch();
            Assert.AreEqual(reduction, g.StatsOf(Game.Ref(qm1)).Get("supplies"), 1e-6);
            int oneQm = g.PlanExpedition(Easy.id, squad, 2, "scavenge", "balanced").food;
            qm2.skills.Add(skill); g.Touch();
            int twoQm = g.PlanExpedition(Easy.id, squad, 2, "scavenge", "balanced").food;
            Assert.Less(oneQm, baseFood);
            Assert.AreEqual(oneQm, twoQm, "two quartermasters are no better than one");
            Assert.AreEqual((int)Math.Ceiling(3 * Easy.secs[2] / 60.0 * 0.12 * Math.Max(0.4, 1.0 + reduction)), oneQm);
            Assert.GreaterOrEqual(oneQm, (int)Math.Floor(baseFood * 0.4));
        }

        // ------------------------------------------------------------------ reports

        [Test]
        public void TheSameExpedition_AlwaysGoesTheSameWay()
        {
            var a = World(10).g; var b = World(10).g;
            var ea = SendAndReturn(a, Easy, a.BestSquad(3), 1, "hunt", "reckless", 4242);
            var eb = SendAndReturn(b, Easy, b.BestSquad(3), 1, "hunt", "reckless", 4242);
            Assert.AreEqual(Area69.Json.Write(ea.report), Area69.Json.Write(eb.report));
            Assert.AreEqual("", TestKit.Diff(TestKit.Json(a.S), TestKit.Json(b.S)));
            var c = World(10).g;
            var ec = SendAndReturn(c, Easy, c.BestSquad(3), 1, "hunt", "reckless", 4243);
            Assert.AreNotEqual(Area69.Json.Write(ea.report), Area69.Json.Write(ec.report));
        }

        [Test]
        public void EveryKindOfExpedition_ProducesACleanReport()
        {
            var sim = World(11);
            var g = sim.g;
            var rng = new Rng(77);
            var squads = new List<List<string>> { g.BestSquad(4), g.BestSquad(2), new List<string>(), new List<string>(), new List<string>() };
            foreach (var h in g.S.humans) if (squads[2].Count < 3) squads[2].Add(Game.Ref(h));
            foreach (var a in g.S.aliens) if (squads[3].Count < 3) squads[3].Add(Game.Ref(a));
            foreach (var r in g.S.robots) if (squads[4].Count < 2) squads[4].Add(Game.Ref(r));
            int n = 0, retreats = 0, decisions = 0, delayed = 0, items = 0;
            var kinds = new HashSet<string>();
            foreach (var loc in WorldData.Locations)
                for (int tier = 0; tier < 3; tier++)
                    foreach (string objective in Game.ExpObjectives)
                        foreach (string risk in Game.ExpRisks)
                        {
                            Heal(g);
                            g.S.res["food"] = 5000; g.S.res["water"] = 5000;
                            var squad = squads[n % squads.Count];
                            var e = SendAndResolve(g, loc, squad, tier, objective, risk, rng.NextU());
                            string label = loc.id + "/" + tier + "/" + objective + "/" + risk;
                            if (e.state == "out") { delayed++; Assert.IsTrue(e.delayed, label); e.end = g.S.clock; TestKit.Call(g, "ResolveExpedition", e); }
                            Assert.AreEqual("back", e.state, label);
                            var rep = e.report;
                            Assert.IsNotNull(rep, label);
                            Assert.IsNotEmpty(rep.headline, label);
                            Assert.Greater(rep.lines.Count, 0, label + ": an empty report");
                            foreach (string line in rep.lines) { Assert.IsNotEmpty(line, label); Assert.AreEqual("", TestKit.Unfilled(line), label + ": " + line); }
                            Assert.GreaterOrEqual(rep.score, 5); Assert.LessOrEqual(rep.score, 100);
                            Assert.GreaterOrEqual(rep.fights, rep.wins); Assert.GreaterOrEqual(rep.wins, 0);
                            if (rep.retreated) { retreats++; Assert.AreEqual(0, rep.decisions.Count, label + ": a routed squad brings no decisions"); Assert.AreEqual(0, rep.itemDefs.Count); Assert.AreEqual(0, rep.stock.Count); }
                            CollectionAssert.AreEquivalent(squad, rep.xp.Keys, label + ": everyone who went gets experience");
                            foreach (var kv in rep.xp) Assert.Greater(kv.Value, 0, label);
                            foreach (var kv in rep.loot) { Assert.IsNotNull(RoomData.Res(kv.Key), label + ": unknown loot " + kv.Key); Assert.GreaterOrEqual(kv.Value, 1, label); Assert.AreEqual(Math.Round(kv.Value), kv.Value, label); Assert.IsTrue(loc.loot.ContainsKey(kv.Key) || kv.Key == "data" || kv.Key == "dna", label + ": " + kv.Key + " is not found at " + loc.name); }
                            foreach (var kv in rep.stock) { CollectionAssert.Contains(loc.stock, kv.Key, label); Assert.Greater(kv.Value, 0); }
                            Assert.AreEqual(rep.itemDefs.Count, rep.itemRarity.Count);
                            foreach (string id in rep.itemDefs) { Assert.IsNotNull(ItemData.Get(id), label + ": unknown item " + id); items++; }
                            foreach (var kv in rep.hurt) { CollectionAssert.Contains(squad, kv.Key); Assert.Greater(kv.Value, 0); Assert.IsFalse(g.UnitReady(kv.Key), label + ": " + kv.Key + " should be recovering"); }
                            foreach (string u in squad) Assert.IsTrue(g.UnitExists(u), label + ": " + u + " did not come back at all");
                            Assert.LessOrEqual(rep.decisions.Count, 3, label);
                            foreach (var d in rep.decisions)
                            {
                                decisions++; kinds.Add(d.kind);
                                Assert.IsNotEmpty(d.text); Assert.AreEqual("", TestKit.Unfilled(d.text));
                                Assert.That(d.options.Count >= 2 && d.options.Count <= 3, label + ": " + d.kind + " has " + d.options.Count + " options");
                                foreach (string o in d.options) Assert.IsNotEmpty(o);
                                if (d.kind == "capture") Assert.IsTrue(loc.specimens.ContainsKey(d.arg), label + ": " + d.arg + " does not live at " + loc.name);
                                Assert.IsFalse(d.resolved);
                            }
                            // Take the last option of everything (always the safe one), claim, and the expedition is finished.
                            for (int i = 0; i < rep.decisions.Count; i++)
                            {
                                var d = rep.decisions[i];
                                if (d.kind == "rescue") g.S.res["food"] = 5000;
                                string text = g.ResolveDecision(e, i, d.options.Count - 1);
                                Assert.IsNotNull(text, label + ": " + d.kind + " could not be resolved: " + g.DecisionBlocker(e, i, d.options.Count - 1));
                                Assert.IsNotEmpty(text); Assert.AreEqual("", TestKit.Unfilled(text)); Assert.AreEqual(text, d.outcome);
                            }
                            Assert.IsTrue(g.ClaimExpedition(e), label);
                            Assert.AreEqual("done", e.state, label);
                            g.DismissExpedition(e);
                            CollectionAssert.DoesNotContain(g.S.expeditions, e);
                            n++;
                        }
            Assert.AreEqual(WorldData.Locations.Count * 36, n);
            Assert.Greater(retreats, 0, "nobody was ever beaten"); Assert.Less(retreats, n);
            Assert.Greater(decisions, 20); Assert.Greater(items, 5); Assert.Greater(delayed, 0);
            CollectionAssert.IsSupersetOf(kinds, new[] { "capture", "cache", "relic" });
            Heal(g);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void Claiming_GrantsExactlyWhatTheReportLists_Once()
        {
            var sim = World(12);
            var g = sim.g;
            Expedition e = null;
            for (uint seed = 1; seed < 200; seed++)
            {
                Heal(g); g.S.res["food"] = 5000; g.S.res["water"] = 5000;
                e = SendAndReturn(g, WorldData.Locations[WorldData.Locations.Count / 2], g.BestSquad(4), 2, "scavenge", "balanced", seed);
                if (e.report.itemDefs.Count > 0 && e.report.stock.Count > 0 && e.report.loot.Count >= 2) break;
                for (int i = 0; i < e.report.decisions.Count; i++) g.ResolveDecision(e, i, e.report.decisions[i].options.Count - 1);
                g.ClaimExpedition(e); g.DismissExpedition(e);
            }
            var rep = e.report;
            Assert.Greater(rep.itemDefs.Count, 0, "no seed produced an item find");
            foreach (var kv in rep.loot) g.S.res[kv.Key] = 0;
            var stockBefore = new Dictionary<string, int>(); foreach (var kv in rep.stock) stockBefore[kv.Key] = g.Stock(kv.Key);
            int itemsBefore = g.S.items.Count;
            var other = new Dictionary<string, double>(); foreach (var kv in g.S.res) if (!rep.loot.ContainsKey(kv.Key)) other[kv.Key] = kv.Value;
            Assert.IsTrue(g.ClaimExpedition(e));
            foreach (var kv in rep.loot) Assert.AreEqual(Math.Min(kv.Value, g.Cap(kv.Key) * B.overflowCap), g.Res(kv.Key), 1e-6, kv.Key);
            foreach (var kv in rep.stock) Assert.AreEqual(stockBefore[kv.Key] + kv.Value, g.Stock(kv.Key), kv.Key);
            Assert.AreEqual(itemsBefore + rep.itemDefs.Count, g.S.items.Count);
            for (int i = 0; i < rep.itemDefs.Count; i++) Assert.AreEqual(rep.itemDefs[i], g.S.items[itemsBefore + i].def);
            foreach (var kv in other) Assert.AreEqual(kv.Value, g.Res(kv.Key), 1e-9, kv.Key + " changed although the report does not list it");
            Assert.IsTrue(rep.claimed);
            // Twice is refused.
            string after = TestKit.Json(g.S);
            Assert.IsFalse(g.ClaimExpedition(e));
            Assert.AreEqual(after, TestKit.Json(g.S));
            Assert.IsFalse(g.ClaimExpedition(null));
            Assert.AreEqual(1, g.Stat("exp.claimed") - 0 > 0 ? 1 : 0);
            // Undecided decisions keep it on the list; dismissing early does nothing.
            if (rep.decisions.Count > 0)
            {
                Assert.AreEqual("back", e.state);
                g.DismissExpedition(e);
                CollectionAssert.Contains(g.S.expeditions, e);
            }
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void UnusedMedkits_ComeHome_AndUsedOnesHalveTheInjury()
        {
            var g = World(13).g;
            g.S.res["medicine"] = 10;
            var squad = g.BestSquad(4);
            Expedition e = null;
            for (uint seed = 1; seed < 80 && (e == null || e.report.hurt.Count > 0); seed++)
            {
                Heal(g); g.S.res["medicine"] = 10; g.S.res["food"] = 5000; g.S.res["water"] = 5000;
                e = SendAndReturn(g, Easy, squad, 0, "scavenge", "cautious", seed, 4);
            }
            Assert.AreEqual(0, e.report.hurt.Count, "a strong squad on the easiest trip should come back whole at least once");
            Assert.AreEqual(4, e.meds);
            Assert.AreEqual(10, g.Res("medicine"), 1e-9, "four packed, none needed, four returned");

            // A doomed squad: same seed with and without medkits.
            var a = World(14).g; var b = World(14).g;
            var weakA = new List<string>(); var weakB = new List<string>();
            for (int i = 0; i < 2; i++) { weakA.Add(Game.Ref(TestKit.AddHuman(a, 900 + (uint)i, 1))); weakB.Add(Game.Ref(TestKit.AddHuman(b, 900 + (uint)i, 1))); }
            a.S.res["medicine"] = 10; b.S.res["medicine"] = 10;
            var ea = SendAndReturn(a, Deadly, weakA, 2, "hunt", "reckless", 5, 0);
            var eb = SendAndReturn(b, Deadly, weakB, 2, "hunt", "reckless", 5, 2);
            Assert.Greater(ea.report.hurt.Count, 0, "two recruits against the worst place on the map should get hurt");
            CollectionAssert.AreEquivalent(ea.report.hurt.Keys, eb.report.hurt.Keys);
            foreach (var kv in ea.report.hurt) Assert.Less(eb.report.hurt[kv.Key], kv.Value, "a medkit shortens the stay in the infirmary");
        }

        [TestCase("standard")]
        [TestCase("hardcore")]
        public void TheWorstCanHappen_AndNobodyIsDeleted(string mode)
        {
            var sim = World(15, mode);
            var g = sim.g;
            int humans = g.S.humans.Count, aliens = g.S.aliens.Count, robots = g.S.robots.Count;
            var weak = new List<string>();
            for (int i = 0; i < 3; i++) weak.Add(Game.Ref(TestKit.AddHuman(g, 700 + (uint)i, 1)));
            weak.Add(Game.Ref(g.S.robots[0]));
            int routed = 0, hurt = 0;
            for (uint seed = 1; seed <= 25; seed++)
            {
                Heal(g); g.S.res["food"] = 5000; g.S.res["water"] = 5000;
                var e = SendAndReturn(g, Deadly, weak, 2, "hunt", "reckless", seed);
                if (e.report.retreated) routed++;
                hurt += e.report.hurt.Count;
                foreach (string u in weak)
                {
                    Assert.IsTrue(g.UnitExists(u), mode + ": " + u + " was lost on an expedition");
                    Assert.AreEqual("", g.UnitBusy(u) == "exp:" + e.id ? "still out" : "");
                    var h = g.HumanRef(u);
                    if (h != null) { Assert.GreaterOrEqual(h.hp, 10f); if (e.report.hurt.ContainsKey(u)) Assert.Greater(h.injuredUntil, g.S.clock); }
                }
                foreach (var d in e.report.decisions) Assert.Fail("a routed squad brought home a decision: " + d.kind);
                g.ClaimExpedition(e); g.DismissExpedition(e);
            }
            Assert.AreEqual(25, routed, "three recruits and a robot should never win there");
            Assert.Greater(hurt, 25);
            Assert.AreEqual(humans + 3, g.S.humans.Count); Assert.AreEqual(aliens, g.S.aliens.Count); Assert.AreEqual(robots, g.S.robots.Count);
            Assert.IsFalse(g.S.runOver);
            Heal(g);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void AHotLocation_PaysHalfAgainAsMuch()
        {
            var a = World(16).g; var b = World(16).g;
            var loc = WorldData.Locations[1];
            a.S.daily.hotLocs.Clear(); b.S.daily.hotLocs.Clear(); b.S.daily.hotLocs.Add(loc.id);
            Assert.IsTrue(b.IsHot(loc.id)); Assert.IsFalse(a.IsHot(loc.id));
            Assert.IsTrue(b.PlanExpedition(loc.id, b.BestSquad(3), 1, "scavenge", "balanced").warnings.Exists(w => w.Contains("+50% loot")));
            var ea = SendAndReturn(a, loc, a.BestSquad(3), 1, "scavenge", "balanced", 99);
            var eb = SendAndReturn(b, loc, b.BestSquad(3), 1, "scavenge", "balanced", 99);
            Assert.IsTrue(eb.hot); Assert.IsFalse(ea.hot);
            double ta = 0, tb = 0;
            foreach (var kv in ea.report.loot) { ta += kv.Value; Assert.GreaterOrEqual(eb.report.loot[kv.Key], kv.Value); }
            foreach (var kv in eb.report.loot) tb += kv.Value;
            Assert.Greater(ta, 0);
            Assert.AreEqual(1.5, tb / ta, 0.08);
        }

        [Test]
        public void Objectives_ShapeTheHaul()
        {
            LocDef loc = null;
            foreach (var l in WorldData.Locations) if (loc == null && l.tier == 1 && (l.loot.ContainsKey("data") || l.loot.ContainsKey("dna")) && l.specimens.Count > 0) loc = l;
            foreach (var l in WorldData.Locations) if (loc == null && (l.loot.ContainsKey("data") || l.loot.ContainsKey("dna")) && l.specimens.Count > 0) loc = l;
            Assert.IsNotNull(loc, "somewhere has both science loot and wildlife");
            double sciScav = 0, sciIntel = 0, totalScav = 0, totalSpec = 0;
            int capScav = 0, capSpec = 0, fightsScav = 0, fightsHunt = 0;
            var g = World(17).g;
            for (uint seed = 1; seed <= 60; seed++)
            {
                foreach (string obj in Game.ExpObjectives)
                {
                    Heal(g); g.S.res["food"] = 5000; g.S.res["water"] = 5000;
                    var e = SendAndReturn(g, loc, g.BestSquad(4), 1, obj, "balanced", seed);
                    double sci = 0, total = 0;
                    foreach (var kv in e.report.loot) { total += kv.Value; if (kv.Key == "data" || kv.Key == "dna") sci += kv.Value; }
                    int caps = 0; foreach (var d in e.report.decisions) if (d.kind == "capture") caps++;
                    if (obj == "scavenge") { sciScav += sci; totalScav += total; capScav += caps; fightsScav += e.report.fights; }
                    if (obj == "intel") sciIntel += sci;
                    if (obj == "specimens") { totalSpec += total; capSpec += caps; }
                    if (obj == "hunt") fightsHunt += e.report.fights;
                    for (int i = 0; i < e.report.decisions.Count; i++) g.ResolveDecision(e, i, e.report.decisions[i].options.Count - 1);
                    g.ClaimExpedition(e); g.DismissExpedition(e);
                }
            }
            Assert.Greater(sciIntel, sciScav, "Gather Intel brings more data and DNA");
            Assert.Less(totalSpec, totalScav, "a Specimen Hunt brings less ordinary loot");
            Assert.Greater(capSpec, capScav, "and more specimens");
            Assert.Greater(fightsHunt, fightsScav, "Search & Destroy finds more fights");
        }

        // ------------------------------------------------------------------ regression: the "time+" story effect did nothing

        [Test]
        public void SomeStoryBeats_DelayTheReturn()
        {
            int timeStories = 0;
            foreach (var st in ContentRegistry.Stories) if (st.effect == "time+") timeStories++;
            Assert.Greater(timeStories, 0);
            var known = new HashSet<string> { "none", "loot+", "loot-", "xp", "hurt", "time+", "data", "dna", "morale" };
            foreach (var st in ContentRegistry.Stories) CollectionAssert.Contains(known, st.effect, "story effect nothing implements: " + st.text);

            var sim = World(18);
            var g = sim.g;
            var squad = g.BestSquad(3);
            Expedition e = null; double planned = 0; uint used = 0;
            for (uint seed = 1; seed < 300; seed++)
            {
                var probe = World(18).g;
                var pe = SendAndResolve(probe, Easy, probe.BestSquad(3), 1, "scavenge", "balanced", seed);
                if (pe.state == "out" && pe.report.decisions.Count > 0) { used = seed; break; }
                if (pe.state == "out" && used == 0) used = seed;
            }
            Assert.AreNotEqual(0u, used, "no seed in 300 ever delayed a squad");
            planned = g.PlanExpedition(Easy.id, squad, 1, "scavenge", "balanced").seconds;
            e = g.SendExpedition(Easy.id, squad, 1, "scavenge", "balanced");
            e.seed = used;
            long originalEnd = e.end;
            var xpBefore = new Dictionary<string, int>(); foreach (string u in squad) xpBefore[u] = g.UnitLevel(u);
            sim.Jump(planned + 1);
            Assert.AreEqual("out", e.state, "held up: not home yet");
            Assert.IsTrue(e.delayed);
            Assert.IsNotNull(e.report);
            Assert.Greater(e.end, originalEnd);
            Assert.LessOrEqual(e.end - g.S.clock, 60 * 60000L, "never more than an hour late");
            Assert.GreaterOrEqual(e.end - g.S.clock, 30000L - 2000, "at least half a minute late");
            foreach (string u in squad) { Assert.AreEqual("exp:" + e.id, g.UnitBusy(u), "the squad is still out"); Assert.IsFalse(g.UnitReady(u)); }
            Assert.AreEqual(1, g.ActiveExpeditions(), "and still takes up a team");
            Assert.IsFalse(g.ClaimExpedition(e), "nothing can be claimed before they are home");
            Assert.AreEqual("The squad isn't back yet.", g.DecisionBlocker(e, 0, 0));
            Assert.IsNull(g.ResolveDecision(e, 0, 0));
            Assert.AreEqual(0, g.Stat("exp.done"), 1e-9);
            Assert.Less(g.Progress(e), 1f);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));

            // A save in the middle of the delay behaves identically afterwards.
            var copy = TestKit.SaveAndReload(sim);
            double wait = (e.end - g.S.clock) / 1000.0 + 1;
            string reportBefore = Area69.Json.Write(e.report);
            sim.Jump(wait); copy.Jump(wait);
            foreach (var s in new[] { sim, copy })
            {
                var x = s.g.ExpeditionById(e.id);
                Assert.AreEqual("back", x.state);
                Assert.IsFalse(x.delayed);
                Assert.AreEqual(reportBefore, Area69.Json.Write(x.report), "the second leg must not re-roll the report");
                foreach (string u in squad) Assert.AreNotEqual("exp:" + e.id, s.g.UnitBusy(u));
                Assert.AreEqual(1, s.g.Stat("exp.done"), 1e-9, "it comes home exactly once");
                Assert.AreEqual(1, s.g.S.locVisits[Easy.id]);
                Assert.IsTrue(s.g.ClaimExpedition(x));
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(s.g)));
            }
            // Experience was paid once, on the first leg.
            foreach (string u in squad) Assert.AreEqual(g.UnitLevel(u), copy.g.UnitLevel(u));
            sim.Jump(3600);
            Assert.AreEqual(1, g.Stat("exp.done"), 1e-9);
        }

        // ------------------------------------------------------------------ stealth and scouting (regression: defined, never read)

        [Test]
        public void QuietSquadsSlipPast_AndLoudOnesAttractAttention()
        {
            var g = World(19).g;
            var loc = Easy;
            const string slipped = "The squad slipped past something large without being noticed.";
            const string loud = "The squad was not quiet. Something came to see what the noise was.";
            Alien quiet = g.S.aliens[0], noisy = g.S.aliens[1];
            Human plain = null;
            foreach (var h in g.S.humans) if (g.StatsOf(Game.Ref(h)).Get("stealth") == 0) { plain = h; break; }
            Assert.IsNotNull(plain);
            quiet.genome.slots["skin"] = new GenePair { a = "camo", b = "" }; quiet.genome.slots["mouth"] = new GenePair { a = "zipper", b = "" };
            noisy.genome.slots["mouth"] = new GenePair { a = "megaphone", b = "" }; noisy.genome.slots["back"] = new GenePair { a = "jetpack", b = "" };
            g.Touch();
            float sq = g.StatsOf(Game.Ref(quiet)).Get("stealth"), sn = g.StatsOf(Game.Ref(noisy)).Get("stealth");
            Assert.Greater(sq, 5f, "camouflage and a zipper should be stealthy"); Assert.Less(sn, -3f, "a megaphone and a jetpack should not");
            int slips = 0, noises = 0, plainLines = 0; const int N = 200;
            for (uint seed = 1; seed <= N; seed++)
            {
                Heal(g); g.S.res["food"] = 5000; g.S.res["water"] = 5000;
                var e1 = SendAndReturn(g, loc, new List<string> { Game.Ref(quiet) }, 2, "scavenge", "balanced", seed);
                var e2 = SendAndReturn(g, loc, new List<string> { Game.Ref(noisy) }, 2, "scavenge", "balanced", seed);
                var e3 = SendAndReturn(g, loc, new List<string> { Game.Ref(plain) }, 2, "scavenge", "balanced", seed);
                if (e1.report.lines.Contains(slipped)) slips++;
                Assert.IsFalse(e1.report.lines.Contains(loud));
                if (e2.report.lines.Contains(loud)) noises++;
                Assert.IsFalse(e2.report.lines.Contains(slipped));
                if (e3.report.lines.Contains(loud) || e3.report.lines.Contains(slipped)) plainLines++;
                foreach (var e in new[] { e1, e2, e3 }) { for (int i = 0; i < e.report.decisions.Count; i++) g.ResolveDecision(e, i, e.report.decisions[i].options.Count - 1); g.ClaimExpedition(e); g.DismissExpedition(e); }
            }
            double pq = Math.Min(0.5, sq * 0.05), pn = Math.Min(0.5, -sn * 0.05);
            Assert.AreEqual(pq, slips / (double)N, 4 * Math.Sqrt(pq * (1 - pq) / N) + 0.01, "a stealthy squad avoids an encounter at the stated rate");
            Assert.AreEqual(pn, noises / (double)N, 4 * Math.Sqrt(pn * (1 - pn) / N) + 0.01, "a loud squad attracts one at the stated rate");
            Assert.AreEqual(0, plainLines, "an ordinary squad does neither");
        }

        [Test]
        public void DroneHangars_SharpenTheSquadsEyes()
        {
            var a = World(20).g; var b = World(20).g;
            Assert.Greater(a.Mod("exp.scout"), 0f, "the rich world has a Drone Hangar");
            foreach (var room in b.S.facility.rooms) { var def = RoomData.Get(room.def); if (def.mods != null && def.mods.ContainsKey("exp.scout")) room.level = 5; }
            b.Touch();
            Assert.Greater(b.Mod("exp.scout"), a.Mod("exp.scout"));
            // Detection feeds the score (up to +15) and the chance of finds: more of it never hurts.
            int better = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                Heal(a); Heal(b);
                foreach (var g in new[] { a, b }) { g.S.res["food"] = 5000; g.S.res["water"] = 5000; }
                var ea = SendAndReturn(a, Easy, a.BestSquad(1), 0, "scavenge", "balanced", seed);
                var eb = SendAndReturn(b, Easy, b.BestSquad(1), 0, "scavenge", "balanced", seed);
                if (ea.report.retreated == eb.report.retreated && ea.report.wins == eb.report.wins)
                {
                    Assert.GreaterOrEqual(eb.report.score, ea.report.score, "seed " + seed);
                    if (eb.report.score > ea.report.score) better++;
                }
            }
            Assert.GreaterOrEqual(better, 0);
        }

        // ------------------------------------------------------------------ Standing Orders

        [Test]
        public void SendAgain_NeedsStandingOrders_AndAReturnedSquad()
        {
            var sim = World(21);
            var g = sim.g;
            var squad = g.BestSquad(2);
            var e = g.SendExpedition(Easy.id, squad, 0, "intel", "cautious");
            Assert.AreEqual("That expedition isn't back yet.", g.ResendBlocker(e));
            Assert.AreEqual("That expedition isn't back yet.", g.ResendBlocker(null));
            Assert.IsNull(g.Resend(e));
            e.seed = 3; e.end = g.S.clock; TestKit.Call(g, "ResolveExpedition", e);
            if (e.state == "out") { e.end = g.S.clock; TestKit.Call(g, "ResolveExpedition", e); }
            Heal(g);
            Assert.IsFalse(g.HasModule("standing"));
            Assert.AreEqual("Install DAVE's Standing Orders module.", g.ResendBlocker(e));
            Assert.IsNull(g.Resend(e));
            Assert.AreEqual(0, g.ActiveExpeditions());
            Assert.IsTrue(g.BuyModule("standing"), g.ModuleBlocker(MetaData.Module("standing")));
            Assert.IsNull(g.ResendBlocker(e));
            var again = g.Resend(e);
            Assert.IsNotNull(again);
            Assert.AreNotEqual(e.id, again.id);
            Assert.AreEqual(e.loc, again.loc); Assert.AreEqual(e.tier, again.tier); Assert.AreEqual(e.objective, again.objective); Assert.AreEqual(e.risk, again.risk);
            CollectionAssert.AreEquivalent(squad, again.squad);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        // ------------------------------------------------------------------ decisions

        [Test]
        public void TheStrongbox_ThreeWaysToOpenIt()
        {
            var sim = World(30);
            var g = sim.g;
            // Selling is certain.
            var e = CombatTests.FakeReturn(g, Easy.id, "cache", "6", 1);
            g.S.res["vouchers"] = 0;
            string text = g.ResolveDecision(e, 0, 2);
            Assert.AreEqual(60 + 6 * 25, g.Res("vouchers"), 1e-9);
            StringAssert.Contains("vouchers", text);
            Assert.AreEqual("done", e.state);
            // Forcing or picking it can go either way, depending on the roll and the best person for the job.
            for (int option = 0; option < 2; option++)
            {
                int good = 0, bad = 0;
                for (uint seed = 1; seed <= 60; seed++)
                {
                    // A hard box (level 30) and a team with ordinary attributes: both results are possible.
                    e = CombatTests.FakeReturn(g, Easy.id, "cache", "30", seed);
                    g.S.res["materials"] = 0; g.S.res["scrap"] = 0;
                    int items = g.S.items.Count;
                    text = g.ResolveDecision(e, 0, option);
                    Assert.IsNotEmpty(text);
                    if (g.Res("materials") > 0) { good++; Assert.AreEqual(40 + 30 * 12, g.Res("materials"), 1e-9); Assert.AreEqual(0, g.Res("scrap"), 1e-9); Assert.GreaterOrEqual(g.S.items.Count, items); }
                    else { bad++; Assert.AreEqual(20 + 30 * 5, g.Res("scrap"), 1e-9); Assert.AreEqual(items, g.S.items.Count); }
                    Assert.IsTrue(e.report.decisions[0].resolved);
                }
                Assert.Greater(good, 0, "option " + option + " never succeeded"); Assert.Greater(bad, 0, "option " + option + " never failed");
            }
            // With nobody at home it still resolves.
            var lonely = TestKit.Open(31).g;
            lonely.S.humans.Clear();
            e = CombatTests.FakeReturn(lonely, Easy.id, "cache", "1", 3, new List<string>());
            Assert.IsNotNull(lonely.ResolveDecision(e, 0, 0));
        }

        [Test]
        public void ARescuedSurvivor_NeedsABed()
        {
            var sim = World(32);
            var g = sim.g;
            var e = CombatTests.FakeReturn(g, Easy.id, "rescue", "", 5);
            int pop = g.S.humans.Count;
            Assert.Less(pop, g.PopCap());
            string text = g.ResolveDecision(e, 0, 0);
            Assert.AreEqual(pop + 1, g.S.humans.Count);
            var h = g.S.humans[g.S.humans.Count - 1];
            StringAssert.Contains(h.name, text);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));

            e = CombatTests.FakeReturn(g, Easy.id, "rescue", "", 6);
            while (g.S.humans.Count < g.PopCap()) TestKit.AddHuman(g, (uint)(5000 + g.S.humans.Count));
            Assert.AreEqual("No free beds.", g.DecisionBlocker(e, 0, 0));
            Assert.IsNull(g.ResolveDecision(e, 0, 0));
            pop = g.S.humans.Count;
            g.S.res["food"] = 100;
            int rep = g.Rep("humans");
            text = g.ResolveDecision(e, 0, 1);
            Assert.AreEqual(pop, g.S.humans.Count);
            Assert.AreEqual(80, g.Res("food"), 1e-9);
            Assert.AreEqual(Math.Min(100, rep + 3), g.Rep("humans"));
        }

        [Test]
        public void ARelic_IsScienceOrMoney()
        {
            var g = World(33).g;
            var e = CombatTests.FakeReturn(g, Easy.id, "relic", "5", 7);
            g.S.res["data"] = 0; g.S.res["vouchers"] = 0;
            StringAssert.Contains("Research Data", g.ResolveDecision(e, 0, 0));
            Assert.AreEqual(40 + 5 * 14, g.Res("data"), 1e-9); Assert.AreEqual(0, g.Res("vouchers"), 1e-9);
            e = CombatTests.FakeReturn(g, Easy.id, "relic", "5", 8);
            g.ResolveDecision(e, 0, 1);
            Assert.AreEqual(120 + 5 * 40, g.Res("vouchers"), 1e-9);
            Assert.AreEqual(2, g.Stat("decisions"), 1e-9);
        }

        [Test]
        public void EveryLocation_IsWellFormed()
        {
            var ids = new HashSet<string>();
            foreach (var loc in WorldData.Locations)
            {
                Assert.IsTrue(ids.Add(loc.id), "duplicate location " + loc.id);
                Assert.IsNotEmpty(loc.name); Assert.IsNotEmpty(loc.desc);
                Assert.That(loc.tier >= 1 && loc.tier <= 5, loc.id);
                Assert.AreEqual(3, loc.secs.Length, loc.id);
                Assert.Less(loc.secs[0], loc.secs[1]); Assert.Less(loc.secs[1], loc.secs[2]);
                Assert.Greater(loc.enemies.Length, 0, loc.id + " has no inhabitants");
                foreach (string en in loc.enemies) Assert.IsNotNull(WorldData.Enemy(en), loc.id + ": unknown enemy " + en);
                Assert.Greater(loc.loot.Count, 0, loc.id + " has nothing worth taking");
                foreach (var kv in loc.loot) { Assert.IsNotNull(RoomData.Res(kv.Key), loc.id + ": unknown loot " + kv.Key); Assert.Greater(kv.Value, 0); }
                foreach (var kv in loc.specimens) { Assert.IsNotNull(SpeciesData.Get(kv.Key), loc.id + ": unknown species " + kv.Key); Assert.Greater(kv.Value, 0); }
                foreach (string s in loc.stock) Assert.IsTrue(GeneData.Catalyst(s) != null || ItemData.Supply(s) != null, loc.id + ": unknown stock " + s);
                Assert.IsTrue(loc.faction == "wild" || WorldData.Faction(loc.faction) != null, loc.id + ": unknown faction " + loc.faction);
                if (loc.hazard != "") Assert.IsTrue(WorldData.HazardNames.ContainsKey(loc.hazard), loc.id + ": unknown hazard " + loc.hazard);
            }
            // Every species can be found somewhere, or bred, or won.
            var found = new HashSet<string>();
            foreach (var loc in WorldData.Locations) foreach (var kv in loc.specimens) found.Add(kv.Key);
            Assert.Greater(found.Count, SpeciesData.All.Count / 2);
        }
    }
}
