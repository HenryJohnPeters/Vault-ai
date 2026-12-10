using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>Title screen, save-file management and the new-facility form.</summary>
    public sealed partial class UiApp
    {
        // ------------------------------------------------------------------ title

        static readonly string[] titleQuips =
        {
            "BOOT COMPLETE. EXPECTATIONS: LOWERED.",
            "ALL SYSTEMS NOMINAL. I HAVE REDEFINED 'NOMINAL'.",
            "THE WORLD HAS ENDED. YOUR SHIFT HAS NOT.",
            "KEITH HAS BEEN KEPT AWAY FROM THE BUTTON. FOR NOW.",
            "PLEASE DO NOT TAP THE GLASS. OR THE SPECIMENS. OR KEITH.",
            "DAYS SINCE LAST INCIDENT: PLEASE STOP ASKING.",
        };

        VNode TitleScreen()
        {
            string last = LastSlot;
            var lastInfo = last != null ? SlotSummary(last) : null;
            bool any = false;
            for (int i = 0; i < Slots.Length; i++) if (SlotSummary(Slots[i]).exists) any = true;
            float w = CanvasWidth, menuW = 440;
            float artW = w - menuW - SafeLeft - SafeRight - 3 * 28;

            // ---- backdrop: the wasteland above, the bunker below
            float surfaceH = 250, bandH = 14, wallH = CanvasHeight - surfaceH - bandH;
            float logoCx = (SafeLeft + 28 + artW * 0.5f) / w;
            Col wallTop = Col.Lerp(Theme.Bg1, Theme.Bg2, 0.5f), wallBottom = Theme.Bg0, seam = Theme.Lo.A(0.75f), glint = Theme.Hi.A(0.1f);
            Col lamp = Col.Lerp(Theme.Hazard, Col.White, 0.35f).A(0.13f);
            var backdrop = V.Box("fill",
                V.Art((p, ww, hh, t) => UiArt.Surface(p, ww, hh, 0.80f, t, false), "title.surface", w, surfaceH),
                Kit.HazardEdge(w, bandH),
                V.Art((p, ww, hh, t) => UiDraw.Backdrop(p, ww, hh, wallTop, wallBottom, seam, glint, lamp, logoCx, 0.1f, 0.4f),
                    "title.wall:" + w + "x" + wallH + ":" + logoCx.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture), w, wallH));

            // ---- left: logo, tagline, DAVE
            float logoW = Math.Min(artW, 620), logoH = 214;
            string quip = titleQuips[(int)((P.WallUtcMs() / 86400000L) % titleQuips.Length)];
            var left = V.Box(null,
                V.Box(null).St(new Style().H(surfaceH + 10 - 24 - SafeTop)),      // the wasteland stays in view; the name goes on the bunker wall
                V.Spacer(1),
                Kit.Logo(logoW, logoH, true).St(new Style().Self(Align.Center)),
                V.Text("HUMANITY'S LAST LINE OF INCOMPETENCE", "t-type t-center t-wrap").St(new Style().Color(Theme.Hazard).Spacing(3).Margin(0, 14, 0, 0).Font(FontId.Typewriter, Theme.Fs(22))),
                V.Spacer(2),
                V.Row("dave-bubble",
                    Kit.Dave(72, "smug", true).St(new Style().Margin(0, 0, 14, 0)),
                    V.Box(null,
                        V.Text("D.A.V.E.  ·  DEFENCE, ADMINISTRATION AND VAULT ENTITY", "t-cap c-cyan t-wrap"),
                        V.Text(quip, "t-term t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Center).Self(Align.Center).W(Math.Min(artW, 620))))
                .St(new Style().Grow(1).Shrink(1).Basis(0).Pad(28 + SafeLeft, 24 + SafeTop, 28, 24 + SafeBottom));

            // ---- right: the menu, clipped to a dossier
            var menu = new List<VNode>();
            menu.Add(V.Row(null,
                V.Box(null,
                    V.Text("PERSONNEL FILE", "t-type-sm c-inkdim"),
                    V.Text("Director's Desk", "t-h2 c-ink")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Stamp("Classified", "bad", 6)).St(new Style().Al(Align.Start)));
            menu.Add(Kit.PaperRule());
            if (lastInfo != null)
            {
                menu.Add(Kit.Primary("btn.continue", "Continue", () => LoadGame(last), "play").Cls("btn-wide"));
                menu.Add(V.Text(lastInfo.facility + "  ·  Day " + lastInfo.day + "  ·  " + ModeName(lastInfo.mode) + "  ·  " + Ago(lastInfo.lastPlayedUtc), "t-type-sm c-inkdim t-center t-wrap").St(new Style().Margin(0, 6, 0, lastInfo.supporter ? 4 : 10)));
                if (lastInfo.supporter) menu.Add(Kit.SupporterBadge(false, true).St(new Style().Self(Align.Center).Margin(0, 0, 0, 10)));
            }
            else
            {
                menu.Add(V.Text("No facility on record. The paperwork for that starts below.", "t-type c-inkdim t-wrap").St(new Style().Margin(0, 0, 0, 10)));
            }
            menu.Add(Kit.Btn("btn.newgame", "New Facility", () => BeginNewGame(), lastInfo != null ? "paper" : "primary", "plus").Cls("btn-wide").St(new Style().Margin(0, 0, 0, 8)));
            menu.Add(Kit.Btn("btn.files", "Save Files", OpenFiles, "paper", "save", any ? null : "No save files yet. Start a facility first.").Cls("btn-wide").St(new Style().Margin(0, 0, 0, 8)));
            menu.Add(Kit.Btn("btn.settings", "Settings", () => Go("settings"), "paper", "settings").Cls("btn-wide"));
            menu.Add(V.Spacer());
            menu.Add(V.Box(null,
                V.Text("STANDING ORDERS", "t-type-sm c-ink").St(new Style().Spacing(2)),
                V.Text("1. Do not feed the specimens.\n2. Do not let the specimens feed.\n3. Keith is not to be left alone with anything labelled BUTTON.", "t-type-sm c-inkdim t-wrap").St(new Style().Margin(0, 4, 0, 0)))
                .St(new Style().Border(2, Theme.PaperLine).Radius(4).Pad(12, 10).Rotate(-1.2f)));
            menu.Add(V.Spacer());
            menu.Add(V.Text("Version " + P.AppVersion + "  ·  No aliens were harmed. Several were improved.", "t-type-sm c-inkdim t-center t-wrap").St(new Style().Margin(0, 12, 0, 0)));

            var right = V.Box(null, Kit.Paper("Form A-69", menu.ToArray()).St(new Style().Grow(1)))
                .St(new Style().W(menuW + 28 + SafeRight).Pad(0, 28 + SafeTop, 28 + SafeRight, 28 + SafeBottom).J(Justify.Center));

            return V.Box("screen", backdrop, V.Row(null, left, right).St(new Style().Fill()));
        }

        static string ModeName(string mode) { return mode == "hardcore" ? "Hardcore" : "Standard"; }

        void BeginNewGame()
        {
            string slot = FirstEmptySlot;
            if (slot != null) { newName = ""; newMode = "standard"; Go("newgame", slot); }
            else OpenFiles();
        }

        // ------------------------------------------------------------------ save files

        void OpenFiles() { OpenDialog("files", FilesDialog); }

        VNode FilesDialog()
        {
            var row = V.Row(null);
            for (int i = 0; i < Slots.Length; i++)
            {
                string slot = Slots[i];
                var info = SlotSummary(slot);
                var card = new List<VNode>();
                card.Add(V.Row("row", Kit.Cut(SlotLabel(slot).ToUpperInvariant(), "t-cap c-hazard"),
                    info.exists && !info.unreadable ? Kit.Tag(ModeName(info.mode), info.mode == "hardcore" ? Theme.Bad : Theme.Dim, info.mode == "hardcore" ? "skull" : null) : null));
                if (!info.exists)
                {
                    card.Add(V.Text("Empty", "t-h3").St(new Style().Margin(0, 8, 0, 2)));
                    card.Add(V.Text("A clean folder, untouched by failure.", "t-sm c-dim t-wrap"));
                    card.Add(V.Spacer());
                    card.Add(Kit.Primary("btn.slot.new." + slot, "New Facility", () => { CloseModal("files"); newName = ""; newMode = "standard"; Go("newgame", slot); }, "plus"));
                }
                else if (info.unreadable)
                {
                    card.Add(V.Text("Unreadable", "t-h3 c-bad").St(new Style().Margin(0, 8, 0, 2)));
                    card.Add(V.Text("This file is damaged beyond DAVE's ability to pretend otherwise.", "t-sm c-dim t-wrap"));
                    card.Add(V.Spacer());
                    card.Add(Kit.Danger("btn.slot.delete." + slot, "Delete", () => ConfirmDeleteSlot(slot), "trash"));
                }
                else
                {
                    card.Add(V.Text(info.facility, "t-h3 t-wrap").St(new Style().Margin(0, 8, 0, 2)));
                    card.Add(V.Text("Day " + info.day + (info.runOver ? "  ·  Fallen" : ""), "t-bold c-hazard"));
                    card.Add(V.Text(info.staff + " staff  ·  " + Fmt.Plural(info.specimens, "specimen"), "t-sm c-dim t-wrap"));
                    card.Add(V.Text("Last played " + Ago(info.lastPlayedUtc), "t-sm c-dim t-wrap"));
                    card.Add(V.Spacer());
                    bool current = G != null && Slot == slot;
                    card.Add(Kit.Primary("btn.slot.load." + slot, current ? "In Use" : "Load", () => { CloseModal("files"); LoadGame(slot); }, "play", current ? "This is the facility you are in right now." : null).St(new Style().Margin(0, 10, 0, 6)));
                    card.Add(Kit.Ghost("btn.slot.delete." + slot, "Delete", () => ConfirmDeleteSlot(slot), "trash", current ? "You cannot shred the file you are standing in. Exit to the title screen first." : null));
                }
                var c = V.Box("card", card.ToArray()).Key(slot);
                c.St(new Style().Grow(1).Shrink(1).Basis(0).Min(null, 330).Margin(i == 0 ? 0 : 12, 0, 0, 0).Pad(16));
                row.Add(c);
            }
            var d = Kit.Dialog("Save Files", row, Kit.Ghost("btn.files.close", "Close", () => CloseModal("files")));
            d.St(new Style().W(Math.Min(940, CanvasWidth - 80)).Max(940, 680));
            return d;
        }

        string deleteTyped = "";

        /// <summary>Deleting a save takes two deliberate steps: a dialog, then typing DELETE.</summary>
        void ConfirmDeleteSlot(string slot)
        {
            var info = SlotSummary(slot);
            deleteTyped = "";
            OpenDialog("delete", () =>
            {
                bool ok = deleteTyped.Trim().ToUpperInvariant() == "DELETE";
                return Kit.Dialog("Shred " + SlotLabel(slot) + "?",
                    V.Box(null,
                        Kit.Para((info.unreadable ? "This damaged file" : "“" + info.facility + "”, Day " + info.day + ",") + " will be permanently destroyed. There is no backup, no undo and no appeal process.", "t-body c-dim"),
                        Kit.Para("Type DELETE to confirm.", "t-bold").St(new Style().Margin(0, 12, 0, 6)),
                        Input("input.delete", deleteTyped, v => deleteTyped = v, "DELETE", 6)),
                    Kit.Ghost("btn.delete.no", "Keep It", () => CloseModal("delete")),
                    Kit.Danger("btn.delete.yes", "Shred Permanently", () => { CloseModal("delete"); DeleteSlot(slot); Toast(SlotLabel(slot) + " has been shredded.", "info"); }, "trash", ok ? null : "Type DELETE in the box first."));
            });
        }

        /// <summary>Single-line text field with an id.</summary>
        public static VNode Input(string id, string value, Action<string> onChange, string placeholder, int maxLength = 24)
        {
            var n = V.Input(value, onChange, "input").Id(id);
            n.placeholder = placeholder; n.maxLength = maxLength;
            return n;
        }

        // ------------------------------------------------------------------ new facility

        string newName = "", newMode = "standard";
        int nameRoll;

        static readonly string[] facilityNames =
        {
            "AREA 69", "Bunker McBunkerface", "The Hole Truth", "Sub-Basement Nine", "Site Unseen", "Fort Mildly Secure", "The Damp Room",
            "Biscuit Reserve Alpha", "Nigel's Folly", "Area 68 (Annexe)", "Undisclosed Location B", "The Long Lunch", "Keith Containment Unit",
            "Department of Oops", "Facility Pending Name", "The Lower Ground Floor", "Camp Paperwork", "Project Wet Paint",
        };

        VNode NewGameScreen()
        {
            string slot = string.IsNullOrEmpty(Arg) ? (FirstEmptySlot ?? Slots[0]) : Arg;
            var existing = SlotSummary(slot);
            string shownName = string.IsNullOrEmpty(newName) ? "" : newName;

            var form = new List<VNode>();
            form.Add(V.Row(null,
                V.Box(null,
                    V.Text("FACILITY REGISTRATION  ·  " + SlotLabel(slot).ToUpperInvariant(), "t-type-sm c-inkdim"),
                    V.Text("Name Your Bunker", "t-h2 c-ink")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Stamp("Pending", "ink", 5)).St(new Style().Al(Align.Start)));
            form.Add(Kit.PaperRule());
            form.Add(V.Text("1. FACILITY NAME (24 characters; block capitals optional)", "t-type-sm c-inkdim t-wrap"));
            form.Add(V.Row("row",
                Input("input.name", shownName, v => newName = v, "AREA 69", 24).St(new Style().Grow(1).Shrink(1).Basis(0).Bg(Theme.Paper.Light(0.35f)).Color(Theme.Ink).Border(2, Theme.Ink)),
                Kit.Btn("btn.name.random", "Suggest", () => { nameRoll++; newName = facilityNames[(int)(Rng.Mix((uint)P.WallUtcMs(), (uint)nameRoll) % (uint)facilityNames.Length)]; }, "paper", "swap").St(new Style().Margin(10, 0, 0, 0))).St(new Style().Margin(0, 6, 0, 16)));
            form.Add(V.Text("2. TERMS OF ENGAGEMENT (tick one)", "t-type-sm c-inkdim t-wrap"));
            form.Add(V.Row(null,
                ModeCard("standard", "Standard", "check",
                    "Lose an Extinction Event and you lose a quarter of your basic supplies, some rooms get damaged, and then you carry on, wiser and poorer.",
                    "Optional adverts can trim timers. Nothing is ever deleted."),
                ModeCard("hardcore", "Hardcore", "skull",
                    "One facility, no second chances. Lose a single Extinction Event and the run is over for good. Injuries last twice as long.",
                    "Advert rewards are switched off. Scores count 1.5× on a separate board.")).St(new Style().Margin(0, 6, 0, 0)));
            if (existing.exists)
                form.Add(Kit.Blocker(SlotLabel(slot) + " already holds “" + existing.facility + "” (Day " + existing.day + "). Starting here shreds it.").St(new Style().Margin(0, 10, 0, 0)));
            form.Add(V.Spacer());
            form.Add(V.Row(null,
                Kit.Btn("btn.newgame.cancel", "Cancel", () => OnBack(), "paper"),
                V.Spacer(),
                Kit.Primary("btn.newgame.start", "Open The Bunker", () => StartFromForm(slot), "check")).St(new Style().Margin(0, 14, 0, 0)));

            var paper = Kit.Paper("Form A-69/N", form.ToArray());
            paper.St(new Style().W(Math.Min(900, CanvasWidth - SafeLeft - SafeRight - 48)).Self(Align.Center).Grow(1).Shrink(1));
            return V.Box("screen",
                Kit.Header("New Facility", "Sign here, here, and regrettably here"),
                V.Box(null, paper).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(24 + SafeLeft, 14, 24 + SafeRight, 18 + SafeBottom)));
        }

        VNode ModeCard(string mode, string title, string icon, string blurb, string small)
        {
            bool on = newMode == mode;
            Col edge = on ? Theme.Ink : Theme.PaperLine;
            var b = V.Button(null, () => { newMode = mode; },
                V.Row("row",
                    V.Box(null, on ? Kit.Icon("check", 22, Theme.Ink) : null).St(new Style().Size(28, 28).Border(3, Theme.Ink).Radius(4).Center().Margin(0, 0, 10, 0).Bg(Theme.Paper.Light(0.35f))),
                    V.Text(title, "t-h3 c-ink").St(new Style().Grow(1)),
                    Kit.Icon(icon, 26, mode == "hardcore" ? Theme.Bad : Theme.InkDim)),
                V.Text(blurb, "t-type-sm c-ink t-wrap").St(new Style().Margin(0, 8, 0, 6)),
                V.Text(small, "t-type-sm c-inkdim t-wrap")).Id("mode." + mode);
            b.St(new Style().Grow(1).Shrink(1).Basis(0).Pad(14).Radius(6).Border(on ? 4 : 2, edge).Bg(on ? Theme.PaperDark : Theme.Paper).Margin(mode == "standard" ? 0 : 12, 0, 0, 0));
            b.sfx = "ui_toggle";
            return b;
        }

        void StartFromForm(string slot)
        {
            string name = string.IsNullOrEmpty(newName) || newName.Trim().Length == 0 ? "AREA 69" : newName.Trim();
            var existing = SlotSummary(slot);
            Action go = () => { StartNewGame(slot, name, newMode); };
            if (existing.exists)
                Confirm("Overwrite " + SlotLabel(slot) + "?", "“" + existing.facility + "” (Day " + existing.day + ") will be shredded to make room for “" + name + "”. This cannot be undone.", "Shred & Start", go, true);
            else go();
        }
    }
}
