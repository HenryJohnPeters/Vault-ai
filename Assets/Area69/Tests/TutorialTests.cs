using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>The first session: the tutorial can be finished, skipped, interrupted and resumed.</summary>
    [TestFixture]
    public class TutorialTests
    {
        /// <summary>Plays one sitting until the tutorial is finished (or the time is up). Returns seconds played.</summary>
        static double PlayTutorial(SimBot bot, double maxSeconds, Action<int> onStep = null)
        {
            double t = 0; int last = bot.g.S.tutorial;
            bot.g.BeginSession();
            bot.Advance(1);
            while (!bot.g.TutorialDone && t < maxSeconds)
            {
                bot.Act(); bot.Advance(5); t += 5;
                if (bot.g.S.tutorial != last) { last = bot.g.S.tutorial; if (onStep != null) onStep(last); }
            }
            return t;
        }

        [TestCase(1u, "standard")]
        [TestCase(7u, "standard")]
        [TestCase(42u, "standard")]
        [TestCase(1234u, "standard")]
        [TestCase(99999u, "standard")]
        [TestCase(31337u, "hardcore")]
        [TestCase(2026u, "hardcore")]
        public void ABot_FinishesTheTutorial_InItsFirstSession(uint seed, string mode)
        {
            var bot = new SimBot(seed, mode);
            var g = bot.g;
            Assert.IsFalse(g.TutorialDone);
            Assert.AreEqual("intro", g.TutorialStep.id);
            var reached = new List<int>();
            double seconds = PlayTutorial(bot, 15 * 60, step =>
            {
                reached.Add(step);
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)), "after tutorial step " + step);
                Assert.AreEqual(0, g.S.incidents.Count, "an incident interrupted the tutorial");
                Assert.IsFalse(g.CanShowInterstitial(), "an advert during the tutorial");
            });
            Assert.IsTrue(g.TutorialDone, "seed " + seed + ": stuck on '" + (g.TutorialStep != null ? g.TutorialStep.id : "?") + "' after " + seconds + " s. " + bot.Summary());
            Assert.LessOrEqual(seconds, 15 * 60, "the tutorial should fit comfortably in one sitting");
            Assert.AreEqual(1, g.S.monet.sessions, "one session");
            Assert.AreEqual(1, g.S.day.survivalDay);
            for (int i = 1; i < reached.Count; i++) Assert.Greater(reached[i], reached[i - 1], "the tutorial went backwards");
            Assert.AreEqual(Tutorial.Steps.Count, reached[reached.Count - 1]);
            Assert.IsNull(g.TutorialStep);
            // What the tutorial teaches has actually happened.
            Assert.AreNotEqual("damaged", g.RoomOfDef("reactor").state);
            Assert.IsNotNull(g.RoomOfDef("genelab")); Assert.IsNotNull(g.RoomOfDef("contain")); Assert.IsNotNull(g.RoomOfDef("exphq"));
            Assert.GreaterOrEqual(g.S.aliens.Count, 1, "the goblin was caught");
            Assert.GreaterOrEqual(g.Stat("mutations"), 1); Assert.GreaterOrEqual(g.Stat("exp.sent"), 1); Assert.GreaterOrEqual(g.Stat("exp.claimed"), 1);
            Assert.IsFalse(g.S.runOver);
            // The tutorial expedition is a real one, so somebody may come back bruised (twice as long in Hardcore),
            // but never with the kind of injury that would cripple a four-person facility.
            foreach (var h in g.S.humans) Assert.LessOrEqual(h.injuredUntil, g.S.clock + 60 * 60000L, h.name + " was badly hurt during the tutorial");
            Assert.IsFalse(g.S.records.assisted);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            // And the game carries on from there.
            bot.Play(10);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void TheSteps_AreWellFormed()
        {
            var ids = new HashSet<string>();
            Assert.Greater(Tutorial.Steps.Count, 8);
            foreach (var s in Tutorial.Steps)
            {
                Assert.IsTrue(ids.Add(s.id), "duplicate step " + s.id);
                Assert.IsFalse(string.IsNullOrEmpty(s.title) || string.IsNullOrEmpty(s.text) || string.IsNullOrEmpty(s.goal), s.id);
                Assert.AreEqual("", TestKit.Unfilled(s.text), s.id); Assert.AreEqual("", TestKit.Unfilled(s.title)); Assert.AreEqual("", TestKit.Unfilled(s.goal));
                string t = s.target;
                bool known = t == "ack" || t == "dig" || t == "battle" || t == "mutate" || t == "reveal" || t == "expedition" || t == "claim" || t.StartsWith("room:") || t.StartsWith("build:");
                Assert.IsTrue(known, s.id + " points the player at '" + t + "', which the UI cannot highlight");
                if (t.StartsWith("room:")) Assert.IsNotNull(RoomData.Get(t.Substring(5)), s.id);
                if (t.StartsWith("build:"))
                {
                    var def = RoomData.Get(t.Substring(6));
                    Assert.IsNotNull(def, s.id);
                    Assert.LessOrEqual(def.cmd, 1, s.id + " asks for a room that needs a bigger Command Centre");
                    Assert.IsTrue(string.IsNullOrEmpty(def.unlock), s.id + " asks for a room that needs research");
                }
                foreach (var kv in s.reward) { Assert.IsNotNull(RoomData.Res(kv.Key), s.id + " pays in unknown resource " + kv.Key); Assert.Greater(kv.Value, 0); }
            }
            Assert.AreEqual("ack", Tutorial.Steps[0].target);
        }

        [Test]
        public void Acknowledging_OnlyAdvancesStepsThatAskForIt()
        {
            var sim = new Sim(5);
            var g = sim.g;
            sim.Tick();
            Assert.AreEqual("intro", g.TutorialStep.id);
            sim.Run(120, 5);
            Assert.AreEqual("intro", g.TutorialStep.id, "an 'OK' step waits for the player however long it takes");
            g.AckTutorial();
            Assert.AreEqual("repair", g.TutorialStep.id);
            int step = g.S.tutorial; string before = TestKit.Json(g.S);
            for (int i = 0; i < 5; i++) g.AckTutorial();
            Assert.AreEqual(step, g.S.tutorial, "'OK' skipped a step that needs doing");
            Assert.AreEqual(before, TestKit.Json(g.S));
            g.SkipTutorial();
            before = TestKit.Json(g.S);
            g.AckTutorial();
            Assert.AreEqual(before, TestKit.Json(g.S), "acknowledging after the end does nothing");
        }

        [Test]
        public void StepRewards_ArePaidOnce_WhetherPlayedOrSkipped()
        {
            // Skipping at any point pays exactly the rewards not yet received.
            for (int at = 0; at <= Tutorial.Steps.Count; at++)
            {
                var bot = new SimBot(11);
                var g = bot.g;
                bot.g.BeginSession(); bot.Advance(1);
                double t = 0;
                while (g.S.tutorial < at && t < 900) { bot.Act(); bot.Advance(5); t += 5; }
                Assert.GreaterOrEqual(g.S.tutorial, at, "the bot could not reach step " + at);
                var expect = new Dictionary<string, double>();
                for (int i = g.S.tutorial; i < Tutorial.Steps.Count; i++) foreach (var kv in Tutorial.Steps[i].reward) { double v; expect.TryGetValue(kv.Key, out v); expect[kv.Key] = v + kv.Value; }
                var before = new Dictionary<string, double>(g.S.res);
                g.SkipTutorial();
                Assert.IsTrue(g.TutorialDone);
                foreach (var r in RoomData.Resources)
                {
                    double was; before.TryGetValue(r.id, out was); double add; expect.TryGetValue(r.id, out add);
                    Assert.AreEqual(Math.Min(was + add, Math.Max(was, g.Cap(r.id) * Balance.Cur.overflowCap)), g.Res(r.id), 1e-6, "skipping at step " + at + ": " + r.id);
                }
                var after = new Dictionary<string, double>(g.S.res);
                g.SkipTutorial();
                foreach (var kv in after) Assert.AreEqual(kv.Value, g.Res(kv.Key), 1e-9, "skipping twice paid twice");
                // The lights are on, or the repair already under way finishes on its own shortly.
                var reactor = g.RoomOfDef("reactor");
                if (reactor.state == "damaged")
                {
                    bool repairing = false;
                    foreach (var j in g.S.jobs) if (j.kind == "repair" && j.room == reactor.id) repairing = true;
                    Assert.IsTrue(repairing, "skipping at step " + at + " leaves the lights off with nobody mending them");
                    bot.Advance(600);
                }
                Assert.AreNotEqual("damaged", g.RoomOfDef("reactor").state, "skipping at step " + at + " leaves the lights off");
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)), "skipped at step " + at);
            }
        }

        [TestCase(21u, "standard")]
        [TestCase(22u, "standard")]
        [TestCase(23u, "hardcore")]
        public void ASkippedTutorial_LeavesAPlayableGame(uint seed, string mode)
        {
            var bot = new SimBot(seed, mode);
            var g = bot.g;
            bot.Advance(1);
            g.SkipTutorial();
            Assert.IsTrue(g.TutorialDone);
            int rooms = g.S.facility.rooms.Count;
            bool canHunt = false;
            for (int day = 0; day < 3; day++)
            {
                bot.PlayDay(2, 8);
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)), "day " + (day + 1));
                var squad = g.BestSquad(2);
                foreach (var loc in WorldData.Locations)
                    if (g.LocUnlocked(loc) && g.PlanExpedition(loc.id, squad, 0, "specimens", "balanced").blocker == null) canHunt = true;
                foreach (var e in g.S.expeditions) if (e.objective == "specimens") canHunt = true;      // or one is already out
            }
            Assert.Greater(g.S.facility.rooms.Count, rooms, "nothing could be built after skipping. " + bot.Summary());
            Assert.IsNotNull(g.RoomOfDef("genelab"), "the bot never managed a Genetics Laboratory. " + bot.Summary());
            Assert.Greater(g.Stat("exp.sent"), 0, "no expedition could be sent after skipping. " + bot.Summary());
            // Skipping forgoes the tutorial's free goblin, so the first specimen has to be hunted for: that takes
            // luck, so only check that the way to one is open (containment exists and a hunt can be planned).
            Assert.IsNotNull(g.RoomOfDef("contain"), "the bot never managed a containment cell. " + bot.Summary());
            if (g.S.aliens.Count + g.Stat("captures") == 0)
                Assert.IsTrue(canHunt, "no specimen and never a way to go looking for one after skipping. " + bot.Summary());
            Assert.GreaterOrEqual(g.S.day.survivalDay, 4);
            Assert.IsFalse(g.S.runOver);
        }

        [Test]
        public void TheTutorial_SurvivesBeingInterrupted()
        {
            // Quit and reload at every step; go away for days in the middle; it still finishes.
            var bot = new SimBot(31);
            int reloads = 0; double played = 0;
            for (int guard = 0; guard < 400 && !bot.g.TutorialDone; guard++)
            {
                int step = bot.g.S.tutorial;
                bot.Act(); bot.Advance(5); played += 5;
                if (bot.g.S.tutorial == step) continue;
                var copy = TestKit.SaveAndReload(TestKit.AsSim(bot));
                Assert.AreEqual(bot.g.S.tutorial, copy.S.tutorial, "the tutorial step was not saved");
                bot = new SimBot(copy.g, copy.wall, copy.local);
                reloads++;
                if (reloads == 4) bot.Away(60);            // two and a half days away, mid-lesson
                if (reloads == 7) bot.Advance(-7200);      // and a clock that jumps backwards
                bot.g.BeginSession();
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(bot.g)), "after reload " + reloads);
            }
            Assert.IsTrue(bot.g.TutorialDone, "stuck on '" + (bot.g.TutorialStep != null ? bot.g.TutorialStep.id : "?") + "' after " + reloads + " reloads. " + bot.Summary());
            Assert.Greater(reloads, 8);
            Assert.Less(played, 25 * 60);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(bot.g)));
        }

        [Test]
        public void LosingToTheGoblin_CostsNothing_AndItCanBeTriedAgain()
        {
            var bot = new SimBot(41);
            var g = bot.g;
            bot.g.BeginSession(); bot.Advance(1);
            double t = 0;
            while (g.TutorialStep != null && g.TutorialStep.id != "capture" && t < 900)
            {
                // Stop the bot one action short of the fight.
                if (Tutorial.Steps[g.S.tutorial].id == "contain" && g.RoomOfDef("contain") != null && g.RoomOfDef("contain").state == "active") break;
                bot.Act(); bot.Advance(5); t += 5;
            }
            bot.Advance(5);
            Assert.AreEqual("capture", g.TutorialStep.id, "could not reach the goblin. " + bot.Summary());
            Assert.AreEqual(0, g.S.aliens.Count);
            var squad = g.BestSquad(2);
            var res = new Dictionary<string, double>(g.S.res);
            var b = g.StartBattle("tutorial", "", squad);
            Assert.IsNotNull(b);
            Assert.AreEqual(1, b.Side(1).Count); Assert.AreEqual("The Wi-Fi Goblin", b.Side(1)[0].name);
            foreach (var u in b.units) if (u.side == 0) { u.maxHp = 1; u.hp = 1; u.atk = 0.01f; } else u.atk = 999;
            b.Run(true);
            var o = g.FinishBattle();
            Assert.IsFalse(o.won);
            Assert.AreEqual("It Got Away", o.headline);
            Assert.AreEqual(0, o.injured.Count, "the tutorial fight never injures anyone");
            foreach (string u in squad) Assert.IsTrue(g.UnitReady(u), g.UnitName(u) + " cannot fight again after losing the tutorial battle");
            foreach (var kv in res) Assert.GreaterOrEqual(g.Res(kv.Key), kv.Value - 1e-6, "losing to the goblin cost " + kv.Key);
            Assert.AreEqual("capture", g.TutorialStep.id);
            Assert.AreEqual(0, g.S.aliens.Count);
            // Second attempt.
            b = g.StartBattle("tutorial", "", squad);
            Assert.IsNotNull(b, "no second attempt was allowed");
            foreach (var u in b.units) if (u.side == 1) { u.maxHp = 1; u.hp = 1; }
            b.Run(true);
            o = g.FinishBattle();
            Assert.IsTrue(o.won); Assert.AreEqual("Specimen Captured", o.headline);
            Assert.AreEqual(1, g.S.aliens.Count); Assert.AreEqual("goblin", g.S.aliens[0].species);
            Assert.AreEqual(g.S.aliens[0].id, o.capturedAlienId);
            Assert.AreNotEqual("capture", g.TutorialStep.id, "catching the goblin completes the step");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SkippingDuringTheGoblinFight_LeavesExactlyOneGoblin(bool win)
        {
            // Regression: skipping the orientation while the goblin fight was pending owed the goblin (it moved straight
            // into the cell), and winning the fight afterwards caught a second one.
            var bot = new SimBot(41);
            var g = bot.g;
            bot.g.BeginSession(); bot.Advance(1);
            double t = 0;
            while (g.TutorialStep != null && g.TutorialStep.id != "capture" && t < 900)
            {
                if (Tutorial.Steps[g.S.tutorial].id == "contain" && g.RoomOfDef("contain") != null && g.RoomOfDef("contain").state == "active") break;
                bot.Act(); bot.Advance(5); t += 5;
            }
            bot.Advance(5);
            Assert.AreEqual("capture", g.TutorialStep.id, "could not reach the goblin. " + bot.Summary());
            var b = g.StartBattle("tutorial", "", g.BestSquad(2));
            Assert.IsNotNull(b);
            g.SkipTutorial();
            Assert.IsTrue(g.TutorialDone);
            if (win) { foreach (var u in b.units) if (u.side == 1) { u.maxHp = 1; u.hp = 1; } }
            else { foreach (var u in b.units) if (u.side == 0) { u.maxHp = 1; u.hp = 1; u.atk = 0.01f; } else u.atk = 999; }
            b.Run(true);
            var o = g.FinishBattle();
            Assert.AreEqual(win, o.won);
            bot.Advance(5);
            Assert.AreEqual(1, g.S.aliens.Count, "one goblin, whichever way the fight went");
            Assert.AreEqual("goblin", g.S.aliens[0].species);
            Assert.AreEqual(0, g.ArrivalsWaiting);
            Assert.AreEqual(1, g.Stat("captures"), 1e-9);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void DuringTheTutorial_TimersAreShort_AndNothingNastyHappens()
        {
            var raw = new Sim(51);
            var g = raw.g;
            raw.Tick();
            float scaleDuring = g.TimeScale();
            Assert.Less(scaleDuring, 0.5f, "tutorial timers should be much shorter than normal ones");
            // Left alone for a fortnight mid-tutorial: no incidents, no Extinction Event, nothing lost.
            // (One absence, so one survival day. Opening the game on ten separate days without ever finishing the
            // tutorial is a different matter: see the report's design questions.)
            int humans = g.S.humans.Count;
            raw.Jump(14 * 86400);
            Assert.AreEqual(0, g.S.incidents.Count, "incidents fired before the tutorial was finished");
            Assert.AreEqual(humans, g.S.humans.Count);
            Assert.IsFalse(g.TutorialDone);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            foreach (var kv in g.S.res) Assert.GreaterOrEqual(kv.Value, 0, kv.Key);
            Assert.LessOrEqual(g.S.day.survivalDay, 2);
            // The tutorial can still be completed afterwards.
            var bot = new SimBot(g, raw.wall, raw.local);
            double t = PlayTutorial(bot, 20 * 60);
            Assert.IsTrue(g.TutorialDone, "after two weeks away the tutorial could not be finished: stuck on '" + (g.TutorialStep != null ? g.TutorialStep.id : "?") + "'. " + bot.Summary());
            Assert.Greater(g.TimeScale(), scaleDuring, "normal timers resume once the tutorial is over");
            Assert.Greater(t, 0);
        }
    }
}
