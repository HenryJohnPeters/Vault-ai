using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The whole front end as one object: owns the current Game, the navigation state and every
    /// screen. Hosts drive it with exactly these members (this public surface is the contract
    /// between the UI layer and its hosts - extend it, never change the meaning of what is here):
    ///
    ///   var app = new UiApp(platform); app.CanvasWidth = ...; app.Start();
    ///   every frame:  app.Frame(dtSeconds);  if (app.Version != lastVersion) host.Show(app.Render());
    ///   Android back: if (!app.OnBack()) platform.Quit();
    ///   app pause/resume/quit: app.OnPause(paused) / app.OnQuit()
    ///
    /// The class is partial and spread over this folder:
    ///   UiApp.cs            the host surface (this file): Start / Frame / Render / OnBack / OnPause / OnQuit
    ///   App/Nav.cs          screen registry + stack, modal stack, toasts, DAVE bubble, music context
    ///   App/Session.cs      save slots, preferences, signals, autosave, notifications
    ///   App/Dialogs.cs      Confirm / Info / PickUnit / PickOption / rewarded-ad helper
    ///   App/Hud.cs          in-game chrome (resource bar, alerts, navigation rail) and its popovers
    ///   App/Tutorial.cs     the DAVE coach panel and the "point at this node" highlighter
    ///   Screens/*.cs        one screen per file
    /// </summary>
    public sealed partial class UiApp
    {
        public readonly IPlatform P;
        /// <summary>The running game; null while the title / save-slot screens are showing.</summary>
        public Game G;
        /// <summary>Bumped whenever Render() could return something different. Hosts re-render on change.</summary>
        public int Version;
        /// <summary>Logical canvas width (the height is always 720). Set by the host; changes bump Version.</summary>
        public float CanvasWidth = 1280f;
        /// <summary>Safe-area insets in logical pixels (notches, rounded corners). Set by the host.</summary>
        public float SafeLeft, SafeRight, SafeTop, SafeBottom;
        /// <summary>Seconds since Start(); the time base for animated art.</summary>
        public double Time;

        public const float CanvasHeight = 720f;

        bool started, paused;
        float lastW, lastSL, lastSR, lastST, lastSB;
        int lastThemeVer, lastStateVer = -1, lastFingerprint;
        double nextHalfTick, nextAmbient = 60;
        const double AmbientEvery = 150;
        bool liveOnScreen;

        public UiApp(IPlatform platform) { P = platform; }

        /// <summary>Loads settings and save slots and shows the title screen. Call once.</summary>
        public void Start()
        {
            if (started) return;
            started = true;
            LoadPrefs();
            Theme.Apply(Prefs, "default");
            lastThemeVer = UiTheme.Version;
            RegisterScreens();
            RefreshSlots();
            stack.Clear();
            stack.Add(new NavEntry { id = "title" });
            P.ApplySettings(Prefs);
            ApplyMusic();
            RememberLayout();
            Version++;
        }

        /// <summary>Advances the game clock, drains simulation signals into the platform (sound, haptics...),
        /// autosaves, and updates UI timers. Call every frame with the real frame time in seconds.</summary>
        public void Frame(double dtSeconds)
        {
            if (!started) return;
            if (dtSeconds < 0) dtSeconds = 0;
            Time += dtSeconds;
            TickBoot();

            if (lastW != CanvasWidth || lastSL != SafeLeft || lastSR != SafeRight || lastST != SafeTop || lastSB != SafeBottom) { RememberLayout(); Version++; }

            if (G != null && !paused)
            {
                G.Tick(Wall(), Local());
                DrainSignals();
                if (G != null)
                {
                    if (G.StateVersion != lastStateVer) { lastStateVer = G.StateVersion; dirty = true; Version++; }
                    if (G.S.runOver) { if (!ModalOpen("runover") && CurrentScreen == "facility") ShowRunOver(""); }
                    else if (G.S.away != null && !ModalOpen("away")) ShowAwayReport();
                    // idle chatter: a couple of times in ten minutes, and only when he would actually be heard
                    if (Time >= nextAmbient) { nextAmbient = Time + AmbientEvery; if (daveQueue.Count == 0 && daveLine == null && !DaveQuiet) { G.DaveAmbient(); DrainSignals(); } }
                    AutosaveTick();
                }
            }

            TickOverlays();
            TickMissions();

            if (Time >= nextHalfTick)
            {
                nextHalfTick = Time + 0.5;
                if (liveOnScreen) Version++;
                else if (G != null)
                {
                    int fp = Fingerprint();
                    if (fp != lastFingerprint) { lastFingerprint = fp; Version++; }
                }
            }

            Theme.Apply(Prefs, G != null ? G.S.monet.equippedTheme : "default");
            if (UiTheme.Version != lastThemeVer) { lastThemeVer = UiTheme.Version; Version++; }
        }

        void RememberLayout() { lastW = CanvasWidth; lastSL = SafeLeft; lastSR = SafeRight; lastST = SafeTop; lastSB = SafeBottom; }

        /// <summary>Call while building a screen that shows a countdown or progress: the screen is then refreshed twice a second.</summary>
        public void Live() { liveOnScreen = true; }

        /// <summary>A cheap hash of the numbers the chrome shows, so slow drifts (production) repaint without a per-frame render.</summary>
        int Fingerprint()
        {
            unchecked
            {
                var S = G.S;
                int h = 17;
                for (int i = 0; i < RoomData.Resources.Count; i++) h = h * 31 + (int)G.Res(RoomData.Resources[i].id);
                h = h * 31 + S.jobs.Count; h = h * 31 + G.ReadyCount(); h = h * 31 + S.day.survivalDay; h = h * 31 + G.PendingIncidentCount();
                h = h * 31 + S.applicants.Count; h = h * 31 + G.TotalCrates(); h = h * 31 + S.tutorial; h = h * 31 + S.humans.Count; h = h * 31 + S.aliens.Count;
                h = h * 31 + S.expeditions.Count; h = h * 31 + G.ObjectivesReady(); h = h * 31 + (S.battle != null ? 1 : 0);
                return h;
            }
        }

        /// <summary>Builds the complete tree for the current frame (root fills the canvas).</summary>
        public VNode Render()
        {
            Kit.App = this;
            liveOnScreen = false;
            Theme.Apply(Prefs, G != null ? G.S.monet.equippedTheme : "default");
            lastThemeVer = UiTheme.Version;
            var root = V.Box("root").St(new Style().Size(CanvasWidth, CanvasHeight));
            if (!started) return root;

            var def = ScreenDefOf(CurrentScreen);
            VNode screen;
            if (def == null || (def.inGame && G == null)) screen = V.Box("screen");
            else screen = def.render() ?? V.Box("screen");
            screen.Key("screen." + CurrentScreen);
            root.Add(screen);

            RenderModals(root);
            root.Add(Dock());
            root.Add(ToastLayer());
            if (BootShowing) root.Add(BootCard());

            Finish(root);
            if (G != null) lastFingerprint = Fingerprint();
            return root;
        }

        /// <summary>
        /// Last pass over the finished tree: every click/change handler is wrapped so that it bumps Version (screens
        /// never have to remember), and the node the tutorial wants the player to press gets its highlight.
        /// </summary>
        void Finish(VNode root)
        {
            string target = G != null && !G.TutorialDone && modals.Count <= 1 ? TutorialTargetId() : null;
            bool found = false;
            Walk(root, target, ref found);
            tutorialTargetOnScreen = found ? target : null;
        }

        void Walk(VNode n, string target, ref bool found)
        {
            if (n.onClick != null && n.onClick != Kit.NoOp)
            {
                var inner = n.onClick;
                string id = n.id;
                n.onClick = () =>
                {
                    bool was = inClick; inClick = true;      // whatever this tap makes the game say is feedback: always shown
                    try { TutorialNoteClick(id); inner(); Clicked(); }
                    finally { inClick = was; }
                };
            }
            if (n.onChange != null)
            {
                var inner = n.onChange;
                n.onChange = v => { inner(v); Version++; };
            }
            if (target != null && !found && n.id == target) { found = true; Highlight(n); }
            if (n.kids == null) return;
            for (int i = 0; i < n.kids.Count; i++) Walk(n.kids[i], target, ref found);
        }

        void Clicked()
        {
            Version++;
            if (G != null) { dirty = true; DrainSignals(); }
        }

        /// <summary>Android back / Escape. Returns false when there is nothing left to close (host may quit).</summary>
        public bool OnBack()
        {
            if (!started) return false;
            bool was = inClick; inClick = true;
            try { return BackPressed(); }
            finally { inClick = was; }
        }

        bool BackPressed()
        {
            if (modals.Count > 0)
            {
                var top = modals[modals.Count - 1];
                if (!top.sticky) CloseModal();
                return true;
            }
            // DAVE's bubble never costs a Back press: it goes away as a side effect and the press does its real job
            if (daveLine != null) DismissDave();
            var def = ScreenDefOf(CurrentScreen);
            if (def != null && def.onBack != null && def.onBack()) { Version++; return true; }
            if (stack.Count > 1) { stack.RemoveAt(stack.Count - 1); OnNavigated(); return true; }
            if (CurrentScreen == "title") return false;
            // Root of a running game: ask before leaving.
            ConfirmLeaveGame();
            return true;
        }

        /// <summary>App went to the background (true) or returned (false): saves and schedules notifications,
        /// or runs offline catch-up and shows the "while you were away" report.</summary>
        public void OnPause(bool isPaused)
        {
            if (!started || paused == isPaused) return;
            paused = isPaused;
            if (isPaused)
            {
                if (G != null)
                {
                    G.Tick(Wall(), Local());
                    DrainSignals();
                    SaveNow();
                    ScheduleNotifications();
                }
                SavePrefs();
            }
            else
            {
                P.ScheduleNotifications(new List<LocalNote>());
                if (G != null)
                {
                    G.Tick(Wall(), Local());
                    DrainSignals();
                    if (G != null && !G.S.runOver)
                    {
                        if (G.S.away != null) ShowAwayReport();
                        else Say(G.DaveGreeting(Local()), "greet");
                    }
                }
                Version++;
            }
        }

        public void OnQuit()
        {
            if (!started) return;
            if (G != null) { SaveNow(); ScheduleNotifications(); }
            SavePrefs();
        }
    }
}
