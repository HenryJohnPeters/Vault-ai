using System;
using System.Collections.Generic;
using System.Globalization;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The look: "declassified dossier meets retro bunker console". Fills <see cref="UiTheme.Classes"/>.
    /// Deep charcoal/teal bunker surfaces, manila paper for reports, hazard yellow for the primary action,
    /// alien green for good news, stamp red for danger and CRT cyan for anything DAVE says.
    ///
    /// Screens should style through classes (see the list in README.md) and only use inline styles for
    /// layout. Inline font sizes must go through <see cref="Fs"/> so the large-text setting applies.
    /// </summary>
    public static class Theme
    {
        // ---- palette (reassigned by Apply; read freely from screens and art callbacks)
        public static Col Bg0, Bg1, Bg2, Bg3, Line, LineSoft;
        public static Col Text, Dim, Faint;
        public static Col Hazard, HazardDark, HazardInk;
        public static Col Good, GoodDark, Bad, BadDark, Cyan, CyanDark, Teal;
        public static Col Paper, PaperDark, PaperLine, Ink, InkDim;
        public static Col Scrim;

        public static float TextScale = 1f;
        public static bool ReducedMotion;
        public static bool ColourAids = true;
        /// <summary>The equipped facility theme (never null): passed to RoomArt and used to tint the accent.</summary>
        public static ThemeDef Facility = MetaData.Theme("default");

        // ---- metrics (logical pixels on the 720-tall canvas)
        public const float Touch = 64f;         // minimum touch target (about 48 dp)
        public const float HudH = 72f;
        public const float RailW = 96f;
        public const float Pad = 16f;
        public const float SheetW = 452f;

        static string appliedKey;

        /// <summary>Font size that honours the large-text setting. Use for every inline size.</summary>
        public static float Fs(float px) { return (float)Math.Round(px * TextScale); }

        public static Col Hex(string css, Col fallback)
        {
            if (string.IsNullOrEmpty(css)) return fallback;
            string s = css[0] == '#' ? css.Substring(1) : css;
            int v;
            if (s.Length == 6 && int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return Col.Hex(v);
            return fallback;
        }

        /// <summary>info | good | bad | warn | dave → accent colour.</summary>
        public static Col Tone(string tone)
        {
            switch (tone)
            {
                case "good": return Good;
                case "bad": return Bad;
                case "warn": return Hazard;
                case "dave": return Cyan;
                default: return Dim;
            }
        }

        /// <summary>Icon that accompanies a tone so that colour is never the only signal.</summary>
        public static string ToneIcon(string tone)
        {
            switch (tone)
            {
                case "good": return "check";
                case "bad": return "cross";
                case "warn": return "warn";
                case "dave": return "dave";
                default: return "info";
            }
        }

        public static Col Rarity(int rarity)
        {
            var c = SpeciesData.RarityColours;
            return Hex(c[Math.Max(0, Math.Min(c.Length - 1, rarity))], Dim);
        }

        public static Col ResColour(string resId)
        {
            var def = RoomData.Res(resId);
            return def != null ? Hex(def.colour, Text) : Text;
        }

        /// <summary>Rebuilds the class table when the settings or the facility theme changed. Cheap to call often.</summary>
        public static void Apply(Settings s, string facilityThemeId)
        {
            var theme = MetaData.Theme(facilityThemeId) ?? MetaData.Theme("default");
            string key = (s != null && s.largeText ? "L" : "n") + (s != null && s.reducedMotion ? "R" : "m") + (s == null || s.colourAids ? "A" : "c") + ":" + theme.id;
            if (key == appliedKey && UiTheme.Classes.Count > 0) return;
            appliedKey = key;
            TextScale = s != null && s.largeText ? 1.2f : 1f;
            ReducedMotion = s != null && s.reducedMotion;
            ColourAids = s == null || s.colourAids;
            Facility = theme;
            BuildPalette(theme);
            BuildClasses();
            UiTheme.Version++;
        }

        static void BuildPalette(ThemeDef t)
        {
            Bg0 = Col.Hex(0x0b1114);
            Bg1 = Col.Hex(0x131d21);
            Bg2 = Col.Hex(0x1b292e);
            Bg3 = Col.Hex(0x26393f);
            Line = Col.Hex(0x3a545b);
            LineSoft = Col.Hex(0x2a3d43);
            Text = Col.Hex(0xeef3ea);
            Dim = Col.Hex(0xa9bdbb);
            Faint = Col.Hex(0x748b8c);
            Teal = Col.Hex(0x2f7f86);
            // The default theme keeps the house hazard yellow; premium themes bring their own trim colour.
            Hazard = t.id == "default" ? Col.Hex(0xf7c325) : Hex(t.trim, Col.Hex(0xf7c325));
            HazardDark = Hazard.Dark(0.42f);
            HazardInk = Col.Hex(0x1d1702);
            Good = Col.Hex(0x86e05c);
            GoodDark = Col.Hex(0x2c5a22);
            Bad = Col.Hex(0xe5533c);
            BadDark = Col.Hex(0x6d2015);
            Cyan = Col.Hex(0x67e8f2);
            CyanDark = Col.Hex(0x0d3940);
            Paper = Col.Hex(0xe9d7a8);
            PaperDark = Col.Hex(0xd4bd84);
            PaperLine = Col.Hex(0xb39b63);
            Ink = Col.Hex(0x2a2217);
            InkDim = Col.Hex(0x6a5a3f);
            Scrim = new Col(0.02f, 0.04f, 0.05f, 0.72f);
        }

        static Style S() { return new Style(); }
        static void C(string name, Style s) { UiTheme.Classes[name] = s; }
        static Style T(FontId f, float px, Col? c = null) { var s = new Style { font = f, size = Fs(px) }; if (c.HasValue) s.col = c.Value; return s; }

        static void BuildClasses()
        {
            UiTheme.Classes.Clear();

            // ---- root & surfaces
            C("root", S().Bg(Bg0).Color(Text).Font(FontId.Body, Fs(19)).Clip());
            C("screen", S().Fill().Bg(Bg1));
            C("fill", S().Fill());
            C("row", S().Row().Al(Align.Center));
            C("grow", S().Grow(1).Shrink(1).Basis(0));
            C("panel", S().Bg(Bg2).Border(2, LineSoft).Radius(12).Pad(16));
            C("panel-raised", S().Bg(Bg3).Border(2, Line).Radius(12).Pad(16));
            C("panel-inset", S().Bg(Bg0).Border(2, LineSoft).Radius(10).Pad(12));
            C("card", S().Bg(Bg2).Border(2, LineSoft).Radius(12).Pad(12));
            C("card-on", S().Bg(Bg3).Border(3, Hazard).Radius(12).Pad(11));
            C("divider", S().H(2).Bg(LineSoft).Margin(0, 10));
            C("hazard-stripe", S().H(8).Bg(Hazard));

            // ---- paper (dossiers, reports)
            C("paper", S().Bg(Paper).Border(2, PaperLine).Radius(4).Pad(20).Color(Ink).Font(FontId.Typewriter, Fs(18)));
            C("paper-tab", S().Bg(PaperDark).Border(2, PaperLine).Radius(4).Pad(12, 4).Color(Ink).Font(FontId.Typewriter, Fs(15)));
            C("paper-rule", S().H(2).Bg(PaperLine).Margin(0, 8));
            C("stamp", S().Border(4, Bad).Radius(6).Pad(12, 2).Color(Bad).Font(FontId.Display, Fs(26)).Rotate(-7).Self(Align.Start).Spacing(2));

            // ---- type
            C("t-cap", T(FontId.Bold, 14, Dim).Spacing(1.2f));
            C("t-sm", T(FontId.Body, 16));
            C("t-body", T(FontId.Body, 19));
            C("t-bold", T(FontId.Bold, 19));
            C("t-num", T(FontId.Bold, 20));
            C("t-h3", T(FontId.Bold, 23));
            C("t-h2", T(FontId.Display, 32).Spacing(1.5f));
            C("t-h1", T(FontId.Display, 48).Spacing(2f));
            C("t-display", T(FontId.Display, 84).Spacing(3f));
            C("t-type", T(FontId.Typewriter, 18));
            C("t-type-sm", T(FontId.Typewriter, 15));
            C("t-term", T(FontId.Terminal, 26, Cyan));
            C("t-term-sm", T(FontId.Terminal, 21, Cyan));
            C("t-wrap", S().WrapText());
            C("t-center", S().Text(TextAlign.Center));
            C("t-right", S().Text(TextAlign.Right));
            C("t-cut", S().Ellipsis());

            C("c-text", S().Color(Text));
            C("c-dim", S().Color(Dim));
            C("c-faint", S().Color(Faint));
            C("c-hazard", S().Color(Hazard));
            C("c-good", S().Color(Good));
            C("c-bad", S().Color(Bad));
            C("c-cyan", S().Color(Cyan));
            C("c-ink", S().Color(Ink));
            C("c-inkdim", S().Color(InkDim));
            C("c-hazardink", S().Color(HazardInk));

            // ---- buttons (every pressable thing is at least Touch tall)
            C("btn", S().Row().Center().Min(Touch, Touch).Pad(20, 8).Radius(12).Font(FontId.Bold, Fs(20)));
            C("btn-primary", S().Bg(Hazard).Color(HazardInk).Border(2, HazardDark));
            C("btn-secondary", S().Bg(Bg3).Color(Text).Border(2, Line));
            C("btn-danger", S().Bg(Bad).Color(Col.White).Border(2, BadDark));
            C("btn-good", S().Bg(Good).Color(Col.Hex(0x10240a)).Border(2, GoodDark));
            C("btn-ghost", S().Color(Text).Border(2, LineSoft));
            C("btn-paper", S().Bg(PaperDark).Color(Ink).Border(2, PaperLine));
            C("btn-wide", S().Self(Align.Stretch));
            C("btn-icon", S().Center().Size(Touch, Touch).Radius(12).Bg(Bg3).Border(2, Line));
            C("btn-icon-ghost", S().Center().Size(Touch, Touch).Radius(12));
            C("btn-row", S().Row().Al(Align.Center).Min(null, Touch).Pad(12, 8).Radius(10).Bg(Bg2).Border(2, LineSoft));
            C("btn-row-on", S().Bg(Bg3).Border(2, Hazard));

            // ---- tabs / segmented
            C("tabs", S().Row().Bg(Bg0).Radius(12).Pad(4).Border(2, LineSoft));
            C("tab", S().Row().Center().Min(Touch, 56).Pad(16, 4).Radius(9).Color(Dim).Font(FontId.Bold, Fs(18)).Grow(1));
            C("tab-on", S().Bg(Hazard).Color(HazardInk));

            // ---- chips, badges, tags
            C("chip", S().Row().Al(Align.Center).Pad(8, 4).Radius(8).Bg(Bg0).Border(2, LineSoft));
            C("badge", S().Center().Min(26, 26).Pad(6, 0).Radius(13).Bg(Bad).Color(Col.White).Font(FontId.Bold, Fs(15)));
            C("badge-good", S().Bg(Good).Color(Col.Hex(0x10240a)));
            C("badge-hazard", S().Bg(Hazard).Color(HazardInk));
            C("badge-cyan", S().Bg(Cyan).Color(Col.Hex(0x04262b)));
            C("tag", S().Row().Al(Align.Center).Pad(8, 2).Radius(6).Border(2, Line).Font(FontId.Bold, Fs(14)).Self(Align.Start));
            C("pip", S().Size(10, 10).Radius(5).Bg(Bg0).Border(2, Line).Margin(2, 0));
            C("pip-on", S().Bg(Hazard).Border(2, Hazard));

            // ---- bars
            C("bar", S().H(18).Radius(9).Bg(Bg0).Border(2, LineSoft).Clip());
            C("bar-fill", S().Abs(0, 0, null, 0).Bg(Good).Radius(7));
            C("bar-label", S().Fill().Center().Font(FontId.Bold, Fs(13)).Color(Text));

            // ---- chrome
            C("hud", S().Row().Al(Align.Center).H(HudH).Bg(Bg0).Pad(8, 4));
            C("hud-edge", S().H(4).Bg(Hazard));
            C("rail", S().W(RailW).Bg(Bg0).Pad(6, 6));
            C("rail-btn", S().Center().H(74).Radius(12).Margin(0, 2).Color(Dim).Font(FontId.Bold, Fs(14)));
            C("rail-on", S().Bg(Bg3).Color(Hazard).Border(2, Hazard));
            C("header", S().Row().Al(Align.Center).H(HudH).Bg(Bg0).Pad(8, 4));

            // ---- overlays
            C("scrim", S().Fill().Bg(Scrim));
            C("scrim-clear", S().Fill());
            C("sheet", S().Abs(null, 0, 0, 0).W(SheetW).Bg(Bg1).Border(0, Line));
            C("sheet-edge", S().Abs(0, 0, null, 0).W(4).Bg(Hazard));
            C("dialog", S().Bg(Bg2).Border(3, Line).Radius(16).Pad(24).Max(760, 640).Min(440, null));
            C("popover", S().Bg(Bg2).Border(3, Line).Radius(14).Pad(16));
            C("toast", S().Row().Al(Align.Center).Bg(Bg3).Border(2, Line).Radius(12).Pad(16, 10).Margin(0, 4).Max(720, null).Self(Align.Center));
            C("toast-good", S().Border(2, Good));
            C("toast-bad", S().Border(2, Bad));
            C("toast-warn", S().Border(2, Hazard));
            C("dave-bubble", S().Row().Bg(Col.Hex(0x061c20)).Border(3, Cyan).Radius(14).Pad(12));
            C("coach", S().Bg(Col.Hex(0x061c20)).Border(3, Cyan).Radius(14));
            C("tut-ring", S().Fill().Border(4, Hazard).Radius(12));
            C("tut-arrow", S().Abs(null, -44, null, null).Self(Align.Center));

            // ---- inputs
            C("input", S().Min(null, Touch).Pad(16, 8).Radius(10).Bg(Bg0).Border(2, Line).Color(Text).Font(FontId.Typewriter, Fs(22)));
        }
    }
}
