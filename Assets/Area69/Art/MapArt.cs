using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  The expedition map (a parchment landmass on a CRT: the Director's two favourite
    //  technologies), the medallion for each location, and the battle backdrops.
    //  Location coordinates on the map follow WorldData.Locations (x, y in 0..1) so the
    //  terrain under each marker makes sense: the pond is wet, the woods are woods.
    // =====================================================================================

    public static partial class MapArt
    {
        static readonly Col Crt = Col.Hex(0x0c1a19), Land = Col.Hex(0xd6c79c), LandD = Col.Hex(0xbba97c), InkB = Col.Hex(0x4a3a24), Ink = Col.Hex(0x12161c);

        static bool Bad(Painter p, float w, float h) { return p == null || !(w > 0) || !(h > 0) || !Ak.Finite(w) || !Ak.Finite(h); }

        // ------------------------------------------------------------------ map

        static void Dashes(Painter p, float w, float h, float dash, float gap, params float[] f)
        {
            float carry = 0; bool on = true;
            for (int i = 0; i + 3 < f.Length; i += 2)
            {
                float x1 = f[i] * w, y1 = f[i + 1] * h, x2 = f[i + 2] * w, y2 = f[i + 3] * h;
                float len = (float)Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
                if (len < 1e-3f) continue;
                float pos = 0;
                while (pos < len)
                {
                    float seg = Math.Min((on ? dash : gap) - carry, len - pos);
                    if (on) { float a = pos / len, b = (pos + seg) / len; p.MoveTo(Ak.Lerp(x1, x2, a), Ak.Lerp(y1, y2, a)); p.LineTo(Ak.Lerp(x1, x2, b), Ak.Lerp(y1, y2, b)); }
                    pos += seg; carry += seg;
                    if (carry >= (on ? dash : gap) - 1e-3f) { carry = 0; on = !on; }
                }
            }
        }

        internal static void MapImpl(Painter p, float w, float h, float t)
        {
            if (Bad(p, w, h)) return;
            t = Ak.Safe(t, 0);
            float s = Math.Min(w, h) / 480f;
            Col grn = Col.Hex(0x7dff9a);
            p.Rect(0, 0, w, h, Crt);
            // phosphor grid
            p.Begin();
            for (float x = 0; x <= w; x += 40 * s) { p.MoveTo(x, 0); p.LineTo(x, h); }
            for (float y = 0; y <= h; y += 40 * s) { p.MoveTo(0, y); p.LineTo(w, y); }
            p.Stroke(grn.A(0.1f), 1f * s, false);
            // the landmass
            float[] coast = { 0.04f, 0.10f, 0.20f, 0.04f, 0.42f, 0.07f, 0.62f, 0.03f, 0.82f, 0.05f, 0.96f, 0.14f, 0.97f, 0.40f, 0.94f, 0.62f, 0.96f, 0.84f, 0.84f, 0.95f, 0.62f, 0.93f, 0.42f, 0.97f, 0.22f, 0.94f, 0.06f, 0.92f, 0.03f, 0.66f, 0.05f, 0.40f };
            var xy = new float[coast.Length];
            for (int i = 0; i < coast.Length; i += 2) { xy[i] = coast[i] * w; xy[i + 1] = coast[i + 1] * h; }
            p.Begin(); p.AddBlob(0.45f, xy); p.Stroke(grn.A(0.22f), 9 * s); p.Paint(Land, InkB, 2.4f * s);
            // age: a darker rim, fold creases, a coffee ring
            p.Begin(); p.AddBlob(0.45f, xy); p.Stroke(LandD.A(0.0f), 1);
            p.Begin(); p.AddEllipse(0.16f * w, 0.20f * h, 0.11f * w, 0.12f * h); p.AddEllipse(0.80f * w, 0.74f * h, 0.12f * w, 0.14f * h); p.AddEllipse(0.56f * w, 0.50f * h, 0.07f * w, 0.07f * h); p.Fill(LandD.A(0.45f));
            p.Begin(); p.MoveTo(w / 3f, 0.06f * h); p.LineTo(w / 3f, 0.95f * h); p.MoveTo(w * 2 / 3f, 0.05f * h); p.LineTo(w * 2 / 3f, 0.93f * h); p.MoveTo(0.04f * w, h * 0.5f); p.LineTo(0.96f * w, h * 0.5f); p.Stroke(InkB.A(0.13f), 1.6f * s, false);
            p.Begin(); p.AddCircle(0.44f * w, 0.75f * h, 30 * s); p.Stroke(Col.Hex(0x6a4a24, 0.2f), 4 * s);
            // the Forbidden Zone, cross-hatched by somebody in a hurry
            {
                float cx = 0.10f * w, cy = 0.14f * h, r = 46 * s;
                p.Begin(); for (int i = -4; i <= 4; i++) { float o = i * 10 * s, half = (float)Math.Sqrt(Math.Max(0, r * r - o * o)) * 0.92f; p.MoveTo(cx + o - half * 0.7f, cy + o * 0.0f - half * 0.7f + o * 0.0f); p.LineTo(cx + o + half * 0.7f, cy + half * 0.7f); }
                p.Stroke(Ak.Stamp.A(0.3f), 1.6f * s);
                p.Begin(); Dashes(p, 1, 1, 9 * s, 6 * s, Ring(cx, cy, r, 20)); p.Stroke(Ak.Stamp.A(0.75f), 2.2f * s);
            }
            // river, pond, swamp
            Col water = Col.Hex(0x6fa8c0);
            p.Begin(); p.AddCurve(0.40f * w, 0.06f * h, 0.36f * w, 0.20f * h, 0.33f * w, 0.33f * h, 0.30f * w, 0.42f * h, 0.22f * w, 0.40f * h, 0.14f * w, 0.38f * h, 0.04f * w, 0.46f * h);
            p.Stroke(InkB.A(0.7f), 6.4f * s); p.Stroke(water, 3.8f * s);
            p.Ellipse(0.30f * w, 0.42f * h, 26 * s, 17 * s, water, InkB, 1.8f * s);
            p.Begin(); p.AddBlob(0.5f, 0.08f * w, 0.36f * h, 0.14f * w, 0.32f * h, 0.20f * w, 0.36f * h, 0.19f * w, 0.43f * h, 0.11f * w, 0.44f * h); p.Fill(Col.Hex(0x7a9a6a, 0.6f));
            p.Begin();
            for (int i = 0; i < 6; i++) { float x = (0.09f + (i % 3) * 0.04f) * w, y = (0.36f + (i / 3) * 0.05f) * h + (i % 2) * 4 * s; p.MoveTo(x - 4 * s, y); p.LineTo(x + 4 * s, y); p.MoveTo(x, y); p.LineTo(x, y - 6 * s); p.MoveTo(x - 3 * s, y); p.LineTo(x - 4.4f * s, y - 4.4f * s); p.MoveTo(x + 3 * s, y); p.LineTo(x + 4.4f * s, y - 4.4f * s); }
            p.Stroke(InkB.A(0.7f), 1.3f * s);
            // the Glowing Woods
            {
                var r = new Rng(0x7ee5u);
                p.Begin(); for (int i = 0; i < 16; i++) { float x = (0.20f + r.Range(-0.085f, 0.085f)) * w, y = (0.63f + r.Range(-0.09f, 0.09f)) * h; p.MoveTo(x, y + 2 * s); p.LineTo(x, y + 9 * s); }
                p.Stroke(InkB, 1.6f * s);
                r = new Rng(0x7ee5u);
                p.Begin(); for (int i = 0; i < 16; i++) { float x = (0.20f + r.Range(-0.085f, 0.085f)) * w, y = (0.63f + r.Range(-0.09f, 0.09f)) * h; p.AddCircle(x, y, 6.4f * s); }
                p.Paint(Col.Hex(0x8fbf6a), InkB, 1.4f * s);
            }
            // hills round the mothership and down the east side
            p.Begin();
            float[] hills = { 0.62f, 0.10f, 0.78f, 0.08f, 0.76f, 0.18f, 0.84f, 0.14f, 0.88f, 0.70f, 0.92f, 0.76f, 0.38f, 0.14f, 0.26f, 0.12f, 0.50f, 0.18f };
            for (int i = 0; i < hills.Length; i += 2) { float x = hills[i] * w, y = hills[i + 1] * h; p.AddLines(x - 12 * s, y + 8 * s, x, y - 8 * s, x + 12 * s, y + 8 * s); p.AddLines(x, y - 8 * s, x + 3 * s, y + 2 * s); }
            p.Stroke(InkB.A(0.75f), 1.8f * s);
            // crater at the crash site, streets of Greater Mudford, the hole that is The Underneath
            p.Begin(); p.AddEllipse(0.66f * w, 0.67f * h, 24 * s, 13 * s); p.AddEllipse(0.66f * w, 0.67f * h, 15 * s, 7 * s); p.Stroke(InkB.A(0.7f), 1.6f * s);
            p.Begin(); for (int j = 0; j < 3; j++) for (int i = 0; i < 4; i++) p.AddRect(0.56f * w + (i - 2) * 11 * s, 0.50f * h + (j - 1.5f) * 11 * s, 8 * s, 8 * s, 1 * s); p.Stroke(InkB.A(0.55f), 1.3f * s);
            p.Begin(); p.AddBlob(0.5f, 0.21f * w, 0.83f * h, 0.24f * w, 0.80f * h, 0.28f * w, 0.83f * h, 0.26f * w, 0.88f * h, 0.22f * w, 0.87f * h); p.Fill(InkB.A(0.55f));
            // roads
            p.Begin();
            Dashes(p, w, h, 9 * s, 6 * s, 0.20f, 0.62f, 0.40f, 0.60f, 0.47f, 0.53f, 0.56f, 0.50f, 0.74f, 0.40f, 0.90f, 0.30f);
            Dashes(p, w, h, 9 * s, 6 * s, 0.56f, 0.50f, 0.48f, 0.34f, 0.34f, 0.24f, 0.10f, 0.14f);
            Dashes(p, w, h, 9 * s, 6 * s, 0.48f, 0.34f, 0.60f, 0.22f, 0.70f, 0.12f);
            Dashes(p, w, h, 9 * s, 6 * s, 0.56f, 0.50f, 0.66f, 0.66f, 0.78f, 0.80f);
            Dashes(p, w, h, 9 * s, 6 * s, 0.74f, 0.40f, 0.84f, 0.58f, 0.66f, 0.66f);
            Dashes(p, w, h, 9 * s, 6 * s, 0.40f, 0.60f, 0.52f, 0.86f);
            Dashes(p, w, h, 9 * s, 6 * s, 0.20f, 0.62f, 0.24f, 0.84f);
            Dashes(p, w, h, 9 * s, 6 * s, 0.30f, 0.42f, 0.40f, 0.60f);
            p.Stroke(Col.Hex(0x8a3a24, 0.8f), 2.2f * s, false);
            // home: you are here (probably)
            {
                float hx = 0.47f * w, hy = 0.53f * h; bool blink = t <= 0 || ((int)Math.Floor(t * 2) & 1) == 0;
                p.Circle(hx, hy, 11 * s, Ak.Hazard.A(blink ? 0.35f : 0.15f));
                p.Begin(); p.AddLines(hx - 6 * s, hy - 6 * s, hx + 6 * s, hy + 6 * s); p.AddLines(hx + 6 * s, hy - 6 * s, hx - 6 * s, hy + 6 * s); p.Stroke(Ink, 4.6f * s); p.Stroke(Ak.Stamp, 2.4f * s);
            }
            // compass rose
            {
                float cx = 0.915f * w, cy = 0.90f * h, r = 22 * s;
                p.Circle(cx, cy, r * 0.92f, Land, InkB, 1.6f * s);
                p.Begin(); p.AddStar(cx, cy, r * 1.25f, r * 0.26f, 4); p.Paint(Col.Hex(0xeee6cf), InkB, 1.6f * s);
                p.Begin(); p.AddPoly(cx, cy - r * 1.25f, cx + r * 0.19f, cy - r * 0.19f, cx, cy); p.AddPoly(cx, cy + r * 1.25f, cx - r * 0.19f, cy + r * 0.19f, cx, cy); p.Fill(Ak.Stamp);
                p.Begin(); p.AddLines(cx - 4 * s, cy - r * 1.4f, cx - 4 * s, cy - r * 1.82f, cx + 4 * s, cy - r * 1.4f, cx + 4 * s, cy - r * 1.82f); p.Stroke(InkB, 2 * s);
            }
            // scale bar, in units nobody has agreed on
            p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(0.07f * w + i * 14 * s, 0.875f * h, 14 * s, 5 * s);
            p.Stroke(InkB, 1.3f * s);
            p.Begin(); p.AddRect(0.07f * w, 0.875f * h, 14 * s, 5 * s); p.AddRect(0.07f * w + 28 * s, 0.875f * h, 14 * s, 5 * s); p.Fill(InkB);
            // a doodle in the margin: something with teeth, and an arrow to it
            {
                float dx = 0.86f * w, dy = 0.47f * h;
                p.Begin(); p.AddBlob(0.5f, dx - 12 * s, dy, dx - 6 * s, dy - 9 * s, dx + 8 * s, dy - 8 * s, dx + 13 * s, dy + 1 * s, dx + 4 * s, dy + 8 * s, dx - 8 * s, dy + 7 * s); p.Stroke(InkB.A(0.75f), 1.5f * s);
                p.Begin(); p.AddLines(dx - 6 * s, dy + 2 * s, dx - 3 * s, dy + 5 * s, dx, dy + 2 * s, dx + 3 * s, dy + 5 * s, dx + 6 * s, dy + 2 * s); p.AddCircle(dx - 3 * s, dy - 3 * s, 1.5f * s); p.AddCircle(dx + 4 * s, dy - 3 * s, 1.5f * s); p.Stroke(InkB.A(0.75f), 1.3f * s);
            }
            // CRT: scanlines, sweep, glass
            p.Begin(); for (float y = 1; y < h; y += 4 * s) { p.MoveTo(0, y); p.LineTo(w, y); } p.Stroke(Col.Black.A(0.09f), 1.3f * s, false);
            {
                float sx = ((t * 0.07f) % 1f) * w;
                p.Rect(sx - 34 * s, 0, 34 * s, h, grn.A(0.05f)); p.Rect(sx - 2 * s, 0, 2 * s, h, grn.A(0.3f));
            }
            p.Begin(); p.AddPoly(0, 0, 60 * s, 0, 0, 60 * s); p.AddPoly(w, 0, w - 60 * s, 0, w, 60 * s); p.AddPoly(0, h, 60 * s, h, 0, h - 60 * s); p.AddPoly(w, h, w - 60 * s, h, w, h - 60 * s); p.Fill(Col.Black.A(0.3f));
            p.Begin(); p.AddPoly(w * 0.08f, 0, w * 0.2f, 0, w * 0.05f, h * 0.32f, 0, h * 0.4f, 0, h * 0.2f); p.Fill(Col.White.A(0.035f));
        }

        static float[] Ring(float cx, float cy, float r, int n)
        {
            var o = new float[(n + 1) * 2];
            for (int i = 0; i <= n; i++) { o[i * 2] = cx + r * Ak.Cos(i * 360f / n); o[i * 2 + 1] = cy + r * Ak.Sin(i * 360f / n); }
            return o;
        }

        // ------------------------------------------------------------------ locations

        internal static void LocationImpl(Painter p, float w, float h, string locId, bool unlocked)
        {
            if (Bad(p, w, h)) return;
            float s = Math.Min(w, h) / 100f;
            p.Save(); p.Translate((w - 100 * s) * 0.5f, (h - 100 * s) * 0.5f); p.Scale(s);
            var v = new V(p);
            if (!unlocked) v.Locked();
            else v.Draw(locId ?? "");
            p.Restore();
        }

        sealed class V
        {
            const float R = 44, LW = 2.6f;
            readonly Painter p;
            public V(Painter painter) { p = painter; }
            static Col Ol(Col k) { return Col.Lerp(new Col(k.r, k.g, k.b, 1), Ink, 0.7f); }
            void P(Col k) { p.Paint(k, Ol(k), LW); }
            void B() { p.Begin(); }

            /// <summary>Sky disc with the ground as a chord across it.</summary>
            void Disc(Col sky, Col ground, float horizon = 64)
            {
                p.Circle(50, 50, R, sky);
                float a = (float)(Math.Asin(Ak.Clamp((horizon - 50) / R, -0.95f, 0.95f)) * 180 / Math.PI);
                B(); p.AddArc(50, 50, R, a, 180 - a); p.Close(); p.Fill(ground);
            }
            void Rim(Col k)
            {
                B(); p.AddCircle(50, 50, R); p.Stroke(Ink, 6f); p.Stroke(k, 2.6f);
            }
            void Smoke(float x, float y, float k = 1)
            {
                B(); p.AddCircle(x, y, 4 * k); p.AddCircle(x + 4 * k, y - 7 * k, 5.4f * k); p.AddCircle(x + 11 * k, y - 15 * k, 7 * k); p.Fill(Col.Hex(0x2a2a30, 0.55f));
            }

            public void Locked()
            {
                p.Circle(50, 50, R, Col.Hex(0x1e262d));
                B(); p.AddArc(50, 50, R, 16, 164); p.Close(); p.Fill(Col.Hex(0x161c22));
                B(); for (int i = 0; i < 12; i++) p.AddArc(50, 50, R, i * 30, i * 30 + 18); p.Stroke(Col.Hex(0x59636e), 3f);
                p.Save(); p.Translate(26, 24); IconArt.DrawImpl(p, 48, 48, "lock", Col.Hex(0x7d8b98)); p.Restore();
            }

            public void Draw(string id)
            {
                Col rim = Ak.Paper;
                switch (id)
                {
                    case "market": Market(); break;
                    case "city": City(); rim = Col.Hex(0xff8a80); break;
                    case "pond": Pond(); break;
                    case "crash": Crash(); rim = Col.Hex(0xc8a8ff); break;
                    case "forest": Forest(); break;
                    case "hospital": Hospital(); break;
                    case "warehouse": Warehouse(); rim = Col.Hex(0xff8a80); break;
                    case "base": Base(); rim = Col.Hex(0xff8a80); break;
                    case "labs": Labs(); break;
                    case "bunker": Bunker(); break;
                    case "swamp": Swamp(); break;
                    case "cult": Cult(); break;
                    case "factory": Factory(); rim = Col.Hex(0xff8a80); break;
                    case "glorbia": Glorbia(); rim = Col.Hex(0xc8a8ff); break;
                    case "ruins": Ruins(); break;
                    case "mothership": Mothership(); rim = Col.Hex(0xc8a8ff); break;
                    case "forbidden": Forbidden(); rim = Ak.Hazard; break;
                    default: Somewhere(); break;
                }
                Rim(rim);
            }

            void Market()
            {
                Disc(Col.Hex(0x8fc8e8), Col.Hex(0x7a7468));
                p.Rect(20, 42, 60, 26, Col.Hex(0xe8e0d0), Ink, LW, 1.5f);
                p.Rect(16, 30, 68, 14, Ak.Red, Ink, LW, 2.5f);
                B(); for (int i = 0; i < 6; i++) p.AddRect(23 + i * 9.4f, 34, 6, 6.4f, 1); p.Fill(Col.White);
                p.Rect(42, 50, 16, 18, Col.Hex(0xbfe9ff), Ink, 2f, 1); B(); p.AddLines(50, 50, 50, 68); p.Stroke(Ink, 1.4f);
                B(); p.AddRect(25, 50, 11, 9, 1); p.AddRect(64, 50, 11, 9, 1); p.Paint(Col.Hex(0xfff2b0), Ink, 1.6f);
                // one trolley, three wheels
                B(); p.AddPoly(28, 72, 44, 72, 42, 80, 31, 80); p.AddLines(28, 72, 24, 68); p.Stroke(Ink, 3.4f); p.Stroke(Ak.SteelLight, 1.6f);
                B(); p.AddCircle(32, 83, 1.9f); p.AddCircle(41, 83, 1.9f); p.Fill(Ink);
            }

            void City()
            {
                Disc(Col.Hex(0x7a6a8a), Col.Hex(0x3a4048), 70);
                p.Circle(70, 30, 9, Col.Hex(0xffb38a, 0.7f));
                B(); p.AddPoly(14, 72, 14, 50, 20, 46, 24, 52, 28, 44, 28, 72); p.AddPoly(72, 72, 72, 40, 78, 44, 82, 36, 86, 46, 86, 72); P(Col.Hex(0x4a5560));
                B(); p.AddPoly(30, 74, 30, 30, 36, 24, 40, 30, 44, 22, 48, 28, 48, 74); p.AddPoly(52, 74, 52, 38, 58, 42, 62, 34, 68, 40, 68, 74); P(Col.Hex(0x59636e));
                B(); for (int j = 0; j < 4; j++) { p.AddRect(34, 36 + j * 9, 3, 4); p.AddRect(41, 36 + j * 9, 3, 4); if (j > 0) p.AddRect(56, 38 + j * 8, 3, 4); } p.Fill(Col.Hex(0x1c2228));
                B(); p.AddRect(41, 45, 3, 4); p.AddRect(62, 54, 3, 4); p.Fill(Col.Hex(0xfff2b0));
                // something has moved in
                p.Circle(39, 29, 6, Ak.Red.A(0.3f)); p.Circle(39, 29, 2.6f, Ak.Red);
            }

            void Pond()
            {
                Disc(Col.Hex(0xa8d8e8), Col.Hex(0x6f9a5a), 58);
                p.Ellipse(50, 72, 30, 10, Col.Hex(0x3f8fc0), Ol(Col.Hex(0x3f8fc0)), 2.2f);
                B(); p.AddArc(40, 72, 8, 200, 330); p.AddArc(64, 74, 6, 200, 330); p.Stroke(Col.White.A(0.6f), 1.4f);
                // the duck
                B(); p.AddBlob(0.5f, 36, 64, 40, 54, 54, 54, 62, 58, 58, 68, 42, 70); P(Col.Hex(0xf5f0e0));
                p.Circle(57, 48, 8, Col.Hex(0xf5f0e0), Ink, LW);
                B(); p.AddPoly(63, 47, 73, 49, 63, 52); p.Paint(Col.Hex(0xff8a3d), Ink, 1.8f);
                p.Circle(58, 46.6f, 1.8f, Ink); B(); p.AddLines(53, 42, 61, 44.6f); p.Stroke(Ink, 2f);
                // do not enter
                B(); p.AddLines(24, 66, 24, 44); p.Stroke(Ink, 3f);
                p.Circle(24, 38, 9, Ak.Red, Ink, 2.2f); p.Rect(18.6f, 36.2f, 10.8f, 3.6f, Col.White, 1);
            }

            void Crash()
            {
                Disc(Col.Hex(0xe8b88a), Col.Hex(0xa88a5a), 62);
                p.Ellipse(50, 72, 32, 9, Col.Hex(0x5a4630), Ol(Col.Hex(0x5a4630)), 2.2f);
                Smoke(56, 40, 1.2f);
                p.Save(); p.Translate(48, 62); p.Rotate(-24);
                B(); p.AddSector(2, -5, 12, 180, 360); p.Paint(Col.Hex(0xb6ff8a, 0.8f), Ink, 2.2f);
                p.Ellipse(0, 0, 27, 8, Col.Hex(0x9aa7b0), Ink, LW);
                p.Ellipse(0, -2, 24, 4.6f, Col.Hex(0xcfd8dd));
                B(); for (int i = -2; i <= 2; i++) p.AddCircle(i * 9, 2, 1.9f); p.Fill(Ak.Hazard);
                p.Restore();
                B(); p.AddPoly(20, 78, 30, 66, 40, 80); p.AddPoly(60, 82, 72, 70, 80, 80); p.Fill(Col.Hex(0x5a4630));
                B(); p.AddLines(34, 54, 28, 46); p.AddLines(30, 58, 22, 56); p.Stroke(Ak.Hazard, 1.8f);
            }

            void Forest()
            {
                Disc(Col.Hex(0x16303a), Col.Hex(0x1a3a24), 68);
                p.Circle(50, 52, 30, Ak.Glow.A(0.12f));
                float[] ts = { 28, 68, 13, 72, 70, 12, 50, 76, 17 };
                for (int i = 0; i < ts.Length; i += 3)
                {
                    float x = ts[i], y = ts[i + 1], r = ts[i + 2];
                    B(); p.AddTaper(r * 0.42f, r * 0.26f, 0, x, y + 4, x + 1, y - r * 1.1f); P(Col.Hex(0x3a2a1c));
                    B(); p.AddCircle(x - r * 0.5f, y - r * 1.5f, r * 0.72f); p.AddCircle(x + r * 0.55f, y - r * 1.5f, r * 0.7f); p.AddCircle(x, y - r * 2.1f, r * 0.82f); p.Paint(Ak.Glow, Col.Hex(0x12301a), LW);
                    B(); p.AddCircle(x - r * 0.3f, y - r * 2.2f, r * 0.22f); p.AddCircle(x + r * 0.5f, y - r * 1.6f, r * 0.16f); p.Fill(Col.Hex(0xe8ffc8));
                }
                B(); p.AddCircle(20, 34, 1.4f); p.AddCircle(80, 40, 1.6f); p.AddCircle(62, 22, 1.2f); p.AddCircle(36, 22, 1); p.Fill(Ak.Glow);
            }

            void Hospital()
            {
                Disc(Col.Hex(0xb8c8d0), Col.Hex(0x6d7884), 68);
                B(); p.AddRect(16, 44, 68, 28, 1.5f); p.AddRect(38, 26, 24, 46, 1.5f); P(Col.Hex(0xe8eef2));
                B(); p.AddRect(47, 31, 6, 16, 1); p.AddRect(42, 36, 16, 6, 1); p.Fill(Col.Hex(0x3fae5a));
                B(); for (int i = 0; i < 2; i++) { p.AddRect(21 + i * 9, 50, 6, 7); p.AddRect(66 + i * 9, 50, 6, 7); } p.Fill(Col.Hex(0x3a4856));
                p.Rect(44, 56, 12, 16, Col.Hex(0x59636e), Ink, 1.8f, 1);
                B(); p.AddLines(43, 60, 57, 66); p.AddLines(43, 67, 57, 60); p.Stroke(Ak.Wood, 2.6f);
                // something leaking out of ward seven
                B(); p.AddDrop(69, 68, 3.4f, 12); p.AddDrop(78, 64, 2.6f, 8); p.Paint(Ak.Glow, Ol(Ak.Glow), 1.4f);
                B(); p.AddEllipse(72, 76, 11, 3); p.Fill(Ak.Glow.A(0.8f));
            }

            void Warehouse()
            {
                Disc(Col.Hex(0x9aa8b4), Col.Hex(0x59636e), 68);
                B(); p.AddPoly(12, 72, 12, 44, 50, 30, 88, 44, 88, 72); P(Col.Hex(0xb8c2cc));
                B(); for (int i = 0; i < 6; i++) { p.MoveTo(18 + i * 13, 46 - Math.Abs(2.5f - i) * 0); p.LineTo(18 + i * 13, 72); } p.Stroke(Ol(Ak.Steel).A(0.3f), 1.4f);
                p.Rect(34, 50, 32, 22, Col.Hex(0x39424b), Ink, 2.2f, 1);
                B(); for (int i = 0; i < 4; i++) p.AddPoly(34 + i * 8, 50, 38 + i * 8, 50, 42 + i * 8, 55, 38 + i * 8, 55); p.Fill(Ak.Hazard);
                // seven
                B(); p.AddLines(45, 37, 55, 37, 49, 46); p.Stroke(Ink, 5f); p.Stroke(Col.White, 2.4f);
                // boxes, and the thing that packs them
                B(); p.AddRect(16, 70, 11, 10, 1); p.AddRect(22, 61, 10, 9, 1); p.AddRect(72, 70, 12, 11, 1); P(Col.Hex(0xc8a468));
                p.Circle(50, 61, 5.4f, Ak.Red.A(0.3f)); p.Circle(50, 61, 2.4f, Ak.Red);
            }

            void Base()
            {
                Disc(Col.Hex(0xb8c8a8), Col.Hex(0x6b7a4a), 66);
                B(); p.AddLines(72, 68, 72, 20); p.Stroke(Ink, 3f);
                B(); p.AddPoly(72, 21, 90, 25, 72, 33); p.Paint(Ak.Red, Ink, 1.8f);
                B(); p.MoveTo(16, 72); p.CubicTo(16, 34, 64, 34, 64, 72); p.Close(); P(Col.Hex(0x5f7a3a));
                B(); for (int i = 0; i < 4; i++) { float x = 24 + i * 11; p.MoveTo(x, 72); p.LineTo(x + (i - 1.5f) * -1.5f, 48 + Math.Abs(i - 1.5f) * 5); } p.Stroke(Ol(Col.Hex(0x5f7a3a)).A(0.4f), 1.4f);
                p.Rect(34, 54, 12, 18, Col.Hex(0x2a3a1c), Ink, 1.8f, 1);
                // the moustache: regimental
                B(); p.AddTaper(1, 1, 5, 40, 46, 34, 44, 28, 48); p.AddTaper(1, 1, 5, 40, 46, 46, 44, 52, 48); p.Fill(Ink);
                B(); for (int r = 0; r < 2; r++) for (int i = 0; i < 3 - r; i++) p.AddRect(66 + i * 9 + r * 4.5f, 72 - r * 6, 9, 6.4f, 3); P(Col.Hex(0xb8a074));
            }

            void Labs()
            {
                Disc(Col.Hex(0x9ad0d8), Col.Hex(0x5a7a6a), 68);
                B(); p.AddCurve(72, 40, 76, 30, 70, 22, 76, 14); p.Stroke(Ak.Glow.A(0.8f), 3f);
                p.Rect(66, 42, 10, 30, Col.Hex(0xcfd8dd), Ink, 2.2f, 1);
                B(); p.AddSector(42, 72, 28, 180, 360); P(Col.Hex(0xe8f4f4));
                B(); p.AddArc(42, 72, 18, 180, 360); p.AddLines(42, 44, 42, 72); p.AddLines(22, 52, 30, 72); p.AddLines(62, 52, 54, 72); p.Stroke(Ol(Ak.SteelLight).A(0.5f), 1.6f);
                B(); p.AddRect(36, 58, 12, 14, 6); p.AddRect(36, 64, 12, 8); p.Paint(Ak.Glow, Ink, 1.8f);
                p.Circle(42, 60, 12, Ak.Glow.A(0.2f));
                // a dish, pointed at nothing in particular
                B(); p.AddLines(20, 72, 20, 56); p.Stroke(Ink, 2.6f);
                B(); p.AddSector(20, 52, 8, 200, 380); p.Paint(Ak.SteelLight, Ink, 1.8f);
            }

            void Bunker()
            {
                Disc(Col.Hex(0xa8c8d8), Col.Hex(0x5f8a4a), 70);
                B(); p.MoveTo(8, 74); p.CubicTo(20, 40, 80, 40, 92, 74); p.Close(); P(Col.Hex(0x6f9a5a));
                B(); p.AddRoundPoly(3, 28, 76, 28, 48, 72, 48, 72, 76); P(Col.Hex(0xb0b8bc));
                p.Rect(24, 43, 52, 8, Col.Hex(0x9aa3a8), Ink, LW, 2);
                p.Rect(41, 56, 18, 20, Col.Hex(0x4a545e), Ink, 2.2f, 1);
                p.Circle(50, 66, 4, Ak.Hazard, Ink, 1.6f);
                B(); p.AddRect(31, 58, 7, 2.6f, 1); p.AddRect(62, 58, 7, 2.6f, 1); p.Fill(Ink);
                // twelve
                B(); p.AddLines(60, 29, 60, 39); p.AddLines(64, 30.6f, 67, 29, 69, 31.6f, 64, 39, 70, 39); p.Stroke(Ink, 4f); p.Stroke(Col.White, 1.8f);
                B(); p.AddLines(34, 43, 34, 24); p.AddLines(30, 28, 38, 28); p.Stroke(Ink, 2.2f);
            }

            void Swamp()
            {
                Disc(Col.Hex(0x5a7a5a), Col.Hex(0x2a3a24), 60);
                p.Ellipse(50, 74, 34, 11, Col.Hex(0x3f6a4a), Ol(Col.Hex(0x3f6a4a)), 2.2f);
                // dead tree
                B(); p.AddTaper(6, 2.4f, 0, 22, 70, 24, 48, 20, 30); p.AddTaper(2.6f, 1, 0, 23, 50, 32, 42, 36, 34); p.AddTaper(2.2f, 1, 0, 22, 44, 14, 38, 12, 30); P(Col.Hex(0x3a2a1c));
                // somebody lives here
                B(); p.AddTaper(11, 3, 2, 60, 76, 54, 56, 66, 40, 58, 28); P(Col.Hex(0x8a5fa8));
                B(); p.AddCircle(58.4f, 62, 2); p.AddCircle(62.6f, 50, 1.8f); p.AddCircle(62, 39, 1.4f); p.Fill(Col.Hex(0xe0c8f0));
                B(); p.AddEllipse(38, 74, 5, 3.4f); p.AddEllipse(46, 74, 5, 3.4f); p.Paint(Col.Hex(0xf4ff9a), Ink, 1.6f);
                B(); p.AddCircle(38.6f, 74, 1.5f); p.AddCircle(46.6f, 74, 1.5f); p.Fill(Ink);
                B(); p.AddCircle(74, 70, 2.4f); p.AddCircle(78, 64, 1.6f); p.AddCircle(30, 80, 1.8f); p.Stroke(Ak.Glow.A(0.8f), 1.3f);
            }

            void Cult()
            {
                Disc(Col.Hex(0x5a3f7a), Col.Hex(0x3a2a34), 70);
                p.Circle(50, 40, 26, Col.Hex(0x7de8ff, 0.14f));
                // the monolith, mid-update
                B(); p.AddRoundPoly(3, 36, 76, 36, 16, 64, 16, 64, 76); P(Col.Hex(0x1a2026));
                p.Rect(39.6f, 20, 20.8f, 44, Col.Hex(0x10303a), 1.5f);
                B(); p.AddArc(50, 36, 7, -90 + 40, 250); p.Stroke(Col.Hex(0x7de8ff), 2.6f);
                p.Rect(42, 52, 16, 4, Col.Hex(0x0b1418), 2); p.Rect(42, 52, 11, 4, Col.Hex(0x7de8ff), 2);
                p.Circle(50, 69, 2.2f, Col.Hex(0x59636e));
                // the faithful
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? 22 : 78;
                    B(); p.AddPoly(x - 7, 82, x + 7, 82, x + 3, 62, x - 3, 62); P(Col.Hex(0x8a2a3a));
                    p.Circle(x, 60, 4.4f, Col.Hex(0x8a2a3a), Ink, 2f);
                    B(); p.AddLines(x + (i == 0 ? 3 : -3), 68, x + (i == 0 ? 10 : -10), 58); p.Stroke(Ink, 4f); p.Stroke(Col.Hex(0x8a2a3a), 2f);
                }
            }

            void Factory()
            {
                Disc(Col.Hex(0xc89a7a), Col.Hex(0x4a4044), 70);
                Smoke(28, 24, 1.1f); Smoke(44, 30, 0.8f);
                B(); p.AddRect(24, 28, 8, 34); p.AddRect(40, 34, 7, 28); P(Col.Hex(0x7a4a3a));
                B(); p.AddRect(24, 32, 8, 3.4f); p.AddRect(40, 38, 7, 3); p.Fill(Col.White.A(0.8f));
                B(); p.AddPoly(12, 76, 12, 54, 28, 44, 28, 54, 44, 44, 44, 54, 60, 44, 60, 54, 76, 44, 88, 54, 88, 76); P(Col.Hex(0x4a545e));
                B(); for (int i = 0; i < 4; i++) p.AddRect(18 + i * 16, 60, 9, 6, 1); p.Fill(Ak.Red);
                p.Rect(44, 68, 14, 8, Col.Hex(0x23282f), Ink, 1.6f);
                B(); p.AddGear(74, 34, 10, 7, 8, 10); p.Paint(Ak.Steel, Ink, 2.2f); p.Circle(74, 34, 3, Ink);
            }

            void Glorbia()
            {
                Disc(Col.Hex(0x4a2a6a), Col.Hex(0x6a2a5a), 68);
                B(); p.AddCircle(24, 22, 1.2f); p.AddCircle(70, 16, 1.5f); p.AddCircle(82, 34, 1); p.AddCircle(42, 12, 1); p.Fill(Col.White);
                float[] hs = { 30, 74, 15, 64, 76, 19 };
                for (int i = 0; i < hs.Length; i += 3)
                {
                    float x = hs[i], y = hs[i + 1], r = hs[i + 2];
                    p.Rect(x - r * 0.5f, y - r * 1.0f, r, r * 1.0f, Col.Hex(0xe8d8f0), Ink, 2.2f, 2);
                    B(); p.AddSector(x, y - r * 0.9f, r, 180, 360); P(i == 0 ? Col.Hex(0xb388ff) : Col.Hex(0xff8ad8));
                    B(); p.AddCircle(x - r * 0.5f, y - r * 1.3f, r * 0.14f); p.AddCircle(x + r * 0.3f, y - r * 1.5f, r * 0.18f); p.AddCircle(x + r * 0.6f, y - r * 1.15f, r * 0.11f); p.Fill(Col.White.A(0.85f));
                    p.Circle(x, y - r * 0.45f, r * 0.24f, Ak.Glow, Ink, 1.6f);
                }
                B(); p.AddLines(47, 76, 47, 40); p.Stroke(Ink, 2.6f);
                B(); p.AddStar(47, 36, 7, 3, 5); p.Paint(Ak.Glow, Ink, 1.6f);
            }

            void Ruins()
            {
                Disc(Col.Hex(0x2a2a3a), Col.Hex(0x4a4650), 60);
                // broken columns
                B(); p.AddRect(18, 34, 11, 34, 1); p.AddPoly(70, 68, 70, 44, 76, 40, 81, 46, 81, 68); P(Col.Hex(0xb8b0a0));
                p.Rect(15, 29, 17, 6, Col.Hex(0xcdc5b4), Ink, 2.2f, 1);
                B(); for (int i = 0; i < 2; i++) { p.MoveTo(21.6f + i * 4, 37); p.LineTo(21.6f + i * 4, 66); p.MoveTo(73.6f + i * 4, 47); p.LineTo(73.6f + i * 4, 66); } p.Stroke(Ol(Col.Hex(0xb8b0a0)).A(0.4f), 1.2f);
                // the way down
                B(); p.AddPoly(30, 62, 70, 62, 80, 86, 20, 86); p.Paint(Col.Hex(0x08090d), Ink, LW);
                B(); for (int i = 0; i < 4; i++) { float y = 66 + i * 5, hw = 19 + i * 2.6f; p.MoveTo(50 - hw, y); p.LineTo(50 + hw * 0.4f, y); } p.Stroke(Col.Hex(0x6d6870), 2f);
                B(); p.AddEllipse(56, 78, 2.4f, 1.6f); p.AddEllipse(64, 78, 2.4f, 1.6f); p.Fill(Ak.Hazard);
                B(); p.AddPoly(36, 58, 42, 52, 48, 58); p.AddPoly(84, 72, 88, 66, 92, 72); p.Fill(Col.Hex(0x6d6870));
            }

            void Mothership()
            {
                Disc(Col.Hex(0x1a1030), Col.Hex(0x3a2a44), 70);
                B(); p.AddCircle(20, 30, 1.2f); p.AddCircle(34, 16, 1.5f); p.AddCircle(80, 26, 1.2f); p.AddCircle(66, 12, 1); p.AddCircle(14, 52, 1); p.Fill(Col.White);
                p.Circle(52, 52, 32, Col.Hex(0xb388ff, 0.16f));
                p.Save(); p.Translate(52, 60); p.Rotate(-18);
                B(); p.AddSector(-2, -10, 17, 180, 360); p.Paint(Col.Hex(0xc8a8ff, 0.85f), Ink, 2.2f);
                p.Ellipse(0, 0, 40, 13, Col.Hex(0x6d6a84), Ink, LW);
                p.Ellipse(0, -3, 36, 8, Col.Hex(0x9a96b8));
                B(); for (int i = -3; i <= 3; i++) p.AddCircle(i * 9.4f, 4, 2.2f); p.Fill(Col.Hex(0xe0c8ff));
                B(); p.AddLines(8, -10, 12, -2, 6, 2, 12, 9); p.Stroke(Ink, 1.8f);
                p.Restore();
                B(); p.AddPoly(8, 78, 20, 66, 34, 76, 46, 70, 60, 80, 76, 72, 92, 80, 92, 94, 8, 94); p.Fill(Col.Hex(0x3a2a44));
                Smoke(70, 42, 0.9f);
            }

            void Forbidden()
            {
                Disc(Col.Hex(0x6a7a2a), Col.Hex(0x2a2a1c), 68);
                p.Circle(50, 60, 26, Ak.Glow.A(0.2f));
                // the thing behind the fence
                B(); p.AddPoly(40, 70, 44, 26, 56, 26, 60, 70); P(Col.Hex(0x1c2024));
                p.Circle(50, 34, 6, Ak.Red.A(0.35f)); p.Circle(50, 34, 3, Ak.Red);
                // fence, wire
                B(); for (int i = 0; i < 5; i++) { p.MoveTo(14 + i * 18, 82); p.LineTo(14 + i * 18, 56); } p.Stroke(Ink, 3.4f);
                B(); p.AddLines(10, 62, 90, 62); p.AddLines(10, 72, 90, 72); p.Stroke(Ink, 1.4f);
                B(); for (int i = 0; i < 8; i++) { float x = 16 + i * 10; p.MoveTo(x - 2, 60); p.LineTo(x + 2, 64); p.MoveTo(x + 2, 60); p.LineTo(x - 2, 64); } p.Stroke(Ink, 1.1f);
                // you were told
                B(); p.AddRoundPoly(2, 68, 56, 88, 56, 78, 38); p.Paint(Ak.Hazard, Ink, 2.2f);
                B(); p.AddRect(77, 44, 2.2f, 6); p.AddRect(77, 51.6f, 2.2f, 2); p.Fill(Ink);
            }

            void Somewhere()
            {
                Disc(Col.Hex(0x7d8b98), Col.Hex(0x4a545e), 66);
                B(); p.AddLines(50, 82, 50, 30); p.Stroke(Ink, 4.4f); p.Stroke(Ak.Wood, 2.2f);
                B(); p.AddPoly(34, 32, 64, 32, 70, 38, 64, 44, 34, 44); P(Ak.Paper);
                B(); p.AddPoly(66, 50, 36, 50, 30, 56, 36, 62, 66, 62); P(Ak.Paper);
                p.D("M45 35 q4 -4 7 0 q1 3 -3.4 4.4"); p.Stroke(Ink, 1.8f); p.Circle(48.6f, 42, 1, Ink);
                B(); p.AddRect(40, 55, 18, 2.2f); p.Fill(Ol(Ak.Paper).A(0.6f));
            }
        }

        // ------------------------------------------------------------------ battle backdrops

        internal static void BackdropImpl(Painter p, float w, float h, string kind, float t)
        {
            if (Bad(p, w, h)) return;
            t = Ak.Safe(t, 0);
            float u = h / 200f, W = w / u;
            p.Save(); p.Scale(u);
            switch (kind ?? "")
            {
                // the documented kinds, plus the mission kinds the battle screen passes straight through
                case "wasteland": case "capture": Wasteland(p, W, t, false); break;
                case "patrol": Wasteland(p, W, t, true); break;
                case "lab": LabBack(p, W, t); break;
                case "boss": case "extinction": Boss(p, W, t); break;
                default: Facility(p, W, t); break;
            }
            // settle everything back so the fighters read
            p.Rect(0, 0, W, 200, Col.Hex(0x0c1116, 0.16f));
            p.Restore();
        }

        static void Floor(Painter p, float W, float y, Col k, Col line)
        {
            p.Rect(0, y, W, 200 - y, k);
            p.Rect(0, y, W, 3, k.Light(0.18f));
            p.Begin();
            float cx = W * 0.5f;
            for (int i = -12; i <= 12; i++)
            {
                float x0 = cx + i * 34, x1 = cx + i * 62, cut = 1;
                if (x0 < -4 || x0 > W + 4) continue;
                if (x1 < -4) cut = (-4 - x0) / (x1 - x0); else if (x1 > W + 4) cut = (W + 4 - x0) / (x1 - x0);
                p.MoveTo(x0, y + 3); p.LineTo(x0 + (x1 - x0) * cut, y + 3 + (197 - y) * cut);
            }
            p.MoveTo(0, y + 16); p.LineTo(W, y + 16); p.MoveTo(0, y + 38); p.LineTo(W, y + 38);
            p.Stroke(line, 1.2f, false);
        }

        static void Facility(Painter p, float W, float t)
        {
            Col wall = Col.Hex(0x33414a), wd = Col.Hex(0x232e35), ln = Col.Hex(0x12181d);
            p.Rect(0, 0, W, 200, wall);
            p.Rect(0, 0, W, 26, wd);
            p.Rect(0, 100, W, 40, wall.Dark(0.16f));
            p.Begin(); for (float x = 30; x < W; x += 72) { p.MoveTo(x, 26); p.LineTo(x, 138); } p.Stroke(wd.A(0.7f), 1.4f, false);
            p.Begin(); for (float x = 30; x < W; x += 72) { p.AddCircle(x + 6, 34, 1.3f); p.AddCircle(x + 66, 34, 1.3f); p.AddCircle(x + 6, 92, 1.3f); p.AddCircle(x + 66, 92, 1.3f); } p.Fill(wd.A(0.8f));
            // pipes
            p.Rect(0, 8, W, 7, Col.Hex(0x4f6d7a), ln, 1.2f); p.Rect(0, 17, W, 4.4f, Col.Hex(0x7a5a4a), ln, 1f);
            p.Begin(); for (float x = 50; x < W; x += 120) p.AddRect(x, 6.5f, 5, 10, 1); p.Paint(Col.Hex(0x6d8a96), ln, 1f);
            // lamps
            float fl = 0.9f + 0.1f * Ak.Wave(t, 2.6f);
            for (float x = W * 0.5f - 216; x < W - 24; x += 144)
            {
                if (x < 24) continue;
                p.Begin(); p.AddPoly(x - 22, 30, x + 22, 30, Math.Min(x + 70, W + 20), 138, Math.Max(x - 70, -20), 138); p.Fill(Col.Hex(0xc8ffb0, 0.05f * fl));
                p.Rect(x - 22, 25, 44, 5, Col.Hex(0xc8ffb0), ln, 1.2f, 2);
            }
            // hazard dado
            p.Rect(0, 96, W, 7, Ak.Hazard);
            p.Begin(); for (float x = -6; x < W; x += 14) p.AddPoly(x, 103, x + 7, 103, x + 13, 96, x + 6, 96); p.Fill(Ak.HazardDark);
            // the big door at the back
            float cx = W * 0.5f;
            p.Rect(cx - 46, 44, 92, 94, Col.Hex(0x4a5862), ln, 2.2f, 2);
            p.Begin(); p.AddLines(cx, 46, cx, 138); p.Stroke(ln, 2f, false);
            p.Rect(cx - 50, 38, 100, 8, Ak.Hazard, ln, 1.4f, 1.5f);
            p.Begin(); for (int i = 0; i < 7; i++) p.AddPoly(cx - 48 + i * 14, 46, cx - 41 + i * 14, 46, cx - 35 + i * 14, 38, cx - 42 + i * 14, 38); p.Fill(Ak.HazardDark);
            p.Begin(); p.AddCircle(cx - 14, 92, 9); p.AddCircle(cx + 14, 92, 9); p.Stroke(ln.A(0.6f), 2f);
            p.Circle(cx + 56, 80, 3, ((int)Math.Floor(t * 2) & 1) == 0 ? Ak.Red : Col.Hex(0x5a1c18));
            // clutter at the edges
            p.Rect(8, 108, 26, 30, Col.Hex(0x8a6a44), ln, 1.8f, 1.5f); p.Rect(14, 86, 20, 22, Col.Hex(0x9a7a50), ln, 1.8f, 1.5f);
            p.Rect(W - 38, 104, 20, 34, Ak.Hazard.Dark(0.15f), ln, 1.8f, 4); p.Rect(W - 38, 114, 20, 3, ln.A(0.5f));
            p.Rect(W - 76, 50, 26, 18, wd, ln, 1.4f, 1.5f);
            p.Begin(); for (int i = 0; i < 4; i++) { p.MoveTo(W - 72, 54 + i * 3.6f); p.LineTo(W - 54, 54 + i * 3.6f); } p.Stroke(ln, 1.4f, false);
            Floor(p, W, 138, Col.Hex(0x1c2429), Col.Black.A(0.25f));
        }

        static void Wasteland(Painter p, float W, float t, bool day)
        {
            if (day)
            {
                p.Rect(0, 0, W, 200, Col.Hex(0x5a9ac0));
                p.Rect(0, 40, W, 160, Col.Hex(0x86b8cc)); p.Rect(0, 72, W, 128, Col.Hex(0xb8d0c4)); p.Rect(0, 100, W, 100, Col.Hex(0xe8dcae));
            }
            else
            {
                p.Rect(0, 0, W, 200, Col.Hex(0x4a3a5a));
                p.Rect(0, 40, W, 160, Col.Hex(0x8a4a5a)); p.Rect(0, 72, W, 128, Col.Hex(0xd8784a)); p.Rect(0, 100, W, 100, Col.Hex(0xf0b060));
            }
            float sx = day ? W * 0.3f : W * 0.68f, sy = day ? 46 : 108;
            p.Circle(sx, sy, 44, Col.Hex(0xfff2b0, 0.2f)); p.Circle(sx, sy, 26, Col.Hex(0xfff2b0));
            // clouds
            p.Begin(); var r = new Rng(0xc10dd5u);
            for (float x0 = 30; x0 < W; x0 += 150) { float x = (x0 + r.Range(-20f, 20f) + t * 2 + W) % W, y = r.Range(20f, 62f); p.AddEllipse(x, y, 34, 5); p.AddEllipse(x + 14, y - 4, 18, 5); }
            p.Fill(day ? Col.White.A(0.6f) : Col.Hex(0x2a1c34, 0.45f));
            // what is left of town
            p.Begin(); r = new Rng(0xc177u);
            float bx = -10;
            while (bx < W - 16)
            {
                float bw = r.Range(14f, 34f), bh = r.Range(14f, 62f);
                if (r.Chance(0.25f)) { bx += r.Range(20f, 50f); continue; }
                p.AddPoly(bx, 132, bx, 132 - bh, bx + bw * 0.3f, 128 - bh, bx + bw * 0.5f, 138 - bh, bx + bw * 0.8f, 132 - bh, bx + bw, 142 - bh, bx + bw, 132);
                bx += bw + r.Range(2f, 14f);
            }
            p.Fill(day ? Col.Hex(0x6a7a84) : Col.Hex(0x5a3a4a));
            // dunes
            p.Begin(); p.MoveTo(-4, 200); p.LineTo(-4, 130);
            for (float x = 0; x < W + 4; x += 60) p.CubicTo(Math.Min(x + 15, W + 4), 118, Math.Min(x + 40, W + 4), 142, Math.Min(x + 60, W + 4), 128 + ((int)(x / 60) % 2) * 6);
            p.LineTo(W + 4, 200); p.Close(); p.Fill(Col.Hex(0x9a6a44));
            p.Rect(0, 140, W, 60, Col.Hex(0xb8875a)); p.Rect(0, 140, W, 3, Col.Hex(0xd8a878));
            p.Begin(); r = new Rng(0x9e77u); for (float x = 10; x < W; x += r.Range(20f, 60f)) p.AddEllipse(x, r.Range(150f, 194f), r.Range(4f, 12f), 1.8f); p.Fill(Col.Hex(0x8a5a3a, 0.7f));
            p.Begin(); p.AddLines(W * 0.3f, 152, W * 0.34f, 162, W * 0.31f, 170, W * 0.36f, 184); p.AddLines(W * 0.34f, 162, W * 0.4f, 160); p.AddLines(W * 0.72f, 150, W * 0.7f, 164, W * 0.74f, 176); p.Stroke(Col.Hex(0x6a4028, 0.7f), 1.6f);
            // dead tree, bent sign, a boot
            Col ink = Col.Hex(0x2a1c1c);
            p.Begin(); p.AddTaper(12, 4, 0, 34, 148, 30, 110, 38, 70); p.AddTaper(5, 1.4f, 0, 32, 112, 12, 94, 6, 72); p.AddTaper(4.4f, 1.2f, 0, 35, 92, 56, 80, 62, 60); p.AddTaper(2.4f, 1, 0, 14, 96, 2, 96); p.Paint(Col.Hex(0x4a3428), ink, 2f);
            p.Begin(); p.AddLines(W - 44, 150, W - 38, 96); p.Stroke(ink, 5f); p.Stroke(Ak.Steel.Dark(0.2f), 2.4f);
            p.Begin(); p.AddRectRot(W - 38, 90, 46, 22, 9, 2.5f); p.Paint(Col.Hex(0x3f7a5a), ink, 2f);
            p.Begin(); p.AddRectRot(W - 40, 87, 28, 3.6f, 9); p.AddRectRot(W - 36, 94, 20, 3, 9); p.Fill(Ak.Paper.A(0.85f));
            p.Begin(); p.AddBlob(0.4f, W * 0.56f, 190, W * 0.565f, 176, W * 0.585f, 176, W * 0.59f, 184, W * 0.62f, 186, W * 0.62f, 190); p.Paint(Col.Hex(0x4a3428), ink, 1.6f);
        }

        static void LabBack(Painter p, float W, float t)
        {
            Col wall = Col.Hex(0x3b5459), tile = Col.Hex(0x9db8b8), ln = Col.Hex(0x10201f), goo = Col.Hex(0x58d84a);
            p.Rect(0, 0, W, 200, wall);
            p.Rect(0, 0, W, 20, wall.Dark(0.3f));
            p.Rect(0, 96, W, 44, tile);
            p.Begin(); for (float x = 12; x < W; x += 22) { p.MoveTo(x, 96); p.LineTo(x, 138); } p.MoveTo(0, 117); p.LineTo(W, 117); p.Stroke(Col.Hex(0x5a7a7a, 0.5f), 1.2f, false);
            p.Rect(0, 92, W, 5, Ak.Glow.A(0.8f));
            // strip lights
            for (float x = W * 0.5f - 180; x < W - 28; x += 120)
            {
                if (x < 28) continue;
                p.Begin(); p.AddPoly(x - 26, 24, x + 26, 24, Math.Min(x + 60, W + 20), 138, Math.Max(x - 60, -20), 138); p.Fill(Col.White.A(0.045f));
                p.Rect(x - 26, 19, 52, 5, Col.Hex(0xe8fff0), ln, 1.2f, 2);
            }
            // specimen tanks either side
            float bob = Ak.Wave(t, 3.2f) * 2;
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? 18 : W - 78;
                p.Circle(x + 30, 84, 54, goo.A(0.1f));
                p.Rect(x, 30, 60, 108, goo.A(0.55f), ln, 2.2f, 8);
                p.Begin(); p.AddBlob(0.5f, x + 18, 100 + bob, x + 20, 76 + bob, x + 30, 66 + bob, x + 42, 76 + bob, x + 44, 100 + bob, x + 30, 112 + bob); p.Fill(Col.Hex(0x1f5a2a, 0.75f));
                p.Circle(x + 30 + (i == 0 ? 3 : -3), 84 + bob, 6, Col.Hex(0xf4ff9a, 0.9f)); p.Circle(x + 30 + (i == 0 ? 5 : -5), 84 + bob, 2.6f, ln);
                p.Begin(); p.AddCircle(x + 14, 60 - (t * 9) % 20, 2); p.AddCircle(x + 48, 110 - (t * 7 + 6) % 30, 2.6f); p.AddCircle(x + 44, 52, 1.6f); p.Fill(Col.White.A(0.4f));
                p.Rect(x + 6, 36, 6, 70, Col.White.A(0.22f), 3);
                p.Rect(x - 4, 22, 68, 11, Ak.Steel, ln, 1.8f, 2.5f); p.Rect(x - 4, 130, 68, 10, Ak.Steel, ln, 1.8f, 2.5f);
            }
            // the whiteboard nobody rubs out, and readouts
            float cx = W * 0.5f;
            p.Rect(cx - 54, 34, 108, 52, Col.Hex(0xe8eef2), ln, 2f, 2);
            p.Begin(); p.AddCurve(cx - 44, 70, cx - 30, 48, cx - 16, 66, cx - 2, 44); p.Stroke(Ak.Blue, 2f);
            p.Begin(); p.AddCircle(cx + 24, 56, 11); p.AddLines(cx + 32, 64, cx + 42, 76); p.Stroke(Ak.Red, 2.2f);
            p.Begin(); p.AddRect(cx - 44, 40, 30, 2.6f); p.AddRect(cx + 8, 76, 22, 2.6f); p.Fill(Col.Hex(0x4a5560));
            p.Rect(cx - 92, 46, 28, 20, Col.Hex(0x10261f), ln, 1.6f, 2); p.Begin(); p.AddLines(cx - 88, 58, cx - 82, 58, cx - 79, 51, cx - 75, 62, cx - 72, 58, cx - 68, 58); p.Stroke(Ak.Glow, 1.5f);
            p.Rect(cx + 64, 46, 28, 20, Col.Hex(0x10261f), ln, 1.6f, 2); p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(cx + 68 + i * 5.4f, 60 - i * 3, 3.6f, 3 + i * 3); p.Fill(Ak.Hazard);
            Floor(p, W, 138, Col.Hex(0x22363a), Col.Hex(0x9be564, 0.1f));
            p.Begin(); p.AddPoly(cx - 90, 141, cx - 30, 141, cx - 70, 200, cx - 150, 200); p.AddPoly(cx + 40, 141, cx + 70, 141, cx + 120, 200, cx + 76, 200); p.Fill(Col.White.A(0.04f));
        }

        static void Boss(Painter p, float W, float t)
        {
            Col ln = Col.Hex(0x08060c), red = Col.Hex(0xff3b2f);
            float cx = W * 0.5f, pu = 0.85f + 0.15f * Ak.Wave(t, 1.8f);
            p.Rect(0, 0, W, 200, Col.Hex(0x140a1e));
            p.Ellipse(cx, 74, Math.Min(150, W * 0.56f), 92, Col.Hex(0x5a1028, 0.35f)); p.Ellipse(cx, 74, Math.Min(100, W * 0.4f), 80, Col.Hex(0x8a1828, 0.3f * pu)); p.Circle(cx, 74, 60, red.A(0.22f * pu));
            // the machine it lives in
            p.Begin(); p.AddPoly(cx - 150, 140, cx - 110, 14, cx - 74, 0, cx + 74, 0, cx + 110, 14, cx + 150, 140); p.Paint(Col.Hex(0x1e1828), ln, 2.4f);
            p.Begin(); for (int i = -3; i <= 3; i++) { if (i == 0) continue; p.MoveTo(cx + i * 30, 4); p.LineTo(cx + i * 38, 140); } p.Stroke(ln.A(0.7f), 1.6f, false);
            p.Begin(); p.AddRingSeg(cx, 74, 46, 58, 200, 340); p.AddRingSeg(cx, 74, 46, 58, 20, 160); p.Paint(Col.Hex(0x3a3048), ln, 2f);
            p.Circle(cx, 74, 40, Col.Hex(0x0c0810), ln, 2.4f);
            // the eye
            p.Begin(); p.MoveTo(cx - 34, 74); p.QuadTo(cx - 34, 74, cx, 44, cx + 34, 74); p.QuadTo(cx + 34, 74, cx, 104, cx - 34, 74); p.Close(); p.Fill(Col.Hex(0x3a0c14));
            float look = Ak.Wave(t, 5f) * 6;
            p.Circle(cx + look, 74, 15 * pu, red); p.Circle(cx + look, 74, 6, Col.Hex(0x1a0408)); p.Circle(cx + look - 5, 68, 3, Col.Hex(0xffd0b0, 0.9f));
            p.Begin(); p.AddLines(cx - 40, 50, cx + 30, 60); p.Stroke(ln, 5f);
            // cables
            p.Begin();
            for (int i = 0; i < 6; i++) { float x = cx + (i - 2.5f) * 70 - 25, sag = 30 + (i * 37) % 40; if (x < -10 || x + 50 > W + 10) continue; p.AddCurve(x, 0, x + 10, sag, x + 34, sag + 16, x + 50, 0); }
            p.Stroke(ln, 4.4f); p.Stroke(Col.Hex(0x3a3048), 2f);
            // searchlights
            p.Begin(); p.AddPoly(20, 0, 44, 0, cx - 20, 140, cx - 110, 140); p.AddPoly(W - 20, 0, W - 44, 0, cx + 20, 140, cx + 110, 140); p.Fill(red.A(0.06f));
            // warning strips and the floor
            p.Rect(0, 132, W, 8, Ak.Hazard.Dark(0.25f));
            p.Begin(); for (float x = -6; x < W; x += 16) p.AddPoly(x, 140, x + 8, 140, x + 15, 132, x + 7, 132); p.Fill(ln);
            Floor(p, W, 140, Col.Hex(0x1a1420), red.A(0.22f));
            p.Begin(); p.AddEllipse(cx, 172, 150, 22); p.Fill(red.A(0.1f * pu));
            p.Begin(); for (int i = 0; i < 2; i++) { float x = i == 0 ? 24 : W - 24; p.AddRect(x - 9, 60, 18, 80, 2); } p.Paint(Col.Hex(0x1e1828), ln, 2f);
            p.Begin(); for (int i = 0; i < 2; i++) { float x = i == 0 ? 24 : W - 24; for (int j = 0; j < 4; j++) p.AddCircle(x, 72 + j * 16, 3.4f); } p.Fill(((int)Math.Floor(t * 3) & 1) == 0 ? red : red.Dark(0.5f));
        }
    }
}
