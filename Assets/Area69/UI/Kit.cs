using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The widget kit: static functions that return VNodes. Screens are built almost entirely from these,
    /// so that spacing, touch targets and tone stay consistent. Conventions:
    ///   * every interactive widget takes a stable <c>id</c> first ("btn.build", "tab.science", "room.12");
    ///   * anything in a list also gets a key (Id() sets the key when none is given);
    ///   * never nest a Button inside a Button - put siblings in a Box instead;
    ///   * a control that is unavailable stays tappable and explains why (pass <c>off</c> = the reason).
    /// </summary>
    public static partial class Kit
    {
        /// <summary>The app currently rendering (set at the top of UiApp.Render). Lets widgets show toasts and read the game.</summary>
        public static UiApp App;

        static Style S() { return new Style(); }

        // ------------------------------------------------------------------ text

        public static VNode Text(string s, string cls = "t-body") { return V.Text(s, cls); }
        /// <summary>Multi-line text. In a row it takes the remaining width.</summary>
        public static VNode Para(string s, string cls = "t-body") { return V.Text(s, cls + " t-wrap").St(S().Shrink(1)); }
        /// <summary>Single line that ends in an ellipsis when it runs out of room; takes the remaining width in a row.</summary>
        public static VNode Cut(string s, string cls = "t-body") { return V.Text(s, cls + " t-cut").St(S().Grow(1).Shrink(1).Basis(0)); }
        public static VNode Cap(string s) { return V.Text((s ?? "").ToUpperInvariant(), "t-cap"); }
        public static VNode H1(string s) { return V.Text(s, "t-h1"); }
        public static VNode H2(string s) { return V.Text(s, "t-h2"); }
        public static VNode H3(string s) { return V.Text(s, "t-h3"); }
        public static VNode Dim(string s) { return Para(s, "t-sm c-dim"); }

        public static string Colour(string s, Col c) { return "<color=" + Hex6(c) + ">" + s + "</color>"; }
        public static string Bold(string s) { return "<b>" + s + "</b>"; }
        static string Hex6(Col c) { return new Col(c.r, c.g, c.b, 1f).Css(); }

        // ------------------------------------------------------------------ layout helpers

        public static VNode Row(params VNode[] kids) { return V.Row("row", kids); }
        public static VNode Stack(params VNode[] kids) { return V.Box(null, kids); }
        public static VNode Gap(float px) { return V.Gap(px, px); }
        public static VNode Grow(VNode n) { return n.St(S().Grow(1).Shrink(1).Basis(0)); }
        public static VNode Divider() { return V.Box("divider"); }
        /// <summary>A vertical scroller that fills the rest of a column. Give it a key so the offset is remembered.</summary>
        public static VNode ScrollY(string key, params VNode[] kids) { return V.Scroll(null, kids).Key(key).St(S().Grow(1).Shrink(1).Basis(0)); }
        public static VNode ScrollX(string key, params VNode[] kids) { return V.Scroll(null, kids).Key(key).St(S().Row()); }

        // ------------------------------------------------------------------ art

        public static VNode Icon(string iconId, float size, Col? colour = null)
        {
            Col c = colour ?? Theme.Text;
            string id = iconId ?? "info";
            return V.Art((p, w, h, t) => UiArt.Icon(p, w, h, id, c), "ic:" + id + ":" + c.Css(), size, size);
        }

        public static VNode ResIcon(string resId, float size)
        {
            var def = RoomData.Res(resId);
            return Icon(def != null ? def.icon : resId, size, Theme.ResColour(resId));
        }

        public static VNode Dave(float size, string mood = "calm", bool animated = false)
        {
            string m = mood ?? "calm";
            var n = V.Art((p, w, h, t) => UiArt.Dave(p, w, h, m, t), "dave:" + m, size, size);
            n.animated = animated && !Theme.ReducedMotion;
            return n;
        }

        public static VNode Logo(float w, float h, bool animated = false)
        {
            if (!UiArt.LogoIsReal) return LogoLockup(w, h);
            var n = V.Art((p, ww, hh, t) => BrandArt.DrawLogo(p, ww, hh, t), "logo", w, h);
            n.animated = animated && !Theme.ReducedMotion;
            return n;
        }

        /// <summary>Typographic stand-in for the logo until BrandArt.DrawLogo is painted: stencilled name on a hazard plate.</summary>
        static VNode LogoLockup(float w, float h)
        {
            float stripe = Math.Max(10, h * 0.07f), fs = (h - stripe) * 0.80f;
            Func<Col, float, float, VNode> word = (c, dx, dy) => V.Text("AREA 69", null).St(S().Font(FontId.Display, fs).Color(c).Spacing(fs * 0.04f).Abs(dx, dy, null, null).W(w).Text(TextAlign.Center));
            return V.Box(null,
                V.Box(null,
                    word(Col.Black.A(0.55f), 7, 7),
                    word(Theme.HazardDark, 4, 4),
                    word(Theme.Hazard, 0, 0)).St(S().Grow(1)),
                V.Art((p, ww, hh, t) => UiDraw.Stripes(p, ww, hh, Theme.Hazard, Theme.HazardInk), "stripes:" + Theme.Hazard.Css(), w, stripe))
                .St(S().Size(w, h));
        }

        // ------------------------------------------------------------------ chrome (bunker console art behind the UI)

        public const float EdgeH = 6f;

        static float CanvasW { get { return App != null ? App.CanvasWidth : 1280f; } }

        /// <summary>The hazard-striped steel band under the HUD and screen headers.</summary>
        public static VNode HazardEdge(float width = -1, float height = EdgeH)
        {
            float w = width > 0 ? width : CanvasW;
            Col a = Theme.Hazard, b = Theme.HazardInk;
            return V.Art((p, ww, hh, t) => UiDraw.HazardStrip(p, ww, hh, a, b), "chrome:edge:" + a.Css() + ":" + w + "x" + height, w, height).Key("edge");
        }

        /// <summary>Full-canvas wall behind a screen (place it first, it is absolutely positioned).</summary>
        public static VNode Backdrop()
        {
            float w = CanvasW, h = UiApp.CanvasHeight;
            Col top = Col.Lerp(Theme.Bg1, Theme.Bg2, 0.35f), bottom = Col.Lerp(Theme.Bg0, Theme.Bg1, 0.35f);
            Col seam = Theme.Lo.A(0.7f), glint = Theme.Hi.A(0.09f), tint = Col.Lerp(Theme.Cyan, Theme.Hazard, 0.25f).A(0.07f);
            return V.Art((p, ww, hh, t) => UiDraw.Backdrop(p, ww, hh, top, bottom, seam, glint, tint), "chrome:back:" + w, w, h)
                .Key("backdrop").St(S().Abs(0, 0, null, null));
        }

        /// <summary>The console strip behind a HUD or header bar of the given height (absolutely positioned, place it first).</summary>
        public static VNode ConsoleBack(float height)
        {
            float w = CanvasW;
            Col top = Col.Lerp(Theme.Bg2, Theme.Bg3, 0.25f), bottom = Theme.Bg0, hi = Theme.Hi.A(0.55f), seam = Theme.Lo;
            return V.Art((p, ww, hh, t) => UiDraw.ConsoleBar(p, ww, hh, top, bottom, hi, seam), "chrome:bar:" + w + "x" + height, w, height)
                .Key("consoleback").St(S().Abs(0, 0, null, null));
        }

        /// <summary>The navigation rail's panel (absolutely positioned, place it first).</summary>
        public static VNode RailBack(float width, float height)
        {
            Col outer = Theme.Bg0, inner = Col.Lerp(Theme.Bg1, Theme.Bg2, 0.5f), hi = Theme.Hi.A(0.35f), seam = Theme.Lo;
            return V.Art((p, ww, hh, t) => UiDraw.RailPanel(p, ww, hh, outer, inner, hi, seam), "chrome:rail:" + width + "x" + height, width, height)
                .Key("railback").St(S().Abs(0, 0, null, null));
        }

        /// <summary>
        /// Display text with a hard drop shadow (headings, titles). Built from two labels so it needs nothing from the
        /// host: the shadow is an absolutely placed copy of the same size, nudged down. Wrapping and ellipsis match
        /// because both copies get the same box.
        /// </summary>
        public static VNode Shadowed(string text, string cls, Col? shadow = null, float dy = 3f, float dx = 0f)
        {
            Col sc = shadow ?? Theme.Lo.A(0.85f);
            var back = V.Text(text, cls).St(S().Fill().Move(dx, dy).Color(sc)).Key("shadow");
            var front = V.Text(text, cls).Key("text");
            return V.Box(null, back, front);
        }

        // ------------------------------------------------------------------ surfaces

        public static VNode Panel(params VNode[] kids) { return V.Box("panel", kids); }
        public static VNode Raised(params VNode[] kids) { return V.Box("panel-raised", kids); }
        public static VNode Inset(params VNode[] kids) { return V.Box("panel-inset", kids); }
        public static VNode Card(params VNode[] kids) { return V.Box("card", kids); }

        /// <summary>Manila dossier page. Text inside is typewriter ink; use "t-type" classes and Kit.Stamp.</summary>
        public static VNode Paper(string tab, params VNode[] kids)
        {
            var page = V.Box("paper", kids);
            if (string.IsNullOrEmpty(tab)) return page;
            // the page takes whatever height its wrapper is given (Grow on the result stretches the page too)
            page.St(S().Grow(1).Shrink(1));
            return V.Box(null,
                V.Text(tab.ToUpperInvariant(), "paper-tab").St(S().Self(Align.Start).Margin(12, 0, 0, -2)),
                page);
        }

        public static VNode PaperRule() { return V.Box("paper-rule"); }

        /// <summary>Rubber stamp. tone: bad (red) | good (green) | ink.</summary>
        public static VNode Stamp(string word, string tone = "bad", float rotate = -7)
        {
            Col c = tone == "good" ? Theme.GoodDark : tone == "ink" ? Theme.Ink : Theme.Bad;
            var n = V.Text((word ?? "").ToUpperInvariant(), "stamp").St(S().Border(4, c).Color(c).Rotate(rotate));
            if (!Theme.ReducedMotion) n.enter = "stamp";
            return n;
        }

        // ------------------------------------------------------------------ buttons

        /// <summary>kind: primary | secondary | danger | good | ghost | paper. off = reason shown when tapped while unavailable.</summary>
        public static VNode Btn(string id, string label, Action onClick, string kind = "primary", string icon = null, string off = null)
        {
            var b = V.Button("btn btn-" + kind, null).Id(id);
            bool unlit = !string.IsNullOrEmpty(off) && kind != "ghost";
            if (icon != null) b.Add(Icon(icon, 26, unlit ? (kind == "paper" ? Theme.InkDim : Theme.Faint) : InkFor(kind)).St(S().Margin(0, 0, label == null ? 0 : 8, 0)));
            if (label != null) b.Add(V.Text(label, "t-wrap t-center").St(S().Shrink(1)));
            Wire(b, onClick, off);
            return b;
        }

        public static VNode Primary(string id, string label, Action onClick, string icon = null, string off = null) { return Btn(id, label, onClick, "primary", icon, off); }
        public static VNode Secondary(string id, string label, Action onClick, string icon = null, string off = null) { return Btn(id, label, onClick, "secondary", icon, off); }
        public static VNode Danger(string id, string label, Action onClick, string icon = null, string off = null) { return Btn(id, label, onClick, "danger", icon, off); }
        public static VNode Ghost(string id, string label, Action onClick, string icon = null, string off = null) { return Btn(id, label, onClick, "ghost", icon, off); }

        static Col InkFor(string kind)
        {
            switch (kind)
            {
                case "primary": return Theme.HazardInk;
                case "good": return Area69.Art.Col.Hex(0x10240a);
                case "danger": return Area69.Art.Col.White;
                case "paper": return Theme.Ink;
                default: return Theme.Text;
            }
        }

        /// <summary>Square icon button with an optional count badge and caption.</summary>
        public static VNode IconBtn(string id, string icon, Action onClick, int badge = 0, string badgeCls = null, string off = null, bool ghost = false, Col? colour = null)
        {
            var b = V.Button(ghost ? "btn-icon-ghost" : "btn-icon", null, Icon(icon, 34, colour ?? Theme.Text)).Id(id);
            if (badge > 0) b.Add(V.Text(badge > 99 ? "99+" : badge.ToString(), "badge" + (badgeCls != null ? " " + badgeCls : "")).St(S().Abs(null, -6, -6, null)));
            Wire(b, onClick, off);
            return b;
        }

        /// <summary>The shared do-nothing handler that Swallow installs (recognised by the app so it costs no re-render).</summary>
        public static readonly Action NoOp = () => { };

        /// <summary>
        /// Makes a panel solid to touch. Hosts treat any node without onClick as tap-transparent, so a tap on the plain
        /// body of a dialog, sheet, popover or tray would otherwise land on whatever lies beneath (a scrim that closes
        /// it, a room behind it). Every overlay body goes through here; modal bodies get it automatically.
        /// </summary>
        public static VNode Swallow(VNode n)
        {
            if (n != null && n.onClick == null && n.kind != NodeKind.Button) { n.onClick = NoOp; n.sfx = ""; }
            return n;
        }

        /// <summary>Attaches the click handler; with a reason the node is dimmed and a tap explains instead of acting.</summary>
        public static VNode Wire(VNode b, Action onClick, string off)
        {
            if (!string.IsNullOrEmpty(off))
            {
                var app = App;
                string why = off;
                b.disabled = true;
                // a coloured key that cannot act goes unlit (dark face, faint legend) instead of a muddy faded colour
                if (b.cls != null && (b.cls.StartsWith("btn btn-") && !b.cls.Contains("btn-ghost") || b.cls == "btn-icon")) b.Cls(b.cls.Contains("btn-paper") ? "is-off-paper" : "is-off");
                b.onClick = () => { if (app != null) app.Toast(why, "bad"); };
            }
            else b.onClick = onClick ?? (() => { });
            return b;
        }

        // ------------------------------------------------------------------ tabs & segmented control

        /// <summary>Tab strip. ids become "<prefix>.<value>".</summary>
        public static VNode Tabs(string idPrefix, string[] values, string[] labels, string current, Action<string> onPick, string[] icons = null)
        {
            var strip = V.Box("tabs").St(S().Row());
            for (int i = 0; i < values.Length; i++)
            {
                string v = values[i];
                bool on = v == current;
                var t = V.Button("tab" + (on ? " tab-on" : ""), () => onPick(v)).Id(idPrefix + "." + v);
                if (icons != null && i < icons.Length && icons[i] != null) t.Add(Icon(icons[i], 24, on ? Theme.HazardInk : Theme.Dim).St(S().Margin(0, 0, 6, 0)));
                t.Add(V.Text(labels[i], "t-cut").St(S().Shrink(1)));
                t.sfx = "ui_tab";
                strip.Add(t);
            }
            return strip;
        }

        // ------------------------------------------------------------------ bars, pips, badges, tags

        /// <summary>Progress bar 0..1 with an optional label drawn over it.</summary>
        public static VNode Bar(float frac, Col? colour = null, string label = null, float height = 18)
        {
            float f = float.IsNaN(frac) ? 0 : Math.Max(0f, Math.Min(1f, frac));
            var bar = V.Box("bar").St(S().H(height).Radius(height / 2));
            var fill = V.Box("bar-fill").St(S().WPct(f * 100f).Bg(colour ?? Theme.Good));
            // a glassy highlight along the top of the fill
            if (f > 0.02f && height >= 10) fill.Add(V.Box(null).St(S().Abs(3, 2, 3, null).H(Math.Max(2f, height * 0.22f)).Radius(height * 0.15f).Bg(Col.White.A(0.3f))));
            bar.Add(fill);
            if (!string.IsNullOrEmpty(label)) bar.Add(V.Box(null, V.Text(label, "bar-label")).St(S().Fill().Center()));
            return bar;
        }

        /// <summary>Label, bar and value on one line: "INT ▮▮▮▮▯▯ 7".</summary>
        public static VNode StatBar(string label, float value, float max, Col? colour = null, string valueText = null)
        {
            return V.Row("row",
                V.Text(label, "t-cap").St(S().W(54)),
                Bar(max <= 0 ? 0 : value / max, colour ?? Theme.Cyan, null, 12).St(S().Grow(1).Shrink(1).Basis(0)),
                V.Text(valueText ?? Math.Round(value).ToString(), "t-bold t-right").St(S().W(44)));
        }

        public static VNode Pips(int on, int max)
        {
            var row = V.Row("row");
            for (int i = 0; i < max; i++) row.Add(V.Box(i < on ? "pip pip-on" : "pip"));
            return row;
        }

        /// <summary>tone: bad (default red) | good | hazard | cyan.</summary>
        public static VNode Badge(string text, string tone = "bad")
        {
            return V.Text(text, "badge" + (tone == "bad" ? "" : " badge-" + tone));
        }

        public static VNode Tag(string text, Col colour, string icon = null)
        {
            var t = V.Row("tag").St(S().Border(2, colour).Color(colour));
            if (icon != null) t.Add(Icon(icon, 16, colour).St(S().Margin(0, 0, 4, 0)));
            t.Add(V.Text(text.ToUpperInvariant()));
            return t;
        }

        public static VNode RarityTag(int rarity, bool item = false)
        {
            var names = item ? ItemData.RarityNames : SpeciesData.RarityNames;
            int r = Math.Max(0, Math.Min(names.Length - 1, rarity));
            // Shape as well as colour: one star per rarity step.
            return Tag(names[r] + (r > 0 ? " " + new string('*', r) : ""), Theme.Rarity(r));
        }

        public static VNode TierTag(int tier)
        {
            int t = Math.Max(0, Math.Min(GeneData.TierNames.Length - 1, tier));
            return Tag(GeneData.TierNames[t], Theme.Rarity(t == 3 ? 4 : t));
        }

        // ------------------------------------------------------------------ rows

        public static VNode KeyVal(string label, string value, Col? valueColour = null)
        {
            return V.Row("row",
                Cut(label, "t-sm c-dim"),
                V.Text(value, "t-bold").St(valueColour.HasValue ? S().Color(valueColour.Value).Margin(8, 0, 0, 0) : S().Margin(8, 0, 0, 0))).St(S().Min(null, 30));
        }

        /// <summary>A tappable list row: leading art, title, subtitle, trailing node.</summary>
        public static VNode ListRow(string id, VNode leading, string title, string subtitle, VNode trailing, Action onClick, bool selected = false, string off = null)
        {
            var text = V.Box(null, Cut(title, "t-bold").St(S().Grow(0).Basis(22)));
            if (!string.IsNullOrEmpty(subtitle)) text.Add(V.Text(subtitle, "t-sm c-dim t-wrap"));
            text.St(S().Grow(1).Shrink(1).Basis(0).Margin(leading != null ? 12 : 0, 0, 8, 0));
            var row = V.Button("btn-row" + (selected ? " btn-row-on" : ""), null).Id(id);
            row.St(S().Margin(0, 3));
            if (leading != null) row.Add(leading);
            row.Add(text);
            if (trailing != null) row.Add(trailing);
            Wire(row, onClick, off);
            return row;
        }

        // ------------------------------------------------------------------ toggles, steppers, sliders (no native slider node)

        public static VNode Toggle(string id, string label, string hint, bool value, Action<bool> onChange)
        {
            var knob = V.Box(null).St(S().Size(28, 28).Radius(14).Bg(value ? Theme.HazardInk : Theme.Dim).Abs(value ? (float?)null : 4, 4, value ? (float?)4 : null, null));
            var track = V.Box(null, knob,
                    V.Text(value ? "ON" : "OFF", "t-cap").St(S().Abs(value ? (float?)10 : null, 9, value ? (float?)null : 8, null).Color(value ? Theme.HazardInk : Theme.Dim)))
                .St(S().Size(84, 36).Radius(18).Bg(value ? Theme.Hazard : Theme.Bg0).Border(2, value ? Theme.HazardDark : Theme.Line));
            var text = V.Box(null, V.Text(label, "t-bold t-wrap"));
            if (!string.IsNullOrEmpty(hint)) text.Add(V.Text(hint, "t-sm c-dim t-wrap"));
            text.St(S().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0));
            var b = V.Button("btn-row", () => onChange(!value), text, track).Id(id);
            b.St(S().Margin(0, 3));
            b.sfx = "ui_toggle";
            return b;
        }

        /// <summary>[-] value [+] with a label. Either side can be disabled with a reason.</summary>
        public static VNode Stepper(string id, string label, string valueText, Action onMinus, Action onPlus, string minusOff = null, string plusOff = null)
        {
            return V.Row("row",
                Cut(label, "t-bold"),
                IconBtn(id + ".minus", "minus", onMinus, 0, null, minusOff),
                V.Text(valueText, "t-num t-center").St(S().W(96)),
                IconBtn(id + ".plus", "plus", onPlus, 0, null, plusOff)).St(S().Margin(0, 3));
        }

        /// <summary>A slider made of tappable segments (0..steps). ids: "<id>.0" … "<id>.<steps>".</summary>
        public static VNode Slider(string id, string label, float value01, int steps, Action<float> onChange, string icon = null)
        {
            int cur = (int)Math.Round(Math.Max(0f, Math.Min(1f, value01)) * steps);
            var track = V.Row("row").St(S().Grow(1).Shrink(1).Basis(0));
            for (int i = 0; i <= steps; i++)
            {
                int idx = i;
                bool on = i <= cur && i > 0;
                var seg = V.Button(null, () => onChange(idx / (float)steps),
                    V.Box(null).St(S().H(i == 0 ? 10 : 14 + i * 2.2f).Radius(4).Bg(on ? Theme.Hazard : (i == 0 ? Theme.Faint : Theme.Bg0)).Border(2, on ? Theme.HazardDark : Theme.Line)))
                    .Id(id + "." + i);
                seg.St(S().Grow(1).Shrink(1).Basis(0).H(Theme.Touch).J(Justify.End).Pad(2, 10));
                seg.sfx = "ui_tick";
                track.Add(seg);
            }
            var head = V.Row("row").St(S().W(210));
            if (icon != null) head.Add(Icon(icon, 28, Theme.Dim).St(S().Margin(0, 0, 10, 0)));
            head.Add(Cut(label, "t-bold"));
            return V.Row("row", head, track, V.Text(cur == 0 ? "OFF" : Fmt.Pct(cur / (float)steps), "t-num t-right").St(S().W(72))).St(S().Margin(0, 3));
        }

        // ------------------------------------------------------------------ empty state, info

        /// <summary>For lists with nothing in them. The joke is mandatory.</summary>
        public static VNode Empty(string icon, string title, string joke, VNode action = null)
        {
            var box = V.Box(null,
                Icon(icon, 72, Theme.Faint).St(S().Self(Align.Center)),
                V.Text(title, "t-h3 t-center t-wrap").St(S().Margin(0, 12, 0, 4)),
                V.Text(joke, "t-type c-dim t-center t-wrap")).St(S().Pad(32).Al(Align.Stretch).Self(Align.Center).Max(560, null));
            if (action != null) box.Add(action.St(S().Self(Align.Center).Margin(0, 16, 0, 0)));
            return box;
        }

        /// <summary>The little (i) that opens an explanation popover.</summary>
        public static VNode InfoDot(string id, string title, string body)
        {
            var app = App;
            return IconBtn(id, "info", () => { if (app != null) app.Info(title, body); }, 0, null, null, true, Theme.Dim);
        }
    }
}
