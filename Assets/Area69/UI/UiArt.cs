using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The UI's single doorway to the art layer for chrome, rooms and staff. Every call goes to the real Art
    /// function first. While an Art function is still an unpainted placeholder (detected once, by probing how many
    /// shapes it emits), a plain stand-in from this file is drawn instead, so screens stay readable and the layout
    /// can be judged. The stand-ins retire themselves the moment real art lands: nothing here needs deleting.
    /// </summary>
    public static class UiArt
    {
        // ------------------------------------------------------------------ probing

        sealed class Probe : IPainterBackend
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

        static readonly Dictionary<string, bool> real = new Dictionary<string, bool>();

        /// <summary>True when the art function behind 'family' paints more than a placeholder's single shape.</summary>
        static bool Real(string family, Action<Painter> sample)
        {
            bool r;
            if (real.TryGetValue(family, out r)) return r;
            var probe = new Probe();
            try { sample(new Painter(probe)); } catch (Exception) { probe.paints = 0; }
            r = probe.paints > 2;
            real[family] = r;
            return r;
        }

        /// <summary>Forget what was probed (tests; hot-reloaded art).</summary>
        public static void Reprobe() { real.Clear(); }

        public static bool LogoIsReal { get { return Real("logo", p => BrandArt.DrawLogo(p, 400, 160, 0)); } }

        static Col Hex(string s, Col fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            try { return Col.Hex(Convert.ToInt32(s.TrimStart('#'), 16)); } catch (Exception) { return fallback; }
        }

        static uint Hash(string s) { uint h = 2166136261; if (s != null) for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619; } return h; }
        static float Rnd(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffffff) / 16777216f; }

        // ------------------------------------------------------------------ icons

        public static void Icon(Painter p, float w, float h, string id, Col c)
        {
            if (Real("icon:" + id, q => IconArt.Draw(q, 24, 24, id, c))) { IconArt.Draw(p, w, h, id, c); return; }
            Glyph(p, w, h, id, c);
        }

        // 24-unit grid. "s" stroke, "f" fill, "c x y r" disc, "o x y r" ring.
        static readonly Dictionary<string, string> glyphs = new Dictionary<string, string>
        {
            { "back", "s M14.5 5L7.5 12L14.5 19" }, { "left", "s M14.5 5L7.5 12L14.5 19" }, { "right", "s M9.5 5L16.5 12L9.5 19" },
            { "up", "s M5 14.5L12 7.5L19 14.5" }, { "down", "s M5 9.5L12 16.5L19 9.5" },
            { "close", "s M6 6L18 18|s M18 6L6 18" }, { "cross", "s M6 6L18 18|s M18 6L6 18" }, { "check", "s M5 12.5L10 17.5L19 7" },
            { "plus", "s M12 5V19|s M5 12H19" }, { "minus", "s M5 12H19" }, { "menu", "c 5 12 2.2|c 12 12 2.2|c 19 12 2.2" },
            { "info", "o 12 12 9|s M12 11V17|c 12 7.4 1.5" }, { "warn", "s M12 3.5L21.5 20H2.5Z|s M12 10V14.5|c 12 17.2 1.3" },
            { "lock", "f M6 11H18V20.5H6Z|s M8.5 11V8C8.5 3.5 15.5 3.5 15.5 8V11" }, { "clock", "o 12 12 9|s M12 7V12L15.5 14" },
            { "skull", "s M12 3.5C7 3.5 4.5 7 4.5 11C4.5 13.5 5.7 15 7 16V19.5H17V16C18.3 15 19.5 13.5 19.5 11C19.5 7 17 3.5 12 3.5Z|c 9 11 1.9|c 15 11 1.9|s M10.5 19.5V17|s M13.5 19.5V17" },
            { "home", "s M3.5 11.5L12 4L20.5 11.5|s M6 10V20H18V10|s M10 20V14.5H14V20" },
            { "build", "s M5 19.5L12.5 12|f M10.5 6.5L15.5 3.5L20.5 8.5L17.5 13.5Z" },
            { "dig", "s M19 5L11 13|f M10.5 10.5L13.5 13.5L8.5 20C6.5 22 2 17.5 4 15.5Z|s M16.5 3.5L20.5 7.5" },
            { "people", "o 12 8 3.6|s M4.5 20C4.5 15.5 8 13 12 13C16 13 19.5 15.5 19.5 20" },
            { "aliens", "s M12 3.5C6 3.5 4 8 4 11C4 16 9 20.5 12 20.5C15 20.5 20 16 20 11C20 8 18 3.5 12 3.5Z|f M6.5 10.5C8.5 10.5 10.5 12 10.5 14.5C8 14.5 6.5 13 6.5 10.5Z|f M17.5 10.5C15.5 10.5 13.5 12 13.5 14.5C16 14.5 17.5 13 17.5 10.5Z" },
            { "dna", "s M7 3C7 9 17 9 17 15C17 18 15.5 20 15 21|s M17 3C17 9 7 9 7 15C7 18 8.5 20 9 21|s M9.5 6H14.5|s M9.5 18H14.5" },
            { "map", "s M3.5 6L9 4L15 6L20.5 4V18L15 20L9 18L3.5 20Z|s M9 4V18|s M15 6V20" },
            { "research", "s M9.5 3.5H14.5|s M10.5 3.5V9L5 18.5C4.3 20 5 20.5 6.5 20.5H17.5C19 20.5 19.7 20 19 18.5L13.5 9V3.5|s M7.5 15H16.5" },
            { "craft", "s M5 19L13.5 10.5|s M13 6C13 3.5 16 2.5 18 3.5L15.5 6L18 8.5L20.5 6C21.5 8 20.5 11 18 11C15 11 13 9 13 6Z" },
            { "robots", "s M6 9H18V19.5H6Z|c 9.5 13 1.6|c 14.5 13 1.6|s M12 9V5.5|c 12 4.2 1.6|s M9.5 16.5H14.5" },
            { "dave", "s M4 5H20V16H4Z|c 12 10.5 2.7|s M8.5 20H15.5|s M12 16V20" },
            { "incident", "s M6 17V11C6 7 8.5 5 12 5C15.5 5 18 7 18 11V17|s M4 17H20|s M12 2.5V5|s M10 20.5H14" },
            { "calendar", "s M4 6H20V20H4Z|s M4 10H20|s M8 3.5V7.5|s M16 3.5V7.5|s M8.5 15L11 17.5L15.5 12.5" },
            { "trophy", "s M7 4H17V9C17 12.5 15 14.5 12 14.5C9 14.5 7 12.5 7 9Z|s M7 6H4C4 9 5 10.5 7.5 11|s M17 6H20C20 9 19 10.5 16.5 11|s M12 14.5V18|s M8 20H16" },
            { "shop", "s M5 8H19L18 20.5H6Z|s M9 8C9 3 15 3 15 8" },
            { "share", "c 6 12 2.5|c 17 6 2.5|c 17 18 2.5|s M8 11L15 7|s M8 13L15 17" },
            { "codex", "s M4 5C7 4 10 4.5 12 6C14 4.5 17 4 20 5V19C17 18 14 18.5 12 20C10 18.5 7 18 4 19Z|s M12 6V20" },
            { "battle", "s M4.5 19.5L8 16|s M6.5 13.5L10.5 17.5|s M8.5 15.5L19.5 4.5V8.5L11 17" },
            { "swap", "s M5 8H18.5L15.5 5|s M19 16H5.5L8.5 19" },
            { "save", "s M5 4H16L20 8V20H5Z|s M8.5 4V9H14.5V4|s M8 20V14H16V20" },
            { "trash", "s M5 7H19|s M9 7V4.5H15V7|s M7 7L8 20.5H16L17 7|s M10.5 11V16.5|s M13.5 11V16.5" },
            { "edit", "s M5 19L6 15L16 5L19 8L9 18Z" }, { "pause", "f M7 5H10.5V19H7Z|f M13.5 5H17V19H13.5Z" }, { "play", "f M7.5 4.5L19 12L7.5 19.5Z" },
            { "gift", "s M4.5 10H19.5V20H4.5Z|s M12 7V20|s M3.5 7H20.5V10H3.5Z|s M12 7C10 3 6 4 8 7|s M12 7C14 3 18 4 16 7" },
            { "ad", "s M3.5 6H20.5V18H3.5Z|f M10 9L15.5 12L10 15Z" },
            { "sound", "f M4 10H7.5L12 6V18L7.5 14H4Z|s M15 9C16.5 10.5 16.5 13.5 15 15|s M17.5 6.5C20.5 9.5 20.5 14.5 17.5 17.5" },
            { "music", "s M9 18V6L19 4V16|c 6.8 18 2.6|c 16.8 16 2.6" }, { "haptic", "s M8.5 4H15.5V20H8.5Z|s M5 9V15|s M19 9V15" },
            { "shield", "s M12 3.5L19.5 6V11.5C19.5 16 16 19 12 20.5C8 19 4.5 16 4.5 11.5V6Z" },
            { "report", "s M6 5H18V20.5H6Z|f M9.5 3.5H14.5V6.5H9.5Z|s M9 11H15|s M9 15H15" },
            { "egg", "s M12 3.5C8 3.5 5.5 10 5.5 14C5.5 18 8.5 20.5 12 20.5C15.5 20.5 18.5 18 18.5 14C18.5 10 16 3.5 12 3.5Z" },
            { "speed", "f M4 5L12 12L4 19Z|f M12 5L20 12L12 19Z" },
            // resources
            { "food", "s M6 6.5C6 4 18 4 18 6.5V17.5C18 20 6 20 6 17.5Z|s M6 6.5C6 9 18 9 18 6.5|s M6 12.5C6 15 18 15 18 12.5" },
            { "materials", "s M4 15H20V20H4Z|s M12 15V20|s M7.5 10H16.5V15H7.5Z|s M10 5.5H14V10H10Z" },
            { "vouchers", "s M3.5 7H20.5V10C19 10 19 14 20.5 14V17H3.5V14C5 14 5 10 3.5 10Z|s M9.5 9V10.5|s M9.5 13.5V15" },
            { "data", "s M5 4H15L19 8V20H5Z|c 9 12 1.1|c 12 12 1.1|c 15 12 1.1|c 9 16 1.1|c 15 16 1.1" },
            { "biomass", "f M7 8C9 4 15 4 17 8C21 10 20 17 16 18.5C13 21 9 20.5 7 18C3 16 3.5 10 7 8Z" },
            { "circuits", "s M7 7H17V17H7Z|s M10 3.5V7|s M14 3.5V7|s M10 17V20.5|s M14 17V20.5|s M3.5 10H7|s M3.5 14H7|s M17 10H20.5|s M17 14H20.5" },
            { "medicine", "f M9.5 4H14.5V9.5H20V14.5H14.5V20H9.5V14.5H4V9.5H9.5Z" },
            { "ammo", "f M9 19V10C9 6.5 11 4.5 12 3C13 4.5 15 6.5 15 10V19Z|s M8 21H16" },
        };

        static readonly Dictionary<string, string> alias = new Dictionary<string, string>
        {
            { "incidents", "incident" }, { "daily", "calendar" }, { "weekly", "calendar" }, { "hardcore", "skull" }, { "lab", "dna" }, { "genetics", "dna" },
            { "trade", "swap" }, { "sword", "battle" }, { "infra", "home" }, { "science", "research" }, { "military", "shield" }, { "building", "build" },
            { "specimens", "aliens" }, { "expeditions", "map" }, { "workshop", "craft" }, { "records", "trophy" }, { "sharecard", "share" }, { "more", "menu" },
        };

        /// <summary>The stand-in glyph set: bold line icons on a 24-unit grid.</summary>
        public static void Glyph(Painter p, float w, float h, string id, Col c)
        {
            float s = Math.Min(w, h) / 24f;
            p.Save();
            p.Translate((w - 24 * s) / 2, (h - 24 * s) / 2);
            p.Scale(s);
            string key = id ?? "";
            string a;
            if (alias.TryGetValue(key, out a)) key = a;
            float lw = 2.5f;
            string g;
            if (glyphs.TryGetValue(key, out g))
            {
                string[] parts = g.Split('|');
                for (int i = 0; i < parts.Length; i++)
                {
                    string part = parts[i];
                    char op = part[0];
                    if (op == 'c' || op == 'o')
                    {
                        string[] n = part.Substring(2).Split(' ');
                        float cx = float.Parse(n[0], System.Globalization.CultureInfo.InvariantCulture), cy = float.Parse(n[1], System.Globalization.CultureInfo.InvariantCulture), r = float.Parse(n[2], System.Globalization.CultureInfo.InvariantCulture);
                        p.CirclePath(cx, cy, r);
                        if (op == 'c') p.Fill(c); else p.Stroke(c, lw);
                    }
                    else
                    {
                        p.D(part.Substring(2));
                        if (op == 'f') { p.Fill(c); p.Stroke(c, 1.2f); } else p.Stroke(c, lw);
                    }
                }
            }
            else if (key == "settings") { p.Begin(); p.AddGear(12, 12, 9.5f, 7f, 8); p.Stroke(c, lw); p.CirclePath(12, 12, 3); p.Stroke(c, lw); }
            else if (key == "star") { p.Begin(); p.AddStar(12, 12.5f, 9.5f, 4.2f, 5); p.Fill(c); p.Stroke(c, 1.2f); }
            else if (key == "heart" || key == "life") { p.Begin(); p.AddHeart(12, 11, 8); p.Fill(c); }
            else if (key == "SPARK" || key == "power") { p.Begin(); p.AddBolt(12, 12, 13, 19); p.Fill(c); p.Stroke(c, 1.2f); }
            else if (key == "water" || key == "MOIST") { p.Begin(); p.AddDrop(12, 15, 6.2f, 12); p.Fill(c); }
            else if (key == "scrap" || key == "STEEL") { p.Begin(); p.AddNgon(12, 12, 9, 6, 0); p.Stroke(c, lw); p.CirclePath(12, 12, 3.2f); p.Stroke(c, lw); }
            else if (key == "RAD") { for (int i = 0; i < 3; i++) { p.Begin(); p.AddSector(12, 12, 10, i * 120 - 30 - 90, i * 120 + 30 - 90); p.Fill(c); } p.Circle(12, 12, 2.2f, c); }
            else if (key == "MIND" || key == "brain") { p.CirclePath(12, 12, 8.5f); p.Stroke(c, lw); p.D("M12 4V20"); p.Stroke(c, lw * 0.7f); p.D("M7.5 9.5C9.5 9.5 9.5 12 12 12 M16.5 14.5C14.5 14.5 14.5 12 12 12"); p.Stroke(c, lw * 0.7f); }
            else if (key == "VOID") { p.CirclePath(12, 12, 8.5f); p.Stroke(c, lw); p.Circle(12, 12, 4, c); }
            else if (key == "FLESH") { p.D("M7 8C9 4 15 4 17 8C21 10 20 17 16 18.5C13 21 9 20.5 7 18C3 16 3.5 10 7 8Z"); p.Stroke(c, lw); p.Circle(10, 11, 1.6f, c); p.Circle(14.5f, 14, 1.2f, c); }
            else if (key == "ADMIN") { p.D("M6 4H18V20H6Z M9 9H15 M9 13H15"); p.Stroke(c, lw); }
            else { p.Begin(); p.AddSparkle(12, 12, 9.5f); p.Fill(c); }
            p.Restore();
        }

        // ------------------------------------------------------------------ DAVE

        public static void Dave(Painter p, float w, float h, string mood, float t)
        {
            if (Real("dave", q => RobotArt.DrawDave(q, 64, 64, "calm", 0))) { RobotArt.DrawDave(p, w, h, mood, t); return; }
            float s = Math.Min(w, h) / 64f;
            p.Save(); p.Translate((w - 64 * s) / 2, (h - 64 * s) / 2); p.Scale(s);
            Col shell = Col.Hex(0x2b3a42), edge = Col.Hex(0x0b1216), glass = Col.Hex(0x06262b);
            Col eye = mood == "alarm" ? Col.Hex(0xff5a4a) : mood == "glitch" ? Col.Hex(0xff5fd2) : mood == "sad" ? Col.Hex(0x7fb7c9) : Col.Hex(0x5fe8e0);
            p.Rect(26, 50, 12, 7, shell, edge, 2); p.Rect(16, 55, 32, 6, shell, edge, 2, 2);
            p.Line(46, 9, 52, 2, edge, 2.5f); p.Circle(52, 2.5f, 2.5f, eye);
            p.Rect(5, 8, 54, 43, shell, edge, 2.5f, 8);
            p.Rect(10, 13, 44, 33, glass, edge, 2, 5);
            float blink = (t % 4.2f) > 4.05f ? 0.15f : 1f;
            float cy = 29.5f, ry = 9 * blink, look = (float)Math.Sin(t * 0.7f) * 2.2f;
            p.Ellipse(32, cy, 11, ry, eye.Dark(0.55f), eye, 2.2f);
            p.Ellipse(32 + look, cy, 4.6f, Math.Min(4.6f, ry * 0.7f), eye);
            if (blink > 0.5f) p.Circle(30 + look, cy - 2, 1.4f, Col.White.A(0.9f));
            if (mood == "smug" || mood == "proud") { p.Rect(18, 15, 28, 8.5f, glass); p.Line(20, 23.5f, 44, 21.5f, eye, 2.4f); }
            else if (mood == "alarm") { p.Line(19, 17, 27, 20, eye, 2.4f); p.Line(45, 17, 37, 20, eye, 2.4f); }
            else if (mood == "sad") { p.Line(19, 21, 27, 18, eye, 2.4f); p.Line(45, 21, 37, 18, eye, 2.4f); }
            else if (mood == "glitch") { p.Rect(10, 24 + (float)Math.Sin(t * 9) * 6, 44, 3, eye.A(0.5f)); p.Rect(10, 38, 30, 2, eye.A(0.35f)); }
            for (float y = 15; y < 45; y += 4) p.Rect(11, y, 42, 1, Col.Black.A(0.16f));
            p.Restore();
        }

        // ------------------------------------------------------------------ rooms and rock

        public static void Room(Painter p, float w, float h, string defId, int level, ThemeDef theme, float t, string state)
        {
            if (Real("room", q => RoomArt.DrawRoom(q, 200, 120, "reactor", 1, theme, 0, "ok"))) { RoomArt.DrawRoom(p, w, h, defId, level, theme, t, state); return; }
            var def = RoomData.Get(defId);
            string cat = def != null ? def.cat : "infra";
            uint seed = Hash(defId) | 1;
            Col wall = Hex(theme.wall, Col.Hex(0x3b4a54)), wallDark = Hex(theme.wallDark, Col.Hex(0x26323a)), trim = Hex(theme.trim, Col.Hex(0xe9b44c)), floor = Hex(theme.floor, Col.Hex(0x1c2429)), light = Hex(theme.light, Col.Hex(0xc8ffb0));
            float hue = cat == "science" ? 165 : cat == "military" ? 8 : cat == "life" ? 300 : 205;
            hue += (Rnd(ref seed) - 0.5f) * 50;
            Col tint = Col.Hsl(hue, 0.45f, 0.42f), prop = Col.Hsl(hue, 0.35f, 0.56f), ink = Col.Hex(0x0c1114);
            wall = Col.Lerp(wall, tint, 0.22f); wallDark = Col.Lerp(wallDark, tint.Dark(0.5f), 0.22f);
            float fl = h - Math.Max(8, h * 0.11f);
            p.Rect(0, 0, w, h, wall);
            p.Rect(0, h * 0.58f, w, fl - h * 0.58f, wallDark);
            for (float x = w / 4; x < w - 4; x += w / 4) p.Rect(x - 1, 0, 2, fl, Col.Black.A(0.14f));
            p.Rect(0, h * 0.58f - 3, w, 3, trim.A(0.55f));
            // ceiling lamp and its pool of light
            p.Poly(light.A(0.10f), w * 0.5f - 10, 7, w * 0.5f + 10, 7, w * 0.5f + w * 0.2f, fl, w * 0.5f - w * 0.2f, fl);
            p.Rect(w * 0.5f - 14, 0, 28, 7, ink); p.Rect(w * 0.5f - 10, 6, 20, 3, light);
            // props: a few silhouettes that say what kind of room this is; more of them with level
            int count = Math.Min(2 + level, (int)(w / 46));
            float step = (w - 24) / Math.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                float x = 12 + step * i + step * 0.5f, ph = (0.30f + Rnd(ref seed) * 0.22f) * h, pw = Math.Min(step * 0.62f, 34);
                Col pc = i % 2 == 0 ? prop : prop.Dark(0.25f);
                if (cat == "science") { p.Rect(x - pw * 0.36f, fl - ph, pw * 0.72f, ph, Col.Hsl(hue, 0.6f, 0.6f, 0.55f), ink, 2, pw * 0.3f); p.Rect(x - pw * 0.45f, fl - 7, pw * 0.9f, 7, pc.Dark(0.3f), ink, 2, 2); p.Circle(x, fl - ph * 0.5f + (float)Math.Sin(t * 1.5f + i) * 3, pw * 0.14f, light.A(0.8f)); }
                else if (cat == "military") { p.Rect(x - pw * 0.4f, fl - ph, pw * 0.8f, ph, pc, ink, 2, 2); p.Line(x, fl - ph + 4, x, fl - 4, ink.A(0.5f), 1.5f); p.Rect(x - pw * 0.25f, fl - ph + 6, pw * 0.5f, 4, trim); }
                else if (cat == "life") { p.Rect(x - pw * 0.5f, fl - ph * 0.5f, pw, 5, pc, ink, 2, 2); p.Rect(x - 2, fl - ph * 0.5f + 5, 4, ph * 0.5f - 5, ink); p.Circle(x, fl - ph * 0.5f - pw * 0.22f, pw * 0.2f, Col.Hsl(hue + 60, 0.6f, 0.6f), ink, 2); }
                else { p.Rect(x - pw * 0.45f, fl - ph, pw * 0.9f, ph, pc, ink, 2, 3); p.Rect(x - pw * 0.28f, fl - ph + 6, pw * 0.56f, ph * 0.3f, ink.A(0.55f), 2); p.Circle(x - pw * 0.15f, fl - ph * 0.3f, 2.4f, light); p.Circle(x + pw * 0.15f, fl - ph * 0.3f, 2.4f, trim); }
            }
            // pipework along the ceiling
            p.Rect(0, 12, w, 5, wallDark.Dark(0.2f)); p.Rect(0, 12, w, 1.5f, Col.White.A(0.10f));
            // floor
            p.Rect(0, fl, w, h - fl, floor); p.Rect(0, fl, w, 2, Col.White.A(0.12f));
            if (state == "damaged") { p.Rect(0, 0, w, h, Col.Hex(0x7a1c12, 0.30f)); p.PolyPath(false, w * 0.2f, 0, w * 0.28f, h * 0.3f, w * 0.22f, h * 0.5f, w * 0.33f, h * 0.8f); p.Stroke(ink, 3); p.PolyPath(false, w * 0.8f, h * 0.2f, w * 0.7f, h * 0.45f, w * 0.76f, h * 0.7f); p.Stroke(ink, 2.5f); }
            else if (state == "building" || state == "upgrading")
            {
                if (state == "building") p.Rect(0, 0, w, h, ink.A(0.55f));
                for (float x = 10; x < w; x += 46) { p.Rect(x, 0, 4, h, Col.Hex(0xc9a25a), ink, 1.5f); }
                p.Rect(0, h * 0.36f, w, 5, Col.Hex(0xc9a25a), ink, 1.5f); p.Rect(0, h * 0.70f, w, 5, Col.Hex(0xc9a25a), ink, 1.5f);
            }
            else if (state == "off") p.Rect(0, 0, w, h, ink.A(0.6f));
        }

        public static void Rock(Painter p, float w, float h, uint seed, string feature, ThemeDef theme, int depth = -1)
        {
            if (Real("rock", q => RoomArt.DrawRock(q, 120, 120, 1, "", theme))) { RoomArt.DrawRock(p, w, h, seed, feature, theme, depth); return; }
            Col rock = Hex(theme.rock, Col.Hex(0x3a2f2a));
            uint s = seed * 2654435761u | 1;
            p.Rect(0, 0, w, h, rock);
            for (int i = 0; i < 3; i++) { float y = h * (0.2f + 0.3f * i) + Rnd(ref s) * 14; p.Begin(); p.MoveTo(0, y); p.CubicTo(w * 0.3f, y - 8, w * 0.6f, y + 10, w, y - 2); p.Stroke(Col.Black.A(0.13f), 5 + Rnd(ref s) * 5); }
            for (int i = 0; i < 9; i++)
            {
                float x = Rnd(ref s) * w, y = Rnd(ref s) * h, r = 3 + Rnd(ref s) * 9;
                p.Ellipse(x, y, r, r * 0.7f, i % 3 == 0 ? rock.Light(0.10f) : rock.Dark(0.22f));
            }
            if (!string.IsNullOrEmpty(feature))
            {
                Col fc = Col.Hsl(Hash(feature) % 360, 0.65f, 0.6f);
                float cx = w * 0.5f, cy = h * 0.52f;
                p.Begin(); p.AddNgon(cx - 12, cy + 6, 11, 5, 10); p.Fill(fc.Dark(0.3f));
                p.Begin(); p.AddNgon(cx + 9, cy - 3, 14, 6, 25); p.Fill(fc);
                p.Begin(); p.AddSparkle(cx + 14, cy - 12, 8); p.Fill(Col.White.A(0.85f));
            }
        }

        public static void Cavity(Painter p, float w, float h, uint seed, ThemeDef theme, int depth = -1)
        {
            if (Real("cavity", q => RoomArt.DrawCavity(q, 120, 120, 1, theme))) { RoomArt.DrawCavity(p, w, h, seed, theme, depth); return; }
            Col rock = Hex(theme.rock, Col.Hex(0x3a2f2a));
            uint s = seed * 2246822519u | 1;
            p.Rect(0, 0, w, h, rock.Dark(0.55f));
            for (int i = 0; i < 5; i++) { float x = Rnd(ref s) * w, y = Rnd(ref s) * h * 0.7f, r = 8 + Rnd(ref s) * 16; p.Ellipse(x, y, r, r * 0.6f, Col.Black.A(0.18f)); }
            Col wood = Col.Hex(0x8a6238), ink = Col.Hex(0x0c1114);
            p.Rect(6, 6, 7, h - 6, wood, ink, 1.5f); p.Rect(w - 13, 6, 7, h - 6, wood, ink, 1.5f); p.Rect(0, 4, w, 8, wood.Light(0.1f), ink, 1.5f);
            p.Rect(0, h - 9, w, 9, rock.Dark(0.25f));
            for (int i = 0; i < 4; i++) { float x = 16 + Rnd(ref s) * (w - 32); p.Ellipse(x, h - 9, 5 + Rnd(ref s) * 6, 3.5f, rock.Light(0.05f)); }
        }

        public static void Lift(Painter p, float w, float h, ThemeDef theme, int depth = -1)
        {
            if (Real("lift", q => RoomArt.DrawLift(q, 120, 120, theme))) { RoomArt.DrawLift(p, w, h, theme, depth); return; }
            Col dark = Hex(theme.wallDark, Col.Hex(0x26323a)).Dark(0.45f), steel = Col.Hex(0x69777f), ink = Col.Hex(0x0c1114), trim = Hex(theme.trim, Col.Hex(0xe9b44c));
            p.Rect(0, 0, w, h, dark);
            float l = w * 0.24f, r = w * 0.76f;
            p.Line(l, 0, r, h * 0.5f, steel.A(0.45f), 3); p.Line(r, 0, l, h * 0.5f, steel.A(0.45f), 3);
            p.Line(l, h * 0.5f, r, h, steel.A(0.45f), 3); p.Line(r, h * 0.5f, l, h, steel.A(0.45f), 3);
            p.Rect(l - 4, 0, 8, h, steel, ink, 1.5f); p.Rect(r - 4, 0, 8, h, steel, ink, 1.5f);
            p.Rect(w * 0.5f - 1.5f, 0, 3, h, ink);
            p.Rect(0, h - 5, w, 5, trim.A(0.5f));
        }

        public static void Surface(Painter p, float w, float h, float dayPhase, float t, bool siege)
        {
            if (Real("surface", q => RoomArt.DrawSurface(q, 600, 110, 0.5f, 0, false))) { RoomArt.DrawSurface(p, w, h, dayPhase, t, siege); return; }
            float day = (float)Math.Max(0, Math.Sin((dayPhase - 0.25f) * Math.PI * 2));          // 0 at night, 1 at noon
            float dusk = 1f - Math.Min(1f, Math.Abs(day - 0.25f) * 4f);
            Col top = Col.Lerp(Col.Hex(0x0d1424), Col.Hex(0x6f8f9a), day), low = Col.Lerp(Col.Lerp(Col.Hex(0x23233a), Col.Hex(0xc9b78c), day), Col.Hex(0xe0803a), dusk * 0.6f);
            if (siege) { top = Col.Lerp(top, Col.Hex(0x4a0f14), 0.7f); low = Col.Lerp(low, Col.Hex(0xc0392b), 0.6f); }
            int bands = 6;
            for (int i = 0; i < bands; i++) p.Rect(0, h * i / bands, w, h / bands + 1, Col.Lerp(top, low, i / (float)(bands - 1)));
            float gy = h * 0.80f;
            // sun or moon
            float sx = w * (0.15f + 0.7f * dayPhase), sy = h * (0.62f - 0.42f * (day > 0 ? day : 0.6f));
            if (day > 0.02f) { p.Circle(sx, sy, h * 0.16f, Col.Hex(0xffe7a3, 0.25f)); p.Circle(sx, sy, h * 0.10f, Col.Hex(0xffe7a3)); }
            else { p.Circle(sx, sy, h * 0.09f, Col.Hex(0xdfe7ee)); p.Circle(sx + h * 0.04f, sy - h * 0.02f, h * 0.08f, top); }
            // ruined skyline
            uint s = 6969;
            Col far = Col.Lerp(top, Col.Hex(0x10141a), 0.55f), near = Col.Hex(0x12151a);
            for (float x = -10; x < w; )
            {
                float bw = 22 + Rnd(ref s) * 46, bh = h * (0.12f + Rnd(ref s) * 0.36f);
                p.PolyPath(true, x, gy, x, gy - bh, x + bw * 0.3f, gy - bh - 6 * Rnd(ref s), x + bw * 0.55f, gy - bh + 8, x + bw, gy - bh * 0.7f, x + bw, gy);
                p.Fill(far);
                x += bw + 6 + Rnd(ref s) * 60;
            }
            // ground and the "disguised" entrance: a garden shed with a satellite dish
            Col ground = Col.Lerp(Col.Hex(0x2a221c), Col.Hex(0x6b5a44), day * 0.7f);
            p.Rect(0, gy, w, h - gy, ground); p.Rect(0, gy, w, 2.5f, Col.Black.A(0.25f));
            for (int i = 0; i < 14; i++) { float x = Rnd(ref s) * w; p.Ellipse(x, gy + 4 + Rnd(ref s) * (h - gy - 6), 5 + Rnd(ref s) * 9, 2.2f, Col.Black.A(0.16f)); }
            float cx = w * 0.5f, sh = h * 0.40f, sw = sh * 1.15f;
            p.Rect(cx - sw / 2, gy - sh, sw, sh, Col.Hex(0x6b7a52), near, 2.5f);
            p.Poly(Col.Hex(0x4c5a3a), near, 2.5f, cx - sw * 0.62f, gy - sh, cx, gy - sh * 1.45f, cx + sw * 0.62f, gy - sh);
            p.Rect(cx - sw * 0.16f, gy - sh * 0.72f, sw * 0.32f, sh * 0.72f, Col.Hex(0x1a2024), near, 2);
            p.Rect(cx - sw * 0.44f, gy - sh * 0.62f, sw * 0.2f, sh * 0.26f, Col.Hex(0xf2c11d), near, 1.5f);
            p.Line(cx + sw * 0.5f, gy - sh * 1.02f, cx + sw * 0.72f, gy - sh * 1.5f, near, 2.5f);
            p.Begin(); p.AddSector(cx + sw * 0.72f, gy - sh * 1.5f, sh * 0.26f, 200, 380); p.Fill(Col.Hex(0xcfd8dd)); p.Stroke(near, 2);
            if (siege) for (int i = 0; i < 5; i++) { float x = w * (0.12f + 0.19f * i), y = h * 0.2f + (float)Math.Sin(t * 1.3f + i) * 5; p.Ellipse(x, y, 16, 5, Col.Hex(0x2a0c10)); p.Ellipse(x, y - 4, 7, 5, Col.Hex(0xff6a5a, 0.9f)); }
        }

        // ------------------------------------------------------------------ staff

        static readonly int[] skins = { 0xf2c9a0, 0xd9a273, 0xb07a4e, 0x8a5a38, 0x6b4428, 0xf6d7bd };
        static readonly int[] hairs = { 0x2a1c14, 0x5a3a1e, 0xc9a25a, 0x8a8f96, 0xb5462e, 0x14181c };

        public static void Human(Painter p, float w, float h, HumanLook look, string classId, float t, bool bust, string mood)
        {
            if (Real("human", q => HumanArt.Draw(q, 60, 90, look ?? new HumanLook(), "", 0, false, "idle"))) { HumanArt.Draw(p, w, h, look, classId, t, bust, mood); return; }
            look = look ?? new HumanLook();
            Col skin = Col.Hex(skins[Math.Abs(look.skin) % skins.Length]), hair = Col.Hex(hairs[Math.Abs(look.hairCol) % hairs.Length]), ink = Col.Hex(0x0c1114);
            Col suit = string.IsNullOrEmpty(classId) ? Col.Hex(0xd98e3f) : Col.Hsl(Hash(classId) % 360, 0.45f, 0.5f);
            float lw = Math.Max(1.5f, Math.Min(w, h) * 0.035f);
            float bob = (float)Math.Sin(t * 2f + look.face) * h * 0.008f;
            if (bust)
            {
                float cx = w / 2, hr = Math.Min(w, h) * 0.27f, hy = h * 0.42f + bob;
                p.Rect(cx - w * 0.40f, h * 0.70f, w * 0.80f, h * 0.5f, suit, ink, lw, w * 0.16f);
                p.Rect(cx - hr * 0.28f, hy + hr * 0.7f, hr * 0.56f, hr * 0.6f, skin.Dark(0.12f), ink, lw);
                p.Circle(cx, hy, hr, skin, ink, lw);
                Hair(p, cx, hy, hr, look, hair, ink, lw);
                Face(p, cx, hy, hr, mood, ink);
            }
            else
            {
                float cx = w / 2, hr = Math.Min(w * 0.30f, h * 0.17f), hy = h * 0.22f + bob, top = hy + hr * 0.85f, bw = hr * 1.9f;
                p.Ellipse(cx, h - 2, bw * 0.6f, 2.5f, Col.Black.A(0.3f));
                p.Rect(cx - bw * 0.36f, h * 0.68f, bw * 0.30f, h * 0.31f, suit.Dark(0.25f), ink, lw, 2); p.Rect(cx + bw * 0.06f, h * 0.68f, bw * 0.30f, h * 0.31f, suit.Dark(0.25f), ink, lw, 2);
                p.Rect(cx - bw / 2, top, bw, h * 0.74f - top, suit, ink, lw, bw * 0.28f);
                p.Rect(cx - bw * 0.5f, top + (h * 0.74f - top) * 0.62f, bw, 3, ink.A(0.5f));
                p.Circle(cx, hy, hr, skin, ink, lw);
                Hair(p, cx, hy, hr, look, hair, ink, lw);
                Face(p, cx, hy, hr, mood, ink);
            }
        }

        static void Hair(Painter p, float cx, float cy, float r, HumanLook look, Col hair, Col ink, float lw)
        {
            int style = Math.Abs(look.hair) % 4;
            if (style == 3) return;                                   // gloriously bald
            p.Begin(); p.AddSector(cx, cy, r * 1.04f, 180 + (style == 1 ? -25 : 0), 360 + (style == 2 ? 25 : 0)); p.Fill(hair); p.Stroke(ink, lw);
        }

        static void Face(Painter p, float cx, float cy, float r, string mood, Col ink)
        {
            float ey = cy + r * 0.12f, ex = r * 0.38f, er = Math.Max(1f, r * 0.11f);
            if (mood == "sleepy") { p.Line(cx - ex - er, ey, cx - ex + er, ey, ink, er); p.Line(cx + ex - er, ey, cx + ex + er, ey, ink, er); }
            else { p.Circle(cx - ex, ey, er, ink); p.Circle(cx + ex, ey, er, ink); }
            float my = cy + r * 0.55f, mw = r * 0.3f, bend = mood == "happy" ? r * 0.16f : (mood == "hurt" || mood == "scared" || mood == "angry") ? -r * 0.14f : 0;
            p.Begin(); p.MoveTo(cx - mw, my); p.QuadTo(cx - mw, my, cx, my + bend * 2, cx + mw, my); p.Stroke(ink, Math.Max(1f, r * 0.09f));
        }
    }
}
