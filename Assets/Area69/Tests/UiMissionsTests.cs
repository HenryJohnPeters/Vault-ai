using System;
using System.Collections.Generic;
using NUnit.Framework;
using Area69.Art;
using Area69.UI;

namespace Area69.Tests
{
    /// <summary>
    /// The mission screens (expeditions, battle, Extinction Events), driven headless through the same taps a host
    /// delivers. Set-up may reach into the Game (a due Extinction Event, a room that would take an hour to build);
    /// everything that is being tested goes through node ids.
    /// </summary>
    [TestFixture]
    public class UiMissionsTests
    {
        // ------------------------------------------------------------------ helpers

        static UiApp AppOn(Sim sim, out UiTests.Plat p) { return UiTests.AppOnBot(new SimBot(sim.g, sim.wall, sim.local), out p); }

        static bool Tap(UiApp app, UiTests.Plat p, string id) { return UiTests.Tap(app, p, id); }

        static void MustTap(UiApp app, UiTests.Plat p, string id)
        {
            var n = UiTests.Find(app, id);
            Assert.NotNull(n, "no node '" + id + "' on screen " + app.CurrentScreen + " (modal '" + app.TopModal + "')");
            Assert.IsFalse(n.disabled, "'" + id + "' is disabled on screen " + app.CurrentScreen + ": " + app.LastToast);
            Assert.IsTrue(Tap(app, p, id), "could not tap " + id);
        }

        static List<VNode> WithPrefix(UiApp app, string prefix)
        {
            var all = UiTests.Nodes(app); var hit = new List<VNode>();
            for (int i = 0; i < all.Count; i++) if (all[i].id != null && all[i].id.StartsWith(prefix)) hit.Add(all[i]);
            return hit;
        }

        static bool HasText(UiApp app, string needle)
        {
            var all = UiTests.Nodes(app);
            for (int i = 0; i < all.Count; i++) if (all[i].text != null && all[i].text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        static bool OnResult(UiApp app) { return app.G != null && app.G.S.battle == null && UiTests.Find(app, "btn.result.ok") != null; }

        static void Reduced(UiApp app, bool on) { app.Prefs.reducedMotion = on; app.PrefsChanged(); }

        static void MakeDue(Game g, int day = 0)
        {
            if (day > 0) g.S.day.lastExtinctionDay = day - (g.NextExtinctionDay() - g.S.day.lastExtinctionDay);
            g.S.day.survivalDay = g.NextExtinctionDay();
            g.Touch();
        }

        /// <summary>Frames until the result page is up. validateEvery > 0 checks the tree's promises along the way.</summary>
        static bool RunToResult(UiApp app, UiTests.Plat p, int maxFrames = 20000, int validateEvery = 0, string where = "")
        {
            for (int i = 0; i < maxFrames; i++)
            {
                if (OnResult(app)) return true;
                if (app.TopModal == "dave") app.CloseAllModals();
                UiTests.Step(app, p, 0.55);
                if (validateEvery > 0 && i % validateEvery == 0) UiTests.Validate(app, where + " frame " + i);
            }
            return OnResult(app);
        }

        static AbilityOption FirstUsable(Battle b, Fighter f)
        {
            var opts = b.Options(f);
            for (int i = 0; i < opts.Count; i++)
                if (opts[i].cooldown <= 0 && (!opts[i].needsTarget || b.Targets(f, opts[i].def).Count > 0)) return opts[i];
            return null;
        }

        /// <summary>
        /// Plays the fight on screen by hand with a fixed policy: the first usable ability on its first legal target.
        /// vary = press a different ability now and then, the way a curious player does. Returns orders given.
        /// </summary>
        static int PlayByHand(UiApp app, UiTests.Plat p, bool vary, int maxOrders = 100000, int maxFrames = 60000)
        {
            int orders = 0;
            for (int i = 0; i < maxFrames && orders < maxOrders; i++)
            {
                if (OnResult(app) || app.G == null || app.G.S.battle == null) break;
                var abil = WithPrefix(app, "abil.");
                if (abil.Count == 0) { UiTests.Step(app, p, 0.55); continue; }
                var b = app.G.ActiveBattle;
                Assert.NotNull(b); Assert.NotNull(b.Current, "the command panel is up with nobody to command");
                Assert.AreEqual(0, b.Current.side, "orders were asked for an enemy");
                var usable = new List<AbilityOption>();
                var opts = b.Options(b.Current);
                for (int k = 0; k < opts.Count; k++)
                    if (opts[k].cooldown <= 0 && (!opts[k].needsTarget || b.Targets(b.Current, opts[k].def).Count > 0)) usable.Add(opts[k]);
                if (usable.Count == 0) { MustTap(app, p, "btn.battle.auto"); continue; }
                var pick = vary ? usable[orders % usable.Count] : usable[0];
                if (pick != usable[0]) MustTap(app, p, "abil." + pick.def.id);       // the first usable one is already selected
                if (pick.needsTarget)
                {
                    var legal = b.Targets(b.Current, pick.def);
                    MustTap(app, p, "unit." + legal[vary ? orders % legal.Count : 0].idx);
                }
                else MustTap(app, p, "btn.abil.confirm");
                orders++;
            }
            return orders;
        }

        /// <summary>The same policy with no UI at all: the call order Battle.Run uses, orders from FirstUsable.</summary>
        static BattleOutcome EngineByPolicy(Game g, bool byHand)
        {
            var b = g.ActiveBattle ?? g.ResumeBattle();
            bool auto = !byHand;
            for (int guard = 0; guard < 200000 && !b.over; guard++)
            {
                var cur = b.Current;
                if (cur == null) { cur = b.Next(); if (cur == null) continue; }
                bool mine = cur.side == 0 && !cur.structure && !cur.summoned;
                if (mine && !auto)
                {
                    var opt = FirstUsable(b, cur);
                    if (opt == null) { auto = true; continue; }
                    b.Act(cur, opt.def, opt.needsTarget ? b.Targets(cur, opt.def)[0] : null);
                    continue;
                }
                int before = b.events.Count;
                b.AutoAct(cur);
                if (b.events.Count == before && b.Current == cur && !b.over) b.Next();
            }
            Assert.IsTrue(b.over, "the engine-side fight did not end");
            return g.FinishBattle();
        }

        static string Digest(Game g)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var r in RoomData.Resources) sb.Append(r.id).Append('=').Append(Math.Round(g.Res(r.id), 3)).Append(';');
            for (int i = 0; i < g.S.humans.Count; i++) { var h = g.S.humans[i]; sb.Append("h").Append(h.id).Append(':').Append(h.level).Append('/').Append(h.xp).Append('/').Append(Math.Round(h.hp, 3)).Append('/').Append(g.UnitInjuredUntil(Game.Ref(h))).Append(';'); }
            for (int i = 0; i < g.S.aliens.Count; i++) { var a = g.S.aliens[i]; sb.Append("a").Append(a.id).Append(':').Append(a.level).Append('/').Append(a.xp).Append('/').Append(Math.Round(a.hp, 3)).Append('/').Append(a.busy).Append(';'); }
            for (int i = 0; i < g.S.robots.Count; i++) { var r = g.S.robots[i]; sb.Append("r").Append(r.id).Append(':').Append(Math.Round(r.hp, 3)).Append(';'); }
            sb.Append("day=").Append(g.S.day.survivalDay).Append(" last=").Append(g.S.day.lastExtinctionDay).Append(" items=").Append(g.S.items.Count).Append(" over=").Append(g.S.runOver);
            return sb.ToString();
        }

        static UiApp TutorialAtCapture(UiTests.Plat p, uint seed)
        {
            var app = UiTests.Boot(p, seed);
            app.StartNewGame(UiApp.Slots[0], "Test Hollow", "standard");
            var g = app.G;
            for (int i = 0; i < Tutorial.Steps.Count; i++) if (Tutorial.Steps[i].id == "capture") g.S.tutorial = i;
            TestKit.Need(g, "contain");
            UiTests.Step(app, p);
            app.CloseAllModals();
            return app;
        }

        // ------------------------------------------------------------------ rendering

        static void TourMissions(UiApp app, UiTests.Plat p, string label)
        {
            var g = app.G;
            // the map, every location's sheet, and the planner wherever a squad may be assembled
            app.Reset("expeditions"); UiTests.Step(app, p);
            UiTests.Validate(app, label + " expeditions");
            if (app.CurrentScreen == "expeditions" && UiTests.Find(app, "loc.market") != null)
            {
                Assert.AreEqual(WorldData.Locations.Count, WithPrefix(app, "loc.").Count, label + ": every location is on the map");
                Tap(app, p, "btn.exp.help"); UiTests.Validate(app, label + " map help"); app.CloseAllModals();
                bool planned = false;
                for (int i = 0; i < WorldData.Locations.Count; i++)
                {
                    string id = WorldData.Locations[i].id;
                    Assert.IsTrue(Tap(app, p, "loc." + id), label + ": loc." + id);
                    UiTests.Validate(app, label + " location sheet " + id);
                    var plan = UiTests.Find(app, "btn.exp.plan");
                    Assert.NotNull(plan, label + ": the sheet of " + id + " has its button");
                    if (g.ExpeditionGate(id) != null) Assert.IsTrue(plan.disabled, label + ": " + id + " should be gated: " + g.ExpeditionGate(id));
                    if (!plan.disabled && !planned)
                    {
                        planned = true;
                        Tap(app, p, "btn.exp.plan");
                        UiTests.Validate(app, label + " planner (empty) " + id);
                        Tap(app, p, "btn.squad.best");
                        foreach (string tab in new[] { "staff", "specimens", "robots", "all" }) { Tap(app, p, "tab.squad." + tab); UiTests.Validate(app, label + " planner tab " + tab); }
                        Tap(app, p, "tab.exp.tier.2"); Tap(app, p, "obj.hunt"); Tap(app, p, "tab.exp.risk.reckless"); Tap(app, p, "tab.exp.doctrine.defensive"); Tap(app, p, "exp.meds.plus");
                        UiTests.Validate(app, label + " planner (orders) " + id);
                        // Back first dismisses whatever is on top (DAVE has opinions), then leaves the planner, never the screen
                        for (int k = 0; k < 4 && UiTests.Find(app, "btn.exp.send") != null; k++) Assert.IsTrue(app.OnBack(), "Back leaves the planner");
                        Assert.AreEqual("expeditions", app.CurrentScreen, "Back from the planner stays on the map");
                        Assert.NotNull(UiTests.Find(app, "loc.market"), label + ": the map is back after the planner");
                    }
                    app.CloseAllModals();
                }
                // every team card, whatever state its team is in
                var cards = WithPrefix(app, "exp.card.");
                for (int i = 0; i < cards.Count; i++)
                {
                    Tap(app, p, cards[i].id);
                    UiTests.Validate(app, label + " " + cards[i].id + " (" + app.TopModal + ")");
                    app.CloseAllModals();
                }
            }

            // the war room and every briefing
            app.Reset("battle"); UiTests.Step(app, p);
            UiTests.Validate(app, label + " war room");
            Assert.NotNull(UiTests.Find(app, "btn.war.extinction"), label + ": a forced visit to the battle screen is a hub");
            foreach (string arg in new[] { "extinction", "patrol", "tutorial", "breach:999999", "nonsense" })
            {
                app.Reset("battle", arg); UiTests.Step(app, p);
                UiTests.Validate(app, label + " battle " + arg);
                Tap(app, p, "btn.squad.best");
                UiTests.Validate(app, label + " battle " + arg + " with a squad");
                app.SafeLeft = 0;
            }
            if (g.S.aliens.Count > 0)
            {
                var a = g.S.aliens[0];
                string was = a.busy; long until = a.looseUntil;
                if (was == "")
                {
                    a.busy = "loose"; a.looseUntil = g.S.clock + 600000;
                    app.Reset("battle"); UiTests.Step(app, p);
                    UiTests.Validate(app, label + " war room with a specimen loose");
                    Assert.IsTrue(Tap(app, p, "war.breach." + a.id), label + ": the loose specimen is listed");
                    UiTests.Validate(app, label + " breach briefing");
                    for (int k = 0; k < 4 && UiTests.Find(app, "btn.war.extinction") == null; k++) Assert.IsTrue(app.OnBack());
                    Assert.AreEqual("battle", app.CurrentScreen, "Back from a briefing opened in the war room returns to it");
                    Assert.NotNull(UiTests.Find(app, "btn.war.extinction"));
                    a.busy = was; a.looseUntil = until;
                }
            }
            // the extinction briefing in each of its states
            int day = g.S.day.survivalDay, last = g.S.day.lastExtinctionDay;
            bool had = g.S.dave.modules.Contains("forecast");
            foreach (bool forecast in new[] { false, true })
            {
                g.S.dave.modules.Remove("forecast"); if (forecast) g.S.dave.modules.Add("forecast");
                g.Touch();
                foreach (int offset in new[] { -3, 0, 2 })
                {
                    g.S.day.survivalDay = Math.Max(1, g.NextExtinctionDay() + offset);
                    app.Reset("battle", "extinction"); UiTests.Step(app, p);
                    UiTests.Validate(app, label + " extinction briefing forecast=" + forecast + " offset=" + offset);
                    var start = UiTests.Find(app, "btn.battle.start");
                    Assert.NotNull(start);
                    if (!g.ExtinctionDue()) Assert.IsTrue(start.disabled, label + ": an event that is not due cannot be started");
                }
                g.S.day.survivalDay = day; g.S.day.lastExtinctionDay = last;
            }
            g.S.dave.modules.Remove("forecast"); if (had) g.S.dave.modules.Add("forecast");
            g.Touch();
            app.Reset("facility"); UiTests.Step(app, p);
            Tap(app, p, "hud.extinction"); UiTests.Validate(app, label + " extinction popover");
            app.CloseAllModals();
        }

        [Test]
        public void MissionScreensRenderOnAFreshGame()
        {
            var p = new UiTests.Plat();
            var app = UiTests.NewGame(p);
            TourMissions(app, p, "fresh (tutorial running)");
            app.G.SkipTutorial(); UiTests.Step(app, p);
            TourMissions(app, p, "fresh");
            TestKit.Need(app.G, "exphq"); TestKit.Need(app.G, "security"); UiTests.Step(app, p);
            TourMissions(app, p, "fresh with an HQ");
        }

        [Test]
        public void MissionScreensRenderMidGame()
        {
            var bot = new SimBot(77);
            for (int d = 0; d < 4; d++) bot.PlayDay(3, 12);
            UiTests.Plat p;
            var app = UiTests.AppOnBot(bot, out p);
            TourMissions(app, p, "mid game");
        }

        [Test]
        public void MissionScreensRenderLateGameAtEveryWidthAndSetting()
        {
            var bot = new SimBot(4242);
            bot.skill = 2;
            for (int d = 0; d < 16; d++) bot.PlayDay(3, 15);
            UiTests.Plat p;
            var app = UiTests.AppOnBot(bot, out p);
            TourMissions(app, p, "late game");
            app.Prefs.largeText = true; app.Prefs.reducedMotion = true; app.Prefs.colourAids = true;
            app.PrefsChanged();
            app.CanvasWidth = 1560; app.SafeLeft = 44; app.SafeRight = 44; app.SafeBottom = 20;
            UiTests.Step(app, p);
            TourMissions(app, p, "late game, large text, 1560, notched");
        }

        [Test]
        public void MissionScreensRenderInARichWorld()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(31), out p);
            TourMissions(app, p, "rich world");
        }

        // ------------------------------------------------------------------ battles through taps

        [Test]
        public void EveryBattlePhaseKeepsTheTreeValid()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(5), out p);
            MakeDue(app.G, 42);
            app.Reset("battle", "extinction"); UiTests.Step(app, p);
            UiTests.Validate(app, "briefing");
            MustTap(app, p, "btn.squad.best");
            MustTap(app, p, "btn.battle.start");
            Assert.NotNull(app.G.S.battle, "the fight starts");
            Assert.AreEqual("extinction", app.G.S.battle.kind);
            UiTests.Validate(app, "first frame of the fight");
            // by hand for a while, checking every tree; open a dossier and the pause dialog on the way
            for (int i = 0; i < 6 && !OnResult(app); i++)
            {
                PlayByHand(app, p, true, 1);
                UiTests.Validate(app, "after order " + i);
            }
            if (!OnResult(app))
            {
                var units = WithPrefix(app, "unit.");
                Assert.Greater(units.Count, 5, "a defence fields a crowd");
                // tapping somebody who is not a legal target explains instead of acting
                for (int i = 0; i < 400 && WithPrefix(app, "abil.").Count == 0 && !OnResult(app); i++) UiTests.Step(app, p, 0.55);
                if (!OnResult(app))
                {
                    var b = app.G.ActiveBattle;
                    int evBefore = b.events.Count;
                    Tap(app, p, "unit." + b.Current.idx);
                    Assert.AreEqual("fighter", app.TopModal, "a tap on a unit that cannot be targeted opens its dossier");
                    UiTests.Validate(app, "fighter dossier");
                    Assert.AreEqual(evBefore, b.events.Count, "the dossier costs nothing");
                    MustTap(app, p, "btn.fighter.ok");
                }
                Assert.IsTrue(app.OnBack()); Assert.AreEqual("btpause", app.TopModal);
                UiTests.Validate(app, "pause dialog");
                MustTap(app, p, "btn.pause.resume");
                MustTap(app, p, "btn.battle.speed");
                MustTap(app, p, "btn.battle.auto");
            }
            Assert.IsTrue(RunToResult(app, p, 40000, 9, "extinction on AUTO"), "the fight reaches its result page");
            UiTests.Validate(app, "aftermath");
            MustTap(app, p, "btn.result.ok");
            UiTests.Validate(app, "after the aftermath");
            Assert.IsNull(app.G.S.battle);
        }

        [TestCase(11u)]
        [TestCase(12u)]
        [TestCase(13u)]
        [TestCase(14u)]
        [TestCase(15u)]
        public void TutorialCaptureByHandReachesAResult(uint seed)
        {
            var p = new UiTests.Plat();
            var app = TutorialAtCapture(p, seed);
            app.Reset("facility"); UiTests.Step(app, p);
            app.Render();
            Assert.AreEqual("alert.battle", app.TutorialHighlight, "the coach points at the vents");
            MustTap(app, p, "alert.battle");
            Assert.AreEqual("battle", app.CurrentScreen);
            app.Render();
            Assert.AreEqual("btn.battle.start", app.TutorialHighlight, "with the best squad ticked the coach points at the start button");
            Assert.IsTrue(UiTests.Find(app, "btn.battle.autoresolve").disabled, "the first fight is watched");
            MustTap(app, p, "btn.squad.clear");
            app.Render();
            Assert.AreEqual("btn.squad.best", app.TutorialHighlight);
            int toasts = app.ToastCount;
            Tap(app, p, "btn.battle.start");
            Assert.IsNull(app.G.S.battle, "no squad, no fight");
            Assert.Greater(app.ToastCount + (app.LastToast != "" ? 1 : 0), toasts, "the disabled start button says why");
            MustTap(app, p, "btn.squad.best");
            MustTap(app, p, "btn.battle.start");
            Assert.NotNull(app.G.S.battle);
            // the coach must point at a real, enabled node on each of our turns
            int pointed = 0;
            for (int i = 0; i < 4000 && !OnResult(app) && pointed < 3; i++)
            {
                if (WithPrefix(app, "abil.").Count == 0) { UiTests.Step(app, p, 0.55); continue; }
                app.Render();
                string hl = app.TutorialHighlight;
                Assert.NotNull(hl, "the coach points at an order on our turn");
                var node = UiTests.Find(app, hl);
                Assert.NotNull(node); Assert.IsFalse(node.disabled, hl);
                MustTap(app, p, hl);
                pointed++;
            }
            int orders = PlayByHand(app, p, true);
            Assert.IsTrue(RunToResult(app, p), "seed " + seed + ": the capture fight ends");
            Assert.Greater(orders + pointed, 0);
            UiTests.Validate(app, "tutorial result");
            bool won = HasText(app, "Victory");
            if (won) Assert.AreEqual(1, app.G.S.aliens.Count, "a won capture fight puts the goblin in containment");
            else Assert.NotNull(UiTests.Find(app, "btn.result.retry"), "a lost first fight offers another go");
            MustTap(app, p, "btn.result.ok");
            Assert.AreEqual("facility", app.CurrentScreen, "the result returns to where the player came from");
            if (won) Assert.AreEqual("mutate", app.G.TutorialStep.id);
        }

        [TestCase(21u)]
        [TestCase(22u)]
        [TestCase(23u)]
        [TestCase(24u)]
        public void PatrolOnAutoReachesAResult(uint seed)
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(seed), out p);
            app.Reset("battle"); UiTests.Step(app, p);
            MustTap(app, p, "btn.war.patrol");
            Assert.AreEqual("patrol", app.Arg);
            MustTap(app, p, "btn.squad.best");
            MustTap(app, p, "btn.battle.start");
            Assert.AreEqual("patrol", app.G.S.battle.kind);
            MustTap(app, p, "btn.battle.speed");
            MustTap(app, p, "btn.battle.auto");
            Assert.IsTrue(RunToResult(app, p), "seed " + seed + ": the patrol ends on AUTO");
            UiTests.Validate(app, "patrol result");
            MustTap(app, p, "btn.result.ok");
            Assert.AreEqual("battle", app.CurrentScreen, "a fight entered from the war room returns to it");
            Assert.NotNull(UiTests.Find(app, "btn.war.patrol"));
            Assert.IsTrue(UiTests.Find(app, "btn.war.patrol").disabled, "the perimeter is quiet for a while afterwards");
            Assert.IsNotNull(app.G.PatrolBlocker());
        }

        [TestCase(31u, false)]
        [TestCase(32u, false)]
        [TestCase(33u, false)]
        [TestCase(31u, true)]
        [TestCase(32u, true)]
        [TestCase(33u, true)]
        public void AFightThroughTheUiEndsExactlyAsTheEngineWould(uint seed, bool byHand)
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(seed), out p);
            var g = app.G;
            app.Reset("battle", "patrol"); UiTests.Step(app, p);
            MustTap(app, p, "btn.squad.best");
            MustTap(app, p, "btn.battle.start");
            Assert.NotNull(g.S.battle);

            // the same save, the same pending battle, no UI: rebuilt from the stored seed as a resume would
            var twin = new Game(TestKit.Clone(g.S));
            twin.Tick(p.wall, p.local);
            twin.Signals.Clear();
            Assert.NotNull(twin.ResumeBattle());
            var expected = EngineByPolicy(twin, byHand);

            if (byHand) PlayByHand(app, p, false); else MustTap(app, p, "btn.battle.auto");
            Assert.IsTrue(RunToResult(app, p), "the UI fight ends");
            Assert.IsTrue(HasText(app, expected.headline), "the result page carries the engine's headline '" + expected.headline + "'");
            Assert.IsTrue(HasText(app, expected.won ? "Victory" : expected.retreated ? "Withdrew" : expected.timedOut ? "Stalemate" : "Defeat"), "and the matching stamp");
            Assert.AreEqual(Digest(twin), Digest(g), "resources, levels, injuries and loot are identical to the engine's own resolution");
        }

        [Test]
        public void AutoResolveFromTheBriefingMatchesTheEngine()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(41), out p);
            var g = app.G;
            app.Reset("battle", "patrol"); UiTests.Step(app, p);
            MustTap(app, p, "btn.squad.best");
            var squad = g.BestSquad(g.SquadMax("patrol"));
            MustTap(app, p, "btn.battle.autoresolve");
            Assert.AreEqual("pick", app.TopModal);
            UiTests.Validate(app, "doctrine picker");
            Assert.IsNull(g.S.battle, "nothing starts until the doctrine is chosen");

            // the same save one tap earlier: the engine draws the same battle seed from the same generator
            var twin = new Game(TestKit.Clone(g.S));
            twin.Tick(p.wall, p.local);
            Assert.NotNull(twin.StartBattle("patrol", "", squad));
            var expected = twin.AutoResolve("aggressive");

            MustTap(app, p, "pick.aggressive");
            Assert.IsTrue(OnResult(app), "auto-resolve goes straight to the report");
            UiTests.Validate(app, "auto-resolve result");
            Assert.IsTrue(HasText(app, expected.headline), "the report carries the engine's headline '" + expected.headline + "'");
            Assert.AreEqual(Digest(twin), Digest(g), "auto-resolve from the briefing is the Game's AutoResolve, nothing more");
            MustTap(app, p, "btn.result.ok");
            Assert.IsNull(g.S.battle);
        }

        [Test]
        public void ReducedMotionResolvesWithoutStepTiming()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(51), out p);
            Reduced(app, true);
            app.Reset("battle", "patrol"); UiTests.Step(app, p);
            MustTap(app, p, "btn.squad.best");
            MustTap(app, p, "btn.battle.start");
            UiTests.Step(app, p, 0.02);
            if (!OnResult(app))
            {
                Assert.Greater(WithPrefix(app, "abil.").Count, 0, "with motion reduced the fight is already waiting for an order after one frame");
                MustTap(app, p, "btn.battle.auto");
                UiTests.Step(app, p, 0.02); UiTests.Step(app, p, 0.02);
            }
            Assert.IsTrue(OnResult(app), "on AUTO with motion reduced the whole fight resolves at once");
            UiTests.Validate(app, "reduced motion result");
        }

        // ------------------------------------------------------------------ leaving mid-battle

        [Test]
        public void BackPauseLeaveAndReloadDuringABattleAreSafe()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(61), out p);
            var g = app.G;
            MakeDue(g, 84);                 // a long fight: three waves with bosses
            app.Reset("facility"); UiTests.Step(app, p);
            app.Go("battle", "extinction"); UiTests.Step(app, p);
            MustTap(app, p, "btn.squad.best");
            MustTap(app, p, "btn.battle.start");
            PlayByHand(app, p, false, 2);
            Assert.NotNull(g.S.battle, "the fight is still going after two orders");
            while (app.TopModal != "") app.CloseAllModals();

            // Back pauses rather than leaves
            for (int k = 0; k < 3 && app.TopModal != "btpause"; k++) Assert.IsTrue(app.OnBack());
            Assert.AreEqual("btpause", app.TopModal);
            int events = g.ActiveBattle.events.Count;
            for (int i = 0; i < 20; i++) UiTests.Step(app, p, 0.55);
            Assert.AreEqual(events, g.ActiveBattle.events.Count, "nothing happens while the pause dialog is open");
            MustTap(app, p, "btn.pause.leave");
            Assert.AreEqual("facility", app.CurrentScreen);
            Assert.NotNull(g.S.battle, "stepping away keeps the fight");
            for (int i = 0; i < 20; i++) UiTests.Step(app, p, 0.55);
            Assert.AreEqual(events, g.ActiveBattle.events.Count, "and it does not play on unseen");
            UiTests.Validate(app, "facility with a fight pending");
            Assert.NotNull(UiTests.Find(app, "alert.battle"), "the facility says a fight is waiting");

            // another fight cannot be started meanwhile; the screen goes back to the one in progress
            MustTap(app, p, "alert.battle");
            Assert.AreEqual("battle", app.CurrentScreen);
            Assert.NotNull(UiTests.Find(app, "btn.battle.retreat"), "the same fight is back on screen");
            Assert.AreEqual(events, g.ActiveBattle.events.Count);

            // the app goes to the background and comes back
            app.OnPause(true); app.OnPause(false);
            UiTests.Step(app, p);
            app.CloseAllModals();
            UiTests.Validate(app, "after pause and resume");
            Assert.NotNull(g.S.battle);

            // the process dies: a new app on the same save resumes the fight (from round one) and can finish it
            app.SaveNow();
            var p2 = new UiTests.Plat(p.store); p2.wall = p.wall; p2.local = p.local;
            var app2 = UiTests.Boot(p2);
            Assert.IsTrue(app2.LoadGame(UiApp.Slots[0]), "the save loads");
            UiTests.Step(app2, p2);
            app2.CloseAllModals();
            Assert.NotNull(app2.G.S.battle, "the pending battle is in the save");
            if (app2.CurrentScreen != "battle") app2.Go("battle");
            UiTests.Step(app2, p2);
            UiTests.Validate(app2, "resumed fight");
            Assert.NotNull(UiTests.Find(app2, "btn.battle.retreat"));

            // withdraw: asks first, states the cost, then ends as a retreat
            MustTap(app2, p2, "btn.battle.retreat");
            Assert.AreEqual("confirm", app2.TopModal);
            Assert.IsTrue(HasText(app2, app2.G.RetreatNote("extinction")), "the confirmation quotes the Game's stated cost");
            MustTap(app2, p2, "btn.confirm.no");
            Assert.NotNull(app2.G.S.battle);
            MustTap(app2, p2, "btn.battle.retreat");
            MustTap(app2, p2, "btn.confirm.yes");
            Assert.IsTrue(RunToResult(app2, p2), "a withdrawal reaches the result page");
            Assert.IsTrue(HasText(app2, "Withdrew"));
            MustTap(app2, p2, "btn.result.ok");
            Assert.IsNull(app2.G.S.battle);
            UiTests.Validate(app2, "after withdrawing");
        }

        // ------------------------------------------------------------------ expeditions through taps

        [Test]
        public void ExpeditionSendDecisionAndClaimByTaps()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(71), out p);
            var g = app.G;
            int answered = 0, claimed = 0, fights = 0;
            for (int round = 0; round < 14 && answered == 0; round++)
            {
                app.Reset("expeditions"); UiTests.Step(app, p);
                string target = null;
                for (int i = 0; i < WorldData.Locations.Count && target == null; i++)
                    if (g.ExpeditionGate(WorldData.Locations[i].id) == null && WorldData.Locations[i].specimens.Count > 0) target = WorldData.Locations[i].id;
                Assert.NotNull(target, "somewhere can be visited");
                MustTap(app, p, "loc." + target);
                Assert.AreEqual("loc", app.TopModal);
                MustTap(app, p, "btn.exp.plan");
                Assert.IsTrue(UiTests.Find(app, "btn.exp.send").disabled, "nobody picked: cannot send");
                MustTap(app, p, "tab.exp.tier.1");
                MustTap(app, p, "obj.specimens");
                MustTap(app, p, "btn.squad.best");
                var plan = g.PlanExpedition(target, g.BestSquad(g.SquadMax("expedition")), 1, "specimens", "balanced");
                Assert.IsTrue(HasText(app, Fmt.Pct(plan.success)), "the read-out shows the Game's own estimate");
                int before = g.S.expeditions.Count;
                MustTap(app, p, "btn.exp.send");
                Assert.AreEqual(before + 1, g.S.expeditions.Count, "the expedition leaves");
                var e = g.S.expeditions[g.S.expeditions.Count - 1];
                Assert.AreEqual("out", e.state);
                UiTests.Validate(app, "team out");
                MustTap(app, p, "exp.card." + e.id);
                Assert.AreEqual("exlog", app.TopModal, "a team that is out shows its radio log");
                UiTests.Validate(app, "radio log");
                app.CloseAllModals();

                for (int i = 0; i < 4000 && e.state == "out"; i++) { p.Advance(60); UiTests.Step(app, p); if (app.TopModal == "dave" || app.TopModal == "away") app.CloseAllModals(); }
                Assert.AreEqual("back", e.state, "the team comes home");
                app.CloseAllModals();
                if (app.CurrentScreen != "expeditions") { app.Reset("expeditions"); UiTests.Step(app, p); }
                MustTap(app, p, "exp.card." + e.id);
                Assert.AreEqual("report", app.TopModal);
                UiTests.Validate(app, "report");

                for (int d = 0; d < e.report.decisions.Count; d++)
                {
                    var dec = e.report.decisions[d];
                    int option = -1;
                    for (int o = 0; o < dec.options.Count && option < 0; o++) if (g.DecisionBlocker(e, d, o) == null) option = o;
                    Assert.GreaterOrEqual(option, 0, "some option of a decision can always be taken");
                    // prefer the fight when it is a capture and the squad can manage it
                    if (dec.kind == "capture" && g.DecisionBlocker(e, d, 1) == null) option = 1;
                    Assert.IsTrue(HasText(app, g.DecisionHint(e, d, option)) || g.DecisionHint(e, d, option) == "", "the option shows the Game's own odds");
                    MustTap(app, p, "btn.dec." + d + "." + option);
                    if (g.S.battle != null)
                    {
                        fights++;
                        Assert.AreEqual("battle", app.CurrentScreen, "a capture fight opens the battle screen");
                        Assert.AreEqual("capture", g.S.battle.kind);
                        UiTests.Validate(app, "capture fight");
                        PlayByHand(app, p, true, 2);
                        if (!OnResult(app)) MustTap(app, p, "btn.battle.auto");
                        Assert.IsTrue(RunToResult(app, p));
                        UiTests.Validate(app, "capture result");
                        MustTap(app, p, "btn.result.ok");
                        Assert.AreEqual("expeditions", app.CurrentScreen, "the capture fight returns to the expedition screen");
                        MustTap(app, p, "exp.card." + e.id);
                    }
                    Assert.IsTrue(dec.resolved, "the decision is taken");
                    answered++;
                    UiTests.Validate(app, "report after a decision");
                }
                double claimsBefore = g.Stat("exp.claimed");
                MustTap(app, p, "btn.report.claim");
                Assert.IsTrue(e.report.claimed, "the haul is claimed");
                Assert.AreEqual(claimsBefore + 1, g.Stat("exp.claimed"), "claimed exactly once");
                claimed++;
                Assert.AreEqual("done", e.state, "claimed and decided: the expedition is finished");
                UiTests.Validate(app, "claimed report");
                MustTap(app, p, "btn.report.file");
                Assert.IsNull(g.ExpeditionById(e.id), "filing the report takes it off the board");
                Assert.AreEqual("", app.TopModal);
            }
            Assert.Greater(claimed, 0);
            Assert.Greater(answered, 0, "within fourteen specimen hunts one comes back with a decision");
            TestContext.WriteLine("expeditions " + claimed + ", decisions " + answered + ", capture fights " + fights);
        }

        [Test]
        public void TheOrientationExpeditionAndClaimStepsCompleteThroughTheScreens()
        {
            var p = new UiTests.Plat();
            var app = UiTests.Boot(p, 99);
            app.StartNewGame(UiApp.Slots[0], "Test Hollow", "standard");
            var g = app.G;
            for (int i = 0; i < Tutorial.Steps.Count; i++) if (Tutorial.Steps[i].id == "expedition") g.S.tutorial = i;
            TestKit.Need(g, "exphq");
            UiTests.Step(app, p); app.CloseAllModals();
            app.Reset("expeditions"); UiTests.Step(app, p);
            // follow the coach, and nothing but the coach
            for (int i = 0; i < 12 && g.TutorialStep != null && g.TutorialStep.id == "expedition"; i++)
            {
                app.Render();
                string hl = app.TutorialHighlight;
                Assert.NotNull(hl, "the coach always has something to point at while sending the first expedition (step " + i + ")");
                MustTap(app, p, hl);
                p.Advance(3); UiTests.Step(app, p);
            }
            Assert.AreEqual("claim", g.TutorialStep.id, "sending the squad completes the step");
            Assert.AreEqual(1, g.S.expeditions.Count);
            var e = g.S.expeditions[0];
            for (int i = 0; i < 4000 && e.state == "out"; i++) { p.Advance(30); UiTests.Step(app, p); if (app.TopModal == "dave" || app.TopModal == "away") app.CloseAllModals(); }
            if (app.CurrentScreen != "expeditions") { app.Reset("expeditions"); UiTests.Step(app, p); }
            for (int i = 0; i < 8 && g.TutorialStep != null && g.TutorialStep.id == "claim"; i++)
            {
                app.Render();
                string hl = app.TutorialHighlight;
                Assert.NotNull(hl, "the coach points the way to the report (step " + i + ", modal '" + app.TopModal + "')");
                MustTap(app, p, hl);
                p.Advance(3); UiTests.Step(app, p);
            }
            Assert.AreEqual("extinction", g.TutorialStep.id, "claiming the report completes the step");
            app.CloseAllModals();
            app.Reset("facility"); UiTests.Step(app, p);
            app.Render();
            Assert.AreEqual("tut.ok", app.TutorialHighlight, "the last step is an acknowledgement");
            MustTap(app, p, "tut.ok");
            Assert.IsTrue(g.TutorialDone);
        }

        // ------------------------------------------------------------------ Extinction Events through taps

        static UiApp ExtinctionFromTheHud(Sim sim, out UiTests.Plat p, int day)
        {
            var app = AppOn(sim, out p);
            MakeDue(app.G, day);
            app.Reset("facility"); UiTests.Step(app, p);
            MustTap(app, p, "hud.extinction");
            MustTap(app, p, "btn.ext.defend");
            Assert.AreEqual("battle", app.CurrentScreen);
            Assert.AreEqual("extinction", app.Arg);
            Assert.IsTrue(HasText(app, app.G.NextExtinction().name), "the briefing names the event");
            Assert.IsTrue(HasText(app, app.G.ExtinctionStakes(app.G.Hardcore)), "and states what defeat costs in this mode");
            Assert.IsTrue(p.log.Contains("music extinction"), "the briefing plays the extinction theme");
            return app;
        }

        [Test]
        public void ExtinctionWinInStandard()
        {
            UiTests.Plat p;
            var app = ExtinctionFromTheHud(TestKit.RichWorld(81), out p, 0);
            var g = app.G;
            int day = g.NextExtinctionDay();
            MustTap(app, p, "btn.squad.best");
            Assert.AreEqual(g.SquadMax("extinction"), WithPrefix(app, "squad.slot.").Count, "the defence squad has its extra slot");
            MustTap(app, p, "btn.battle.start");
            Assert.IsTrue(p.log.Contains("music boss"), "the defence plays boss music");
            Assert.Greater(g.ActiveBattle.totalWaves, 1, "an Extinction Event comes in waves");
            PlayByHand(app, p, true, 3);
            if (!OnResult(app)) { MustTap(app, p, "btn.battle.speed"); MustTap(app, p, "btn.battle.auto"); }
            Assert.IsTrue(RunToResult(app, p, 60000));
            Assert.IsTrue(HasText(app, "EXTINCTION AVERTED"), "a rich world's best squad sees off the first event");
            Assert.IsTrue(p.log.Contains("sfx victory_big"));
            UiTests.Validate(app, "aftermath (win)");
            MustTap(app, p, "btn.result.ok");
            Assert.AreEqual(day, g.S.day.lastExtinctionDay, "the calendar moves on");
            Assert.IsFalse(g.ExtinctionDue());
            Assert.AreEqual("facility", app.CurrentScreen, "back to where the player came from");
            UiTests.Validate(app, "after the win");
        }

        [Test]
        public void ExtinctionLossInStandardLeavesTheFacilityRunning()
        {
            UiTests.Plat p;
            var app = ExtinctionFromTheHud(TestKit.Open(82), out p, 700);
            var g = app.G;
            Reduced(app, true);
            double scrap = g.Res("scrap");
            MustTap(app, p, "btn.squad.best");
            MustTap(app, p, "btn.battle.start");
            if (!OnResult(app)) Tap(app, p, "btn.battle.auto");
            Assert.IsTrue(RunToResult(app, p, 200));
            Assert.IsTrue(HasText(app, "OVERRUN (BUT STILL HERE)"), "four beginners against a day-700 event are overrun");
            Assert.IsTrue(HasText(app, "Defeat"));
            Assert.IsTrue(p.log.Contains("sfx defeat"));
            UiTests.Validate(app, "aftermath (loss)");
            MustTap(app, p, "btn.result.ok");
            Assert.IsFalse(g.S.runOver, "standard mode never ends the run");
            Assert.LessOrEqual(g.Res("scrap"), scrap);
            Assert.AreEqual("facility", app.CurrentScreen);
            UiTests.Validate(app, "after the loss");
        }

        [Test]
        public void ExtinctionLossInHardcoreHandsOverToTheRunOverFlow()
        {
            UiTests.Plat p;
            var app = ExtinctionFromTheHud(TestKit.Open(83, "hardcore"), out p, 700);
            var g = app.G;
            Assert.IsTrue(g.Hardcore);
            MustTap(app, p, "btn.squad.best");
            MustTap(app, p, "btn.battle.start");
            MustTap(app, p, "btn.battle.speed");
            MustTap(app, p, "btn.battle.auto");
            Assert.IsTrue(RunToResult(app, p, 60000));
            Assert.IsTrue(g.S.runOver, "a hardcore loss ends the run");
            Assert.IsTrue(HasText(app, "THE FACILITY HAS FALLEN"), "the aftermath is read before the run-over flow takes over");
            Assert.AreEqual("battle", app.CurrentScreen, "the run-over announcement waits for the report to be read");
            Assert.AreNotEqual("runover", app.TopModal);
            UiTests.Validate(app, "aftermath (hardcore loss)");
            MustTap(app, p, "btn.result.ok");
            for (int i = 0; i < 5; i++) UiTests.Step(app, p);
            UiTests.Validate(app, "after a hardcore loss");
            Assert.IsTrue(app.CurrentScreen == "facility" || app.CurrentScreen == "runover" || app.CurrentScreen == "title", "landed on a real screen: " + app.CurrentScreen);
            Assert.IsTrue(app.CurrentScreen == "runover" || app.TopModal == "runover" || app.CurrentScreen == "title", "and the run-over flow has the floor (screen " + app.CurrentScreen + ", modal '" + app.TopModal + "')");
            // nothing on the mission screens falls over once the run is over
            app.Reset("battle"); UiTests.Step(app, p); UiTests.Validate(app, "war room after the end");
            app.Reset("battle", "extinction"); UiTests.Step(app, p); UiTests.Validate(app, "briefing after the end");
            app.Reset("expeditions"); UiTests.Step(app, p); UiTests.Validate(app, "map after the end");
        }

        [Test]
        public void AnEventThatIsNotDueCanBeReadButNotFought()
        {
            UiTests.Plat p;
            var app = AppOn(TestKit.RichWorld(84), out p);
            var g = app.G;
            Assert.IsFalse(g.ExtinctionDue());
            app.Reset("facility"); UiTests.Step(app, p);
            MustTap(app, p, "hud.extinction");
            MustTap(app, p, "btn.ext.brief");
            Assert.AreEqual("extinction", app.Arg);
            Tap(app, p, "btn.squad.best");
            var start = UiTests.Find(app, "btn.battle.start");
            Assert.IsTrue(start.disabled);
            Tap(app, p, "btn.battle.start");
            Assert.IsNull(g.S.battle);
            Assert.AreEqual(g.ExtinctionGate(), app.LastToast, "the disabled button gives the Game's own reason");
            Assert.IsFalse(HasText(app, "Wave 1:"), "without the forecast module the roster is withheld");
            Assert.IsTrue(HasText(app, "WITHHELD"));
            g.S.dave.modules.Add("forecast"); g.Touch(); UiTests.Step(app, p);
            Assert.IsFalse(HasText(app, "WITHHELD"), "with it, every wave is listed");
            var first = WorldData.Enemy(g.NextExtinction().waves[0].enemies[0]);
            Assert.IsTrue(HasText(app, first.name));
        }
    }
}
