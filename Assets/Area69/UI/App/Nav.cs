using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>Navigation: the screen registry and stack, the modal stack, toasts, the DAVE bubble and music context.</summary>
    public sealed partial class UiApp
    {
        // ------------------------------------------------------------------ screens

        sealed class ScreenDef
        {
            public string id, title, icon, music;
            public Func<VNode> render;
            /// <summary>null = available; otherwise the reason shown when the player tries to go there.</summary>
            public Func<string> locked;
            /// <summary>Lets a screen consume Back for its own sub-states (return true when it did).</summary>
            public Func<bool> onBack;
            public bool inGame;
        }

        sealed class NavEntry { public string id, arg; }

        readonly Dictionary<string, ScreenDef> screens = new Dictionary<string, ScreenDef>();
        readonly List<string> screenOrder = new List<string>();
        readonly List<NavEntry> stack = new List<NavEntry>();

        /// <summary>
        /// Adds a screen. music: menu | base | lab | wasteland | battle | boss | extinction. locked returns the reason the
        /// destination is unavailable (null = open). inGame screens need a running Game and get the tutorial coach.
        /// </summary>
        void Register(string id, string title, string icon, string music, Func<VNode> render, Func<string> locked = null, bool inGame = true, Func<bool> onBack = null)
        {
            if (!screens.ContainsKey(id)) screenOrder.Add(id);
            screens[id] = new ScreenDef { id = id, title = title, icon = icon, music = music, render = render, locked = locked, inGame = inGame, onBack = onBack };
        }

        ScreenDef ScreenDefOf(string id) { ScreenDef d; return id != null && screens.TryGetValue(id, out d) ? d : null; }

        /// <summary>Every registered screen id, in registration order (tests render them all).</summary>
        public List<string> ScreenIds { get { return new List<string>(screenOrder); } }
        public string CurrentScreen { get { return stack.Count > 0 ? stack[stack.Count - 1].id : ""; } }
        /// <summary>The argument the current screen was opened with ("" when none).</summary>
        public string Arg { get { return stack.Count > 0 ? (stack[stack.Count - 1].arg ?? "") : ""; } }
        public int ArgInt { get { int v; return int.TryParse(Arg, out v) ? v : -1; } }
        public int StackDepth { get { return stack.Count; } }

        /// <summary>Why a destination is unavailable, or null. Unknown ids are "unavailable".</summary>
        public string ScreenLocked(string id)
        {
            var d = ScreenDefOf(id);
            if (d == null) return "That department does not exist. Yet.";
            if (d.inGame && G == null) return "Start a game first.";
            return d.locked != null ? d.locked() : null;
        }

        public string ScreenTitle(string id) { var d = ScreenDefOf(id); return d != null ? d.title : id; }

        /// <summary>Pushes a screen. A locked destination explains itself with a toast and returns false.</summary>
        public bool Go(string id, string arg = null)
        {
            string why = ScreenLocked(id);
            if (why != null) { Toast(why, "bad"); return false; }
            if (CurrentScreen == id) { stack[stack.Count - 1].arg = arg; OnNavigated(); return true; }
            stack.Add(new NavEntry { id = id, arg = arg });
            OnNavigated();
            return true;
        }

        /// <summary>Replaces the whole stack (e.g. title → facility).</summary>
        public void Reset(string id, string arg = null)
        {
            stack.Clear();
            stack.Add(new NavEntry { id = id, arg = arg });
            modals.Clear();
            OnNavigated();
        }

        /// <summary>Pops back to the bottom of the stack (the facility in a running game).</summary>
        public void Home()
        {
            while (stack.Count > 1) stack.RemoveAt(stack.Count - 1);
            OnNavigated();
        }

        /// <summary>Same as the hardware back button.</summary>
        public void Back() { OnBack(); }

        void OnNavigated()
        {
            Version++;
            ApplyMusic();
        }

        // ------------------------------------------------------------------ music

        string musicNow, musicOverride;

        void ApplyMusic()
        {
            var d = ScreenDefOf(CurrentScreen);
            string want = musicOverride ?? (d != null ? d.music : "menu");
            if (G != null && d != null && d.inGame && musicOverride == null && d.music == "base" && G.ExtinctionOverdue()) want = "extinction";
            if (want == musicNow) return;
            musicNow = want;
            P.Music(want ?? "");
        }

        // ------------------------------------------------------------------ modals

        sealed class Modal
        {
            public string id, kind;     // kind: dialog | sheet | popover
            public Func<VNode> render;
            public bool sticky;         // cannot be dismissed by Back or by tapping outside
            public bool passthrough;    // sheet: the screen behind stays interactive
            public string anchor;       // popover: tl | tc | tr
            public Action onClose;
        }

        readonly List<Modal> modals = new List<Modal>();

        public int ModalCount { get { return modals.Count; } }
        public string TopModal { get { return modals.Count > 0 ? modals[modals.Count - 1].id : ""; } }
        public bool ModalOpen(string id) { for (int i = 0; i < modals.Count; i++) if (modals[i].id == id) return true; return false; }

        void PushModal(Modal m)
        {
            // Re-opening the same id replaces it (e.g. tapping another room while the inspector is open).
            for (int i = modals.Count - 1; i >= 0; i--) if (modals[i].id == m.id) modals.RemoveAt(i);
            modals.Add(m);
            Version++;
        }

        /// <summary>A centred dialog over a dark scrim. render returns the body (usually Kit.Dialog(...)).</summary>
        public void OpenDialog(string id, Func<VNode> render, bool sticky = false, Action onClose = null)
        {
            PushModal(new Modal { id = id, kind = "dialog", render = render, sticky = sticky, onClose = onClose });
        }

        /// <summary>A right-hand side sheet. render returns Kit.Sheet(...). passthrough leaves the screen behind tappable.</summary>
        public void OpenSheet(string id, Func<VNode> render, bool passthrough = false, Action onClose = null)
        {
            PushModal(new Modal { id = id, kind = "sheet", render = render, passthrough = passthrough, onClose = onClose });
        }

        /// <summary>A small panel hanging under the HUD. anchor: tl | tc | tr. Tapping anywhere else closes it.</summary>
        public void OpenPopover(string id, Func<VNode> render, string anchor = "tl")
        {
            PushModal(new Modal { id = id, kind = "popover", render = render, anchor = anchor });
        }

        /// <summary>Closes the top-most modal.</summary>
        public void CloseModal()
        {
            if (modals.Count == 0) return;
            var m = modals[modals.Count - 1];
            modals.RemoveAt(modals.Count - 1);
            Version++;
            if (m.onClose != null) m.onClose();
        }

        public void CloseModal(string id)
        {
            for (int i = modals.Count - 1; i >= 0; i--)
                if (modals[i].id == id)
                {
                    var m = modals[i];
                    modals.RemoveAt(i);
                    Version++;
                    if (m.onClose != null) m.onClose();
                }
        }

        public void CloseAllModals() { if (modals.Count > 0) { modals.Clear(); Version++; } }

        void RenderModals(VNode root)
        {
            for (int i = 0; i < modals.Count; i++)
            {
                var m = modals[i];
                var body = Kit.Swallow(m.render());      // a tap on the panel itself must not fall through to the scrim
                if (body == null) continue;
                var layer = V.Box("fill").Key("modal." + m.id);
                if (m.kind == "sheet")
                {
                    if (!m.passthrough) layer.Add(Scrim(m, i, "scrim-clear"));
                    else layer = null;
                    if (layer == null) { root.Add(body.Key("modal." + m.id)); continue; }
                    layer.Add(body);
                }
                else if (m.kind == "popover")
                {
                    layer.Add(Scrim(m, i, "scrim-clear"));
                    var st = new Style { absolute = true, top = Theme.HudH + SafeTop + 10 };
                    if (m.anchor == "tr") st.right = 12 + SafeRight;
                    else if (m.anchor == "tc") { st.left = 0; st.right = 0; st.align = Align.Center; }
                    else st.left = 12 + SafeLeft;
                    var holder = V.Box(null, body).St(st);
                    if (!Theme.ReducedMotion) holder.enter = "slidedown";
                    layer.Add(holder);
                }
                else
                {
                    layer.Add(Scrim(m, i, "scrim"));
                    layer.Add(V.Box(null, body).St(new Style().Fill().Center().Pad(24 + SafeLeft, 16 + SafeTop, 24 + SafeRight, 16 + SafeBottom)));
                }
                root.Add(layer);
            }
        }

        VNode Scrim(Modal m, int index, string cls)
        {
            var b = V.Button(cls, () => { if (!m.sticky) CloseModal(m.id); }).Id("scrim." + index);
            b.sfx = "";
            return b;
        }

        // ------------------------------------------------------------------ attention rules
        //
        // Three things compete for the player's eye on top of a screen: toasts, DAVE's speech bubble and the
        // tutorial coach. The rules, in one place:
        //   * a CEREMONY (battle playback and its result, a mutation reveal, a hatching, the stabiliser mini-game,
        //     the end of a run) owns the screen: DAVE is silent and background toasts are not shown;
        //   * a modal (dialog, popover, blocking sheet) silences DAVE too; toasts keep to the bottom edge;
        //   * during orientation the coach IS DAVE: the bubble never appears next to it;
        //   * anything the player caused by tapping is feedback and is always shown;
        //   * what is suppressed is not lost when it matters: important lines and warnings go to the log.

        /// <summary>True while a full-attention moment has the screen (tests and the play-test read this).</summary>
        public bool CeremonyNow
        {
            get
            {
                if (G == null) return false;
                if (G.S.runOver || CurrentScreen == "runover") return true;
                if (CurrentScreen == "battle" && (G.S.battle != null || btOutcome != null)) return true;
                if (CurrentScreen == "genetics" && revRes != null) return true;
                if (CurrentScreen == "breeding" && hatchId >= 0) return true;
                if (ModalOpen("stabilise") || ModalOpen("research.done") || ModalOpen("away") || ModalOpen("dailyreport")) return true;
                return false;
            }
        }

        /// <summary>A modal that takes the screen away (everything except a pass-through side sheet).</summary>
        bool BlockingModal
        {
            get { for (int i = 0; i < modals.Count; i++) if (!(modals[i].kind == "sheet" && modals[i].passthrough)) return true; return false; }
        }

        bool SheetOpen
        {
            get { for (int i = 0; i < modals.Count; i++) if (modals[i].kind == "sheet") return true; return false; }
        }

        /// <summary>Set while a tap (or Back) is being handled: whatever is said then is feedback for that tap.</summary>
        bool inClick;

        void LogOnce(string kind, string text)
        {
            if (G == null || string.IsNullOrEmpty(text)) return;
            var log = G.S.log;
            for (int i = log.Count - 1; i >= 0 && i >= log.Count - 8; i--) if (log[i].text == text) return;
            G.AddLog(kind, text);
        }

        // ------------------------------------------------------------------ toasts

        sealed class ToastItem { public string text, tone; public double until; public int n, count = 1; }
        readonly List<ToastItem> toasts = new List<ToastItem>();
        int toastSerial;
        string lastToastText = "";
        /// <summary>How many background toasts were held back because a ceremony had the screen.</summary>
        public int ToastsSuppressed;

        const int MaxToasts = 2;

        static double ToastLife(string text) { return 2.4 + Math.Min(2.2, text.Length * 0.03); }

        /// <summary>
        /// A short message along the bottom edge. tone: info | good | bad | warn. Toasts never take taps, never sit on
        /// a header or tab bar, show two at most and merge repeats ("×3"). During a ceremony only feedback for the
        /// player's own tap is shown; background news waits in the log (warnings are written there if they were not already).
        /// </summary>
        public void Toast(string text, string tone = "info")
        {
            if (string.IsNullOrEmpty(text)) return;
            tone = string.IsNullOrEmpty(tone) ? "info" : tone;
            if (!inClick && CeremonyNow)
            {
                ToastsSuppressed++;
                if (tone == "bad" || tone == "warn") LogOnce(tone == "bad" ? "bad" : "info", text);
                return;
            }
            lastToastText = text;
            for (int i = 0; i < toasts.Count; i++)
                if (toasts[i].text == text)
                {
                    // a repeat counts up ("×2") and moves to the newest position, so the latest news is on top
                    var t = toasts[i];
                    t.count++; t.until = Time + ToastLife(text); t.tone = tone;
                    toasts.RemoveAt(i); toasts.Add(t);
                    Version++;
                    return;
                }
            toasts.Add(new ToastItem { text = text, tone = tone, until = Time + ToastLife(text), n = toastSerial++ });
            while (toasts.Count > MaxToasts) toasts.RemoveAt(0);
            Version++;
        }

        public int ToastCount { get { return toasts.Count; } }
        /// <summary>The newest toast on screen ("" when there is none).</summary>
        public string LastToast { get { return toasts.Count > 0 ? toasts[toasts.Count - 1].text : ""; } }
        /// <summary>The last toast that was actually shown, whether or not it has expired since.</summary>
        public string LastToastShown { get { return lastToastText; } }
        /// <summary>How many times the newest toast has been repeated (1 = said once).</summary>
        public int LastToastRepeats { get { return toasts.Count > 0 ? toasts[toasts.Count - 1].count : 0; } }

        // what the dock occupied in this render (0 nothing, 1 a strip or the bubble, 2 the full coach panel)
        int dockShown; float dockRight;

        /// <summary>How far the toasts must rise to clear whatever this screen keeps along its bottom edge.</summary>
        float ToastLift()
        {
            if (G == null) return 20;
            if (CurrentScreen == "facility") return DockLift() + Theme.Touch + 32;
            if (CurrentScreen == "battle" && G.S.battle != null) return BtBottomH + 16;
            return 20;
        }

        VNode ToastLayer()
        {
            if (toasts.Count == 0) return null;
            var def = ScreenDefOf(CurrentScreen);
            bool inGame = G != null && def != null && def.inGame;
            float left = SafeLeft + (inGame && CurrentScreen == "facility" ? Theme.RailW : 0);
            float right = SafeRight + (SheetOpen ? Theme.SheetW : 0);
            float bottom = SafeBottom + ToastLift();
            // keep clear of the coach / DAVE: beside it when there is room, otherwise above it
            if (dockShown > 0 && !BlockingModal)
            {
                if (CanvasWidth - right - dockRight >= 420) left = dockRight;
                else bottom = Math.Max(bottom, SafeBottom + (dockShown == 2 ? 300 : Theme.Touch + 36));
            }
            float maxW = Math.Min(640, CanvasWidth - left - right - 24);
            // a dialog keeps its buttons along its bottom edge and has dimmed the header: over a dialog the top edge is the free one
            bool overDialog = false;
            for (int i = 0; i < modals.Count; i++) if (modals[i].kind == "dialog") overDialog = true;
            var layer = V.Box(null).Key("toasts").St(overDialog
                ? new Style().Abs(left, SafeTop + 8, right, null).Al(Align.Center)
                : new Style().Abs(left, null, right, bottom).Al(Align.Center));
            for (int i = 0; i < toasts.Count; i++)
            {
                var t = toasts[i];
                // plain boxes: hosts only deliver taps to nodes with a handler, so a toast can never steal one
                var node = V.Row("toast toast-" + t.tone,
                    Kit.Icon(Theme.ToneIcon(t.tone), 24, Theme.Tone(t.tone)).St(new Style().Margin(0, 0, 10, 0)),
                    V.Text(t.text, "t-bold t-wrap").St(new Style().Shrink(1)),
                    t.count > 1 ? V.Text("×" + t.count, "badge badge-hazard").St(new Style().Margin(10, 0, 0, 0)) : null).Key("toast." + t.n).Id("toast." + i);
                node.St(new Style().Max(maxW, null));
                if (!Theme.ReducedMotion) node.enter = overDialog ? "slidedown" : "slideup";
                layer.Add(node);
            }
            return layer;
        }

        // ------------------------------------------------------------------ DAVE

        sealed class DaveItem { public string line, mood; public bool important; public double at; }
        readonly List<DaveItem> daveQueue = new List<DaveItem>();
        string daveLine, daveMood;
        bool daveImportant;
        double daveStart, daveUntil, daveChatterAt;
        int daveShown;
        /// <summary>Lines that were not shown because DAVE was being quiet (tests read this).</summary>
        public int DaveDropped;

        const double DaveTypeRate = 60.0;            // characters a second
        const double DaveChatterGap = 40.0;          // seconds of peace after any bubble before idle chatter may return
        const double DaveHoldFor = 75.0;             // an important line waits this long for a quiet moment, then lives in the log only

        /// <summary>How long a line stays up: long enough to read it at an unhurried pace, never long enough to be in the way.</summary>
        public static double DaveReadingTime(string line)
        {
            int n = line != null ? line.Length : 0;
            return Math.Max(3.0, Math.Min(9.0, 1.6 + n / 14.0));
        }

        /// <summary>Lines the player should not miss: shown as soon as there is a quiet moment, and always in DAVE's minutes.</summary>
        static bool DaveImportant(string context)
        {
            if (string.IsNullOrEmpty(context)) return false;
            return context.StartsWith("extinction_") || context.StartsWith("hardcore_") || context.StartsWith("low_") || context == "breach"
                || context == "achievement" || context == "new_species" || context == "mutation_rare" || context == "weekly_start" || context == "day_advance";
        }

        /// <summary>Moments DAVE does not talk over: a ceremony, any modal, orientation (the coach is DAVE), his own console.</summary>
        bool DaveQuiet
        {
            get
            {
                if (G == null) return true;
                if (!G.TutorialDone) return true;
                if (CeremonyNow || BlockingModal) return true;
                if (CurrentScreen == "dave" || CurrentScreen == "sharecard") return true;
                return false;
            }
        }

        /// <summary>
        /// DAVE says something: a compact bubble in the bottom-left corner, typed out, voiced, gone by itself after a
        /// reading-time delay (a tap or Back dismisses it sooner). Chatter is rate-limited and simply dropped when he
        /// should be quiet; important lines are written to his minutes and wait for the next quiet moment.
        /// </summary>
        public void Say(string line, string context = "")
        {
            if (string.IsNullOrEmpty(line) || G == null) return;
            if (daveLine == line) return;
            for (int i = 0; i < daveQueue.Count; i++) if (daveQueue[i].line == line) return;
            bool important = DaveImportant(context);
            bool quiet = DaveQuiet;
            if (important) LogOnce("dave", line);
            else
            {
                bool greeting = context != null && (context.StartsWith("greet") || context.StartsWith("return"));
                if (quiet || daveLine != null || daveQueue.Count > 0 || (!greeting && Time < daveChatterAt)) { DaveDropped++; return; }
            }
            int waiting = 0;
            for (int i = 0; i < daveQueue.Count; i++) if (daveQueue[i].important) waiting++;
            if (waiting >= 2) { daveQueue.RemoveAt(0); DaveDropped++; }
            daveQueue.Add(new DaveItem { line = line, mood = MoodFor(context), important = important, at = Time });
            if (daveLine == null && !quiet) NextDaveLine();
        }

        static string MoodFor(string context)
        {
            if (string.IsNullOrEmpty(context)) return "smug";
            if (context.StartsWith("extinction") || context == "breach" || context.StartsWith("low_") || context.StartsWith("hardcore")) return "alarm";
            if (context.EndsWith("_done") || context.EndsWith("_success") || context == "achievement" || context == "new_species" || context == "mutation_rare") return "proud";
            if (context.EndsWith("_fail") || context.EndsWith("_lost") || context == "storage_full") return "sad";
            if (context.StartsWith("greet") || context.StartsWith("return")) return "calm";
            return "smug";
        }

        void NextDaveLine()
        {
            daveLine = null;
            while (daveQueue.Count > 0 && Time - daveQueue[0].at > (daveQueue[0].important ? DaveHoldFor : 10.0)) { daveQueue.RemoveAt(0); DaveDropped++; }   // stale: it is in the log if it mattered
            if (daveQueue.Count == 0) { Version++; return; }
            var it = daveQueue[0];
            daveQueue.RemoveAt(0);
            daveLine = it.line; daveMood = it.mood; daveImportant = it.important;
            daveStart = Time;
            daveShown = Theme.ReducedMotion ? daveLine.Length : 0;
            daveUntil = Time + DaveReadingTime(daveLine);
            daveChatterAt = daveUntil + DaveChatterGap;
            P.Voice("dave", daveLine, Rng.Hash(daveLine));
            Version++;
        }

        /// <summary>A tap on the bubble: it has been read.</summary>
        void DismissDave()
        {
            if (daveLine == null) return;
            daveChatterAt = Time + DaveChatterGap;
            NextDaveLine();
        }

        /// <summary>Everything DAVE was about to say is forgotten (leaving a game, starting another).</summary>
        void ResetDave() { daveQueue.Clear(); daveLine = null; daveChatterAt = 0; }

        /// <summary>The line in DAVE's bubble right now ("" when he is not talking or is hidden by a quiet moment).</summary>
        public string DaveLineOnScreen { get { return daveLine != null && !DaveQuiet ? daveLine : ""; } }
        /// <summary>Lines waiting for a quiet moment.</summary>
        public int DaveWaiting { get { return daveQueue.Count; } }

        VNode DaveBubble()
        {
            if (daveLine == null || DaveQuiet) return null;
            int n = Math.Min(daveLine.Length, daveShown);
            string shown = daveLine.Substring(0, n);
            bool typing = n < daveLine.Length;
            var bubble = V.Button("dave-bubble", DismissDave,
                Kit.Dave(44, daveMood, true).St(new Style().Margin(0, 0, 10, 0)),
                V.Box(null,
                    V.Text(shown + (typing ? "_" : ""), "t-term-sm t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Icon("close", 16, Theme.CyanDark.Light(0.35f)).St(new Style().Margin(8, 2, 0, 0)))
                .Id("dave.bubble");
            bubble.sfx = "";
            bubble.St(new Style().Al(Align.Start).Pad(10, 8).Min(null, Theme.Touch));
            if (!Theme.ReducedMotion) bubble.enter = "slideup";
            return bubble;
        }

        void TickOverlays()
        {
            // toasts expire
            for (int i = toasts.Count - 1; i >= 0; i--) if (Time >= toasts[i].until) { toasts.RemoveAt(i); Version++; }
            // DAVE types, lingers, moves on; a quiet moment takes the bubble down (an unread important line waits its turn again)
            if (daveLine != null)
            {
                if (DaveQuiet)
                {
                    if (daveImportant && Time - daveStart < DaveReadingTime(daveLine) * 0.5)
                        daveQueue.Insert(0, new DaveItem { line = daveLine, mood = daveMood, important = true, at = Time });
                    daveLine = null;
                    Version++;
                }
                else if (daveShown < daveLine.Length)
                {
                    int want = Math.Min(daveLine.Length, (int)((Time - daveStart) * DaveTypeRate));
                    // step in small chunks so hosts re-render about 12 times a second at most
                    if (want >= daveShown + 5 || want == daveLine.Length) { daveShown = want; Version++; }
                }
                else if (Time >= daveUntil) NextDaveLine();
            }
            else if (daveQueue.Count > 0 && !DaveQuiet) NextDaveLine();
        }
    }
}
