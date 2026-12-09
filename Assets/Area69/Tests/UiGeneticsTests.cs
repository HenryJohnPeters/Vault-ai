using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using Area69.Art;
using Area69.UI;

namespace Area69.Tests
{
    /// <summary>
    /// Specimens, the Genetics Laboratory (forecast, stabiliser, reveal), the Breeding Chamber, the Codex and the
    /// share card, driven headless the way a host drives them: render the tree, find a node by id, call its onClick.
    /// Setup may reach into the Game (rooms and specimens are conjured); every flow under test goes through the
    /// screens, and is then checked against what the Game says happened.
    /// </summary>
    [TestFixture]
    public class UiGeneticsTests
    {
        // ------------------------------------------------------------------ helpers

        static readonly string[] screens = { "specimens", "genetics", "breeding", "codex", "sharecard" };
        static readonly string[] dossierTabs = { "file", "genome", "role", "care", "history" };
        static readonly string[] codexTabs = { "species", "genes", "synergies", "catalysts", "hostiles" };

        static UiApp AppOn(Sim sim, out UiTests.Plat p) { return UiTests.AppOnBot(new SimBot(sim.g, sim.wall, sim.local), out p); }

        static void SetPrefs(UiApp app, UiTests.Plat p, bool large, bool reduced)
        {
            app.Prefs.largeText = large; app.Prefs.reducedMotion = reduced;
            app.P.ApplySettings(app.Prefs);
            UiTests.Step(app, p);
        }

        static List<VNode> WithPrefix(UiApp app, string prefix)
        {
            var all = UiTests.Nodes(app);
            var l = new List<VNode>();
            for (int i = 0; i < all.Count; i++) if (all[i].id != null && all[i].id.StartsWith(prefix, StringComparison.Ordinal)) l.Add(all[i]);
            return l;
        }

        static string TextOf(VNode n)
        {
            var all = new List<VNode>();
            UiTests.Flatten(n, all);
            string s = "";
            for (int i = 0; i < all.Count; i++) if (!string.IsNullOrEmpty(all[i].text)) s += (s.Length > 0 ? " " : "") + all[i].text;
            return s;
        }

        static void MustTap(UiApp app, UiTests.Plat p, string id)
        {
            var n = UiTests.Find(app, id);
            Assert.NotNull(n, "node '" + id + "' is on screen (" + app.CurrentScreen + ", modal '" + app.TopModal + "')");
            Assert.IsFalse(n.disabled, "'" + id + "' is enabled");
            Assert.IsTrue(UiTests.Tap(app, p, id), "tapped " + id);
        }

        static List<Job> Jobs(Game g, string kind)
        {
            var l = new List<Job>();
            for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == kind) l.Add(g.S.jobs[i]);
            return l;
        }

        /// <summary>Lets the clock run until the job is ready (setup: nobody wants to watch a tank for an hour).</summary>
        static void Finish(UiApp app, UiTests.Plat p, Job j)
        {
            for (int i = 0; i < 4000 && !j.done; i++) { p.Advance(30); UiTests.Step(app, p, 0.3); }
            Assert.IsTrue(j.done, j.kind + " job finishes");
        }

        /// <summary>A specimen and a real (unstable) catalyst the Game will accept right now.</summary>
        static bool FindExperiment(Game g, out Alien subject, out CatalystDef cat, int skipAlien = -1)
        {
            for (int i = 0; i < g.S.aliens.Count; i++)
            {
                var a = g.S.aliens[i];
                if (a.id == skipAlien) continue;
                for (int c = 0; c < GeneData.Catalysts.Count; c++)
                {
                    var k = GeneData.Catalysts[c];
                    if (k.instab <= 0 || !g.CatalystUnlocked(k)) continue;
                    if (g.PreviewMutation(a, k.id).blocker == null) { subject = a; cat = k; return true; }
                }
            }
            subject = null; cat = null;
            return false;
        }

        static Job StartExperiment(UiApp app, UiTests.Plat p, int skipAlien = -1)
        {
            Alien a; CatalystDef c;
            Assert.IsTrue(FindExperiment(app.G, out a, out c, skipAlien), "some specimen can be mutated");
            var j = app.G.StartMutation(a, c.id);
            Assert.NotNull(j, "mutation started");
            UiTests.Step(app, p);
            return j;
        }

        /// <summary>The system Back key. If DAVE happens to be talking, Back dismisses him first, as it does for a player.</summary>
        static void Back(UiApp app, UiTests.Plat p)
        {
            for (int i = 0; i < 4 && UiTests.Find(app, "dave.bubble") != null; i++) { app.OnBack(); UiTests.Step(app, p); }
            app.OnBack(); UiTests.Step(app, p);
        }

        static int RosterTiles(UiApp app)
        {
            var l = WithPrefix(app, "spec.");
            int n = 0;
            for (int i = 0; i < l.Count; i++) if (l[i].id.Length > 5 && char.IsDigit(l[i].id[5])) n++;
            return n;
        }

        /// <summary>Walks every screen of this department, and everything that opens from them, validating each tree.</summary>
        static void Tour(UiApp app, UiTests.Plat p, string label)
        {
            var g = app.G;
            for (int s = 0; s < screens.Length; s++)
            {
                app.CloseAllModals();
                app.Go(screens[s]);
                UiTests.Step(app, p);
                UiTests.Validate(app, label + " " + screens[s]);
                if (app.CurrentScreen != screens[s]) continue;          // locked: the app said why and stayed put

                if (screens[s] == "specimens")
                {
                    string[] filters = { "free", "busy", "trouble", "fav", "all" };
                    for (int f = 0; f < filters.Length; f++) { MustTap(app, p, "tab.specfilter." + filters[f]); UiTests.Validate(app, label + " roster " + filters[f]); }
                    MustTap(app, p, "btn.spec.sort"); UiTests.Validate(app, label + " sort picker"); app.CloseAllModals(); UiTests.Step(app, p);
                    for (int i = 0; i < g.S.aliens.Count && i < 5; i++)
                    {
                        int id = g.S.aliens[i].id;
                        app.OpenSpecimen(id);
                        UiTests.Step(app, p);
                        for (int t = 0; t < dossierTabs.Length; t++) { MustTap(app, p, "tab.spec." + dossierTabs[t]); UiTests.Validate(app, label + " dossier " + dossierTabs[t]); }
                        MustTap(app, p, "tab.spec.genome");
                        var genes = WithPrefix(app, "gene.");
                        if (genes.Count > 0) { UiTests.Tap(app, p, genes[0].id); UiTests.Validate(app, label + " gene info"); app.CloseAllModals(); UiTests.Step(app, p); }
                        MustTap(app, p, "tab.spec.role");
                        if (UiTests.Find(app, "btn.spec.gear") != null) { UiTests.Tap(app, p, "btn.spec.gear"); UiTests.Validate(app, label + " gear picker"); app.CloseAllModals(); UiTests.Step(app, p); }
                        MustTap(app, p, "btn.spec.rename"); UiTests.Validate(app, label + " renaming");
                        Back(app, p);
                    }
                }
                else if (screens[s] == "genetics")
                {
                    var cats = WithPrefix(app, "cat.");
                    for (int i = 0; i < cats.Count; i++) { UiTests.Tap(app, p, cats[i].id); UiTests.Validate(app, label + " forecast " + cats[i].id); }
                    if (UiTests.Find(app, "btn.mutate.subject") != null) { UiTests.Tap(app, p, "btn.mutate.subject"); UiTests.Validate(app, label + " subject picker"); app.CloseAllModals(); UiTests.Step(app, p); }
                }
                else if (screens[s] == "breeding")
                {
                    UiTests.Tap(app, p, "btn.breed.a"); UiTests.Validate(app, label + " parent picker"); app.CloseAllModals(); UiTests.Step(app, p);
                }
                else if (screens[s] == "codex")
                {
                    for (int t = 0; t < codexTabs.Length; t++)
                    {
                        MustTap(app, p, "tab.codex." + codexTabs[t]);
                        UiTests.Validate(app, label + " codex " + codexTabs[t]);
                        string prefix = codexTabs[t] == "species" ? "codex.sp." : codexTabs[t] == "genes" ? "codex.gene." : codexTabs[t] == "hostiles" ? "codex.en." : null;
                        if (prefix == null) continue;
                        var entries = WithPrefix(app, prefix);
                        if (codexTabs[t] == "hostiles" && g.S.codex.seenEnemies.Count == 0) Assert.AreEqual(0, entries.Count, "a clean sheet shows the empty state instead");
                        else Assert.Greater(entries.Count, 0, "the " + codexTabs[t] + " page lists its entries, met or not");
                        for (int i = 0; i < entries.Count; i += Math.Max(1, entries.Count / 6))
                        {
                            UiTests.Tap(app, p, entries[i].id);
                            UiTests.Validate(app, label + " codex entry " + entries[i].id);
                            app.CloseAllModals(); UiTests.Step(app, p);
                        }
                    }
                }
                else if (screens[s] == "sharecard")
                {
                    MustTap(app, p, "tab.share.facility"); UiTests.Validate(app, label + " facility card");
                    if (g.S.aliens.Count > 0)
                    {
                        MustTap(app, p, "tab.share.specimen"); UiTests.Validate(app, label + " specimen card");
                        MustTap(app, p, "btn.share.pick"); UiTests.Validate(app, label + " share picker"); app.CloseAllModals(); UiTests.Step(app, p);
                    }
                }
            }
            app.CloseAllModals();
            app.Home();
            UiTests.Step(app, p);
        }

        // ------------------------------------------------------------------ every screen, every state

        [Test]
        public void ScreensRenderOnAFreshFacility()
        {
            UiTests.Plat p;
            var sim = TestKit.Open(11);
            sim.g.S.arrivals.Clear();   // this test wants a genuinely empty containment wing
            TestKit.ResearchAll(sim.g);
            TestKit.Need(sim.g, "contain"); TestKit.Need(sim.g, "genelab"); TestKit.Need(sim.g, "breeding");
            var app = AppOn(sim, out p);
            Assert.AreEqual(0, app.G.S.aliens.Count, "nobody in the cells yet");
            Tour(app, p, "fresh");

            // nothing to work on: the lab and the chamber say so, and the dead buttons explain themselves
            app.Go("genetics"); UiTests.Step(app, p);
            Assert.AreEqual("genetics", app.CurrentScreen);
            var start = UiTests.Find(app, "btn.mutate.start");
            Assert.NotNull(start); Assert.IsTrue(start.disabled, "no specimen, no experiment");
            int toasts = app.ToastCount;
            UiTests.Tap(app, p, "btn.mutate.start");
            Assert.Greater(app.ToastCount, toasts, "a disabled button says why when tapped");
            Assert.IsNotEmpty(app.LastToast);

            app.Go("breeding"); UiTests.Step(app, p);
            var breed = UiTests.Find(app, "btn.breed.start");
            Assert.NotNull(breed); Assert.IsTrue(breed.disabled);
            UiTests.Tap(app, p, "btn.breed.start");
            Assert.IsNotEmpty(app.LastToast);

            app.Go("specimens"); UiTests.Step(app, p);
            Assert.AreEqual(0, RosterTiles(app), "an empty roster has no tiles");
            Assert.NotNull(UiTests.Find(app, "btn.spec.tofacility"), "the empty roster offers a way back to the bunker");
        }

        [Test]
        public void ScreensRenderOnABrandNewGameWithTheTutorialRunning()
        {
            var p = new UiTests.Plat();
            var app = UiTests.NewGame(p);
            Tour(app, p, "minute one");
        }

        [Test]
        public void ScreensRenderMidGame()
        {
            UiTests.Plat p;
            var app = UiTests.AppOnBot(TestKit.MidGame(4242, 4), out p);
            Tour(app, p, "mid");
            app.CanvasWidth = 1560; app.SafeLeft = 44; app.SafeRight = 44; app.SafeBottom = 20;
            UiTests.Step(app, p);
            Tour(app, p, "mid wide");
        }

        [Test]
        public void ScreensRenderLateGameAtBothWidthsAndWithAccessibilityOptions()
        {
            UiTests.Plat p;
            var sim = TestKit.RichWorld(23);
            // a long name, an unstable favourite and something in every tank
            sim.g.RenameAlien(sim.g.S.aliens[0], "Lord Squelchington");
            sim.g.S.aliens[1].instability = 88; sim.g.S.aliens[1].favourite = true;
            var app = AppOn(sim, out p);
            var cooking = StartExperiment(app, p);
            Tour(app, p, "late");
            Finish(app, p, cooking);
            Tour(app, p, "late, tank ready");

            app.CanvasWidth = 1560; app.SafeLeft = 44; app.SafeRight = 44; app.SafeBottom = 20;
            UiTests.Step(app, p);
            Tour(app, p, "late wide");

            SetPrefs(app, p, true, false);
            Tour(app, p, "late large text");
            SetPrefs(app, p, true, true);
            Tour(app, p, "late large text reduced motion");
            SetPrefs(app, p, false, false);
        }

        // ------------------------------------------------------------------ the mutation flow

        [Test]
        public void MutationFromRosterToRevealThroughTheScreens()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(31), out p);
            var g = app.G;
            Alien a; CatalystDef cat;
            Assert.IsTrue(FindExperiment(g, out a, out cat));
            int stockBefore = g.Stock(cat.id), mutationsBefore = a.mutations;
            double statBefore = g.Stat("mutations");

            // roster -> dossier -> laboratory
            app.Go("specimens"); UiTests.Step(app, p);
            MustTap(app, p, "spec." + a.id);
            Assert.NotNull(UiTests.Find(app, "tab.spec.file"), "the dossier opened");
            MustTap(app, p, "btn.spec.mutate");
            Assert.AreEqual("genetics", app.CurrentScreen);

            // choose the catalyst, read the forecast, commit
            MustTap(app, p, "cat." + cat.id);
            UiTests.Validate(app, "forecast");
            var preview = g.PreviewMutation(a, cat.id);
            string screenText = TextOf(app.Render());
            StringAssert.Contains(Kit.Chance(preview.sideChance), screenText, "the forecast shows the Game's own side-effect chance");
            MustTap(app, p, "btn.mutate.start");
            var jobs = Jobs(g, "mutate");
            Assert.AreEqual(1, jobs.Count, "one experiment is running");
            var job = jobs[0];
            Assert.AreEqual(Game.Ref(a), job.unit); Assert.AreEqual(cat.id, job.def);
            Assert.AreEqual(stockBefore - 1, g.Stock(cat.id), "one dose used");
            Assert.IsNull(UiTests.Find(app, "btn.reveal." + job.id), "nothing to open while it cooks");

            // steady it with the calm checklist, faultlessly
            MustTap(app, p, "btn.stabilise." + job.id);
            Assert.AreEqual("", app.StabiliserMode, "the briefing comes first");
            UiTests.Validate(app, "stabiliser briefing");
            MustTap(app, p, "btn.stab.calm");
            Assert.AreEqual("calm", app.StabiliserMode);
            for (int round = 0; round < 3; round++)
            {
                var order = new List<string>();
                var seq = WithPrefix(app, "stab.seq.");
                Assert.GreaterOrEqual(seq.Count, 3, "DAVE reads out a sequence");
                for (int i = 0; i < seq.Count; i++) order.Add(seq[i].text);
                UiTests.Validate(app, "checklist reading " + round);
                MustTap(app, p, "btn.stab.tap");
                Assert.AreEqual(0, WithPrefix(app, "stab.seq.").Count, "the order is hidden once play begins");
                for (int i = 0; i < order.Count; i++)
                {
                    string valve = null;
                    for (int v = 0; v < 4; v++) if (TextOf(UiTests.Find(app, "btn.stab.v" + v)) == order[i]) valve = "btn.stab.v" + v;
                    Assert.NotNull(valve, "a valve called " + order[i]);
                    MustTap(app, p, valve);
                }
                UiTests.Validate(app, "checklist played " + round);
                if (round < 2) MustTap(app, p, "btn.stab.tap");
            }
            Assert.AreEqual("done", app.StabiliserMode);
            Assert.IsTrue(job.bonusUsed);
            Assert.AreEqual(1f, job.bonus, 1e-4, "a faultless checklist is a perfect score");
            Assert.IsTrue(p.log.Contains("sfx skill"), "a perfect run is celebrated");
            UiTests.Validate(app, "stabiliser result");
            MustTap(app, p, "btn.stab.done");
            Assert.AreEqual("none", app.StabiliserMode);

            // one go each
            int toasts = app.ToastCount;
            if (UiTests.Find(app, "btn.stabilise." + job.id) != null)
            {
                UiTests.Tap(app, p, "btn.stabilise." + job.id);
                Assert.AreEqual("none", app.StabiliserMode, "a second attempt is refused");
                Assert.Greater(app.ToastCount, toasts);
            }

            // wait, open the tank, watch the ceremony
            Finish(app, p, job);
            app.CloseAllModals(); UiTests.Step(app, p);
            MustTap(app, p, "btn.reveal." + job.id);
            Assert.IsTrue(app.RevealShowing);
            Assert.NotNull(app.RevealResult);
            Assert.AreEqual(a.id, app.RevealResult.alienId);
            Assert.IsTrue(app.RevealResult.perfect, "the Game recorded the steady hands");
            Assert.NotNull(UiTests.Find(app, "btn.reveal.skip"), "the build-up plays first");
            Assert.IsNull(UiTests.Find(app, "btn.reveal.ok"));
            UiTests.Validate(app, "reveal build-up");
            MustTap(app, p, "btn.reveal.skip");
            Assert.NotNull(UiTests.Find(app, "btn.reveal.ok"), "the result is on screen");
            UiTests.Validate(app, "reveal");
            StringAssert.Contains(a.name, TextOf(app.Render()));
            Assert.AreEqual(mutationsBefore + 1, a.mutations);
            Assert.AreEqual(statBefore + 1, g.Stat("mutations"), 1e-6);
            Assert.AreEqual(0, Jobs(g, "mutate").Count, "the tank is free again");

            // share from the reveal and come back to it
            MustTap(app, p, "btn.reveal.share");
            Assert.AreEqual("sharecard", app.CurrentScreen);
            UiTests.Validate(app, "share from reveal");
            for (int i = 0; i < 3 && app.CurrentScreen == "sharecard"; i++) Back(app, p);
            Assert.AreEqual("genetics", app.CurrentScreen);
            Assert.IsTrue(app.RevealShowing, "the ceremony is still there after sharing");
            MustTap(app, p, "btn.reveal.ok");
            Assert.IsFalse(app.RevealShowing);
            Assert.NotNull(UiTests.Find(app, "btn.mutate.start"), "back at the bench");
        }

        [Test]
        public void RevealBuildUpEndsOnItsOwnAndBackNeverSkipsTheResult()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(32), out p);
            var job = StartExperiment(app, p);
            Finish(app, p, job);
            app.Go("genetics"); UiTests.Step(app, p);
            MustTap(app, p, "btn.reveal." + job.id);
            Assert.NotNull(UiTests.Find(app, "btn.reveal.skip"));
            Back(app, p);
            Assert.IsTrue(app.RevealShowing, "the first Back opens the tank rather than discarding the result");
            Assert.NotNull(UiTests.Find(app, "btn.reveal.ok"));
            Back(app, p);
            Assert.IsFalse(app.RevealShowing, "the second Back closes the ceremony");
            Assert.AreEqual("genetics", app.CurrentScreen);

            var job2 = StartExperiment(app, p);
            Finish(app, p, job2);
            MustTap(app, p, "btn.reveal." + job2.id);
            for (int i = 0; i < 60 && UiTests.Find(app, "btn.reveal.ok") == null; i++) UiTests.Step(app, p, 0.1);
            Assert.NotNull(UiTests.Find(app, "btn.reveal.ok"), "the build-up finishes by itself within a few seconds");
            MustTap(app, p, "btn.reveal.file");
            Assert.AreEqual("specimens", app.CurrentScreen, "Open File leads to the dossier");
            Assert.IsFalse(app.RevealShowing);
        }

        [Test]
        public void StabiliserScoreIsFairAndMonotonic()
        {
            Assert.AreEqual(1f, UiApp.StabiliserScore(0.5f, 0.5f, 0.2f), 1e-5, "dead centre");
            Assert.AreEqual(1f, UiApp.StabiliserScore(0.53f, 0.5f, 0.2f), 1e-5, "anywhere in the bright core");
            Assert.AreEqual(0.7f, UiApp.StabiliserScore(0.6f, 0.5f, 0.2f), 1e-3, "the edge of the band");
            Assert.AreEqual(0f, UiApp.StabiliserScore(0.7f, 0.5f, 0.2f), 1e-3, "a band-width outside");
            Assert.AreEqual(0f, UiApp.StabiliserScore(0.95f, 0.5f, 0.2f), 1e-5, "miles off");
            Assert.AreEqual(UiApp.StabiliserScore(0.42f, 0.5f, 0.2f), UiApp.StabiliserScore(0.58f, 0.5f, 0.2f), 1e-5, "symmetrical");
            float last = 1f;
            for (int i = 0; i <= 100; i++)
            {
                float s = UiApp.StabiliserScore(0.5f + i * 0.004f, 0.5f, 0.2f);
                Assert.LessOrEqual(s, last + 1e-5f, "never better further out");
                Assert.GreaterOrEqual(s, 0f); Assert.LessOrEqual(s, 1f);
                last = s;
            }
        }

        /// <summary>Runs frames until the needle is at (or as far as possible from) the middle of the band.</summary>
        static void WaitForNeedle(UiApp app, UiTests.Plat p, bool onTarget)
        {
            for (int i = 0; i < 4000; i++)
            {
                float d = Math.Abs(app.StabiliserNeedleAt(app.Time) - app.StabiliserZoneCentre);
                if (onTarget ? d < app.StabiliserZoneWidth * 0.05f : d > app.StabiliserZoneWidth * 1.2f) return;
                UiTests.Step(app, p, 0.004);
            }
            Assert.Fail("the needle never got there");
        }

        [Test]
        public void NeedleStabiliserScoresTimingAndAppliesItToTheExperiment()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(33), out p);
            var g = app.G;
            var job = StartExperiment(app, p);
            app.Go("genetics"); UiTests.Step(app, p);
            float s0, r0, g0, s1, r1, g1;
            g.MutationRisks(job, 0f, out s0, out r0, out g0);
            g.MutationRisks(job, 1f, out s1, out r1, out g1);

            MustTap(app, p, "btn.stabilise." + job.id);
            string briefing = TextOf(app.Render());
            StringAssert.Contains(Kit.Chance(s0), briefing, "the briefing quotes the Game's odds if left alone");
            StringAssert.Contains(Kit.Chance(s1), briefing, "and after a perfect run");
            MustTap(app, p, "btn.stab.needle");
            Assert.AreEqual("needle", app.StabiliserMode);
            float lastWidth = 1f;
            for (int round = 0; round < 4; round++)
            {
                Assert.Less(app.StabiliserZoneWidth, lastWidth, "the band narrows every round");
                lastWidth = app.StabiliserZoneWidth;
                Assert.IsTrue(app.StabiliserZoneCentre - app.StabiliserZoneWidth / 2 > 0 && app.StabiliserZoneCentre + app.StabiliserZoneWidth / 2 < 1, "the band is wholly on the gauge");
                float before = app.StabiliserNeedleAt(app.Time);
                UiTests.Step(app, p, 0.05);
                Assert.AreNotEqual(before, app.StabiliserNeedleAt(app.Time), "the needle moves");
                UiTests.Validate(app, "needle round " + round);
                WaitForNeedle(app, p, true);
                MustTap(app, p, "btn.stab.tap");                 // LOCK
                if (round < 3)
                {
                    UiTests.Validate(app, "needle locked " + round);
                    MustTap(app, p, "btn.stab.tap");             // Next Round
                    Assert.AreEqual("needle", app.StabiliserMode);
                }
            }
            Assert.AreEqual("done", app.StabiliserMode);
            Assert.AreEqual(1f, job.bonus, 1e-4, "four dead-centre locks are a perfect score");
            float s, r, gg;
            g.MutationRisks(job, -1f, out s, out r, out gg);
            Assert.AreEqual(s1, s, 1e-5, "the experiment now carries the perfect-run odds");
            StringAssert.Contains(Kit.Chance(s), TextOf(app.Render()), "the result card shows the improved odds");
            MustTap(app, p, "btn.stab.done");

            // a second experiment, played badly: every lock wide of the band
            var job2 = StartExperiment(app, p, int.Parse(job.unit.Substring(1), CultureInfo.InvariantCulture));
            MustTap(app, p, "btn.stabilise." + job2.id);
            MustTap(app, p, "btn.stab.needle");
            for (int round = 0; round < 4; round++)
            {
                WaitForNeedle(app, p, false);
                MustTap(app, p, "btn.stab.tap");
                if (round < 3) MustTap(app, p, "btn.stab.tap");
            }
            Assert.AreEqual("done", app.StabiliserMode);
            Assert.IsTrue(job2.bonusUsed);
            Assert.AreEqual(0f, job2.bonus, 1e-4, "four wide locks earn nothing");
            UiTests.Validate(app, "shambolic result");
            MustTap(app, p, "btn.stab.done");
        }

        [Test]
        public void AbandoningTheStabiliserPartWayCountsTheRoundsNotPlayed()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(34), out p);
            var job = StartExperiment(app, p);
            app.Go("genetics"); UiTests.Step(app, p);

            // looking at the briefing and leaving costs nothing
            MustTap(app, p, "btn.stabilise." + job.id);
            MustTap(app, p, "btn.stab.cancel");
            Assert.IsFalse(job.bonusUsed, "Not Now keeps the attempt");

            MustTap(app, p, "btn.stabilise." + job.id);
            MustTap(app, p, "btn.stab.needle");
            WaitForNeedle(app, p, true);
            MustTap(app, p, "btn.stab.tap");
            MustTap(app, p, "btn.stab.cancel");
            Assert.AreEqual("none", app.StabiliserMode);
            Assert.IsTrue(job.bonusUsed, "walking out part-way spends the attempt");
            Assert.AreEqual(0.25f, job.bonus, 1e-3, "one perfect round of four");
            StringAssert.Contains("25%", app.LastToast);
        }

        [Test]
        public void ReducedMotionOffersTheChecklistFirstAndSkipsTheBuildUp()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(35), out p);
            SetPrefs(app, p, false, true);
            try
            {
                var job = StartExperiment(app, p);
                app.Go("genetics"); UiTests.Step(app, p);
                MustTap(app, p, "btn.stabilise." + job.id);
                StringAssert.Contains("btn-primary", UiTests.Find(app, "btn.stab.calm").cls, "the calm version is the main button");
                StringAssert.Contains("btn-secondary", UiTests.Find(app, "btn.stab.needle").cls, "the needle is still offered");
                MustTap(app, p, "btn.stab.cancel");
                Finish(app, p, job);
                MustTap(app, p, "btn.reveal." + job.id);
                Assert.IsTrue(app.RevealShowing);
                Assert.IsNull(UiTests.Find(app, "btn.reveal.skip"), "no build-up animation");
                Assert.NotNull(UiTests.Find(app, "btn.reveal.ok"), "straight to the result");
                var all = UiTests.Nodes(app);
                for (int i = 0; i < all.Count; i++) Assert.IsTrue(string.IsNullOrEmpty(all[i].anim), "no looping animation with reduced motion on (" + all[i].id + " has '" + all[i].anim + "')");
                UiTests.Validate(app, "reduced-motion reveal");
                MustTap(app, p, "btn.reveal.ok");
            }
            finally { SetPrefs(app, p, false, false); }
        }

        // ------------------------------------------------------------------ orientation

        [Test]
        public void TutorialMutateAndRevealStepsCanBeFinishedByFollowingTheCoach()
        {
            var p = new UiTests.Plat();
            var app = UiTests.NewGame(p);
            var g = app.G;
            int mutate = -1, reveal = -1;
            for (int i = 0; i < Tutorial.Steps.Count; i++) { if (Tutorial.Steps[i].id == "mutate") mutate = i; if (Tutorial.Steps[i].id == "reveal") reveal = i; }
            Assert.IsTrue(mutate >= 0 && reveal == mutate + 1);

            // setup: the steps before these are other people's screens
            TestKit.Need(g, "contain"); TestKit.Need(g, "genelab");
            TestKit.AddAlien(g, SpeciesData.All[0].id, 77);
            g.S.tutorial = mutate;
            app.CloseAllModals();
            UiTests.Step(app, p);
            Assert.AreEqual("mutate", g.TutorialStep.id);

            app.Go("genetics"); UiTests.Step(app, p);
            Assert.AreEqual("genetics", app.CurrentScreen);
            var seen = new List<string>();
            for (int guard = 0; guard < 80 && g.S.tutorial <= reveal; guard++)
            {
                app.Render();
                string target = app.TutorialHighlight;
                if (target == null)
                {
                    // the coach points at nothing only while the tank cooks, or while the ceremony has the floor
                    Assert.IsTrue(Jobs(g, "mutate").Count > 0 || app.RevealShowing, "the coach always has something to point at (step " + g.TutorialStep.id + ")");
                    p.Advance(app.RevealShowing ? 1 : 30); UiTests.Step(app, p, 0.3);
                    continue;
                }
                var node = UiTests.Find(app, target);
                Assert.NotNull(node, "the coach points at something that exists: " + target);
                Assert.IsFalse(node.disabled, "and that can be pressed: " + target);
                seen.Add(target);
                Assert.IsTrue(UiTests.Tap(app, p, target));
                if (app.RevealShowing && UiTests.Find(app, "btn.reveal.skip") != null) UiTests.Tap(app, p, "btn.reveal.skip");
            }
            Assert.Greater(g.S.tutorial, reveal, "both steps completed. Pressed: " + string.Join(", ", seen.ToArray()));
            Assert.Contains("btn.mutate.start", seen);
            Assert.IsTrue(seen.Exists(s => s.StartsWith("btn.stabilise.", StringComparison.Ordinal)), "the coach suggests steadying the tank while it cooks");
            Assert.IsTrue(seen.Exists(s => s.StartsWith("btn.reveal.", StringComparison.Ordinal)), "and then opening it");
            Assert.GreaterOrEqual(g.Stat("mutations"), 1);
        }

        // ------------------------------------------------------------------ breeding

        [Test]
        public void BreedingFromChoosingParentsToHatching()
        {
            UiTests.Plat p;
            var sim = TestKit.RichWorld(41);
            TestKit.AddAlien(sim.g, SpeciesData.All[0].id, 901, 5);
            TestKit.AddAlien(sim.g, SpeciesData.All[0].id, 902, 5);
            var app = AppOn(sim, out p);
            var g = app.G;
            Alien a = null, b = null;
            for (int i = 0; i < g.S.aliens.Count && a == null; i++)
                for (int k = i + 1; k < g.S.aliens.Count; k++)
                    if (g.PreviewBreeding(g.S.aliens[i], g.S.aliens[k]).blocker == null) { a = g.S.aliens[i]; b = g.S.aliens[k]; break; }
            Assert.NotNull(a, "some pair may breed");
            int before = g.S.aliens.Count;

            app.Go("breeding"); UiTests.Step(app, p);
            Assert.IsTrue(UiTests.Find(app, "btn.breed.start").disabled, "no pair yet");
            MustTap(app, p, "btn.breed.a");
            Assert.AreEqual("pick", app.TopModal);
            UiTests.Validate(app, "first parent picker");
            MustTap(app, p, "pick.a" + a.id);
            MustTap(app, p, "btn.breed.b");
            var self = UiTests.Find(app, "pick.a" + a.id);
            Assert.IsTrue(self == null || self.disabled, "a specimen cannot be paired with itself");
            MustTap(app, p, "pick.a" + b.id);
            UiTests.Validate(app, "breeding forecast");

            var preview = g.PreviewBreeding(a, b);
            string text = TextOf(app.Render());
            StringAssert.Contains(Kit.Chance(preview.mutationChance), text, "the forecast shows the Game's fresh-mutation chance");
            StringAssert.Contains(preview.childSpecies, text, "and what the child will be");
            MustTap(app, p, "btn.breed.start");
            var eggs = Jobs(g, "breed");
            Assert.AreEqual(1, eggs.Count, "an egg is in the incubator");
            UiTests.Validate(app, "incubating");
            Assert.IsNull(UiTests.Find(app, "btn.hatch." + eggs[0].id), "nothing to hatch yet");

            Finish(app, p, eggs[0]);
            app.CloseAllModals(); UiTests.Step(app, p);
            MustTap(app, p, "btn.hatch." + eggs[0].id);
            Assert.IsTrue(app.HatchShowing);
            Assert.AreEqual(before + 1, g.S.aliens.Count, "the Game hatched a new specimen");
            var child = g.S.aliens[g.S.aliens.Count - 1];
            Assert.NotNull(UiTests.Find(app, "btn.hatch.skip"), "the egg wobbles first");
            UiTests.Validate(app, "hatch build-up");
            Back(app, p);
            Assert.IsTrue(app.HatchShowing, "Back during the build-up shows the hatchling rather than hiding it");
            Assert.NotNull(UiTests.Find(app, "btn.hatch.ok"));
            UiTests.Validate(app, "hatch result");
            StringAssert.Contains(child.name, TextOf(app.Render()));

            MustTap(app, p, "btn.hatch.share");
            Assert.AreEqual("sharecard", app.CurrentScreen);
            for (int i = 0; i < 3 && app.CurrentScreen == "sharecard"; i++) Back(app, p);
            Assert.IsTrue(app.HatchShowing);
            MustTap(app, p, "btn.hatch.ok");
            Assert.IsFalse(app.HatchShowing);
            Assert.NotNull(UiTests.Find(app, "btn.breed.start"));
        }

        // ------------------------------------------------------------------ the dossier

        [Test]
        public void DossierRenameFavouriteGeneInfoAndRelease()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(51), out p);
            var g = app.G;
            Alien a = null;
            for (int i = 0; i < g.S.aliens.Count; i++) if (g.ReleaseBlocker(g.S.aliens[i]) == null) { a = g.S.aliens[i]; break; }
            Assert.NotNull(a, "somebody is at home");
            int id = a.id;

            app.Go("specimens"); UiTests.Step(app, p);
            MustTap(app, p, "spec." + id);

            // rename: an empty label is refused, a long one is cut to fit by the Game
            MustTap(app, p, "btn.spec.rename");
            var input = UiTests.Find(app, "input.spec.name");
            Assert.NotNull(input);
            input.onChange("   "); UiTests.Step(app, p);
            MustTap(app, p, "btn.spec.rename.ok");
            Assert.NotNull(UiTests.Find(app, "input.spec.name"), "still editing");
            Assert.IsNotEmpty(app.LastToast);
            UiTests.Find(app, "input.spec.name").onChange("Sir Reginald Wobblebottom The Third"); UiTests.Step(app, p);
            MustTap(app, p, "btn.spec.rename.ok");
            Assert.AreEqual("Sir Reginald Wobbl", a.name);
            Assert.IsNull(UiTests.Find(app, "input.spec.name"));
            UiTests.Validate(app, "renamed");

            // a gene explains itself
            MustTap(app, p, "tab.spec.genome");
            var genes = WithPrefix(app, "gene.");
            Assert.Greater(genes.Count, 0);
            Assert.IsTrue(UiTests.Tap(app, p, genes[0].id));
            Assert.AreEqual("gene", app.TopModal);
            MustTap(app, p, "btn.gene.ok");
            Assert.AreEqual("", app.TopModal);

            // favourites cannot be released, and the button says so
            MustTap(app, p, "tab.spec.file");
            MustTap(app, p, "btn.spec.fav");
            Assert.IsTrue(a.favourite);
            MustTap(app, p, "tab.spec.care");
            var release = UiTests.Find(app, "btn.spec.release");
            Assert.NotNull(release); Assert.IsTrue(release.disabled);
            UiTests.Tap(app, p, "btn.spec.release");
            StringAssert.Contains("favourite", app.LastToast);
            Assert.NotNull(g.AlienById(id));
            MustTap(app, p, "btn.spec.fav");
            Assert.IsFalse(a.favourite);

            // release asks first
            int dna = g.ReleaseDna(a); double dnaBefore = g.Res("dna");
            MustTap(app, p, "btn.spec.release");
            Assert.AreEqual("confirm", app.TopModal);
            StringAssert.Contains(dna.ToString(CultureInfo.InvariantCulture), TextOf(app.Render()), "the confirmation quotes the Game's payout");
            MustTap(app, p, "btn.confirm.no");
            Assert.NotNull(g.AlienById(id), "changed my mind");
            MustTap(app, p, "btn.spec.release");
            MustTap(app, p, "btn.confirm.yes");
            Assert.IsNull(g.AlienById(id), "released");
            Assert.GreaterOrEqual(g.Res("dna"), dnaBefore, "the sample was banked");
            Assert.NotNull(UiTests.Find(app, "tab.specfilter.all"), "back at the roster");
            Assert.IsNull(UiTests.Find(app, "spec." + id));
            UiTests.Validate(app, "after release");
        }

        [Test]
        public void RosterFiltersAndTheSpecimenPicker()
        {
            UiTests.Plat p;
            var sim = TestKit.RichWorld(52);
            sim.g.S.aliens[2].favourite = true;
            var app = AppOn(sim, out p);
            var g = app.G;
            var busy = StartExperiment(app, p);
            app.Go("specimens"); UiTests.Step(app, p);
            MustTap(app, p, "tab.specfilter.all");
            for (int i = 0; i < g.S.aliens.Count; i++) Assert.NotNull(UiTests.Find(app, "spec." + g.S.aliens[i].id), "everyone is on the full roster");
            MustTap(app, p, "tab.specfilter.fav");
            Assert.NotNull(UiTests.Find(app, "spec." + g.S.aliens[2].id));
            Assert.IsNull(UiTests.Find(app, "spec." + g.S.aliens[3].id), "only favourites");
            MustTap(app, p, "tab.specfilter.busy");
            Assert.NotNull(UiTests.Find(app, "spec." + busy.unit.Substring(1)), "the one in the tank is busy");
            MustTap(app, p, "tab.specfilter.all");

            // a second visit opens the roster, not whichever file was open last
            MustTap(app, p, "spec." + g.S.aliens[0].id);
            app.Home(); UiTests.Step(app, p);
            app.Go("specimens"); UiTests.Step(app, p);
            Assert.NotNull(UiTests.Find(app, "tab.specfilter.all"));

            // the picker greys out whoever the Game will not accept, and says why
            app.Go("genetics"); UiTests.Step(app, p);
            MustTap(app, p, "btn.mutate.subject");
            var tile = UiTests.Find(app, "pick.a" + busy.unit.Substring(1));
            Assert.NotNull(tile);
            Assert.IsTrue(tile.disabled, "the specimen already in a tank cannot be chosen again");
            int toasts = app.ToastCount;
            UiTests.Tap(app, p, tile.id);
            Assert.Greater(app.ToastCount, toasts);
            Assert.AreEqual("pick", app.TopModal, "the picker stays open");
            MustTap(app, p, "btn.pick.cancel");
            Assert.AreEqual("", app.TopModal);
        }

        // ------------------------------------------------------------------ the codex

        static int Percent(UiApp app, string id)
        {
            var n = UiTests.Find(app, id);
            Assert.NotNull(n, id);
            string digits = "";
            string t = TextOf(n);
            int at = t.LastIndexOf('%');
            Assert.GreaterOrEqual(at, 1, id + " shows a percentage: '" + t + "'");
            for (int i = at - 1; i >= 0 && char.IsDigit(t[i]); i--) digits = t[i] + digits;
            return int.Parse(digits, CultureInfo.InvariantCulture);
        }

        [Test]
        public void CodexCompletionFollowsWhatHasBeenDiscovered()
        {
            UiTests.Plat p;
            var fresh = AppOn(TestKit.Open(61), out p);
            fresh.Go("codex"); UiTests.Step(fresh, p);
            int freshTotal = Percent(fresh, "codex.total");
            Assert.AreEqual(0, Percent(fresh, "codex.pct.species"), "nothing met yet");
            string unseen = "codex.sp." + SpeciesData.All[SpeciesData.All.Count - 1].id;
            MustTap(fresh, p, unseen);
            Assert.AreEqual("info", fresh.TopModal, "an unmet species has a redacted file");
            fresh.CloseAllModals();

            UiTests.Plat p2;
            var rich = AppOn(TestKit.RichWorld(62), out p2);
            var g = rich.G;
            rich.Go("codex"); UiTests.Step(rich, p2);
            Assert.AreEqual(100, Percent(rich, "codex.pct.species"), "one of every species is in the cells");
            int richTotal = Percent(rich, "codex.total");
            Assert.Greater(richTotal, freshTotal);
            MustTap(rich, p2, "codex.sp." + SpeciesData.All[0].id);
            Assert.AreEqual("species", rich.TopModal);
            StringAssert.Contains(SpeciesData.All[0].name, TextOf(rich.Render()));
            MustTap(rich, p2, "btn.species.ok");

            // a reveal adds to the book
            int outcomesBefore = g.S.codex.outcomes.Count, genesBefore = g.S.codex.genes.Count;
            var job = StartExperiment(rich, p2);
            Finish(rich, p2, job);
            rich.RevealJob(job.id); UiTests.Step(rich, p2);
            Assert.IsTrue(rich.RevealShowing);
            rich.Go("genetics"); UiTests.Step(rich, p2);
            for (int i = 0; i < 4 && rich.RevealShowing; i++) Back(rich, p2);
            Assert.IsFalse(rich.RevealShowing);
            Assert.GreaterOrEqual(g.S.codex.outcomes.Count + g.S.codex.genes.Count, outcomesBefore + genesBefore);
            rich.Go("codex", "genes"); UiTests.Step(rich, p2);
            Assert.IsTrue(UiTests.Find(rich, "tab.codex.genes").cls.Contains("tab-on"), "the screen argument chooses the page");
            Assert.GreaterOrEqual(Percent(rich, "codex.total"), richTotal);
            UiTests.Validate(rich, "codex after a reveal");
        }

        // ------------------------------------------------------------------ the share card

        static void DrawAll(VNode card, string where)
        {
            var all = new List<VNode>();
            UiTests.Flatten(card, all);
            int arts = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var n = all[i];
                if (n.kind != NodeKind.Art) continue;
                arts++;
                Assert.NotNull(n.draw, where);
                var st = UiTheme.Resolve(n);
                float w = st.w ?? 0, h = st.h ?? 0;
                if (w > 0 && h > 0) Assert.DoesNotThrow(() => n.draw(new Painter(new SvgBackend()), w, h, 0f), "art in " + where);
            }
            Assert.Greater(arts, 0, where + " has artwork");
        }

        [Test]
        public void ShareCardBuildsAt1200By630AndGoesThroughThePlatform()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(71), out p);
            var g = app.G;
            var a = g.S.aliens[3];
            g.RenameAlien(a, "Lord Squelchington");

            // the tree itself
            string[] styles = { "default", "gold" };
            for (int s = 0; s < styles.Length; s++)
            {
                var card = app.BuildShareCard("specimen", a.id, styles[s]);
                var st = UiTheme.Resolve(card);
                Assert.AreEqual(1200f, st.w ?? 0); Assert.AreEqual(630f, st.h ?? 0);
                DrawAll(card, "specimen card " + styles[s]);
                StringAssert.Contains("lord squelchington", TextOf(card).ToLowerInvariant());
                Assert.AreNotSame(card, app.BuildShareCard("specimen", a.id, styles[s]), "a fresh tree every time: the host keeps what it is given");
                var fac = app.BuildShareCard("facility", -1, styles[s]);
                st = UiTheme.Resolve(fac);
                Assert.AreEqual(1200f, st.w ?? 0); Assert.AreEqual(630f, st.h ?? 0);
                DrawAll(fac, "facility card " + styles[s]);
                StringAssert.Contains(g.S.facilityName.ToLowerInvariant(), TextOf(fac).ToLowerInvariant());
            }

            // the screen
            app.OpenShareCard("specimen", a.id);
            UiTests.Step(app, p);
            Assert.AreEqual("sharecard", app.CurrentScreen);
            UiTests.Validate(app, "share card");
            Assert.NotNull(UiTests.Find(app, "share.card"));
            string caption = UiTests.Find(app, "share.text").text;
            StringAssert.Contains("Lord Squelchington", caption);

            MustTap(app, p, "btn.share.send");
            Assert.AreEqual(1, p.shares, "Share goes to the platform");
            Assert.AreEqual(1200, p.lastShareW); Assert.AreEqual(630, p.lastShareH);
            Assert.AreEqual(caption, p.lastShareText);
            Assert.NotNull(p.lastShareCard);
            StringAssert.Contains("lord squelchington", TextOf(p.lastShareCard).ToLowerInvariant());
            DrawAll(p.lastShareCard, "the shared card");
            UiTests.Step(app, p);
            UiTests.Validate(app, "after sharing");

            // a device with nowhere to share to: say so, and promote Copy Text
            p.shareFails = true;
            MustTap(app, p, "btn.share.send");
            UiTests.Step(app, p);
            Assert.AreEqual(2, p.shares);
            StringAssert.Contains("not available", app.LastToast, "the failure is explained");
            StringAssert.Contains("btn-primary", UiTests.Find(app, "btn.share.copy").cls, "Copy Text becomes the main action");
            MustTap(app, p, "btn.share.copy");
            Assert.AreEqual(caption, p.lastCopied);
            UiTests.Validate(app, "share failed");
            p.shareFails = false;

            // the facility card, and the locked style
            MustTap(app, p, "tab.share.facility");
            MustTap(app, p, "btn.share.send");
            Assert.AreEqual(3, p.shares);
            StringAssert.Contains(g.S.facilityName.ToLowerInvariant(), TextOf(p.lastShareCard).ToLowerInvariant());
            UiTests.Step(app, p);
            var gold = UiTests.Find(app, "btn.share.style.gold");
            Assert.NotNull(gold);
            Assert.AreEqual(g.CardBlocker("gold") != null, gold.disabled, "the gold frame is exactly as available as the Game says");
            UiTests.Tap(app, p, "btn.share.style.gold");
            if (g.CardBlocker("gold") != null) { Assert.AreNotEqual("gold", g.S.monet.equippedCard, "a locked frame is not equipped"); Assert.IsNotEmpty(app.LastToast); }
            UiTests.Validate(app, "facility share card");

            // choosing a different specimen
            MustTap(app, p, "tab.share.specimen");
            MustTap(app, p, "btn.share.pick");
            Assert.AreEqual("pick", app.TopModal);
            var other = g.S.aliens[5];
            MustTap(app, p, "pick.a" + other.id);
            StringAssert.Contains(other.name, UiTests.Find(app, "share.text").text);
        }

        [Test]
        public void ShareCardWithNoSpecimensFallsBackToTheFacility()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.Open(72), out p);
            app.OpenShareCard("specimen", -1);
            UiTests.Step(app, p);
            UiTests.Validate(app, "share card, empty cells");
            MustTap(app, p, "btn.share.send");
            Assert.AreEqual(1, p.shares);
            StringAssert.Contains(app.G.S.facilityName.ToLowerInvariant(), TextOf(p.lastShareCard).ToLowerInvariant());
        }
    }
}
