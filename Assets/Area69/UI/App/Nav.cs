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

        // ------------------------------------------------------------------ toasts

        sealed class ToastItem { public string text, tone; public double until; public int n; }
        readonly List<ToastItem> toasts = new List<ToastItem>();
        int toastSerial;

        /// <summary>A short message at the top of the screen. tone: info | good | bad | warn.</summary>
        public void Toast(string text, string tone = "info")
        {
            if (string.IsNullOrEmpty(text)) return;
            for (int i = 0; i < toasts.Count; i++) if (toasts[i].text == text) { toasts[i].until = Time + 3.2; Version++; return; }
            toasts.Add(new ToastItem { text = text, tone = string.IsNullOrEmpty(tone) ? "info" : tone, until = Time + 3.6 + Math.Min(3.0, text.Length * 0.03), n = toastSerial++ });
            while (toasts.Count > 2) toasts.RemoveAt(0);     // two at most: a third would bury the surface strip
            Version++;
        }

        public int ToastCount { get { return toasts.Count; } }
        public string LastToast { get { return toasts.Count > 0 ? toasts[toasts.Count - 1].text : ""; } }

        VNode ToastLayer()
        {
            var layer = V.Box(null).Key("toasts").St(new Style().Abs(0, Theme.HudH + SafeTop + 8, 0, null).Al(Align.Center));
            for (int i = 0; i < toasts.Count; i++)
            {
                var t = toasts[i];
                var tt = t;
                var node = V.Button("toast toast-" + t.tone, () => { toasts.Remove(tt); },
                    Kit.Icon(Theme.ToneIcon(t.tone), 24, Theme.Tone(t.tone)).St(new Style().Margin(0, 0, 10, 0)),
                    V.Text(t.text, "t-bold t-wrap").St(new Style().Shrink(1))).Key("toast." + t.n).Id("toast." + i);
                node.sfx = "";
                if (!Theme.ReducedMotion) node.enter = "slidedown";
                layer.Add(node);
            }
            return layer;
        }

        // ------------------------------------------------------------------ DAVE

        readonly List<string[]> daveQueue = new List<string[]>();   // { line, mood }
        string daveLine, daveMood;
        double daveStart, daveUntil;
        int daveShown;

        /// <summary>DAVE says something: monitor face, typewriter text, blip voice. Lines queue; a tap dismisses.</summary>
        public void Say(string line, string context = "")
        {
            if (string.IsNullOrEmpty(line)) return;
            if (daveLine == line) return;
            for (int i = 0; i < daveQueue.Count; i++) if (daveQueue[i][0] == line) return;
            if (daveQueue.Count >= 3) daveQueue.RemoveAt(0);
            daveQueue.Add(new[] { line, MoodFor(context) });
            if (daveLine == null) NextDaveLine();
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
            if (daveQueue.Count == 0) { daveLine = null; Version++; return; }
            daveLine = daveQueue[0][0]; daveMood = daveQueue[0][1];
            daveQueue.RemoveAt(0);
            daveStart = Time;
            daveShown = Theme.ReducedMotion ? daveLine.Length : 0;
            daveUntil = Time + daveLine.Length / 45.0 + 4.5 + daveLine.Length * 0.035;
            P.Voice("dave", daveLine, Rng.Hash(daveLine));
            Version++;
        }

        void DismissDave()
        {
            if (daveLine == null) return;
            if (daveShown < daveLine.Length) { daveShown = daveLine.Length; daveStart = Time - 100; Version++; return; }
            NextDaveLine();
        }

        public string DaveLineOnScreen { get { return daveLine ?? ""; } }

        VNode DaveBubble()
        {
            if (daveLine == null) return null;
            int n = Math.Min(daveLine.Length, daveShown);
            string shown = daveLine.Substring(0, n);
            bool typing = n < daveLine.Length;
            var bubble = V.Button("dave-bubble", DismissDave,
                Kit.Dave(64, daveMood, true).St(new Style().Margin(0, 0, 12, 0)),
                V.Box(null,
                    V.Text("D.A.V.E.", "t-cap c-cyan"),
                    V.Text(shown + (typing ? "_" : ""), "t-term t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)))
                .Id("dave.bubble");
            bubble.sfx = "";
            bubble.St(new Style().Al(Align.Start).Margin(0, 0, 0, 10));
            if (!Theme.ReducedMotion) bubble.enter = "slideup";
            return bubble;
        }

        void TickOverlays()
        {
            // toasts expire
            for (int i = toasts.Count - 1; i >= 0; i--) if (Time >= toasts[i].until) { toasts.RemoveAt(i); Version++; }
            // DAVE types, lingers, moves on
            if (daveLine != null)
            {
                if (daveShown < daveLine.Length)
                {
                    int want = Math.Min(daveLine.Length, (int)((Time - daveStart) * 45.0));
                    // step in small chunks so hosts re-render about 12 times a second at most
                    if (want >= daveShown + 4 || want == daveLine.Length) { daveShown = want; Version++; }
                }
                else if (Time >= daveUntil) NextDaveLine();
            }
        }
    }
}
