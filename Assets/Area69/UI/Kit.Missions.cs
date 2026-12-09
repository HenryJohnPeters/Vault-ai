using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// Pictures for the outdoors: the wasteland map, its location pins and the battle backdrops. Each one calls the
    /// artist's function in <see cref="MapArt"/> once that paints more than its one-shape placeholder; until then a
    /// stand-in drawn here is used, so the screens look finished either way and switch over by themselves.
    /// </summary>
    public static class MissionArt
    {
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

        public static bool MapIsReal { get { return Real("map", p => MapArt.DrawMap(p, 400, 300, 0)); } }
        public static bool LocationIsReal { get { return Real("loc", p => MapArt.DrawLocation(p, 64, 64, "market", true)); } }
        public static bool BackdropIsReal { get { return Real("backdrop", p => MapArt.DrawBattleBackdrop(p, 400, 225, "patrol", 0)); } }

        /// <summary>Where the stand-in map puts the facility (0..1).</summary>
        public const float HomeX = 0.47f, HomeY = 0.73f;

        static float Rnd(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffffff) / 16777216f; }

        static void Dash(Painter p, float x1, float y1, float x2, float y2, Col c, float width, float dash, float gap)
        {
            float dx = x2 - x1, dy = y2 - y1, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.5f) return;
            dx /= len; dy /= len;
            p.Begin();
            for (float d = 0; d < len; d += dash + gap)
            {
                float e = Math.Min(len, d + dash);
                p.MoveTo(x1 + dx * d, y1 + dy * d); p.LineTo(x1 + dx * e, y1 + dy * e);
            }
            p.Stroke(c, width);
        }

        public static Col FactionColour(string factionId)
        {
            var f = WorldData.Faction(factionId);
            if (f != null) return Theme.Hex(f.colour, Theme.Dim);
            return Col.Hex(0x9bbf6a);     // the wildlife answers to nobody
        }

        public static Col HazardColour(string hazard)
        {
            switch (hazard)
            {
                case "rad": return Col.Hex(0xb6e34a);
                case "tox": return Col.Hex(0xb77be0);
                case "dark": return Col.Hex(0x7d8aa8);
                case "ai": return Col.Hex(0x67e8f2);
                case "open": return Col.Hex(0xf2b84a);
                case "void": return Col.Hex(0xd06ae0);
                default: return Col.Hex(0xa9bdbb);
            }
        }

        // ------------------------------------------------------------------ the map

        public static void Map(Painter p, float w, float h, float t)
        {
            if (MapIsReal) { MapArt.DrawMap(p, w, h, t); return; }
            StandInMap(p, w, h);
        }

        static void StandInMap(Painter p, float w, float h)
        {
            p.Rect(0, 0, w, h, Col.Hex(0x232a22));
            uint s = 0xA69A69u;
            Col[] tones = { Col.Hex(0x2d3526), Col.Hex(0x343123), Col.Hex(0x212b26), Col.Hex(0x2b2a20), Col.Hex(0x283424) };
            for (int i = 0; i < 34; i++)
            {
                float cx = Rnd(ref s) * w, cy = Rnd(ref s) * h, rx = (0.05f + Rnd(ref s) * 0.13f) * w, ry = rx * (0.45f + Rnd(ref s) * 0.5f), rot = Rnd(ref s) * 180f;
                p.Save(); p.Translate(cx, cy); p.Rotate(rot);
                p.Ellipse(0, 0, rx, ry, tones[i % tones.Length].A(0.85f));
                p.Restore();
            }
            // contour scribbles
            for (int i = 0; i < 9; i++)
            {
                float cx = Rnd(ref s) * w, cy = Rnd(ref s) * h, r = (0.04f + Rnd(ref s) * 0.07f) * w;
                p.EllipsePath(cx, cy, r, r * 0.62f); p.Stroke(Col.Hex(0x4a5540).A(0.55f), 1.5f);
                p.EllipsePath(cx + r * 0.08f, cy, r * 0.62f, r * 0.36f); p.Stroke(Col.Hex(0x4a5540).A(0.45f), 1.5f);
            }
            var locs = WorldData.Locations;
            // hazard stains
            for (int i = 0; i < locs.Count; i++)
            {
                if (string.IsNullOrEmpty(locs[i].hazard)) continue;
                Col hc = HazardColour(locs[i].hazard);
                float x = locs[i].x * w, y = locs[i].y * h, r = 0.075f * w;
                p.Ellipse(x, y, r, r * 0.8f, hc.A(0.07f));
                p.EllipsePath(x, y, r, r * 0.8f); p.Stroke(hc.A(0.22f), 1.5f);
            }
            // the river Mud
            p.Begin();
            p.MoveTo(-10, h * 0.53f);
            p.CubicTo(w * 0.10f, h * 0.50f, w * 0.16f, h * 0.47f, w * 0.26f, h * 0.50f);
            p.CubicTo(w * 0.36f, h * 0.53f, w * 0.40f, h * 0.44f, w * 0.50f, h * 0.43f);
            p.CubicTo(w * 0.64f, h * 0.42f, w * 0.70f, h * 0.52f, w * 0.80f, h * 0.49f);
            p.CubicTo(w * 0.90f, h * 0.46f, w * 0.95f, h * 0.44f, w + 10, h * 0.47f);
            p.Stroke(Col.Hex(0x1c3f47), 11f);
            p.Begin();
            p.MoveTo(-10, h * 0.53f);
            p.CubicTo(w * 0.10f, h * 0.50f, w * 0.16f, h * 0.47f, w * 0.26f, h * 0.50f);
            p.CubicTo(w * 0.36f, h * 0.53f, w * 0.40f, h * 0.44f, w * 0.50f, h * 0.43f);
            p.CubicTo(w * 0.64f, h * 0.42f, w * 0.70f, h * 0.52f, w * 0.80f, h * 0.49f);
            p.CubicTo(w * 0.90f, h * 0.46f, w * 0.95f, h * 0.44f, w + 10, h * 0.47f);
            p.Stroke(Col.Hex(0x2f6c78).A(0.7f), 3f);
            // roads: everything hangs off the nearest place one ring closer to home
            float hx = HomeX * w, hy = HomeY * h;
            for (int i = 0; i < locs.Count; i++)
            {
                float x = locs[i].x * w, y = locs[i].y * h, bx = hx, by = hy, best = float.MaxValue;
                if (locs[i].tier > 1)
                    for (int k = 0; k < locs.Count; k++)
                    {
                        if (locs[k].tier >= locs[i].tier) continue;
                        float dx = locs[k].x * w - x, dy = locs[k].y * h - y, d = dx * dx + dy * dy;
                        if (d < best) { best = d; bx = locs[k].x * w; by = locs[k].y * h; }
                    }
                p.Line(x, y, bx, by, Col.Hex(0x14181a).A(0.8f), 7f);
                Dash(p, x, y, bx, by, Col.Hex(0xbfae7a).A(0.55f), 2f, 9f, 8f);
            }
            // grid references
            float cell = h / 6f;
            for (float x = cell; x < w; x += cell) p.Line(x, 0, x, h, Col.Hex(0x67e8f2).A(0.055f), 1f);
            for (float y = cell; y < h; y += cell) p.Line(0, y, w, y, Col.Hex(0x67e8f2).A(0.055f), 1f);
            // range rings around home
            for (int i = 1; i <= 4; i++)
            {
                float r = h * (0.17f + 0.2f * (i - 1));
                p.Begin();
                for (int a = 0; a < 360; a += 8) { p.AddArc(hx, hy, r, a, a + 4); }
                p.Stroke(Col.Hex(0xf7c325).A(0.13f), 1.5f);
            }
            // home: a hatch in a car park
            p.Circle(hx, hy + 3, 21, Col.Black.A(0.4f));
            p.Begin(); p.AddNgon(hx, hy, 20, 6, 0); p.Paint(Col.Hex(0xf7c325), Col.Hex(0x1d1702), 3f);
            p.Begin(); p.AddNgon(hx, hy, 12.5f, 6, 0); p.Fill(Col.Hex(0x1d1702));
            p.Rect(hx - 6, hy - 2, 12, 4, Col.Hex(0xf7c325), 1.5f);
            // vignette
            p.Rect(0, 0, w, 16, Col.Black.A(0.22f)); p.Rect(0, h - 16, w, 16, Col.Black.A(0.22f));
            p.Rect(0, 0, 16, h, Col.Black.A(0.18f)); p.Rect(w - 16, 0, 16, h, Col.Black.A(0.18f));
            // scale bar and north arrow, bottom-right corner
            float sx = w - 150, sy = h - 30;
            p.Line(sx, sy, sx + 100, sy, Col.Hex(0xbfae7a).A(0.8f), 2f);
            p.Line(sx, sy - 5, sx, sy + 5, Col.Hex(0xbfae7a).A(0.8f), 2f); p.Line(sx + 50, sy - 3, sx + 50, sy + 3, Col.Hex(0xbfae7a).A(0.8f), 2f); p.Line(sx + 100, sy - 5, sx + 100, sy + 5, Col.Hex(0xbfae7a).A(0.8f), 2f);
            p.Poly(Col.Hex(0xbfae7a).A(0.85f), w - 26, h - 46, w - 18, h - 20, w - 26, h - 26, w - 34, h - 20);
        }

        // ------------------------------------------------------------------ location pins

        public static string BiomeGlyph(string biome)
        {
            switch (biome)
            {
                case "shop": return "shop"; case "city": return "home"; case "pond": return "water"; case "crash": return "aliens";
                case "forest": return "biomass"; case "hospital": return "medicine"; case "warehouse": return "materials"; case "base": return "shield";
                case "labs": return "research"; case "bunker": return "data"; case "swamp": return "FLESH"; case "cult": return "star";
                case "factory": return "robots"; case "alientown": return "aliens"; case "ruins": return "dig"; case "mothership": return "VOID";
                case "forbidden": return "RAD"; default: return "map";
            }
        }

        public static void Location(Painter p, float w, float h, LocDef loc, bool unlocked)
        {
            if (loc == null) return;
            if (LocationIsReal) { MapArt.DrawLocation(p, w, h, loc.id, unlocked); return; }
            float s = Math.Min(w, h), cx = w / 2, cy = h / 2, r = s * 0.44f;
            Col fc = unlocked ? FactionColour(loc.faction) : Col.Hex(0x66777a);
            p.Circle(cx, cy + s * 0.05f, r, Col.Black.A(0.4f));
            p.Circle(cx, cy, r, unlocked ? Col.Hex(0x0e1619) : Col.Hex(0x1a2124), fc, Math.Max(2.5f, s * 0.075f));
            float g = s * 0.52f;
            p.Save(); p.Translate(cx - g / 2, cy - g / 2);
            UiArt.Glyph(p, g, g, unlocked ? BiomeGlyph(loc.biome) : "lock", unlocked ? Col.Hex(0xeef3ea) : Col.Hex(0x8a9a9c));
            p.Restore();
        }

        // ------------------------------------------------------------------ battle backdrops

        /// <summary>kind: tutorial | breach | patrol | capture | extinction. hazard tints the scene (expedition fights).</summary>
        public static void Backdrop(Painter p, float w, float h, string kind, string hazard, float t)
        {
            if (BackdropIsReal) { MapArt.DrawBattleBackdrop(p, w, h, kind, t); return; }
            switch (kind)
            {
                case "tutorial": case "breach": Corridor(p, w, h); break;
                case "capture": Wasteland(p, w, h); break;
                case "extinction": Siege(p, w, h); break;
                default: CarPark(p, w, h); break;
            }
            if (!string.IsNullOrEmpty(hazard)) p.Rect(0, 0, w, h, (hazard == "dark" ? Col.Black : HazardColour(hazard)).A(hazard == "dark" ? 0.3f : 0.07f));
            // the middle of the field
            Dash(p, w / 2, h * 0.60f, w / 2, h, Col.White.A(0.07f), 3f, 14f, 12f);
        }

        static void Floor(Painter p, float w, float h, float horizon, Col near, Col far, Col line)
        {
            p.Rect(0, horizon, w, h - horizon, far);
            p.Rect(0, horizon + (h - horizon) * 0.35f, w, (h - horizon) * 0.65f, near);
            // perspective lines
            for (int i = -6; i <= 6; i++) p.Line(w / 2 + i * w * 0.045f, horizon, w / 2 + i * w * 0.2f, h, line, 2f);
            float y = horizon; float step = (h - horizon) * 0.07f;
            for (int i = 0; i < 7; i++) { y += step; step *= 1.45f; if (y > h) break; p.Line(0, y, w, y, line, 2f); }
        }

        static void Corridor(Painter p, float w, float h)
        {
            float hz = h * 0.58f;
            p.Rect(0, 0, w, hz, Col.Hex(0x1b2b31));
            p.Rect(0, 0, w, h * 0.09f, Col.Hex(0x121c20));
            for (float x = w * 0.04f; x < w; x += w * 0.16f)
            {
                p.Rect(x, h * 0.13f, w * 0.14f, hz - h * 0.2f, Col.Hex(0x20333a), Col.Hex(0x142227), 2f, 4f);
                p.Circle(x + 9, h * 0.13f + 9, 2.5f, Col.Hex(0x3a545b)); p.Circle(x + w * 0.14f - 9, h * 0.13f + 9, 2.5f, Col.Hex(0x3a545b));
            }
            // pipes
            p.Rect(0, h * 0.10f, w, 12, Col.Hex(0x35505a)); p.Rect(0, h * 0.10f + 3, w, 3, Col.Hex(0x4f7480));
            p.Rect(0, h * 0.135f, w, 7, Col.Hex(0x6d3a2a));
            for (float x = w * 0.09f; x < w; x += w * 0.21f) p.Rect(x, h * 0.093f, 10, 34, Col.Hex(0x16252a), 2f);
            // the vent it came out of
            float vx = w * 0.5f - 70, vy = h * 0.2f;
            p.Rect(vx, vy, 140, 76, Col.Hex(0x0a1114), Col.Hex(0x3a545b), 3f, 6f);
            for (int i = 0; i < 5; i++) p.Rect(vx + 10, vy + 10 + i * 12, 120, 5, Col.Hex(0x2a3d43), 2f);
            p.Circle(vx + 44, vy + 40, 4, Col.Hex(0x86e05c)); p.Circle(vx + 62, vy + 40, 4, Col.Hex(0x86e05c));
            // hazard skirting
            p.Save(); p.Translate(0, hz - 14); UiDraw.Stripes(p, w, 14, Col.Hex(0xf7c325).Dark(0.25f), Col.Hex(0x1d1702)); p.Restore();
            // strip lights
            for (float x = w * 0.12f; x < w; x += w * 0.25f) { p.Rect(x, h * 0.045f, w * 0.1f, 8, Col.Hex(0xcfeee8), 4f); p.Poly(Col.Hex(0xcfeee8).A(0.035f), x, h * 0.055f, x + w * 0.1f, h * 0.055f, x + w * 0.18f, hz, x - w * 0.08f, hz); }
            Floor(p, w, h, hz, Col.Hex(0x10181b), Col.Hex(0x152024), Col.Hex(0x22343a).A(0.7f));
        }

        static void Skyline(Painter p, float w, float baseY, float maxH, Col c, uint seed, bool broken)
        {
            uint s = seed;
            float x = -10;
            while (x < w)
            {
                float bw = 26 + Rnd(ref s) * 60, bh = maxH * (0.25f + Rnd(ref s) * 0.75f);
                p.Rect(x, baseY - bh, bw, bh + 2, c);
                if (broken && Rnd(ref s) > 0.45f) p.Poly(c, x, baseY - bh, x + bw * 0.3f, baseY - bh - 12, x + bw * 0.45f, baseY - bh);
                x += bw + Rnd(ref s) * 14;
            }
        }

        static void CarPark(Painter p, float w, float h)
        {
            float hz = h * 0.56f;
            p.Rect(0, 0, w, hz, Col.Hex(0x2a2238));
            p.Rect(0, hz * 0.38f, w, hz * 0.62f, Col.Hex(0x4a2f3d));
            p.Rect(0, hz * 0.66f, w, hz * 0.34f, Col.Hex(0x7a4638));
            p.Rect(0, hz * 0.86f, w, hz * 0.14f, Col.Hex(0xb06a3c));
            p.Circle(w * 0.68f, hz * 0.9f, h * 0.085f, Col.Hex(0xf2b84a));
            p.Rect(0, hz * 0.52f, w, 5, Col.Hex(0x2a2238).A(0.35f)); p.Rect(w * 0.2f, hz * 0.3f, w * 0.35f, 6, Col.Hex(0x4a2f3d).A(0.6f));
            Skyline(p, w, hz, h * 0.2f, Col.Hex(0x2a1f2a), 0xC0FFEEu, true);
            Skyline(p, w, hz, h * 0.11f, Col.Hex(0x1a1519), 0xBEEFu, false);
            Floor(p, w, h, hz, Col.Hex(0x1a1d20), Col.Hex(0x23262a), Col.Hex(0xd8d2b8).A(0.13f));
            // lamp posts and the lift head
            for (int i = 0; i < 3; i++) { float x = w * (0.3f + i * 0.27f); p.Rect(x, hz - h * 0.17f, 5, h * 0.17f, Col.Hex(0x121416)); p.Rect(x - 16, hz - h * 0.17f, 22, 5, Col.Hex(0x121416)); }
            p.Rect(w * 0.02f, hz - h * 0.12f, w * 0.1f, h * 0.12f, Col.Hex(0x1c2a30), Col.Hex(0x0c1114), 3f, 4f);
            p.Save(); p.Translate(w * 0.02f, hz - h * 0.03f); UiDraw.Stripes(p, w * 0.1f, 10, Col.Hex(0xf7c325).Dark(0.2f), Col.Hex(0x1d1702)); p.Restore();
        }

        static void Wasteland(Painter p, float w, float h)
        {
            float hz = h * 0.56f;
            p.Rect(0, 0, w, hz, Col.Hex(0x2c3f42));
            p.Rect(0, hz * 0.45f, w, hz * 0.55f, Col.Hex(0x47594f));
            p.Rect(0, hz * 0.78f, w, hz * 0.22f, Col.Hex(0x6d7458));
            p.Ellipse(w * 0.2f, hz * 0.3f, w * 0.12f, 12, Col.Hex(0x47594f).A(0.7f)); p.Ellipse(w * 0.72f, hz * 0.22f, w * 0.16f, 14, Col.Hex(0x47594f).A(0.7f));
            // hills
            p.Ellipse(w * 0.18f, hz + 20, w * 0.28f, h * 0.14f, Col.Hex(0x35402f));
            p.Ellipse(w * 0.8f, hz + 26, w * 0.34f, h * 0.17f, Col.Hex(0x2d382b));
            p.Ellipse(w * 0.5f, hz + 30, w * 0.3f, h * 0.09f, Col.Hex(0x3b4432));
            // dead trees and a pylon
            uint s = 0x7E57u;
            for (int i = 0; i < 6; i++)
            {
                float x = w * (0.06f + Rnd(ref s) * 0.88f), th = h * (0.08f + Rnd(ref s) * 0.09f);
                Col c = Col.Hex(0x1b211c);
                p.Line(x, hz + 4, x, hz - th, c, 4f);
                p.Line(x, hz - th * 0.6f, x - th * 0.3f, hz - th * 0.9f, c, 3f); p.Line(x, hz - th * 0.75f, x + th * 0.28f, hz - th * 1.05f, c, 3f);
            }
            Floor(p, w, h, hz, Col.Hex(0x25261c), Col.Hex(0x2f3023), Col.Hex(0x4a4a34).A(0.35f));
            for (int i = 0; i < 9; i++) { float x = Rnd(ref s) * w, y = hz + (h - hz) * (0.1f + Rnd(ref s) * 0.85f), r = 6 + Rnd(ref s) * 12; p.Ellipse(x, y, r, r * 0.55f, Col.Hex(0x3d3d2c)); p.Ellipse(x - r * 0.2f, y - r * 0.15f, r * 0.5f, r * 0.25f, Col.Hex(0x55553d)); }
        }

        static void Siege(Painter p, float w, float h)
        {
            float hz = h * 0.56f;
            p.Rect(0, 0, w, hz, Col.Hex(0x170c14));
            p.Rect(0, hz * 0.42f, w, hz * 0.58f, Col.Hex(0x34111a));
            p.Rect(0, hz * 0.72f, w, hz * 0.28f, Col.Hex(0x6a1e1b));
            p.Rect(0, hz * 0.9f, w, hz * 0.1f, Col.Hex(0xa8431f));
            // searchlights from the defenders' side
            p.Poly(Col.Hex(0xfff2c0).A(0.06f), w * 0.08f, hz, w * 0.3f, 0, w * 0.42f, 0);
            p.Poly(Col.Hex(0xfff2c0).A(0.05f), w * 0.16f, hz, w * 0.02f, 0, w * 0.12f, 0);
            // smoke
            uint s = 0x51E6Eu;
            for (int i = 0; i < 5; i++)
            {
                float x = w * (0.45f + Rnd(ref s) * 0.5f);
                for (int k = 0; k < 5; k++) p.Ellipse(x + k * 9, hz - 20 - k * 30, 20 + k * 7, 14 + k * 5, Col.Hex(0x0d0a0e).A(0.5f - k * 0.07f));
            }
            Skyline(p, w, hz, h * 0.16f, Col.Hex(0x12090d), 0xDEADu, true);
            Floor(p, w, h, hz, Col.Hex(0x131012), Col.Hex(0x1c1517), Col.Hex(0xa8431f).A(0.16f));
            // sandbags on our side of the line
            for (int i = 0; i < 7; i++) { float x = w * 0.04f + i * 34, y = hz + 14; p.Ellipse(x, y, 19, 9, Col.Hex(0x4f4a36), Col.Hex(0x1a170f), 2f); }
            for (int i = 0; i < 6; i++) { float x = w * 0.04f + 17 + i * 34, y = hz + 2; p.Ellipse(x, y, 19, 9, Col.Hex(0x5a5540), Col.Hex(0x1a170f), 2f); }
        }

        // ------------------------------------------------------------------ small drawings

        /// <summary>A defence structure, drawn as a stencil plate with its own silhouette.</summary>
        public static void Structure(Painter p, float w, float h, string id)
        {
            float s = Math.Min(w, h) / 64f;
            p.Save(); p.Translate((w - 64 * s) / 2, h - 64 * s); p.Scale(s);
            Col body = Col.Hex(0x5b6770), dark = Col.Hex(0x1a2226), lite = Col.Hex(0x9aa7b0), hz = Col.Hex(0xf7c325), glow = Col.Hex(0x67e8f2);
            p.Ellipse(32, 60, 26, 4, Col.Black.A(0.35f));
            switch (id)
            {
                case "turret":
                    p.Poly(body, dark, 2.5f, 16, 60, 22, 40, 42, 40, 48, 60);
                    p.Rect(18, 24, 28, 18, lite, dark, 2.5f, 5);
                    p.Rect(44, 28, 18, 5, dark, 2); p.Rect(44, 35, 18, 5, dark, 2);
                    p.Circle(27, 33, 3.5f, hz);
                    break;
                case "laser":
                    p.Rect(8, 14, 10, 46, body, dark, 2.5f, 3); p.Rect(46, 14, 10, 46, body, dark, 2.5f, 3);
                    for (int i = 0; i < 4; i++) p.Line(18, 22 + i * 10, 46, 22 + i * 10, Col.Hex(0xff5a4a), 2.5f);
                    p.Circle(13, 12, 4, Col.Hex(0xff5a4a)); p.Circle(51, 12, 4, Col.Hex(0xff5a4a));
                    break;
                case "barricade":
                    p.Rect(6, 34, 52, 26, body, dark, 2.5f, 3);
                    p.Save(); p.Translate(8, 40); UiDraw.Stripes(p, 48, 10, hz, dark); p.Restore();
                    p.Poly(lite, dark, 2f, 10, 34, 14, 22, 20, 34); p.Poly(lite, dark, 2f, 26, 34, 32, 20, 38, 34); p.Poly(lite, dark, 2f, 44, 34, 50, 22, 54, 34);
                    break;
                case "shield":
                    p.Poly(body, dark, 2.5f, 20, 60, 24, 44, 40, 44, 44, 60);
                    p.Begin(); p.AddArc(32, 40, 24, 180, 360); p.Stroke(glow, 3f);
                    p.Begin(); p.AddArc(32, 40, 16, 180, 360); p.Stroke(glow.A(0.6f), 2.5f);
                    p.Circle(32, 40, 5, glow);
                    break;
                case "ecm":
                    p.Rect(29, 26, 6, 34, body, dark, 2f, 2);
                    p.Poly(lite, dark, 2.5f, 12, 12, 52, 12, 42, 28, 22, 28);
                    p.Line(32, 12, 32, 4, dark, 3f); p.Circle(32, 4, 3, glow);
                    break;
                case "dronebay":
                    p.Rect(10, 40, 44, 20, body, dark, 2.5f, 4);
                    p.Rect(16, 46, 32, 4, dark, 2);
                    p.Ellipse(32, 22, 12, 6, lite, dark, 2.5f); p.Line(16, 16, 28, 20, dark, 2.5f); p.Line(48, 16, 36, 20, dark, 2.5f);
                    p.Circle(32, 23, 2.5f, Col.Hex(0xff5a4a));
                    break;
                case "traps":
                    p.Rect(6, 52, 52, 8, body, dark, 2.5f, 2);
                    for (int i = 0; i < 6; i++) p.Poly(lite, dark, 2f, 8 + i * 8.4f, 52, 12 + i * 8.4f, 34, 16 + i * 8.4f, 52);
                    break;
                default:   // guard post
                    p.Rect(14, 30, 36, 30, body, dark, 2.5f, 3);
                    p.Poly(lite, dark, 2.5f, 8, 30, 32, 14, 56, 30);
                    p.Rect(22, 38, 20, 9, dark, 2); p.Rect(24, 40, 16, 5, hz.A(0.85f), 1);
                    break;
            }
            p.Restore();
        }

        /// <summary>Target reticle: four brackets and a centre dot.</summary>
        public static void Reticle(Painter p, float w, float h, Col c)
        {
            UiDraw.Corners(p, w, h, c, 3, Math.Min(w, h) * 0.2f, 4f);
        }
    }

    /// <summary>Kit widgets for expeditions and battles: fighters, health, statuses, intel, radio chatter.</summary>
    public static partial class Kit
    {
        // ------------------------------------------------------------------ words for the engine's vocabulary

        /// <summary>Three-letter code for a status, so the chips stay narrow and never rely on a glyph the font lacks.</summary>
        public static string StatusCode(string id)
        {
            switch (id)
            {
                case "poison": return "PSN"; case "rad": return "RAD"; case "bleed": return "BLD"; case "burn": return "FIRE"; case "shock": return "STUN";
                case "disrupt": return "JAM"; case "pin": return "PIN"; case "tangle": return "TAPE"; case "fear": return "FEAR"; case "mark": return "MARK";
                case "slow": return "SLOW"; case "charm": return "DAFT"; case "bored": return "BORE"; case "shield": return "SHLD"; case "regen": return "RGN";
                case "guard": return "BRCE"; case "taunt": return "TNT"; case "haste": return "FAST"; case "rage": return "RAGE"; case "cloak": return "HIDE";
                case "summoned": return "TEMP"; default: return (id ?? "?").ToUpperInvariant();
            }
        }

        public static string StatusName(string id) { var d = AbilityData.Status(id); return d != null ? d.name : Fmt.Cap(id ?? ""); }

        public static string RowName(int row) { return row == 0 ? "Front row" : "Back row"; }

        public static string AbilityTypeIcon(AbilityDef a)
        {
            switch (a != null ? a.type : "")
            {
                case "heal": return "medicine"; case "shield": return "shield"; case "buff": return "up"; case "debuff": return "down"; case "summon": return "plus";
                default: return a != null && a.reach == "ranged" ? "ammo" : "battle";
            }
        }

        /// <summary>Who an ability lands on, in four words or fewer.</summary>
        public static string AbilityTargetWord(AbilityDef a)
        {
            if (a == null) return "";
            bool friendly = a.type == "heal" || a.type == "shield" || a.type == "buff" || a.type == "summon";
            switch (a.target)
            {
                case "self": return "Self";
                case "ally": return "One ally";
                case "allies": return "All allies";
                case "everyone": return "Everyone else";
                case "all": return friendly ? "All allies" : "All enemies";
                case "row": return "A whole row";
                default: return friendly ? "One ally" : (a.reach == "melee" ? "One enemy, front first" : "Any one enemy");
            }
        }

        // ------------------------------------------------------------------ fighters

        /// <summary>Round element badge: the element's own glyph (shape) in its own colour, on a dark disc.</summary>
        public static VNode ElementBadge(string element, float size = 26)
        {
            return V.Box(null, Icon(element, size * 0.68f, ElementColour(element))).St(S().Size(size, size).Center().Radius(size / 2).Bg(Theme.Bg0).Border(2, ElementColour(element)));
        }

        /// <summary>The picture of anything that can stand on a battlefield. wildLook = the genome a wild specimen will have if caught.</summary>
        public static VNode FighterPic(Game g, Fighter f, Genome wildLook, float w, float h, bool animated = false)
        {
            if (f == null) return V.Gap(w, h);
            if (f.refId != "" && g.UnitExists(f.refId)) return Portrait(g, f.refId, w, h, false, animated);
            if (f.structure)
            {
                string sid = f.defId;
                return V.Art((p, ww, hh, t) => MissionArt.Structure(p, ww, hh, sid), "struct:" + sid, w, h);
            }
            var en = WorldData.Enemy(f.defId);
            if (en != null) { var a = EnemyPortrait(en, w, h); a.animated = animated && !Theme.ReducedMotion; return a; }
            var sp = SpeciesData.Get(f.defId);
            if (sp != null) return Creature(wildLook ?? TypicalGenome(sp), sp.id, w, h, f.side == 1 ? "angry" : "idle", animated);
            if (ItemData.Robot(f.defId) != null || f.defId == "secdrone")
            {
                string model = f.defId; uint seed = (uint)(f.idx * 7919 + 13);
                return V.Art((p, ww, hh, t) => RobotArt.Draw(p, ww, hh, model, seed, t, false), "sumro:" + model + ":" + seed, w, h);
            }
            return Icon(f.kind == "robot" ? "robots" : f.kind == "alien" ? "aliens" : "people", Math.Min(w, h) * 0.8f, Theme.Dim).St(S().Size(w, h));
        }

        /// <summary>Health bar with the figures on it; green, amber or red by what is left (and the figures say the same).</summary>
        public static VNode HpBar(float hp, float max, float height = 16)
        {
            float f = max <= 0 ? 0 : Math.Max(0f, Math.Min(1f, hp / max));
            Col c = f > 0.5f ? Theme.Good : f > 0.25f ? Theme.Hazard : Theme.Bad;
            return Bar(f, c, Math.Max(0, (int)Math.Ceiling(hp)) + " / " + (int)Math.Ceiling(max), height);
        }

        /// <summary>One status as a chip: up or down arrow (good or bad), its code and the turns left.</summary>
        public static VNode StatusChip(StatusInst s)
        {
            var d = AbilityData.Status(s.id);
            bool bad = d != null && d.bad;
            Col c = bad ? Theme.Bad : s.id == "summoned" ? Theme.Dim : Theme.Good;
            return V.Row(null,
                Icon(bad ? "down" : "up", 11, c).St(S().Margin(0, 0, 2, 0)),
                V.Text(StatusCode(s.id) + (s.turns > 0 && s.turns < 9 ? " " + s.turns : ""), null).St(S().Font(FontId.Bold, Theme.Fs(11.5f)).Color(c)))
                .St(S().Al(Align.Center).Pad(4, 1).Radius(5).Bg(Theme.Bg0.A(0.92f)).Border(1.5f, c).Margin(0, 0, 3, 0));
        }

        /// <summary>A row of overlapping mugshots for a squad.</summary>
        public static VNode SquadFaces(Game g, List<string> refs, float size = 40, int max = 5)
        {
            var row = V.Row("row");
            int shown = 0;
            for (int i = 0; refs != null && i < refs.Count && shown < max; i++)
            {
                if (!g.UnitExists(refs[i])) continue;
                row.Add(V.Box(null, V.Box(null, Portrait(g, refs[i], size - 4, size - 4)).St(S().Fill().J(Justify.End).Al(Align.Center)))
                    .Key("f." + refs[i]).St(S().Size(size, size).Radius(size / 2).Bg(Theme.Bg0).Border(2, Theme.Line).Clip().Margin(shown == 0 ? 0 : -8, 0, 0, 0)));
                shown++;
            }
            if (refs != null && refs.Count > shown && shown > 0) row.Add(V.Text("+" + (refs.Count - shown), "t-cap").St(S().Margin(6, 0, 0, 0)));
            return row;
        }

        /// <summary>An opponent on an intelligence sheet: picture, name, element. unknown = not yet met (a silhouette and a shrug).</summary>
        public static VNode EnemyCard(EnemyDef e, int level, float width = 104, bool onPaper = false, int count = 1)
        {
            if (e == null) return null;
            var pic = V.Box(null,
                V.Box(null, EnemyPortrait(e, width - 16, 64)).St(S().Fill().J(Justify.End).Al(Align.Center)),
                V.Box(null, ElementBadge(e.element, 24)).St(S().Abs(null, 2, 2, null)),
                count > 1 ? V.Text("×" + count, "badge badge-hazard").St(S().Abs(2, 2, null, null)) : null,
                e.boss ? V.Text("BOSS", null).St(S().Abs(0, null, 0, 0).Bg(Theme.Bad).Color(Col.White).Font(FontId.Bold, Theme.Fs(11)).Text(TextAlign.Center)) : null)
                .St(S().H(70).Bg(Theme.Bg0).Radius(6).Clip().Border(2, onPaper ? Theme.PaperLine : Theme.LineSoft));
            return V.Box(null,
                pic,
                V.Text(e.name, (onPaper ? "c-ink" : "c-text") + " t-center t-wrap").St(S().Font(FontId.Bold, Theme.Fs(13.5f)).Margin(0, 3, 0, 0)),
                level > 0 ? V.Text("Level " + level, (onPaper ? "c-inkdim" : "c-dim") + " t-center").St(S().Font(FontId.Body, Theme.Fs(12.5f))) : null)
                .St(S().W(width).Margin(0, 0, 8, 8));
        }

        /// <summary>Two forces weighed against each other: a bar split in proportion, with both figures written out.</summary>
        public static VNode PowerScale(string leftLabel, float left, string rightLabel, float right)
        {
            float total = Math.Max(1f, left + right);
            float f = Math.Max(0.04f, Math.Min(0.96f, left / total));
            bool ahead = left >= right;
            var bar = V.Row(null,
                V.Box(null).St(S().Grow(f).Basis(0).Bg(ahead ? Theme.Good : Theme.Hazard)),
                V.Box(null).St(S().W(3).Bg(Theme.Bg0)),
                V.Box(null).St(S().Grow(1f - f).Basis(0).Bg(Theme.Bad))).St(S().H(12).Radius(6).Clip().Border(2, Theme.LineSoft));
            return V.Box(null,
                V.Row("row",
                    V.Text(leftLabel + " " + Fmt.Num(left), "t-bold").St(S().Color(ahead ? Theme.Good : Theme.Hazard)),
                    V.Spacer(),
                    V.Text(Fmt.Num(right) + " " + rightLabel, "t-bold c-bad")),
                bar.St(S().Margin(0, 3, 0, 0)));
        }

        /// <summary>One line off the radio: typewriter text with a prompt mark. onPaper = ink instead of phosphor.</summary>
        public static VNode RadioLine(string text, bool onPaper = false, string key = null)
        {
            var row = V.Row(null,
                V.Text(">", onPaper ? "t-type c-inkdim" : "t-type c-cyan").St(S().Margin(0, 0, 8, 0)),
                V.Text(text ?? "", (onPaper ? "t-type c-ink" : "t-type c-text") + " t-wrap").St(S().Grow(1).Shrink(1).Basis(0))).St(S().Al(Align.Start).Margin(0, 3));
            if (key != null) row.Key(key);
            return row;
        }

        /// <summary>A labelled figure for a dark read-out strip ("THREAT / Level 4").</summary>
        public static VNode ReadOut(string caption, string value, Col? colour = null, string icon = null)
        {
            return V.Box(null,
                V.Text(caption.ToUpperInvariant(), "t-cap").St(S().Font(FontId.Bold, Theme.Fs(12.5f))),
                V.Row("row",
                    icon != null ? Icon(icon, 20, colour ?? Theme.Text).St(S().Margin(0, 0, 6, 0)) : null,
                    V.Text(value, "t-h3 t-cut").St(S().Color(colour ?? Theme.Text).Shrink(1)))).St(S().Margin(0, 0, 18, 0).Shrink(1));
        }

        /// <summary>
        /// Kit.ListRow gives its title a fixed 22 px line, which large text overflows into the subtitle.
        /// This lets the title line follow the text scale for the rows that need it.
        /// </summary>
        public static VNode RowTitleFit(VNode listRow)
        {
            if (Theme.TextScale <= 1.05f || listRow == null || listRow.kids == null) return listRow;
            for (int i = 0; i < listRow.kids.Count; i++)
            {
                var k = listRow.kids[i];
                if (k == null || k.kind != NodeKind.Box || k.kids == null || k.kids.Count < 2 || k.kids[0].kind != NodeKind.Text) continue;
                k.kids[0].St(S().Basis(Theme.Fs(22) + 2));
                break;
            }
            return listRow;
        }


        public static VNode Plate(string text, Col? colour = null, float px = 13)
        {
            return V.Text(text, "t-center t-wrap").St(S().Font(FontId.Bold, Theme.Fs(px)).Color(colour ?? Theme.Text).Bg(Theme.Bg0.A(0.86f)).Radius(5).Pad(5, 1));
        }
    }
}
