using System;
using System.Collections.Generic;
using NUnit.Framework;
using Area69.Art;
using Area69.UI;

namespace Area69.Tests
{
    /// <summary>
    /// The UI layer, driven headless: a fake platform, a UiApp, and "taps" delivered by finding nodes by id in the
    /// rendered tree and invoking their onClick, exactly as a host does.
    /// </summary>
    [TestFixture]
    public class UiTests
    {
        // ------------------------------------------------------------------ fake platform

        internal sealed class Plat : IPlatform
        {
            public long wall = 1767258000000L;                       // 2026-01-01 09:00 UTC
            public DateTime local = new DateTime(2026, 1, 1, 9, 0, 0);
            public readonly MemorySaveStore store;
            public readonly List<string> log = new List<string>();
            public readonly List<Action> deferred = new List<Action>();
            public int applied, scheduled, quits;
            public Settings lastSettings;

            public Plat(MemorySaveStore s = null) { store = s ?? new MemorySaveStore(); }
            public void Advance(double seconds) { wall += (long)(seconds * 1000); local = local.AddSeconds(seconds); }

            public long WallUtcMs() { return wall; }
            public DateTime LocalNow() { return local; }
            public ISaveStore Store { get { return store; } }
            public string AppVersion { get { return "test"; } }
            public void Sfx(string id) { log.Add("sfx " + id); }
            public void Music(string context) { log.Add("music " + context); }
            public void Voice(string kind, string text, uint seed) { }
            public void Haptic(string kind) { }
            public void ApplySettings(Settings settings) { applied++; lastSettings = settings; }
            public int shares; public VNode lastShareCard; public int lastShareW, lastShareH; public string lastShareText, lastCopied; public bool shareFails;
            public void Share(string title, string text, VNode card, int width, int height, Action<bool> done) { shares++; lastShareCard = card; lastShareW = width; lastShareH = height; lastShareText = text; bool ok = !shareFails; deferred.Add(() => done(ok)); }
            public void CopyText(string text) { lastCopied = text; }
            public bool StoreAvailable { get { return true; } }
            public string PriceOf(string productId) { return "£0.00"; }
            public void Purchase(string productId, Action<bool, string> done) { deferred.Add(() => done(false, "cancelled")); }
            public void RestorePurchases(Action<List<string>, string> done) { deferred.Add(() => done(new List<string>(), null)); }
            public bool RewardedReady { get { return true; } }
            public void ShowRewarded(Action<bool> done) { deferred.Add(() => done(true)); }
            public bool InterstitialReady { get { return false; } }
            public void ShowInterstitial(Action done) { deferred.Add(done); }
            public void ShowPrivacyOptions() { }
            public bool NotificationsAllowed { get { return false; } }
            public void RequestNotifications(Action<bool> done) { deferred.Add(() => done(true)); }
            public void ScheduleNotifications(List<LocalNote> notes) { scheduled++; }
            public void OpenUrl(string url) { }
            public void Quit() { quits++; }
            public void Track(string name, Dictionary<string, string> props) { }

            public void RunDeferred() { var run = new List<Action>(deferred); deferred.Clear(); for (int i = 0; i < run.Count; i++) run[i](); }
        }

        // ------------------------------------------------------------------ helpers

        internal static UiApp Boot(Plat p, uint seed = 1234)
        {
            var app = new UiApp(p);
            app.SeedOverride = seed;
            app.Start();
            app.Frame(0.016);
            return app;
        }

        internal static UiApp NewGame(Plat p, bool skipTutorial = false, string mode = "standard")
        {
            var app = Boot(p);
            app.StartNewGame(UiApp.Slots[0], "Test Hollow", mode);
            if (skipTutorial) app.G.SkipTutorial();
            Step(app, p);
            return app;
        }

        internal static void Step(UiApp app, Plat p, double dt = 0.05) { p.RunDeferred(); app.Frame(dt); }

        internal static void Flatten(VNode n, List<VNode> into)
        {
            if (n == null) return;
            into.Add(n);
            if (n.kids != null) for (int i = 0; i < n.kids.Count; i++) Flatten(n.kids[i], into);
        }

        internal static List<VNode> Nodes(UiApp app) { var list = new List<VNode>(); Flatten(app.Render(), list); return list; }

        internal static VNode Find(UiApp app, string id)
        {
            var all = Nodes(app);
            for (int i = 0; i < all.Count; i++) if (all[i].id == id) return all[i];
            return null;
        }

        /// <summary>The node id the tutorial is pointing at in a fresh render (null when it points at nothing on screen).</summary>
        static string Highlight(UiApp app) { app.Render(); return app.TutorialHighlight; }

        internal static bool Tap(UiApp app, Plat p, string id)
        {
            var n = Find(app, id);
            if (n == null || n.onClick == null) return false;
            n.onClick();
            Step(app, p);
            return true;
        }

        /// <summary>The structural promises every rendered tree must keep.</summary>
        internal static void Validate(UiApp app, string where)
        {
            VNode root = null;
            Assert.DoesNotThrow(() => root = app.Render(), "render threw: " + where);
            Assert.NotNull(root, where);
            var all = new List<VNode>();
            Flatten(root, all);
            var ids = new HashSet<string>();
            for (int i = 0; i < all.Count; i++)
            {
                var n = all[i];
                if (n.id != null) Assert.IsTrue(ids.Add(n.id), "duplicate id '" + n.id + "' in " + where);
                if (n.kind == NodeKind.Button) Assert.NotNull(n.onClick, "Button without onClick (id " + n.id + ", cls " + n.cls + ") in " + where);
                if (n.kind == NodeKind.Text) Assert.NotNull(n.text, "Text node with null text in " + where);
                if (n.kind == NodeKind.Input) Assert.NotNull(n.onChange, "Input without onChange (id " + n.id + ") in " + where);
                if (n.kind == NodeKind.Art)
                {
                    Assert.NotNull(n.draw, "Art without draw in " + where);
                    Assert.NotNull(n.drawKey, "Art without drawKey (repaints every render on device) in " + where);
                    var style = UiTheme.Resolve(n);
                    float w = style.w ?? 0, h = style.h ?? 0;
                    if (w > 0 && h > 0) Assert.DoesNotThrow(() => n.draw(new Painter(new SvgBackend()), w, h, 0.5f), "art '" + n.drawKey + "' threw in " + where);
                }
                // sibling keys must be unique or hosts cannot diff the list
                var keys = new HashSet<string>();
                for (int k = 0; n.kids != null && k < n.kids.Count; k++)
                {
                    string key = n.kids[k].key;
                    if (key != null) Assert.IsTrue(keys.Add(key), "duplicate sibling key '" + key + "' under " + (n.id ?? n.cls ?? "node") + " in " + where);
                }
            }
        }

        /// <summary>Shows every registered screen, and every modal that can be reached with one tap from the facility.</summary>
        static void TourEverything(UiApp app, Plat p, string label)
        {
            var screens = app.ScreenIds;
            for (int i = 0; i < screens.Count; i++)
            {
                string id = screens[i];
                if (id == "title" || id == "newgame") continue;       // these leave the game; covered by their own tests
                app.Home();
                app.Reset("facility");
                app.Go(id);                                           // may be refused while locked: then the refusal toast is what renders
                Step(app, p);
                Validate(app, label + " screen " + id);
                app.Reset(id);                                        // forced, as a deep link or a notification would
                Step(app, p);
                Validate(app, label + " forced screen " + id);
            }
            app.Reset("facility");
            Step(app, p);
            // every room's inspector
            var rooms = new List<Room>(app.G.S.facility.rooms);
            for (int i = 0; i < rooms.Count; i++)
            {
                app.OpenRoom(rooms[i].id);
                Step(app, p);
                Validate(app, label + " inspector " + rooms[i].def);
                app.CloseAllModals();
            }
            // every one-tap overlay
            string[] taps = { "res.food", "res.power", "hud.day", "hud.extinction", "hud.daily", "hud.incidents", "hud.dave", "hud.crews", "nav.more", "btn.build", "btn.dig", "hud.settings" };
            for (int i = 0; i < taps.Length; i++)
            {
                app.Reset("facility");
                Step(app, p);
                Tap(app, p, taps[i]);
                Validate(app, label + " after tapping " + taps[i]);
                app.CloseAllModals();
            }
            app.Reset("settings");
            string[] tabs = { "sound", "display", "notify", "privacy", "files", "about" };
            for (int i = 0; i < tabs.Length; i++) { Tap(app, p, "tab.settings." + tabs[i]); Validate(app, label + " settings " + tabs[i]); }
            app.Reset("facility");
            app.Confirm("Title", "Body.", "Yes", () => { });
            Validate(app, label + " confirm");
            app.CloseAllModals();
            app.Info("Title", "Body.");
            Validate(app, label + " info");
            app.CloseAllModals();
            Step(app, p);
        }

        internal static UiApp AppOnBot(SimBot bot, out Plat p)
        {
            p = new Plat();
            p.wall = bot.wall; p.local = bot.local;
            var app = Boot(p);
            app.EnterGame(bot.g, UiApp.Slots[0], false);
            Step(app, p);
            return app;
        }

        // ------------------------------------------------------------------ boot and title

        [Test]
        public void BootsToTitle()
        {
            var p = new Plat();
            var app = Boot(p);
            Assert.AreEqual("title", app.CurrentScreen);
            Assert.IsNull(app.G);
            Assert.NotNull(Find(app, "btn.newgame"));
            Assert.IsNull(Find(app, "btn.continue"), "no Continue without a save");
            Assert.GreaterOrEqual(p.applied, 1, "settings are applied to the host at boot");
            Validate(app, "title");
        }

        [Test]
        public void GradientBackgroundsMergeLikeColours()
        {
            var a = new Style().Grad(Col.White, Col.Black);
            Assert.AreEqual(Col.White, a.bg); Assert.AreEqual(Col.Black, a.bg2);
            // a plain background set later (a state class, an inline style) replaces the gradient outright
            var flat = new Style().Grad(Col.White, Col.Black).Merge(new Style().Bg(Col.Hex(0x336699)));
            Assert.AreEqual(Col.Hex(0x336699), flat.bg); Assert.IsNull(flat.bg2);
            Assert.IsNull(new Style().Grad(Col.White, Col.Black).Bg(Col.Clear).bg2, "Bg() on the same style clears the gradient too");
            // a gradient set later wins over a colour; a style that sets no background leaves the gradient alone
            var g = new Style().Bg(Col.Hex(0x336699)).Merge(new Style().Grad(Col.White, Col.Black));
            Assert.AreEqual(Col.White, g.bg); Assert.AreEqual(Col.Black, g.bg2);
            var kept = new Style().Grad(Col.White, Col.Black).Merge(new Style().Pad(4).Radius(3));
            Assert.AreEqual(Col.White, kept.bg); Assert.AreEqual(Col.Black, kept.bg2);
            Assert.AreEqual(Col.Black, kept.Clone().bg2);
            // the theme's main surfaces carry the material
            Theme.Apply(new Settings(), "default");
            foreach (string cls in new[] { "panel", "card", "btn-primary", "btn-secondary", "dialog", "toast" })
                Assert.IsTrue(UiTheme.Classes[cls].bg2.HasValue, cls + " has a gradient background");
        }

        [Test]
        public void BootCardCoversTheTitleThenGetsOutOfTheWay()
        {
            var p = new Plat();
            var app = Boot(p);
            Assert.IsTrue(app.BootShowing, "a cold start opens on the boot card");
            Assert.NotNull(Find(app, "boot.skip"));
            Assert.NotNull(Find(app, "btn.newgame"), "the title is already there underneath");
            Validate(app, "boot card");
            int v = app.Version;
            for (int i = 0; i < 80; i++) Step(app, p, 0.05);
            Assert.IsFalse(app.BootShowing, "it leaves by itself");
            Assert.Greater(app.Version, v, "and asks for the repaint that takes it away");
            Assert.IsNull(Find(app, "boot.skip"));
            Assert.AreEqual("title", app.CurrentScreen);

            app = Boot(p);
            Assert.IsTrue(Tap(app, p, "boot.skip"), "a tap skips it");
            Assert.IsFalse(app.BootShowing);
            Assert.IsNull(Find(app, "boot.skip"));

            app = Boot(p);
            app.StartNewGame(UiApp.Slots[0], "Test Hollow", "standard");
            Step(app, p);
            Assert.IsNull(Find(app, "boot.skip"), "it never covers a game");
        }

        [Test]
        public void NewGameFlowReachesFacility()
        {
            var p = new Plat();
            var app = Boot(p);
            Assert.IsTrue(Tap(app, p, "btn.newgame"));
            Assert.AreEqual("newgame", app.CurrentScreen);
            Validate(app, "newgame");
            Assert.IsTrue(Tap(app, p, "btn.name.random"));
            Assert.IsTrue(Tap(app, p, "mode.hardcore"));
            Assert.IsTrue(Tap(app, p, "mode.standard"));
            var input = Find(app, "input.name");
            Assert.NotNull(input);
            input.onChange("Keith's Folly");
            Assert.IsTrue(Tap(app, p, "btn.newgame.start"));
            Assert.AreEqual("facility", app.CurrentScreen);
            Assert.NotNull(app.G);
            Assert.AreEqual("Keith's Folly", app.G.S.facilityName);
            Assert.AreEqual("standard", app.G.S.mode);
            Assert.IsTrue(SaveSystem.SlotExists(p.store, UiApp.Slots[0]), "a new game is saved at once");
            Validate(app, "fresh facility");
        }

        [Test]
        public void HardcoreChoiceIsRespected()
        {
            var p = new Plat();
            var app = Boot(p);
            Tap(app, p, "btn.newgame");
            Tap(app, p, "mode.hardcore");
            Tap(app, p, "btn.newgame.start");
            Assert.AreEqual("hardcore", app.G.S.mode);
        }

        // ------------------------------------------------------------------ rendering everything

        [Test]
        public void EveryScreenAndModalRendersOnAFreshGame()
        {
            var p = new Plat();
            var app = NewGame(p);
            TourEverything(app, p, "fresh");
            app.G.SkipTutorial();
            Step(app, p);
            TourEverything(app, p, "fresh, tutorial skipped");
        }

        [Test]
        public void EveryScreenAndModalRendersMidGame()
        {
            var bot = new SimBot(77);
            for (int d = 0; d < 4; d++) bot.PlayDay(3, 12);
            Plat p;
            var app = AppOnBot(bot, out p);
            TourEverything(app, p, "mid game");
        }

        [Test]
        public void EveryScreenAndModalRendersLateGame()
        {
            var bot = new SimBot(4242);
            bot.skill = 2;
            for (int d = 0; d < 16; d++) bot.PlayDay(3, 15);
            Plat p;
            var app = AppOnBot(bot, out p);
            TourEverything(app, p, "late game");
            // and with every accessibility switch thrown
            app.Prefs.largeText = true; app.Prefs.reducedMotion = true; app.Prefs.colourAids = false;
            app.PrefsChanged();
            app.CanvasWidth = 1680; app.SafeLeft = 44; app.SafeRight = 44; app.SafeBottom = 20;
            Step(app, p);
            TourEverything(app, p, "late game, large text, wide, notched");
        }

        [Test]
        public void FacilityRendersInEveryMode()
        {
            var p = new Plat();
            var app = NewGame(p, true);
            Assert.IsTrue(Tap(app, p, "btn.build"));
            Validate(app, "build tray");
            foreach (var cat in new[] { "science", "military", "life", "infra" }) { Assert.IsTrue(Tap(app, p, "tab.build." + cat), cat); Validate(app, "build tray " + cat); }
            Assert.IsTrue(Tap(app, p, "card.build.quarters"));
            Validate(app, "placing");
            // Back peels one layer at a time: DAVE's bubble if he is talking, then placement, then build mode
            for (int i = 0; i < 4 && Find(app, "btn.build") == null; i++) Assert.IsTrue(app.OnBack(), "Back is handled while in a facility mode");
            Assert.NotNull(Find(app, "btn.build"), "Back unwinds placement and build mode");
            Assert.IsTrue(Tap(app, p, "btn.dig"));
            Validate(app, "dig mode");
            Assert.IsTrue(Tap(app, p, "btn.mode.done"));
            Assert.NotNull(Find(app, "btn.build"), "normal mode is back");
        }

        // ------------------------------------------------------------------ playing by tapping

        [Test]
        public void TutorialHighlightLeadsToTheReactorRepair()
        {
            var p = new Plat();
            var app = NewGame(p);
            Assert.AreEqual("tut.ok", Highlight(app));
            Assert.IsTrue(Tap(app, p, "tut.ok"));
            var reactor = app.G.RoomOfDef("reactor");
            Assert.AreEqual("room." + reactor.id, Highlight(app), "the coach points at the damaged reactor");
            Assert.IsTrue(Tap(app, p, "room." + reactor.id));
            Assert.AreEqual("room", app.TopModal);
            Assert.AreEqual("btn.repair", Highlight(app), "then at the repair button inside the inspector");
            Assert.IsTrue(Tap(app, p, "btn.repair"));
            Assert.IsTrue(app.G.JobInRoom(reactor.id, "repair"), "a repair job is running");
            for (int i = 0; i < 400 && app.G.S.tutorial < 2; i++) { p.Advance(5); Step(app, p, 0.25); }
            Assert.GreaterOrEqual(app.G.S.tutorial, 2, "the repair step completes");
            Validate(app, "after repair");
        }

        [Test]
        public void BuildDigAssignAndUpgradeByTapping()
        {
            var p = new Plat();
            var app = NewGame(p, true);
            var g = app.G;
            foreach (var r in RoomData.Resources) g.Gain(r.id, 5000, true);
            // build
            int rooms = g.S.facility.rooms.Count;
            Tap(app, p, "btn.build");
            Tap(app, p, "card.build.quarters");
            bool placed = false;
            for (int y = 0; y < g.Depth && !placed; y++)
                for (int x = 0; x < g.S.facility.cols && !placed; x++)
                    if (Find(app, "cell." + x + "." + y) != null) { Tap(app, p, "cell." + x + "." + y); placed = g.S.facility.rooms.Count > rooms; }
            Assert.IsTrue(placed, "a room can be placed by tapping a cell");
            // dig
            app.Reset("facility"); Step(app, p);
            Tap(app, p, "btn.dig");
            int jobs = g.S.jobs.Count;
            bool dug = false;
            for (int y = 0; y <= g.Depth && !dug; y++)
                for (int x = 0; x < g.S.facility.cols && !dug; x++)
                    if (Find(app, "cell." + x + "." + y) != null) { Tap(app, p, "cell." + x + "." + y); dug = g.S.jobs.Count > jobs; }
            Assert.IsTrue(dug, "rock can be dug by tapping a cell");
            Tap(app, p, "btn.mode.done");
            for (int i = 0; i < 200 && g.S.jobs.Count > 0; i++) { p.Advance(10); Step(app, p, 0.25); }
            // assign
            var reactor = g.RoomOfDef("reactor");
            if (g.RepairBlocker(reactor) == null) { g.StartRepair(reactor, false); for (int i = 0; i < 200 && g.JobInRoom(reactor.id, "repair"); i++) { p.Advance(10); Step(app, p, 0.25); } }
            app.CloseAllModals();
            Assert.IsTrue(Tap(app, p, "room." + reactor.id));
            int staff = reactor.staff.Count;
            Assert.IsTrue(Tap(app, p, "staff.add.0"), "an empty post offers Assign");
            string pick = null;
            foreach (var n in Nodes(app)) if (n.id != null && n.id.StartsWith("pick.") && !n.disabled) { pick = n.id; break; }
            Assert.NotNull(pick, "the picker lists a candidate");
            Tap(app, p, pick);
            Assert.AreEqual(staff + 1, reactor.staff.Count, "the candidate now works in the reactor");
            // upgrade
            Assert.IsNull(g.UpgradeBlocker(reactor), "upgrade should be allowed with full stores");
            Assert.IsTrue(Tap(app, p, "btn.upgrade"));
            for (int i = 0; i < 400 && reactor.level < 2; i++) { p.Advance(10); Step(app, p, 0.25); }
            Assert.AreEqual(2, reactor.level);
            Validate(app, "after upgrade");
        }

        /// <summary>Breadth-first over every distinct button reachable within a few taps of the facility; nothing may throw.</summary>
        [Test]
        public void TappingEveryReachableButtonNeverThrows()
        {
            var seen = new HashSet<string>();
            var queue = new Queue<string[]>();
            queue.Enqueue(new string[0]);
            int visited = 0, taps = 0;
            const int maxPaths = 420, maxDepth = 3;
            while (queue.Count > 0 && visited < maxPaths)
            {
                var path = queue.Dequeue();
                visited++;
                var p = new Plat();
                var app = NewGame(p, true);
                foreach (var r in RoomData.Resources) app.G.Gain(r.id, 300, true);
                Step(app, p);
                string where = "facility";
                bool alive = true;
                for (int i = 0; i < path.Length && alive; i++)
                {
                    where += " > " + path[i];
                    var n = Find(app, path[i]);
                    if (n == null || n.onClick == null) { alive = false; break; }     // the button was time-dependent; not a failure
                    taps++;
                    Assert.DoesNotThrow(() => { n.onClick(); p.Advance(1); Step(app, p); }, "tap threw: " + where);
                }
                if (!alive) continue;
                Validate(app, where);
                if (path.Length >= maxDepth) continue;
                var all = Nodes(app);
                for (int i = 0; i < all.Count; i++)
                {
                    var n = all[i];
                    if (n.id == null || n.onClick == null || n.kind != NodeKind.Button) continue;
                    // cells are the same code path nine times a row: one representative per row is plenty
                    string canon = n.id.StartsWith("cell.") ? "cell.*." + n.id.Substring(n.id.LastIndexOf('.') + 1) : n.id;
                    if (!seen.Add(canon)) continue;
                    var next = new string[path.Length + 1];
                    Array.Copy(path, next, path.Length);
                    next[path.Length] = n.id;
                    queue.Enqueue(next);
                }
            }
            Assert.Greater(taps, 150, "the walk should have exercised a good number of buttons (did " + taps + ")");
            Assert.IsTrue(seen.Contains("btn.build") && seen.Contains("hud.settings") && seen.Contains("nav.more"), "the walk starts from the facility screen");
        }

        // ------------------------------------------------------------------ persistence

        [Test]
        public void SaveThenReloadRestoresTheSameFacility()
        {
            var p = new Plat();
            var app = NewGame(p, true);
            var g = app.G;
            foreach (var r in RoomData.Resources) g.Gain(r.id, 500, true);
            Tap(app, p, "btn.build");
            Tap(app, p, "card.build.quarters");
            for (int x = 0; x < g.S.facility.cols; x++) if (Find(app, "cell." + x + ".0") != null) Tap(app, p, "cell." + x + ".0");
            app.G.RenameFacility("Second Hollow");
            p.Advance(120); Step(app, p);
            int rooms = g.S.facility.rooms.Count, humans = g.S.humans.Count;
            uint seed = g.S.seed;
            double scrap = Math.Floor(g.Res("scrap"));
            app.OnPause(true);                                         // the host is going away: this must save
            Assert.GreaterOrEqual(p.scheduled, 1, "pausing hands the notification plan to the host");

            var p2 = new Plat(p.store);
            p2.wall = p.wall; p2.local = p.local;
            var app2 = Boot(p2);
            Assert.AreEqual(UiApp.Slots[0], app2.LastSlot);
            var info = app2.SlotSummary(UiApp.Slots[0]);
            Assert.IsTrue(info.exists);
            Assert.AreEqual("Second Hollow", info.facility);
            Assert.IsTrue(Tap(app2, p2, "btn.continue"), "the title offers Continue");
            Assert.AreEqual("facility", app2.CurrentScreen);
            Assert.AreEqual("Second Hollow", app2.G.S.facilityName);
            Assert.AreEqual(seed, app2.G.S.seed);
            Assert.AreEqual(rooms, app2.G.S.facility.rooms.Count);
            Assert.AreEqual(humans, app2.G.S.humans.Count);
            Assert.AreEqual(scrap, Math.Floor(app2.G.Res("scrap")), 2.0);
            Validate(app2, "reloaded facility");
        }

        [Test]
        public void AutosaveHappensWithoutBeingAsked()
        {
            var p = new Plat();
            var app = NewGame(p, true);
            int saves = app.SaveCount;
            app.G.Gain("scrap", 10, true);
            app.G.Touch();
            for (int i = 0; i < 80; i++) { p.Advance(0.5); Step(app, p, 0.5); }      // forty seconds of play
            Assert.Greater(app.SaveCount, saves, "a dirty game autosaves within about half a minute");
        }

        [Test]
        public void SettingsTogglesPersistAndReachTheHost()
        {
            var p = new Plat();
            var app = Boot(p);
            Tap(app, p, "btn.settings");
            Assert.AreEqual("settings", app.CurrentScreen);
            bool haptics = app.Prefs.haptics;
            int applied = p.applied;
            Assert.IsTrue(Tap(app, p, "set.haptics"));
            Assert.AreEqual(!haptics, app.Prefs.haptics);
            Assert.Greater(p.applied, applied, "changing a setting calls ApplySettings");
            Assert.AreSame(app.Prefs, p.lastSettings);
            Tap(app, p, "tab.settings.display");
            Assert.IsTrue(Tap(app, p, "set.largetext"));
            Assert.IsTrue(app.Prefs.largeText);
            Assert.IsTrue(Tap(app, p, "set.quality.2"));
            Assert.AreEqual(2, app.Prefs.quality);
            Tap(app, p, "tab.settings.privacy");
            Assert.IsFalse(app.Prefs.analytics, "analytics is opt-in: off until asked for");
            Assert.IsTrue(Tap(app, p, "set.analytics"));
            Assert.IsTrue(app.Prefs.analytics);

            var app2 = Boot(new Plat(p.store));
            Assert.AreEqual(!haptics, app2.Prefs.haptics);
            Assert.IsTrue(app2.Prefs.largeText);
            Assert.AreEqual(2, app2.Prefs.quality);
            Assert.IsTrue(app2.Prefs.analytics);
        }

        [Test]
        public void LargeTextScalesTheTheme()
        {
            var p = new Plat();
            var app = Boot(p);
            float before = UiTheme.Classes["t-body"].size ?? 0;
            int themeVersion = UiTheme.Version;
            app.Prefs.largeText = true;
            app.PrefsChanged();
            float after = UiTheme.Classes["t-body"].size ?? 0;
            Assert.Greater(after, before * 1.15f);
            Assert.Greater(UiTheme.Version, themeVersion, "hosts are told the classes changed");
            app.Prefs.largeText = false;
            app.PrefsChanged();
        }

        // ------------------------------------------------------------------ version discipline

        [Test]
        public void IdleFramesDoNotBumpVersion()
        {
            var p = new Plat();
            var app = Boot(p);
            for (int i = 0; i < 20; i++) Step(app, p, 0.5);
            int v = app.Version;
            for (int i = 0; i < 200; i++) Step(app, p, 0.016);
            Assert.AreEqual(v, app.Version, "the title screen is static: no frame may ask for a re-render");

            app = NewGame(p, true);
            for (int i = 0; i < 40; i++) Step(app, p, 0.5);            // let the greeting, toasts and DAVE finish
            app.CloseAllModals();
            Step(app, p);
            v = app.Version;
            for (int i = 0; i < 120; i++) Step(app, p, 0.016);          // two seconds, clock frozen, nothing happening
            Assert.AreEqual(v, app.Version, "an idle facility with a frozen clock must not re-render");
        }

        [Test]
        public void VersionBumpsWhenSomethingVisibleChanges()
        {
            var p = new Plat();
            var app = NewGame(p, true);
            for (int i = 0; i < 40; i++) Step(app, p, 0.5);
            int v = app.Version;
            Assert.IsTrue(Tap(app, p, "nav.more"));
            Assert.Greater(app.Version, v, "opening a modal");
            v = app.Version;
            Assert.IsTrue(app.OnBack());
            Assert.Greater(app.Version, v, "closing a modal");
            v = app.Version;
            app.Toast("Testing.");
            Assert.Greater(app.Version, v, "a toast");
            v = app.Version;
            app.G.Gain("scrap", 25, true);
            app.G.Touch();
            Step(app, p);
            Assert.Greater(app.Version, v, "a change in the simulation");
            v = app.Version;
            app.CanvasWidth = 1500;
            Step(app, p);
            Assert.Greater(app.Version, v, "a layout change");
        }

        // ------------------------------------------------------------------ back, pause, modals

        [Test]
        public void BackUnwindsModalsThenScreensThenAsksBeforeLeaving()
        {
            var p = new Plat();
            var app = Boot(p);
            Assert.IsFalse(app.OnBack(), "Back at the title root is the host's to handle");
            Tap(app, p, "btn.settings");
            Assert.IsTrue(app.OnBack());
            Assert.AreEqual("title", app.CurrentScreen);

            app = NewGame(p, true);
            for (int i = 0; i < 30; i++) Step(app, p, 0.5);
            Assert.IsTrue(app.Go("people"));
            app.Info("A Notice", "It says nothing of value.");
            Assert.AreEqual(1, app.ModalCount);
            Assert.IsTrue(app.OnBack());
            Assert.AreEqual(0, app.ModalCount, "first the modal");
            Assert.AreEqual("people", app.CurrentScreen);
            Assert.IsTrue(app.OnBack());
            Assert.AreEqual("facility", app.CurrentScreen, "then the screen");
            Tap(app, p, "btn.build");
            Assert.IsTrue(app.OnBack());
            Assert.NotNull(Find(app, "btn.build"), "then the facility's own mode");
            Assert.IsTrue(app.OnBack(), "the facility root asks before leaving");
            Assert.Greater(app.ModalCount, 0);
            Assert.NotNull(Find(app, "btn.leave.title"));
            Assert.IsTrue(app.OnBack());
            Assert.AreEqual(0, app.ModalCount);
            Assert.NotNull(app.G, "and declining keeps the game running");
        }

        [Test]
        public void ModalBodiesAreSolidToTouch()
        {
            // Hosts let taps fall through any node without onClick, so every modal body must carry one or a tap on the
            // dialog itself would reach the scrim behind it and close it.
            var p = new Plat();
            var app = NewGame(p, true);
            app.Info("A Notice", "Solid.");
            app.OpenRoom(app.G.RoomOfDef("hydro").id);
            Tap(app, p, "res.food");
            var root = app.Render();
            int checkedBodies = 0;
            for (int i = 0; i < root.kids.Count; i++)
            {
                var layer = root.kids[i];
                if (layer.key == null || !layer.key.StartsWith("modal.")) continue;
                bool hasScrim = false;
                var all = new List<VNode>();
                Flatten(layer, all);
                foreach (var n in all) if (n.id != null && n.id.StartsWith("scrim.")) hasScrim = true;
                bool solid = layer.onClick != null;
                foreach (var n in all) if (n != layer && n.kind != NodeKind.Button && n.onClick != null) solid = true;
                Assert.IsTrue(solid, "modal layer " + layer.key + " has no tap-swallowing body" + (hasScrim ? " in front of its scrim" : ""));
                checkedBodies++;
            }
            Assert.GreaterOrEqual(checkedBodies, 3);
        }

        [Test]
        public void EnteringAnotherGame_StartsEveryScreenAfresh()
        {
            // Two facilities from one seed, so their specimens, staff and rooms share ids: a dossier, a pick or a
            // half-made plan left open in the first must not turn up in the second (another file, or the next run).
            var a = TestKit.RichWorld(31); var b = TestKit.RichWorld(31);
            var p = new Plat(); p.wall = a.wall; p.local = a.local;
            var app = Boot(p);
            app.EnterGame(a.g, UiApp.Slots[0], false); Step(app, p);
            int id = a.S.aliens[0].id;
            Assert.IsNotNull(b.g.AlienById(id), "the second facility has a specimen with the same id");

            app.OpenSpecimen(id); Step(app, p);
            Assert.AreEqual("specimens", app.CurrentScreen);
            Assert.IsNull(Find(app, "spec." + id), "a dossier is open in the first facility");
            app.OpenBreeding(id); Step(app, p);
            app.OpenGenetics(id); Step(app, p);
            app.Reset("expeditions"); Step(app, p);
            string target = null;
            for (int i = 0; i < WorldData.Locations.Count && target == null; i++)
                if (a.g.ExpeditionGate(WorldData.Locations[i].id) == null) target = WorldData.Locations[i].id;
            Assert.NotNull(target);
            Assert.IsTrue(Tap(app, p, "loc." + target));
            Assert.IsTrue(Tap(app, p, "btn.exp.plan"));
            Assert.IsTrue(Tap(app, p, "btn.squad.best"));
            Assert.NotNull(Find(app, "btn.exp.send"), "an expedition is being planned in the first facility");
            Tap(app, p, "nav.facility");
            app.LeaveGame(); Step(app, p);

            app.EnterGame(b.g, UiApp.Slots[1], false); Step(app, p);
            Assert.IsTrue(app.Go("specimens")); Step(app, p);
            Assert.NotNull(Find(app, "spec." + id), "the second facility's specimens open on the roster, not on a dossier picked in the first");
            Assert.IsTrue(app.Go("expeditions")); Step(app, p);
            Assert.IsNull(Find(app, "btn.exp.send"), "the second facility's map, not the first facility's half-made plan");
            Assert.IsTrue(Tap(app, p, "loc." + target));
            Assert.IsTrue(Tap(app, p, "btn.exp.plan"));
            Assert.IsTrue(Find(app, "btn.exp.send").disabled, "a fresh plan has nobody on it: the first facility's squad picks do not carry over");
            Assert.IsFalse(app.HatchShowing); Assert.IsFalse(app.RevealShowing);
            Validate(app, "second facility");
        }

        [Test]
        public void PauseSavesAndResumeReportsTheAbsence()
        {
            var p = new Plat();
            var app = NewGame(p, true);
            for (int i = 0; i < 30; i++) { p.Advance(1); Step(app, p, 0.5); }
            int saves = app.SaveCount;
            app.OnPause(true);
            Assert.Greater(app.SaveCount, saves, "pause saves");
            p.Advance(4 * 3600);
            app.OnPause(false);
            Step(app, p);
            Assert.IsTrue(app.ModalOpen("away"), "four hours away earns a report");
            Validate(app, "away report");
            Assert.IsTrue(Tap(app, p, "btn.away.ok"));
            Assert.IsFalse(app.ModalOpen("away"));
            Assert.IsNull(app.G.S.away, "dismissing the report clears it in the simulation");
        }

        [Test]
        public void LockedDepartmentsExplainThemselves()
        {
            var p = new Plat();
            var app = NewGame(p);
            string why = app.ScreenLocked("expeditions");
            Assert.IsNotNull(why, "expeditions are locked on day one");
            Assert.IsFalse(app.Go("expeditions"));
            Assert.AreEqual("facility", app.CurrentScreen);
            Assert.AreEqual(why, app.LastToast, "the refusal says what unlocks it");
        }

        [Test]
        public void DeletingASaveNeedsTheTypedWord()
        {
            var p = new Plat();
            var app = NewGame(p, true);
            app.SaveNow();
            app.LeaveGame();
            Step(app, p);
            Assert.AreEqual("title", app.CurrentScreen);
            Assert.IsTrue(Tap(app, p, "btn.files"));
            Assert.IsTrue(Tap(app, p, "btn.slot.delete." + UiApp.Slots[0]));
            Tap(app, p, "btn.delete.yes");
            Assert.IsTrue(SaveSystem.SlotExists(p.store, UiApp.Slots[0]), "nothing is deleted until DELETE is typed");
            var input = Find(app, "input.delete");
            Assert.NotNull(input);
            input.onChange("DELETE");
            Step(app, p);
            Assert.IsTrue(Tap(app, p, "btn.delete.yes"));
            Assert.IsFalse(SaveSystem.SlotExists(p.store, UiApp.Slots[0]));
        }

        [Test]
        public void TheRenameBoxBelongsToTheFacilityThatIsOpen()
        {
            var p = new Plat();
            var app = NewGame(p, true);
            string first = app.G.S.facilityName;
            app.Reset("settings"); Step(app, p);
            Assert.IsTrue(Tap(app, p, "tab.settings.files"));
            Assert.AreEqual(first, Find(app, "input.rename").text);
            app.SaveNow();
            app.LeaveGame();
            Step(app, p);

            // another file: its own name in the box, and nothing to rename until something is typed
            app.StartNewGame(UiApp.Slots[1], "Second Site", "standard");
            app.G.SkipTutorial();
            Step(app, p);
            string second = app.G.S.facilityName;
            Assert.AreNotEqual(first, second);
            app.Reset("settings"); Step(app, p);
            Assert.IsTrue(Tap(app, p, "tab.settings.files"));
            Assert.AreEqual(second, Find(app, "input.rename").text, "not the previous facility's name");
            Assert.IsTrue(Find(app, "btn.rename").disabled);
            Tap(app, p, "btn.rename");
            Assert.AreEqual(second, app.G.S.facilityName);
        }
    }
}
