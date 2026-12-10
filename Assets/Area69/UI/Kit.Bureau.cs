using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// Kit widgets for the paperwork side of the bunker: incident forms, briefings, the trade desk, the trophy drawer,
    /// the shop counter and DAVE's console. Same conventions as Kit.cs (ids first, reasons instead of dead buttons,
    /// sizes through Theme.Fs). Everything here is styled inline so Theme.cs needs no new classes.
    /// </summary>
    public static partial class Kit
    {
        // ------------------------------------------------------------------ small layout helpers

        /// <summary>Fixed-width column.</summary>
        public static VNode Column(float width, params VNode[] kids) { return V.Box(null, kids).St(S().W(width)); }

        /// <summary>A column that takes the remaining width of a row and all of its height.</summary>
        public static VNode Fill(params VNode[] kids) { return V.Box(null, kids).St(S().Grow(1).Shrink(1).Basis(0)); }

        /// <summary>Icon followed by wrapping text; the pair takes the remaining width in a row.</summary>
        public static VNode IconLine(string icon, string text, Col? colour = null, string cls = "t-body", float iconSize = 22, Col? iconColour = null)
        {
            Col c = colour ?? Theme.Text;
            return V.Row(null,
                Icon(icon, iconSize, iconColour ?? c).St(S().Margin(0, 1, 8, 0)),
                V.Text(text, cls + " t-wrap").St(S().Grow(1).Shrink(1).Basis(0).Color(c))).St(S().Al(Align.Start).Margin(0, 3));
        }

        /// <summary>An inset strip with an icon and a paragraph: the house way of saying "by the way". tone: info | good | bad | warn | dave.</summary>
        public static VNode Note(string text, string tone = "info", string icon = null)
        {
            Col c = tone == "info" ? Theme.Dim : Theme.Tone(tone);
            return V.Row("panel-inset",
                Icon(icon ?? Theme.ToneIcon(tone), 26, c).St(S().Margin(0, 0, 12, 0)),
                V.Text(text, "t-sm t-wrap").St(S().Grow(1).Shrink(1).Basis(0))).St(S().Al(Align.Center).Border(2, tone == "info" ? Theme.LineSoft : c.A(0.55f)));
        }

        /// <summary>Tab strip whose tabs can carry a count badge (claimables). ids become "<prefix>.<value>".</summary>
        public static VNode TabsBadged(string idPrefix, string[] values, string[] labels, string current, Action<string> onPick, string[] icons, int[] badges)
        {
            var strip = V.Box("tabs").St(S().Row());
            for (int i = 0; i < values.Length; i++)
            {
                string v = values[i];
                bool on = v == current;
                var t = V.Button("tab" + (on ? " tab-on" : ""), () => onPick(v)).Id(idPrefix + "." + v);
                if (icons != null && i < icons.Length && icons[i] != null) t.Add(Icon(icons[i], 24, on ? Theme.HazardInk : Theme.Dim).St(S().Margin(0, 0, 6, 0)));
                t.Add(V.Text(labels[i], "t-cut").St(S().Shrink(1)));
                if (badges != null && i < badges.Length && badges[i] > 0) t.Add(Badge(badges[i].ToString()).St(S().Margin(8, 0, 0, 0)));
                t.sfx = "ui_tab";
                strip.Add(t);
            }
            return strip;
        }

        /// <summary>Vertical menu of section buttons down the left of a screen (the Settings look). ids "<prefix>.<value>".</summary>
        public static VNode SideTabs(string idPrefix, string[] values, string[] labels, string[] icons, string current, Action<string> onPick, int[] badges = null, float width = 250)
        {
            var col = V.Box(null).St(S().W(width).Margin(0, 0, 16, 0));
            for (int i = 0; i < values.Length; i++)
            {
                string v = values[i];
                bool on = v == current;
                var b = V.Button("btn-row" + (on ? " btn-row-on" : ""), () => onPick(v),
                    Icon(icons[i], 28, on ? Theme.Hazard : Theme.Dim).St(S().Margin(4, 0, 12, 0)),
                    V.Text(labels[i], "t-bold t-wrap").St(S().Grow(1).Shrink(1).Basis(0).Color(on ? Theme.Hazard : Theme.Text))).Id(idPrefix + "." + v);   // wraps (large text) rather than truncating
                if (badges != null && i < badges.Length && badges[i] > 0) b.Add(Badge(badges[i].ToString()).St(S().Margin(6, 0, 0, 0)));
                b.St(S().Margin(0, 3));
                b.sfx = "ui_tab";
                col.Add(b);
            }
            return col;
        }

        // ------------------------------------------------------------------ paper furniture

        /// <summary>Typewritten form label over its value, with the dotted line a form would have.</summary>
        public static VNode PaperField(string label, string value)
        {
            return V.Box(null,
                V.Text((label ?? "").ToUpperInvariant(), "t-type-sm c-inkdim"),
                V.Text(value ?? "", "t-type c-ink t-wrap"),
                V.Box(null).St(S().H(2).Bg(Theme.PaperLine).Margin(0, 2, 0, 0))).St(S().Margin(0, 0, 0, 8));
        }

        /// <summary>Section heading on a paper form: "2. PERSONS INVOLVED".</summary>
        public static VNode PaperHead(string text)
        {
            return V.Text((text ?? "").ToUpperInvariant(), "t-type-sm c-inkdim").St(S().Spacing(1.5f).Margin(0, 6, 0, 6));
        }

        /// <summary>A quotation typed onto a form: “line” — who.</summary>
        public static VNode PaperQuote(string line, string who = "DAVE")
        {
            return V.Row(null,
                V.Box(null).St(S().W(4).Bg(Theme.PaperLine).Margin(0, 0, 10, 0)),
                V.Text("“" + line + "”  — " + who, "t-type c-ink t-wrap").St(S().Grow(1).Shrink(1).Basis(0))).St(S().Margin(0, 6));
        }

        /// <summary>The bottom of a form: who signed, and the small print nobody reads.</summary>
        public static VNode PaperSignature(string signedBy, string smallPrint, bool signed = true)
        {
            return V.Box(null,
                V.Box(null).St(S().H(2).Bg(Theme.PaperLine).Margin(0, 8, 0, 6)),
                V.Row(null,
                    V.Box(null,
                        V.Text("SIGNED", "t-type-sm c-inkdim"),
                        V.Text(signed ? signedBy : " ", "t-type c-ink t-cut").St(S().Font(FontId.Typewriter, Theme.Fs(19)).Rotate(signed ? -1.5f : 0)),
                        V.Box(null).St(S().H(2).Bg(Theme.InkDim).Margin(0, 1, 0, 0))).St(S().W(230).Margin(0, 0, 16, 0)),
                    V.Text(smallPrint ?? "", "t-type-sm c-inkdim t-wrap").St(S().Grow(1).Shrink(1).Basis(0).Font(FontId.Typewriter, Theme.Fs(14)))).St(S().Al(Align.End)));
        }

        /// <summary>A rubber stamp big enough to be the headline of a page. tone: bad | good | ink | hazard.</summary>
        public static VNode BigStamp(string word, string tone = "bad", float rotate = -8, float px = 44)
        {
            Col c = tone == "good" ? Theme.GoodDark : tone == "ink" ? Theme.Ink : tone == "hazard" ? Col.Hex(0x8a5a00) : Theme.Bad;
            var n = V.Text((word ?? "").ToUpperInvariant(), "stamp").St(S().Border(5, c).Color(c).Rotate(rotate).Font(FontId.Display, Theme.Fs(px)).Pad(16, 2).Spacing(3).Radius(8));
            if (!Theme.ReducedMotion) n.enter = "stamp";
            return n;
        }

        // ------------------------------------------------------------------ terminal furniture

        static readonly Col CrtBg = Col.Hex(0x061c20);

        /// <summary>DAVE's glass: a dark teal panel with a cyan bezel. Text inside should use the t-term classes.</summary>
        public static VNode Crt(params VNode[] kids)
        {
            return V.Box(null, kids).St(S().Bg(CrtBg).Border(3, Theme.Cyan).Radius(14).Pad(16));
        }

        /// <summary>One line of terminal text ("> like this").</summary>
        public static VNode Term(string s, bool small = false, Col? colour = null)
        {
            var t = V.Text(s, (small ? "t-term-sm" : "t-term") + " t-wrap").St(S().Shrink(1));
            if (colour.HasValue) t.St(S().Color(colour.Value));
            return t;
        }

        /// <summary>DAVE's face on his own monitor, with scan-lines. Square.</summary>
        public static VNode DaveScreen(float size, string mood, bool animated)
        {
            var face = Dave(size - 24, mood, animated).St(S().Self(Align.Center));
            var lines = V.Art((p, w, h, t) => UiDraw.Scanlines(p, w, h, Col.Black.A(0.18f), 6f), "scan:" + size, size - 6, size - 6).St(S().Abs(0, 0, null, null));
            return V.Box(null, face, lines).St(S().Size(size, size).Bg(CrtBg).Border(3, Theme.Cyan).Radius(18).Center().Clip());
        }

        /// <summary>A line DAVE says, inline on a dark screen (not the dock bubble): face, name, text.</summary>
        public static VNode DaveQuip(string line, string mood = "smug", float face = 56)
        {
            return V.Row(null,
                Dave(face, mood).St(S().Margin(0, 0, 12, 0)),
                V.Box(null,
                    V.Text("D.A.V.E.", "t-cap c-cyan"),
                    V.Text(line ?? "", "t-term-sm t-wrap")).St(S().Grow(1).Shrink(1).Basis(0))).St(S().Al(Align.Center).Bg(CrtBg).Border(2, Theme.Cyan.A(0.7f)).Radius(12).Pad(12, 10));
        }

        // ------------------------------------------------------------------ odds, progress, rewards

        /// <summary>
        /// A d10 laid out flat: ten faces, the winning ones filled, and the chance in words and figures. The check the
        /// Game makes is attribute + d10 against a target, so this is the roll itself rather than a mood ring.
        /// </summary>
        public static VNode OddsMeter(float odds, bool onPaper = false)
        {
            float o = Math.Max(0f, Math.Min(1f, odds));
            int faces = (int)Math.Round(o * 10);
            Col c = o >= 0.7f ? (onPaper ? Theme.GoodDark : Theme.Good) : o >= 0.4f ? (onPaper ? Col.Hex(0x8a5a00) : Theme.Hazard) : (onPaper ? Theme.BadInk : Theme.BadText);
            string word = o >= 0.95f ? "Certain" : o >= 0.7f ? "Likely" : o >= 0.4f ? "Could go either way" : o > 0.05f ? "Long shot" : "No chance";
            var row = V.Row("row");
            for (int i = 0; i < 10; i++)
                row.Add(V.Box(null).Key("f" + i).St(S().Size(11, 20).Radius(3).Margin(0, 0, 3, 0).Bg(i < faces ? c : Col.Clear).Border(2, i < faces ? c : (onPaper ? Theme.PaperLine : Theme.Line))));
            row.Add(V.Text(Fmt.Pct(o), "t-num").St(S().Color(c).Margin(8, 0, 8, 0)));
            row.Add(V.Text(word, "t-sm t-cut").St(S().Color(onPaper ? Theme.InkDim : Theme.Dim).Shrink(1)));
            return row;
        }

        /// <summary>Title, bar and "3 / 10" for objectives, weeklies and achievements.</summary>
        public static VNode ProgressBar(double value, double target, Col? colour = null, float height = 20)
        {
            double t = target <= 0 ? 1 : target;
            double v = Math.Max(0, Math.Min(t, value));
            return Bar((float)(v / t), colour ?? (v >= t ? Theme.Good : Theme.Hazard), Fmt.Num(v) + " / " + Fmt.Num(t), height);
        }

        /// <summary>Reward chips: resources, then an optional stock item ("+2 Capture Net").</summary>
        public static VNode Rewards(Dictionary<string, double> res, string stock = null, int stockN = 0)
        {
            var row = V.Row(null).St(S().Wrap().Al(Align.Center));
            if (res != null)
                foreach (var kv in res)
                    if (kv.Value >= 0.5) row.Add(ResChip(kv.Key, kv.Value, null, "+").Key(kv.Key).St(S().Margin(0, 2, 6, 2)));
            if (!string.IsNullOrEmpty(stock) && stockN > 0)
                row.Add(V.Row("chip",
                    Icon("gift", 20, Theme.Hazard).St(S().Margin(0, 0, 6, 0)),
                    V.Text("+" + stockN + " " + Game.StockName(stock), "t-num")).Key("stock." + stock).St(S().Margin(0, 2, 6, 2)));
            return row;
        }

        /// <summary>A number worth showing off, with its caption underneath.</summary>
        public static VNode StatTile(string caption, string value, string icon = null, Col? colour = null, float width = 0)
        {
            var tile = V.Box("panel-inset",
                V.Row("row",
                    icon != null ? Icon(icon, 22, colour ?? Theme.Dim).St(S().Margin(0, 0, 8, 0)) : null,
                    V.Text(value, "t-h3 t-cut").St(S().Color(colour ?? Theme.Text).Shrink(1))),
                V.Text(caption, "t-sm c-dim t-wrap")).St(S().Margin(0, 0, 8, 8).Pad(12, 8));
            if (width > 0) tile.St(S().W(width)); else tile.St(S().Grow(1).Shrink(1).Basis(150).Min(150, null));
            return tile;
        }

        /// <summary>Label on the left, live countdown on the right.</summary>
        public static VNode Countdown(string label, double seconds)
        {
            return V.Row("row", V.Text(label, "t-sm c-dim").St(S().Margin(0, 0, 8, 0)), Timer(seconds));
        }

        // ------------------------------------------------------------------ effects of a decision

        /// <summary>Picks an icon and a tone for one of the Game's human-readable consequence lines.</summary>
        public static void EffectLook(string line, out string icon, out string tone)
        {
            string l = (line ?? "").ToLowerInvariant();
            tone = "info"; icon = "info";
            bool minus = l.StartsWith("-") || l.Contains(" -") || l.Contains("out of action") || l.Contains("damaged") || l.Contains("escaped") || l.Contains("frostier") || l.Contains("delayed") || l.Contains("turned away") || l.Contains("wandered off") || l.Contains("dissolved") || l.Contains("— failed") || l.Contains("lost the trait");
            bool plus = l.StartsWith("+") || l.Contains(" +") || l.Contains("recovered") || l.Contains("joined") || l.Contains("new specimen") || l.Contains("found:") || l.Contains("closer") || l.Contains("sped up") || l.Contains("— passed") || l.Contains("an item") || l.Contains("now exists") || l.Contains("gained the trait") || l.Contains("developed");
            if (minus) tone = "bad"; else if (plus) tone = "good";
            for (int i = 0; i < RoomData.Resources.Count; i++)
                if (l.Contains(RoomData.Resources[i].name.ToLowerInvariant())) { icon = RoomData.Resources[i].id; return; }
            if (l.Contains(" vs ")) icon = tone == "good" ? "check" : "cross";
            else if (l.Contains("morale") || l.Contains("mood") || l.Contains("closer") || l.Contains("frostier") || l.Contains("an item")) icon = "heart";
            else if (l.Contains(" xp")) icon = "star";
            else if (l.Contains("out of action for") && !l.Contains(" is out of action for") ) icon = "medicine";
            else if (l.Contains("out of action") || l.Contains("damaged")) icon = "craft";
            else if (l.Contains("reputation")) icon = "trade";
            else if (l.Contains("specimen") || l.Contains("instability") || l.Contains("developed") || l.Contains("escaped")) icon = "aliens";
            else if (l.Contains("glitch")) icon = "robots";
            else if (l.Contains("research")) icon = "research";
            else if (l.Contains("found:")) icon = "gift";
            else if (l.Contains("joined") || l.Contains("trait") || l.Contains("now exists") || l.Contains("beds")) icon = "people";
            else if (tone == "good") icon = "plus";
            else if (tone == "bad") icon = "minus";
        }

        /// <summary>One itemised consequence, with an icon and a +/- mark so colour is never the only signal.</summary>
        public static VNode EffectLine(string line, bool onPaper = false)
        {
            string icon, tone;
            EffectLook(line, out icon, out tone);
            Col c = tone == "good" ? (onPaper ? Theme.GoodDark : Theme.Good) : tone == "bad" ? (onPaper ? Theme.BadInk : Theme.BadText) : (onPaper ? Theme.InkDim : Theme.Dim);
            Col text = onPaper ? Theme.Ink : Theme.Text;
            var row = V.Row(null,
                V.Box(null, ResOrIcon(icon, 22, c)).St(S().Size(36, 36).Radius(8).Center().Bg(onPaper ? Theme.PaperDark : Theme.Bg0).Border(2, c).Margin(0, 0, 10, 0)),
                V.Text(line, (onPaper ? "t-type" : "t-body") + " t-wrap").St(S().Grow(1).Shrink(1).Basis(0).Color(text)),
                tone == "info" ? null : Icon(tone == "good" ? "up" : "down", 18, c).St(S().Margin(8, 0, 0, 0)));
            return row.St(S().Al(Align.Center).Margin(0, 3));
        }

        static VNode ResOrIcon(string id, float size, Col fallback)
        {
            return RoomData.Res(id) != null ? Icon(RoomData.Res(id).icon, size, fallback) : Icon(id, size, fallback);
        }

        // ------------------------------------------------------------------ cast: people, creatures, machines, rooms

        /// <summary>Picture of anything an incident can involve: a unit ref ("h3", "a2", "r1") or a room ("room:12").</summary>
        public static VNode CastPicture(Game g, string value, float w, float h)
        {
            if (value != null && value.StartsWith("room:"))
            {
                int id; int.TryParse(value.Substring(5), out id);
                var room = g.RoomById(id);
                if (room == null) return Icon("home", Math.Min(w, h), Theme.Faint).St(S().Size(w, h));
                string def = room.def; int level = room.level; var theme = Theme.Facility; string state = room.state == "damaged" ? "damaged" : "ok";
                return V.Art((p, ww, hh, t) => UiArt.Room(p, ww, hh, def, level, theme, t, state), "castroom:" + def + ":" + level + ":" + theme.id + ":" + state, w, h);
            }
            if (value == null || !g.UnitExists(value)) return Icon("people", Math.Min(w, h), Theme.Faint).St(S().Size(w, h));
            return Portrait(g, value, w, h, true);
        }

        /// <summary>Name and one-line description of a cast member, as the Game knows them.</summary>
        public static void CastCaption(Game g, string value, out string name, out string what)
        {
            name = "Someone"; what = "No longer with us (in the building sense)";
            if (value != null && value.StartsWith("room:"))
            {
                int id; int.TryParse(value.Substring(5), out id);
                var room = g.RoomById(id);
                name = room != null ? Game.RoomTitle(room) : "A room";
                what = room != null ? "Level " + room.level + " · the scene" : "No longer standing";
                return;
            }
            var hu = g.HumanRef(value); var al = g.AlienRef(value); var ro = g.RobotRef(value);
            if (hu != null) { name = hu.name; what = string.IsNullOrEmpty(hu.job) ? "Staff · level " + hu.level : hu.job; }
            else if (al != null) { name = al.name; what = g.SpeciesName(al) + " · level " + al.level; }
            else if (ro != null) { var rd = ItemData.Robot(ro.model); name = ro.name; what = (rd != null ? rd.name : "Robot") + " · level " + ro.level; }
        }

        /// <summary>Mugshot card for a form: picture in a frame, name, description. Sits on paper.</summary>
        public static VNode CastCard(Game g, string value, float width = 156)
        {
            string name, what;
            CastCaption(g, value, out name, out what);
            bool room = value != null && value.StartsWith("room:");
            float pw = width - 12, ph = 76;
            var pic = V.Box(null, CastPicture(g, value, room ? pw : Math.Min(pw, 84), ph).St(S().Self(Align.Center)))
                .St(S().H(ph).Bg(room ? Theme.Bg0 : Theme.PaperDark).Border(2, Theme.PaperLine).Radius(3).Clip().J(Justify.End));
            return V.Box(null,
                pic,
                V.Text(name, "t-type c-ink t-wrap").St(S().Margin(0, 4, 0, 0).Font(FontId.Typewriter, Theme.Fs(16.5f))),
                V.Text(what, "t-type-sm c-inkdim t-wrap").St(S().Font(FontId.Typewriter, Theme.Fs(14)))).St(S().W(width).Margin(0, 0, 10, 6).Pad(5).Bg(Theme.Paper.Light(0.25f)).Border(2, Theme.PaperLine).Radius(3));
        }

        // ------------------------------------------------------------------ factions and themes

        sealed class CountBackend : IPainterBackend
        {
            public int paints;
            public void BeginPath() { }
            public void MoveTo(float x, float y) { }
            public void LineTo(float x, float y) { }
            public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y) { }
            public void ClosePath() { }
            public void Fill(Col colour) { paints++; }
            public void Stroke(Col colour, float width, bool roundCaps) { paints++; }
        }

        static int factionArtReal = -1;

        /// <summary>True once BrandArt.DrawFaction paints more than its one-blob placeholder.</summary>
        static bool FactionArtReal()
        {
            if (factionArtReal < 0)
            {
                var probe = new CountBackend();
                try { BrandArt.DrawFaction(new Painter(probe), 64, 64, "humans"); } catch (Exception) { probe.paints = 0; }
                factionArtReal = probe.paints > 2 ? 1 : 0;
            }
            return factionArtReal == 1;
        }

        /// <summary>Forget the probe (tests; hot-reloaded art).</summary>
        public static void ReprobeBureauArt() { factionArtReal = -1; }

        static string FactionGlyph(string factionId)
        {
            switch (factionId) { case "ai": return "robots"; case "aliens": return "aliens"; default: return "people"; }
        }

        /// <summary>Faction emblem: the artist's when it exists, otherwise a plain shield in the faction colour.</summary>
        public static VNode FactionEmblem(string factionId, float size)
        {
            string id = factionId ?? "";
            if (FactionArtReal()) return V.Art((p, w, h, t) => BrandArt.DrawFaction(p, w, h, id), "faction:" + id, size, size);
            var def = WorldData.Faction(id);
            Col c = Theme.Hex(def != null ? def.colour : null, Theme.Dim);
            Col ink = Col.Hex(0x0c1114);
            var shield = V.Art((p, w, h, t) =>
            {
                p.PolyPath(true, w * 0.5f, h * 0.04f, w * 0.92f, h * 0.18f, w * 0.92f, h * 0.52f, w * 0.5f, h * 0.97f, w * 0.08f, h * 0.52f, w * 0.08f, h * 0.18f);
                p.Paint(c.Dark(0.45f), ink, Math.Max(2f, w * 0.045f));
                p.PolyPath(true, w * 0.5f, h * 0.14f, w * 0.82f, h * 0.25f, w * 0.82f, h * 0.50f, w * 0.5f, h * 0.85f, w * 0.18f, h * 0.50f, w * 0.18f, h * 0.25f);
                p.Stroke(c, Math.Max(1.5f, w * 0.03f));
            }, "shield:" + id + ":" + c.Css(), size, size);
            return V.Box(null, shield, V.Box(null, Icon(FactionGlyph(id), size * 0.42f, c)).St(S().Fill().Center().Pad(0, 0, 0, size * 0.08f))).St(S().Size(size, size));
        }

        /// <summary>A little room dressed in a facility theme, with its five colours underneath: what you would be buying.</summary>
        public static VNode ThemePreview(ThemeDef theme, float w, float h)
        {
            var t0 = theme ?? MetaData.Theme("default");
            var room = V.Art((p, ww, hh, t) => UiArt.Room(p, ww, hh, "lab", 2, t0, t, "ok"), "themeprev:" + t0.id, w, h - 14);
            var strip = V.Row(null).St(S().H(14));
            string[] cols = { t0.wall, t0.wallDark, t0.trim, t0.floor, t0.light, t0.accent };
            for (int i = 0; i < cols.Length; i++) strip.Add(V.Box(null).Key("c" + i).St(S().Grow(1).Bg(Theme.Hex(cols[i], Theme.Bg3))));
            return V.Box(null, room, strip).St(S().Size(w, h).Radius(8).Clip().Border(2, Theme.Line));
        }
    }
}
