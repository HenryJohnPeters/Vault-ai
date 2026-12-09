using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>
    /// Whole games played by a bot through the public API, a month at a time, in several styles. After every
    /// simulated day the save must be healthy (TestKit.Violations plus the capacity rules below), and at the
    /// end the facility must have got somewhere.
    /// </summary>
    [TestFixture]
    public class PlaythroughTests
    {
        public sealed class Style
        {
            public string name; public uint seed; public string mode = "standard";
            public int sessions, skill; public double minutes; public bool ads; public bool fight = true; public int days = 30;
        }

        public sealed class Outcome
        {
            public Style style;
            public SimBot bot;                                           // the game as it stood at the end
            public readonly List<string> problems = new List<string>();
            public readonly List<string> diary = new List<string>();
            public readonly HashSet<string> statsSeen = new HashSet<string>();
            public int daysPlayed, reloads, runsEnded, mostPop, mostAliens, mostRooms, incidentsSeen;
            public bool tutorialDoneOnDayOne;
        }

        static readonly Style[] Styles =
        {
            new Style { name = "casual", seed = 101, sessions = 2, minutes = 6, skill = 0 },
            new Style { name = "regular", seed = 202, sessions = 3, minutes = 10, skill = 1 },
            new Style { name = "optimiser", seed = 303, sessions = 4, minutes = 10, skill = 2 },
            new Style { name = "hardcore", seed = 404, mode = "hardcore", sessions = 3, minutes = 8, skill = 2 },
            new Style { name = "adverts", seed = 505, sessions = 3, minutes = 8, skill = 1, ads = true },
            new Style { name = "onceaday", seed = 606, sessions = 1, minutes = 15, skill = 1 },
            new Style { name = "pacifist", seed = 707, sessions = 2, minutes = 8, skill = 1, fight = false, days = 24 },
            new Style { name = "hundred", seed = 808, sessions = 1, minutes = 10, skill = 1, days = 100 },
        };

        static Style StyleNamed(string name)
        {
            foreach (var s in Styles) if (s.name == name) return s;
            throw new ArgumentException(name);
        }

        static readonly Dictionary<string, Outcome> cache = new Dictionary<string, Outcome>();

        /// <summary>Plays the style once (cached) and returns everything the tests want to know about it.</summary>
        static Outcome Run(string name)
        {
            lock (cache)
            {
                Outcome o;
                if (!cache.TryGetValue(name, out o))
                {
                    cache[name] = o = Play(StyleNamed(name));
                    TestContext.Out.WriteLine(name + " (" + o.runsEnded + " runs ended, " + o.reloads + " reloads):" + Diary(o));
                }
                return o;
            }
        }

        static SimBot Configure(SimBot bot, Style s) { bot.skill = s.skill; bot.useAds = s.ads; bot.fightExtinctions = s.fight; return bot; }

        static Outcome Play(Style s)
        {
            var o = new Outcome { style = s };
            var bot = Configure(new SimBot(s.seed, s.mode), s);
            int popCapSeen = 0, alienCapSeen = 0, robotCapSeen = 0, roomCapSeen = 0;
            long lastClock = -1; int lastDay = 0;
            for (int day = 1; day <= s.days; day++)
            {
                try { bot.PlayDay(s.sessions, s.minutes); }
                catch (Exception ex) { o.problems.Add("day " + day + ": threw " + ex.GetType().Name + ": " + ex.Message + " @ " + FirstFrame(ex)); break; }
                var g = bot.g; var S = g.S;
                o.daysPlayed = day;
                if (day == 1) o.tutorialDoneOnDayOne = g.TutorialDone;

                // ---- the save is healthy
                foreach (string v in TestKit.Violations(g)) Note(o, day, v);

                // ---- capacity. Beds, cells, charging bays and floor space are only ever checked when something
                // arrives, so losing capacity (a damaged or demolished room) never evicts anybody: the limit that
                // holds is the highest capacity the facility has had. No other slack is allowed.
                popCapSeen = Math.Max(popCapSeen, g.PopCap()); alienCapSeen = Math.Max(alienCapSeen, g.AlienCap());
                robotCapSeen = Math.Max(robotCapSeen, g.RobotCap()); roomCapSeen = Math.Max(roomCapSeen, g.RoomCap());
                if (S.humans.Count > popCapSeen) Note(o, day, "population " + S.humans.Count + " exceeds the most beds there have ever been (" + popCapSeen + ")");
                if (S.aliens.Count > alienCapSeen) Note(o, day, S.aliens.Count + " specimens exceed the most cells there have ever been (" + alienCapSeen + ")");
                if (S.robots.Count > robotCapSeen) Note(o, day, S.robots.Count + " robots exceed the most bays there have ever been (" + robotCapSeen + ")");
                if (S.facility.rooms.Count > roomCapSeen) Note(o, day, S.facility.rooms.Count + " rooms exceed the room limit (" + roomCapSeen + ")");
                if (S.humans.Count == 0 && !S.runOver) Note(o, day, "nobody is left alive in a run that has not ended");

                // ---- time only goes forwards, one survival day per calendar day
                if (S.clock <= lastClock && !S.runOver) Note(o, day, "the clock did not advance");
                if (!S.runOver && S.day.survivalDay != lastDay + 1 && lastDay > 0) Note(o, day, "survival day went from " + lastDay + " to " + S.day.survivalDay);
                lastClock = S.clock; lastDay = S.day.survivalDay;
                if (!Hardcore(s) && S.runOver) Note(o, day, "a Standard run ended");
                if (g.PendingIncidentCount() > g.B.maxPendingIncidents) Note(o, day, "incidents piled up: " + g.PendingIncidentCount());
                if (S.battle != null) Note(o, day, "a battle was left unfinished overnight");

                o.mostPop = Math.Max(o.mostPop, S.humans.Count); o.mostAliens = Math.Max(o.mostAliens, S.aliens.Count); o.mostRooms = Math.Max(o.mostRooms, S.facility.rooms.Count);
                o.incidentsSeen = Math.Max(o.incidentsSeen, (int)g.Stat("incidents.resolved") + (int)g.Stat("incidents"));
                foreach (var kv in S.stats) if (kv.Value > 0) o.statsSeen.Add(kv.Key);
                if (day % 10 == 0 || day == s.days || S.runOver) o.diary.Add(bot.Summary());

                // ---- a Hardcore run that ends stays ended, and the next one starts clean
                if (S.runOver)
                {
                    o.runsEnded++;
                    long clock = S.clock; string frozen = Json.Write(S.res);
                    bot.Away(5);
                    if (S.clock != clock || Json.Write(S.res) != frozen) Note(o, day, "time carried on after the run ended");
                    var next = Game.Restart(g, s.seed + (uint)day, bot.wall, bot.local, s.mode);
                    bot = Configure(new SimBot(next, bot.wall, bot.local), s);
                    popCapSeen = alienCapSeen = robotCapSeen = roomCapSeen = 0; lastClock = -1; lastDay = 0;
                    continue;
                }

                // ---- every ten days the player's phone kills the app: the game carries on from the save
                if (day % 10 == 5)
                {
                    var copy = TestKit.SaveAndReload(TestKit.AsSim(bot));
                    if (copy.S.day.survivalDay != S.day.survivalDay || copy.S.humans.Count != S.humans.Count || copy.S.aliens.Count != S.aliens.Count
                        || copy.S.facility.rooms.Count != S.facility.rooms.Count || copy.S.research.done.Count != S.research.done.Count || copy.S.jobs.Count != S.jobs.Count)
                        Note(o, day, "the facility changed across a save and reload");
                    bot = Configure(new SimBot(copy.g, copy.wall, copy.local), s);
                    o.reloads++;
                }
            }
            o.bot = bot;
            return o;
        }

        static bool Hardcore(Style s) { return s.mode == "hardcore"; }
        static void Note(Outcome o, int day, string what) { if (o.problems.Count < 25) o.problems.Add("day " + day + ": " + what); }

        static string FirstFrame(Exception ex)
        {
            string st = ex.StackTrace ?? "";
            int nl = st.IndexOf('\n');
            return (nl > 0 ? st.Substring(0, nl) : st).Trim();
        }

        static string Diary(Outcome o) { return "\n  " + string.Join("\n  ", o.diary.ToArray()); }

        // ------------------------------------------------------------------ thirty days, six ways

        [TestCase("casual")]
        [TestCase("regular")]
        [TestCase("optimiser")]
        [TestCase("adverts")]
        [TestCase("onceaday")]
        public void AMonthOfPlay_KeepsTheSaveHealthy_AndGetsSomewhere(string style)
        {
            var o = Run(style);
            var g = o.bot.g; var S = g.S; var s = o.style;
            Assert.AreEqual("", TestKit.Report(o.problems), style + Diary(o));
            Assert.AreEqual(s.days, o.daysPlayed);
            Assert.AreEqual(s.days + 1, S.day.survivalDay, "one survival day per calendar day");
            Assert.AreEqual(3, o.reloads);
            Assert.IsFalse(S.runOver);
            Assert.IsTrue(o.tutorialDoneOnDayOne, "the tutorial was not finished on the first day" + Diary(o));

            // Progress: deliberately loose (this is a smoke test of the loop, not a balance target).
            Assert.GreaterOrEqual(g.CommandLevel, 2, "the Command Centre was never upgraded" + Diary(o));
            Assert.GreaterOrEqual(S.facility.rooms.Count, 12, "hardly anything was built" + Diary(o));
            Assert.GreaterOrEqual(S.research.done.Count, s.skill == 0 ? 6 : 10, "research stalled" + Diary(o));
            Assert.GreaterOrEqual(o.mostPop, 6, "the facility never grew" + Diary(o));
            Assert.GreaterOrEqual(o.mostAliens, 1, "no specimen in a month" + Diary(o));
            Assert.GreaterOrEqual(S.codex.genes.Count, 10, "no genetics happened" + Diary(o));
            Assert.Greater(g.Stat("exp.sent"), 10, Diary(o));
            Assert.Greater(g.Stat("mutations"), 0, "nothing was ever mutated" + Diary(o));
            Assert.Greater(g.Score(), 3000, Diary(o));
            Assert.GreaterOrEqual(S.day.extinctionsSurvived + S.day.extinctionsFailed, 3, "the Extinction Events did not arrive on schedule" + Diary(o));
            Assert.GreaterOrEqual(S.day.extinctionsSurvived, 1, "the bot never held the line once" + Diary(o));
            Assert.Greater(g.Stat("objectives"), 5, "daily objectives were not being completed" + Diary(o));
            Assert.Greater(g.Stat("calendar"), 20, "the calendar was not being claimed" + Diary(o));
            Assert.IsFalse(S.records.assisted && !s.ads, "a run without adverts was marked as assisted");
            if (s.ads) { Assert.Greater(g.Stat("ads.rewarded"), 0, "the bot never took a rewarded advert"); Assert.IsTrue(S.records.assisted, "advert rewards must mark the run as assisted"); }
            else Assert.AreEqual(0, g.Stat("ads.rewarded"));
            // The save is a sensible size for a phone after a month.
            string text = SaveSystem.Encode(S, 1, o.bot.wall);
            Assert.Less(text.Length, 600 * 1024, "the save has grown to " + text.Length / 1024 + " KB");
        }

        [Test]
        public void AMonthOfHardcore_EitherSurvives_OrEndsCleanly()
        {
            var o = Run("hardcore");
            var g = o.bot.g; var S = g.S;
            Assert.AreEqual("", TestKit.Report(o.problems), Diary(o));
            Assert.AreEqual(o.style.days, o.daysPlayed);
            Assert.AreEqual("hardcore", S.mode, "the next run after a Hardcore defeat is Hardcore too");
            Assert.AreEqual(0, g.Stat("ads.rewarded"));
            Assert.IsFalse(S.records.assisted);
            if (o.runsEnded == 0)
            {
                Assert.AreEqual(o.style.days + 1, S.day.survivalDay);
                Assert.GreaterOrEqual(S.day.extinctionsSurvived, 3, Diary(o));
                Assert.AreEqual(0, S.day.extinctionsFailed, "a lost Extinction Event ends a Hardcore run");
            }
            else
            {
                Assert.GreaterOrEqual(S.records.runs.Count, o.runsEnded, "ended runs are recorded");
                Assert.Greater(S.records.hardcoreBestDay, 1, "the best run was not remembered");
                Assert.Less(S.day.survivalDay, o.style.days + 1, "the new run starts from day one");
            }
        }

        [Test]
        public void AFacilityThatNeverFights_StillSurvivesInStandard()
        {
            // The bot ignores the Extinction Event. As the rules stand it then simply waits at the gates: no
            // defeat is recorded, no later event stacks up behind it, and the only cost is that no expedition can
            // leave while the facility is under siege. Nothing else seizes up and the save stays healthy.
            var o = Run("pacifist");
            var g = o.bot.g; var S = g.S;
            Assert.AreEqual("", TestKit.Report(o.problems), Diary(o));
            Assert.AreEqual(o.style.days + 1, S.day.survivalDay);
            Assert.IsFalse(S.runOver);
            Assert.AreEqual(0, S.day.extinctionsSurvived, Diary(o));
            Assert.AreEqual(0, S.day.extinctionsFailed, "an unfought Extinction Event is not a defeat (it waits)" + Diary(o));
            Assert.IsTrue(g.ExtinctionDue(), "the first Extinction Event should still be waiting");
            Assert.Greater(S.humans.Count, 0);
            Assert.GreaterOrEqual(S.facility.rooms.Count, 8, Diary(o));
            Assert.GreaterOrEqual(S.research.done.Count, 8, "the rest of the game carries on during a siege" + Diary(o));
            o.bot.Away(10);
            string blocker = null;
            foreach (var loc in WorldData.Locations)
                if (g.LocUnlocked(loc)) { blocker = g.PlanExpedition(loc.id, g.BestSquad(2), 0, "scavenge", "balanced").blocker; break; }
            StringAssert.Contains("siege", blocker ?? "", "expeditions are the one thing a pending Extinction Event stops");
        }

        [Test, Category("Slow")]
        public void AHundredDays_KeepTheSaveHealthy()
        {
            var o = Run("hundred");
            var g = o.bot.g; var S = g.S;
            Assert.AreEqual("", TestKit.Report(o.problems), Diary(o));
            Assert.AreEqual(100, o.daysPlayed);
            Assert.AreEqual(101, S.day.survivalDay);
            Assert.AreEqual(10, o.reloads);
            Assert.IsFalse(S.runOver);
            Assert.GreaterOrEqual(S.day.extinctionsSurvived + S.day.extinctionsFailed, 13, Diary(o));
            Assert.GreaterOrEqual(g.CommandLevel, 3, Diary(o));
            Assert.GreaterOrEqual(S.research.done.Count, 25, Diary(o));
            Assert.GreaterOrEqual(S.codex.species.Count, 4, Diary(o));
            Assert.Greater(g.Score(), 20000, Diary(o));
            // Nothing accumulates without limit.
            Assert.Less(S.log.Count, 400, "the log is unbounded");
            Assert.Less(S.jobs.Count, 60); Assert.Less(S.expeditions.Count, 30, "old expeditions are never cleared away");
            // (Unclaimed equipment is the exception: the stores have no limit, and a bot that never salvages
            // holds several hundred pieces by now. The save-size check below is what bounds it.)
            foreach (var h in S.humans) Assert.Less(h.memories.Count, 200, h.name + "'s history is unbounded");
            string text = SaveSystem.Encode(S, 1, o.bot.wall);
            Assert.Less(text.Length, 1024 * 1024, "the save has grown to " + text.Length / 1024 + " KB after 100 days");
            // And it still loads and plays.
            var copy = TestKit.SaveAndReload(TestKit.AsSim(o.bot));
            var bot = new SimBot(copy.g, copy.wall, copy.local);
            bot.PlayDay(1, 5);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(bot.g)));
            Assert.AreEqual(102, bot.g.S.day.survivalDay);
        }

        // ------------------------------------------------------------------ goals count things that really happen

        [Test]
        public void TheStatisticsGoalsCount_AreWrittenByRealPlay()
        {
            var seen = new HashSet<string>();
            foreach (string style in new[] { "casual", "regular", "optimiser", "adverts", "onceaday" }) foreach (string k in Run(style).statsSeen) seen.Add(k);
            // Things a month of bot play does not reach, each for a stated reason. Anything else a goal counts
            // must have moved in at least one of the runs, or the goal can never be completed.
            var outOfReach = new Dictionary<string, string>
            {
            };
            var dead = new SortedSet<string>();
            foreach (var o in MetaData.Objectives) if (!seen.Contains(o.stat) && !outOfReach.ContainsKey(o.stat)) dead.Add(o.stat + " (objective " + o.id + ")");
            foreach (var w in MetaData.Weeklies) if (!seen.Contains(w.stat) && !outOfReach.ContainsKey(w.stat)) dead.Add(w.stat + " (weekly " + w.id + ")");
            foreach (var a in MetaData.Achievements) if (!seen.Contains(a.stat) && !outOfReach.ContainsKey(a.stat)) dead.Add(a.stat + " (achievement " + a.id + ")");
            Assert.AreEqual("", string.Join("; ", dead), "goals that count something no play-through ever did");
            foreach (var kv in outOfReach) Assert.IsFalse(seen.Contains(kv.Key), kv.Key + " is reached by play now: take it off the list");
        }
    }
}
