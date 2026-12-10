using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  Room interiors for the cross-section view. Everything is authored in a space 110
    //  units tall (one grid cell is 110 x 110, so a unit is a pixel at the usual zoom) and
    //  W = 110 * cells wide. The floor line is at y = 96. Props hug the side thirds and the
    //  back wall; the middle of the floor is left clear because the UI stands staff there.
    //  This file: the shell, the states, the prop library. The rooms are in RoomArt.Rooms.cs,
    //  rock / cavity / surface / lift in RoomArt.Cells.cs.
    // =====================================================================================

    public static partial class RoomArt
    {
        internal static void RoomImpl(Painter p, float w, float h, string roomDefId, int level, ThemeDef theme, float t, string state)
        {
            if (p == null || !(w > 0) || !(h > 0) || !Ak.Finite(w) || !Ak.Finite(h)) return;
            float u = h / 110f;
            var r = new Rm(p, w / u, Ak.Safe(t, 0), level < 1 ? 1 : level > 5 ? 5 : level, theme, roomDefId ?? "");
            p.Save(); p.Scale(u);
            r.Paint(state ?? "ok");
            p.Restore();
        }

        internal sealed class Pal
        {
            public readonly Col wall, wallD, trim, floor, light, rock, accent, line;
            public Pal(ThemeDef th)
            {
                wall = Ak.Parse(th != null ? th.wall : null, Col.Hex(0x3b4a54));
                wallD = Ak.Parse(th != null ? th.wallDark : null, Col.Hex(0x26323a));
                trim = Ak.Parse(th != null ? th.trim : null, Col.Hex(0xe9b44c));
                floor = Ak.Parse(th != null ? th.floor : null, Col.Hex(0x1c2429));
                light = Ak.Parse(th != null ? th.light : null, Col.Hex(0xc8ffb0));
                rock = Ak.Parse(th != null ? th.rock : null, Col.Hex(0x3a2f2a));
                accent = Ak.Parse(th != null ? th.accent : null, Col.Hex(0x9be564));
                line = Col.Lerp(wallD, Col.Hex(0x07090d), 0.6f);
            }
        }

        sealed partial class Rm
        {
            const float F = 96f, LW = 1.5f;
            readonly Painter p; readonly float W, t; readonly int lv; readonly string id, cat;
            readonly Pal c; readonly Col ln;
            bool lampsOff;

            public Rm(Painter painter, float width, float time, int level, ThemeDef theme, string roomId)
            {
                p = painter; W = width; t = time; lv = level; id = roomId; c = new Pal(theme); ln = c.line;
                var def = RoomData.Get(roomId);
                cat = def != null ? (def.cat ?? "infra") : "infra";
            }

            public void Paint(string state)
            {
                if (state == "building") { Building(); return; }
                lampsOff = state == "off";
                Shell();
                WallShade();
                Props();
                if (lv >= 5) Prestige();
                LightPass();
                if (state == "upgrading") Upgrading();
                else if (state == "damaged") Damaged();
                else if (state == "off") Off();
                Frame();
            }

            static Col Line(Col k) { return Col.Lerp(k, Col.Hex(0x0b0d12), 0.68f); }
            float Pulse(float period, float lo = 0.6f) { return lo + (1 - lo) * (0.5f + 0.5f * Ak.Wave(t, period)); }
            bool Blink(float hz, int phase = 0) { return (((int)Math.Floor(t * hz) + phase) & 1) == 0; }

            // ------------------------------------------------------------------ shell

            void Shell()
            {
                bool sci = cat == "science", mil = cat == "military", life = cat == "life";
                Col low = sci ? Col.Lerp(c.wall, Col.White, 0.3f) : life ? Col.Lerp(c.wall, Ak.Wood, 0.42f) : c.wall.Dark(0.14f);
                p.Rect(0, 0, W, 110, c.wallD);
                p.Rect(2, 3, W - 4, 93, c.wall);
                p.Rect(2, 66, W - 4, 30, low);
                // seams
                p.Begin();
                int n = Math.Max(1, (int)Math.Round(W / 55f));
                for (int i = 1; i < n; i++) { float x = W * i / n; p.MoveTo(x, 3); p.LineTo(x, sci || life ? 66 : 96); }
                if (sci) { for (float x = 13; x < W - 4; x += 13.6f) { p.MoveTo(x, 66); p.LineTo(x, 96); } p.MoveTo(2, 81); p.LineTo(W - 2, 81); }
                if (life) { for (float x = 12; x < W - 4; x += 11) { p.MoveTo(x, 68); p.LineTo(x, 96); } }
                p.Stroke(c.wallD.A(sci ? 0.3f : 0.5f), 1.1f, false);
                // dado rail
                if (mil)
                {
                    p.Rect(2, 63.5f, W - 4, 4.5f, Ak.Hazard);
                    p.Begin(); for (float x = 2; x < W - 6; x += 9) p.AddPoly(x + 1, 68, x + 5.5f, 68, x + 8.5f, 63.5f, x + 4, 63.5f); p.Fill(Ak.HazardDark);
                }
                else p.Rect(2, 64.5f, W - 4, 2.6f, sci ? c.accent.A(0.75f) : life ? c.trim.A(0.85f) : c.trim.A(0.55f));
                if (cat == "infra")
                {
                    // conduit along the top with clamps, rivets on the panels
                    p.Rect(2, 9, W - 4, 3.4f, c.wallD.Light(0.12f), ln.A(0.6f), 0.9f);
                    p.Begin(); for (int i = 0; i < n; i++) p.AddRect(W * (i + 0.5f) / n - 2, 8, 4, 5.4f, 1); p.Fill(c.trim.A(0.7f));
                    p.Begin(); for (int i = 0; i < n; i++) { float x = W * i / n; p.AddCircle(x + 5, 20, 0.9f); p.AddCircle(x + 5, 60, 0.9f); p.AddCircle(x + 50, 20, 0.9f); p.AddCircle(x + 50, 60, 0.9f); } p.Fill(c.wallD.A(0.7f));
                }
                // floor: lit at the back edge, falling off towards the viewer
                p.VRamp(0, F, W, 110 - F, c.floor.Light(0.06f), c.floor.Dark(0.32f), 3);
                p.Rect(0, F, W, 2.2f, c.floor.Light(0.24f));
                p.Begin(); for (float x = 20; x < W; x += 27.5f) { p.MoveTo(x, F + 2.2f); p.LineTo(x - 5, 110); } p.Stroke(Col.Black.A(0.22f), 1f, false);
                Lamps();
            }

            void Lamps()
            {
                int n = Math.Max(1, (int)Math.Round(W / 110f));
                bool flicker = id == "corridor" && t > 0 && ((int)Math.Floor(t * 7) % 9 == 3 || (int)Math.Floor(t * 7) % 9 == 5);
                bool on = !lampsOff && !flicker;
                for (int i = 0; i < n; i++)
                {
                    float x = W * (i + 0.5f) / n;
                    p.Rect(x - 15, 3, 30, 3.6f, on ? c.light : c.wallD.Light(0.1f), ln, 1f, 1.4f);
                    if (on) p.Rect(x - 12, 6.2f, 24, 1f, Col.White.A(0.75f));
                }
            }

            // ------------------------------------------------------------------ light

            /// <summary>The colour the ceiling lamps throw: the theme's light, warmed so rooms feel lived in.</summary>
            Col LampColour() { return Col.Lerp(c.light, Col.Hex(0xfff0c8), 0.5f); }

            float[] LampXs()
            {
                int n = Math.Max(1, (int)Math.Round(W / 110f));
                var xs = new float[n];
                for (int i = 0; i < n; i++) xs[i] = W * (i + 0.5f) / n;
                return xs;
            }

            /// <summary>Ambient occlusion on the back wall: shadow under the ceiling, in the corners and along the skirting.</summary>
            void WallShade()
            {
                Col shade = Col.Hex(0x05070b);
                p.EdgeShade(2, 3, W - 4, 44, Lighting.Top, shade.A(0.5f), 4, 1.5f);
                p.Vignette(2, 3, W - 4, F - 3, 22, shade.A(0.42f), 4, 1.7f);
                // contact shadow where the wall meets the floor
                p.EdgeShade(2, F - 9, W - 4, 9, Lighting.Bottom, shade.A(0.35f), 2, 1.2f);
            }

            /// <summary>Volumetric beams from the ceiling lamps, a pool of light on the floor, halos round the fittings
            /// and a soft wash on the wall behind. Painted after the props so the light falls across them.</summary>
            void LightPass()
            {
                if (lampsOff) return;
                Col lc = LampColour();
                var xs = LampXs();
                var wall = new float[xs.Length * 2];
                var pool = new float[xs.Length * 2];
                var halo = new float[xs.Length * 2];
                for (int i = 0; i < xs.Length; i++)
                {
                    wall[i * 2] = xs[i]; wall[i * 2 + 1] = 46;
                    pool[i * 2] = xs[i]; pool[i * 2 + 1] = F + 1.5f;
                    halo[i * 2] = xs[i]; halo[i * 2 + 1] = 6;
                }
                p.Glows(wall, 58, 50, lc.A(0.1f), 3, 1.3f);
                p.Beams(xs, 6.4f, F, 15, 50, lc.A(0.17f), 3, 1.1f);
                p.Glows(pool, 50, 8, lc.A(0.38f), 3, 1.4f);
                p.Glows(halo, 30, 13, lc.A(0.5f), 3, 1.8f);
            }

            /// <summary>The room's casing: a dark concrete frame with a bevel, so every room reads as a lit box set into the rock.</summary>
            void Frame()
            {
                p.Begin(); p.AddRect(0, 0, W, 3); p.AddRect(0, 0, 2, 110); p.AddRect(W - 2, 0, 2, 110); p.Fill(ln);
                // inner bevel: light catches the top lip, the sides fall into shadow
                p.Begin(); p.AddRect(2, 3, W - 4, 1.1f); p.Fill(Col.White.A(0.13f));
                p.Begin(); p.AddRect(2, 4.1f, 1.2f, F - 4.1f); p.AddRect(W - 3.2f, 4.1f, 1.2f, F - 4.1f); p.Fill(Col.Black.A(0.28f));
                // the floor slab's front edge
                p.Rect(0, 106.6f, W, 3.4f, Col.Black.A(0.42f));
                p.Rect(0, 106.6f, W, 0.9f, Col.White.A(0.08f));
            }

            /// <summary>Level 5 rooms get brass corner plates and a star: the facility is proud of these.</summary>
            void Prestige()
            {
                p.Begin(); p.AddPoly(2, 3, 14, 3, 2, 15); p.AddPoly(W - 2, 3, W - 14, 3, W - 2, 15); p.Paint(Ak.Gold, Col.Hex(0x7a5310), 1f);
                p.Begin(); p.AddStar(6, 7, 2.6f, 1.1f, 5); p.AddStar(W - 6, 7, 2.6f, 1.1f, 5); p.Fill(Col.Hex(0x7a5310));
            }

            // ------------------------------------------------------------------ states

            void Building()
            {
                p.Rect(0, 0, W, 110, c.wallD);
                p.Rect(2, 3, W - 4, 93, c.wallD.Light(0.06f));
                // bare studs
                p.Begin(); for (float x = 14; x < W - 6; x += 18) { p.MoveTo(x, 3); p.LineTo(x, F); } p.MoveTo(2, 40); p.LineTo(W - 2, 40); p.Stroke(c.wall.A(0.5f), 2f, false);
                p.Rect(0, F, W, 14, c.floor);
                p.Rect(0, F, W, 2.2f, c.floor.Light(0.2f));
                // scaffold
                float a = W * 0.14f, b = W * 0.86f;
                p.Begin(); p.AddLines(a, F, a, 18); p.AddLines(b, F, b, 18); p.AddLines(a, 72, b, 40); p.Stroke(ln, 3.4f, false); p.Stroke(Ak.Steel, 1.8f, false);
                p.Begin(); p.AddRect(a - 5, 38, b - a + 10, 3.6f, 1); p.AddRect(a - 5, 70, b - a + 10, 3.6f, 1); p.Paint(Ak.Wood, Ak.WoodDark.Dark(0.4f), 1.1f);
                // a bucket and a tin of paint left on the plank
                p.Begin(); p.AddRoundPoly(1, a + 8, 38, a + 16, 38, a + 15, 30, a + 9, 30); p.Paint(Ak.Steel, ln, 1.1f);
                p.Begin(); p.AddArc(a + 12, 30.5f, 3.4f, 190, 350); p.Stroke(ln, 1f);
                // hazard tape
                Tape(4, 22, W - 4, 58); Tape(4, 60, W - 4, 20);
                Cone(W * 0.5f + 14, F + 6, 1.1f);
                // bricks
                float bx = W * 0.5f - 26;
                p.Begin(); p.AddRect(bx, F - 5, 11, 5, 0.8f); p.AddRect(bx + 11.5f, F - 5, 11, 5, 0.8f); p.AddRect(bx + 5.5f, F - 10.5f, 11, 5, 0.8f); p.Paint(Col.Hex(0xb5553a), Col.Hex(0x4a1c10), 1f);
                // dust
                float d = (t * 0.2f) % 1f;
                p.Begin(); for (int i = 0; i < 5; i++) p.AddCircle(W * (0.2f + i * 0.15f), 30 + ((i * 37) % 40 + d * 20) % 50, 0.9f); p.Fill(Col.White.A(0.25f));
                Frame();
            }

            void Tape(float x1, float y1, float x2, float y2)
            {
                p.Begin(); p.MoveTo(x1, y1); p.LineTo(x2, y2); p.Stroke(Ak.HazardDark, 6.4f, false); p.Stroke(Ak.Hazard, 5f, false);
                float len = (float)Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1)), ux = (x2 - x1) / len, uy = (y2 - y1) / len;
                p.Begin();
                for (float s = 5; s < len - 6; s += 11)
                {
                    float ax = x1 + ux * s, ay = y1 + uy * s, bx = x1 + ux * (s + 4.5f), by = y1 + uy * (s + 4.5f);
                    p.AddPoly(ax - uy * 2.5f + ux * 2.2f, ay + ux * 2.5f + uy * 2.2f, bx - uy * 2.5f + ux * 2.2f, by + ux * 2.5f + uy * 2.2f, bx + uy * 2.5f - ux * 2.2f, by - ux * 2.5f - uy * 2.2f, ax + uy * 2.5f - ux * 2.2f, ay - ux * 2.5f - uy * 2.2f);
                }
                p.Fill(Ak.HazardDark);
            }

            void Upgrading()
            {
                float a = W - 30, b = W - 6;
                p.Begin(); p.AddLines(a, F + 2, a, 14); p.AddLines(b, F + 2, b, 14); p.AddLines(a, 58, b, 30); p.Stroke(ln, 3.2f, false); p.Stroke(Ak.Steel, 1.7f, false);
                p.Begin(); p.AddRect(a - 4, 28, b - a + 8, 3.4f, 1); p.AddRect(a - 4, 58, b - a + 8, 3.4f, 1); p.Paint(Ak.Wood, Ak.WoodDark.Dark(0.4f), 1.1f);
                Tape(2, 14, 34, 3.5f);
                // the "improvements in progress" arrow
                bool on = Blink(2);
                p.Rect(a + 3, 36, 18, 18, on ? Ak.Hazard : Ak.Hazard.Dark(0.3f), Ak.HazardDark, 1.3f, 2);
                p.Begin(); p.AddPoly(a + 12, 39, a + 18, 46, a + 14.2f, 46, a + 14.2f, 51.5f, a + 9.8f, 51.5f, a + 9.8f, 46, a + 6, 46); p.Fill(Ak.HazardDark);
                Cone(a - 8, F + 6, 1f);
            }

            void Damaged()
            {
                bool flash = Blink(3);
                p.Rect(2, 3, W - 4, 93, Ak.Red.A(flash ? 0.1f : 0.04f));
                // scorch marks and cracks
                p.Begin(); p.AddBlob(0.5f, W * 0.22f, 30, W * 0.22f + 13, 22, W * 0.22f + 24, 31, W * 0.22f + 19, 45, W * 0.22f + 5, 44); p.AddBlob(0.5f, W * 0.7f, 70, W * 0.7f + 14, 64, W * 0.7f + 22, 76, W * 0.7f + 9, 84); p.Fill(Col.Black.A(0.38f));
                p.Begin();
                p.AddLines(W * 0.5f, 3, W * 0.5f - 5, 15, W * 0.5f + 3, 24, W * 0.5f - 4, 37, W * 0.5f + 1, 46);
                p.AddLines(W * 0.5f - 5, 15, W * 0.5f - 15, 21); p.AddLines(W * 0.5f + 3, 24, W * 0.5f + 12, 27);
                p.AddLines(W - 10, F, W - 18, 84, W - 13, 76, W - 22, 66);
                p.AddLines(8, 50, 16, 55, 13, 63, 22, 69);
                p.Stroke(Col.Hex(0x07090d, 0.8f), 1.5f);
                // a ceiling panel hanging by one corner, with a loose cable
                p.Begin(); p.AddPoly(W * 0.3f, 3, W * 0.3f + 5, 3, W * 0.3f + 17, 21, W * 0.3f + 12, 23); p.Paint(c.wallD.Light(0.1f), ln, 1.1f);
                float sw = Ak.Wave(t, 1.3f) * 3;
                p.Begin(); p.AddCurve(W * 0.62f, 3, W * 0.62f + 2, 16, W * 0.62f - 3 + sw, 27, W * 0.62f + sw, 35); p.Stroke(Ak.Ink, 2f);
                p.Begin(); p.AddBolt(W * 0.62f + sw, 40, 6 * Pulse(0.2f), 9); p.AddBolt(W * 0.22f + 12, 18, 5, 8 * Pulse(0.27f)); p.Paint(Ak.Hazard, Col.Hex(0x7a5a00), 0.8f);
                // smoke
                float s = (t * 0.35f) % 1f;
                p.Begin(); for (int i = 0; i < 3; i++) { float k = (s + i / 3f) % 1f; p.AddCircle(W * 0.7f + 10 + Ak.Sin(k * 300) * 4, 64 - k * 44, 4 + k * 6); } p.Fill(Col.Hex(0x9aa0a6, 0.28f));
                // rubble
                p.Begin(); p.AddPoly(W * 0.16f, F + 5, W * 0.16f + 5, F - 2, W * 0.16f + 11, F + 5); p.AddPoly(W * 0.16f + 9, F + 6, W * 0.16f + 13, F + 1, W * 0.16f + 18, F + 6); p.AddPoly(W * 0.8f, F + 7, W * 0.8f + 4, F + 2, W * 0.8f + 9, F + 7); p.Paint(c.wall.Dark(0.2f), ln, 1f);
            }

            void Off()
            {
                p.Rect(0, 0, W, 110, Col.Hex(0x05070c, 0.64f));
                float x = W * 0.5f, y = 26;
                p.Circle(x, y, 10.5f, Col.Hex(0x12161c), Ak.Red.A(0.9f), 1.6f);
                p.Begin(); p.AddBolt(x, y, 8, 13); p.Fill(Col.Hex(0x59636e));
                p.Begin(); p.MoveTo(x - 7.4f, y + 7.4f); p.LineTo(x + 7.4f, y - 7.4f); p.Stroke(Ak.Red, 1.8f);
            }

            // ------------------------------------------------------------------ prop library

            void Box(float x, float y, float w, float h, Col k, float r = 1.5f) { p.Rect(x, y, w, h, k, Line(k), LW, r); }

            /// <summary>kind: 0 text, 1 graph, 2 radar, 3 heartbeat, 4 map, 5 car park, 6 eye, 7 bars, 8 code rain, 9 static.</summary>
            void Screen(float x, float y, float w, float h, Col glow, int kind, int phase = 0)
            {
                p.Rect(x, y, w, h, Col.Hex(0x232b33), Col.Hex(0x0b0e12), LW, 2);
                p.Rect(x + 1.6f, y + 1.6f, w - 3.2f, h - 3.2f, lampsOff ? Col.Hex(0x10151a) : Col.Lerp(Col.Hex(0x0c1418), glow, 0.14f), 1);
                if (lampsOff) return;
                float ix = x + 3.2f, iy = y + 3.4f, iw = w - 6.4f, ih = h - 6.8f, cx = x + w * 0.5f, cy = y + h * 0.5f;
                p.Begin();
                switch (kind)
                {
                    case 1: p.AddLines(ix, iy + ih * 0.85f, ix + iw * 0.25f, iy + ih * 0.5f, ix + iw * 0.45f, iy + ih * 0.7f, ix + iw * 0.72f, iy + ih * 0.15f, ix + iw, iy + ih * 0.4f); p.Stroke(glow, 1.2f); break;
                    case 2:
                    {
                        float r = Math.Min(iw, ih) * 0.5f, a = t * 120 + phase * 70;
                        p.AddCircle(cx, cy, r); p.AddCircle(cx, cy, r * 0.5f); p.MoveTo(cx, cy); p.LineTo(cx + r * Ak.Cos(a), cy + r * Ak.Sin(a)); p.Stroke(glow, 1f);
                        p.Circle(cx + r * 0.45f, cy - r * 0.3f, 1.2f, Blink(2, phase) ? glow.Light(0.5f) : glow);
                        break;
                    }
                    case 3:
                    {
                        float b = Ak.Wave(t, 0.9f, phase * 0.3f) * ih * 0.08f;
                        p.AddLines(ix, cy, ix + iw * 0.3f, cy, ix + iw * 0.4f, iy + b, ix + iw * 0.52f, iy + ih, ix + iw * 0.62f, cy, ix + iw, cy); p.Stroke(glow, 1.2f);
                        break;
                    }
                    case 4:
                        p.AddBlob(0.5f, ix + iw * 0.1f, iy + ih * 0.5f, ix + iw * 0.3f, iy + ih * 0.15f, ix + iw * 0.5f, iy + ih * 0.4f, ix + iw * 0.4f, iy + ih * 0.85f); p.AddBlob(0.5f, ix + iw * 0.6f, iy + ih * 0.3f, ix + iw * 0.9f, iy + ih * 0.2f, ix + iw * 0.85f, iy + ih * 0.7f, ix + iw * 0.65f, iy + ih * 0.8f);
                        p.Fill(glow.A(0.55f));
                        p.Circle(ix + iw * 0.32f, iy + ih * 0.45f, 1.4f, Blink(2, phase) ? Ak.Red : Ak.Hazard);
                        break;
                    case 5:
                        p.AddLines(ix, iy + ih * 0.35f, ix + iw, iy + ih * 0.35f);
                        for (int i = 0; i < 4; i++) { p.MoveTo(ix + iw * (0.2f + i * 0.2f), iy + ih * 0.35f); p.LineTo(ix + iw * (0.05f + i * 0.3f), iy + ih); }
                        p.Stroke(glow.A(0.8f), 0.9f);
                        break;
                    case 6:
                        p.AddCircle(cx, cy, Math.Min(iw, ih) * 0.42f); p.Stroke(glow, 1.2f);
                        p.Circle(cx + Ak.Wave(t, 3.3f, phase * 0.2f), cy, Math.Min(iw, ih) * 0.18f, glow);
                        break;
                    case 7:
                        for (int i = 0; i < 4; i++) { float bh = ih * (0.3f + ((i * 37 + phase * 11) % 7) / 10f); p.AddRect(ix + iw * i / 4f + 0.6f, iy + ih - bh, iw / 4f - 1.4f, bh); }
                        p.Fill(glow);
                        break;
                    case 8:
                    {
                        float f = (t * 0.6f + phase * 0.17f) % 1f;
                        for (int i = 0; i < (int)(iw / 3.4f); i++) { float y0 = iy + ((i * 53 + phase * 7) % 10) / 10f * ih * 0.6f + f * ih * 0.3f; p.MoveTo(ix + 1 + i * 3.4f, Math.Max(iy, y0 - ih * 0.3f)); p.LineTo(ix + 1 + i * 3.4f, Math.Min(iy + ih, y0 + ih * 0.2f)); }
                        p.Stroke(glow, 1.1f, false);
                        break;
                    }
                    case 9:
                    {
                        int st = (int)Math.Floor(t * 8) + phase;
                        for (int i = 0; i < 6; i++) { int r = (st * 31 + i * 57) % 97; p.AddRect(ix + (r * 7) % (int)Math.Max(1, iw - 5), iy + (r * 13) % (int)Math.Max(1, ih - 2), 3 + r % 4, 1.4f); }
                        p.Fill(Col.White.A(0.6f));
                        break;
                    }
                    default:
                        for (int i = 0; i * 3.2f < ih - 1; i++) { p.MoveTo(ix, iy + 0.6f + i * 3.2f); p.LineTo(ix + iw * (0.45f + ((i * 37 + phase * 13) % 10) / 20f), iy + 0.6f + i * 3.2f); }
                        p.Stroke(glow, 1.1f, false);
                        break;
                }
            }

            /// <summary>Floor-standing sloped console with a row of buttons. x = left edge.</summary>
            void Console(float x, float w, float h, Col body, Col glow, int screenKind = 0)
            {
                p.Begin(); p.AddRoundPoly(1.5f, x, F + 3, x + w, F + 3, x + w, F - h * 0.55f, x + w - 3, F - h, x + 3, F - h, x, F - h * 0.55f); p.Paint(body, Line(body), LW);
                p.Begin(); p.AddRect(x + 2, F - h * 0.5f, w - 4, 2); p.Fill(body.Dark(0.25f));
                Screen(x + 4, F - h + 3, w - 8, h * 0.36f, glow, screenKind);
                if (lampsOff) return;
                p.Begin(); int n = (int)((w - 8) / 5); for (int i = 0; i < n; i++) if ((i & 1) == 0) p.AddCircle(x + 6.5f + i * 5, F - h * 0.32f, 1.5f); p.Fill(Blink(1.5f) ? Ak.Red : Ak.Hazard);
                p.Begin(); for (int i = 0; i < n; i++) if ((i & 1) == 1) p.AddCircle(x + 6.5f + i * 5, F - h * 0.32f, 1.5f); p.Fill(glow);
            }

            /// <summary>Glass tank: call TankBack, draw the contents, then TankFront. x = left edge, stands on the floor.</summary>
            void TankBack(float x, float w, float h, Col liquid, float fill = 0.82f)
            {
                float top = F + 1 - h;
                p.Rect(x + 1.5f, top + 4, w - 3, h - 9, Col.Hex(0x0e1a1c));
                p.Rect(x + 1.5f, top + 4 + (h - 9) * (1 - fill), w - 3, (h - 9) * fill, liquid.A(0.72f));
                float f = (t * 0.45f) % 1f;
                p.Begin(); for (int i = 0; i < 4; i++) { float k = (f + i * 0.27f) % 1f; p.AddCircle(x + w * (0.22f + ((i * 31) % 7) / 11f), F - 6 - k * (h - 18) * fill, 1.1f + (i % 2) * 0.6f); } p.Fill(Col.White.A(0.4f));
            }

            void TankFront(float x, float w, float h, Col metal)
            {
                float top = F + 1 - h;
                p.Rect(x + 1.5f, top + 4, w - 3, h - 9, Col.White.A(0.06f), Line(metal), LW, 1);
                p.Begin(); p.AddRect(x + 4, top + 8, 2.4f, (h - 18) * 0.7f, 1.2f); p.Fill(Col.White.A(0.3f));
                p.Begin(); p.AddRect(x, top, w, 5.5f, 1.5f); p.AddRect(x - 1, F - 5, w + 2, 7, 1.5f); p.Paint(metal, Line(metal), LW);
            }

            /// <summary>Wall shelves with rows of things. kind: 0 boxes, 1 jars, 2 mugs, 3 bottles, 4 books, 5 tins.</summary>
            void Shelves(float x, float y, float w, int rows, int kind, float gap = 13f)
            {
                for (int r = 0; r < rows; r++)
                {
                    float sy = y + r * gap;
                    int n = Math.Max(1, (int)(w / 7.5f));
                    p.Begin();
                    for (int i = 0; i < n; i++)
                    {
                        float ix = x + 1.5f + i * (w - 3) / n, iw = (w - 3) / n - 1.4f; int v = (i * 7 + r * 5) % 4;
                        if (kind == 1) p.AddRect(ix, sy - 7.5f, iw, 7.5f, 1.6f);
                        else if (kind == 2) { p.AddRect(ix, sy - 5.6f, iw - 1.4f, 5.6f, 1); p.AddRect(ix + iw - 1.6f, sy - 4.4f, 1.8f, 2.8f, 0.8f); }
                        else if (kind == 3) { p.AddRect(ix + 0.6f, sy - 6.5f - v, iw - 1.6f, 6.5f + v, 1.2f); p.AddRect(ix + iw * 0.5f - 1.2f, sy - 9.5f - v, 1.6f, 3.2f); }
                        else if (kind == 4) p.AddRect(ix, sy - 6.5f - v * 0.9f, iw, 6.5f + v * 0.9f);
                        else if (kind == 5) p.AddRect(ix, sy - 6, iw, 6, 0.8f);
                        else p.AddRect(ix, sy - 5.5f - (v % 2) * 2.5f, iw, 5.5f + (v % 2) * 2.5f, 0.6f);
                    }
                    Col k = kind == 1 ? Col.Hex(0xbfe9d0, 0.85f) : kind == 2 ? Col.Hex(0xf1ede2) : kind == 3 ? Col.Lerp(Col.Hex(0x5f8a4a), c.accent, 0.3f) : kind == 4 ? Col.Lerp(Ak.Red, c.trim, (r % 2) * 0.7f) : kind == 5 ? Ak.SteelLight : Col.Lerp(Ak.Wood, Ak.Paper, 0.35f + (r % 2) * 0.2f);
                    p.Paint(k, Line(k).A(0.85f), 1f);
                    // labels / contents
                    p.Begin();
                    for (int i = 0; i < n; i++)
                    {
                        float ix = x + 1.5f + i * (w - 3) / n, iw = (w - 3) / n - 1.4f;
                        if (kind == 1) p.AddCircle(ix + iw * 0.5f, sy - 3.4f, 1.6f);
                        else if (kind == 5 || kind == 0) p.AddRect(ix + 1, sy - 4, iw - 2, 1.6f);
                        else if (kind == 2) p.AddRect(ix + 1, sy - 4, iw - 3.4f, 1.4f);
                    }
                    p.Fill(kind == 1 ? Col.Hsl(100 + r * 90, 0.6f, 0.45f) : kind == 5 ? Ak.Red : kind == 2 ? Ak.Stamp : Col.White.A(0.8f));
                    p.Rect(x, sy, w, 2.2f, Ak.WoodDark, Line(Ak.WoodDark), 0.9f);
                }
            }

            void Crate(float x, float y, float s, Col k)
            {
                p.Rect(x, y - s, s, s, k, Line(k), LW, 1);
                p.Begin(); p.AddLines(x + 1.5f, y - s + 1.5f, x + s - 1.5f, y - 1.5f); p.AddLines(x + s - 1.5f, y - s + 1.5f, x + 1.5f, y - 1.5f); p.Stroke(Line(k).A(0.55f), 1.1f);
            }

            void Barrel(float x, float y, float w, float h, Col k, bool trefoil = false)
            {
                p.Rect(x, y - h, w, h, k, Line(k), LW, 2.4f);
                p.Begin(); p.AddRect(x, y - h * 0.72f, w, 1.6f); p.AddRect(x, y - h * 0.3f, w, 1.6f); p.Fill(Line(k).A(0.5f));
                if (trefoil) Trefoil(x + w * 0.5f, y - h * 0.5f, Math.Min(w, h) * 0.26f, Ak.Ink);
            }

            void Trefoil(float x, float y, float r, Col k)
            {
                p.Begin(); for (int i = 0; i < 3; i++) p.AddSector(x, y, r, -120 + i * 120, -60 + i * 120); p.Fill(k);
                p.Circle(x, y, r * 0.26f, k);
            }

            void Locker(float x, int n, float w, float h, Col k)
            {
                for (int i = 0; i < n; i++)
                {
                    Box(x + i * w, F + 1 - h, w, h, k);
                }
                p.Begin(); for (int i = 0; i < n; i++) { for (int j = 0; j < 3; j++) p.AddRect(x + i * w + w * 0.25f, F + 5 - h + j * 2.6f, w * 0.5f, 1.1f); p.AddRect(x + i * w + w * 0.72f, F - h * 0.5f, 1.4f, 4); } p.Fill(Line(k).A(0.7f));
            }

            void Plant(float x, float s = 1f, bool thriving = true)
            {
                Col leaf = Col.Hex(0x5fae4a), ll = Col.Hex(0x1f4a1c);
                p.Begin();
                if (thriving) { p.AddEllipseRot(x - 5 * s, F - 15 * s, 3 * s, 8 * s, -32); p.AddEllipseRot(x + 5 * s, F - 15 * s, 3 * s, 8 * s, 32); p.AddEllipseRot(x, F - 19 * s, 3 * s, 9 * s, 0); p.AddEllipseRot(x - 8 * s, F - 10 * s, 2.4f * s, 6 * s, -64); p.AddEllipseRot(x + 8 * s, F - 10 * s, 2.4f * s, 6 * s, 64); }
                else { p.AddEllipseRot(x - 4 * s, F - 11 * s, 1.6f * s, 5 * s, -40); p.AddEllipseRot(x + 3 * s, F - 13 * s, 1.6f * s, 5 * s, 20); }
                p.Paint(leaf, ll, 1.1f);
                p.Begin(); p.AddRoundPoly(1, x - 5 * s, F - 8 * s, x + 5 * s, F - 8 * s, x + 3.8f * s, F + 1, x - 3.8f * s, F + 1); p.Paint(Col.Hex(0xc0683c), Col.Hex(0x4a2010), 1.2f);
            }

            void Rack(float x, float w, float h, Col glow, int phase = 0)
            {
                Box(x, F + 1 - h, w, h, Col.Hex(0x2a323b));
                p.Begin(); int rows = (int)((h - 6) / 6.5f); for (int i = 0; i < rows; i++) p.AddRect(x + 2.5f, F + 4 - h + i * 6.5f, w - 5, 4.4f, 0.8f); p.Fill(Col.Hex(0x12171c));
                if (lampsOff) return;
                p.Begin(); for (int i = 0; i < rows; i++) { int st = ((int)Math.Floor(t * 3) + i * 3 + phase) % 5; if (st != 0) p.AddCircle(x + 5, F + 6.2f - h + i * 6.5f, 1.1f); if (st != 2) p.AddCircle(x + 8.6f, F + 6.2f - h + i * 6.5f, 1.1f); } p.Fill(glow);
                p.Begin(); for (int i = 0; i < rows; i++) if ((i + phase) % 3 == 0) p.AddCircle(x + w - 5, F + 6.2f - h + i * 6.5f, 1.1f); p.Fill(Blink(2, i0(phase)) ? Ak.Red : Ak.Hazard);
            }
            static int i0(int v) { return v; }

            void Whiteboard(float x, float y, float w, float h)
            {
                p.Rect(x, y, w, h, Col.Hex(0xf3f5f2), Col.Hex(0x59636e), 1.6f, 1.5f);
                p.Begin(); p.AddCurve(x + 4, y + h * 0.3f, x + w * 0.2f, y + h * 0.15f, x + w * 0.32f, y + h * 0.4f, x + w * 0.45f, y + h * 0.22f); p.AddLines(x + 4, y + h * 0.55f, x + w * 0.4f, y + h * 0.55f); p.AddLines(x + 4, y + h * 0.75f, x + w * 0.3f, y + h * 0.75f); p.Stroke(Col.Hex(0x2a4a8a), 1.1f);
                p.Begin(); p.AddCircle(x + w * 0.7f, y + h * 0.45f, h * 0.22f); p.AddLines(x + w * 0.7f + h * 0.16f, y + h * 0.61f, x + w * 0.9f, y + h * 0.85f); p.AddLines(x + w * 0.55f, y + h * 0.2f, x + w * 0.62f, y + h * 0.3f); p.Stroke(Ak.Red, 1.1f);
                p.Rect(x + w * 0.3f, y + h, w * 0.4f, 1.8f, Ak.Steel);
            }

            void Desk(float x, float w, float h, Col k)
            {
                p.Begin(); p.AddRect(x + 2, F - h, 2.4f, h + 2); p.AddRect(x + w - 4.4f, F - h, 2.4f, h + 2); p.Fill(Line(k));
                Box(x, F - h - 3, w, 3.6f, k, 1);
            }

            void Chair(float x, Col k, bool faceRight = true)
            {
                float s = faceRight ? 1 : -1;
                p.Begin(); p.AddLines(x - 4 * s, F + 2, x - 4 * s, F - 20); p.AddLines(x + 5 * s, F + 2, x + 5 * s, F - 9); p.Stroke(Line(k), 2.6f); p.Stroke(k, 1.2f);
                p.Begin(); p.AddRect(Math.Min(x - 5.4f * s, x + 6.4f * s), F - 11, 11.8f, 3, 1.2f); p.AddRect(x - 4 * s - 1.6f, F - 22, 3.2f, 9, 1.4f); p.Paint(k, Line(k), 1.1f);
            }

            void Cone(float x, float y, float s)
            {
                p.Begin(); p.AddPoly(x - 5 * s, y, x + 5 * s, y, x + 1.4f * s, y - 13 * s, x - 1.4f * s, y - 13 * s); p.Paint(Col.Hex(0xff7a1a), Col.Hex(0x7a3306), 1.2f);
                p.Begin(); p.AddPoly(x - 3.4f * s, y - 4.5f * s, x + 3.4f * s, y - 4.5f * s, x + 2.5f * s, y - 7.8f * s, x - 2.5f * s, y - 7.8f * s); p.Fill(Col.White);
                p.Rect(x - 6.5f * s, y - 1, 13 * s, 2.2f, Col.Hex(0xff7a1a), Col.Hex(0x7a3306), 1f, 0.8f);
            }

            /// <summary>Sign board with pseudo-lettering (real words are UI labels). glyph: 0 lines, 1 trefoil, 2 bolt, 3 skull-ish X, 4 arrow right, 5 big zero, 6 heart, 7 cross.</summary>
            void Sign(float x, float y, float w, float h, Col bg, Col fg, int glyph = 0)
            {
                p.Rect(x, y, w, h, bg, Line(bg), 1.3f, 1.5f);
                float cx = x + w * 0.5f, cy = y + h * 0.5f, r = Math.Min(w, h) * 0.32f;
                p.Begin();
                switch (glyph)
                {
                    case 1: Trefoil(cx, cy, r * 1.1f, fg); return;
                    case 2: p.AddBolt(cx, cy, r * 1.3f, r * 2.2f); p.Fill(fg); return;
                    case 3: p.MoveTo(cx - r, cy - r); p.LineTo(cx + r, cy + r); p.MoveTo(cx + r, cy - r); p.LineTo(cx - r, cy + r); p.Stroke(fg, 1.8f); return;
                    case 4: p.AddPoly(cx - r * 1.4f, cy - r * 0.4f, cx + r * 0.2f, cy - r * 0.4f, cx + r * 0.2f, cy - r, cx + r * 1.4f, cy, cx + r * 0.2f, cy + r, cx + r * 0.2f, cy + r * 0.4f, cx - r * 1.4f, cy + r * 0.4f); p.Fill(fg); return;
                    case 5: p.AddEllipse(cx + w * 0.22f, cy, r * 0.62f, r); p.Stroke(fg, 1.8f); p.Begin(); p.AddRect(x + 2.5f, cy - 2.6f, w * 0.42f, 1.5f); p.AddRect(x + 2.5f, cy + 0.8f, w * 0.3f, 1.5f); p.Fill(fg.A(0.8f)); return;
                    case 6: p.AddHeart(cx, cy, r * 1.1f); p.Fill(fg); return;
                    case 7: p.AddRect(cx - r * 0.3f, cy - r, r * 0.6f, r * 2); p.AddRect(cx - r, cy - r * 0.3f, r * 2, r * 0.6f); p.Fill(fg); return;
                    default:
                        for (int i = 0; (i + 1) * 3.4f < h - 1; i++) p.AddRect(x + 2.4f, y + 2.2f + i * 3.4f, (w - 4.8f) * (i % 2 == 0 ? 1f : 0.62f), 1.6f);
                        p.Fill(fg); return;
                }
            }

            void Poster(float x, float y, float w, float h, Col bg)
            {
                p.Rect(x, y, w, h, bg, Line(bg), 1.1f, 0.8f);
                p.Begin(); p.AddCircle(x + w * 0.5f, y + h * 0.38f, Math.Min(w, h) * 0.24f); p.AddRect(x + w * 0.2f, y + h * 0.72f, w * 0.6f, 1.6f); p.AddRect(x + w * 0.3f, y + h * 0.84f, w * 0.4f, 1.4f); p.Fill(Col.White.A(0.75f));
            }

            void Machine(float x, float w, float h, Col k, Col glow)
            {
                Box(x, F + 1 - h, w, h, k, 2.5f);
                p.Begin(); p.AddRect(x + 2.5f, F + 3.5f - h, w - 5, h * 0.24f, 1); p.Fill(k.Dark(0.3f));
                p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(x + 3.5f, F - 7 - i * 3.2f, w * 0.42f, 1.5f); p.Fill(Line(k).A(0.6f));
                Gauge(x + w * 0.72f, F - h * 0.36f, Math.Min(w * 0.18f, 5));
                if (!lampsOff) { p.Begin(); p.AddCircle(x + 5, F + 3.5f - h + h * 0.12f, 1.4f); p.AddCircle(x + 9.5f, F + 3.5f - h + h * 0.12f, 1.4f); p.Fill(Blink(2) ? glow : glow.Dark(0.4f)); }
            }

            void Gauge(float x, float y, float r)
            {
                p.Circle(x, y, r, Col.Hex(0xf3f5f2), Col.Hex(0x232b33), 1.2f);
                float a = -130 + Ak.Wave(t, 2.1f) * 25 + 60;
                p.Begin(); p.MoveTo(x, y); p.LineTo(x + r * 0.78f * Ak.Cos(a - 90), y + r * 0.78f * Ak.Sin(a - 90)); p.Stroke(Ak.Red, 1f);
            }

            void Pipe(float y, float x0, float x1, Col k, float th = 4f)
            {
                p.Rect(x0, y, x1 - x0, th, k, Line(k), 1.1f);
                p.Begin(); for (float x = x0 + 14; x < x1 - 6; x += 38) p.AddRect(x, y - 1, 3.4f, th + 2, 0.8f); p.Paint(k.Light(0.2f), Line(k), 0.9f);
            }

            void Valve(float x, float y, float r, Col k)
            {
                p.Begin(); p.AddCircle(x, y, r); p.MoveTo(x - r, y); p.LineTo(x + r, y); p.MoveTo(x, y - r); p.LineTo(x, y + r); p.Stroke(Line(k), 3f); p.Stroke(k, 1.6f);
                p.Circle(x, y, r * 0.3f, k, Line(k), 0.9f);
            }

            void Door(float x, float w, float h, Col k)
            {
                Box(x - 2, F - h - 2, w + 4, h + 2, c.wallD.Light(0.08f), 1);
                Box(x, F - h, w, h, k, 1);
            }

            void Bin(float x, float w, float h, Col k, bool overflowing)
            {
                if (overflowing) { p.Begin(); p.AddCircle(x + w * 0.3f, F - h - 2, 3.6f); p.AddCircle(x + w * 0.62f, F - h - 3.4f, 4.2f); p.AddRectRot(x + w * 0.8f, F - h - 2, 5, 4, 20); p.Paint(Col.Hex(0x3a3f45), Ak.Ink, 1f); }
                p.Begin(); p.AddRoundPoly(1.5f, x, F - h, x + w, F - h, x + w - 1.6f, F, x + 1.6f, F); p.Paint(k, Line(k), LW);
                p.Rect(x - 1.2f, F - h - 2.4f, w + 2.4f, 3.4f, k.Dark(0.2f), Line(k), 1.1f, 1.2f);
                p.Begin(); p.AddCircle(x + 2.6f, F + 1, 2.2f); p.AddCircle(x + w - 2.6f, F + 1, 2.2f); p.Fill(Ak.Ink);
                p.Begin(); for (int i = 1; i < 4; i++) { p.MoveTo(x + w * i / 4f, F - h + 3); p.LineTo(x + w * i / 4f, F - 3); } p.Stroke(Line(k).A(0.4f), 1f);
            }

            /// <summary>A small house alien: a blob with eyes. Used wherever the specimens show up as set dressing.</summary>
            void Alien(float x, float y, float s, float hue, int eyes = 2, bool cross = false)
            {
                Col k = Col.Hsl(hue, 0.55f, 0.56f), l = Col.Hsl(hue + 15, 0.5f, 0.2f);
                float br = 1f + 0.03f * Ak.Wave(t, 2.3f, hue * 0.01f);
                p.Begin(); p.AddBlob(0.5f, x - s, y, x - s * 0.92f, y - s * 1.05f * br, x, y - s * 1.6f * br, x + s * 0.92f, y - s * 1.05f * br, x + s, y); p.Paint(k, l, 1.3f);
                float ey = y - s * 0.95f * br, er = s * (eyes == 1 ? 0.42f : 0.3f);
                p.Begin(); if (eyes == 1) p.AddCircle(x, ey, er); else { p.AddCircle(x - s * 0.38f, ey, er); p.AddCircle(x + s * 0.38f, ey, er); } p.Paint(Col.White, l, 0.8f);
                p.Begin(); if (eyes == 1) p.AddCircle(x + er * 0.2f, ey, er * 0.48f); else { p.AddCircle(x - s * 0.38f + er * 0.2f, ey, er * 0.5f); p.AddCircle(x + s * 0.38f + er * 0.2f, ey, er * 0.5f); } p.Fill(Ak.Ink);
                if (cross) { p.Begin(); p.MoveTo(x - s * 0.75f, ey - er * 1.6f); p.LineTo(x - s * 0.1f, ey - er * 0.8f); p.MoveTo(x + s * 0.75f, ey - er * 1.6f); p.LineTo(x + s * 0.1f, ey - er * 0.8f); p.Stroke(l, 1.2f); }
            }

            /// <summary>Keith. Results may vary.</summary>
            void Keith(float x, float y, float s, Col suit, int variant = 0)
            {
                Col skin = Col.Hex(0xf5c9a2), sl = Col.Hex(0x6a4430);
                p.Begin(); p.AddLines(x - s * 0.22f, y - s * 0.5f, x - s * 0.24f, y); p.AddLines(x + s * 0.22f, y - s * 0.5f, x + s * 0.24f, y); p.Stroke(Line(suit), s * 0.34f); p.Stroke(suit.Dark(0.15f), s * 0.2f);
                p.Rect(x - s * 0.42f, y - s * 1.35f, s * 0.84f, s * 0.95f, suit, Line(suit), 1.1f, s * 0.2f);
                p.Circle(x, y - s * 1.75f, s * 0.48f, skin, sl, 1.1f);
                p.Begin(); p.AddCircle(x - s * 0.17f, y - s * 1.78f, s * 0.07f); p.AddCircle(x + s * 0.17f, y - s * 1.78f, s * 0.07f);
                if (variant == 1) p.AddCircle(x, y - s * 2.02f, s * 0.07f);
                p.Fill(Ak.Ink);
                p.Begin(); p.AddArc(x, y - s * 1.84f, s * 0.46f, 200, 300); p.Stroke(Col.Hex(0x4a2f1c), s * 0.14f);
                p.Begin(); p.AddRect(x - s * 0.24f, y - s * 1.63f, s * 0.48f, s * 0.11f, s * 0.05f); p.Fill(Col.Hex(0x4a2f1c));
            }

            void Cable(Col k, params float[] xy) { p.Begin(); p.AddCurve(xy); p.Stroke(k, 1.8f); }

            void Sparks(float x, float y, float s)
            {
                if (lampsOff) return;
                p.Begin(); p.AddSparkle(x, y, s * Pulse(0.3f, 0.5f)); p.AddSparkle(x + s * 1.4f, y - s * 0.9f, s * 0.5f); p.Fill(Ak.Hazard.Light(0.3f));
            }

            void Glow(float x, float y, float r, Col k, float a = 0.2f) { if (!lampsOff) p.Circle(x, y, r * (0.92f + 0.08f * Ak.Wave(t, 1.7f)), k.A(a)); }

            void Mug(float x, float y, Col k)
            {
                p.Rect(x - 2.4f, y - 5, 4.8f, 5, k, Line(k), 1f, 1);
                p.Begin(); p.AddArc(x + 2.6f, y - 2.6f, 1.5f, -80, 80); p.Stroke(Line(k), 1f);
            }

            void Bed(float x, float w, bool headLeft, Col blanket, float y)
            {
                float hx = headLeft ? x : x + w - 3;
                p.Begin(); p.AddRect(x, y - 4, 2.6f, 6); p.AddRect(x + w - 2.6f, y - 4, 2.6f, 6); p.Fill(Ak.SteelDark);
                p.Rect(hx, y - 14, 3, 12, Ak.SteelDark, Line(Ak.SteelDark), 1.1f, 1);
                p.Rect(x, y - 8, w, 5, blanket, Line(blanket), 1.2f, 1.6f);
                p.Rect(headLeft ? x + 3.5f : x + w - 13.5f, y - 10.5f, 10, 4, Col.Hex(0xf3f5f2), Col.Hex(0x59636e), 1f, 1.8f);
            }
        }
    }
}
