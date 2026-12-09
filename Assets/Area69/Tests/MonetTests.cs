using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>The monetisation promises: idempotent, capped, cosmetic, never random, never in Hardcore.</summary>
    [TestFixture]
    public class MonetTests
    {
        static Balance B { get { return Balance.Cur; } }
        const double Day = 86400;

        static Sim World(uint seed, string mode = "standard")
        {
            var sim = TestKit.RichWorld(seed, mode);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            return sim;
        }

        /// <summary>Everything a purchase or advert must never touch, as one comparable string.</summary>
        static string Power(Game g)
        {
            var s = TestKit.Clone(g.S);
            s.monet = new MonetState(); s.records = new Records(); s.log.Clear(); s.dave = new GameState().dave; s.facility.theme = "";
            s.rng = 0; s.nextId = 0;
            return TestKit.Json(s);
        }

        // ------------------------------------------------------------------ purchases

        [Test]
        public void GrantProduct_IsIdempotent_AndRevocable()
        {
            var g = TestKit.Open(1).g;
            Assert.IsFalse(g.NoAds); Assert.IsFalse(g.ProductOwned("supporter"));
            Assert.IsTrue(g.GrantProduct("supporter"));
            Assert.IsTrue(g.NoAds); Assert.IsTrue(g.ProductOwned("supporter"));
            int owned = g.S.monet.owned.Count;
            // "Restore purchases" and duplicated store callbacks.
            for (int i = 0; i < 5; i++) Assert.IsFalse(g.GrantProduct("supporter"), "granting again reported a new purchase");
            Assert.AreEqual(owned, g.S.monet.owned.Count);
            Assert.AreEqual(owned, new HashSet<string>(g.S.monet.owned).Count, "an entitlement is listed twice");
            Assert.IsFalse(g.GrantProduct("no_such_product"));
            Assert.IsFalse(g.GrantProduct(null));
            Assert.IsFalse(g.ProductOwned("no_such_product"));

            // A refund takes it all back, including anything it had equipped.
            Assert.IsTrue(g.EquipTheme("executive"));
            g.S.monet.equippedCard = "gold";
            g.RevokeProduct("supporter");
            Assert.IsFalse(g.NoAds); Assert.IsFalse(g.ProductOwned("supporter"));
            Assert.AreEqual(0, g.S.monet.owned.Count);
            Assert.AreEqual("default", g.S.monet.equippedTheme); Assert.AreEqual("default", g.S.facility.theme);
            Assert.AreEqual("default", g.S.monet.equippedCard);
            g.RevokeProduct("supporter"); g.RevokeProduct("no_such_product"); g.RevokeProduct(null);
            Assert.AreEqual(0, g.S.monet.owned.Count);
            // And it can be bought again.
            Assert.IsTrue(g.GrantProduct("supporter"));
            Assert.IsTrue(g.NoAds);
            // Survives a save.
            var copy = TestKit.SaveAndReload(new Sim(g, Sim.StartWall, Sim.StartLocal));
            Assert.IsTrue(copy.g.NoAds); Assert.IsTrue(copy.g.ProductOwned("supporter"));
        }

        [Test]
        public void EveryProduct_IsCosmeticOrRemovesAdverts_AndNothingElse()
        {
            var ids = new HashSet<string>(); var stores = new HashSet<string>();
            foreach (var p in MetaData.Products)
            {
                Assert.IsTrue(ids.Add(p.id), "duplicate product " + p.id);
                Assert.IsTrue(stores.Add(p.storeId), "duplicate store id " + p.storeId);
                Assert.IsNotEmpty(p.name); Assert.IsNotEmpty(p.desc); Assert.IsNotEmpty(p.priceHint);
                CollectionAssert.Contains(new[] { "supporter", "theme", "cosmetic" }, p.kind, p.id);
                Assert.Greater(p.grants.Length, 0, p.id + " grants nothing");
                foreach (string grant in p.grants)
                {
                    Assert.IsTrue(grant == "noads" || grant.StartsWith("theme:") || grant.StartsWith("card:") || grant.StartsWith("slots:") || grant.StartsWith("badge:") || grant.StartsWith("outfits:") || grant.StartsWith("accessories:"),
                        p.id + " grants '" + grant + "', which is not a cosmetic, a save slot or advert removal");
                    Assert.IsFalse(Game.IsKnownModKey(grant), p.id + " grants a gameplay modifier: " + grant);
                    Assert.IsNull(RoomData.Res(grant)); Assert.IsNull(ItemData.Get(grant)); Assert.IsNull(SpeciesData.Get(grant));
                    if (grant.StartsWith("theme:")) Assert.AreEqual(grant.Substring(6), MetaData.Theme(grant.Substring(6)).id, p.id + " grants an unknown theme");
                }
            }
            // Buying the entire shop changes nothing a rule ever reads.
            var sim = World(2);
            var g = sim.g;
            string before = Power(g);
            foreach (var p in MetaData.Products) Assert.IsTrue(g.GrantProduct(p.id), p.id);
            Assert.AreEqual("", TestKit.Diff(before, Power(g)));
            foreach (var p in MetaData.Products) Assert.IsTrue(g.ProductOwned(p.id));
            foreach (var p in MetaData.Products) g.RevokeProduct(p.id);
            Assert.AreEqual(0, g.S.monet.owned.Count);
            Assert.AreEqual("", TestKit.Diff(before, Power(g)));
        }

        [Test]
        public void Themes_NeedTheirProduct_ExceptTheFreeOnes()
        {
            var g = TestKit.Open(3).g;
            int free = 0, paid = 0;
            foreach (var t in MetaData.Themes)
            {
                Assert.IsNotEmpty(t.name);
                if (t.product == "")
                {
                    free++;
                    Assert.IsTrue(g.ThemeOwned(t.id)); Assert.IsTrue(g.EquipTheme(t.id));
                    Assert.AreEqual(t.id, g.S.facility.theme);
                    continue;
                }
                paid++;
                var p = MetaData.Product(t.product);
                Assert.IsNotNull(p, "theme " + t.id + " is sold by unknown product " + t.product);
                CollectionAssert.Contains(p.grants, "theme:" + t.id, t.product + " does not actually grant " + t.id);
                Assert.IsFalse(g.ThemeOwned(t.id));
                string was = g.S.facility.theme;
                Assert.IsFalse(g.EquipTheme(t.id), "equipped a theme that is not owned");
                Assert.AreEqual(was, g.S.facility.theme);
                g.GrantProduct(p.id);
                Assert.IsTrue(g.EquipTheme(t.id));
                Assert.AreEqual(t.id, g.S.monet.equippedTheme);
                g.RevokeProduct(p.id);
                Assert.AreEqual("default", g.S.monet.equippedTheme, "a refunded theme stays equipped");
            }
            Assert.Greater(free, 0); Assert.Greater(paid, 0);
            Assert.IsTrue(g.EquipTheme("default"));
            Assert.IsTrue(g.EquipTheme("no_such_theme") == g.ThemeOwned("no_such_theme"), "an unknown theme falls back to something owned or is refused");
        }

        // ------------------------------------------------------------------ rewarded adverts

        static Job LongJob(Game g, double seconds)
        {
            var j = new Job { id = g.NewId(), kind = "test", start = g.S.clock, end = g.S.clock + (long)(seconds * 1000) };
            g.S.jobs.Add(j);
            return j;
        }

        [Test]
        public void ARewardedGrant_PaysOncePerToken()
        {
            var g = World(10).g;
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            Assert.IsFalse(g.S.records.assisted);
            Assert.IsNull(g.RewardedBlocker("crate", ""));
            Assert.IsTrue(g.GrantRewarded("tok-A", "crate", ""));
            double food = g.Res("food");
            Assert.Greater(food, 0);
            Assert.IsTrue(g.S.records.assisted, "using an advert reward marks the save as assisted");
            Assert.AreEqual(1, g.S.monet.rewardedToday);
            string after = TestKit.Json(g.S);
            // The advert SDK calls back again (it happens): nothing more is paid.
            g.S.cooldowns.Remove("adcrate");
            string afterNoCooldown = TestKit.Json(g.S);
            for (int i = 0; i < 3; i++) Assert.IsFalse(g.GrantRewarded("tok-A", "crate", ""));
            Assert.AreEqual(afterNoCooldown, TestKit.Json(g.S));
            Assert.AreEqual(food, g.Res("food"), 1e-9);
            Assert.AreNotEqual(after, "");
            // No token, no reward.
            Assert.IsFalse(g.GrantRewarded("", "crate", "")); Assert.IsFalse(g.GrantRewarded(null, "crate", ""));
            Assert.AreEqual(1, g.S.monet.rewardedToday);
            // An offer that is not available does not consume the token or the daily allowance.
            Assert.IsFalse(g.GrantRewarded("tok-B", "nonsense", ""));
            Assert.AreEqual("Unknown offer.", g.RewardedBlocker("nonsense", ""));
            Assert.IsFalse(g.GrantRewarded("tok-B", "treat", "h99999"));
            Assert.AreEqual(1, g.S.monet.rewardedToday);
            CollectionAssert.DoesNotContain(g.S.monet.grantedTokens, "tok-B");
            Assert.IsTrue(g.GrantRewarded("tok-B", "crate", ""), "a token is only spent when something was granted");
            // The token survives a save, so a callback after a restart cannot pay twice either.
            var copy = TestKit.SaveAndReload(new Sim(g, Sim.StartWall + 1000, Sim.StartLocal));
            copy.S.cooldowns.Remove("adcrate");
            Assert.IsFalse(copy.g.GrantRewarded("tok-A", "crate", ""));
            Assert.IsFalse(copy.g.GrantRewarded("tok-B", "crate", ""));
        }

        [Test]
        public void RewardedAdverts_AreCappedPerDay()
        {
            var sim = World(11);
            var g = sim.g;
            Assert.AreEqual(B.rewardedDailyCap, g.RewardedLeftToday());
            for (int i = 0; i < B.rewardedDailyCap; i++)
            {
                g.S.cooldowns.Remove("adcrate");
                Assert.IsTrue(g.GrantRewarded("cap-" + i, "crate", ""), "advert " + (i + 1) + " of the day");
                Assert.AreEqual(B.rewardedDailyCap - i - 1, g.RewardedLeftToday());
            }
            g.S.cooldowns.Remove("adcrate");
            StringAssert.Contains("enough adverts for one day", g.RewardedBlocker("crate", ""));
            double food = g.Res("food");
            Assert.IsFalse(g.GrantRewarded("cap-extra", "crate", ""));
            Assert.AreEqual(food, g.Res("food"), 1e-9);
            foreach (string kind in new[] { "trim", "double", "crate", "treat" }) Assert.IsNotNull(g.RewardedBlocker(kind, "1"));
            // Later the same day: still capped. Winding the clock back: still capped. Tomorrow: a fresh allowance.
            sim.Jump(3600);
            g.S.cooldowns.Remove("adcrate");
            Assert.AreEqual(0, g.RewardedLeftToday());
            sim.Jump(-2 * Day); sim.Jump(2 * Day);
            Assert.AreEqual(0, g.RewardedLeftToday(), "changing the date and changing it back reset the cap");
            sim.Jump(Day);
            Assert.AreEqual(B.rewardedDailyCap, g.RewardedLeftToday());
            g.S.cooldowns.Remove("adcrate");
            Assert.IsTrue(g.GrantRewarded("next-day", "crate", ""));
        }

        [TestCase("crate")]
        [TestCase("trim")]
        [TestCase("double")]
        [TestCase("treat")]
        public void Hardcore_AcceptsNoAdvertRewards(string kind)
        {
            var sim = World(12, "hardcore");
            var g = sim.g;
            string arg = "";
            if (kind == "trim") arg = LongJob(g, 3600).id.ToString();
            if (kind == "double") arg = CombatTests.FakeReturn(g, WorldData.Locations[0].id, "relic", "1", 1).id.ToString();
            if (kind == "double") { var e = g.ExpeditionById(int.Parse(arg)); e.report.claimed = false; e.report.loot["food"] = 50; }
            if (kind == "treat") { arg = Game.Ref(g.S.humans[0]); g.Injure(arg, 60); }
            Assert.AreEqual("Hardcore runs don't accept advert rewards.", g.RewardedBlocker(kind, arg));
            Assert.AreEqual(0, g.RewardedLeftToday());
            string before = TestKit.Json(g.S);
            Assert.IsFalse(g.GrantRewarded("hc-" + kind, kind, arg));
            Assert.AreEqual(before, TestKit.Json(g.S), "a refused reward changed the game");
            Assert.IsFalse(g.S.records.assisted);
            CollectionAssert.DoesNotContain(g.S.monet.grantedTokens, "hc-" + kind);

            // The very same offer is available in a standard game.
            var std = World(12).g;
            if (kind == "trim") arg = LongJob(std, 3600).id.ToString();
            if (kind == "double") { var e = CombatTests.FakeReturn(std, WorldData.Locations[0].id, "relic", "1", 1); e.report.claimed = false; e.report.loot["food"] = 50; arg = e.id.ToString(); }
            if (kind == "treat") { arg = Game.Ref(std.S.humans[0]); std.Injure(arg, 60); }
            Assert.IsNull(std.RewardedBlocker(kind, arg));
            Assert.IsNotEmpty(std.RewardedDescription(kind, arg));
            Assert.IsTrue(std.GrantRewarded("std-" + kind, kind, arg));
            Assert.IsTrue(std.S.records.assisted);
        }

        [Test]
        public void NoAdvertRewards_DuringTheTutorial()
        {
            var raw = new Sim(13);
            raw.Tick();
            Assert.AreEqual("Not yet.", raw.g.RewardedBlocker("crate", ""));
            Assert.IsFalse(raw.g.GrantRewarded("t", "crate", ""));
            Assert.IsFalse(raw.g.S.records.assisted);
        }

        [Test]
        public void TrimmingATimer_CutsAQuarter_UpToHalfAnHour_Once()
        {
            var g = World(14).g;
            // Short timer: a quarter plus thirty seconds.
            var j = LongJob(g, 1000);
            StringAssert.Contains("knock", g.RewardedDescription("trim", j.id.ToString()));
            Assert.IsTrue(g.GrantRewarded("trim-1", "trim", j.id.ToString()));
            Assert.AreEqual(1000 - (1000 * B.adSkipFraction + 30), (j.end - g.S.clock) / 1000.0, 0.01);
            Assert.IsTrue(j.adBoosted);
            Assert.AreEqual("Already sped up once.", g.RewardedBlocker("trim", j.id.ToString()));
            long end = j.end;
            Assert.IsFalse(g.GrantRewarded("trim-2", "trim", j.id.ToString()));
            Assert.AreEqual(end, j.end);
            // Long timer: never more than the maximum.
            var big = LongJob(g, 10 * 3600);
            Assert.IsTrue(g.GrantRewarded("trim-3", "trim", big.id.ToString()));
            Assert.AreEqual(10 * 3600 - B.adSkipMaxMin * 60, (big.end - g.S.clock) / 1000.0, 0.01);
            // Nearly done, finished or imaginary jobs: nothing to do.
            var tiny = LongJob(g, 45);
            Assert.AreEqual("It's nearly done anyway.", g.RewardedBlocker("trim", tiny.id.ToString()));
            var done = LongJob(g, 600); done.done = true;
            Assert.AreEqual("Nothing to speed up.", g.RewardedBlocker("trim", done.id.ToString()));
            Assert.AreEqual("Nothing to speed up.", g.RewardedBlocker("trim", "424242"));
            Assert.AreEqual("Nothing to speed up.", g.RewardedBlocker("trim", "abc"));
            Assert.AreEqual(0, g.TrimJob(null), 1e-9); Assert.AreEqual(0, g.TrimJob(done), 1e-9);
        }

        [Test]
        public void DoublingAnExpedition_DoublesBasicsOnly_Once()
        {
            var g = World(15).g;
            var e = CombatTests.FakeReturn(g, WorldData.Locations[0].id, "relic", "3", 5);
            e.report.claimed = false;
            string[] basics = { "food", "water", "scrap", "materials", "vouchers", "ammo", "medicine" };
            string[] precious = { "dna", "data", "circuits", "biomass" };
            foreach (string r in basics) e.report.loot[r] = 40;
            foreach (string r in precious) e.report.loot[r] = 40;
            e.report.stock["net"] = 2; e.report.itemDefs.Add(ItemData.All[0].id); e.report.itemRarity.Add(1);
            StringAssert.Contains("Specimens, DNA and items are unaffected", g.RewardedDescription("double", e.id.ToString()));
            Assert.IsTrue(g.GrantRewarded("dbl-1", "double", e.id.ToString()));
            foreach (string r in basics) Assert.AreEqual(80, e.report.loot[r], r);
            foreach (string r in precious) Assert.AreEqual(40, e.report.loot[r], r + " must not be doubled");
            Assert.AreEqual(2, e.report.stock["net"]); Assert.AreEqual(1, e.report.itemDefs.Count); Assert.AreEqual(1, e.report.decisions.Count);
            Assert.IsTrue(e.doubled);
            Assert.AreEqual("Already doubled.", g.RewardedBlocker("double", e.id.ToString()));
            Assert.IsFalse(g.GrantRewarded("dbl-2", "double", e.id.ToString()));
            foreach (string r in basics) Assert.AreEqual(80, e.report.loot[r], r);
            // What is claimed is what the (doubled) report says.
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            Assert.IsTrue(g.ClaimExpedition(e));
            foreach (string r in basics) Assert.AreEqual(80, g.Res(r), 1e-6, r);
            foreach (string r in precious) Assert.AreEqual(40, g.Res(r), 1e-6, r);
            Assert.AreEqual("Nothing to double.", g.RewardedBlocker("double", e.id.ToString()));
            Assert.AreEqual("Nothing to double.", g.RewardedBlocker("double", "999999"));
            // Not before the squad is home.
            var away = g.SendExpedition(WorldData.Locations[0].id, g.BestSquad(1), 0, "scavenge", "balanced");
            Assert.AreEqual("Nothing to double.", g.RewardedBlocker("double", away.id.ToString()));
        }

        [Test]
        public void TheSupplyDrop_AndTheFirstAidOffer()
        {
            var sim = World(16);
            var g = sim.g;
            g.S.day.survivalDay = 10;
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            Assert.IsTrue(g.GrantRewarded("crate-1", "crate", ""));
            double scale = 1.0 + 0.05 * 10;
            Assert.AreEqual(Math.Round(80 * scale), g.Res("food"), 1e-6); Assert.AreEqual(Math.Round(80 * scale), g.Res("water"), 1e-6);
            Assert.AreEqual(Math.Round(60 * scale), g.Res("scrap"), 1e-6); Assert.AreEqual(Math.Round(40 * scale), g.Res("materials"), 1e-6);
            foreach (string r in new[] { "dna", "data", "vouchers", "circuits", "ammo", "medicine", "biomass" }) Assert.AreEqual(0, g.Res(r), 1e-9, "the supply drop is basics only");
            StringAssert.StartsWith("The next supply drop is in", g.RewardedBlocker("crate", ""));
            Assert.IsFalse(g.GrantRewarded("crate-2", "crate", ""));
            g.S.day.survivalDay = 500;
            g.S.cooldowns.Remove("adcrate");
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            Assert.IsTrue(g.GrantRewarded("crate-3", "crate", ""));
            Assert.AreEqual(Math.Round(80 * 4.0), g.Res("food"), 1e-6, "the drop stops growing after day 60");

            foreach (string u in new[] { Game.Ref(g.S.humans[0]), Game.Ref(g.S.aliens[0]), Game.Ref(g.S.robots[0]) })
            {
                Assert.AreEqual("Nobody needs patching up.", g.RewardedBlocker("treat", u));
                g.Injure(u, 60);
                long until = g.UnitInjuredUntil(u);
                Assert.Greater(until, g.S.clock);
                Assert.IsTrue(g.GrantRewarded("treat-" + u, "treat", u));
                Assert.AreEqual(g.S.clock + (until - g.S.clock) / 2, g.UnitInjuredUntil(u), "recovery is halved, not skipped");
                Assert.IsFalse(g.UnitReady(u));
            }
        }

        // ------------------------------------------------------------------ interstitial pacing

        static Sim ReadyForInterstitial(uint seed, string mode)
        {
            var sim = TestKit.Open(seed, mode);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            for (int i = 0; i < Balance.Cur.interstitialMinSessions; i++) sim.g.BeginSession();
            sim.Run(10 * 60 + 5, 5);
            return sim;
        }

        [Test]
        public void Interstitials_AreNeverShownEarly()
        {
            // During the tutorial: never, however long it takes.
            var raw = new Sim(20);
            for (int i = 0; i < 10; i++) raw.g.BeginSession();
            raw.Run(20 * 60, 10);
            Assert.IsFalse(raw.g.TutorialDone);
            Assert.IsFalse(raw.g.CanShowInterstitial(), "an advert during the tutorial");

            // Not in the first sessions, and not in the first ten minutes of play.
            var sim = TestKit.Open(21);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            var g = sim.g;
            int sessions = g.S.monet.sessions;
            sim.Run(15 * 60, 5);
            Assert.GreaterOrEqual(g.S.playedMs, 10 * 60000L);
            while (g.S.monet.sessions < B.interstitialMinSessions) { Assert.IsFalse(g.CanShowInterstitial(), "session " + g.S.monet.sessions); g.BeginSession(); }
            Assert.IsTrue(g.CanShowInterstitial());
            Assert.GreaterOrEqual(g.Stat("sessions"), g.S.monet.sessions - sessions);

            var young = TestKit.Open(22);
            for (int i = 0; i < 5; i++) young.g.BeginSession();
            young.Run(9 * 60, 5);
            Assert.IsFalse(young.g.CanShowInterstitial(), "less than ten minutes played");
            // Time away is not play.
            young.Jump(5 * 3600);
            Assert.Less(young.S.playedMs, 10 * 60000L);
            Assert.IsFalse(young.g.CanShowInterstitial());
            young.Run(70, 5);
            Assert.IsTrue(young.g.CanShowInterstitial());
        }

        [TestCase("standard")]
        [TestCase("hardcore")]     // pinned: interstitial pacing is identical in Hardcore (only REWARDED adverts are refused there)
        public void Interstitials_RespectTheCooldown_TheDailyCap_AndTheMoment(string mode)
        {
            var sim = ReadyForInterstitial(23, mode);
            var g = sim.g;
            Assert.AreEqual(mode == "hardcore", g.Hardcore);
            Assert.IsTrue(g.CanShowInterstitial());
            int shown = 0;
            for (int i = 0; i < B.interstitialDailyCap; i++)
            {
                Assert.IsTrue(g.CanShowInterstitial(), "advert " + (i + 1));
                g.NoteInterstitialShown(); shown++;
                Assert.IsFalse(g.CanShowInterstitial(), "two adverts back to back");
                sim.Run(B.interstitialCooldownMin * 60 - 30, 30);
                Assert.IsFalse(g.CanShowInterstitial(), "inside the cooldown");
                sim.Run(40, 5);
            }
            Assert.AreEqual(B.interstitialDailyCap, g.S.monet.interstitialsToday);
            Assert.IsFalse(g.CanShowInterstitial(), "past the daily cap");
            sim.Run(3600, 30);
            Assert.IsFalse(g.CanShowInterstitial(), "still past the daily cap an hour later");
            Assert.AreEqual(shown, g.Stat("ads.interstitial"), 1e-9);
            // Tomorrow the count starts again.
            sim.Jump(Day);
            Assert.AreEqual(0, g.S.monet.interstitialsToday);
            Assert.IsTrue(g.CanShowInterstitial());

            // Never in the middle of a fight.
            TestKit.AddRoom(g, "security");
            var b = g.StartBattle("patrol", "", g.BestSquad(2));
            Assert.IsNotNull(b);
            Assert.IsFalse(g.CanShowInterstitial(), "an advert during a battle");
            g.AutoResolve();
            Assert.IsTrue(g.CanShowInterstitial());

            // Supporters never see one; a refund brings them back.
            g.GrantProduct("supporter");
            Assert.IsFalse(g.CanShowInterstitial());
            sim.Jump(3 * Day); sim.Run(60, 5);
            Assert.IsFalse(g.CanShowInterstitial());
            g.RevokeProduct("supporter");
            Assert.IsTrue(g.CanShowInterstitial());

            // And not once a run is over.
            TestKit.Call(g, "EndRun", "Test.");
            Assert.IsFalse(g.CanShowInterstitial());
        }

        [Test]
        public void AfterARestart_AdvertPacingWorksOnTheNewRun()
        {
            // Regression: the old run's advert timestamp (on the old game clock) was carried into the new run,
            // whose clock starts again from zero, silencing interstitials for as long as the old run had lasted.
            var sim = ReadyForInterstitial(24, "standard");
            var old = sim.g;
            sim.Jump(Day); sim.Jump(Day); sim.Run(60, 5);
            Assert.IsTrue(old.CanShowInterstitial());
            old.NoteInterstitialShown();
            Assert.Greater(old.S.monet.lastInterstitialAt, 20 * 60000L);
            Assert.IsTrue(old.GrantRewarded("old-run", "crate", ""));
            int rewarded = old.S.monet.rewardedToday, shownToday = old.S.monet.interstitialsToday;
            long oldStamp = old.S.monet.lastInterstitialAt;

            var g = Game.Restart(old, 99, sim.wall, sim.local, "standard");
            var s2 = new Sim(g, sim.wall, sim.local);
            s2.Tick();
            Assert.IsFalse(g.CanShowInterstitial(), "nothing during the new tutorial");
            g.SkipTutorial();
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            s2.Run(9 * 60, 5);
            Assert.IsFalse(g.CanShowInterstitial(), "nothing in the first ten minutes of the new run");
            s2.Run(90, 5);
            Assert.Less(g.S.clock, oldStamp, "the new clock is far behind the old one (or this test proves nothing)");
            Assert.IsTrue(g.CanShowInterstitial(), "interstitials never came back after a restart");
            // The day's allowances were not reset by restarting.
            Assert.AreEqual(shownToday, g.S.monet.interstitialsToday);
            Assert.AreEqual(rewarded, g.S.monet.rewardedToday);
            Assert.IsFalse(g.GrantRewarded("old-run", "crate", ""), "a token from the previous run paid again");
            Assert.IsFalse(g.S.records.assisted);
        }

        // ------------------------------------------------------------------ nothing random is sold

        [Test]
        public void AdvertsAndPurchases_NeverChangeARoll()
        {
            // A mutation that has been started has its outcome fixed. Buying everything and trimming the timer changes only the wait.
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab > 0) { c = x; break; }
            var a = World(30); var b = World(30);
            MutationResult[] results = new MutationResult[2];
            int k = 0;
            foreach (var sim in new[] { a, b })
            {
                var g = sim.g;
                var alien = g.S.aliens[0];
                g.S.stock[c.id] = 2; g.S.res["dna"] = 500;
                var j = g.StartMutation(alien, c.id);
                Assert.IsNotNull(j, g.PreviewMutation(alien, c.id).blocker);
                if (k == 1)
                {
                    foreach (var p in MetaData.Products) g.GrantProduct(p.id);
                    Assert.IsTrue(g.GrantRewarded("roll-1", "trim", j.id.ToString()));
                    Assert.IsTrue(g.GrantRewarded("roll-2", "crate", ""));
                }
                sim.Jump((j.end - g.S.clock) / 1000.0 + 1);
                Assert.IsTrue(j.done);
                results[k++] = g.RevealMutation(j);
            }
            Assert.AreEqual(results[0].newGene, results[1].newGene, "an advert changed the result of a mutation");
            Assert.AreEqual(results[0].slot, results[1].slot);
            Assert.AreEqual(results[0].rare, results[1].rare);
            CollectionAssert.AreEqual(results[0].sideEffects, results[1].sideEffects);
            Assert.AreEqual(results[0].instabAfter, results[1].instabAfter, 1e-4);
            Assert.AreEqual(Area69.Json.Write(a.g.S.aliens[0].genome), Area69.Json.Write(b.g.S.aliens[0].genome));

            // Breeding: the egg is the same egg.
            var c1 = World(31); var c2 = World(31);
            Alien[] kids = new Alien[2]; k = 0;
            foreach (var sim in new[] { c1, c2 })
            {
                var g = sim.g;
                var mum = g.S.aliens[0]; var dad = TestKit.AddAlien(g, mum.species, 4321, 5);
                mum.level = 5; mum.instability = 0; dad.instability = 0;
                foreach (var r in RoomData.Resources) g.S.res[r.id] = 5000;
                var j = g.StartBreeding(mum, dad);
                Assert.IsNotNull(j, g.PreviewBreeding(mum, dad).blocker);
                if (k == 1) { g.GrantProduct("supporter"); Assert.IsTrue(g.GrantRewarded("egg-1", "trim", j.id.ToString())); }
                sim.Jump((j.end - g.S.clock) / 1000.0 + 1);
                kids[k++] = g.Hatch(j);
            }
            Assert.IsNotNull(kids[0]); Assert.IsNotNull(kids[1]);
            Assert.AreEqual(Area69.Json.Write(kids[0].genome), Area69.Json.Write(kids[1].genome), "an advert changed what hatched");
            Assert.AreEqual(kids[0].persona, kids[1].persona);

            // Capture: the net lands (or does not) regardless.
            for (uint seed = 1; seed <= 12; seed++)
            {
                var d1 = World(32).g; var d2 = World(32).g;
                bool[] caught = new bool[2]; k = 0;
                foreach (var g in new[] { d1, d2 })
                {
                    var e = CombatTests.FakeReturn(g, WorldData.Locations[0].id, "capture", SpeciesData.All[5].id, seed * 31);
                    g.S.stock["net"] = 1;
                    if (k == 1) { foreach (var p in MetaData.Products) g.GrantProduct(p.id); g.GrantRewarded("cap-" + seed, "crate", ""); }
                    int before = g.S.aliens.Count;
                    g.ResolveDecision(e, 0, 0);
                    caught[k++] = g.S.aliens.Count > before;
                }
                Assert.AreEqual(caught[0], caught[1], "seed " + seed + ": an advert or purchase changed a capture roll");
            }
        }

        [Test]
        public void NoOfferSellsAnOutcome()
        {
            // The complete list of things an advert can do; none of them is a specimen, a gene, an item or a roll.
            var g = World(33).g;
            foreach (string kind in new[] { "mutate", "breed", "capture", "specimen", "gene", "item", "reroll", "loot", "xp", "skip", "revive", "win" })
            {
                Assert.AreEqual("Unknown offer.", g.RewardedBlocker(kind, "1"), kind);
                Assert.IsFalse(g.GrantRewarded("x-" + kind, kind, "1"));
                Assert.AreEqual("", g.RewardedDescription(kind, "1"));
            }
            int aliens = g.S.aliens.Count, items = g.S.items.Count; string codex = Area69.Json.Write(g.S.codex);
            string genomes = ""; foreach (var a in g.S.aliens) genomes += Area69.Json.Write(a.genome);
            var j = new Job { id = g.NewId(), kind = "test", start = g.S.clock, end = g.S.clock + 3600000 }; g.S.jobs.Add(j);
            var e = CombatTests.FakeReturn(g, WorldData.Locations[0].id, "relic", "1", 1); e.report.claimed = false; e.report.loot["food"] = 10;
            g.Injure(Game.Ref(g.S.aliens[0]), 30);
            Assert.IsTrue(g.GrantRewarded("a", "trim", j.id.ToString()));
            Assert.IsTrue(g.GrantRewarded("b", "double", e.id.ToString()));
            Assert.IsTrue(g.GrantRewarded("c", "crate", ""));
            Assert.IsTrue(g.GrantRewarded("d", "treat", Game.Ref(g.S.aliens[0])));
            Assert.AreEqual(aliens, g.S.aliens.Count); Assert.AreEqual(items, g.S.items.Count);
            Assert.AreEqual(codex, Area69.Json.Write(g.S.codex));
            string after = ""; foreach (var a in g.S.aliens) after += Area69.Json.Write(a.genome);
            Assert.AreEqual(genomes, after);
            Assert.AreEqual(4, g.Stat("ads.rewarded"), 1e-9);
        }
    }
}
