using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>Days, daily objectives, the login calendar, weekly events, trade, achievements, score, runs.</summary>
    [TestFixture]
    public class MetaTests
    {
        static Balance B { get { return Balance.Cur; } }
        const double Day = 86400;

        static Sim Quiet(Sim sim) { sim.S.cooldowns["incident"] = long.MaxValue / 2; return sim; }

        // ------------------------------------------------------------------ the day counter

        [Test]
        public void ASurvivalDay_PassesOncePerCalendarDayPlayed()
        {
            var sim = Quiet(TestKit.Open(1));
            var g = sim.g;
            Assert.AreEqual(1, g.S.day.survivalDay);
            sim.Run(3600, 60);
            Assert.AreEqual(1, g.S.day.survivalDay, "an hour later it is still today");
            sim.Jump(Day);
            Assert.AreEqual(2, g.S.day.survivalDay);
            sim.Jump(600); sim.Jump(600);
            Assert.AreEqual(2, g.S.day.survivalDay, "reopening on the same date changes nothing");
            sim.Jump(3 * Day);
            Assert.AreEqual(3, g.S.day.survivalDay, "three days away is still only one day survived");
            Assert.AreEqual(2, g.Stat("days"), 1e-9);
            // Midnight during play counts too.
            sim.Jump(13 * 3600 + 20 * 60);          // 10:20 -> 23:40, the same date
            int day = g.S.day.survivalDay;
            Assert.AreEqual(3, day);
            sim.Run(40 * 60, 30);                   // past midnight, in the foreground
            Assert.AreEqual(day + 1, g.S.day.survivalDay);
        }

        [Test]
        public void WindingTheClockBack_GainsNoDays_NoObjectives_NoCalendar()
        {
            var sim = Quiet(TestKit.Open(2));
            var g = sim.g;
            sim.Jump(Day);
            Assert.AreEqual(2, g.S.day.survivalDay);
            Assert.IsNotNull(g.ClaimCalendar());
            int key = g.S.daily.dateKey; int idx = g.S.daily.calendarIndex;
            var objectives = new List<Objective>(g.S.daily.objectives);
            // Yesterday again.
            sim.Jump(-Day);
            Assert.AreEqual(2, g.S.day.survivalDay);
            Assert.AreEqual(key, g.S.daily.dateKey, "going back in time does not deal new objectives");
            CollectionAssert.AreEqual(objectives, g.S.daily.objectives);
            Assert.IsFalse(g.CalendarAvailable());
            Assert.IsNull(g.ClaimCalendar());
            // Back to "today": nothing new either.
            sim.Jump(Day);
            Assert.AreEqual(2, g.S.day.survivalDay);
            Assert.AreEqual(key, g.S.daily.dateKey);
            Assert.IsFalse(g.CalendarAvailable(), "the calendar was already claimed for this date");
            Assert.AreEqual(idx, g.S.daily.calendarIndex);
            // Repeating the trick ten times gains nothing.
            for (int i = 0; i < 10; i++) { sim.Jump(-2 * Day); sim.Jump(2 * Day); }
            Assert.AreEqual(2, g.S.day.survivalDay);
            Assert.AreEqual(idx, g.S.daily.calendarIndex);
            // Tomorrow really is a new day.
            sim.Jump(Day);
            Assert.AreEqual(3, g.S.day.survivalDay);
            Assert.AreNotEqual(key, g.S.daily.dateKey);
            Assert.IsTrue(g.CalendarAvailable());
        }

        [Test]
        public void TheDailyReport_IsReadable_AndReturnsEachDay()
        {
            var sim = Quiet(TestKit.RichWorld(3));
            var g = sim.g;
            var r = g.BuildDailyReport();
            Assert.AreEqual(g.S.day.survivalDay, r.day);
            Assert.IsNotEmpty(r.headline); Assert.IsNotEmpty(r.daveLine); Assert.IsNotEmpty(r.extinctionName);
            Assert.AreEqual("", TestKit.Unfilled(r.daveLine));
            Assert.Greater(r.lines.Count, 2);
            foreach (string line in r.lines) { Assert.IsNotEmpty(line); Assert.AreEqual("", TestKit.Unfilled(line)); }
            Assert.AreEqual(g.DaysToExtinction(), r.daysToExtinction);
            g.DismissDailyReport();
            Assert.IsTrue(g.S.daily.reportSeen);
            sim.Jump(Day);
            Assert.IsFalse(g.S.daily.reportSeen, "a new day brings a new report");
            g.S.day.survivalDay = g.NextExtinctionDay();
            Assert.IsTrue(g.BuildDailyReport().lines.Exists(l => l.StartsWith("EXTINCTION EVENT IN PROGRESS")));
        }

        // ------------------------------------------------------------------ daily objectives

        [Test]
        public void DailyObjectives_AreThreeDifferentReachableThings()
        {
            var g = TestKit.RichWorld(4).g;
            g.S.day.survivalDay = 10;
            var seen = new HashSet<string>();
            for (int key = 20260101; key < 20260101 + 300; key++)
            {
                TestKit.Call(g, "NewDaily", key);
                Assert.AreEqual(3, g.S.daily.objectives.Count);
                var stats = new HashSet<string>();
                foreach (var o in g.S.daily.objectives)
                {
                    var def = MetaData.Objective(o.def);
                    Assert.IsNotNull(def, "unknown objective " + o.def);
                    Assert.IsTrue(stats.Add(def.stat), "two objectives about " + def.stat + " on the same day");
                    Assert.IsTrue(g.Meets(def.needs), def.id + " was dealt although '" + def.needs + "' is not met");
                    Assert.AreEqual(def.target, o.target); Assert.AreEqual(g.Stat(def.stat), o.baseline, 1e-9);
                    Assert.IsFalse(o.claimed);
                    Assert.AreEqual(0, g.ObjectiveProgress(o), 1e-9);
                    seen.Add(def.id);
                }
                Assert.That(g.S.daily.hotLocs.Count >= 1 && g.S.daily.hotLocs.Count <= 2);
                foreach (string loc in g.S.daily.hotLocs) Assert.IsTrue(g.LocUnlocked(WorldData.Loc(loc)), "a hot location the player cannot reach: " + loc);
                Assert.AreEqual(key, g.S.tradesDateKey);
            }
            foreach (var def in MetaData.Objectives) CollectionAssert.Contains(seen, def.id, def.id + " never comes up, even in a complete facility");

            // In a brand-new facility only things that can be done there are asked for.
            var fresh = TestKit.Open(5).g;
            for (int key = 20260101; key < 20260140; key++)
            {
                TestKit.Call(fresh, "NewDaily", key);
                Assert.AreEqual(3, fresh.S.daily.objectives.Count, "a new facility still gets three objectives");
                foreach (var o in fresh.S.daily.objectives) Assert.IsTrue(fresh.Meets(MetaData.Objective(o.def).needs), o.def);
            }
        }

        [Test]
        public void Objectives_PayOnce_AndAllThreePayABonus()
        {
            var sim = Quiet(TestKit.RichWorld(6));
            var g = sim.g;
            g.S.day.survivalDay = 7;
            Assert.AreEqual(3, g.S.daily.objectives.Count);
            Assert.AreEqual(0, g.ObjectivesReady());
            int n = 0;
            foreach (var o in g.S.daily.objectives)
            {
                var def = MetaData.Objective(o.def);
                g.S.stats[def.stat] = o.baseline + o.target - 1;
                Assert.IsFalse(g.ObjectiveReady(o));
                Assert.AreEqual(o.target - 1, g.ObjectiveProgress(o), 1e-9);
                Assert.IsFalse(g.ClaimObjective(o), "claimed before it was finished");
                g.S.stats[def.stat] = o.baseline + o.target + 50;
                Assert.AreEqual(o.target, g.ObjectiveProgress(o), 1e-9, "progress stops at the target");
                Assert.IsTrue(g.ObjectiveReady(o));
                foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
                int stock = def.stock != "" ? g.Stock(def.stock) : 0;
                n++;
                Assert.IsTrue(g.ClaimObjective(o));
                double bonus = n == 3 ? 150 + 20 * Math.Min(60, g.S.day.survivalDay) : 0;
                foreach (var r in RoomData.Resources)
                {
                    double want; def.reward.TryGetValue(r.id, out want);
                    if (r.id == "vouchers") want += bonus;
                    Assert.AreEqual(want, g.Res(r.id), 1e-6, def.id + " paid the wrong amount of " + r.id);
                }
                if (def.stock != "") Assert.AreEqual(stock + 1, g.Stock(def.stock));
                Assert.IsTrue(o.claimed);
                Assert.IsFalse(g.ObjectiveReady(o));
                string after = TestKit.Json(g.S);
                Assert.IsFalse(g.ClaimObjective(o), "claimed twice");
                Assert.AreEqual(after, TestKit.Json(g.S));
            }
            Assert.AreEqual(3, g.Stat("objectives"), 1e-9);
            Assert.AreEqual(1, g.Stat("dailies.done"), 1e-9);
        }

        [Test]
        public void YesterdaysObjectives_CannotBeClaimedToday()
        {
            var sim = Quiet(TestKit.Open(7));
            var g = sim.g;
            var old = g.S.daily.objectives[0];
            var def = MetaData.Objective(old.def);
            g.S.stats[def.stat] = old.baseline + old.target;
            Assert.IsTrue(g.ObjectiveReady(old));
            sim.Jump(Day);
            CollectionAssert.DoesNotContain(g.S.daily.objectives, old);
            double vouchers = g.Res("vouchers");
            Assert.IsFalse(g.ClaimObjective(old), "an objective from yesterday's list was paid out");
            Assert.IsFalse(old.claimed);
            Assert.AreEqual(vouchers, g.Res("vouchers"), 1e-9);
            // Progress made yesterday does not count towards today's list.
            foreach (var o in g.S.daily.objectives) Assert.AreEqual(0, g.ObjectiveProgress(o), 1e-9);
        }

        // ------------------------------------------------------------------ login calendar

        [Test]
        public void TheCalendar_IsOnceADay_Cumulative_AndNeverResets()
        {
            var sim = Quiet(TestKit.Open(8));
            var g = sim.g;
            TestKit.AddRoom(g, "contain", 5);
            Assert.IsTrue(g.CalendarAvailable());
            int total = MetaData.Calendar.Count + 3;
            for (int step = 0; step < total; step++)
            {
                var def = g.CalendarToday();
                Assert.AreSame(MetaData.Calendar[step % MetaData.Calendar.Count], def);
                float scale = g.CalendarScale();
                Assert.AreEqual(1f + 0.5f * (step / MetaData.Calendar.Count), scale, 1e-6);
                foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
                int stock = def.stock != "" ? g.Stock(def.stock) : 0, items = g.S.items.Count, aliens = g.S.aliens.Count;
                var got = g.ClaimCalendar();
                Assert.IsNotNull(got, "step " + step);
                Assert.Greater(got.Count, 0);
                foreach (string line in got) { Assert.IsNotEmpty(line); Assert.AreEqual("", TestKit.Unfilled(line)); }
                foreach (var kv in def.res)
                {
                    double extra = def.special.StartsWith("specimen:") && g.S.aliens.Count == aliens && kv.Key == "dna" ? 120 * scale : 0;
                    Assert.AreEqual(Math.Min(Math.Round(kv.Value * scale) + extra, g.Cap(kv.Key) * B.overflowCap), g.Res(kv.Key), 1e-4, "step " + step + " " + kv.Key);
                }
                if (def.stock != "" && def.stockN > 0) Assert.AreEqual(stock + def.stockN, g.Stock(def.stock), "step " + step);
                if (def.special.StartsWith("item:")) Assert.AreEqual(items + 1, g.S.items.Count, "step " + step + " promised an item");
                if (def.special.StartsWith("specimen:")) Assert.IsTrue(g.S.aliens.Count == aliens + 1 || g.Res("dna") > 0, "step " + step + " promised a specimen or its DNA");
                Assert.AreEqual(step + 1, g.S.daily.calendarIndex);
                Assert.IsFalse(g.CalendarAvailable());
                Assert.IsNull(g.ClaimCalendar(), "claimed twice on the same day");
                sim.Jump(60);
                Assert.IsFalse(g.CalendarAvailable(), "still the same date");
                // Skip a few days now and then: the track carries on from where it was.
                sim.Jump(step % 5 == 4 ? 4 * Day : Day);
                Assert.IsTrue(g.CalendarAvailable(), "step " + step + ": a new date");
                Assert.AreEqual(step + 1, g.S.daily.calendarIndex, "missing days must not reset the track");
            }
            Assert.AreEqual(total, g.Stat("calendar"), 1e-9);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void TheCalendar_WaitsForTheTutorial_AndItsContentIsValid()
        {
            var raw = new Sim(9);
            Assert.IsFalse(raw.g.TutorialDone);
            raw.Tick();
            Assert.IsFalse(raw.g.CalendarAvailable());
            Assert.IsNull(raw.g.ClaimCalendar());
            Assert.AreEqual(28, MetaData.Calendar.Count);
            foreach (var c in MetaData.Calendar)
            {
                Assert.IsNotEmpty(c.line);
                Assert.IsTrue(c.res.Count > 0 || c.stock != "" || c.special != "", "an empty calendar day");
                foreach (var kv in c.res) { Assert.IsNotNull(RoomData.Res(kv.Key), "calendar gives unknown resource " + kv.Key); Assert.Greater(kv.Value, 0); }
                if (c.stock != "") Assert.IsTrue(GeneData.Catalyst(c.stock) != null || ItemData.Supply(c.stock) != null, "calendar gives unknown stock " + c.stock);
                if (c.special != "") Assert.IsTrue(c.special.StartsWith("item:") || c.special.StartsWith("specimen:"), c.special);
                if (c.special.StartsWith("specimen:")) { int rarity = int.Parse(c.special.Substring(9)); Assert.IsTrue(SpeciesData.All.Exists(s => s.rarity == rarity), "no species of rarity " + rarity); }
            }
        }

        // ------------------------------------------------------------------ weekly events

        [Test]
        public void TheWeeklyChallenge_PaysOnce_AndChangesEachWeek()
        {
            var sim = Quiet(TestKit.RichWorld(10));
            var g = sim.g;
            var w = g.Weekly();
            Assert.IsNotNull(w, "a weekly event is always running");
            Assert.AreEqual(0, g.WeeklyProgress(), 1e-9);
            Assert.IsFalse(g.WeeklyReady()); Assert.IsFalse(g.ClaimWeekly());
            g.S.stats[w.stat] = g.S.weekly.baseline + w.target - 1;
            Assert.IsFalse(g.ClaimWeekly());
            g.S.stats[w.stat] = g.S.weekly.baseline + w.target * 3;
            Assert.AreEqual(w.target, g.WeeklyProgress(), 1e-9);
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            int stock = w.stock != "" ? g.Stock(w.stock) : 0;
            Assert.IsTrue(g.ClaimWeekly());
            foreach (var kv in w.reward) Assert.AreEqual(kv.Value, g.Res(kv.Key), 1e-6, kv.Key);
            if (w.stock != "") Assert.AreEqual(stock + 2, g.Stock(w.stock));
            string after = TestKit.Json(g.S);
            Assert.IsFalse(g.ClaimWeekly(), "claimed twice");
            Assert.AreEqual(after, TestKit.Json(g.S));
            Assert.AreEqual(1, g.Stat("weeklies.done"), 1e-9);

            // The same week, later: unchanged. Next week: a different event, unclaimed, counting from now.
            int week = g.S.weekly.weekKey; string ev = g.S.weekly.ev;
            sim.Jump(3600);
            Assert.AreEqual(week, g.S.weekly.weekKey); Assert.IsTrue(g.S.weekly.claimed);
            // (The weeks themselves are rolled on a small facility: a year of absences on the big one is slow.)
            sim = Quiet(TestKit.Open(10)); g = sim.g;
            ev = g.S.weekly.ev;
            var seen = new HashSet<string> { ev };
            for (int i = 0; i < 12; i++)
            {
                string last = g.S.weekly.ev; int lastKey = g.S.weekly.weekKey;
                sim.Jump(7 * Day);
                Assert.Greater(g.S.weekly.weekKey, lastKey);
                Assert.AreNotEqual(last, g.S.weekly.ev, "the same weekly event twice in a row");
                Assert.IsFalse(g.S.weekly.claimed);
                Assert.AreEqual(g.Stat(g.Weekly().stat), g.S.weekly.baseline, 1e-9);
                Assert.AreEqual(0, g.WeeklyProgress(), 1e-9);
                seen.Add(g.S.weekly.ev);
                // Going back a week does not bring the old one (or its reward) back.
                string now = g.S.weekly.ev;
                sim.Jump(-7 * Day);
                Assert.AreEqual(now, g.S.weekly.ev);
                sim.Jump(7 * Day);
                Assert.AreEqual(now, g.S.weekly.ev);
            }
            Assert.Greater(seen.Count, 3);
        }

        [Test]
        public void WeeklyModifiers_ApplyWhileTheirEventRuns()
        {
            var g = TestKit.RichWorld(11).g;
            foreach (var w in MetaData.Weeklies)
            {
                Assert.IsNotEmpty(w.name); Assert.IsNotEmpty(w.desc); Assert.Greater(w.target, 0);
                foreach (var kv in w.reward) Assert.IsNotNull(RoomData.Res(kv.Key), w.id + " pays in unknown resource " + kv.Key);
                if (w.stock != "") Assert.IsTrue(GeneData.Catalyst(w.stock) != null || ItemData.Supply(w.stock) != null, w.id + " pays in unknown stock " + w.stock);
                g.S.weekly.ev = ""; g.Touch();
                var before = new Dictionary<string, float>();
                foreach (var kv in w.mods) before[kv.Key] = g.Mod(kv.Key);
                g.S.weekly.ev = w.id; g.Touch();
                foreach (var kv in w.mods) Assert.AreEqual(before[kv.Key] + kv.Value, g.Mod(kv.Key), 1e-4, w.id + ": " + kv.Key + " is not applied");
            }
        }

        // ------------------------------------------------------------------ trade

        [Test]
        public void Trades_AreFairlyPriced_PaidOnce_AndFollowReputation()
        {
            var sim = Quiet(TestKit.RichWorld(12));
            var g = sim.g;
            Assert.Greater(g.S.trades.Count, 0, "the traders have nothing today");
            foreach (var t in g.S.trades)
            {
                Assert.IsNotNull(WorldData.Faction(t.faction));
                Assert.IsNotNull(RoomData.Res(t.give), "a trader wants something that is not a resource: " + t.give);
                Assert.AreEqual(RoomData.Res(t.get) == null, t.isStock);
                if (t.isStock) Assert.IsTrue(GeneData.Catalyst(t.get) != null || ItemData.Supply(t.get) != null, "a trader sells unknown stock " + t.get);
                Assert.AreNotEqual(t.give, t.get);
                Assert.Greater(t.giveAmt, 0); Assert.Greater(t.getAmt, 0);
            }
            var offer = g.S.trades[0];
            foreach (var h in g.S.humans) h.traits.RemoveAll(x => { var td = HumanData.Trait(x); return td != null && td.mods.ContainsKey("trade"); });
            g.Touch();
            // Reputation moves the price, monotonically, within sane bounds.
            int last = int.MaxValue;
            foreach (int rep in new[] { -100, -59, -20, 0, 20, 60, 100 })
            {
                g.S.factionRep[offer.faction] = rep;
                int price = g.TradePrice(offer);
                Assert.LessOrEqual(price, last, "a better reputation must never cost more");
                Assert.GreaterOrEqual(price, 1);
                Assert.That(price >= offer.giveAmt * 0.3 && price <= offer.giveAmt * 1.76 + 1, "price " + price + " for a list price of " + offer.giveAmt);
                last = price;
            }
            g.S.factionRep[offer.faction] = -60;
            StringAssert.Contains("will not deal with you", g.TradeBlocker(offer));
            Assert.IsFalse(g.DoTrade(offer));
            g.S.factionRep[offer.faction] = 0;
            int cost = g.TradePrice(offer);
            g.S.res[offer.give] = cost - 1;
            StringAssert.StartsWith("Not enough", g.TradeBlocker(offer));
            Assert.IsFalse(g.DoTrade(offer));
            Assert.IsFalse(offer.used);
            g.S.res[offer.give] = cost + 7;
            if (!offer.isStock) g.S.res[offer.get] = 0;
            int stock = offer.isStock ? g.Stock(offer.get) : 0;
            Assert.IsNull(g.TradeBlocker(offer));
            Assert.IsTrue(g.DoTrade(offer));
            Assert.AreEqual(7, g.Res(offer.give), 1e-6);
            if (offer.isStock) Assert.AreEqual(stock + offer.getAmt, g.Stock(offer.get)); else Assert.AreEqual(offer.getAmt, g.Res(offer.get), 1e-6);
            Assert.IsTrue(offer.used);
            Assert.AreEqual(2, g.Rep(offer.faction), "trading builds a little goodwill");
            Assert.AreEqual("Already traded.", g.TradeBlocker(offer));
            string after = TestKit.Json(g.S);
            Assert.IsFalse(g.DoTrade(offer), "the same offer was taken twice");
            Assert.AreEqual(after, TestKit.Json(g.S));
            Assert.AreEqual("Already traded.", g.TradeBlocker(null));
            Assert.AreEqual(1, g.Stat("trades"), 1e-9);

            // New offers tomorrow.
            sim.Jump(Day);
            Assert.IsFalse(g.S.trades.Contains(offer));
            foreach (var t in g.S.trades) Assert.IsFalse(t.used);

            // No Communications Centre, no trade.
            var bare = TestKit.Open(13).g;
            if (bare.S.trades.Count > 0) Assert.AreEqual("Build a Communications Centre.", bare.TradeBlocker(bare.S.trades[0]));
        }

        [Test]
        public void AHagglerOnTheStaff_GetsBetterPrices()
        {
            // Regression: the "trade" trait modifier was defined and never read.
            TraitDef haggler = null;
            foreach (var t in HumanData.Traits) if (t.mods.ContainsKey("trade") && t.mods["trade"] > 0) haggler = t;
            Assert.IsNotNull(haggler, "some trait improves trading");
            var g = TestKit.RichWorld(14).g;
            foreach (var h in g.S.humans) h.traits.RemoveAll(x => { var td = HumanData.Trait(x); return td != null && td.mods.ContainsKey("trade"); });
            g.Touch();
            var offer = new TradeOffer { faction = "humans", give = "vouchers", giveAmt = 1000, get = "food", getAmt = 100 };
            g.S.factionRep["humans"] = 0;
            int plain = g.TradePrice(offer);
            g.S.humans[0].traits.Add(haggler.id); g.Touch();
            int better = g.TradePrice(offer);
            Assert.Less(better, plain);
            Assert.AreEqual(Math.Ceiling(1000 * 1.25 * Math.Max(0.5, 1.0 - g.Mod("trade.rate") - haggler.mods["trade"])), better, 1.0);
            g.S.humans[1].traits.Add(haggler.id); g.Touch();
            Assert.AreEqual(better, g.TradePrice(offer), "the best haggler counts; they do not stack");
            // Away on an expedition, they cannot haggle.
            g.S.humans[0].busy = "exp:1"; g.S.humans[1].busy = "exp:1"; g.Touch();
            Assert.AreEqual(plain, g.TradePrice(offer));
            g.S.humans[0].busy = ""; g.S.humans[1].busy = "";
            // The discount is bounded however many discounts pile up.
            g.S.factionRep["humans"] = 100;
            Assert.GreaterOrEqual(g.TradePrice(offer), (int)(1000 * 0.75 * 0.5));
        }

        [Test]
        public void Reputation_IsBounded_AndNamed()
        {
            var g = TestKit.Open(15).g;
            foreach (var f in WorldData.Factions)
            {
                Assert.AreEqual(f.startRep, g.Rep(f.id));
                g.ChangeRep(f.id, 500); Assert.AreEqual(100, g.Rep(f.id));
                g.ChangeRep(f.id, -500); Assert.AreEqual(-100, g.Rep(f.id));
                foreach (string s in f.sells ?? new string[0]) { string id = s.Split(':')[0]; Assert.IsTrue(RoomData.Res(id) != null || GeneData.Catalyst(id) != null || ItemData.Supply(id) != null, f.id + " sells unknown " + id); }
                foreach (string w in f.wants ?? new string[0]) Assert.IsNotNull(RoomData.Res(w), f.id + " wants unknown resource " + w);
            }
            var names = new HashSet<string>();
            for (int rep = -100; rep <= 100; rep += 5) { string n = Game.RepName(rep); Assert.IsNotEmpty(n); names.Add(n); }
            Assert.AreEqual(5, names.Count, "five bands of reputation");
            string before = TestKit.Json(g.S);
            g.ChangeRep("wild", 10); g.ChangeRep("nobody", 10); g.ChangeRep("ai", 0);
            Assert.AreEqual(before, TestKit.Json(g.S), "an unknown faction has no reputation to change");
            Assert.AreEqual(0, g.Rep("nobody"));
        }

        // ------------------------------------------------------------------ achievements

        [Test]
        public void EveryAchievement_IsAwardedOnce()
        {
            var g = TestKit.Open(16).g;
            g.S.achievements.Clear();
            g.S.res["vouchers"] = 0;
            double expected = 0;
            foreach (var a in MetaData.Achievements)
            {
                Assert.IsFalse(string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.desc) || string.IsNullOrEmpty(a.stat), a.id);
                Assert.Greater(a.target, 0, a.id); Assert.Greater(a.vouchers, 0, a.id);
                g.S.stats[a.stat] = a.target - 1;
            }
            TestKit.Call(g, "CheckAchievements");
            // Some share a stat with a lower target: those may legitimately be awarded already.
            foreach (string id in g.S.achievements) { var a = MetaData.Achievements.Find(x => x.id == id); Assert.IsTrue(MetaData.Achievements.Exists(x => x.stat == a.stat && x.target > a.target), id + " was awarded one short of its target"); }
            foreach (var a in MetaData.Achievements) g.S.stats[a.stat] = Math.Max(g.Stat(a.stat), a.target);
            g.S.achievements.Clear(); g.S.res["vouchers"] = 0;
            TestKit.Call(g, "CheckAchievements");
            foreach (var a in MetaData.Achievements) { CollectionAssert.Contains(g.S.achievements, a.id); expected += a.vouchers; }
            Assert.AreEqual(Math.Min(expected, g.Cap("vouchers") * B.overflowCap), g.Res("vouchers"), 1e-6);
            Assert.AreEqual(MetaData.Achievements.Count, new HashSet<string>(g.S.achievements).Count);
            double vouchers = g.Res("vouchers");
            TestKit.Call(g, "CheckAchievements");
            Assert.AreEqual(MetaData.Achievements.Count, g.S.achievements.Count, "awarded twice");
            Assert.AreEqual(vouchers, g.Res("vouchers"), 1e-9);
        }

        [Test]
        public void EveryAchievement_CanActuallyBeEarned()
        {
            var limits = new Dictionary<string, double>
            {
                { "research.done", ResearchData.All.Count }, { "species.known", SpeciesData.All.Count }, { "genes.known", GeneData.Genes.Count },
                { "synergies.known", GeneData.Synergies.Count }, { "hybrids.known", SpeciesData.All.Count * (SpeciesData.All.Count - 1) / 2 }, { "depth", 16 },
            };
            var rich = TestKit.RichWorld(17).g;
            limits["population"] = rich.PopCap() + 40; limits["robots"] = rich.RobotCap(); limits["rooms"] = rich.RoomCap();
            foreach (var a in MetaData.Achievements)
            {
                double max;
                if (limits.TryGetValue(a.stat, out max)) Assert.LessOrEqual(a.target, max, a.id + " (" + a.name + ") needs " + a.target + " but the game only has " + max);
            }
            // Regression: "Know-It-All" asked for more projects than exist. Finish the real tree and it unlocks.
            var sim = Quiet(TestKit.Open(18));
            var g = sim.g;
            Assert.AreEqual(ResearchData.All.Count, MetaData.Achievements.Find(a => a.id == "research_all").target);
            CollectionAssert.DoesNotContain(g.S.achievements, "research_all");
            TestKit.ResearchAll(g);
            g.S.stats["research.done"] = g.S.research.done.Count;
            Assert.AreEqual(ResearchData.All.Count, g.S.research.done.Count);
            sim.Run(10, 5);
            CollectionAssert.Contains(g.S.achievements, "research_all");
            // "Full House" is exactly every species.
            Assert.AreEqual(SpeciesData.All.Count, MetaData.Achievements.Find(a => a.id == "species_all").target);
        }

        [Test]
        public void DerivedStatistics_FollowTheFacility()
        {
            var sim = Quiet(TestKit.RichWorld(19));
            var g = sim.g;
            sim.Run(10, 5);
            Assert.AreEqual(g.S.facility.rooms.Count, g.Stat("rooms"), 1e-9);
            Assert.AreEqual(g.S.humans.Count, g.Stat("population"), 1e-9);
            Assert.AreEqual(g.S.robots.Count, g.Stat("robots"), 1e-9);
            Assert.AreEqual(g.S.codex.species.Count, g.Stat("species.known"), 1e-9);
            Assert.AreEqual(g.S.codex.genes.Count, g.Stat("genes.known"), 1e-9);
            Assert.AreEqual(g.S.day.survivalDay, g.Stat("day"), 1e-9);
            Assert.AreEqual(g.S.facility.dug.Count, g.Stat("depth"), 1e-9);
            Human keith = g.S.humans.Find(Game.IsKeith);
            Assert.IsNotNull(keith);
            Assert.AreEqual(keith.level, g.Stat("keith.level"), 1e-9);
        }

        // ------------------------------------------------------------------ score and records

        [Test]
        public void Score_RewardsProgress_AndHardcoreCountsHalfAgain()
        {
            var open = TestKit.Open(20).g; var rich = TestKit.RichWorld(20).g;
            Assert.Greater(open.Score(), 0);
            Assert.Greater(rich.Score(), open.Score());
            int s0 = rich.Score();
            rich.S.day.survivalDay += 1; Assert.AreEqual(s0 + 100, rich.Score());
            rich.S.day.extinctionsSurvived += 1; Assert.AreEqual(s0 + 700, rich.Score());
            rich.S.achievements.Add("made_up"); Assert.AreEqual(s0 + 800, rich.Score());
            var state = TestKit.Clone(rich.S); state.mode = "hardcore";
            var hard = new Game(state);
            Assert.IsTrue(hard.Hardcore); Assert.IsFalse(rich.Hardcore);
            Assert.AreEqual(Math.Round(rich.Score() * 1.5), hard.Score(), 1.0);
        }

        [Test]
        public void Records_KeepTheBest_SeparatelyForEachMode()
        {
            var sim = Quiet(TestKit.RichWorld(21));
            var g = sim.g;
            sim.Run(10, 5);
            Assert.AreEqual(g.Score(), g.S.records.bestScore);
            Assert.AreEqual(g.S.day.survivalDay, g.S.records.bestDay);
            Assert.AreEqual(0, g.S.records.hardcoreBestScore); Assert.AreEqual(0, g.S.records.hardcoreBestDay);
            int best = g.S.records.bestScore;
            // Losing ground does not lower a record.
            g.S.research.done.RemoveRange(0, 10); g.Touch();
            sim.Run(10, 5);
            Assert.Less(g.Score(), best);
            Assert.AreEqual(best, g.S.records.bestScore);

            var hsim = Quiet(TestKit.RichWorld(21, "hardcore"));
            hsim.Run(10, 5);
            Assert.AreEqual(hsim.g.Score(), hsim.S.records.hardcoreBestScore);
            Assert.AreEqual(0, hsim.S.records.bestScore);
        }

        // ------------------------------------------------------------------ the end of a run, and the next one

        [Test]
        public void WhenAHardcoreRunEnds_TimeStops_AndItIsRecordedOnce()
        {
            var sim = Quiet(TestKit.RichWorld(22, "hardcore"));
            var g = sim.g;
            sim.Jump(Day);
            int day = g.S.day.survivalDay; int score = g.Score();
            TestKit.Call(g, "EndRun", "Test.");
            Assert.IsTrue(g.S.runOver);
            Assert.AreEqual(1, g.S.records.runs.Count);
            var rec = g.S.records.runs[0];
            Assert.AreEqual("hardcore", rec.mode); Assert.AreEqual(day, rec.day); Assert.AreEqual(score, rec.score);
            Assert.AreEqual(g.S.seed, rec.seed); Assert.AreEqual(g.S.facilityName, rec.facility); Assert.IsFalse(rec.assisted);
            Assert.AreEqual(day, g.S.records.hardcoreBestDay);
            TestKit.Call(g, "EndRun", "Again.");
            Assert.AreEqual(1, g.S.records.runs.Count, "a run ends once");

            // Nothing moves any more: no production, no days, no incidents, no extinction.
            long clock = g.S.clock; var res = new Dictionary<string, double>(g.S.res); int incidents = g.S.incidents.Count;
            sim.Run(600, 30); sim.Jump(3 * Day); sim.Jump(40 * Day);
            Assert.AreEqual(clock, g.S.clock);
            Assert.AreEqual(day, g.S.day.survivalDay);
            foreach (var kv in res) Assert.AreEqual(kv.Value, g.Res(kv.Key), 1e-9, kv.Key);
            Assert.AreEqual(incidents, g.S.incidents.Count);
            Assert.IsFalse(g.ExtinctionDue()); Assert.IsFalse(g.ExtinctionOverdue());
            Assert.IsFalse(g.CanShowInterstitial());
            // And it stays over after a reload.
            var copy = TestKit.SaveAndReload(sim);
            Assert.IsTrue(copy.S.runOver);
            copy.Jump(Day);
            Assert.AreEqual(day, copy.S.day.survivalDay);
            Assert.AreEqual(1, copy.S.records.runs.Count);
        }

        [Test]
        public void Restart_KeepsSettingsPurchasesAndRecords_AndNothingElse()
        {
            var sim = Quiet(TestKit.RichWorld(23, "hardcore"));
            var old = sim.g;
            old.S.settings.music = 0.25f; old.S.settings.quietFrom = 21; old.S.settings.largeText = true;
            Assert.IsTrue(old.GrantProduct("supporter"));
            Assert.IsTrue(old.EquipTheme("executive"));
            sim.Jump(Day);
            old.S.monet.sessions = 9; old.S.monet.rewardedToday = 3; old.S.monet.grantedTokens.Add("tok-1");
            TestKit.Call(old, "EndRun", "Test.");
            int runs = old.S.records.runs.Count;
            int bestDay = old.S.records.hardcoreBestDay;

            var g = Game.Restart(old, 777, sim.wall, sim.local, "standard");
            Assert.AreEqual("standard", g.S.mode); Assert.IsFalse(g.Hardcore); Assert.IsFalse(g.S.runOver);
            Assert.AreEqual(777u, g.S.seed);
            Assert.AreEqual(1, g.S.day.survivalDay);
            Assert.IsFalse(g.TutorialDone, "a new facility starts from the beginning");
            // Carried over.
            Assert.AreEqual(0.25f, g.S.settings.music); Assert.AreEqual(21, g.S.settings.quietFrom); Assert.IsTrue(g.S.settings.largeText);
            Assert.IsTrue(g.NoAds); Assert.IsTrue(g.ProductOwned("supporter"));
            Assert.AreEqual("executive", g.S.monet.equippedTheme); Assert.AreEqual("executive", g.S.facility.theme);
            Assert.AreEqual(9, g.S.monet.sessions); Assert.AreEqual(3, g.S.monet.rewardedToday);
            CollectionAssert.Contains(g.S.monet.grantedTokens, "tok-1");
            Assert.AreEqual(runs, g.S.records.runs.Count, "a run that had already ended is not recorded a second time");
            Assert.AreEqual(bestDay, g.S.records.hardcoreBestDay);
            Assert.IsFalse(g.S.records.assisted);
            // Not carried over.
            var fresh = Game.New(777, sim.wall, sim.local, "standard");
            Assert.AreEqual(fresh.S.humans.Count, g.S.humans.Count); Assert.AreEqual(fresh.S.facility.rooms.Count, g.S.facility.rooms.Count);
            Assert.AreEqual(fresh.S.aliens.Count, g.S.aliens.Count); Assert.AreEqual(0, g.S.robots.Count); Assert.AreEqual(fresh.S.items.Count, g.S.items.Count);
            foreach (var kv in fresh.S.res) Assert.AreEqual(kv.Value, g.Res(kv.Key), 1e-9, kv.Key);
            Assert.AreEqual(fresh.S.research.done.Count, g.S.research.done.Count);
            Assert.AreEqual(0, g.S.achievements.Count); Assert.AreEqual(0, g.S.dave.modules.Count);
            Assert.AreEqual(0, g.S.codex.hybrids.Count);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            // It plays.
            var s2 = new Sim(g, sim.wall, sim.local);
            g.SkipTutorial();
            s2.Run(600, 5);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void AbandoningARun_RecordsIt_UnlessItNeverGotGoing()
        {
            var sim = Quiet(TestKit.Open(24));
            var old = sim.g;
            // Day one: nothing worth recording.
            var g = Game.Restart(old, 1, sim.wall, sim.local, "standard");
            Assert.AreEqual(0, g.S.records.runs.Count);
            // A few days in: recorded exactly once.
            sim = Quiet(TestKit.Open(25)); old = sim.g;
            sim.Jump(Day); sim.Jump(Day);
            old.S.records.assisted = true;
            g = Game.Restart(old, 2, sim.wall, sim.local, "hardcore");
            Assert.AreEqual(1, g.S.records.runs.Count);
            var rec = g.S.records.runs[0];
            Assert.AreEqual("standard", rec.mode); Assert.AreEqual(3, rec.day); Assert.AreEqual(sim.wall, rec.endedUtc); Assert.IsTrue(rec.assisted);
            Assert.AreEqual(3, g.S.records.bestDay);
            Assert.IsTrue(g.Hardcore);
            Assert.IsFalse(g.S.records.assisted, "the new run starts unassisted");
            // The hall of records holds the last twenty.
            for (int i = 0; i < 30; i++)
            {
                var s = new Sim(g, sim.wall, sim.local);
                g.S.day.survivalDay = 2 + i;
                g = Game.Restart(g, (uint)(10 + i), sim.wall, sim.local, "standard");
            }
            Assert.AreEqual(20, g.S.records.runs.Count);
            Assert.AreEqual(31, g.S.records.runs[19].day, "the newest run is kept");
            Assert.IsNotNull(Game.Restart(null, 5, sim.wall, sim.local, "standard"), "restarting from nothing is just a new game");
        }

        [Test]
        public void Hardcore_IsAPropertyOfTheSave()
        {
            var sim = TestKit.Open(26, "hardcore");
            Assert.IsTrue(sim.g.Hardcore);
            var copy = TestKit.SaveAndReload(sim);
            Assert.IsTrue(copy.g.Hardcore); Assert.AreEqual("hardcore", copy.S.mode);
            Assert.IsFalse(TestKit.Open(26).g.Hardcore);
            Assert.IsFalse(Game.New(1, Sim.StartWall, Sim.StartLocal, "nonsense").Hardcore, "an unknown mode is a standard game");
        }

        // ------------------------------------------------------------------ odds and ends

        [Test]
        public void RenamingTheFacility()
        {
            var g = TestKit.Open(27).g;
            string original = g.S.facilityName;
            Assert.IsNotEmpty(original);
            g.RenameFacility("  Bunker 12  "); Assert.AreEqual("Bunker 12", g.S.facilityName);
            g.RenameFacility(""); g.RenameFacility("   "); g.RenameFacility(null);
            Assert.AreEqual("Bunker 12", g.S.facilityName);
            g.RenameFacility(new string('x', 80)); Assert.AreEqual(24, g.S.facilityName.Length);
        }

        [Test]
        public void DaveModules_AreBoughtOnce_AndThenWork()
        {
            var g = TestKit.RichWorld(28).g;
            Assert.AreEqual("Unknown module.", g.ModuleBlocker(null));
            Assert.IsFalse(g.BuyModule("no_such_module"));
            foreach (var m in MetaData.DaveModules)
            {
                Assert.IsNotEmpty(m.name); Assert.IsNotEmpty(m.desc); Assert.Greater(m.cost.Count, 0, m.id);
                Assert.Greater(m.mods.Count, 0, m.id + " does nothing");
                if (m.unlock != "") Assert.IsNotNull(ResearchData.Get(m.unlock), m.id + ": unknown research " + m.unlock);
                var before = new Dictionary<string, float>(); foreach (var kv in m.mods) before[kv.Key] = g.Mod(kv.Key);
                foreach (var kv in m.cost) g.S.res[kv.Key] = kv.Value - 1;
                StringAssert.StartsWith("Not enough", g.ModuleBlocker(m));
                Assert.IsFalse(g.BuyModule(m.id));
                foreach (var kv in m.cost) g.S.res[kv.Key] = kv.Value + 3;
                Assert.IsTrue(g.BuyModule(m.id), m.id + ": " + g.ModuleBlocker(m));
                foreach (var kv in m.cost) Assert.AreEqual(3, g.Res(kv.Key), 1e-6);
                Assert.IsTrue(g.HasModule(m.id));
                foreach (var kv in m.mods) Assert.AreEqual(before[kv.Key] + kv.Value, g.Mod(kv.Key), 1e-4, m.id + ": " + kv.Key + " not applied");
                Assert.AreEqual("Installed.", g.ModuleBlocker(m));
                foreach (var kv in m.cost) g.S.res[kv.Key] = kv.Value + 3;
                Assert.IsFalse(g.BuyModule(m.id), "bought twice");
                foreach (var kv in m.cost) Assert.AreEqual(kv.Value + 3, g.Res(kv.Key), 1e-6);
            }
            var bare = TestKit.Open(29).g;
            var late = MetaData.DaveModules.Find(m => m.cmd > 1 && m.feat != "");
            StringAssert.StartsWith("Needs Command Centre level", bare.ModuleBlocker(late));
            bare.RoomOfDef("command").level = 5; bare.Touch();
            StringAssert.StartsWith("Needs research", bare.ModuleBlocker(late));
        }
    }
}
