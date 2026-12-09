using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>The local-notification planner: polite, bounded, and honest about when things finish.</summary>
    [TestFixture]
    public class NotifyTests
    {
        static readonly string[] Channels = { "expeditions", "lab", "build", "training", "extinction", "daily" };

        static Sim World(uint seed)
        {
            var sim = TestKit.RichWorld(seed);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            sim.S.settings.quietFrom = 22; sim.S.settings.quietTo = 8;
            return sim;
        }

        static Job AddJob(Game g, string kind, double inSeconds, string unit = "", string def = "")
        {
            var j = new Job { id = g.NewId(), kind = kind, unit = unit, def = def, start = g.S.clock, end = g.S.clock + (long)(inSeconds * 1000) };
            g.S.jobs.Add(j);
            return j;
        }

        static Expedition AddExpedition(Game g, double inSeconds)
        {
            var e = new Expedition { id = g.NewId(), loc = WorldData.Locations[0].id, state = "out", start = g.S.clock, end = g.S.clock + (long)(inSeconds * 1000) };
            g.S.expeditions.Add(e);
            return e;
        }

        /// <summary>One of everything, finishing at different times this afternoon.</summary>
        static void Busy(Game g)
        {
            AddExpedition(g, 1800); AddExpedition(g, 5400);
            AddJob(g, "mutate", 1200, Game.Ref(g.S.aliens[0]), GeneData.Catalysts[0].id);
            AddJob(g, "research", 4000, "", ResearchData.All[0].id);
            AddJob(g, "breed", 2500, Game.Ref(g.S.aliens[1]));
            AddJob(g, "build", 900, "", "lab"); AddJob(g, "upgrade", 3000, "", "hydro");
            AddJob(g, "train", 2000, Game.Ref(g.S.humans[0]));
        }

        static PlannedNote Find(List<PlannedNote> notes, string channel) { return notes.Find(n => n.channel == channel); }

        static DateTime LocalOf(PlannedNote n, Sim sim) { return sim.local.AddMilliseconds(n.fireUtcMs - sim.wall); }

        static void CheckBasics(Game g, List<PlannedNote> notes, long wall, DateTime local)
        {
            Assert.LessOrEqual(notes.Count, Game.NotifyMaxNotes);
            var seen = new HashSet<string>();
            long last = long.MinValue;
            foreach (var n in notes)
            {
                CollectionAssert.Contains(Channels, n.channel);
                Assert.AreEqual(n.channel, n.id, "ids are stable: one per channel, so a new plan replaces the old note");
                Assert.IsTrue(seen.Add(n.channel), "two notes on channel " + n.channel);
                Assert.GreaterOrEqual(n.fireUtcMs, wall + Game.NotifyMinLeadMs, n.channel + " fires too soon (or in the past)");
                Assert.Less(n.fireUtcMs, wall + 3 * 86400000L, n.channel + " is scheduled absurdly far ahead");
                Assert.GreaterOrEqual(n.fireUtcMs, last, "notes are in time order");
                last = n.fireUtcMs;
                Assert.IsFalse(string.IsNullOrEmpty(n.title)); Assert.IsFalse(string.IsNullOrEmpty(n.body), n.channel + " has no text");
                Assert.AreEqual("", TestKit.Unfilled(n.body), n.body); Assert.AreEqual("", TestKit.Unfilled(n.title));
                int hour = local.AddMilliseconds(n.fireUtcMs - wall).Hour;
                Assert.IsFalse(g.InQuietHours(hour), n.channel + " would fire at " + hour + ":00, inside quiet hours " + g.S.settings.quietFrom + "-" + g.S.settings.quietTo);
            }
        }

        // ------------------------------------------------------------------ switches

        [Test]
        public void WithNotificationsOff_NothingIsPlanned()
        {
            var sim = World(1);
            var g = sim.g;
            Busy(g);
            Assert.Greater(g.PlannedNotifications(sim.wall, sim.local).Count, 3);
            g.S.settings.notifications = false;
            Assert.AreEqual(0, g.PlannedNotifications(sim.wall, sim.local).Count);
            g.S.settings.notifications = true;
            g.S.runOver = true;
            Assert.AreEqual(0, g.PlannedNotifications(sim.wall, sim.local).Count, "a finished run has nothing to announce");
        }

        [Test]
        public void EachKind_HasItsOwnSwitch()
        {
            var sim = World(2);
            var g = sim.g;
            Busy(g);
            g.S.day.survivalDay = g.NextExtinctionDay();        // an Extinction Event is waiting too
            var all = g.PlannedNotifications(sim.wall, sim.local);
            CheckBasics(g, all, sim.wall, sim.local);
            foreach (string ch in new[] { "expeditions", "lab", "build", "training", "extinction" }) Assert.IsNotNull(Find(all, ch), ch + " missing from the full plan");
            var set = g.S.settings;
            Action<string, Action<bool>> check = (channel, toggle) =>
            {
                toggle(false);
                var notes = g.PlannedNotifications(sim.wall, sim.local);
                Assert.IsNull(Find(notes, channel), channel + " was planned although its switch is off");
                foreach (var n in all) if (n.channel != channel && n.channel != "daily") Assert.IsNotNull(Find(notes, n.channel), "switching off " + channel + " also removed " + n.channel);
                toggle(true);
            };
            check("expeditions", v => set.notifyExpeditions = v);
            check("lab", v => set.notifyLab = v);
            check("build", v => set.notifyBuild = v);
            check("training", v => set.notifyTraining = v);
            check("extinction", v => set.notifyExtinction = v);
        }

        // ------------------------------------------------------------------ one per channel, a handful at most

        [Test]
        public void OneNotePerChannel_ForTheLastThingToFinish_WithACount()
        {
            var sim = World(3);
            var g = sim.g;
            Busy(g);
            var notes = g.PlannedNotifications(sim.wall, sim.local);
            CheckBasics(g, notes, sim.wall, sim.local);
            Assert.AreEqual(sim.wall + 5400 * 1000, Find(notes, "expeditions").fireUtcMs, "when the LAST squad is home");
            StringAssert.StartsWith("2 expeditions are back.", Find(notes, "expeditions").body);
            Assert.AreEqual(sim.wall + 4000 * 1000, Find(notes, "lab").fireUtcMs);
            StringAssert.StartsWith("3 lab jobs are finished.", Find(notes, "lab").body);
            Assert.AreEqual(sim.wall + 3000 * 1000, Find(notes, "build").fireUtcMs);
            StringAssert.StartsWith("2 building jobs are finished.", Find(notes, "build").body);
            Assert.AreEqual(sim.wall + 2000 * 1000, Find(notes, "training").fireUtcMs);
            Assert.IsFalse(Find(notes, "training").body.StartsWith("1 "), "a single job needs no count");
            // Thirty more of everything: still one note each, and never more than the limit in total.
            for (int i = 0; i < 30; i++) { AddExpedition(g, 600 + i * 60); AddJob(g, "mutate", 700 + i * 30, Game.Ref(g.S.aliens[2])); AddJob(g, "build", 650 + i * 45, "", "lab"); AddJob(g, "train", 800 + i * 20, Game.Ref(g.S.humans[1])); }
            g.S.day.survivalDay = g.NextExtinctionDay();
            notes = g.PlannedNotifications(sim.wall, sim.local);
            CheckBasics(g, notes, sim.wall, sim.local);
            Assert.LessOrEqual(notes.Count, 6);
            StringAssert.StartsWith("32 expeditions are back.", Find(notes, "expeditions").body);
        }

        [Test]
        public void FinishedAndIrrelevantJobs_AreIgnored()
        {
            var sim = World(4);
            var g = sim.g;
            AddJob(g, "mutate", 3600, Game.Ref(g.S.aliens[0])).done = true;
            AddJob(g, "dig", 3600); AddJob(g, "repair", 3600); AddJob(g, "craft", 3600); AddJob(g, "test", 3600);
            var back = AddExpedition(g, 3600); back.state = "back"; back.report = new ExpReport();
            var notes = g.PlannedNotifications(sim.wall, sim.local);
            Assert.AreEqual(1, notes.Count, "only tomorrow's reminder");
            Assert.AreEqual("daily", notes[0].channel);
        }

        // ------------------------------------------------------------------ never too soon, never in the past

        [Test]
        public void NothingInThePast_OrInTheNextTwoMinutes()
        {
            var sim = World(5);
            var g = sim.g;
            var soon = AddJob(g, "train", 119, Game.Ref(g.S.humans[0]));
            var overdue = AddJob(g, "build", -30, "", "lab");
            var e = AddExpedition(g, 60);
            var notes = g.PlannedNotifications(sim.wall, sim.local);
            CheckBasics(g, notes, sim.wall, sim.local);
            Assert.IsNull(Find(notes, "training")); Assert.IsNull(Find(notes, "build")); Assert.IsNull(Find(notes, "expeditions"));
            soon.end = g.S.clock + 121000;
            Assert.IsNotNull(Find(g.PlannedNotifications(sim.wall, sim.local), "training"), "two minutes and a second is far enough ahead");
            Assert.IsNotNull(overdue); Assert.IsNotNull(e);
            // When only some of a channel's jobs are too close, the note is for the one that is not.
            AddJob(g, "build", 4000, "", "hydro");
            var build = Find(g.PlannedNotifications(sim.wall, sim.local), "build");
            Assert.AreEqual(sim.wall + 4000 * 1000, build.fireUtcMs);
        }

        // ------------------------------------------------------------------ quiet hours

        [Test]
        public void NothingFiresInQuietHours_ItWaitsUntilTheyEnd()
        {
            var sim = World(6);
            var g = sim.g;
            int[][] quiet = { new[] { 22, 8 }, new[] { 0, 7 }, new[] { 23, 23 }, new[] { 9, 17 }, new[] { 20, 2 }, new[] { 1, 0 }, new[] { 12, 13 } };
            int moved = 0;
            foreach (var q in quiet)
            {
                g.S.settings.quietFrom = q[0]; g.S.settings.quietTo = q[1];
                for (int hour = 0; hour < 24; hour += 1)
                {
                    DateTime local = new DateTime(2026, 3, 14, hour, 17, 0);
                    foreach (double ahead in new[] { 0.2, 1.5, 4, 9, 13, 26 })
                    {
                        g.S.jobs.Clear(); g.S.expeditions.Clear();
                        AddJob(g, "mutate", ahead * 3600, Game.Ref(g.S.aliens[0]));
                        AddExpedition(g, ahead * 3600 + 1800);
                        var notes = g.PlannedNotifications(sim.wall, local);
                        CheckBasics(g, notes, sim.wall, local);
                        var lab = Find(notes, "lab");
                        Assert.IsNotNull(lab);
                        DateTime due = local.AddHours(ahead);
                        DateTime fire = local.AddMilliseconds(lab.fireUtcMs - sim.wall);
                        if (!g.InQuietHours(due.Hour)) Assert.AreEqual(due, fire, "outside quiet hours a note fires exactly when the job is done");
                        else
                        {
                            moved++;
                            Assert.Greater(fire, due);
                            Assert.AreEqual(q[1], fire.Hour, "a quiet note is delivered at the moment quiet hours end");
                            Assert.AreEqual(0, fire.Minute); Assert.AreEqual(0, fire.Second);
                            Assert.Less((fire - due).TotalHours, 24);
                        }
                    }
                }
            }
            Assert.Greater(moved, 100);
            // The quiet-hours test itself.
            g.S.settings.quietFrom = 22; g.S.settings.quietTo = 8;
            foreach (int h in new[] { 22, 23, 0, 3, 7 }) Assert.IsTrue(g.InQuietHours(h), h + ":00");
            foreach (int h in new[] { 8, 9, 12, 21 }) Assert.IsFalse(g.InQuietHours(h), h + ":00");
            g.S.settings.quietFrom = 5; g.S.settings.quietTo = 5;
            for (int h = 0; h < 24; h++) Assert.IsFalse(g.InQuietHours(h), "from == to means no quiet hours");
            g.S.settings.quietFrom = 46; g.S.settings.quietTo = -16;      // nonsense from a damaged settings file: treated as 22 to 8
            Assert.IsTrue(g.InQuietHours(23)); Assert.IsFalse(g.InQuietHours(12));
        }

        // ------------------------------------------------------------------ honest timing

        [Test]
        public void ANote_FiresWhenTheThingReallyFinishes()
        {
            var sim = World(7);
            var g = sim.g;
            g.S.settings.quietFrom = 0; g.S.settings.quietTo = 0;
            CatalystDef c = null; foreach (var x in GeneData.Catalysts) if (x.instab > 0) { c = x; break; }
            g.S.stock[c.id] = 2; g.S.res["dna"] = 500;
            var mutation = g.StartMutation(g.S.aliens[0], c.id);
            var squad = new List<string> { Game.Ref(g.S.humans[1]), Game.Ref(g.S.humans[2]) };
            var exp = g.SendExpedition(WorldData.Locations[0].id, squad, 1, "scavenge", "balanced");
            Assert.IsNotNull(mutation); Assert.IsNotNull(exp);
            sim.Run(30, 5);
            var notes = g.PlannedNotifications(sim.wall, sim.local);
            CheckBasics(g, notes, sim.wall, sim.local);
            var lab = Find(notes, "lab"); var ex = Find(notes, "expeditions");
            Assert.AreEqual(sim.wall + (mutation.end - g.S.clock), lab.fireUtcMs);
            Assert.AreEqual(sim.wall + (exp.end - g.S.clock), ex.fireUtcMs);
            // The plan does not depend on when, after the last tick, the host asks for it.
            var later = g.PlannedNotifications(sim.wall + 20000, sim.local.AddSeconds(20));
            Assert.AreEqual(lab.fireUtcMs, Find(later, "lab").fireUtcMs);
            // A device clock that has gone backwards: counted from "now" instead of from a moment in the future.
            var behind = g.PlannedNotifications(sim.wall - 3600000, sim.local.AddHours(-1));
            Assert.AreEqual(sim.wall - 3600000 + (mutation.end - g.S.clock), Find(behind, "lab").fireUtcMs);

            // Close the app and come back a second before, then a second after, each predicted moment.
            var first = lab.fireUtcMs < ex.fireUtcMs ? lab : ex;
            var second = first == lab ? ex : lab;
            sim.Jump((first.fireUtcMs - sim.wall) / 1000.0 - 1);
            Assert.IsFalse(first == lab ? mutation.done : exp.report != null, first.channel + " finished before its notification");
            sim.Jump(2);
            Assert.IsTrue(first == lab ? mutation.done : exp.report != null, first.channel + " was not finished when its notification fired");
            sim.Jump((second.fireUtcMs - sim.wall) / 1000.0 - 1);
            Assert.IsFalse(second == lab ? mutation.done : exp.report != null, second.channel + " finished before its notification");
            sim.Jump(2);
            Assert.IsTrue(second == lab ? mutation.done : exp.report != null, second.channel + " was not finished when its notification fired");
            // Done things are not announced again.
            notes = g.PlannedNotifications(sim.wall, sim.local);
            Assert.IsNull(Find(notes, "lab"));
        }

        [Test]
        public void Planning_ChangesNothing_AndIsRepeatable()
        {
            var sim = World(8);
            var g = sim.g;
            Busy(g);
            g.S.day.survivalDay = g.NextExtinctionDay() - 1;
            string before = TestKit.Json(g.S);
            var a = g.PlannedNotifications(sim.wall, sim.local);
            var b = g.PlannedNotifications(sim.wall, sim.local);
            for (int i = 0; i < 20; i++) g.PlannedNotifications(sim.wall + i * 1000, sim.local.AddSeconds(i));
            Assert.AreEqual(before, TestKit.Json(g.S), "planning notifications changed the save (or drew a random number)");
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].id, b[i].id); Assert.AreEqual(a[i].fireUtcMs, b[i].fireUtcMs); Assert.AreEqual(a[i].body, b[i].body); Assert.AreEqual(a[i].title, b[i].title); }
        }

        // ------------------------------------------------------------------ text

        [Test]
        public void TheTitle_IsTheFacilitysName_AndTheBodyIsDave()
        {
            var sim = World(9);
            var g = sim.g;
            Busy(g);
            g.RenameFacility("Bunker Twelve");
            foreach (var n in g.PlannedNotifications(sim.wall, sim.local)) Assert.AreEqual("Bunker Twelve", n.title);
            g.S.facilityName = "";
            foreach (var n in g.PlannedNotifications(sim.wall, sim.local)) Assert.AreEqual("AREA 69", n.title);
            // Every kind of lab job has words.
            foreach (string kind in new[] { "mutate", "breed", "clone", "research" })
            {
                g.S.jobs.Clear();
                AddJob(g, kind, 3600, kind == "clone" ? Game.Ref(g.S.humans[0]) : Game.Ref(g.S.aliens[0]), kind == "research" ? ResearchData.All[3].id : "");
                var lab = Find(g.PlannedNotifications(sim.wall, sim.local), "lab");
                Assert.IsNotNull(lab, kind);
                Assert.Greater(lab.body.Length, 10, kind);
                Assert.AreEqual("", TestKit.Unfilled(lab.body));
                if (kind == "research") StringAssert.Contains(ResearchData.All[3].name, lab.body);
            }
            // A job whose unit or definition has vanished still reads as a sentence.
            g.S.jobs.Clear();
            AddJob(g, "train", 3600, "h99999"); AddJob(g, "build", 3600, "", "no_such_room"); AddJob(g, "research", 3600, "", "no_such_tech");
            foreach (var n in g.PlannedNotifications(sim.wall, sim.local)) { Assert.IsNotEmpty(n.body); Assert.AreEqual("", TestKit.Unfilled(n.body)); }
        }

        // ------------------------------------------------------------------ the Extinction Event and the daily reminder

        [Test]
        public void TheDailyReminder_IsOneGentleNudgeTomorrowMorning()
        {
            var sim = World(10);
            var g = sim.g;
            var notes = g.PlannedNotifications(sim.wall, sim.local);
            Assert.AreEqual(1, notes.Count);
            var daily = notes[0];
            Assert.AreEqual("daily", daily.channel);
            var fire = LocalOf(daily, sim);
            Assert.AreEqual(sim.local.Date.AddDays(1).AddHours(10), fire);
            // Quiet until noon: it waits for noon.
            g.S.settings.quietFrom = 22; g.S.settings.quietTo = 12;
            Assert.AreEqual(sim.local.Date.AddDays(1).AddHours(12), LocalOf(Find(g.PlannedNotifications(sim.wall, sim.local), "daily"), sim));
            // Asked late at night, it is still for the coming morning, not for today.
            DateTime late = sim.local.Date.AddHours(23).AddMinutes(50);
            g.S.settings.quietTo = 8;
            var n2 = Find(g.PlannedNotifications(sim.wall, late), "daily");
            Assert.AreEqual(late.Date.AddDays(1).AddHours(10), late.AddMilliseconds(n2.fireUtcMs - sim.wall));
        }

        [Test]
        public void TheExtinctionNote_SaysItIsReady_AndReplacesTheReminder()
        {
            var sim = World(11);
            var g = sim.g;
            // Far away: no note about it.
            Assert.Greater(g.DaysToExtinction(), 1);
            Assert.IsNull(Find(g.PlannedNotifications(sim.wall, sim.local), "extinction"));
            // Due on the next day played: tomorrow at nine, instead of the ordinary reminder.
            g.S.day.survivalDay = g.NextExtinctionDay() - 1;
            Assert.AreEqual(1, g.DaysToExtinction());
            var notes = g.PlannedNotifications(sim.wall, sim.local);
            var ext = Find(notes, "extinction");
            Assert.IsNotNull(ext);
            Assert.AreEqual(sim.local.Date.AddDays(1).AddHours(9), LocalOf(ext, sim));
            StringAssert.Contains(g.NextExtinction().name, ext.body);
            Assert.IsNull(Find(notes, "daily"), "one nudge for tomorrow morning is enough");
            // With that switch off, the ordinary reminder is back.
            g.S.settings.notifyExtinction = false;
            notes = g.PlannedNotifications(sim.wall, sim.local);
            Assert.IsNull(Find(notes, "extinction")); Assert.IsNotNull(Find(notes, "daily"));
            g.S.settings.notifyExtinction = true;
            // Due now and not yet fought: one reminder in four hours (after quiet hours, if that is at night).
            g.S.day.survivalDay = g.NextExtinctionDay();
            Assert.IsTrue(g.ExtinctionDue());
            ext = Find(g.PlannedNotifications(sim.wall, sim.local), "extinction");
            Assert.AreEqual(sim.local.AddHours(4), LocalOf(ext, sim));
            DateTime evening = sim.local.Date.AddHours(20);
            ext = Find(g.PlannedNotifications(sim.wall, evening), "extinction");
            Assert.AreEqual(evening.Date.AddDays(1).AddHours(8), evening.AddMilliseconds(ext.fireUtcMs - sim.wall), "pushed to the end of quiet hours");
            // Not during the tutorial.
            var raw = new Sim(12); raw.Tick();
            raw.S.day.survivalDay = raw.g.NextExtinctionDay();
            Assert.IsNull(Find(raw.g.PlannedNotifications(raw.wall, raw.local), "extinction"));
        }

        [Test]
        public void ARealFacility_AlwaysGetsASensiblePlan()
        {
            foreach (uint seed in new uint[] { 4242, 77 })
            {
                var bot = TestKit.MidGame(seed);
                var g = bot.g;
                for (int i = 0; i < 12; i++)
                {
                    bot.Play(7, 15);
                    foreach (int hour in new[] { 3, 9, 14, 21, 23 })
                    {
                        DateTime local = bot.local.Date.AddHours(hour).AddMinutes(11);
                        var notes = g.PlannedNotifications(bot.wall, local);
                        CheckBasics(g, notes, bot.wall, local);
                        if (g.ActiveExpeditions() > 0 && g.S.settings.notifyExpeditions)
                        {
                            long lastEnd = 0; foreach (var e in g.S.expeditions) if (e.state == "out") lastEnd = Math.Max(lastEnd, e.end);
                            if (lastEnd - g.S.clock >= Game.NotifyMinLeadMs) Assert.IsNotNull(Find(notes, "expeditions"), "squads are out but no note is planned");
                        }
                    }
                    // The plan made from a reloaded save is the same plan.
                    var live = g.PlannedNotifications(bot.wall, bot.local);
                    var copy = TestKit.SaveAndReload(TestKit.AsSim(bot));
                    var loaded = copy.g.PlannedNotifications(bot.wall, bot.local);
                    Assert.AreEqual(live.Count, loaded.Count);
                    for (int k = 0; k < live.Count; k++) { Assert.AreEqual(live[k].id, loaded[k].id); Assert.AreEqual(live[k].fireUtcMs, loaded[k].fireUtcMs); Assert.AreEqual(live[k].body, loaded[k].body); }
                }
            }
        }
    }
}
