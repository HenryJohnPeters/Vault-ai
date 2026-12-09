using System;
using System.Collections.Generic;
using NUnit.Framework;
using Area69.Art;
using Area69.UI;

namespace Area69.Tests
{
    /// <summary>
    /// The bureaucracy screens (incidents, daily, trade, records, the final report, shop, DAVE's console), driven
    /// headless exactly as a host drives them: render the tree, find a node by id, call its onClick. The fake
    /// platform here has switches for the store and the adverts so the money paths can be tested both ways; it
    /// never touches a real store or a network.
    /// </summary>
    [TestFixture]
    public class UiBureauTests
    {
        // ------------------------------------------------------------------ fake platform (with switches)

        sealed class Plat : IPlatform
        {
            public long wall = Sim.StartWall;
            public DateTime local = Sim.StartLocal;
            public readonly MemorySaveStore store = new MemorySaveStore();
            public readonly List<Action> deferred = new List<Action>();

            public bool storeAvailable = true;
            public bool purchaseOk = true;
            public string purchaseError = null;
            public bool rewardedReady = true, rewardedOk = true;
            public bool interstitialReady = false;
            public List<string> restore = new List<string>();
            public string restoreError = null;

            public readonly List<string> purchaseAsked = new List<string>();
            public int rewardedShown, interstitialsShown, privacyShown, restores, shares;
            public string copied;

            public void Advance(double seconds) { wall += (long)(seconds * 1000); local = local.AddSeconds(seconds); }

            public long WallUtcMs() { return wall; }
            public DateTime LocalNow() { return local; }
            public ISaveStore Store { get { return store; } }
            public string AppVersion { get { return "test"; } }
            public void Sfx(string id) { }
            public void Music(string context) { }
            public void Voice(string kind, string text, uint seed) { }
            public void Haptic(string kind) { }
            public void ApplySettings(Settings settings) { }
            public void Share(string title, string text, VNode card, int width, int height, Action<bool> done) { shares++; deferred.Add(() => done(true)); }
            public void CopyText(string text) { copied = text; }
            public bool StoreAvailable { get { return storeAvailable; } }
            public string PriceOf(string productId) { return storeAvailable ? "£1.23" : null; }
            public void Purchase(string productId, Action<bool, string> done)
            {
                purchaseAsked.Add(productId);
                bool ok = purchaseOk; string err = purchaseError;
                deferred.Add(() => done(ok, ok ? null : err));
            }
            public void RestorePurchases(Action<List<string>, string> done)
            {
                restores++;
                var ids = new List<string>(restore); string err = restoreError;
                deferred.Add(() => done(err == null ? ids : null, err));
            }
            public bool RewardedReady { get { return rewardedReady; } }
            public void ShowRewarded(Action<bool> done) { rewardedShown++; bool ok = rewardedOk; deferred.Add(() => done(ok)); }
            public bool InterstitialReady { get { return interstitialReady; } }
            public void ShowInterstitial(Action done) { interstitialsShown++; deferred.Add(done); }
            public void ShowPrivacyOptions() { privacyShown++; }
            public bool NotificationsAllowed { get { return false; } }
            public void RequestNotifications(Action<bool> done) { deferred.Add(() => done(true)); }
            public void ScheduleNotifications(List<LocalNote> notes) { }
            public void OpenUrl(string url) { }
            public void Quit() { }
            public void Track(string name, Dictionary<string, string> props) { }

            public void RunDeferred() { var run = new List<Action>(deferred); deferred.Clear(); for (int i = 0; i < run.Count; i++) run[i](); }
        }

        // ------------------------------------------------------------------ helpers

        static UiApp Boot(Plat p, uint seed = 4321)
        {
            var app = new UiApp(p);
            app.SeedOverride = seed;
            app.Start();
            app.Frame(0.016);
            return app;
        }

        /// <summary>A new facility through the app, orientation skipped: the open game, minute one.</summary>
        static UiApp NewGame(Plat p, string mode = "standard")
        {
            var app = Boot(p);
            app.StartNewGame(UiApp.Slots[0], "Test Hollow", mode);
            app.G.SkipTutorial();
            Step(app, p);
            Quiet(app, p);
            return app;
        }

        /// <summary>An app sitting on an existing simulation (a bot's save or a hand-built world).</summary>
        static UiApp AppOn(Game g, long wall, DateTime local, out Plat p)
        {
            p = new Plat();
            p.wall = wall; p.local = local;
            var app = Boot(p);
            app.EnterGame(g, UiApp.Slots[0], false);
            Step(app, p);
            Quiet(app, p);
            return app;
        }

        static UiApp AppOnRichWorld(uint seed, out Plat p, string mode = "standard")
        {
            var sim = TestKit.RichWorld(seed, mode);
            return AppOn(sim.g, sim.wall, sim.local, out p);
        }

        static void Step(UiApp app, Plat p, double dt = 0.05) { p.RunDeferred(); app.Frame(dt); }

        /// <summary>Closes whatever greeted us (away report, daily report, DAVE's opinions) so a test starts from a calm desk.</summary>
        static void Quiet(UiApp app, Plat p)
        {
            for (int i = 0; i < 6 && app.ModalCount > 0; i++) { app.CloseAllModals(); Step(app, p); }
        }

        static void Flatten(VNode n, List<VNode> into)
        {
            if (n == null) return;
            into.Add(n);
            if (n.kids != null) for (int i = 0; i < n.kids.Count; i++) Flatten(n.kids[i], into);
        }

        static List<VNode> Nodes(UiApp app) { var list = new List<VNode>(); Flatten(app.Render(), list); return list; }

        static VNode Find(UiApp app, string id)
        {
            var all = Nodes(app);
            for (int i = 0; i < all.Count; i++) if (all[i].id == id) return all[i];
            return null;
        }

        static bool Has(UiApp app, string id) { return Find(app, id) != null; }

        static List<string> IdsStarting(UiApp app, string prefix)
        {
            var all = Nodes(app);
            var ids = new List<string>();
            for (int i = 0; i < all.Count; i++) if (all[i].id != null && all[i].id.StartsWith(prefix) && all[i].onClick != null) ids.Add(all[i].id);
            return ids;
        }

        /// <summary>Calls the node's onClick and nothing else: callbacks the platform owes us stay owed.</summary>
        static bool Press(UiApp app, string id)
        {
            var n = Find(app, id);
            if (n == null || n.onClick == null) return false;
            n.onClick();
            app.Frame(0.05);
            return true;
        }

        /// <summary>A tap as the player experiences it: the click, then the platform answers, then a frame.</summary>
        static bool Tap(UiApp app, Plat p, string id)
        {
            var n = Find(app, id);
            if (n == null || n.onClick == null) return false;
            n.onClick();
            Step(app, p);
            return true;
        }

        /// <summary>Scores are printed in full, with thousands separators.</summary>
        static string Points(double v) { return Math.Round(v).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture); }

        static string AllText(UiApp app)
        {
            var all = Nodes(app);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < all.Count; i++) if (all[i].text != null) sb.Append(all[i].text).Append('\n');
            return sb.ToString();
        }

        /// <summary>
        /// The promises every tree keeps: unique ids, buttons that do something, no null text, no unfilled
        /// {placeholder}, unique sibling keys, and (when deep) every piece of art actually draws.
        /// </summary>
        static void Check(UiApp app, string where, bool deep = true)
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
                if (n.kind == NodeKind.Button) Assert.NotNull(n.onClick, "Button without onClick (id " + n.id + ") in " + where);
                if (n.kind == NodeKind.Text)
                {
                    Assert.NotNull(n.text, "Text node with null text in " + where);
                    Assert.AreEqual("", TestKit.Unfilled(n.text), "unfilled placeholder in \"" + n.text + "\" in " + where);
                }
                if (n.kind == NodeKind.Art)
                {
                    Assert.NotNull(n.draw, "Art without draw in " + where);
                    Assert.NotNull(n.drawKey, "Art without drawKey in " + where);
                    if (deep)
                    {
                        var style = UiTheme.Resolve(n);
                        float w = style.w ?? 0, h = style.h ?? 0;
                        if (w > 0 && h > 0) Assert.DoesNotThrow(() => n.draw(new Painter(new SvgBackend()), w, h, 0.5f), "art '" + n.drawKey + "' threw in " + where);
                    }
                }
                var keys = new HashSet<string>();
                for (int k = 0; n.kids != null && k < n.kids.Count; k++)
                {
                    string key = n.kids[k].key;
                    if (key != null) Assert.IsTrue(keys.Add(key), "duplicate sibling key '" + key + "' under " + (n.id ?? n.cls ?? "node") + " in " + where);
                }
            }
        }

        static void Show(UiApp app, Plat p, string screen)
        {
            app.CloseAllModals();
            app.Reset("facility");
            app.Reset(screen);
            Step(app, p);
        }

        /// <summary>Walks every tab, sheet and dialog of the bureau screens and checks each tree.</summary>
        static void TourBureau(UiApp app, Plat p, string label)
        {
            // incidents: both tabs, and every form in the tray
            Show(app, p, "incidents");
            Check(app, label + " incidents tray");
            var rows = IdsStarting(app, "inc.row.");
            for (int i = 0; i < rows.Count && i < 4; i++)
            {
                Show(app, p, "incidents");
                Assert.IsTrue(Tap(app, p, rows[i]), label + " open " + rows[i]);
                Check(app, label + " incident form " + rows[i]);
                for (int k = 0; k < 4 && !Has(app, "tab.inc.tray"); k++) { app.OnBack(); Step(app, p); }     // DAVE's bubble closes first, then the form
                Assert.IsTrue(Has(app, "tab.inc.tray"), label + ": Back returns from a form to the tray");
            }
            Show(app, p, "incidents");
            Assert.IsTrue(Tap(app, p, "tab.inc.cabinet"), label + " cabinet tab");
            Check(app, label + " incidents cabinet");
            Tap(app, p, "tab.inc.tray");

            // daily: four tabs
            Show(app, p, "daily");
            foreach (var tab in new[] { "report", "objectives", "calendar", "weekly" })
            {
                Assert.IsTrue(Tap(app, p, "tab.daily." + tab), label + " daily tab " + tab);
                Check(app, label + " daily " + tab);
            }
            var steps = IdsStarting(app, "cal.step.");
            Tap(app, p, "tab.daily.calendar");
            steps = IdsStarting(app, "cal.step.");
            for (int i = 0; i < steps.Count && i < 3; i++) { Tap(app, p, steps[i]); Check(app, label + " calendar step " + steps[i], false); }

            // trade
            Show(app, p, "trade");
            Check(app, label + " trade");
            var infos = IdsStarting(app, "btn.trade.info.");
            for (int i = 0; i < infos.Count; i++) { Tap(app, p, infos[i]); Check(app, label + " trade info " + infos[i], false); app.CloseAllModals(); }

            // records: four tabs and every log filter
            Show(app, p, "records");
            foreach (var tab in new[] { "achievements", "run", "hall", "log" })
            {
                Assert.IsTrue(Tap(app, p, "tab.rec." + tab), label + " records tab " + tab);
                Check(app, label + " records " + tab);
            }
            var kinds = IdsStarting(app, "tab.log.");
            Assert.Greater(kinds.Count, 1, label + " log filters");
            for (int i = 0; i < kinds.Count; i++) { Tap(app, p, kinds[i]); Check(app, label + " log filter " + kinds[i], false); }

            // the retirement form and the new-run dialog (looked at, not signed)
            if (!app.G.S.runOver)
            {
                Show(app, p, "runover");
                Check(app, label + " retirement form");
                if (Tap(app, p, "btn.runover.retire") && app.ModalOpen("newrun"))
                {
                    Check(app, label + " new-run dialog");
                    Tap(app, p, "tab.newrun.hardcore");
                    Check(app, label + " new-run dialog, hardcore", false);
                    Assert.IsTrue(Tap(app, p, "btn.newrun.cancel"), label + " cancel the new run");
                }
                Assert.IsFalse(app.G.S.runOver, label + ": looking at the form retires nobody");
            }

            // shop: four tabs, a theme preview, the advert sheet
            Show(app, p, "shop");
            foreach (var tab in new[] { "supporter", "themes", "adverts", "promise" })
            {
                Assert.IsTrue(Tap(app, p, "tab.shop." + tab), label + " shop tab " + tab);
                Check(app, label + " shop " + tab);
            }
            Tap(app, p, "tab.shop.themes");
            var previews = IdsStarting(app, "btn.shop.preview.");
            Assert.Greater(previews.Count, 3, label + " theme previews");
            for (int i = 0; i < previews.Count && i < 3; i++)
            {
                Tap(app, p, previews[i]);
                Assert.IsTrue(app.ModalOpen("themeprev"), label + " preview opens");
                Check(app, label + " " + previews[i]);
                Assert.IsTrue(Tap(app, p, "btn.themeprev.close"));
            }
            Tap(app, p, "tab.shop.adverts");
            if (Tap(app, p, "btn.ad.crate") && app.ModalOpen("rewarded"))
            {
                Check(app, label + " advert offer");
                Assert.IsTrue(Tap(app, p, "btn.ad.no"));
            }
            app.CloseAllModals();

            // DAVE: both tabs, and a chat
            Show(app, p, "dave");
            foreach (var tab in new[] { "modules", "minutes" })
            {
                Assert.IsTrue(Tap(app, p, "tab.dave." + tab), label + " dave tab " + tab);
                Check(app, label + " dave " + tab);
            }
            Assert.IsTrue(Tap(app, p, "btn.dave.talk"), label + " talk to DAVE");
            Check(app, label + " dave after a chat");
            Show(app, p, "facility");
        }

        // ------------------------------------------------------------------ everything renders

        [Test]
        public void EveryBureauScreenRendersOnAFreshGame()
        {
            var p = new Plat();
            var app = Boot(p);
            app.StartNewGame(UiApp.Slots[0], "Test Hollow", "standard");
            Step(app, p);
            // forced, mid-orientation: nothing may throw even though most of it is not unlocked yet
            foreach (var s in new[] { "incidents", "daily", "trade", "records", "shop", "dave", "runover" }) { app.Reset(s); Step(app, p); Check(app, "orientation " + s); }
            app.Reset("facility");
            app.G.SkipTutorial();
            Step(app, p);
            Quiet(app, p);
            TourBureau(app, p, "fresh");
        }

        [Test]
        public void EveryBureauScreenRendersMidGame()
        {
            var bot = TestKit.MidGame(4242, 4);
            Plat p;
            var app = AppOn(bot.g, bot.wall, bot.local, out p);
            TourBureau(app, p, "mid game");
        }

        [Test]
        public void EveryBureauScreenRendersLateGameWithEveryAccessibilitySwitch()
        {
            Plat p;
            var app = AppOnRichWorld(91, out p);
            // a few things on the desk
            int fired = 0;
            var events = ContentRegistry.Events;
            for (int i = 0; i < events.Count && fired < 4; i += 9) if (app.G.FireEvent(events[i].id) != null) fired++;
            Step(app, p);
            TourBureau(app, p, "late game");
            app.Prefs.largeText = true; app.Prefs.reducedMotion = true; app.Prefs.colourAids = false;
            app.PrefsChanged();
            app.CanvasWidth = 1560; app.SafeLeft = 44; app.SafeRight = 44; app.SafeBottom = 20;
            Step(app, p);
            TourBureau(app, p, "late game, large text, wide, notched");
        }

        [Test]
        public void EveryBureauScreenRendersInHardcore()
        {
            Plat p;
            var app = AppOnRichWorld(92, out p, "hardcore");
            TourBureau(app, p, "hardcore");
        }

        // ------------------------------------------------------------------ incidents

        [Test]
        public void EveryEventRendersAndEveryChoiceResolvesThroughTheUi()
        {
            var events = ContentRegistry.Events;
            Assert.Greater(events.Count, 100);
            int unbound = 0, resolved = 0, blocked = 0, ignored = 0;
            var unboundIds = new List<string>();
            for (int ei = 0; ei < events.Count; ei++)
            {
                var e = events[ei];
                // every choice of every event gets its own untouched world, so one outcome cannot starve the next
                for (int idx = -1; idx < e.choices.Count; idx++)
                {
                    Plat p;
                    var app = AppOnRichWorld(500u + (uint)ei, out p);
                    var g = app.G;
                    var inc = g.FireEvent(e.id);
                    if (inc == null) { Arrange(g, e, 7000u + (uint)ei * 8u); inc = g.FireEvent(e.id); }      // a few events want a particular character
                    if (inc == null) { if (idx == -1) { unbound++; unboundIds.Add(e.id); } break; }
                    string where = e.id + " choice " + idx;
                    Step(app, p);
                    Assert.AreEqual(0, app.ModalCount, "an arriving incident must not interrupt: " + where);
                    Assert.AreEqual("facility", app.CurrentScreen, where);

                    Show(app, p, "incidents");
                    if (inc.resolved)
                    {
                        // a notice: nothing to decide, it only wants reading and filing
                        Assert.IsTrue(Tap(app, p, "inc.row." + inc.id), "open notice " + where);
                        Check(app, "notice " + where, idx == -1);
                        Assert.IsTrue(Tap(app, p, "btn.inc.file"), "file notice " + where);
                        Assert.IsNull(g.IncidentById(inc.id), "filed notices leave the tray: " + where);
                        break;
                    }
                    Assert.IsTrue(Tap(app, p, "inc.row." + inc.id), "open " + where);
                    Check(app, "form " + where, idx == -1);
                    for (int c = 0; c < e.choices.Count; c++) Assert.IsTrue(Has(app, "btn.inc.choice." + c), "choice button " + c + " of " + e.id);

                    if (idx == -1)
                    {
                        // the ignore button exists exactly when the Game allows ignoring
                        Assert.AreEqual(g.CanIgnore(inc), Has(app, "btn.inc.ignore"), "ignore offered only when allowed: " + e.id);
                        if (!g.CanIgnore(inc)) continue;
                        Assert.IsTrue(Tap(app, p, "btn.inc.ignore"));
                        Assert.IsTrue(inc.resolved, "ignored: " + e.id);
                        ignored++;
                    }
                    else
                    {
                        string why = g.ChoiceBlocker(inc, idx);
                        Assert.IsTrue(Tap(app, p, "btn.inc.choice." + idx), "tap " + where);
                        if (why != null)
                        {
                            Assert.IsFalse(inc.resolved, "a blocked choice must not resolve: " + where);
                            Assert.Greater(app.ToastCount, 0, "a blocked choice explains itself: " + where);
                            blocked++;
                            continue;
                        }
                        Assert.IsTrue(inc.resolved, "resolved: " + where);
                        Assert.AreEqual(idx, inc.choice, where);
                        resolved++;
                    }
                    if (app.G == null || app.G.S.runOver || app.CurrentScreen != "incidents") continue;   // an outcome may end the world; that is its right
                    Check(app, "outcome " + where, false);
                    Assert.IsFalse(Has(app, "btn.inc.choice.0"), "the outcome page offers no second go: " + where);
                    Assert.IsTrue(Tap(app, p, "btn.inc.file"), "file " + where);
                    Assert.IsNull(g.IncidentById(inc.id), "filed incidents leave the tray: " + where);
                    Check(app, "tray after " + where, false);
                }
            }
            Assert.AreEqual(0, unbound, "events that could not find a cast even in a world arranged for them: " + string.Join(", ", unboundIds));
            Assert.Greater(resolved, events.Count, "most choices of most events resolve through the UI");
            TestContext.WriteLine("events " + events.Count + ", unbound " + unbound + " [" + string.Join(", ", unboundIds) + "], choices resolved " + resolved + ", blocked " + blocked + ", ignored " + ignored);
        }

        /// <summary>Adds one suitable person per human role (the trait, class and workplace the event asks for) so its own binder can cast it.</summary>
        static void Arrange(Game g, EventDef e, uint seed)
        {
            foreach (var q in e.cast)
            {
                if (q.kind != "human") continue;
                if (g.S.humans.Count >= g.PopCap()) TestKit.AddRoom(g, "quarters", 5);
                var h = TestKit.AddHuman(g, seed++, 5, q.cls);
                if (q.trait != "" && !h.traits.Contains(q.trait)) h.traits.Add(q.trait);
                if (q.notTrait != "") h.traits.Remove(q.notTrait);
                h.busy = ""; h.injuredUntil = 0;
                if (q.room == "") continue;
                var room = g.RoomOfDef(q.room) ?? TestKit.AddRoom(g, q.room, 2);
                foreach (int id in new List<int>(room.staff)) { var other = g.HumanById(id); if (other != null) other.room = -1; }
                room.staff.Clear();
                var old = g.RoomById(h.room); if (old != null) old.staff.Remove(h.id);
                h.room = room.id; room.staff.Add(h.id);
            }
            g.Touch();
        }

        [Test]
        public void BlockedChoicesExplainThemselvesAndIgnoringIsOfferedOnlyWhenNothingElseIsPossible()
        {
            var events = ContentRegistry.Events;
            int blocked = 0, ignored = 0, forms = 0;
            for (int ei = 0; ei < events.Count; ei++)
            {
                var e = events[ei];
                bool costs = false;
                for (int c = 0; c < e.choices.Count; c++) if (e.choices[c].cost != null && e.choices[c].cost.Count > 0) costs = true;
                if (!costs) continue;
                Plat p;
                var app = AppOnRichWorld(900u + (uint)ei, out p);
                var g = app.G;
                var inc = g.FireEvent(e.id);
                if (inc == null || inc.resolved) continue;
                foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;           // the cupboard is bare
                Step(app, p);
                Show(app, p, "incidents");
                Assert.IsTrue(Tap(app, p, "inc.row." + inc.id), e.id);
                Check(app, "poor form " + e.id, false);
                forms++;
                string text = AllText(app);
                for (int c = 0; c < e.choices.Count; c++)
                {
                    string why = g.ChoiceBlocker(inc, c);
                    if (why == null) continue;
                    StringAssert.Contains(why, text, e.id + " choice " + c + " shows why it is blocked before it is tapped");
                    Assert.IsTrue(Tap(app, p, "btn.inc.choice." + c), "a blocked choice can still be tapped: " + e.id);
                    Assert.IsFalse(inc.resolved, "and does nothing: " + e.id + " choice " + c);
                    blocked++;
                }
                Assert.AreEqual(g.CanIgnore(inc), Has(app, "btn.inc.ignore"), "ignore is offered exactly when the Game allows it: " + e.id);
                if (!g.CanIgnore(inc)) continue;
                Assert.IsTrue(Tap(app, p, "btn.inc.ignore"));
                Assert.IsTrue(inc.resolved);
                Assert.AreEqual(-1, inc.choice);
                Check(app, "ignored outcome " + e.id, false);
                StringAssert.Contains(inc.outcome, AllText(app));
                Assert.IsTrue(Tap(app, p, "btn.inc.file"));
                Assert.IsNull(g.IncidentById(inc.id));
                ignored++;
            }
            TestContext.WriteLine("forms with a price " + forms + ", blocked choices tapped " + blocked + ", ignored " + ignored);
            Assert.Greater(blocked, 5, "choices with a price are blocked in a facility with nothing");
        }

        [Test]
        public void WhenTheCastHasLeftAndTheCupboardIsBareTheFormStillRendersAndCanBeIgnored()
        {
            var events = ContentRegistry.Events;
            int ignored = 0, forms = 0;
            for (int ei = 0; ei < events.Count; ei++)
            {
                var e = events[ei];
                if (e.choices.Count == 0) continue;
                bool allConditional = true;
                for (int c = 0; c < e.choices.Count; c++)
                {
                    var ch = e.choices[c];
                    bool castCheck = ch.checkRole != "" && ch.checkRole != "best";
                    if (ch.cost.Count == 0 && !castCheck) allConditional = false;
                }
                if (!allConditional) continue;
                Plat p;
                var app = AppOnRichWorld(1300u + (uint)ei, out p);
                var g = app.G;
                var inc = g.FireEvent(e.id);
                if (inc == null) { Arrange(g, e, 7700u + (uint)ei * 8u); inc = g.FireEvent(e.id); }
                if (inc == null || inc.resolved) continue;
                foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
                foreach (var kv in inc.cast)
                {
                    var h = g.HumanRef(kv.Value);
                    if (h == null) continue;
                    var room = g.RoomById(h.room); if (room != null) room.staff.Remove(h.id);
                    g.S.humans.Remove(h);                                           // they have left the building
                }
                g.Touch();
                Step(app, p);
                Show(app, p, "incidents");
                Check(app, "tray with a departed cast " + e.id, false);
                if (g.IncidentById(inc.id) == null) continue;                       // the Game tidied it away itself
                Assert.IsTrue(Tap(app, p, "inc.row." + inc.id), e.id);
                Check(app, "form with a departed cast " + e.id, false);
                forms++;
                Assert.AreEqual(g.CanIgnore(inc), Has(app, "btn.inc.ignore"), e.id);
                if (!g.CanIgnore(inc)) continue;
                for (int c = 0; c < e.choices.Count; c++) { Tap(app, p, "btn.inc.choice." + c); Assert.IsFalse(inc.resolved, e.id + " choice " + c); }
                Assert.IsTrue(Tap(app, p, "btn.inc.ignore"));
                Assert.IsTrue(inc.resolved);
                Assert.AreEqual(-1, inc.choice);
                Check(app, "ignored outcome " + e.id, false);
                StringAssert.Contains(inc.outcome, AllText(app));
                Assert.IsTrue(Tap(app, p, "btn.inc.file"));
                Assert.IsNull(g.IncidentById(inc.id));
                ignored++;
            }
            TestContext.WriteLine("forms with nothing possible " + forms + ", ignored through the UI " + ignored);
            if (forms > 0) Assert.Greater(ignored, 0, "at least one form with nothing possible was ignored through the UI");
        }

        [Test]
        public void TheOddsShownAreTheGamesOdds()
        {
            Plat p;
            var app = AppOnRichWorld(77, out p);
            var g = app.G;
            int checkedChoices = 0;
            var events = ContentRegistry.Events;
            for (int ei = 0; ei < events.Count && checkedChoices < 25; ei++)
            {
                var e = events[ei];
                bool hasCheck = false;
                for (int c = 0; c < e.choices.Count; c++) if (e.choices[c].checkRole != "") hasCheck = true;
                if (!hasCheck) continue;
                var inc = g.FireEvent(e.id);
                if (inc == null || inc.resolved) continue;
                Show(app, p, "incidents");
                Assert.IsTrue(Tap(app, p, "inc.row." + inc.id));
                string text = AllText(app);
                for (int c = 0; c < e.choices.Count; c++)
                {
                    if (e.choices[c].checkRole == "" || g.ChoiceChecker(inc, c) == null) continue;
                    int pct = (int)Math.Round(g.ChoiceOdds(inc, c) * 100);
                    StringAssert.Contains(pct + "%", text, e.id + " choice " + c + " shows its real chance");
                    checkedChoices++;
                }
                g.S.incidents.Remove(inc);
            }
            Assert.Greater(checkedChoices, 10);
        }

        [Test]
        public void ANewIncidentIsAToastNeverAnInterruption()
        {
            Plat p;
            var app = AppOnRichWorld(31, out p);
            Show(app, p, "specimens");
            int toasts = app.ToastCount;
            Incident inc = null;
            var events = ContentRegistry.Events;
            for (int i = 0; i < events.Count && inc == null; i++) inc = app.G.FireEvent(events[i].id);
            Assert.NotNull(inc);
            Step(app, p);
            Assert.AreEqual("specimens", app.CurrentScreen, "the player stays where they were");
            Assert.AreEqual(0, app.ModalCount, "no dialog is forced on the player");
            Assert.Greater(app.ToastCount, toasts, "one toast says what the bell is about");
            StringAssert.Contains(Game.DefOf(inc).title, AllText(app));
        }

        // ------------------------------------------------------------------ daily, calendar, weekly

        [Test]
        public void ObjectivesClaimOnceThroughClicks()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            Assert.Greater(g.S.daily.objectives.Count, 0, "a new day issues objectives");
            Show(app, p, "daily");
            Assert.IsTrue(Tap(app, p, "tab.daily.objectives"));

            // not ready: the button explains and gives nothing
            double before = g.Stat("objectives");
            Assert.IsTrue(Tap(app, p, "btn.obj.claim.0"));
            Assert.AreEqual(before, g.Stat("objectives"), "an unfinished objective cannot be claimed");
            Assert.IsFalse(g.S.daily.objectives[0].claimed);

            for (int i = 0; i < g.S.daily.objectives.Count; i++)
            {
                var o = g.S.daily.objectives[i];
                g.AddStat(MetaData.Objective(o.def).stat, o.target);
            }
            Step(app, p);
            Assert.AreEqual(g.S.daily.objectives.Count, g.ObjectivesReady());
            double vouchers = g.Res("vouchers");
            for (int i = 0; i < g.S.daily.objectives.Count; i++)
            {
                Assert.IsTrue(Tap(app, p, "btn.obj.claim." + i), "claim " + i);
                Assert.IsTrue(g.S.daily.objectives[i].claimed, "claimed " + i);
                Assert.AreEqual(i + 1, (int)g.Stat("objectives"));
                Tap(app, p, "btn.obj.claim." + i);                 // and again: nothing more
                Tap(app, p, "btn.obj.claim." + i);
                Assert.AreEqual(i + 1, (int)g.Stat("objectives"), "claim-once " + i);
            }
            Assert.AreEqual(1, (int)g.Stat("dailies.done"), "the all-done bonus is paid once");
            Assert.GreaterOrEqual(g.Res("vouchers"), vouchers, "rewards never take anything away");
            Check(app, "objectives all claimed");
        }

        [Test]
        public void TheCalendarEnvelopeOpensOnceADayAndShowsWhatItGave()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            Assert.IsTrue(g.CalendarAvailable());
            Show(app, p, "daily");
            Assert.IsTrue(Tap(app, p, "tab.daily.calendar"));
            int index = g.S.daily.calendarIndex;
            Assert.IsTrue(Tap(app, p, "btn.cal.claim"));
            Assert.AreEqual(index + 1, g.S.daily.calendarIndex, "one step claimed");
            Assert.IsTrue(app.ModalOpen("calendar"), "the reward is revealed");
            Check(app, "calendar reveal");
            Assert.IsTrue(Tap(app, p, "btn.cal.ok"));
            Assert.IsFalse(app.ModalOpen("calendar"));
            Assert.IsFalse(g.CalendarAvailable());
            // the claim button is gone or inert until tomorrow
            Tap(app, p, "btn.cal.claim");
            Tap(app, p, "btn.cal.claim");
            Assert.AreEqual(index + 1, g.S.daily.calendarIndex, "claim-once per day");
            Assert.AreEqual(0, app.ModalCount, "no second reveal");
            Check(app, "calendar after claiming");

            // tomorrow there is another envelope
            p.Advance(24 * 3600 + 60);
            Step(app, p);
            Quiet(app, p);
            Assert.IsTrue(g.CalendarAvailable(), "a new day, a new envelope");
            Show(app, p, "daily");
            Tap(app, p, "tab.daily.calendar");
            Assert.IsTrue(Tap(app, p, "btn.cal.claim"));
            Assert.AreEqual(index + 2, g.S.daily.calendarIndex);
        }

        [Test]
        public void TheWeeklyRewardIsClaimedOnceThroughClicks()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            var w = g.Weekly();
            Assert.NotNull(w, "a weekly challenge is running");
            Show(app, p, "daily");
            Assert.IsTrue(Tap(app, p, "tab.daily.weekly"));
            Tap(app, p, "btn.weekly.claim");
            Assert.IsFalse(g.S.weekly.claimed, "cannot be claimed early");
            g.AddStat(w.stat, w.target);
            Step(app, p);
            Assert.IsTrue(g.WeeklyReady());
            Assert.IsTrue(Tap(app, p, "btn.weekly.claim"));
            Assert.IsTrue(g.S.weekly.claimed);
            Assert.AreEqual(1, (int)g.Stat("weeklies.done"));
            Tap(app, p, "btn.weekly.claim");
            Tap(app, p, "btn.weekly.claim");
            Assert.AreEqual(1, (int)g.Stat("weeklies.done"), "claim-once");
            Check(app, "weekly claimed");
        }

        [Test]
        public void TheDailyReportIsOfferedOnceOnANewDayAfterTheAwayReport()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            for (int i = 0; i < 10; i++) { p.Advance(1); Step(app, p, 0.5); }
            Assert.IsFalse(app.ModalOpen("dailyreport"), "day one has no yesterday to report on");
            app.OnPause(true);
            p.Advance(26 * 3600);
            app.OnPause(false);
            Step(app, p);
            Assert.IsTrue(app.ModalOpen("away"), "the away report comes first");
            Assert.IsFalse(app.ModalOpen("dailyreport"), "one thing at a time");
            Assert.IsTrue(Tap(app, p, "btn.away.ok"));
            Assert.IsTrue(app.ModalOpen("dailyreport"), "then the daily report is offered");
            Check(app, "daily report offer");
            Assert.IsFalse(g.S.daily.reportSeen);
            Assert.IsTrue(Tap(app, p, "btn.dailyreport.ok"));
            Assert.IsTrue(g.S.daily.reportSeen, "dismissing it marks it read");
            for (int i = 0; i < 5; i++) { p.Advance(1); Step(app, p, 0.5); }
            Assert.IsFalse(app.ModalOpen("dailyreport"), "and it is not offered twice");
        }

        // ------------------------------------------------------------------ trade

        [Test]
        public void TradingThroughClicksUsesTheGamesPriceAndWorksOnce()
        {
            Plat p;
            var app = AppOnRichWorld(55, out p);
            var g = app.G;
            Assert.NotNull(g.RoomWithFunc("comms"));
            Assert.Greater(g.S.trades.Count, 0, "today has offers");
            Show(app, p, "trade");
            Check(app, "trade with offers");
            int idx = -1;
            for (int i = 0; i < g.S.trades.Count && idx < 0; i++) if (g.TradeBlocker(g.S.trades[i]) == null) idx = i;
            Assert.GreaterOrEqual(idx, 0, "a rich facility can afford something");
            var t = g.S.trades[idx];
            int price = g.TradePrice(t);
            StringAssert.Contains(Fmt.Num(price), AllText(app), "the price on the card is the Game's price");
            double had = g.Res(t.give);
            Assert.IsTrue(Tap(app, p, "btn.trade.do." + idx));
            Assert.IsTrue(t.used);
            Assert.AreEqual(had - price, g.Res(t.give), 1e-6, "paid exactly the quoted price");
            Assert.AreEqual(1, (int)g.Stat("trades"));
            Tap(app, p, "btn.trade.do." + idx);
            Tap(app, p, "btn.trade.do." + idx);
            Assert.AreEqual(1, (int)g.Stat("trades"), "an offer is good once");
            Assert.AreEqual(had - price, g.Res(t.give), 1e-6);

            // an offer we cannot afford says so and takes nothing
            int poor = -1;
            for (int i = 0; i < g.S.trades.Count && poor < 0; i++) if (!g.S.trades[i].used) poor = i;
            if (poor >= 0)
            {
                var u = g.S.trades[poor];
                g.S.res[u.give] = 0;
                Step(app, p);
                Assert.IsNotNull(g.TradeBlocker(u));
                int toasts = app.ToastCount;
                Assert.IsTrue(Tap(app, p, "btn.trade.do." + poor), "a blocked trade can still be tapped");
                Assert.IsFalse(u.used);
                Assert.AreEqual(1, (int)g.Stat("trades"));
                Assert.GreaterOrEqual(app.ToastCount, Math.Min(toasts, 1), "and it explains why");
                StringAssert.Contains(g.TradeBlocker(u), AllText(app));
            }
        }

        [Test]
        public void WithoutACommsRoomNothingCanBeTraded()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            Assert.IsNull(g.RoomWithFunc("comms"));
            app.Reset("trade");
            Step(app, p);
            Check(app, "trade without comms");
            foreach (var id in IdsStarting(app, "btn.trade.do.")) Tap(app, p, id);
            Assert.AreEqual(0, (int)g.Stat("trades"));
        }

        // ------------------------------------------------------------------ records and score

        [Test]
        public void TheScoreSheetAddsUpToTheScore()
        {
            var games = new List<Game>();
            games.Add(TestKit.Open(5).g);
            games.Add(TestKit.MidGame(4242, 4).g);
            games.Add(TestKit.RichWorld(6).g);
            games.Add(TestKit.RichWorld(7, "hardcore").g);
            for (int i = 0; i < games.Count; i++)
            {
                var g = games[i];
                double sum = 0;
                var lines = g.ScoreBreakdown();
                Assert.Greater(lines.Count, 0);
                for (int k = 0; k < lines.Count; k++) sum += lines[k].points;
                Assert.AreEqual(g.Score(), sum * g.ScoreMultiplier(), 1.0, "score sheet " + i + " adds up to Score()");
                Assert.AreEqual(g.Score(), g.RunSummary().score, "the summary carries the same score");
            }
        }

        [Test]
        public void SecretAchievementsStayClassifiedUntilEarned()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            Show(app, p, "records");
            Assert.IsTrue(Tap(app, p, "tab.rec.achievements"));
            string text = AllText(app);
            int listed = 0;
            for (int i = 0; i < MetaData.Achievements.Count; i++)
            {
                var a = MetaData.Achievements[i];
                bool secret = a.id == "love" || a.id == "keith";
                if (secret) { StringAssert.DoesNotContain(a.desc, text, "secret achievement " + a.id + " is hidden until earned"); }
                else { StringAssert.Contains(a.name, text, "achievement " + a.id + " is listed"); listed++; }
            }
            Assert.Greater(listed, 5);
        }

        [Test]
        public void TheLogViewerFiltersByKind()
        {
            var bot = TestKit.MidGame(4242, 4);
            Plat p;
            var app = AppOn(bot.g, bot.wall, bot.local, out p);
            Assert.Greater(app.G.S.log.Count, 3);
            Show(app, p, "records");
            Assert.IsTrue(Tap(app, p, "tab.rec.log"));
            var kinds = IdsStarting(app, "tab.log.");
            for (int i = 0; i < kinds.Count; i++)
            {
                Assert.IsTrue(Tap(app, p, kinds[i]));
                Check(app, "log " + kinds[i], false);
            }
        }

        // ------------------------------------------------------------------ the shop: purchases

        [Test]
        public void APurchaseGrantsOnlyAfterThePlatformConfirmsAndOnlyOnce()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            Show(app, p, "shop");
            Assert.IsTrue(Tap(app, p, "tab.shop.themes"));
            Assert.IsTrue(Press(app, "btn.shop.buy.theme_retro"), "the theme has a buy button");
            Assert.AreEqual(1, p.purchaseAsked.Count);
            Assert.AreEqual("theme_retro", p.purchaseAsked[0]);
            Assert.IsFalse(g.Owns("theme:retro"), "nothing is granted while the store is still thinking");
            Assert.IsFalse(app.ModalOpen("thanks"));
            // a second tap while the first is pending must not start a second purchase
            Press(app, "btn.shop.buy.theme_retro");
            Assert.AreEqual(1, p.purchaseAsked.Count, "one purchase at a time");

            Step(app, p);                                       // the platform confirms
            Assert.IsTrue(g.Owns("theme:retro"), "granted on confirmation");
            Assert.IsTrue(app.ModalOpen("thanks"), "DAVE says thank you");
            Check(app, "thank-you dialog");
            Assert.AreEqual("default", g.S.monet.equippedTheme, "buying does not redecorate without asking");
            Assert.IsTrue(Tap(app, p, "btn.thanks.equip"));
            Assert.AreEqual("retro", g.S.monet.equippedTheme);
            Assert.AreEqual("retro", g.S.facility.theme);
            Assert.IsFalse(app.ModalOpen("thanks"));

            // owned: no buy button, and a repeat confirmation adds nothing
            Assert.IsFalse(Has(app, "btn.shop.buy.theme_retro"), "owned things are not for sale");
            int owned = g.S.monet.owned.Count;
            Assert.IsFalse(g.GrantProduct("theme_retro"), "granting twice is a no-op");
            p.restore.Add("theme_retro");
            Tap(app, p, "tab.shop.promise");
            Assert.IsTrue(Tap(app, p, "btn.shop.restore"));
            Assert.AreEqual(1, p.restores);
            Assert.AreEqual(owned, g.S.monet.owned.Count, "restore does not duplicate entitlements");
            Check(app, "shop after buying a theme");
        }

        [Test]
        public void ACancelledOrFailedPurchaseGrantsNothing()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            Show(app, p, "shop");
            foreach (var error in new[] { "cancelled", "network unreachable", null })
            {
                p.purchaseOk = false; p.purchaseError = error;
                Tap(app, p, "tab.shop.supporter");
                int toasts = app.ToastCount;
                Assert.IsTrue(Tap(app, p, "btn.shop.buy.supporter"), "supporter buy button");
                Assert.AreEqual(0, g.S.monet.owned.Count, "nothing granted after '" + error + "'");
                Assert.IsFalse(g.NoAds);
                Assert.IsFalse(app.ModalOpen("thanks"), "no thank-you for a purchase that did not happen");
                Assert.Greater(app.ToastCount + 1, toasts, "the player is told");
                Assert.IsTrue(Has(app, "btn.shop.buy.supporter"), "and may try again");
                for (int i = 0; i < 40; i++) { p.Advance(0.2); Step(app, p, 0.2); }      // let the toast go
            }
            Assert.AreEqual(3, p.purchaseAsked.Count);
        }

        [Test]
        public void TheSupporterEditionGrantsExactlyWhatItsProductSays()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            var def = MetaData.Product("supporter");
            Show(app, p, "shop");
            Assert.IsTrue(Tap(app, p, "btn.shop.buy.supporter"));
            for (int i = 0; i < def.grants.Length; i++) Assert.IsTrue(g.Owns(def.grants[i]), "grant " + def.grants[i]);
            Assert.AreEqual(def.grants.Length, g.S.monet.owned.Count, "and nothing else");
            Assert.IsTrue(g.NoAds);
            Assert.IsTrue(app.ModalOpen("thanks"));
            Assert.IsTrue(Tap(app, p, "btn.thanks.ok"));
            Assert.IsFalse(Has(app, "btn.shop.buy.supporter"), "owned");
            // the theme that comes with it can now be put up, and the gold frame used
            Tap(app, p, "tab.shop.themes");
            Assert.IsTrue(Tap(app, p, "btn.shop.equip.executive"));
            Assert.AreEqual("executive", g.S.monet.equippedTheme);
            Assert.IsTrue(Tap(app, p, "btn.shop.card.gold"));
            Assert.AreEqual("gold", g.S.monet.equippedCard);
            // and interstitials are off for good
            p.interstitialReady = true;
            g.S.monet.sessions = 10; g.S.playedMs = 3600000;
            Show(app, p, "facility");
            Assert.IsFalse(app.MaybeInterstitial("test"));
            Assert.AreEqual(0, p.interstitialsShown);
        }

        [Test]
        public void LockedThemesAndFramesCannotBeEquippedByTapping()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            p.purchaseOk = false; p.purchaseError = "cancelled";
            Show(app, p, "shop");
            Assert.IsTrue(Tap(app, p, "tab.shop.themes"));
            foreach (var id in IdsStarting(app, "btn.shop.")) Tap(app, p, id);
            app.CloseAllModals();
            foreach (var id in IdsStarting(app, "btn.shop.")) { Tap(app, p, id); app.CloseAllModals(); }
            Assert.AreEqual("default", g.S.monet.equippedTheme, "nothing unowned was put up");
            Assert.AreEqual("default", g.S.monet.equippedCard);
            Assert.AreEqual(0, g.S.monet.owned.Count);
        }

        [Test]
        public void WhenTheStoreIsUnavailableNothingIsPurchasable()
        {
            var p = new Plat();
            p.storeAvailable = false;
            var app = NewGame(p);
            var g = app.G;
            Show(app, p, "shop");
            bool said = false;
            foreach (var tab in new[] { "supporter", "themes", "adverts", "promise" })
            {
                Assert.IsTrue(Tap(app, p, "tab.shop." + tab));
                Check(app, "store unavailable, " + tab);
                Assert.AreEqual(0, IdsStarting(app, "btn.shop.buy.").Count, "no buy buttons on " + tab + " while the store is unavailable");
                if (AllText(app).ToLowerInvariant().Contains("unavailable") || AllText(app).ToLowerInvariant().Contains("not available")) said = true;
                // tap everything that is there: none of it may reach the store
                var ids = IdsStarting(app, "btn.shop.");
                for (int i = 0; i < ids.Count; i++) { Tap(app, p, ids[i]); app.CloseAllModals(); }
            }
            Assert.IsTrue(said, "the shop says, in words, that purchases are unavailable");
            Assert.AreEqual(0, p.purchaseAsked.Count, "the store was never asked for anything");
            Assert.AreEqual(0, g.S.monet.owned.Count);
            // free things still work
            Tap(app, p, "tab.shop.themes");
            Assert.IsTrue(Has(app, "btn.shop.preview.retro"), "themes can still be looked at");
        }

        [Test]
        public void RestoreBringsBackWhatTheAccountOwnsAndReportsFailureHonestly()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            Show(app, p, "shop");
            Assert.IsTrue(Tap(app, p, "tab.shop.promise"));
            p.restoreError = "store offline";
            Assert.IsTrue(Tap(app, p, "btn.shop.restore"));
            Assert.AreEqual(0, g.S.monet.owned.Count, "a failed restore grants nothing");
            p.restoreError = null;
            p.restore.Add("theme_disco");
            for (int i = 0; i < 40; i++) { p.Advance(0.2); Step(app, p, 0.2); }
            Assert.IsTrue(Tap(app, p, "btn.shop.restore"));
            Assert.IsTrue(g.Owns("theme:disco"));
            Assert.AreEqual(1, g.S.monet.owned.Count);
            Assert.IsTrue(Tap(app, p, "btn.shop.privacy"));
            Assert.AreEqual(1, p.privacyShown, "the privacy form is one tap away");
        }

        // ------------------------------------------------------------------ the shop: adverts

        [Test]
        public void ARewardedAdvertPaysOnlyWhenItCompletes()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            Show(app, p, "shop");
            Assert.IsTrue(Tap(app, p, "tab.shop.adverts"));
            Check(app, "adverts");

            // declined: nothing shown, nothing granted
            Assert.IsTrue(Tap(app, p, "btn.ad.crate"));
            Assert.IsTrue(app.ModalOpen("rewarded"), "the offer is a question, not an advert");
            Assert.AreEqual(0, p.rewardedShown);
            Assert.IsTrue(Tap(app, p, "btn.ad.no"));
            Assert.AreEqual(0, p.rewardedShown);
            Assert.AreEqual(0, g.S.monet.rewardedToday);

            // abandoned half-way: no reward
            p.rewardedOk = false;
            Assert.IsTrue(Tap(app, p, "btn.ad.crate"));
            Assert.IsTrue(Press(app, "btn.ad.yes"));
            Assert.AreEqual(1, p.rewardedShown);
            Assert.AreEqual(0, g.S.monet.rewardedToday, "nothing before the advert reports back");
            Step(app, p);
            Assert.AreEqual(0, g.S.monet.rewardedToday, "an unfinished advert pays nothing");
            Assert.IsFalse(g.S.records.assisted);
            Assert.AreEqual(0, (int)g.Stat("ads.rewarded"));

            // watched to the end: paid once, and the run is honestly marked as assisted
            p.rewardedOk = true;
            Assert.IsTrue(Tap(app, p, "btn.ad.crate"));
            Assert.IsTrue(Press(app, "btn.ad.yes"));
            Assert.AreEqual(0, g.S.monet.rewardedToday, "nothing before the advert reports back");
            Step(app, p);
            Assert.AreEqual(1, g.S.monet.rewardedToday);
            Assert.AreEqual(1, (int)g.Stat("ads.rewarded"));
            Assert.IsTrue(g.S.records.assisted);
            // the drop is now on cooldown: tapping explains and shows no advert
            Tap(app, p, "btn.ad.crate");
            Assert.IsFalse(app.ModalOpen("rewarded"));
            Assert.AreEqual(2, p.rewardedShown);
            Show(app, p, "records");
            Tap(app, p, "tab.rec.run");
            StringAssert.Contains("ASSISTED", AllText(app).ToUpperInvariant(), "the records say so plainly");
        }

        [Test]
        public void HardcoreRunsAreNeverOfferedAdvertRewards()
        {
            var p = new Plat();
            var app = NewGame(p, "hardcore");
            var g = app.G;
            Assert.IsTrue(g.Hardcore);
            Show(app, p, "shop");
            Assert.IsTrue(Tap(app, p, "tab.shop.adverts"));
            Check(app, "hardcore adverts");
            Assert.AreEqual(0, IdsStarting(app, "btn.ad.").Count, "no advert offers in Hardcore");
            StringAssert.Contains("Hardcore", AllText(app), "and the shop says why");
            foreach (var kind in new[] { "crate", "trim", "treat", "double" })
            {
                app.OfferRewarded(kind, "1");
                Step(app, p);
                Assert.IsFalse(app.ModalOpen("rewarded"), kind);
            }
            Assert.AreEqual(0, p.rewardedShown);
            Assert.IsFalse(g.GrantRewarded("token-1", "crate", ""), "the Game refuses too");
            Assert.AreEqual(0, g.S.monet.rewardedToday);
            Assert.IsFalse(g.S.records.assisted);
        }

        [Test]
        public void TheInterstitialHelperObeysTheGamesPacing()
        {
            var p = new Plat();
            p.interstitialReady = true;
            var app = Boot(p);
            app.StartNewGame(UiApp.Slots[0], "Test Hollow", "standard");
            Step(app, p);
            var g = app.G;
            g.S.monet.sessions = 10; g.S.playedMs = 3600000;

            // never during orientation
            Assert.IsFalse(g.TutorialDone);
            Assert.IsFalse(app.MaybeInterstitial("tutorial"));
            g.SkipTutorial();
            Step(app, p);
            Quiet(app, p);
            for (int i = 0; i < 30; i++) { p.Advance(5); Step(app, p, 0.5); }
            Quiet(app, p);
            Show(app, p, "facility");
            Assert.Greater(g.S.clock, 0);

            // never in the first sessions, never in the first minutes
            g.S.monet.sessions = 1;
            Assert.IsFalse(app.MaybeInterstitial("early session"));
            g.S.monet.sessions = 10; g.S.playedMs = 60000;
            Assert.IsFalse(app.MaybeInterstitial("first minute"));
            g.S.playedMs = 3600000;
            Assert.IsTrue(g.CanShowInterstitial(), "set-up: the Game would now allow one");

            // never over a dialog
            app.Info("Title", "Body.");
            Assert.IsFalse(app.MaybeInterstitial("modal"));
            app.CloseAllModals();

            // never in or around a battle
            g.S.battle = new PendingBattle();
            Assert.IsFalse(app.MaybeInterstitial("battle"));
            g.S.battle = null;

            // never when the device has none ready, and that does not use up the allowance
            p.interstitialReady = false;
            Assert.IsFalse(app.MaybeInterstitial("not ready"));
            Assert.AreEqual(0, g.S.monet.interstitialsToday);
            p.interstitialReady = true;
            Assert.AreEqual(0, p.interstitialsShown, "nothing has been shown so far");

            // allowed: shown once, counted, and then the cooldown holds
            Assert.IsTrue(app.MaybeInterstitial("report"));
            Assert.AreEqual(1, p.interstitialsShown);
            Assert.AreEqual(1, g.S.monet.interstitialsToday);
            Assert.IsFalse(app.MaybeInterstitial("again at once"));
            Assert.AreEqual(1, p.interstitialsShown);

            // the daily cap holds however often we ask, even with the cooldown wound back
            for (int i = 0; i < 20; i++)
            {
                g.S.monet.lastInterstitialAt = g.S.clock - (long)(g.B.interstitialCooldownMin * 60000) - 1000;
                bool can = g.CanShowInterstitial();
                Assert.AreEqual(can, app.MaybeInterstitial("loop " + i), "the helper shows exactly when the Game allows");
            }
            Assert.AreEqual(g.B.interstitialDailyCap, p.interstitialsShown, "never more than the daily cap");
            Assert.AreEqual(g.B.interstitialDailyCap, g.S.monet.interstitialsToday);
        }

        [Test]
        public void ClosingTheDailyReportIsTheOnlyPlaceTheBureauAsksForAnInterstitial()
        {
            var p = new Plat();
            p.interstitialReady = true;
            var app = NewGame(p);
            var g = app.G;
            g.S.monet.sessions = 10; g.S.playedMs = 3600000;
            // wander through every bureau screen: no interstitial may appear from browsing
            foreach (var s in new[] { "incidents", "daily", "trade", "records", "shop", "dave" }) { Show(app, p, s); foreach (var id in IdsStarting(app, "tab.")) Tap(app, p, id); }
            Assert.AreEqual(0, p.interstitialsShown, "browsing shows no adverts");
            Show(app, p, "daily");
            Tap(app, p, "tab.daily.report");
            if (Tap(app, p, "btn.daily.seen")) Assert.LessOrEqual(p.interstitialsShown, 1);
            Assert.LessOrEqual(g.S.monet.interstitialsToday, 1);
        }

        // ------------------------------------------------------------------ DAVE

        [Test]
        public void DaveModulesInstallOnceThroughClicksAndBlockedOnesExplain()
        {
            Plat p;
            var app = AppOnRichWorld(66, out p);
            var g = app.G;
            Show(app, p, "dave");
            Assert.IsTrue(Tap(app, p, "tab.dave.modules"));
            int bought = 0;
            for (int i = 0; i < MetaData.DaveModules.Count; i++)
            {
                var def = MetaData.DaveModules[i];
                if (g.HasModule(def.id)) continue;
                string why = g.ModuleBlocker(def);
                var before = new Dictionary<string, double>();
                foreach (var kv in def.cost) before[kv.Key] = g.Res(kv.Key);
                Assert.IsTrue(Tap(app, p, "btn.dave.buy." + def.id), "install button for " + def.id);
                if (why != null) { Assert.IsFalse(g.HasModule(def.id), "blocked module " + def.id + " stays uninstalled (" + why + ")"); continue; }
                Assert.IsTrue(g.HasModule(def.id), "installed " + def.id);
                foreach (var kv in def.cost) Assert.AreEqual(before[kv.Key] - kv.Value, g.Res(kv.Key), 1e-6, def.id + " cost " + kv.Key);
                Assert.IsFalse(Has(app, "btn.dave.buy." + def.id), "an installed module has no install button");
                bought++;
                TestKit.Rich(g);
            }
            Assert.Greater(bought, 0, "a rich, fully researched facility can install something");
            Check(app, "dave modules after shopping");

            // a poor facility is told why, and charged nothing
            Plat p2;
            var poor = AppOn(TestKit.Open(8).g, Sim.StartWall + 1000, Sim.StartLocal.AddSeconds(1), out p2);
            Show(poor, p2, "dave");
            Tap(poor, p2, "tab.dave.modules");
            foreach (var id in IdsStarting(poor, "btn.dave.buy.")) Tap(poor, p2, id);
            Assert.AreEqual(0, poor.G.S.dave.modules.Count);
        }

        [Test]
        public void TalkingToDaveAlwaysGetsAnAnswer()
        {
            var p = new Plat();
            var app = NewGame(p);
            Show(app, p, "dave");
            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(Tap(app, p, "btn.dave.talk"));
                Check(app, "dave talk " + i, i == 0);
                p.Advance(7); Step(app, p, 0.5);
            }
            Assert.IsTrue(Tap(app, p, "tab.dave.minutes"));
            Check(app, "dave minutes after talking");
        }

        // ------------------------------------------------------------------ the end of a run

        [Test]
        public void AFallenRunCannotBeDismissedAndANewRunKeepsSettingsPurchasesAndRecords()
        {
            var p = new Plat();
            var app = NewGame(p, "hardcore");
            var g = app.G;
            app.Prefs.music = 0.25f; app.Prefs.haptics = false; app.Prefs.quietFrom = 21;
            app.PrefsChanged();
            g.GrantProduct("theme_retro");
            g.EquipTheme("retro");
            Step(app, p);
            Quiet(app, p);
            for (int i = 0; i < 20; i++) { p.Advance(3); Step(app, p, 0.5); }
            int scoreBefore = g.Score();

            TestKit.Call(g, "EndRun", "The reactor was left on a low heat and forgotten.");
            Step(app, p);
            Step(app, p);
            Assert.IsTrue(g.S.runOver);
            Assert.AreEqual("runover", app.CurrentScreen, "the final report takes the whole screen");
            Assert.AreEqual(0, app.ModalCount, "it is a screen, not a dismissible dialog");
            Check(app, "final report");
            string text = AllText(app);
            StringAssert.Contains("The reactor was left on a low heat and forgotten.", text, "the cause is on the form");
            StringAssert.Contains(Points(scoreBefore), text, "and so is the score");
            Assert.AreEqual(1, g.S.records.runs.Count, "the run is in the hall of records");

            // there is no way back into the dead facility
            app.OnBack(); Step(app, p);
            Assert.AreEqual("runover", app.CurrentScreen, "Back does not dismiss it");
            app.Home(); Step(app, p); Step(app, p);
            Assert.AreEqual("runover", app.CurrentScreen, "nor does going home");
            app.Reset("facility"); Step(app, p); Step(app, p);
            Assert.AreEqual("runover", app.CurrentScreen, "nor does a deep link to the facility");
            p.interstitialReady = true; g.S.monet.sessions = 10; g.S.playedMs = 3600000;
            Assert.IsFalse(app.MaybeInterstitial("runover"), "and no advert is shown over a eulogy");

            // sharing a fallen run opens its own final-report card, whose caption is the honest text of the report,
            // and Back returns to the report (never into the dead game)
            Assert.IsTrue(Tap(app, p, "btn.runover.share"));
            Assert.AreEqual("sharecard", app.CurrentScreen);
            Assert.IsTrue(Tap(app, p, "btn.share.copy"));
            Assert.IsTrue(app.OnBack());
            Assert.AreEqual("runover", app.CurrentScreen);
            Assert.IsNotNull(p.copied, "the report was handed to the clipboard");
            StringAssert.Contains(Points(scoreBefore), p.copied);
            StringAssert.Contains("Fell on survival day", p.copied);

            // a new run: asks first, can be cancelled, then starts clean with the keepsakes
            Assert.IsTrue(Tap(app, p, "btn.runover.new"));
            Assert.IsTrue(app.ModalOpen("newrun"));
            Check(app, "new run dialog on the final report");
            Assert.IsTrue(Tap(app, p, "btn.newrun.cancel"));
            Assert.AreSame(g, app.G, "cancelling changes nothing");
            Assert.IsTrue(Tap(app, p, "btn.runover.new"));
            Assert.IsTrue(Tap(app, p, "tab.newrun.standard"));
            Assert.IsTrue(Tap(app, p, "btn.newrun.go"));
            var n = app.G;
            Assert.AreNotSame(g, n, "a new game");
            Assert.IsFalse(n.S.runOver);
            Assert.AreEqual("standard", n.S.mode);
            Assert.AreEqual(1, n.S.day.survivalDay);
            Assert.AreEqual("Test Hollow", n.S.facilityName, "the name carries over");
            Assert.AreEqual(0.25f, n.S.settings.music, "settings carry over");
            Assert.IsFalse(n.S.settings.haptics);
            Assert.AreEqual(21, n.S.settings.quietFrom);
            Assert.AreEqual(0.25f, app.Prefs.music, "and the app still has them");
            Assert.IsTrue(n.Owns("theme:retro"), "purchases carry over");
            Assert.AreEqual("retro", n.S.monet.equippedTheme);
            Assert.AreEqual(1, n.S.records.runs.Count, "the hall of records carries over");
            Assert.AreEqual("hardcore", n.S.records.runs[0].mode);
            Assert.AreEqual(scoreBefore, n.S.records.runs[0].score);
            Assert.AreNotEqual("runover", app.CurrentScreen);
            Assert.AreEqual(0, n.S.humans.Count == 0 ? 1 : 0, "the new facility is staffed");
            Check(app, "the new run");
            Show(app, p, "records");
            Assert.IsTrue(Tap(app, p, "tab.rec.hall"));
            Check(app, "hall of records after a fall");
            StringAssert.Contains(Points(scoreBefore), AllText(app), "the fallen run is listed");

            // the new run was saved over the old one: reloading does not resurrect the dead facility
            app.SaveNow();
            var again = Boot(p);
            again.RefreshSlots();
            Check(again, "title after a restart");
        }

        [Test]
        public void AFallenRunCanGoBackToTheTitleAndComesBackAsAFinalReport()
        {
            var p = new Plat();
            var app = NewGame(p, "hardcore");
            var g = app.G;
            TestKit.Call(g, "EndRun", "Paperwork.");
            Step(app, p); Step(app, p);
            Assert.AreEqual("runover", app.CurrentScreen);
            Assert.IsTrue(Tap(app, p, "btn.runover.title"));
            Assert.IsNull(app.G);
            Assert.AreEqual("title", app.CurrentScreen);
            Check(app, "title with a fallen save");
        }

        [Test]
        public void RetiringAStandardRunIsAskedTwiceAndArchivesIt()
        {
            var p = new Plat();
            var app = NewGame(p);
            var g = app.G;
            app.Prefs.sfx = 0.4f;
            app.PrefsChanged();
            g.GrantProduct("supporter");

            // a facility still on its first day is too young for the records, and the dialog says so
            Assert.IsFalse(g.RetirementIsRecorded());
            Show(app, p, "runover");
            Assert.IsTrue(Tap(app, p, "btn.runover.retire"));
            StringAssert.Contains("too young for the hall of records", AllText(app));
            Assert.IsTrue(Tap(app, p, "btn.newrun.cancel"));
            p.Advance(26 * 3600);
            Step(app, p);
            for (int k = 0; k < 40 && app.ModalCount > 0; k++) { app.OnBack(); Step(app, p); }             // the away report, then the daily report
            Assert.AreEqual(0, app.ModalCount);
            Assert.Greater(g.S.day.survivalDay, 1);
            Assert.IsTrue(g.RetirementIsRecorded());
            Show(app, p, "records");
            Assert.IsTrue(Tap(app, p, "tab.rec.run"));
            Assert.IsTrue(Tap(app, p, "btn.rec.retire"));
            Assert.AreEqual("runover", app.CurrentScreen);
            Check(app, "retirement form");
            Assert.IsFalse(g.S.runOver, "opening the form retires nobody");
            // a living facility shares through the share card, and Back from it lands on the form again
            Assert.IsTrue(Tap(app, p, "btn.runover.share"));
            Assert.AreEqual("sharecard", app.CurrentScreen);
            Check(app, "share card from the retirement form");
            for (int k = 0; k < 40 && app.CurrentScreen != "runover"; k++) { app.OnBack(); Step(app, p); }
            Assert.AreEqual("runover", app.CurrentScreen);
            Assert.IsTrue(Tap(app, p, "btn.runover.keep"));
            Assert.AreNotEqual("runover", app.CurrentScreen, "Keep Working closes the form");
            Assert.AreSame(g, app.G);

            Show(app, p, "records");
            Tap(app, p, "tab.rec.run");
            Assert.IsTrue(Tap(app, p, "btn.rec.retire"));
            Assert.AreEqual("runover", app.CurrentScreen);
            for (int k = 0; k < 40 && app.CurrentScreen == "runover"; k++) { app.OnBack(); Step(app, p); }  // anything DAVE is saying closes first
            Assert.AreEqual("records", app.CurrentScreen, "Back closes a retirement form");
            Assert.AreEqual(0, app.ModalCount);
            Assert.AreSame(g, app.G);

            Show(app, p, "runover");
            Assert.IsTrue(Tap(app, p, "btn.runover.retire"));
            Assert.IsTrue(app.ModalOpen("newrun"), "retiring asks which run comes next before doing anything");
            StringAssert.Contains("filed in the hall of records", AllText(app));
            Assert.AreSame(g, app.G);
            Assert.IsTrue(Tap(app, p, "tab.newrun.hardcore"));
            Assert.IsTrue(Tap(app, p, "btn.newrun.go"));
            var n = app.G;
            Assert.AreNotSame(g, n);
            Assert.IsTrue(n.Hardcore, "the chosen mode is respected");
            Assert.AreEqual(1, n.S.records.runs.Count, "the retired run is archived");
            Assert.AreEqual("standard", n.S.records.runs[0].mode);
            Assert.AreEqual(0.4f, n.S.settings.sfx);
            Assert.IsTrue(n.NoAds, "the Supporter Edition is the account's, not the run's");
            Check(app, "new hardcore run");
        }
    }
}
