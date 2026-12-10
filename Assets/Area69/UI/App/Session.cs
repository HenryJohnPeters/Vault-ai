using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>Summary of one save slot for the title screen.</summary>
    public sealed class SlotInfo
    {
        public string slot;
        public bool exists, runOver, recovered, unreadable, supporter;
        public string facility = "", mode = "standard";
        public int day;
        public long lastPlayedUtc;
        public int staff, specimens;
    }

    /// <summary>Preferences, save slots, entering/leaving a game, signal draining, autosave and notifications.</summary>
    public sealed partial class UiApp
    {
        public static readonly string[] Slots = { "slot1", "slot2", "slot3" };
        const string PrefsKey = "prefs";
        const string LastSlotKey = "lastslot";

        /// <summary>Device-wide preferences (volumes, accessibility, notifications). Mirrored into the running save.</summary>
        public Settings Prefs = new Settings();
        /// <summary>The slot the running game saves to ("" on the title screen).</summary>
        public string Slot = "";
        /// <summary>Set by the preview host / tests for reproducible new games.</summary>
        public uint SeedOverride;

        readonly Dictionary<string, SlotInfo> slotInfo = new Dictionary<string, SlotInfo>();
        bool dirty, saveRequested;
        double lastSaveAt;
        public int SaveCount;

        // ------------------------------------------------------------------ clock

        long DebugOffset { get { return G != null ? G.S.settings.debugTimeOffsetMs : 0; } }
        public long Wall() { return P.WallUtcMs() + DebugOffset; }
        public DateTime Local() { return P.LocalNow().AddMilliseconds(DebugOffset); }

        // ------------------------------------------------------------------ preferences

        void LoadPrefs()
        {
            Prefs = new Settings();
            try
            {
                string text = P.Store.Read(PrefsKey);
                if (!string.IsNullOrEmpty(text)) Json.Overlay(text, Prefs);
            }
            catch (Exception) { Prefs = new Settings(); }
            Prefs.debugTimeOffsetMs = 0;
        }

        void SavePrefs()
        {
            try { P.Store.Write(PrefsKey, Json.Write(Prefs)); } catch (Exception) { }
        }

        /// <summary>Call after changing anything in Prefs: persists, restyles, tells the device and the running save.</summary>
        public void PrefsChanged()
        {
            SyncPrefsToGame();
            SavePrefs();
            Theme.Apply(Prefs, G != null ? G.S.monet.equippedTheme : "default");
            P.ApplySettings(Prefs);
            dirty = true;
            Version++;
        }

        void SyncPrefsToGame()
        {
            if (G == null) return;
            var s = G.S.settings;
            long offset = s.debugTimeOffsetMs; bool intro = s.introSeen;
            Json.Overlay(Json.Write(Prefs), s);
            s.debugTimeOffsetMs = offset; s.introSeen = intro;
        }

        // ------------------------------------------------------------------ slots

        public void RefreshSlots()
        {
            for (int i = 0; i < Slots.Length; i++) slotInfo[Slots[i]] = ReadSlot(Slots[i]);
        }

        SlotInfo ReadSlot(string slot)
        {
            var info = new SlotInfo { slot = slot };
            if (!SaveSystem.SlotExists(P.Store, slot)) return info;
            var res = SaveSystem.Load(P.Store, slot);
            info.exists = true;
            if (res.state == null) { info.unreadable = true; return info; }
            Describe(info, res.state);
            info.recovered = res.recovered;
            return info;
        }

        static void Describe(SlotInfo info, GameState s)
        {
            info.exists = true; info.unreadable = false;
            info.facility = s.facilityName; info.mode = s.mode; info.day = s.day.survivalDay; info.runOver = s.runOver;
            info.lastPlayedUtc = s.lastWallUtc; info.staff = s.humans.Count; info.specimens = s.aliens.Count;
            info.supporter = s.monet.owned.Contains("badge:supporter");
        }

        public SlotInfo SlotSummary(string slot)
        {
            SlotInfo i;
            return slotInfo.TryGetValue(slot, out i) ? i : new SlotInfo { slot = slot };
        }

        public string LastSlot
        {
            get
            {
                string s = null;
                try { s = P.Store.Read(LastSlotKey); } catch (Exception) { }
                if (!string.IsNullOrEmpty(s) && SlotSummary(s).exists && !SlotSummary(s).unreadable) return s;
                // fall back on the most recently played readable slot
                string best = null; long bestT = long.MinValue;
                for (int i = 0; i < Slots.Length; i++)
                {
                    var info = SlotSummary(Slots[i]);
                    if (info.exists && !info.unreadable && info.lastPlayedUtc > bestT) { bestT = info.lastPlayedUtc; best = Slots[i]; }
                }
                return best;
            }
        }

        public string FirstEmptySlot
        {
            get { for (int i = 0; i < Slots.Length; i++) if (!SlotSummary(Slots[i]).exists) return Slots[i]; return null; }
        }

        public static string SlotLabel(string slot) { return "File " + (Array.IndexOf(Slots, slot) + 1); }

        /// <summary>"3 minutes ago", "yesterday", "12 Mar".</summary>
        public string Ago(long utcMs)
        {
            if (utcMs <= 0) return "never";
            double sec = (P.WallUtcMs() - utcMs) / 1000.0;
            if (sec < 90) return "just now";
            if (sec < 3600) return (int)(sec / 60) + " minutes ago";
            if (sec < 86400) { int h = (int)(sec / 3600); return h == 1 ? "an hour ago" : h + " hours ago"; }
            if (sec < 2 * 86400) return "yesterday";
            if (sec < 14 * 86400) return (int)(sec / 86400) + " days ago";
            var d = new DateTime(1970, 1, 1).AddMilliseconds(utcMs);
            return d.Day + " " + System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(d.Month);
        }

        public void DeleteSlot(string slot)
        {
            if (G != null && Slot == slot) return;
            SaveSystem.DeleteSlot(P.Store, slot);
            slotInfo[slot] = new SlotInfo { slot = slot };
            Version++;
        }

        // ------------------------------------------------------------------ entering and leaving a game

        /// <summary>Creates a new facility in a slot (overwriting it) and goes to the facility screen.</summary>
        public void StartNewGame(string slot, string facilityName, string mode)
        {
            uint seed = SeedOverride != 0 ? SeedOverride : Rng.Mix((uint)(P.WallUtcMs() & 0xFFFFFFFF), (uint)(P.WallUtcMs() >> 32) ^ 0xA69u);
            var g = Game.New(seed, P.WallUtcMs(), P.LocalNow(), mode);
            if (!string.IsNullOrEmpty(facilityName) && facilityName.Trim().Length > 0) g.RenameFacility(facilityName.Trim());
            SaveSystem.DeleteSlot(P.Store, slot);
            EnterGame(g, slot, true);
            Track("new_game", "mode", g.S.mode);
        }

        /// <summary>Loads a slot and goes to the facility screen. Returns false (with a toast) when it cannot be read.</summary>
        public bool LoadGame(string slot)
        {
            var res = SaveSystem.Load(P.Store, slot);
            if (res.state == null)
            {
                Toast("That file is unreadable. DAVE blames the damp.", "bad");
                return false;
            }
            var g = new Game(res.state);
            EnterGame(g, slot, false);
            if (res.recovered) Toast("The newest save was damaged, so an earlier copy was restored.", "warn");
            return true;
        }

        /// <summary>Hands an existing Game to the UI (tests and tools use this to start from a prepared state).</summary>
        public void EnterGame(Game g, string slot, bool isNew)
        {
            G = g;
            Slot = slot;
            SyncPrefsToGame();
            g.Signals.Clear();
            g.BeginSession();
            g.Tick(Wall(), Local());
            lastStateVer = g.StateVersion;
            musicOverride = null;
            ResetGameViews();
            tutCollapsed = false; tutPeek = false;
            ResetDave();
            Reset("facility");
            Theme.Apply(Prefs, g.S.monet.equippedTheme);
            try { P.Store.Write(LastSlotKey, slot); } catch (Exception) { }
            DrainSignals();
            SaveNow();
            nextAmbient = Time + 60;
            if (g.S.runOver) ShowRunOver("");
            else if (g.S.away != null) ShowAwayReport();
            else if (!isNew && g.TutorialDone) Say(g.DaveGreeting(Local()), "greet");
            if (g.S.battle != null && !g.S.runOver) Go("battle");
            OfferDailyReport();                    // the morning briefing, once per new survival day (Screens/DailyScreen.cs)
        }

        /// <summary>
        /// Forgets the selections, picks and half-finished flows the screens keep for the game being left. Ids are only
        /// unique within one save, so anything carried over would open on whatever the next game has under that id.
        /// </summary>
        void ResetGameViews()
        {
            ResetFacilityView();
            specSel = -1; specArgSeen = ""; specRenaming = false; specNameDraft = "";
            genSel = -1; stabJob = -1; CloseReveal();
            breedA = -1; breedB = -1; hatchId = -1;
            exPlanning = false; exLoc = ""; SquadForget();
            invSel = -1;
            incOpen = -1;
            shareId = -1; shareArgSeen = null;
            calPick = -1;
        }

        /// <summary>Saves and returns to the title screen.</summary>
        public void LeaveGame()
        {
            if (G != null) { G.Tick(Wall(), Local()); SaveNow(); }
            G = null; Slot = "";
            musicOverride = null;
            ResetDave();
            toasts.Clear();
            Reset("title");
            Theme.Apply(Prefs, "default");
        }

        void ConfirmLeaveGame()
        {
            OpenDialog("leave", () => Kit.Dialog("Clocking Off?",
                Kit.Para("Progress is saved. The facility keeps running while you are away, which is either reassuring or a threat, depending on Keith.", "t-body c-dim"),
                Kit.Ghost("btn.leave.stay", "Keep Working", () => CloseModal()),
                Kit.Secondary("btn.leave.title", "Save & Exit to Title", () => { CloseAllModals(); LeaveGame(); }, "home"),
                Kit.Primary("btn.leave.quit", "Save & Quit", () => { CloseAllModals(); OnQuit(); P.Quit(); }, "save")));
        }

        // ------------------------------------------------------------------ saving

        public void SaveNow()
        {
            if (G == null || string.IsNullOrEmpty(Slot)) return;
            try
            {
                SaveSystem.Save(P.Store, Slot, G.S, P.WallUtcMs());
                SaveCount++;
                SlotInfo info;
                if (!slotInfo.TryGetValue(Slot, out info)) slotInfo[Slot] = info = new SlotInfo { slot = Slot };
                Describe(info, G.S);
            }
            catch (Exception e)
            {
                Toast("Saving failed: " + e.Message, "bad");
            }
            dirty = false; saveRequested = false;
            lastSaveAt = Time;
        }

        void AutosaveTick()
        {
            if (saveRequested) { SaveNow(); return; }
            double since = Time - lastSaveAt;
            if ((dirty && since >= 30) || since >= 120) SaveNow();
        }

        // ------------------------------------------------------------------ signals

        /// <summary>Forwards everything the simulation wants the player to notice. Safe to call at any time.</summary>
        void DrainSignals()
        {
            if (G == null || G.Signals.Count == 0) return;
            var list = new List<Signal>(G.Signals);
            G.Signals.Clear();
            Version++;
            dirty = true;
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                switch (s.kind)
                {
                    case "toast": Toast(s.text, s.arg); break;
                    case "sfx": P.Sfx(s.text); break;
                    case "haptic": if (Prefs.haptics) P.Haptic(string.IsNullOrEmpty(s.text) ? "light" : s.text); break;
                    case "music": musicOverride = s.text == "base" || s.text == "" ? null : s.text; ApplyMusic(); break;
                    case "save": saveRequested = true; break;
                    case "dave": Say(s.text, s.arg); break;
                    case "tutorial": tutCollapsed = false; tutPeek = false; if (s.text == "done") P.Sfx("victory_big"); break;   // stingers are plain Sfx ids on the host
                    case "incident": if (s.arg == "bad" && Prefs.haptics) P.Haptic("medium"); IncidentArrived(s.text, s.arg); break;
                    case "runover": ShowRunOver(s.text); break;
                    case "theme": Theme.Apply(Prefs, G.S.monet.equippedTheme); break;
                    case "notifydone": break;   // the simulation already sent a toast; badges refresh with this render
                    default: break;
                }
                if (G == null) return;
            }
        }

        // ------------------------------------------------------------------ notifications & analytics

        void ScheduleNotifications()
        {
            if (G == null) return;
            var notes = new List<LocalNote>();
            if (Prefs.notifications && P.NotificationsAllowed)
            {
                var planned = G.PlannedNotifications(Wall(), Local());
                long offset = DebugOffset;
                for (int i = 0; i < planned.Count; i++)
                {
                    var n = planned[i];
                    notes.Add(new LocalNote { id = n.id, channel = n.channel, title = n.title, body = n.body, fireUtcMs = n.fireUtcMs - offset });
                }
            }
            P.ScheduleNotifications(notes);
        }

        /// <summary>Opt-in analytics: dropped silently unless the player switched it on.</summary>
        public void Track(string name, params string[] kv)
        {
            if (!Prefs.analytics) return;
            var props = new Dictionary<string, string>();
            for (int i = 0; kv != null && i + 1 < kv.Length; i += 2) props[kv[i]] = kv[i + 1];
            P.Track(name, props);
        }

        // ------------------------------------------------------------------ away report & end of run

        void ShowAwayReport()
        {
            if (G == null || G.S.away == null || ModalOpen("away")) return;
            OpenDialog("away", AwayDialog, false, () => { if (G != null) { G.DismissAway(); Say(G.DaveGreeting(Local()), "greet"); OfferDailyReport(); } });
        }

        VNode AwayDialog()
        {
            var a = G != null ? G.S.away : null;
            if (a == null) return null;
            var page = new List<VNode>();
            page.Add(V.Row(null,
                V.Box(null,
                    V.Text("INTERNAL MEMORANDUM", "t-type-sm c-inkdim"),
                    V.Text("While You Were Away", "t-h2 c-ink"),
                    V.Text("Absent for " + Fmt.Time(a.seconds) + (a.capped ? "  (production capped at " + Math.Round(G.OfflineCapHours()) + "h)" : ""), "t-type-sm c-inkdim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Stamp(a.incidents > 0 ? "Eventful" : "Uneventful", a.incidents > 0 ? "bad" : "good", 6)).St(new Style().Al(Align.Start)));
            page.Add(Kit.PaperRule());
            if (!string.IsNullOrEmpty(a.daveLine))
                page.Add(V.Text("“" + a.daveLine + "”  — DAVE", "t-type c-ink t-wrap").St(new Style().Margin(0, 0, 0, 8)));
            if (a.produced.Count > 0)
            {
                var row = V.Row(null).St(new Style().Wrap());
                foreach (var kv in a.produced)
                    row.Add(V.Row("row",
                        Kit.ResIcon(kv.Key, 22).St(new Style().Margin(0, 0, 4, 0)),
                        V.Text(Fmt.Signed(kv.Value), "t-bold").St(new Style().Color(kv.Value >= 0 ? Theme.GoodDark : Theme.Bad))).Key(kv.Key).St(new Style().Margin(0, 2, 14, 2)));
                page.Add(row);
            }
            var facts = new List<string>();
            if (a.jobsDone > 0) facts.Add(Fmt.Plural(a.jobsDone, "job") + " finished");
            if (a.expeditionsBack > 0) facts.Add(Fmt.Plural(a.expeditionsBack, "expedition") + " returned");
            if (a.incidents > 0) facts.Add(Fmt.Plural(a.incidents, "incident") + " to review");
            if (facts.Count > 0) page.Add(V.Text(string.Join("  ·  ", facts.ToArray()), "t-type c-ink t-wrap").St(new Style().Margin(0, 6, 0, 0)));
            var lines = V.Box(null);
            for (int i = 0; i < a.lines.Count && i < 8; i++) lines.Add(V.Text("- " + a.lines[i], "t-type-sm c-ink t-wrap").Key("l" + i).St(new Style().Margin(0, 2)));
            if (a.lines.Count > 0) { page.Add(Kit.PaperRule()); page.Add(V.Scroll(null, lines).Key("away.lines").St(new Style().Max(null, 190))); }
            var paper = Kit.Paper("Form 27b/6", page.ToArray());
            var d = V.Box(null, paper,
                V.Row(null, Kit.Primary("btn.away.ok", "Carry On", () => CloseModal("away"), "check")).St(new Style().J(Justify.End).Margin(0, 12, 0, 0)));
            d.St(new Style().W(Math.Min(680, CanvasWidth - 80)));
            if (!Theme.ReducedMotion) d.enter = "pop";
            return d;
        }

        void ShowRunOver(string reason)
        {
            if (RunOverFlow(reason)) return;      // the full-screen final report (Screens/RunOverScreen.cs)
            if (ModalOpen("runover")) return;
            P.Sfx("defeat");
            OpenDialog("runover", () =>
            {
                if (G == null) return null;
                return Kit.Dialog("The Facility Has Fallen",
                    V.Box(null,
                        Kit.Para(string.IsNullOrEmpty(reason) ? "This Hardcore run is over. DAVE has filed the paperwork and blamed you in triplicate." : reason, "t-body"),
                        Kit.Gap(10),
                        Kit.KeyVal("Days survived", G.S.day.survivalDay.ToString()),
                        Kit.KeyVal("Extinction Events survived", G.S.day.extinctionsSurvived.ToString()),
                        Kit.KeyVal("Final score", Fmt.Num(G.Score()), Theme.Hazard)),
                    Kit.Secondary("btn.runover.records", "Records", () => { CloseModal("runover"); Go("records"); }, "trophy"),
                    Kit.Primary("btn.runover.title", "Back to Title", () => { CloseAllModals(); LeaveGame(); }, "home"));
            }, true);
        }
    }
}
