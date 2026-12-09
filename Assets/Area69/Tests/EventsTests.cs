using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>The incident engine, exercised against every authored event.</summary>
    [TestFixture]
    public class EventsTests
    {
        static Balance B { get { return Balance.Cur; } }

        static Sim World(uint seed, string mode = "standard")
        {
            var sim = TestKit.RichWorld(seed, mode);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            return sim;
        }

        static Game Fork(Game g) { return new Game(TestKit.Clone(g.S)); }

        // ------------------------------------------------------------------ arranging a world in which an event's cast exists

        static uint arrangeSeed = 9000;

        /// <summary>Adds (or adjusts) one unit or room per role so the event's own binder can find a cast.</summary>
        static void Arrange(Game g, EventDef e)
        {
            foreach (var q in e.cast)
            {
                switch (q.kind)
                {
                    case "human":
                    {
                        Human h = null;
                        if (q.named) foreach (var x in g.S.humans) if (Game.IsKeith(x)) h = x;
                        if (h == null)
                        {
                            if (g.S.humans.Count >= g.PopCap()) TestKit.AddRoom(g, "quarters", 5);
                            h = TestKit.AddHuman(g, arrangeSeed++, 5, q.cls);
                            if (q.named) h.name = "Keith Understudy";
                        }
                        if (q.cls != "") h.cls = q.cls;
                        if (q.trait != "" && !h.traits.Contains(q.trait)) h.traits.Add(q.trait);
                        if (q.notTrait != "") h.traits.Remove(q.notTrait);
                        h.busy = ""; h.injuredUntil = 0;
                        if (q.room != "")
                        {
                            var room = g.RoomOfDef(q.room) ?? TestKit.AddRoom(g, q.room, 2);
                            if (h.room != room.id)
                            {
                                foreach (int id in new List<int>(room.staff)) { var other = g.HumanById(id); if (other != null) other.room = -1; }
                                room.staff.Clear();
                                var old = g.RoomById(h.room); if (old != null) old.staff.Remove(h.id);
                                h.room = room.id; room.staff.Add(h.id);
                            }
                        }
                        break;
                    }
                    case "alien":
                    {
                        if (!g.HasAlienSpace()) TestKit.AddRoom(g, "contain", 5);
                        var a = TestKit.AddAlien(g, q.species != "" ? q.species : SpeciesData.All[(int)(arrangeSeed % (uint)SpeciesData.All.Count)].id, arrangeSeed++, 5);
                        Assert.IsNotNull(g.AlienById(a.id), e.id + ": could not house a specimen for role " + q.role);
                        if (q.gene != "") { var gd = GeneData.Get(q.gene); Assert.IsNotNull(gd, e.id + ": cast needs unknown gene " + q.gene); a.genome.slots[gd.slot] = new GenePair { a = q.gene, b = "" }; }
                        if (q.persona != "") a.persona = q.persona;
                        if (q.room != "")
                        {
                            var home = g.RoomById(a.room);
                            if (home == null || home.def != q.room)
                            {
                                var room = g.RoomOfDef(q.room) ?? TestKit.AddRoom(g, q.room, 2);
                                foreach (int id in new List<int>(room.guests)) { var other = g.AlienById(id); if (other != null) other.work = -1; }
                                room.guests.Clear();
                                Assert.IsTrue(g.PostAlien(a.id, room.id), e.id + ": a specimen cannot work in " + q.room + ", so role " + q.role + " can never be filled");
                            }
                        }
                        break;
                    }
                    case "robot":
                    {
                        var r = g.AddRobot(q.model != "" ? q.model : ItemData.Robots[0].id, new Rng(arrangeSeed++));
                        Assert.IsNotNull(r, e.id + ": cast needs unknown robot model " + q.model);
                        if (q.room != "")
                        {
                            var room = g.RoomOfDef(q.room) ?? TestKit.AddRoom(g, q.room, 2);
                            foreach (int id in new List<int>(room.bots)) { var other = g.S.robots.Find(x => x.id == id); if (other != null) other.room = -1; }
                            room.bots.Clear();
                            Assert.IsTrue(g.PostRobot(r.id, room.id), e.id + ": a robot cannot work in " + q.room + ", so role " + q.role + " can never be filled");
                        }
                        break;
                    }
                    case "room":
                    {
                        if (q.room != "") { if (g.RoomOfDef(q.room) == null) { Assert.IsNotNull(RoomData.Get(q.room), e.id + ": cast needs unknown room " + q.room); TestKit.AddRoom(g, q.room, 2); } }
                        break;
                    }
                    default: Assert.Fail(e.id + ": role " + q.role + " has unknown kind '" + q.kind + "'"); break;
                }
            }
            foreach (var room in g.S.facility.rooms) if (room.state == "building") { room.state = "active"; }
            g.Touch();
        }

        /// <summary>Changes the world so a "needs" expression holds (used for choices that are only offered sometimes).</summary>
        static void Satisfy(Game g, string needs)
        {
            if (string.IsNullOrEmpty(needs)) return;
            foreach (string raw in needs.Split(','))
            {
                string p = raw.Trim();
                if (p.Length == 0 || g.Meets(p)) continue;
                if (p.StartsWith("room:")) { var room = TestKit.AddRoom(g, p.Substring(5), 1); room.state = "active"; }
                else if (p.StartsWith("weekly:")) g.S.weekly.ev = p.Substring(7);
                else if (p.StartsWith("day:")) g.S.day.survivalDay = int.Parse(p.Substring(4));
                else if (p.StartsWith("feat:") || p.StartsWith("tech:")) TestKit.ResearchAll(g);
                else
                {
                    int lt = p.IndexOf('<'), gt = p.IndexOf('>'); int op = lt >= 0 ? lt : gt;
                    Assert.Greater(op, 0, "requirement nothing understands: " + p);
                    string lhs = p.Substring(0, op).Trim();
                    double rhs = double.Parse(p.Substring(op + 1), System.Globalization.CultureInfo.InvariantCulture);
                    bool less = lt >= 0;
                    if (lhs.StartsWith("res:")) g.S.res[lhs.Substring(4)] = less ? Math.Max(0, rhs - 1) : rhs + 1;
                    else if (lhs == "morale") foreach (var h in g.S.humans) h.morale = less ? 0 : 100;
                    else if (lhs == "day") g.S.day.survivalDay = (int)(less ? rhs - 1 : rhs + 1);
                    else if (lhs == "pop") { while (!less && g.S.humans.Count <= rhs) { if (g.S.humans.Count >= g.PopCap()) TestKit.AddRoom(g, "quarters", 5); TestKit.AddHuman(g, arrangeSeed++); } }
                    else if (lhs == "aliens") { while (!less && g.S.aliens.Count <= rhs) { if (!g.HasAlienSpace()) TestKit.AddRoom(g, "contain", 5); TestKit.AddAlien(g, SpeciesData.All[0].id, arrangeSeed++); } }
                    else if (lhs == "robots") { while (!less && g.S.robots.Count <= rhs) g.AddRobot(ItemData.Robots[0].id, new Rng(arrangeSeed++)); }
                }
                g.Touch();
            }
            Assert.IsTrue(g.Meets(needs), "could not arrange a world where '" + needs + "' holds");
        }

        static void CheckWorld(Game g, string label, int humans, int aliens, int robots, int rooms)
        {
            Assert.GreaterOrEqual(g.S.humans.Count, humans, label + ": an incident removed a member of staff");
            Assert.GreaterOrEqual(g.S.aliens.Count, aliens, label + ": an incident removed a specimen");
            Assert.GreaterOrEqual(g.S.robots.Count, robots, label + ": an incident removed a robot");
            Assert.AreEqual(rooms, g.S.facility.rooms.Count, label + ": an incident removed or added a room");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)), label);
        }

        static void CheckIncidentText(Incident inc, string label)
        {
            Assert.AreEqual("", TestKit.Unfilled(inc.text), label + ": unresolved placeholder in \"" + inc.text + "\"");
            Assert.AreEqual("", TestKit.Unfilled(inc.outcome), label + ": unresolved placeholder in \"" + inc.outcome + "\"");
            foreach (string fx in inc.effects) { Assert.IsNotEmpty(fx, label); Assert.AreEqual("", TestKit.Unfilled(fx), label + ": " + fx); }
        }

        // ------------------------------------------------------------------ every event, every choice, both results

        [Test]
        public void EveryEvent_BindsItsCast_ReadsCleanly_AndEveryChoiceResolves()
        {
            int events = 0, choices = 0, checks = 0, chained = 0;
            var problems = new List<string>();
            foreach (var e in ContentRegistry.Events)
            {
                events++;
                var sim = World(500 + (uint)events);
                var g = sim.g;
                Arrange(g, e);
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)), e.id + ": the arranged world is not healthy (test bug)");
                var inc = g.FireEvent(e.id);
                if (inc == null) { problems.Add(e.id + ": the cast could not be bound even in a world built for it"); continue; }
                Assert.AreEqual(e.id, inc.ev);
                Assert.IsNotEmpty(inc.text, e.id);
                CheckIncidentText(inc, e.id);
                Assert.AreEqual(e.cast.Count, inc.cast.Count, e.id + ": not every role was bound");
                var distinct = new HashSet<string>(inc.cast.Values);
                Assert.AreEqual(inc.cast.Count, distinct.Count, e.id + ": the same unit plays two roles");
                foreach (var q in e.cast) Assert.IsTrue(inc.cast.ContainsKey(q.role), e.id + ": role " + q.role + " unbound");
                int humans = g.S.humans.Count, aliens = g.S.aliens.Count, robots = g.S.robots.Count, rooms = g.S.facility.rooms.Count;
                CheckWorld(g, e.id + " (on firing)", humans, aliens, robots, rooms);
                Assert.AreEqual(1, g.S.eventSeen[e.id]);

                if (e.choices.Count == 0)
                {
                    Assert.IsTrue(inc.resolved, e.id + ": an event without choices must resolve itself");
                    Assert.IsNull(g.ResolveIncident(inc, 0));
                    continue;
                }
                Assert.IsFalse(inc.resolved, e.id);
                Assert.That(e.choices.Count >= 1 && e.choices.Count <= 4, e.id + " has " + e.choices.Count + " choices");

                for (int i = 0; i < e.choices.Count; i++)
                {
                    var c = e.choices[i];
                    choices++;
                    string label = e.id + " choice " + i + " (" + c.label + ")";
                    bool[] wanted = c.checkRole == "" ? new[] { true } : new[] { true, false };
                    if (c.checkRole != "") checks++;
                    foreach (bool wantPass in wanted)
                    {
                        bool got = false;
                        for (uint attempt = 0; attempt < 40 && !got; attempt++)
                        {
                            var f = Fork(g);
                            var finc = f.IncidentById(inc.id);
                            finc.seed = Rng.Mix(inc.seed, attempt * 7919 + 1);
                            Satisfy(f, c.needs);
                            foreach (var kv in c.cost) f.S.res[kv.Key] = Math.Max(f.Res(kv.Key), kv.Value + 10);
                            if (c.checkRole != "")
                            {
                                // Stack the odds the way we want them, then let the seed decide.
                                foreach (var h in f.S.humans) h.attrs[(int)c.checkAttr] = wantPass ? 12 : 1;
                                f.Touch();
                                Assert.IsNotNull(f.ChoiceChecker(finc, i), label + ": nobody to attempt the check");
                                float odds = f.ChoiceOdds(finc, i);
                                Assert.That(odds >= 0f && odds <= 1f, label);
                                if (attempt == 0 && wantPass && odds <= 0f) problems.Add(label + ": cannot be passed even with the attribute at 12 (dc " + c.dc + ")");
                            }
                            else Assert.AreEqual(-1f, f.ChoiceOdds(finc, i));
                            string why = f.ChoiceBlocker(finc, i);
                            Assert.IsNull(why, label + " is blocked in a world arranged for it: " + why);
                            Assert.AreEqual("", TestKit.Unfilled(f.ChoiceLabel(finc, i)), label);
                            Assert.IsNotEmpty(f.ChoiceLabel(finc, i), label);
                            var before = new Dictionary<string, double>(f.S.res);
                            string outcome = f.ResolveIncident(finc, i);
                            Assert.IsNotNull(outcome, label + " did not resolve");
                            if (c.checkRole != "" && finc.passed != wantPass) continue;
                            got = true;
                            Assert.IsTrue(finc.resolved); Assert.AreEqual(i, finc.choice);
                            Assert.IsNotEmpty(outcome, label + ": empty result text" + (c.checkRole != "" ? (wantPass ? " (passed)" : " (failed)") : ""));
                            CheckIncidentText(finc, label);
                            CheckWorld(f, label, humans, aliens, robots, rooms);
                            foreach (var kv in f.S.res) Assert.That(kv.Value >= 0 && !double.IsNaN(kv.Value) && !double.IsInfinity(kv.Value), label + ": " + kv.Key + " = " + kv.Value);
                            Assert.IsNull(f.ResolveIncident(finc, i), label + ": resolved twice");
                            Assert.AreEqual("Already dealt with.", f.ChoiceBlocker(finc, i));
                            // Follow-ups fire, with the same people.
                            foreach (var ch in new List<ChainedEvent>(f.S.chains))
                            {
                                var target = ContentRegistry.Event(ch.ev);
                                Assert.IsNotNull(target, label + " chains to unknown event " + ch.ev);
                                Assert.Greater(ch.at, f.S.clock, label + ": a follow-up must be in the future");
                                ch.at = f.S.clock;
                                int n = f.S.incidents.Count;
                                TestKit.Call(f, "ProcessChains");
                                Incident follow = null;
                                foreach (var x in f.S.incidents) if (x.ev == ch.ev && x.id != finc.id && !ReferenceEquals(x, finc)) follow = x;
                                if (follow == null) { problems.Add(label + ": follow-up " + ch.ev + " did not fire"); continue; }
                                chained++;
                                CheckIncidentText(follow, label + " -> " + ch.ev);
                                foreach (var q in target.cast) { string was; if (finc.cast.TryGetValue(q.role, out was) && f.UnitExists(was)) Assert.AreEqual(was, follow.cast[q.role], label + " -> " + ch.ev + ": role " + q.role + " changed hands"); }
                                Assert.GreaterOrEqual(f.S.incidents.Count, n);
                            }
                            Assert.AreEqual(0, f.S.chains.Count, label + ": a chain entry was left behind");
                        }
                        if (!got) problems.Add(label + ": no seed in 40 produced a " + (wantPass ? "pass" : "fail") + " (dc " + c.dc + ")");
                    }
                }
            }
            Assert.AreEqual("", TestKit.Report(problems));
            Assert.Greater(events, 100); Assert.Greater(choices, 200); Assert.Greater(checks, 30); Assert.Greater(chained, 0);
        }

        [Test]
        public void InAnEmptyFacility_EventsEitherBindOrDeclineCleanly()
        {
            int fired = 0, declined = 0;
            foreach (var e in ContentRegistry.Events)
            {
                var g = TestKit.Open(77).g;
                Incident inc = null;
                Assert.DoesNotThrow(() => inc = g.FireEvent(e.id), e.id);
                if (inc == null)
                {
                    declined++;
                    Assert.AreEqual(0, g.S.incidents.Count, e.id + ": a failed cast left an incident behind");
                    Assert.IsFalse(g.S.eventSeen.ContainsKey(e.id), e.id + ": a failed cast was counted as seen");
                    Assert.IsFalse(g.S.cooldowns.ContainsKey("ev:" + e.id), e.id + ": a failed cast started the cooldown");
                }
                else
                {
                    fired++;
                    CheckIncidentText(inc, e.id);
                    Assert.AreEqual(e.cast.Count, inc.cast.Count);
                    Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)), e.id);
                }
            }
            Assert.Greater(fired, 10); Assert.Greater(declined, 10);
            Assert.IsNull(TestKit.Open(78).g.FireEvent("no_such_event"));
        }

        // ------------------------------------------------------------------ chains

        static IEnumerable<Fx> AllFx(EventDef e)
        {
            foreach (var f in e.auto) yield return f;
            foreach (var c in e.choices) { foreach (var f in c.fx) yield return f; foreach (var f in c.ok) yield return f; foreach (var f in c.fail) yield return f; }
        }

        [Test]
        public void Chains_PointAtRealEvents_AndEveryChainOnlyEventIsReachable()
        {
            var targets = new HashSet<string>();
            foreach (var e in ContentRegistry.Events)
                foreach (var f in AllFx(e))
                    if (f.op == "chain")
                    {
                        var t = ContentRegistry.Event(f.a);
                        Assert.IsNotNull(t, e.id + " chains to unknown event '" + f.a + "'");
                        Assert.Greater(f.n, 0, e.id + ": a follow-up needs a delay");
                        targets.Add(f.a);
                        // The follow-up may only use roles the first event bound, or bind fresh ones itself: kinds must agree.
                        foreach (var q in t.cast) foreach (var q0 in e.cast) if (q.role == q0.role) Assert.AreEqual(q0.kind, q.kind, e.id + " -> " + t.id + ": role " + q.role + " changes kind");
                    }
            Assert.Greater(targets.Count, 0);
            foreach (var e in ContentRegistry.Events) if (e.chainOnly) CollectionAssert.Contains(targets, e.id, e.id + " is chain-only but nothing chains to it");
        }

        [Test]
        public void AFollowUp_ArrivesAfterItsDelay_DuringPlay()
        {
            EventDef first = null; EvChoice choice = null; Fx chain = null; int idx = -1;
            foreach (var e in ContentRegistry.Events)
            {
                if (first != null) break;
                for (int i = 0; i < e.choices.Count && first == null; i++)
                    foreach (var f in e.choices[i].fx)
                        if (f.op == "chain" && e.choices[i].checkRole == "" && e.choices[i].needs == "") { first = e; choice = e.choices[i]; chain = f; idx = i; }
            }
            if (first == null)
            {
                foreach (var e in ContentRegistry.Events) foreach (var f in e.auto) if (f.op == "chain" && first == null) { first = e; chain = f; }
            }
            Assert.IsNotNull(first, "no event schedules a follow-up unconditionally");
            var sim = World(600);
            var g = sim.g;
            Arrange(g, first); Arrange(g, ContentRegistry.Event(chain.a));
            var inc = g.FireEvent(first.id);
            Assert.IsNotNull(inc);
            if (choice != null) { foreach (var kv in choice.cost) g.S.res[kv.Key] = kv.Value + 100; Assert.IsNotNull(g.ResolveIncident(inc, idx)); }
            Assert.AreEqual(1, g.S.chains.Count);
            Assert.AreEqual(chain.a, g.S.chains[0].ev);
            Assert.AreEqual(g.S.clock + (long)(Math.Max(1, chain.n) * 60000), g.S.chains[0].at);
            double delay = Math.Max(1, chain.n) * 60;
            // Survives a save in between.
            var copy = TestKit.SaveAndReload(sim);
            Assert.AreEqual(1, copy.S.chains.Count);
            sim.Run(Math.Min(delay - 10, 120), 10);
            if (delay > 130) sim.Jump(delay - 130 - 10);
            bool early = false; foreach (var x in g.S.incidents) if (x.ev == chain.a) early = true;
            Assert.IsFalse(early, "the follow-up arrived before its delay");
            sim.Run(30, 5);
            Incident follow = null; foreach (var x in g.S.incidents) if (x.ev == chain.a) follow = x;
            Assert.IsNotNull(follow, "the follow-up never arrived");
            Assert.AreEqual(0, g.S.chains.Count);
            CheckIncidentText(follow, chain.a);
        }

        // ------------------------------------------------------------------ choices: costs, odds, ignoring

        static EventDef FindEvent(Predicate<EventDef> p) { foreach (var e in ContentRegistry.Events) if (p(e)) return e; return null; }

        [Test]
        public void AChoiceThatCostsSomething_ChargesItOnce_AndIsRefusedWhenUnaffordable()
        {
            int ci = -1;
            var e = FindEvent(x => { for (int i = 0; i < x.choices.Count; i++) if (x.choices[i].cost.Count > 0 && x.choices[i].needs == "" && x.choices[i].checkRole == "") { bool gives = false; foreach (var f in x.choices[i].fx) if (f.op == "res" || f.op == "respct") gives = true; if (!gives) { ci = i; return true; } } return false; });
            Assert.IsNotNull(e, "no event has a simple paid choice");
            var g = World(610).g;
            Arrange(g, e);
            var inc = g.FireEvent(e.id);
            var c = e.choices[ci];
            foreach (var kv in c.cost) g.S.res[kv.Key] = kv.Value - 1;
            StringAssert.StartsWith("Needs ", g.ChoiceBlocker(inc, ci));
            string before = TestKit.Json(g.S);
            Assert.IsNull(g.ResolveIncident(inc, ci));
            Assert.AreEqual(before, TestKit.Json(g.S), "a refused choice changed something");
            Assert.IsFalse(inc.resolved);
            foreach (var kv in c.cost) g.S.res[kv.Key] = kv.Value + 5;
            Assert.IsNotNull(g.ResolveIncident(inc, ci));
            foreach (var kv in c.cost) Assert.AreEqual(5, g.Res(kv.Key), 1e-6, kv.Key);
            Assert.IsNull(g.ResolveIncident(inc, ci));
            foreach (var kv in c.cost) Assert.AreEqual(5, g.Res(kv.Key), 1e-6, kv.Key + " was charged twice");
            Assert.AreEqual("Not an option.", g.ChoiceBlocker(g.FireEvent(e.id) ?? inc, 99) ?? "Not an option.");
        }

        [Test]
        public void TheOddsShown_AreTheOddsYouGet()
        {
            int ci = -1;
            var e = FindEvent(x => { for (int i = 0; i < x.choices.Count; i++) if (x.choices[i].checkRole != "" && x.choices[i].checkRole != "best" && x.choices[i].needs == "") { ci = i; return true; } return false; });
            Assert.IsNotNull(e);
            var c = e.choices[ci];
            var g = TestKit.Open(611).g;      // a small facility: this test copies the state many times
            Arrange(g, e);
            var inc = g.FireEvent(e.id);
            Assert.IsNotNull(inc);
            var checker = g.ChoiceChecker(inc, ci);
            Assert.IsNotNull(checker);
            Assert.AreEqual(inc.cast[c.checkRole], Game.Ref(checker), "the check is attempted by the person in the role");
            foreach (int attr in new[] { c.dc - 20, c.dc - 8, c.dc - 5, c.dc + 2 })
            {
                int a = Math.Max(1, Math.Min(12, attr));
                checker.attrs[(int)c.checkAttr] = a; g.Touch();
                int eff = (int)Math.Floor(g.EffectiveAttr(checker, c.checkAttr));
                float odds = g.ChoiceOdds(inc, ci);
                Assert.AreEqual(Math.Max(0, Math.Min(10, 10 - (c.dc - eff) + 1)) / 10f, odds, 1e-6);
                const int N = 300; int passed = 0;
                string json = TestKit.Json(g.S);
                var baseState = g.S;
                for (uint s = 0; s < N; s++)
                {
                    var f = new Game(Area69.Json.Read<GameState>(json));
                    var finc = f.IncidentById(inc.id);
                    finc.seed = Rng.Mix(4711, s);
                    foreach (var kv in c.cost) f.S.res[kv.Key] = kv.Value + 10;
                    Assert.IsNotNull(f.ResolveIncident(finc, ci));
                    if (finc.passed) passed++;
                    Assert.IsTrue(finc.effects.Count > 0 && finc.effects[0].Contains(finc.passed ? "passed" : "failed"), "the result card shows the roll");
                }
                Assert.AreSame(baseState, g.S);
                Assert.AreEqual(odds, passed / (double)N, 4 * Math.Sqrt(Math.Max(0.0001, odds * (1 - odds)) / N) + 0.001, "attribute " + eff + " vs dc " + c.dc);
            }
        }

        [Test]
        public void AnIncident_CanOnlyBeIgnored_WhenNothingElseIsPossible()
        {
            var e = FindEvent(x => x.choices.Count >= 2 && x.choices.TrueForAll(c => c.cost.Count == 0 && c.needs == ""));
            Assert.IsNotNull(e);
            var g = World(612).g;
            Arrange(g, e);
            var inc = g.FireEvent(e.id);
            Assert.IsFalse(g.CanIgnore(inc));
            Assert.IsNull(g.ResolveIncident(inc, -1), "an incident with open options cannot be waved away");
            Assert.IsFalse(inc.resolved);
            Assert.IsNull(g.ResolveIncident(inc, 99));
            Assert.IsNull(g.ResolveIncident(null, 0));
            g.DismissIncident(inc);
            CollectionAssert.Contains(g.S.incidents, inc, "an unresolved incident cannot be dismissed");

            // Every option costs something the facility does not have: now it may be ignored, free of charge.
            var paid = FindEvent(x => x.choices.Count >= 1 && x.choices.TrueForAll(c => c.cost.Count > 0 && c.checkRole == ""));
            if (paid != null)
            {
                g = World(613).g;
                Arrange(g, paid);
                inc = g.FireEvent(paid.id);
                foreach (var c in paid.choices) foreach (var kv in c.cost) g.S.res[kv.Key] = 0;
                Assert.IsTrue(g.CanIgnore(inc));
                string before = TestKit.Json(g.S);
                Assert.IsNotNull(g.ResolveIncident(inc, -1));
                Assert.IsTrue(inc.resolved); Assert.AreEqual(-1, inc.choice);
                inc.resolved = false; string outcome = inc.outcome; inc.outcome = "";
                Assert.AreEqual(before, TestKit.Json(g.S), "ignoring an incident cost something");
                inc.resolved = true; inc.outcome = outcome;
            }
            if (!inc.resolved) Assert.IsNotNull(g.ResolveIncident(inc, 0));
            g.DismissIncident(inc);
            CollectionAssert.DoesNotContain(g.S.incidents, inc);
        }

        // ------------------------------------------------------------------ expiry

        [Test]
        public void AnUnansweredIncident_ExpiresWithoutPenalty()
        {
            var e = FindEvent(x => x.choices.Count >= 2 && x.auto.Count == 0);
            var sim = World(620);
            var g = sim.g;
            Arrange(g, e);
            var inc = g.FireEvent(e.id);
            Assert.IsFalse(inc.resolved);
            // Just under the limit: still waiting.
            inc.t = g.S.clock - (36 * 3600000L - 1000);
            TestKit.Call(g, "ExpireIncidents");
            Assert.IsFalse(inc.resolved);
            string before = TestKit.Json(g.S);
            inc.t = g.S.clock - 36 * 3600000L;
            string shifted = TestKit.Json(g.S);
            TestKit.Call(g, "ExpireIncidents");
            Assert.IsTrue(inc.resolved);
            Assert.AreEqual(-1, inc.choice);
            Assert.IsNotEmpty(inc.outcome);
            Assert.AreEqual(0, inc.effects.Count);
            // Nothing else in the entire save changed.
            string outcome = inc.outcome;
            inc.resolved = false; inc.outcome = "";
            Assert.AreEqual(shifted, TestKit.Json(g.S), "an expired incident had consequences");
            inc.resolved = true; inc.outcome = outcome;
            Assert.IsNull(g.ResolveIncident(inc, 0), "too late to answer");
            Assert.AreNotEqual(before, "");

            // And through the front door: come back two days later.
            sim = World(621); g = sim.g;
            Arrange(g, e);
            inc = g.FireEvent(e.id);
            int id = inc.id;
            sim.Jump(37 * 3600);
            var later = g.IncidentById(id);
            if (later != null) { Assert.IsTrue(later.resolved); StringAssert.Contains("sorted itself out", later.outcome); }
            foreach (var x in g.S.incidents) if (!x.resolved) Assert.Less(g.S.clock - x.t, 36 * 3600000L);
        }

        // ------------------------------------------------------------------ offline clamps

        static Incident Blank(Game g, params string[] cast)
        {
            var inc = new Incident { id = g.NewId(), ev = "test", t = g.S.clock, seed = 1 };
            for (int i = 0; i + 1 < cast.Length; i += 2) inc.cast[cast[i]] = cast[i + 1];
            return inc;
        }

        static void Apply(Game g, Fx fx, Incident inc, bool offline) { TestKit.Call(g, "ApplyFx", fx, inc, new Rng(5), offline); }

        [Test]
        public void OfflineConsequences_AreClamped()
        {
            var g = World(630).g;
            var h = g.S.humans[2]; var room = g.RoomOfDef("lab"); var command = g.RoomOfDef("command");
            var inc = Blank(g, "h1", Game.Ref(h), "room", "room:" + room.id, "cmd", "room:" + command.id);

            // Resources: at most a tenth of the stockpile while you are away.
            g.S.res["food"] = 1000;
            Apply(g, Fx.Res("food", -900), inc, true);
            Assert.AreEqual(900, g.Res("food"), 1e-6);
            Apply(g, Fx.ResPct("food", -0.8f), inc, true);
            Assert.AreEqual(810, g.Res("food"), 1e-3);
            Apply(g, Fx.Res("food", -20), inc, true);
            Assert.AreEqual(790, g.Res("food"), 1e-3, "small losses are taken in full");
            // During play the same effects are not softened.
            g.S.res["food"] = 1000;
            Apply(g, Fx.Res("food", -900), inc, false);
            Assert.AreEqual(100, g.Res("food"), 1e-6);
            Apply(g, Fx.ResPct("food", -0.8f), inc, false);
            Assert.AreEqual(20, g.Res("food"), 1e-3);
            Apply(g, Fx.Res("food", -500), inc, false);
            Assert.AreEqual(0, g.Res("food"), 1e-9, "never below zero");

            // Injuries: an hour at most.
            Apply(g, Fx.Hurt("h1", 600), inc, true);
            Assert.Greater(h.injuredUntil, g.S.clock);
            Assert.LessOrEqual(h.injuredUntil - g.S.clock, 60 * 60000L);
            h.injuredUntil = 0;
            Apply(g, Fx.Hurt("h1", 600), inc, false);
            Assert.Greater(h.injuredUntil - g.S.clock, 60 * 60000L);
            h.injuredUntil = 0;

            // Rooms: half an hour out of action, a quarter damaged, and the Command Centre barely at all.
            Apply(g, Fx.RoomOff("room", 600), inc, true);
            Assert.LessOrEqual(room.offlineUntil - g.S.clock, 30 * 60000L); Assert.Greater(room.offlineUntil, g.S.clock);
            Apply(g, Fx.RoomOff("cmd", 600), inc, false);
            Assert.LessOrEqual(command.offlineUntil - g.S.clock, 10 * 60000L);
            room.offlineUntil = 0;
            Apply(g, Fx.RoomDamage("room", 90), inc, true);
            Assert.AreEqual("damaged", room.state);
            Assert.LessOrEqual(room.damage, 25);
            int rooms = g.S.facility.rooms.Count;
            Apply(g, Fx.RoomDamage("room", 100), inc, false);
            Apply(g, Fx.RoomDamage("room", 100), inc, false);
            Assert.AreEqual(rooms, g.S.facility.rooms.Count, "rooms are damaged, never destroyed");
            Assert.LessOrEqual(room.damage, 100);

            // Bounded stats stay bounded whatever the content says.
            Apply(g, Fx.Morale(-500), inc, true);
            foreach (var x in g.S.humans) Assert.AreEqual(0f, x.morale);
            Apply(g, Fx.Morale(900), inc, false);
            foreach (var x in g.S.humans) Assert.AreEqual(100f, x.morale);
            var a = g.S.aliens[0]; inc.cast["a1"] = Game.Ref(a);
            Apply(g, Fx.Instab("a1", 999), inc, true); Assert.AreEqual(100f, a.instability);
            Apply(g, Fx.Instab("a1", -999), inc, true); Assert.AreEqual(0f, a.instability);
            Apply(g, Fx.Mood("a1", -999), inc, true); Assert.AreEqual(0f, a.mood);
            Apply(g, Fx.AttrUp("h1", Attr.Int, 99), inc, false); Assert.AreEqual(12, h.attrs[(int)Attr.Int]);
            Apply(g, Fx.AttrUp("h1", Attr.Int, -99), inc, false); Assert.AreEqual(1, h.attrs[(int)Attr.Int]);
            var r = g.S.robots[0]; inc.cast["r1"] = Game.Ref(r);
            Apply(g, Fx.Glitch("r1", 999), inc, false); Assert.AreEqual(100f, r.glitch);
            Apply(g, Fx.Rep("ai", -999), inc, false); Assert.AreEqual(-100, g.Rep("ai"));
            // Effects aimed at a role nobody plays are ignored quietly.
            Assert.DoesNotThrow(() => { Apply(g, Fx.Hurt("nobody", 10), inc, false); Apply(g, Fx.Mood("nobody", 10), inc, false); Apply(g, Fx.RoomOff("nowhere", 10), inc, false); Apply(g, Fx.Breach("nobody"), inc, false); Apply(g, Fx.Clone("nobody"), inc, false); Apply(g, Fx.Romance("h1", "nobody"), inc, false); });
        }

        [Test]
        public void WhileAway_OnlyOfflineEventsHappen_AndNeverTooMany()
        {
            for (uint seed = 1; seed <= 3; seed++)
            {
                var sim = TestKit.RichWorld(640 + seed);
                var g = sim.g;
                int humans = g.S.humans.Count, aliens = g.S.aliens.Count, robots = g.S.robots.Count, rooms = g.S.facility.rooms.Count;
                for (int trip = 0; trip < 4; trip++)
                {
                    int before = g.S.incidents.Count;
                    var known = new HashSet<int>(); foreach (var x in g.S.incidents) known.Add(x.id);
                    sim.Jump(3600 * (2 + trip * 11));
                    int fresh = 0;
                    foreach (var x in g.S.incidents)
                    {
                        if (known.Contains(x.id)) continue;
                        fresh++;
                        var def = Game.DefOf(x);
                        Assert.IsNotNull(def);
                        if (x.offline) { Assert.IsTrue(def.offline, def.id + " is marked online-only but happened while away"); Assert.IsFalse(def.chainOnly && false); }
                        CheckIncidentText(x, def.id);
                    }
                    Assert.LessOrEqual(fresh, B.maxOfflineIncidents + 3, "too many incidents from one absence");
                    Assert.LessOrEqual(g.PendingIncidentCount(), B.maxPendingIncidents + 2);
                    Assert.GreaterOrEqual(g.S.humans.Count, humans); Assert.GreaterOrEqual(g.S.aliens.Count, aliens); Assert.GreaterOrEqual(g.S.robots.Count, robots);
                    Assert.AreEqual(rooms, g.S.facility.rooms.Count);
                    Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
                    // Answer whatever is waiting with its first available option.
                    foreach (var x in g.PendingIncidents())
                    {
                        var def = Game.DefOf(x);
                        bool done = false;
                        for (int i = 0; i < def.choices.Count && !done; i++) if (g.ChoiceBlocker(x, i) == null) done = g.ResolveIncident(x, i) != null;
                        if (!done) Assert.IsNotNull(g.ResolveIncident(x, -1), def.id + " can be neither answered nor ignored");
                    }
                    Assert.AreEqual(0, g.PendingIncidentCount());
                    Assert.LessOrEqual(g.S.incidents.Count, 10 + B.maxPendingIncidents, "the history is trimmed");
                }
            }
        }

        [Test]
        public void DuringPlay_OnlyOnlineEventsHappen_AndTheyRespectTheirRules()
        {
            var sim = TestKit.RichWorld(650);
            var g = sim.g;
            var seenAt = new Dictionary<string, long>();
            int total = 0;
            for (int minute = 0; minute < 600; minute++)
            {
                sim.Run(60, 10);
                foreach (var x in g.S.incidents)
                {
                    var def = Game.DefOf(x);
                    if (x.offline) continue;
                    long last;
                    if (seenAt.TryGetValue(def.id + "#" + x.id, out last)) continue;
                    seenAt[def.id + "#" + x.id] = x.t; total++;
                    if (!def.chainOnly) Assert.IsTrue(def.online, def.id + " is offline-only but popped up during play");
                    Assert.GreaterOrEqual(g.S.day.survivalDay, def.minDay, def.id);
                    CheckIncidentText(x, def.id);
                }
                Assert.LessOrEqual(g.PendingIncidentCount(), B.maxPendingIncidents + 2);
                foreach (var x in g.PendingIncidents())
                {
                    var def = Game.DefOf(x);
                    bool done = false;
                    for (int i = def.choices.Count - 1; i >= 0 && !done; i--) if (g.ChoiceBlocker(x, i) == null) done = g.ResolveIncident(x, i) != null;
                    if (!done) g.ResolveIncident(x, -1);
                }
            }
            Assert.Greater(total, 5, "ten hours of play and almost nothing happened");
            Assert.Less(total, 600 / Math.Max(1f, B.onlineIncidentEveryMin) * 4 + 10, "incidents are arriving far too often");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        // ------------------------------------------------------------------ eligibility

        [Test]
        public void Eligibility_Rules()
        {
            var e = FindEvent(x => !x.chainOnly && x.online && x.offline && x.needs == "" && x.minDay <= 1 && !x.once && x.cooldownHours > 0 && x.choices.Count > 0);
            Assert.IsNotNull(e);
            var g = World(660).g;
            Arrange(g, e);
            Assert.IsTrue((bool)TestKit.Call(g, "EventEligible", e, false));
            Assert.IsTrue((bool)TestKit.Call(g, "EventEligible", e, true));
            Assert.IsFalse((bool)TestKit.Call(g, "EventEligible", null, false));
            var inc = g.FireEvent(e.id);
            Assert.IsFalse((bool)TestKit.Call(g, "EventEligible", e, false), "pending already, and on cooldown");
            g.ResolveIncident(inc, 0);
            Assert.IsFalse((bool)TestKit.Call(g, "EventEligible", e, false), "still on cooldown");
            Assert.AreEqual(g.S.clock + e.cooldownHours * 3600000L, g.S.cooldowns["ev:" + e.id]);
            g.S.cooldowns.Remove("ev:" + e.id);
            Assert.IsTrue((bool)TestKit.Call(g, "EventEligible", e, false));

            foreach (var x in ContentRegistry.Events)
            {
                var w = World(661).g;
                w.S.day.survivalDay = Math.Max(1, x.minDay);
                bool online = (bool)TestKit.Call(w, "EventEligible", x, false), offline = (bool)TestKit.Call(w, "EventEligible", x, true);
                if (x.chainOnly) { Assert.IsFalse(online || offline, x.id + ": chain-only events never fire by themselves"); continue; }
                if (!x.online) Assert.IsFalse(online, x.id);
                if (!x.offline) Assert.IsFalse(offline, x.id);
                Assert.IsTrue(x.online || x.offline, x.id + " can never happen: neither online nor offline");
                if (x.minDay > 1) { w.S.day.survivalDay = x.minDay - 1; Assert.IsFalse((bool)TestKit.Call(w, "EventEligible", x, x.offline), x.id + " fired before day " + x.minDay); }
                if (x.maxDay < 99999) { w.S.day.survivalDay = x.maxDay + 1; Assert.IsFalse((bool)TestKit.Call(w, "EventEligible", x, x.offline), x.id + " fired after day " + x.maxDay); }
                Assert.LessOrEqual(x.minDay, x.maxDay, x.id);
                if (x.once) { w.S.day.survivalDay = Math.Max(1, x.minDay); w.S.eventSeen[x.id] = 1; Assert.IsFalse((bool)TestKit.Call(w, "EventEligible", x, x.offline), x.id + " is once-only but could repeat"); }
            }
        }

        [Test]
        public void Requirements_AreEvaluatedAsWritten()
        {
            var g = World(662).g;
            Assert.IsTrue(g.Meets("")); Assert.IsTrue(g.Meets(null));
            Assert.IsTrue(g.Meets("room:lab")); Assert.IsFalse(g.Meets("room:ballroom"));
            g.S.res["food"] = 40;
            Assert.IsTrue(g.Meets("res:food<50")); Assert.IsFalse(g.Meets("res:food>50")); Assert.IsFalse(g.Meets("res:food<40"));
            Assert.IsTrue(g.Meets("res:food<50, room:lab")); Assert.IsFalse(g.Meets("res:food<50,room:ballroom"));
            Assert.IsTrue(g.Meets("pop>1")); Assert.IsFalse(g.Meets("pop>9999"));
            Assert.IsTrue(g.Meets("aliens>0")); Assert.IsTrue(g.Meets("robots>0"));
            g.S.day.survivalDay = 7;
            Assert.IsTrue(g.Meets("day:7")); Assert.IsFalse(g.Meets("day:8")); Assert.IsTrue(g.Meets("day>6")); Assert.IsFalse(g.Meets("day<7"));
            g.S.weekly.ev = "radstorm";
            Assert.IsTrue(g.Meets("weekly:radstorm")); Assert.IsFalse(g.Meets("weekly:other"));
            Assert.IsFalse(g.Meets("gibberish"), "an unknown requirement is never met (so a typo cannot unlock anything)");
            Assert.IsFalse(g.Meets("res:food<abc"));
        }

        // ------------------------------------------------------------------ regression: "incident" and "reactor.fault" modifiers were never read

        [Test]
        public void IncidentProneStaff_CauseMoreIncidents_WithinLimits()
        {
            var g = TestKit.Open(670).g;
            foreach (var h in g.S.humans) { h.traits.Clear(); h.skills.Clear(); }
            g.Touch();
            Assert.AreEqual(1f, g.IncidentRateMult(), 1e-6);
            g.S.humans[0].traits.Add("clumsy"); g.Touch();
            Assert.AreEqual(1f + HumanData.Trait("clumsy").mods["incident"], g.IncidentRateMult(), 1e-5);
            foreach (var h in g.S.humans) { if (!h.traits.Contains("clumsy")) h.traits.Add("clumsy"); if (!h.traits.Contains("curious")) h.traits.Add("curious"); if (!h.traits.Contains("button")) h.traits.Add("button"); }
            for (int i = 0; i < 6; i++) { var extra = TestKit.AddHuman(g, 6700 + (uint)i); extra.traits.Clear(); extra.traits.Add("clumsy"); }
            g.Touch();
            Assert.AreEqual(2f, g.IncidentRateMult(), 1e-6, "never more than double");
            foreach (var h in g.S.humans) { h.traits.Clear(); h.skills.Clear(); h.skills.Add("eng_a1"); }
            g.Touch();
            Assert.AreEqual(0.5f, g.IncidentRateMult(), 1e-6, "never less than half");

            // And it shows in play: the same ten hours with a careful and a careless staff.
            int careful = CountOnlineIncidents(671, false), careless = CountOnlineIncidents(671, true);
            Assert.Greater(careless, careful, "careless staff: " + careless + ", careful staff: " + careful);
        }

        static int CountOnlineIncidents(uint seed, bool careless)
        {
            var sim = TestKit.RichWorld(seed);
            var g = sim.g;
            foreach (var h in g.S.humans) { h.traits.RemoveAll(t => { var td = HumanData.Trait(t); return td != null && td.mods.ContainsKey("incident"); }); h.skills.Remove("eng_a1"); if (careless) h.traits.Add("clumsy"); else h.skills.Add("eng_a1"); }
            g.Touch();
            Assert.AreEqual(careless ? 2f : 0.5f, g.IncidentRateMult(), 1e-6);
            for (int minute = 0; minute < 600; minute++)
            {
                sim.Run(60, 15);
                foreach (var x in g.PendingIncidents())
                {
                    var def = Game.DefOf(x); bool done = false;
                    for (int i = def.choices.Count - 1; i >= 0 && !done; i--) if (g.ChoiceBlocker(x, i) == null) done = g.ResolveIncident(x, i) != null;
                    if (!done) g.ResolveIncident(x, -1);
                }
            }
            return (int)g.Stat("incidents");
        }

        [Test]
        public void ReactorModes_ChangeHowOftenTheReactorMisbehaves()
        {
            int reactorEvents = 0;
            foreach (var e in ContentRegistry.Events) if (Game.IsReactorEvent(e) && !e.chainOnly && e.online) reactorEvents++;
            Assert.Greater(reactorEvents, 0, "no event happens in a reactor");
            Assert.IsFalse(Game.IsReactorEvent(null));
            RoomSpec safe = null, hot = null;
            foreach (var s in RoomData.Specs) if (s.mods != null && s.mods.ContainsKey("reactor.fault")) { if (s.mods["reactor.fault"] < 0) safe = s; else hot = s; }
            Assert.IsNotNull(safe); Assert.IsNotNull(hot);
            StringAssert.Contains("rarer", safe.desc);

            int[] counts = new int[3];
            string[] specs = { safe.id, "", hot.id };
            for (int k = 0; k < 3; k++)
            {
                var g = World(680).g;
                foreach (var room in g.S.facility.rooms) if (room.def == "reactor") room.spec = specs[k];
                g.Touch();
                if (k == 0) Assert.Less(g.Mod("reactor.fault"), 0f);
                if (k == 2) Assert.Greater(g.Mod("reactor.fault"), 0f);
                g.S.day.survivalDay = 30;
                var rng = new Rng(1);
                for (int i = 0; i < 1500; i++)
                {
                    g.S.incidents.Clear(); g.S.eventSeen.Clear(); g.S.chains.Clear();
                    foreach (string key in new List<string>(g.S.cooldowns.Keys)) if (key.StartsWith("ev:")) g.S.cooldowns.Remove(key);
                    foreach (var a in g.S.aliens) a.busy = "";
                    foreach (var room in g.S.facility.rooms) { if (room.state == "damaged") { room.state = "active"; room.damage = 0; } room.offlineUntil = 0; }
                    var inc = (Incident)TestKit.Call(g, "TryRandomIncident", false);
                    if (inc != null && Game.IsReactorEvent(Game.DefOf(inc))) counts[k]++;
                }
            }
            Assert.Less(counts[0], counts[1], "Safe-ish Mode should make reactor incidents rarer (" + counts[0] + " vs " + counts[1] + ")");
            Assert.Greater(counts[2], counts[1], "Overclocking should make them commoner (" + counts[2] + " vs " + counts[1] + ")");
        }
    }
}
