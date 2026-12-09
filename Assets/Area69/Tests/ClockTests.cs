using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>
    /// Time: device-clock abuse, calendar days, offline catch-up and its cap. The device clock is the only
    /// clock an offline game has, so these are local guards, not anti-cheat (see docs/SAVES.md).
    /// </summary>
    [TestFixture]
    public class ClockTests
    {
        const double Hour = 3600, Day = 86400;

        static Dictionary<string, double> Snapshot(Game g) { return new Dictionary<string, double>(g.S.res); }

        // ------------------------------------------------------------------ winding the clock back

        [Test]
        public void WindingBack_NeverRewindsTheGameClock_OrGrantsTime()
        {
            var sim = TestKit.Open(11);
            sim.Run(600);
            long clock = sim.S.clock; int day = sim.S.day.survivalDay; long played = sim.S.playedMs;
            var res = Snapshot(sim.g);
            string before = TestKit.Json(sim.S);

            sim.Jump(-6 * Hour);

            Assert.AreEqual(clock, sim.S.clock, "the game clock moved");
            Assert.AreEqual(day, sim.S.day.survivalDay);
            Assert.AreEqual(played, sim.S.playedMs);
            Assert.AreEqual(1, sim.S.clockRollbacks);
            Assert.IsNull(sim.S.away, "a rollback is not an absence");
            foreach (var kv in res) Assert.AreEqual(kv.Value, sim.S.res[kv.Key], 1e-9, kv.Key);
            Assert.AreEqual(sim.wall, sim.S.lastWallUtc, "the new (earlier) time becomes the reference, so play continues from it");
            // Apart from the bookkeeping, nothing in the save changed at all.
            sim.S.clockRollbacks = 0; sim.S.lastWallUtc += (long)(6 * Hour * 1000);
            Assert.AreEqual(before, TestKit.Json(sim.S), TestKit.Diff(before, TestKit.Json(sim.S)));
        }

        [Test]
        public void WindingBack_AcrossMidnight_DoesNotChangeTheDay_AndReturningGrantsNoExtraDay()
        {
            var sim = TestKit.Open(12);
            sim.Jump(Day);                                   // 2 January: day 2
            Assert.AreEqual(2, sim.S.day.survivalDay);
            int key = sim.S.day.maxDateKeySeen;
            int objectivesKey = sim.S.daily.dateKey;

            sim.Jump(-3 * Day);                              // back to 30 December
            Assert.AreEqual(2, sim.S.day.survivalDay);
            Assert.AreEqual(key, sim.S.day.maxDateKeySeen);
            Assert.AreEqual(objectivesKey, sim.S.daily.dateKey, "yesterday's date must not re-issue the daily objectives");

            sim.Jump(3 * Day);                               // forward again to 2 January: already counted
            Assert.AreEqual(2, sim.S.day.survivalDay);
            sim.Jump(Day);                                   // a genuinely new date
            Assert.AreEqual(3, sim.S.day.survivalDay);
        }

        [Test]
        public void RepeatedBackAndForth_OverTheSameDates_AdvancesTheDayOnce()
        {
            var sim = TestKit.Open(13);
            for (int i = 0; i < 12; i++) { sim.Jump(Day); sim.Jump(-Day); }
            Assert.AreEqual(2, sim.S.day.survivalDay);
            Assert.AreEqual(12, sim.S.clockRollbacks);
        }

        [Test]
        public void SmallBackwardsCorrections_AreIgnoredQuietly()
        {
            var sim = TestKit.Open(14);
            sim.Run(120);
            long clock = sim.S.clock;
            sim.Jump(-30);                                   // an NTP correction, a time-zone wobble
            Assert.AreEqual(0, sim.S.clockRollbacks);
            Assert.AreEqual(clock, sim.S.clock);
            sim.Jump(-121);
            Assert.AreEqual(1, sim.S.clockRollbacks);
            Assert.AreEqual(clock, sim.S.clock);
        }

        [Test]
        public void CalendarReward_CannotBeFarmedByReplayingADate()
        {
            var sim = TestKit.Open(15);
            Assert.IsTrue(sim.g.CalendarAvailable());
            Assert.IsNotNull(sim.g.ClaimCalendar());
            Assert.IsFalse(sim.g.CalendarAvailable());
            sim.Jump(-Day);
            Assert.IsFalse(sim.g.CalendarAvailable(), "an earlier date must not offer the reward again");
            Assert.IsNull(sim.g.ClaimCalendar());
            sim.Jump(Day);
            Assert.IsFalse(sim.g.CalendarAvailable(), "the same date again must not offer the reward again");
            sim.Jump(Day);
            Assert.IsTrue(sim.g.CalendarAvailable());
        }

        // ------------------------------------------------------------------ winding the clock forward

        [Test]
        public void JumpingForwardAYear_IsClamped_AndTheFacilitySurvives()
        {
            var sim = TestKit.Open(21);
            sim.Run(300);
            long clock = sim.S.clock; int day = sim.S.day.survivalDay; int pop = sim.S.humans.Count; int rooms = sim.S.facility.rooms.Count;

            sim.Jump(365 * Day);

            long maxJump = (long)(Balance.Cur.maxJumpDays * 86400000.0);
            Assert.AreEqual(clock + maxJump, sim.S.clock, "a single jump is clamped to maxJumpDays");
            Assert.AreEqual(day + 1, sim.S.day.survivalDay, "one new calendar date, one survival day");
            Assert.GreaterOrEqual(sim.S.humans.Count, pop);
            Assert.AreEqual(rooms, sim.S.facility.rooms.Count);
            Assert.IsNotNull(sim.S.away);
            Assert.IsTrue(sim.S.away.capped);
            foreach (var r in RoomData.Resources)
                Assert.LessOrEqual(sim.g.Res(r.id), sim.g.Cap(r.id) * Balance.Cur.overflowCap + 1e-6, r.id + " overflowed");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(sim.g)));
        }

        [Test]
        public void ForwardJump_ProducesNoMoreThanTheOfflineCap()
        {
            // Same facility, away for exactly the cap and away for a year: identical stores.
            var a = TestKit.Open(22); var b = TestKit.Open(22);
            double capH = a.g.OfflineCapHours();
            a.Jump(capH * Hour); b.Jump(365 * Day);
            foreach (var r in RoomData.Resources)
                Assert.AreEqual(a.g.Res(r.id), b.g.Res(r.id), 1e-6, r.id);
            Assert.IsFalse(a.S.away.capped);
            Assert.IsTrue(b.S.away.capped);
        }

        // ------------------------------------------------------------------ calendar days

        [Test]
        public void ReopeningOnTheSameDate_DoesNotAdvanceTheDay()
        {
            var sim = TestKit.Open(31);
            for (int i = 0; i < 6; i++) { sim.Jump(2 * Hour); sim.Run(60); }     // 09:00 → about 21:06, same date
            Assert.AreEqual(1, sim.S.day.survivalDay);
            Assert.AreEqual(Fmt.DateKey(Sim.StartLocal), sim.S.day.lastAdvanceKey);
        }

        [Test]
        public void ANewDate_AdvancesExactlyOneDay_EvenAfterTenDaysAway()
        {
            var sim = TestKit.Open(32);
            sim.Jump(10 * Day);
            Assert.AreEqual(2, sim.S.day.survivalDay);
            sim.Run(120);
            sim.Jump(3 * Hour);
            Assert.AreEqual(2, sim.S.day.survivalDay, "still the same date");
        }

        [Test]
        public void PlayingThroughMidnight_AdvancesOneDay()
        {
            var sim = TestKit.Open(33);
            sim.Jump(14.9 * Hour);                           // 23:54
            Assert.AreEqual(1, sim.S.day.survivalDay);
            sim.Run(600, 5);                                 // through midnight in the foreground
            Assert.AreEqual(2, sim.S.day.survivalDay);
            Assert.AreEqual(1.0, sim.g.Stat("days"), 1e-9);
        }

        [Test]
        public void EachDistinctDateOpened_IsOneSurvivalDay()
        {
            var sim = TestKit.Open(34);
            int[] gaps = { 1, 1, 3, 1, 7, 2 };
            for (int i = 0; i < gaps.Length; i++)
            {
                sim.Jump(gaps[i] * Day);
                Assert.AreEqual(2 + i, sim.S.day.survivalDay, "after opening on date " + (i + 1));
            }
        }

        [Test]
        public void ANewDate_IssuesFreshDailyObjectives_AndResetsAdCounters()
        {
            var sim = TestKit.Open(35);
            int key = sim.S.daily.dateKey;
            Assert.AreEqual(Fmt.DateKey(sim.local), key);
            Assert.AreEqual(3, sim.S.daily.objectives.Count);
            sim.S.monet.rewardedToday = 5; sim.S.monet.interstitialsToday = 3;
            sim.Jump(Day);
            Assert.AreEqual(Fmt.DateKey(sim.local), sim.S.daily.dateKey);
            Assert.AreNotEqual(key, sim.S.daily.dateKey);
            Assert.AreEqual(0, sim.S.monet.rewardedToday);
            Assert.AreEqual(0, sim.S.monet.interstitialsToday);
            foreach (var o in sim.S.daily.objectives) Assert.IsFalse(o.claimed);
        }

        [Test]
        public void TheExtinctionEvent_NeverArrivesEarlyBecauseOfALongAbsence()
        {
            var sim = TestKit.Open(36);
            sim.Jump(40 * Day);
            Assert.AreEqual(2, sim.S.day.survivalDay);
            Assert.IsFalse(sim.g.ExtinctionDue());
            Assert.AreEqual(5, sim.g.DaysToExtinction());
        }

        // ------------------------------------------------------------------ offline catch-up

        [Test]
        public void EightHoursAway_IsCreditedInFull_AHundredHoursIsCapped()
        {
            var a = TestKit.Open(41); var b = TestKit.Open(41); var c = TestKit.Open(41);
            double capH = a.g.OfflineCapHours();
            Assert.AreEqual(Balance.Cur.offlineCapHours, capH, 1e-6, "a fresh facility has no cap extensions");
            Assert.Greater(capH, 8);
            // Room to store everything, so storage is not what limits the comparison.
            foreach (var s in new[] { a, b, c }) { s.S.res["food"] = 50; s.S.res["water"] = 50; }

            a.Jump(8 * Hour); b.Jump(capH * Hour); c.Jump(100 * Hour);

            double wa = a.g.Stat("produced.food"), wb = b.g.Stat("produced.food"), wc = c.g.Stat("produced.food");
            Assert.Greater(wa, 0);
            Assert.AreEqual(8.0 / capH, wa / wb, 0.02, "8 h should yield 8/cap of a full cap's production");
            Assert.AreEqual(wb, wc, 1e-6, "production beyond the cap must not be credited");
            Assert.IsFalse(a.S.away.capped);
            Assert.IsTrue(c.S.away.capped);
            Assert.AreEqual(8 * 3600, a.S.away.seconds);
            Assert.AreEqual(100 * 3600, c.S.away.seconds);
            // The game clock itself always covers the whole absence: timers are not capped.
            Assert.AreEqual(a.S.clock + 92 * 3600000L, c.S.clock);
        }

        [Test]
        public void Timers_KeepRunningPastTheProductionCap()
        {
            var sim = TestKit.RichWorld(42);
            var g = sim.g;
            ResearchDef pick = null;
            g.S.research.done.Clear(); g.Touch();
            foreach (var r in ResearchData.All) if (g.ResearchBlocker(r) == null) { pick = r; break; }
            Assert.IsNotNull(pick, "something must be researchable in an unlocked facility");
            Assert.IsTrue(g.StartResearch(pick.id));
            var job = g.S.jobs.Find(j => j.kind == "research");
            Assert.IsNotNull(job);
            // Stretch the project so it finishes long after the production cap has been reached.
            job.end = g.S.clock + 50 * 3600000L;
            sim.Jump(49 * Hour);
            Assert.IsFalse(g.Researched(pick.id));
            sim.Jump(2 * Hour);
            Assert.IsTrue(g.Researched(pick.id), "a 50-hour project must be finished after 51 hours away");
        }

        [Test]
        public void ShortGaps_AreForegroundPlay_NotAnAbsence()
        {
            var sim = TestKit.Open(43);
            sim.Jump(299);
            Assert.IsNull(sim.S.away);
            long played = sim.S.playedMs;
            sim.Jump(300);
            Assert.IsNotNull(sim.S.away);
            Assert.AreEqual(300, sim.S.away.seconds);
            Assert.AreEqual(played, sim.S.playedMs, "time away is not play time");
            sim.g.DismissAway();
            Assert.IsNull(sim.S.away);
        }

        [Test]
        public void SteppingInSmallTicks_AndInOneJump_ProduceTheSameStores()
        {
            // 4 minutes: below the "away" threshold, so both paths are foreground simulation.
            var a = TestKit.Open(44); var b = TestKit.Open(44);
            double f0 = a.g.Res("food");
            a.Run(240, 1); b.Run(240, 60);
            Assert.AreEqual(a.S.clock, b.S.clock);
            Assert.AreEqual(a.g.Res("food") - f0, b.g.Res("food") - f0, 0.02 * Math.Max(1, Math.Abs(a.g.Res("food") - f0)) + 0.05);
            Assert.AreEqual(a.g.Res("water"), b.g.Res("water"), 0.5);
        }

        [Test]
        public void ZeroAndRepeatedTicks_ChangeNothing()
        {
            var sim = TestKit.Open(45);
            sim.Run(60);
            string before = TestKit.Json(sim.S);
            for (int i = 0; i < 50; i++) sim.Tick();
            Assert.AreEqual(before, TestKit.Json(sim.S), TestKit.Diff(before, TestKit.Json(sim.S)));
        }

        // ------------------------------------------------------------------ long absences

        [TestCase(4242u, 3.0)]
        [TestCase(4242u, 30.0)]
        [TestCase(4242u, 400.0)]
        [TestCase(77u, 12.0)]
        public void AfterALongAbsence_TheFacilityIsStillThere(uint seed, double daysAway)
        {
            var bot = TestKit.MidGame(seed, 4);
            var g = bot.g;
            int pop = g.S.humans.Count, rooms = g.S.facility.rooms.Count, aliens = g.S.aliens.Count, robots = g.S.robots.Count;
            var alienIds = new List<int>(); foreach (var a in g.S.aliens) alienIds.Add(a.id);
            var roomIds = new List<int>(); foreach (var r in g.S.facility.rooms) roomIds.Add(r.id);
            int pendingBefore = g.PendingIncidentCount();
            int day = g.S.day.survivalDay;
            Assert.Greater(pop, 0);

            bot.Away(daysAway * 24);

            Assert.GreaterOrEqual(g.S.humans.Count, pop, "nobody may vanish while the Director is away");
            Assert.Greater(g.S.humans.Count, 0);
            Assert.AreEqual(rooms, g.S.facility.rooms.Count, "rooms intact");
            foreach (int id in roomIds) Assert.IsNotNull(g.RoomById(id));
            Assert.GreaterOrEqual(g.S.aliens.Count, aliens);
            foreach (int id in alienIds) Assert.IsNotNull(g.AlienById(id), "specimen " + id + " was removed while away");
            Assert.GreaterOrEqual(g.S.robots.Count, robots);
            Assert.IsNotNull(g.S.away);
            Assert.LessOrEqual(g.S.away.incidents, Balance.Cur.maxOfflineIncidents);
            Assert.LessOrEqual(g.PendingIncidentCount(), Math.Max(pendingBefore, 0) + Balance.Cur.maxOfflineIncidents);
            Assert.AreEqual(day + 1, g.S.day.survivalDay);
            Assert.IsFalse(g.S.runOver);
            Assert.IsNull(g.S.battle, "no battle may start by itself while away");
            foreach (var h in g.S.humans) Assert.Greater(h.hp, 0, h.name + " died while away");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));

            // …and it is playable afterwards.
            g.DismissAway();
            bot.Play(5);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void AfterALongAbsence_InHardcore_TheRunIsNotLostOffline()
        {
            var bot = TestKit.MidGame(909, 3, "hardcore");
            bot.Away(24 * 45);
            Assert.IsFalse(bot.g.S.runOver, "hardcore runs end in battle, never in the background");
            Assert.Greater(bot.g.S.humans.Count, 0);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(bot.g)));
        }

        [Test]
        public void OfflineIncidents_AreCappedPerAbsence_AndInTotal()
        {
            var bot = TestKit.MidGame(4242, 4);
            var g = bot.g;
            for (int i = 0; i < 12; i++)
            {
                int before = g.S.incidents.Count;
                bot.Away(26);
                Assert.LessOrEqual(g.S.away.incidents, Balance.Cur.maxOfflineIncidents);
                Assert.LessOrEqual(g.S.incidents.Count - before, Balance.Cur.maxOfflineIncidents);
                Assert.LessOrEqual(g.PendingIncidentCount(), Balance.Cur.maxPendingIncidents);
            }
        }

        [Test]
        public void TheAwayReport_AddsUp()
        {
            var bot = TestKit.MidGame(4242, 4);
            var g = bot.g;
            var before = Snapshot(g);
            bot.Away(6);
            var rep = g.S.away;
            Assert.IsNotNull(rep);
            Assert.AreEqual(6 * 3600, rep.seconds);
            Assert.IsNotEmpty(rep.daveLine);
            Assert.AreEqual("", TestKit.Unfilled(rep.daveLine));
            foreach (var kv in rep.produced)
            {
                double b; before.TryGetValue(kv.Key, out b);
                // Incidents resolved on return may move stores after the snapshot the report is built from.
                Assert.AreEqual(Math.Round(g.Res(kv.Key) - b), kv.Value, Math.Max(2, Math.Abs(kv.Value) * 0.5), kv.Key);
            }
            foreach (string line in rep.lines) { Assert.IsNotEmpty(line); Assert.AreEqual("", TestKit.Unfilled(line)); }
        }

        [Test]
        public void TheGameClock_IsMonotonic_UnderRandomClockAbuse()
        {
            var bot = TestKit.MidGame(4242, 4);
            var g = bot.g;
            var rng = new Rng(999);
            long last = g.S.clock; int day = g.S.day.survivalDay;
            int maxKey = g.S.day.maxDateKeySeen;
            for (int i = 0; i < 300; i++)
            {
                double jump;
                switch (rng.Range(0, 6))
                {
                    case 0: jump = -rng.Range(1, 400) * Hour; break;
                    case 1: jump = rng.Range(1, 400) * Hour; break;
                    case 2: jump = -rng.Range(1, 600); break;
                    case 3: jump = rng.Range(1, 600); break;
                    case 4: jump = 0; break;
                    default: jump = rng.Range(-5, 6) * 365 * Day; break;
                }
                bot.wall += (long)(jump * 1000);
                try { bot.local = bot.local.AddSeconds(jump); } catch (ArgumentOutOfRangeException) { }
                g.Tick(bot.wall, bot.local);
                Assert.GreaterOrEqual(g.S.clock, last, "step " + i);
                Assert.GreaterOrEqual(g.S.day.survivalDay, day);
                Assert.LessOrEqual(g.S.day.survivalDay - day, 1, "one tick can add at most one day");
                Assert.GreaterOrEqual(g.S.day.maxDateKeySeen, maxKey);
                if (g.S.day.maxDateKeySeen == maxKey) Assert.AreEqual(day, g.S.day.survivalDay, "the day advanced without a new date (step " + i + ")");
                last = g.S.clock; day = g.S.day.survivalDay; maxKey = g.S.day.maxDateKeySeen;
                if (i % 25 == 0) bot.Act();
            }
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }
    }
}
