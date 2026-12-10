using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>Settings: sound, display & accessibility, notifications, privacy & purchases, facility & files, credits.</summary>
    public sealed partial class UiApp
    {
        string settingsTab = "sound";
        string renameText;
        Game renameFor;                     // the game the draft belongs to: another file starts from its own name

        static readonly string[] settingsTabs = { "sound", "display", "notify", "privacy", "files", "about" };
        static readonly string[] settingsLabels = { "Sound & Feel", "Display & Access", "Notifications", "Privacy & Purchases", "Facility & Files", "Credits" };
        static readonly string[] settingsIcons = { "sound", "settings", "clock", "lock", "save", "info" };

        VNode SettingsScreen()
        {
            var tabs = V.Box(null).St(new Style().W(290).Margin(0, 0, 16, 0));
            for (int i = 0; i < settingsTabs.Length; i++)
            {
                string t = settingsTabs[i];
                bool on = settingsTab == t;
                var b = V.Button("btn-row" + (on ? " btn-row-on" : ""), () => { settingsTab = t; },
                    Kit.Icon(settingsIcons[i], 28, on ? Theme.Hazard : Theme.Dim).St(new Style().Margin(4, 0, 12, 0)),
                    Kit.Cut(settingsLabels[i], "t-bold").St(new Style().Color(on ? Theme.Hazard : Theme.Text))).Id("tab.settings." + t);
                b.St(new Style().Margin(0, 3));
                b.sfx = "ui_tab";
                tabs.Add(b);
            }
            VNode page;
            switch (settingsTab)
            {
                case "display": page = SettingsDisplay(); break;
                case "notify": page = SettingsNotify(); break;
                case "privacy": page = SettingsPrivacy(); break;
                case "files": page = SettingsFiles(); break;
                case "about": page = SettingsAbout(); break;
                default: page = SettingsSound(); break;
            }
            var body = V.Row(null, tabs,
                V.Box("panel", Kit.ScrollY("settings." + settingsTab, page)).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 6, 16, 8)))
                .St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Settings", "Adjust the apocalypse to taste", body);
        }

        void Pref(Action change) { change(); PrefsChanged(); }

        VNode SettingsSound()
        {
            return V.Box(null,
                Kit.Section("Volume"),
                Kit.Slider("set.music", "Music", Prefs.music, 10, v => Pref(() => Prefs.music = v), "music"),
                Kit.Slider("set.sfx", "Sound effects", Prefs.sfx, 10, v => Pref(() => { Prefs.sfx = v; P.Sfx("ui_tap"); }), "sound"),
                Kit.Slider("set.voice", "DAVE's voice", Prefs.voice, 10, v => Pref(() => { Prefs.voice = v; P.Voice("dave", "Testing. One, two. Is this thing on? It is always on.", 69); }), "dave"),
                Kit.Section("Feel"),
                Kit.Toggle("set.haptics", "Haptics", "Little buzzes when things finish, explode or disappoint.", Prefs.haptics, v => Pref(() => { Prefs.haptics = v; if (v) P.Haptic("light"); })),
                Kit.Toggle("set.shake", "Screen shake", "The bunker rattles during battles and breaches.", Prefs.shake, v => Pref(() => Prefs.shake = v)));
        }

        VNode SettingsDisplay()
        {
            return V.Box(null,
                Kit.Section("Accessibility"),
                Kit.Toggle("set.largetext", "Large text", "Makes all text about a fifth bigger.", Prefs.largeText, v => Pref(() => Prefs.largeText = v)),
                Kit.Toggle("set.reducedmotion", "Reduced motion", "Switches off bobbing, pulsing, sliding and DAVE's typing effect.", Prefs.reducedMotion, v => Pref(() => Prefs.reducedMotion = v)),
                Kit.Toggle("set.colouraids", "Colour aids", "Adds icons and shapes wherever colour carries meaning. Recommended.", Prefs.colourAids, v => Pref(() => Prefs.colourAids = v)),
                Kit.Section("Graphics quality"),
                Kit.Tabs("set.quality", new[] { "0", "1", "2" }, new[] { "Battery Saver", "Balanced", "Fancy" }, Prefs.quality.ToString(), v => Pref(() => Prefs.quality = int.Parse(v))),
                Kit.Para(Prefs.quality == 0 ? "30 frames a second and fewer flourishes. Your battery sends its regards."
                    : Prefs.quality == 2 ? "Everything switched on. The phone may become a hand-warmer."
                    : "Smooth enough, cool enough. The civil servant's choice.", "t-sm c-dim").St(new Style().Margin(0, 8, 0, 0)));
        }

        VNode SettingsNotify()
        {
            bool allowed = P.NotificationsAllowed;
            var col = V.Box(null, Kit.Section("Notifications"));
            col.Add(Kit.Toggle("set.notifications", "Allow notifications", "A handful a day at most, only for things you started. Never adverts.", Prefs.notifications, v => Pref(() => Prefs.notifications = v)));
            if (Prefs.notifications && !allowed)
                col.Add(V.Row("panel-inset",
                    Kit.Icon("warn", 26, Theme.Hazard).St(new Style().Margin(0, 0, 10, 0)),
                    Kit.Grow(Kit.Para("The device has not given AREA 69 permission to send notifications yet.", "t-sm")),
                    Kit.Secondary("btn.notify.request", "Ask Permission", () => P.RequestNotifications(ok => { Toast(ok ? "Permission granted. DAVE will be brief." : "Permission declined. DAVE will suffer in silence.", ok ? "good" : "warn"); Version++; }))).St(new Style().Al(Align.Center).Margin(0, 6)));
            if (Prefs.notifications)
            {
                col.Add(Kit.Section("Tell me when"));
                col.Add(Kit.Toggle("set.notify.expeditions", "Expeditions return", null, Prefs.notifyExpeditions, v => Pref(() => Prefs.notifyExpeditions = v)));
                col.Add(Kit.Toggle("set.notify.lab", "Mutations, eggs and research finish", null, Prefs.notifyLab, v => Pref(() => Prefs.notifyLab = v)));
                col.Add(Kit.Toggle("set.notify.build", "Construction finishes", null, Prefs.notifyBuild, v => Pref(() => Prefs.notifyBuild = v)));
                col.Add(Kit.Toggle("set.notify.training", "Training finishes", null, Prefs.notifyTraining, v => Pref(() => Prefs.notifyTraining = v)));
                col.Add(Kit.Toggle("set.notify.extinction", "An Extinction Event is due", null, Prefs.notifyExtinction, v => Pref(() => Prefs.notifyExtinction = v)));
                col.Add(Kit.Section("Quiet hours"));
                col.Add(Kit.Stepper("set.quietfrom", "Nothing after", Hour(Prefs.quietFrom), () => Pref(() => Prefs.quietFrom = (Prefs.quietFrom + 23) % 24), () => Pref(() => Prefs.quietFrom = (Prefs.quietFrom + 1) % 24)));
                col.Add(Kit.Stepper("set.quietto", "Nothing before", Hour(Prefs.quietTo), () => Pref(() => Prefs.quietTo = (Prefs.quietTo + 23) % 24), () => Pref(() => Prefs.quietTo = (Prefs.quietTo + 1) % 24)));
                col.Add(Kit.Para(Prefs.quietFrom == Prefs.quietTo ? "Quiet hours are off." : "Anything due between " + Hour(Prefs.quietFrom) + " and " + Hour(Prefs.quietTo) + " waits until morning.", "t-sm c-dim").St(new Style().Margin(0, 6, 0, 0)));
            }
            return col;
        }

        static string Hour(int h) { return h.ToString("00") + ":00"; }

        VNode SettingsPrivacy()
        {
            return V.Box(null,
                Kit.Section("Privacy"),
                Kit.Toggle("set.analytics", "Share anonymous play statistics", "Off unless you switch it on.", Prefs.analytics, v => Pref(() => Prefs.analytics = v)),
                Kit.Para("If you opt in, the game records things like \"a tutorial step was finished\" or \"an expedition was sent\" so the balance can be improved. No names, no contacts, no location, no advertising ID. Opt out again here at any time and it stops immediately.", "t-sm c-dim").St(new Style().Margin(0, 4, 0, 8)),
                Kit.Secondary("btn.privacy.options", "Advert Privacy Options", () => P.ShowPrivacyOptions(), "lock"),
                Kit.Para("Adverts in AREA 69 are always optional and always your choice. This opens the consent form from the advert provider, where one is required.", "t-sm c-dim").St(new Style().Margin(0, 4, 0, 0)),
                Kit.Section("Purchases"),
                Kit.Secondary("btn.restore", "Restore Purchases", RestorePurchases, "gift",
                    G == null ? "Open a facility first, so DAVE knows where to deliver them." : (!P.StoreAvailable ? "The store is not available on this device right now." : null)),
                Kit.Para("Bought a theme or the Supporter Edition on another device? This asks the store what you own and switches it back on. It never charges anything.", "t-sm c-dim").St(new Style().Margin(0, 4, 0, 0)));
        }

        void RestorePurchases()
        {
            var game = G;
            P.RestorePurchases((ids, error) =>
            {
                if (G == null || G != game) return;
                if (error != null) { Toast("Restore failed: " + error, "bad"); return; }
                int n = 0;
                if (ids != null) for (int i = 0; i < ids.Count; i++) if (G.GrantProduct(ids[i])) n++;
                Toast(n > 0 ? Fmt.Plural(n, "purchase") + " restored." : "Nothing new to restore. Your conscience is clear.", n > 0 ? "good" : "info");
                DrainSignals(); SaveNow();
                Version++;
            });
        }

        VNode SettingsFiles()
        {
            var col = V.Box(null);
            if (G != null)
            {
                if (renameText == null || renameFor != G) { renameText = G.S.facilityName; renameFor = G; }
                bool changed = renameText.Trim().Length > 0 && renameText.Trim() != G.S.facilityName;
                col.Add(Kit.Section("This facility"));
                col.Add(V.Row("row",
                    Kit.Grow(Input("input.rename", renameText, v => renameText = v, G.S.facilityName, 24)),
                    Kit.Primary("btn.rename", "Rename", () => { G.RenameFacility(renameText); renameText = G.S.facilityName; SaveNow(); Toast("The sign on the door now reads “" + G.S.facilityName + "”.", "good"); }, "edit",
                        changed ? null : "Type a different name first.").St(new Style().Margin(10, 0, 0, 0))));
                col.Add(Kit.KeyVal("Mode", ModeName(G.S.mode)));
                col.Add(Kit.KeyVal("Save file", SlotLabel(Slot)));
                col.Add(Kit.KeyVal("Time played", Fmt.Time(G.S.playedMs / 1000.0)));
                col.Add(V.Row(null,
                    Kit.Secondary("btn.savenow", "Save Now", () => { SaveNow(); Toast("Saved. Twice, in fact, in case one copy gets damp.", "good"); }, "save"),
                    Kit.Gap(10),
                    Kit.Secondary("btn.exit.title", "Save & Exit to Title", () => LeaveGame(), "home")).St(new Style().Margin(0, 10, 0, 0).Wrap()));
            }
            col.Add(Kit.Section("Save files"));
            for (int i = 0; i < Slots.Length; i++)
            {
                string slot = Slots[i];
                var info = SlotSummary(slot);
                bool current = G != null && Slot == slot;
                string line = !info.exists ? "Empty" : info.unreadable ? "Unreadable" : info.facility + "  ·  Day " + info.day + "  ·  " + ModeName(info.mode) + (current ? "  ·  in use" : "  ·  " + Ago(info.lastPlayedUtc));
                col.Add(V.Row("btn-row",
                    Kit.Icon("save", 28, info.exists ? Theme.Hazard : Theme.Faint).St(new Style().Margin(4, 0, 12, 0)),
                    V.Box(null, V.Text(SlotLabel(slot), "t-bold"), V.Text(line, "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    info.exists ? Kit.Danger("btn.set.delete." + slot, "Delete", () => ConfirmDeleteSlot(slot), "trash", current ? "You cannot shred the file you are standing in. Exit to the title screen first." : null).St(new Style().Margin(8, 0, 0, 0)) : null).Key(slot).St(new Style().Margin(0, 3)));
            }
            col.Add(Kit.Para("Saves live on this device only. Each file keeps two rolling copies plus a daily backup, so a flat battery cannot eat your bunker.", "t-sm c-dim").St(new Style().Margin(0, 8, 0, 0)));
            return col;
        }

        VNode SettingsAbout()
        {
            return V.Box(null,
                Kit.Section("AREA 69"),
                Kit.KeyVal("Version", P.AppVersion),
                Kit.Para("Humanity's last line of incompetence. An original game: every alien, robot, bunker and bad decision was made for it.", "t-sm c-dim").St(new Style().Margin(0, 4, 0, 0)),
                Kit.Section("Typefaces"),
                FontCredit("Bangers", "Titles", "Copyright 2010 The Bangers Project Authors", "SIL Open Font License 1.1", "https://openfontlicense.org"),
                FontCredit("Chakra Petch", "Interface", "Copyright 2018 The Chakra Petch Project Authors", "SIL Open Font License 1.1", "https://openfontlicense.org"),
                FontCredit("Special Elite", "Dossiers", "Copyright (c) 2010 by Brian J. Bonislawsky DBA Astigmatic (AOETI)", "Apache License 2.0", "https://www.apache.org/licenses/LICENSE-2.0"),
                FontCredit("VT323", "DAVE", "Copyright 2011 The VT323 Project Authors", "SIL Open Font License 1.1", "https://openfontlicense.org"),
                Kit.Para("The full licence texts ship with the game in the Licenses folder.", "t-sm c-dim").St(new Style().Margin(0, 6, 0, 0)),
                Kit.Section("Thanks"),
                Kit.Para("To Keith, for pressing the button. To DAVE, for telling everyone. To you, for staying anyway.", "t-type c-dim"));
        }

        VNode FontCredit(string name, string use, string copyright, string licence, string url)
        {
            return V.Row("btn-row",
                V.Box(null,
                    V.Text(name + "  ·  " + use, "t-bold t-wrap"),
                    V.Text(copyright + ". " + licence + ".", "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Ghost("btn.licence." + name.Replace(" ", "").ToLowerInvariant(), "Licence", () => P.OpenUrl(url)).St(new Style().Margin(8, 0, 0, 0))).Key(name).St(new Style().Margin(0, 3));
        }
    }
}
