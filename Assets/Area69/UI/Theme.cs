using System;
using System.Collections.Generic;
using System.Globalization;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The look: GOVERNMENT SURPLUS APOCALYPSE. A Cold War bunker run on paperwork, narrated by a smug CRT.
    /// Four materials, each with one job, so a screenshot reads as AREA 69 without the logo:
    ///   * STEEL   - enamel-painted bunker plate (charcoal teal). Every surface: panels, cards, headers. Plates are
    ///               bevelled (lit top edge, shadowed bottom edge); wells and tracks are recessed (the reverse).
    ///   * KEYS    - chunky physical console keys with a darker skirt along the bottom: every pressable thing.
    ///               Hazard yellow is reserved for the ONE main action on a screen and for "you are here".
    ///   * MANILA  - typewritten dossiers, rubber stamps and paperclips: reports, forms, results, the share card.
    ///   * PHOSPHOR- DAVE's CRT cyan with scan-lines: anything DAVE says or does.
    /// Status colours carry meaning and nothing else: alien green = good, stamp red = danger, hazard = warning.
    /// The chrome stays muted so the creatures - the only saturated, rounded things in the game - always pop.
    ///
    /// Screens should style through classes (see the list in README.md) and only use inline styles for
    /// layout. Inline font sizes must go through <see cref="Fs"/> so the large-text setting applies.
    /// Design tokens (spacing, radii, motion) live here too: see docs/DESIGN_SYSTEM.md.
    /// </summary>
    public static class Theme
    {
        // ---- palette (reassigned by Apply; read freely from screens and art callbacks)
        public static Col Bg0, Bg1, Bg2, Bg3, Line, LineSoft;
        public static Col Text, Dim, Faint;
        public static Col Hazard, HazardDark, HazardInk, HazardLit, HazardSkirt;
        public static Col Good, GoodDark, Bad, BadDark, Cyan, CyanDark, Teal;
        /// <summary>Danger red for text and status icons: a touch lighter than the Bad fill so small red text keeps AA contrast (4.8:1 on a card).</summary>
        public static Col BadText;
        /// <summary>Danger red as rubber-stamp ink, for red text on manila paper (4.8:1 on Paper).</summary>
        public static Col BadInk;
        public static Col Paper, PaperDark, PaperLine, Ink, InkDim;
        public static Col Scrim;
        /// <summary>Bevel light (the lit top edge of a plate), its softer form (lit lip of a well, plain cards) and
        /// bevel shade (a plate's underside, a well's top rim).</summary>
        public static Col Hi, HiSoft, Lo;

        public static float TextScale = 1f;
        public static bool ReducedMotion;
        public static bool ColourAids = true;
        /// <summary>The equipped facility theme (never null): passed to RoomArt and used to tint the accent.</summary>
        public static ThemeDef Facility = MetaData.Theme("default");

        // ---- spacing scale (multiples of 4) and corner radii: use these instead of loose numbers in new code
        public const float S1 = 4f, S2 = 8f, S3 = 12f, S4 = 16f, S5 = 24f, S6 = 32f;
        public const float RChip = 6f, RCard = 8f, RKey = 10f, RPanel = 10f, RDialog = 14f;
        /// <summary>Height of a keycap's bottom skirt: the part that "sinks" when pressed.</summary>
        public const float Skirt = 5f;
        // ---- motion (seconds): host enter animations are tuned to these
        public const float MotionFast = 0.12f, MotionBase = 0.2f, MotionSlow = 0.35f;

        // ---- metrics (logical pixels on the 720-tall canvas)
        public const float Touch = 64f;         // minimum touch target (about 48 dp)
        public const float HudH = 72f;
        public const float RailW = 96f;
        public const float Pad = 16f;
        public const float SheetW = 452f;

        static string appliedKey;

        /// <summary>Font size that honours the large-text setting. Use for every inline size.</summary>
        public static float Fs(float px) { return (float)Math.Round(px * TextScale); }

        /// <summary>The colour a room category is keyed by (the stripe down a room's name plate): infrastructure
        /// amber, science cyan, military red, quality of life pink.</summary>
        public static Col DeptCol(string cat)
        {
            switch (cat)
            {
                case "science": return Cyan;
                case "military": return Col.Hex(0xe8644e);
                case "life": return Col.Hex(0xd884e0);
                default: return Hazard;
            }
        }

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
                case "bad": return BadText;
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
            // Bunker steel: a cold blue-green charcoal, darkest at the edges of the world (Bg0) and lightest on a
            // raised key (Bg3). Steps are even in lightness so plates stack without muddy mid-tones.
            Bg0 = Col.Hex(0x0a1013);
            Bg1 = Col.Hex(0x111b1f);
            Bg2 = Col.Hex(0x19272c);
            Bg3 = Col.Hex(0x243840);
            Line = Col.Hex(0x3b5760);
            LineSoft = Col.Hex(0x283c43);
            Hi = Col.Hex(0x47666f);
            HiSoft = Col.Hex(0x324a52);
            Lo = Col.Hex(0x060a0c);
            Text = Col.Hex(0xf1f4ec);
            Dim = Col.Hex(0xacc0bd);
            Faint = Col.Hex(0x768d8e);
            Teal = Col.Hex(0x2f7f86);
            // The default theme keeps the house hazard yellow; premium themes bring their own trim colour.
            Hazard = t.id == "default" ? Col.Hex(0xf7c325) : Hex(t.trim, Col.Hex(0xf7c325));
            HazardDark = Hazard.Dark(0.42f);
            HazardLit = Hazard.Light(0.42f);
            HazardSkirt = Hazard.Dark(0.30f);
            HazardInk = Col.Hex(0x1d1702);
            Good = Col.Hex(0x86e05c);
            GoodDark = Col.Hex(0x2c5a22);
            Bad = Col.Hex(0xe5533c);
            BadDark = Col.Hex(0x6d2015);
            BadText = Col.Hex(0xef6450);
            BadInk = Col.Hex(0xa8301f);
            Cyan = Col.Hex(0x67e8f2);
            CyanDark = Col.Hex(0x0d3940);
            Paper = Col.Hex(0xebd9a9);
            PaperDark = Col.Hex(0xd6bf86);
            PaperLine = Col.Hex(0xb39b63);
            Ink = Col.Hex(0x2a2217);
            InkDim = Col.Hex(0x6a5a3f);
            Scrim = new Col(0.015f, 0.03f, 0.04f, 0.78f);
        }

        static Style S() { return new Style(); }
        static void C(string name, Style s) { UiTheme.Classes[name] = s; }
        static Style T(FontId f, float px, Col? c = null) { var s = new Style { font = f, size = Fs(px) }; if (c.HasValue) s.col = c.Value; return s; }

        /// <summary>A steel plate: lit from above (a top-to-bottom gradient), base rim, lit top edge, shadowed bottom edge.</summary>
        static Style Plate(Col bg, Col rim, Col lit, float bottom = 3f)
        {
            return S().Grad(bg.Light(0.06f), bg.Dark(0.12f)).Bevel(lit, rim, Lo, 2, bottom);
        }

        /// <summary>A recessed well (tracks, inputs, tab slots): darkest at the top, dark rim on top, faint light catching the bottom lip.</summary>
        static Style Well(Col bg)
        {
            return S().Grad(bg.Dark(0.3f), bg.Light(0.04f)).Bevel(Lo, LineSoft, HiSoft);
        }

        /// <summary>A console key: a lit face, lit top lip, darker side rims and a thick skirt that reads as depth.</summary>
        static Style Key(Col face, Col lit, Col rim, Col skirt, Col ink)
        {
            return S().Grad(face.Light(0.14f), face.Dark(0.08f)).Color(ink).Bevel(lit, rim, skirt, 2, Skirt);
        }

        static Style ToastTone(Col c)
        {
            var s = S().Border(2, Line).EdgeCols(Hi, Line, Lo, c);
            s.borderL = 6; s.borderB = 3;
            return s;
        }

        static void BuildClasses()
        {
            UiTheme.Classes.Clear();

            // ---- root & surfaces
            C("root", S().Bg(Bg0).Color(Text).Font(FontId.Body, Fs(19)).Clip());
            C("screen", S().Fill().Bg(Bg1));
            C("fill", S().Fill());
            C("row", S().Row().Al(Align.Center));
            C("grow", S().Grow(1).Shrink(1).Basis(0));
            C("panel", Plate(Bg2, LineSoft, HiSoft).Radius(RPanel).Pad(16));
            C("panel-raised", Plate(Bg3, Line, Hi).Radius(RPanel).Pad(16));
            C("panel-inset", Well(Bg0).Radius(RCard).Pad(12));
            C("card", Plate(Bg2, LineSoft, HiSoft).Radius(RCard).Pad(12));
            // selection: a hazard ring replaces the bevel, so the selected card reads instantly in a grid
            C("card-on", S().Grad(Bg3.Light(0.08f), Bg3.Dark(0.1f)).Border(3, Hazard).Radius(RCard).Pad(11));
            // an engraved groove: a shadow line with light catching its lower lip
            C("divider", S().H(3).Bg(Lo).BorderBottom(1, HiSoft).Margin(0, 10));
            C("hazard-stripe", S().H(8).Bg(Hazard));

            // ---- paper (dossiers, reports): manila with a darker bottom edge so the sheet sits on the desk
            C("paper", S().Bg(Paper).Bevel(Paper.Light(0.25f), PaperLine, Col.Hex(0x7d6a40), 2, 4).Radius(3).Pad(20).Color(Ink).Font(FontId.Typewriter, Fs(18)));
            C("paper-tab", S().Bg(PaperDark).Bevel(Paper, PaperLine, PaperLine, 2, 0).Radius(4).Pad(12, 4).Color(Ink).Font(FontId.Typewriter, Fs(15)).Spacing(1f));
            C("paper-rule", S().H(2).Bg(PaperLine).Margin(0, 8));
            C("stamp", S().Border(4, Bad).Radius(6).Pad(12, 2).Color(Bad).Font(FontId.Display, Fs(26)).Rotate(-7).Self(Align.Start).Spacing(2));

            // ---- type: Bangers for shouting, Chakra Petch for reading, Special Elite for paperwork, VT323 for DAVE
            C("t-cap", T(FontId.Bold, 15, Dim).Spacing(1.6f));
            C("t-sm", T(FontId.Body, 17));
            C("t-body", T(FontId.Body, 19));
            C("t-bold", T(FontId.Bold, 19));
            C("t-num", T(FontId.Bold, 20));
            C("t-h3", T(FontId.Bold, 23));
            C("t-h2", T(FontId.Display, 33).Spacing(1.6f));
            C("t-h1", T(FontId.Display, 50).Spacing(2f));
            C("t-display", T(FontId.Display, 84).Spacing(3f));
            C("t-type", T(FontId.Typewriter, 18));
            C("t-type-sm", T(FontId.Typewriter, 16.5f));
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
            C("c-bad", S().Color(BadText));
            C("c-bad-ink", S().Color(BadInk));
            C("c-cyan", S().Color(Cyan));
            C("c-ink", S().Color(Ink));
            C("c-inkdim", S().Color(InkDim));
            C("c-hazardink", S().Color(HazardInk));

            // ---- keys (every pressable thing is at least Touch tall). The skirt is part of the touch target.
            C("btn", S().Row().Center().Min(Touch, Touch).Pad(20, 6, 20, 4).Radius(RKey).Font(FontId.Bold, Fs(20)));
            C("btn-primary", Key(Hazard, HazardLit, HazardDark, HazardSkirt.Dark(0.25f), HazardInk));
            C("btn-secondary", Key(Bg3, Hi, Line, Lo, Text));
            C("btn-danger", Key(Bad, Bad.Light(0.35f), BadDark, BadDark.Dark(0.2f), Col.White));
            C("btn-good", Key(Good, Good.Light(0.45f), GoodDark, GoodDark.Dark(0.15f), Col.Hex(0x10240a)));
            C("btn-ghost", S().Color(Text).Bevel(LineSoft, Line, Line));
            C("btn-paper", Key(PaperDark, Paper.Light(0.2f), PaperLine, Col.Hex(0x8a7546), Ink));
            C("btn-wide", S().Self(Align.Stretch));
            C("btn-icon", Key(Bg3, Hi, Line, Lo, Text).Center().Size(Touch, Touch).Radius(RKey).Pad(0));
            C("btn-icon-ghost", S().Center().Size(Touch, Touch).Radius(RKey));
            C("btn-row", Plate(Bg2, LineSoft, HiSoft).Row().Al(Align.Center).Min(null, Touch).Pad(12, 8).Radius(RCard));
            C("btn-row-on", S().Grad(Bg3.Light(0.08f), Bg3.Dark(0.1f)).Bevel(HazardLit, Hazard, HazardDark, 2, 3));
            // unavailable keys go dark ("unlit") rather than a washed-out version of their colour; the host dims them too
            C("is-off", Key(Bg2, HiSoft, LineSoft, Lo, Faint));
            C("is-off-paper", Key(Paper, Paper.Light(0.3f), PaperLine.Light(0.2f), PaperLine, InkDim));

            // ---- tabs: a recessed slot; the current tab is a lit hazard key sitting in it
            C("tabs", Well(Bg0).Row().Radius(RKey + 2).Pad(4));
            C("tab", S().Row().Center().Min(Touch, 56).Pad(16, 4).Radius(RKey - 2).Color(Dim).Font(FontId.Bold, Fs(18)).Grow(1));
            C("tab-on", Key(Hazard, HazardLit, HazardDark, HazardSkirt.Dark(0.25f), HazardInk).Bevel(HazardLit, HazardDark, HazardSkirt.Dark(0.25f), 2, 4));

            // ---- chips, badges, tags
            C("chip", Well(Bg0).Row().Al(Align.Center).Pad(8, 4).Radius(RChip));
            C("badge", S().Center().Min(26, 26).Pad(6, 0).Radius(13).Grad(Bad.Light(0.16f), Bad.Dark(0.12f)).Color(Col.White).Font(FontId.Bold, Fs(15)).Border(2, Bg0));
            C("badge-good", S().Grad(Good.Light(0.16f), Good.Dark(0.12f)).Color(Col.Hex(0x10240a)));
            C("badge-hazard", S().Grad(Hazard.Light(0.18f), Hazard.Dark(0.1f)).Color(HazardInk));
            C("badge-cyan", S().Grad(Cyan.Light(0.16f), Cyan.Dark(0.12f)).Color(Col.Hex(0x04262b)));
            C("tag", S().Row().Al(Align.Center).Pad(8, 2).Radius(5).Border(2, Line).Font(FontId.Bold, Fs(14)).Spacing(0.8f).Self(Align.Start));
            C("pip", S().Size(10, 10).Radius(5).Bg(Bg0).Border(2, Line).Margin(2, 0));
            C("pip-on", S().Bg(Hazard).Bevel(HazardLit, HazardDark, HazardDark));

            // ---- bars: recessed gauge tracks; the fill is a lit strip
            C("bar", Well(Bg0).H(18).Radius(9).Clip());
            C("bar-fill", S().Abs(0, 0, null, 0).Bg(Good).Radius(7));
            C("bar-label", S().Font(FontId.Bold, Fs(13)).Color(Text));

            // ---- chrome: dark enamel bars with a hazard-striped edge (painted by Kit.HazardEdge)
            C("hud", S().Row().Al(Align.Center).H(HudH).Bg(Bg0).Pad(8, 4));
            C("hud-edge", S().H(4).Bg(Hazard));
            C("rail", S().W(RailW).Bg(Bg0).Pad(6, 6).BorderRight(2, LineSoft));
            C("rail-btn", S().Center().H(74).Radius(RKey).Margin(0, 2).Color(Dim).Font(FontId.Bold, Fs(14)));
            C("rail-on", Plate(Bg3, Hazard, HazardLit.A(0.9f), 2).Color(Hazard));
            C("header", S().Row().Al(Align.Center).H(HudH).Bg(Bg0).Pad(8, 4));

            // ---- overlays
            C("scrim", S().Fill().Bg(Scrim));
            C("scrim-clear", S().Fill());
            C("sheet", S().Abs(null, 0, 0, 0).W(SheetW).Bg(Bg1).Border(0, Line));
            C("sheet-edge", S().Abs(0, 0, null, 0).W(4).Bg(Hazard));
            C("dialog", Plate(Bg2, Line, Hi, 4).Radius(RDialog).Pad(24).Max(760, 640).Min(440, null));
            C("popover", Plate(Bg2, Line, Hi, 4).Radius(RDialog).Pad(16));
            C("toast", Plate(Bg3, Line, Hi, 3).Row().Al(Align.Center).Radius(RKey).Pad(14, 10, 16, 10).Margin(0, 4).Max(720, null).Self(Align.Center));
            // the tone lives in a thick left edge (and the icon), never in colour alone
            C("toast-good", ToastTone(Good));
            C("toast-bad", ToastTone(Bad));
            C("toast-warn", ToastTone(Hazard));
            C("toast-info", ToastTone(Cyan));
            C("dave-bubble", S().Row().Grad(Col.Hex(0x0a2a30), Col.Hex(0x03100f)).Bevel(Cyan, Cyan.Dark(0.25f), CyanDark, 3, 4).Radius(RDialog));
            C("coach", S().Grad(Col.Hex(0x0a2a30), Col.Hex(0x03100f)).Bevel(Cyan, Cyan.Dark(0.25f), CyanDark, 3, 4).Radius(RDialog));
            C("tut-ring", S().Abs(-5, -5, -5, -5).Border(4, Text).Radius(14));
            C("tut-arrow", S().Abs(null, -44, null, null).Self(Align.Center));

            // ---- inputs: a recessed slot with a typewriter face
            var input = Well(Bg0).Min(null, Touch).Pad(16, 8).Radius(RCard).Color(Text).Font(FontId.Typewriter, Fs(22)).Bevel(Lo, Line, HiSoft);
            input.borderT = 3;
            C("input", input);
        }
    }
}
