using System;
using System.Collections.Generic;
using System.Globalization;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The share card: a 1200×630 "classified file" for one specimen, a facility status card, or (for a run that has
    /// ended) the final report, built as a node tree (art + text) so the platform can render it to an image. The
    /// screen shows it scaled down, lets the player choose the subject and the folder style, and hands it to the
    /// platform share sheet (with a copy-text fallback). A fallen facility only ever gets the final-report card: the
    /// facility card is stamped "Still Standing", which would not be true of it.
    /// </summary>
    public sealed partial class UiApp
    {
        public const int ShareCardW = 1200, ShareCardH = 630;
        const string ShareTagline = "HUMANITY'S LAST LINE OF INCOMPETENCE";

        string shareKind = "specimen";
        int shareId = -1;
        string shareArgSeen;
        bool shareFailed, shareSent, shareBusy;

        /// <summary>Opens the share-card screen. kind: "specimen" (id = alien id), "facility" or "run" (id ignored).</summary>
        public void OpenShareCard(string kind, int id)
        {
            Go("sharecard", kind + ":" + id.ToString(CultureInfo.InvariantCulture));
        }

        void ReadShareArg()
        {
            if (shareArgSeen == Arg) return;
            shareArgSeen = Arg;
            shareFailed = false; shareSent = false; shareBusy = false;
            string arg = Arg ?? "";
            int colon = arg.IndexOf(':');
            string kind = colon >= 0 ? arg.Substring(0, colon) : arg;
            int id = -1;
            if (colon >= 0) int.TryParse(arg.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
            if (kind == "specimen" || kind == "facility" || kind == "run") shareKind = kind;
            else shareKind = G.S.aliens.Count > 0 ? "specimen" : "facility";
            if (kind == "specimen" && id >= 0) shareId = id;
        }

        Alien ShareSubject()
        {
            var a = G.AlienById(shareId);
            if (a != null) return a;
            // the pride of the collection: favourites first, then rarity, then level
            for (int i = 0; i < G.S.aliens.Count; i++)
            {
                var x = G.S.aliens[i];
                if (a == null) { a = x; continue; }
                int ka = (a.favourite ? 1000 : 0) + G.AlienRarity(a) * 100 + a.level, kx = (x.favourite ? 1000 : 0) + G.AlienRarity(x) * 100 + x.level;
                if (kx > ka) a = x;
            }
            shareId = a != null ? a.id : -1;
            return a;
        }

        string ShareStyle() { string s = G.S.monet.equippedCard; return G.CardBlocker(s) == null ? s : "default"; }

        // ------------------------------------------------------------------ the screen

        VNode ShareCardScreen()
        {
            ReadShareArg();
            var subject = ShareSubject();
            if (G.S.runOver) shareKind = "run";                    // a fallen run has exactly one honest card
            else if (shareKind == "run") shareKind = "facility";
            if (shareKind == "specimen" && subject == null) shareKind = "facility";
            string kind = shareKind;
            int sid = subject != null ? subject.id : -1;
            string style = ShareStyle();
            string title = ShareTitle(kind, subject);
            string text = ShareText(kind, subject);

            float sideW = CanvasWidth >= 1480 ? 380 : 330;
            float availW = CanvasWidth - sideW - Theme.Pad * 3 - SafeLeft - SafeRight - 8;
            float availH = CanvasHeight - Theme.HudH - SafeTop - SafeBottom - Theme.Pad * 2 - 40;
            float scale = Math.Max(0.3f, Math.Min(availW / ShareCardW, availH / ShareCardH));
            var preview = Kit.Scaled(BuildShareCard(kind, sid, style), ShareCardW, ShareCardH, scale);
            preview.St(new Style().Radius(6).Border(2, Theme.LineSoft));
            preview.Id("share.card");
            var stage = V.Box(null,
                V.Spacer(),
                V.Box(null, preview).St(new Style().Self(Align.Center)),
                V.Text("Preview. It is shared at " + ShareCardW + " × " + ShareCardH + ".", "t-sm c-faint t-center").St(new Style().Margin(0, 8, 0, 0)),
                V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0));

            var side = V.Box("panel").St(new Style().W(sideW).Pad(12));
            side.Add(Kit.Heading(kind == "run" ? "The final report" : "What to show"));
            if (kind != "run")
                side.Add(Kit.Tabs("tab.share", new[] { "specimen", "facility" }, new[] { "Specimen", "Facility" }, kind,
                    k =>
                    {
                        if (k == "specimen" && G.S.aliens.Count == 0) { Toast("No specimens on file. The facility card needs no such thing.", "bad"); return; }
                        shareKind = k; shareFailed = false; shareSent = false;
                    }, new[] { "aliens", "home" }));
            if (kind == "run")
            {
                var rec = G.RunSummary();
                side.Add(Kit.Dim("How it ended, on one page: the cause, the days, the score. The mode is printed as it was" + (rec.assisted ? ", and so is the fact that adverts helped." : ".")));
            }
            else if (kind == "specimen" && subject != null)
            {
                side.Add(Kit.ListRow("btn.share.pick", Kit.SpecimenThumb(G, subject, 52), subject.name, G.SpeciesName(subject), Kit.Icon("swap", 22, Theme.Dim),
                    () => PickSpecimen("Whose File?", "They have not consented. They are, however, photogenic.", a => null, a => "L" + a.level + "  ·  " + SpeciesData.RarityNames[Math.Max(0, Math.Min(4, G.AlienRarity(a)))],
                        a => { shareId = a.id; shareFailed = false; shareSent = false; }, sid)).St(new Style().Margin(0, 8, 0, 0)));
            }
            else
            {
                side.Add(Kit.Dim("The facility's day, head-count and record, on one incriminating page.").St(new Style().Margin(0, 8, 0, 0)));
            }

            side.Add(Kit.Heading("Folder").St(new Style().Margin(0, 12, 0, 6)));
            string goldWhy = G.CardBlocker("gold");
            side.Add(V.Row(null,
                Kit.Grow(Kit.Btn("btn.share.style.default", "Manila", () => { G.EquipCard("default"); }, style == "default" ? "primary" : "secondary", style == "default" ? "check" : null).St(new Style().Pad(8, 4))),
                Kit.Gap(8),
                Kit.Grow(Kit.Btn("btn.share.style.gold", "Gold Foil", () => { G.EquipCard("gold"); }, style == "gold" ? "primary" : "secondary", goldWhy != null ? "lock" : style == "gold" ? "check" : null, goldWhy).St(new Style().Pad(8, 4)))));

            side.Add(Kit.Heading("Caption").St(new Style().Margin(0, 12, 0, 6)));
            side.Add(V.Scroll("panel-inset", V.Text(text, "t-sm t-wrap").Id("share.text")).Key("share.caption").St(new Style().Grow(1).Shrink(1).Basis(0).Pad(10, 8).Min(null, 60)));

            if (shareFailed) side.Add(Kit.Blocker("This device has nowhere to share to. Copy the caption instead and paste it wherever you boast."));
            else if (shareSent) side.Add(V.Row(null, Kit.Icon("check", 20, Theme.Good).St(new Style().Margin(0, 2, 8, 0)), V.Text("Handed to the share sheet. DAVE has logged the leak.", "t-sm c-good t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 4, 0, 0)));
            side.Add(V.Row(null,
                Kit.Btn("btn.share.copy", "Copy Text", () => { P.CopyText(text); Toast("Caption copied. Paste responsibly.", "good"); }, shareFailed ? "primary" : "secondary", "report").St(new Style().Pad(12, 4)),
                Kit.Gap(8),
                Kit.Grow(Kit.Btn("btn.share.send", "Share", () =>
                {
                    if (shareBusy) return;
                    shareBusy = true;
                    var card = BuildShareCard(kind, sid, style);
                    P.Share(title, text, card, ShareCardW, ShareCardH, ok =>
                    {
                        shareBusy = false; shareFailed = !ok; shareSent = ok;
                        if (ok) { Track("share", "kind", kind); }
                        else Toast("Sharing is not available here. The caption can still be copied.", "warn");
                        Version++;
                    });
                }, shareFailed ? "secondary" : "primary", "share"))).St(new Style().Margin(0, 10, 0, 0)));

            return Kit.Screen("Share Card", kind == "run" ? "The final report, for the survivors' newsletter" : kind == "specimen" ? "A classified file, suitable for leaking" : "The facility, summarised for outsiders", V.Row(null, stage, side).St(new Style().Grow(1).Shrink(1).Basis(0)));
        }

        // ------------------------------------------------------------------ words

        string ShareTitle(string kind, Alien a)
        {
            if (kind == "run") return G.S.facilityName + ": final report";
            return kind == "specimen" && a != null ? "Classified file: " + a.name : G.S.facilityName + ", day " + G.S.day.survivalDay;
        }

        string ShareText(string kind, Alien a)
        {
            var S = G.S;
            if (kind == "run") return RunShareText(G.RunSummary(), true) + " #Area69";
            if (kind == "specimen" && a != null)
            {
                var sp = SpeciesData.Get(a.species);
                string threat = sp != null && !string.IsNullOrEmpty(sp.threat) ? sp.threat : "Unassessed";
                return "CLASSIFIED: " + a.name + ", a level " + a.level + " " + G.SpeciesName(a) + " held at " + S.facilityName + ". Threat level: " + threat
                    + ". Day " + S.day.survivalDay + " and nothing has escaped that we are admitting to. #Area69";
            }
            return S.facilityName + ": day " + S.day.survivalDay + ", " + S.humans.Count + " staff, " + Fmt.Plural(S.aliens.Count, "specimen") + ", " + S.codex.genes.Count
                + " genes on record. Score " + Fmt.Num(G.Score()) + ". Humanity's last line of incompetence. #Area69";
        }

        // ------------------------------------------------------------------ the card itself (fixed 1200×630, never scaled by text settings)

        static VNode CardText(string s, FontId font, float px, Col colour, bool wrap = false, bool cut = false)
        {
            var st = new Style().Font(font, px).Color(colour);
            return V.Text(s ?? "", wrap ? "t-wrap" : cut ? "t-cut" : null).St(st);
        }

        static VNode CardStamp(string word, Col c, float rotate, float px = 34)
        {
            return V.Text(word.ToUpperInvariant(), null).St(new Style().Font(FontId.Display, px).Color(c).Border(5, c).Radius(8).Pad(16, 2).Rotate(rotate).Spacing(3).Self(Align.Start));
        }

        static VNode CardFact(string label, string value, Col ink, Col dim, float labelW = 200)
        {
            return V.Row(null,
                CardText(label.ToUpperInvariant(), FontId.Typewriter, 21, dim).St(new Style().W(labelW)),
                CardText(value, FontId.Typewriter, 23, ink, true).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 3).Al(Align.Start));
        }

        /// <summary>Builds a fresh 1200×630 card tree. kind: "specimen" | "facility" | "run" (the final report of a fallen run). style: "default" | "gold".</summary>
        public VNode BuildShareCard(string kind, int alienId, string style)
        {
            bool gold = style == "gold";
            Col ink = gold ? Col.Hex(0xf3dc9a) : Col.Hex(0x2b2416);
            Col dim = gold ? Col.Hex(0xb89a52) : Col.Hex(0x6d5f41);
            Col red = gold ? Col.Hex(0xff6a4d) : Col.Hex(0xb3261e);
            Col accent = gold ? Col.Hex(0xe8c36a) : Col.Hex(0x8a6d1c);
            string st = style ?? "default";
            var S = G.S;
            var a = kind == "specimen" ? G.AlienById(alienId) : null;

            var card = V.Box(null).St(new Style().Size(ShareCardW, ShareCardH).Clip());
            card.Add(V.Art((p, w, h, t) => GenDraw.CardFrame(p, w, h, st), "sharecard.frame:" + st, ShareCardW, ShareCardH).St(new Style().Abs(0, 0, null, null)));
            // folder tab
            card.Add(CardText(a != null ? "FILE " + FileNumber(a) + "  ·  CLASSIFIED" : kind == "run" ? "FORM Z-99  ·  FINAL REPORT" : "FACILITY RETURN 69-B", FontId.Typewriter, 20, dim, false, true).St(GenDraw.CardFrameIsReal ? new Style().Abs(364, 17, null, null).W(420) : new Style().Abs(54, 24, null, null).W(270)));
            // footer
            card.Add(V.Row(null,
                CardText("AREA 69", FontId.Display, 30, ink).St(new Style().Spacing(2)),
                CardText("  " + ShareTagline, FontId.Typewriter, 17, dim).St(new Style().Margin(6, 8, 0, 0)),
                V.Spacer(),
                CardText(S.facilityName + "  ·  DAY " + S.day.survivalDay, FontId.Typewriter, 20, ink, false, true).St(new Style().Margin(0, 6, 0, 0).Max(430, null)))
                .St(new Style().Abs(48, null, 48, 44).Al(Align.Center)));

            if (a != null)
            {
                var sp = SpeciesData.Get(a.species);
                var stats = G.AlienStats(a);
                int rarity = G.AlienRarity(a);
                Col glow = Kit.ElementColour(stats.element);
                // the photograph, paper-clipped at a slight angle
                var photo = V.Box(null,
                    V.Art((p, w, h, t) => GenDraw.Backdrop(p, w, h, glow), "sharecard.bg:" + glow.Css(), 420, 400).St(new Style().Abs(0, 0, null, null)),
                    V.Box(null, Kit.Creature(a.genome, a.species, 380, 350)).St(new Style().Fill().J(Justify.End).Al(Align.Center).Pad(0, 0, 0, 14)))
                    .St(new Style().Size(420, 400).Bg(Col.Hex(0x0b1113)).Clip());
                card.Add(V.Box(null,
                    photo,
                    CardText("FIG. 1: SUBJECT AT REST (ALLEGEDLY)", FontId.Typewriter, 16, Col.Hex(0x4a412d)).St(new Style().Margin(0, 8, 0, 0)))
                    .St(new Style().Abs(58, 84, null, null).Pad(12, 12, 12, 10).Bg(Col.Hex(0xf6f1e4)).Border(2, Col.Hex(0xb8ab8a)).Rotate(-2)));

                // the typed page
                var genes = new List<GeneDef>();
                for (int i = 0; i < GeneData.Slots.Length; i++)
                {
                    var g = GeneData.Get(Game.Expressed(a.genome, GeneData.Slots[i]));
                    if (g != null) genes.Add(g);
                }
                genes.Sort((x, y) => y.tier != x.tier ? y.tier.CompareTo(x.tier) : string.CompareOrdinal(x.name, y.name));
                string notable = "";
                for (int i = 0; i < genes.Count && i < 3; i++) notable += (i > 0 ? ", " : "") + genes[i].name;
                string syn = "";
                for (int i = 0; i < a.synergies.Count && i < 2; i++) { var sd = Game.Synergy(a.synergies[i]); if (sd != null) syn += (syn != "" ? ", " : "") + sd.name; }

                var page = V.Box(null).St(new Style().Abs(540, 78, 56, null));
                page.Add(CardText(a.name, FontId.Display, a.name.Length > 13 ? 56 : 72, ink, false, true).St(new Style().Spacing(2)));
                page.Add(CardText(G.SpeciesName(a), FontId.Typewriter, 27, dim, false, true).St(new Style().Margin(0, -2, 0, 8)));
                page.Add(V.Box(null).St(new Style().H(3).Bg(accent).Margin(0, 0, 0, 10)));
                page.Add(CardFact("Class", SpeciesData.RarityNames[Math.Max(0, Math.Min(4, rarity))] + " " + Kit.ElementName(stats.element) + ", level " + a.level, ink, dim));
                page.Add(CardFact("Threat", sp != null && !string.IsNullOrEmpty(sp.threat) ? sp.threat : "Unassessed", ink, dim));
                page.Add(CardFact("Weakness", sp != null && !string.IsNullOrEmpty(sp.weakness) ? sp.weakness : "None admitted", ink, dim));
                if (notable != "") page.Add(CardFact("Notable genes", notable, ink, dim));
                if (syn != "") page.Add(CardFact("Synergies", syn, ink, dim));
                page.Add(CardFact("Record", "Generation " + a.generation + ", " + Fmt.Plural(a.mutations, "mutation") + ", " + Fmt.Plural(a.escapes, "escape"), ink, dim));
                card.Add(page);

                // stamps
                card.Add(CardStamp("Classified", red, -9, 44).St(new Style().Abs(null, null, 86, 96)));
                if (a.species2 != "") card.Add(CardStamp("Hybrid", accent, 6, 30).St(new Style().Abs(330, 96, null, null)));
                else if (rarity >= 2) card.Add(CardStamp(SpeciesData.RarityNames[Math.Min(4, rarity)], accent, 6, 30).St(new Style().Abs(330, 96, null, null)));
            }
            else if (kind == "run")
            {
                // the final report of a run that has ended: what happened, printed as it stands
                var rec = G.RunSummary();
                bool hard = rec.mode == "hardcore";
                string facility = string.IsNullOrEmpty(rec.facility) ? S.facilityName : rec.facility;
                var left = V.Box(null).St(new Style().Abs(64, 84, null, null).W(500));
                left.Add(CardText("FINAL REPORT  ·  NO FURTHER ENTRIES", FontId.Typewriter, 22, dim));
                left.Add(CardText(facility, FontId.Display, facility.Length > 14 ? 50 : 66, ink, false, true).St(new Style().Spacing(2)));
                left.Add(V.Box(null).St(new Style().H(3).Bg(accent).Margin(0, 4, 0, 12)));
                left.Add(V.Row(null,
                    V.Box(null,
                        CardText("FELL ON", FontId.Typewriter, 26, dim),
                        CardText("DAY", FontId.Typewriter, 30, dim)).St(new Style().Margin(0, 34, 14, 0)),
                    CardText(rec.day.ToString(CultureInfo.InvariantCulture), FontId.Display, 150, ink).St(new Style().Spacing(4))).St(new Style().Al(Align.Start).H(170)));
                left.Add(CardText("CAUSE OF CLOSURE", FontId.Typewriter, 18, dim).St(new Style().Margin(0, 6, 0, 2)));
                left.Add(CardText(RunCause(), FontId.Typewriter, 21, ink, true).St(new Style().Max(null, 84).Clip()));
                card.Add(left);

                var right = V.Box(null).St(new Style().Abs(610, 100, 64, null));
                right.Add(CardFact("Mode", hard ? "Hardcore: one facility, one chance" : "Standard", ink, dim, 290));
                right.Add(CardFact("Days survived", rec.day.ToString(CultureInfo.InvariantCulture), ink, dim, 290));
                right.Add(CardFact("Extinctions survived", rec.extinctions.ToString(CultureInfo.InvariantCulture), ink, dim, 290));
                right.Add(CardFact("On the books", Fmt.Plural(S.humans.Count, "person", "people") + ", " + Fmt.Plural(S.aliens.Count, "specimen"), ink, dim, 290));
                right.Add(CardFact("Advert rewards", rec.assisted ? "Used (assisted run)" : "None used", ink, dim, 290));
                right.Add(V.Box(null).St(new Style().H(3).Bg(accent).Margin(0, 8, 0, 8)));
                right.Add(V.Row(null,
                    CardText("FINAL SCORE", FontId.Typewriter, 26, dim).St(new Style().W(290).Margin(0, 14, 0, 0)),
                    CardText(Fmt.Num(rec.score), FontId.Display, 58, ink).St(new Style().Spacing(2))).St(new Style().Al(Align.Start)));
                card.Add(right);
                card.Add(CardStamp("Closed", red, -8, 44).St(new Style().Abs(330, null, null, 92)));
                if (hard) card.Add(CardStamp("Hardcore", red, 5, 30).St(new Style().Abs(null, null, 250, 96)));
                if (rec.assisted) card.Add(CardStamp("Assisted", accent, -4, 28).St(new Style().Abs(null, null, 70, 100)));
            }
            else
            {
                // facility status card
                var left = V.Box(null).St(new Style().Abs(64, 84, null, null).W(480));
                left.Add(CardText("SITUATION REPORT", FontId.Typewriter, 24, dim));
                left.Add(CardText(S.facilityName, FontId.Display, S.facilityName.Length > 14 ? 50 : 66, ink, false, true).St(new Style().Spacing(2)));
                left.Add(V.Box(null).St(new Style().H(3).Bg(accent).Margin(0, 4, 0, 12)));
                left.Add(V.Row(null,
                    CardText("DAY", FontId.Typewriter, 30, dim).St(new Style().Margin(0, 46, 14, 0)),
                    CardText(S.day.survivalDay.ToString(CultureInfo.InvariantCulture), FontId.Display, 150, ink).St(new Style().Spacing(4))).St(new Style().Al(Align.Start).H(170)));
                left.Add(CardText(G.Hardcore ? "Hardcore posting. No second chances were issued." : "Still standing. Nobody is more surprised than management.", FontId.Typewriter, 21, dim, true).St(new Style().Margin(0, 6, 0, 0)));
                card.Add(left);

                var right = V.Box(null).St(new Style().Abs(590, 100, 64, null));
                right.Add(CardFact("Staff", Fmt.Plural(S.humans.Count, "person", "people") + ", " + Fmt.Plural(S.robots.Count, "robot"), ink, dim, 290));
                right.Add(CardFact("Specimens", S.aliens.Count + " (officially)", ink, dim, 290));
                right.Add(CardFact("Rooms", S.facility.rooms.Count.ToString(CultureInfo.InvariantCulture), ink, dim, 290));
                right.Add(CardFact("Species met", CodexSpeciesSeen() + " of " + SpeciesData.All.Count, ink, dim, 290));
                right.Add(CardFact("Genes recorded", CodexGenesSeen() + " of " + GeneData.Genes.Count, ink, dim, 290));
                right.Add(CardFact("Hybrids made", S.codex.hybrids.Count.ToString(CultureInfo.InvariantCulture), ink, dim, 290));
                right.Add(CardFact("Extinctions survived", S.day.extinctionsSurvived.ToString(CultureInfo.InvariantCulture), ink, dim, 290));
                right.Add(V.Box(null).St(new Style().H(3).Bg(accent).Margin(0, 8, 0, 8)));
                right.Add(V.Row(null,
                    CardText("SCORE", FontId.Typewriter, 26, dim).St(new Style().W(290).Margin(0, 14, 0, 0)),
                    CardText(Fmt.Num(G.Score()), FontId.Display, 58, ink).St(new Style().Spacing(2))).St(new Style().Al(Align.Start)));
                card.Add(right);
                card.Add(CardStamp("Still Standing", red, -8, 40).St(new Style().Abs(300, null, null, 100)));
            }
            return card;
        }
    }
}
