using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // Everything in the cross-section that is not a room: solid rock (with whatever is buried
    // in it), dug-out cavities, the lift shaft and the wasteland strip on top. Rock and cavity
    // cells are authored in a 110 x 110 space and fill it edge to edge so that they tile.

    public static partial class RoomArt
    {
        static bool BadBox(Painter p, float w, float h) { return p == null || !(w > 0) || !(h > 0) || !Ak.Finite(w) || !Ak.Finite(h); }

        static float[] Lump(Rng r, float cx, float cy, float rx, float ry, int n, float rough)
        {
            var xy = new float[n * 2];
            float a0 = r.Range(0f, 360f);
            for (int i = 0; i < n; i++)
            {
                float a = a0 + i * 360f / n, k = 1 - rough + r.Float() * rough * 2;
                xy[i * 2] = cx + rx * k * Ak.Cos(a); xy[i * 2 + 1] = cy + ry * k * Ak.Sin(a);
            }
            return xy;
        }

        // ------------------------------------------------------------------ rock

        // The ground changes on the way down, in the bands Game.StratumName names: old concrete and rubble under the
        // topsoil, red clay, grey bedrock, violet crystal-bearing slate, then the bit nobody mapped.
        internal static int Stratum(int depth) { return depth < 0 ? 1 : depth <= 1 ? 0 : depth <= 4 ? 1 : depth <= 8 ? 2 : depth <= 12 ? 3 : 4; }

        static readonly float[] ToneAt = { 0f, 1.8f, 2.2f, 4.8f, 5.2f, 8.8f, 9.2f, 12.8f, 13.2f, 22f };
        static readonly Col[] ToneCol =
        {
            Col.Hex(0x4f453b), Col.Hex(0x433a32),     // topsoil over old concrete
            Col.Hex(0x5e3d2c), Col.Hex(0x4a3025),     // clay and rubble
            Col.Hex(0x41444b), Col.Hex(0x31343c),     // bedrock
            Col.Hex(0x322b48), Col.Hex(0x251f39),     // crystal caverns
            Col.Hex(0x171b21), Col.Hex(0x0e1115),     // the bit nobody mapped
        };

        /// <summary>The colour of the ground at a depth in rows (fractions allowed): continuous down the column, so
        /// stacked cells join without a seam, with a quick change where one stratum gives way to the next.</summary>
        internal static Col GroundTone(float d)
        {
            if (!(d > 0)) return ToneCol[0];
            for (int i = 1; i < ToneAt.Length; i++)
                if (d <= ToneAt[i]) return Col.Lerp(ToneCol[i - 1], ToneCol[i], (d - ToneAt[i - 1]) / (ToneAt[i] - ToneAt[i - 1]));
            return ToneCol[ToneCol.Length - 1];
        }

        /// <summary>Rock colour for a cell row (frac 0 at its top, 1 at its bottom): the stratum pulled towards the theme's rock.</summary>
        static Col RockTone(Pal c, ThemeDef theme, int depth, float frac)
        {
            if (depth < 0) return c.rock;
            float k = theme == null || theme.id == "default" ? 0.18f : 0.45f;
            return Col.Lerp(GroundTone(depth + frac), c.rock, k);
        }

        /// <summary>A wavy band across the full width whose ends sit at fixed heights, so it runs on into the next cell.</summary>
        static void Band(float W, float y0, float th, int k1, float a1, int k2, float a2, float[] top, float[] bot)
        {
            int n = top.Length / 2 - 1;
            for (int i = 0; i <= n; i++)
            {
                float x = W * i / n, yt = y0 + a1 * (float)Math.Sin(Math.PI * k1 * i / n);
                top[i * 2] = x; top[i * 2 + 1] = yt;
                bot[i * 2] = x; bot[i * 2 + 1] = Math.Max(yt + 1.4f, y0 + th + a2 * (float)Math.Sin(Math.PI * k2 * i / n));
            }
        }

        static void AddBand(Painter p, float[] top, float[] bot)
        {
            var xy = new float[top.Length * 2];
            Array.Copy(top, xy, top.Length);
            for (int i = 0; i < bot.Length / 2; i++) { int j = bot.Length / 2 - 1 - i; xy[top.Length + i * 2] = bot[j * 2]; xy[top.Length + i * 2 + 1] = bot[j * 2 + 1]; }
            p.AddPoly(xy);
        }

        static float[] Shrink(float[] xy, float cx, float cy, float k, float dx, float dy)
        {
            var o = new float[xy.Length];
            for (int i = 0; i + 1 < xy.Length; i += 2) { o[i] = cx + (xy[i] - cx) * k + dx; o[i + 1] = cy + (xy[i + 1] - cy) * k + dy; }
            return o;
        }

        internal static void RockImpl(Painter p, float w, float h, uint seed, string feature, ThemeDef theme, int depth)
        {
            if (BadBox(p, w, h)) return;
            var c = new Pal(theme);
            var r = new Rng(Rng.Mix(seed, 0x0c0ffee1u));
            float u = h / 110f, W = w / u;
            int s = Stratum(depth);
            Col rock = RockTone(c, theme, depth, 0.5f), dk = rock.Dark(0.3f), ln = rock.Dark(0.58f);
            p.Save(); p.Scale(u);
            // the ground darkens and changes colour on the way down, continuously from one row to the next
            if (depth < 0) p.Rect(0, 0, W, 110, rock);
            else for (int k = 0; k < 5; k++) p.Rect(0, k * 22, W, 110 - k * 22, RockTone(c, theme, depth, (k + 0.5f) / 5));
            // bedding: two bands whose ends are fixed for the row, so they carry on through the neighbouring cells
            {
                var dr = new Rng(Rng.Mix((uint)(depth + 11), 0x5ed1u));
                var t0 = new float[22]; var b0 = new float[22]; var t1 = new float[22]; var b1 = new float[22];
                float th = s == 1 ? 12 : s == 2 ? 6 : 9;
                Band(W, 20 + dr.Range(-6f, 6f), th + dr.Range(-2f, 3f), 1 + r.Range(0, 3), r.Range(-5f, 5f), 1 + r.Range(0, 3), r.Range(-4f, 4f), t0, b0);
                Band(W, 64 + dr.Range(-6f, 8f), th * 0.8f + dr.Range(-2f, 3f), 1 + r.Range(0, 3), r.Range(-5f, 5f), 1 + r.Range(0, 3), r.Range(-4f, 4f), t1, b1);
                p.Begin(); AddBand(p, t0, b0); p.Fill(s == 1 ? rock.Light(0.09f).A(0.75f) : dk.A(0.55f));
                p.Begin(); AddBand(p, t1, b1); p.Fill(s == 1 ? dk.A(0.5f) : rock.Light(0.06f).A(0.6f));
                p.Begin(); p.AddLines(b0); p.AddLines(b1); p.Stroke(rock.Light(0.24f).A(0.22f), 0.9f);
            }
            switch (s)
            {
                case 0: Rubble(p, r, W, rock, ln, depth == 0); break;
                case 1: Pebbles(p, r, W, rock, ln); break;
                case 2: Bedrock(p, r, W, rock, ln); break;
                case 3: Slate(p, r, W, rock); break;
                default: Deep(p, r, W, rock, 30 + new Rng(Rng.Mix((uint)(depth + 3), 0xdee9u)).Range(0f, 50f)); break;
            }
            // grit
            p.Begin(); for (int i = 0; i < 8; i++) p.AddCircle(r.Range(5f, W - 5), r.Range(5f, 105f), r.Range(0.7f, 1.5f)); p.Fill(dk.A(0.8f));
            p.Begin(); for (int i = 0; i < 6; i++) p.AddCircle(r.Range(5f, W - 5), r.Range(5f, 105f), r.Range(0.4f, 0.9f)); p.Fill(rock.Light(0.3f).A(0.4f));

            var f = new Rng(Rng.Mix(seed, 0xfea7u));
            p.Save(); p.Translate((W - 110) * 0.5f, 0);
            switch (feature ?? "")
            {
                case "": break;
                case "ore": Ore(p, f, ln); break;
                case "spring": Spring(p, f); break;
                case "fungus": Fungus(p, f); break;
                case "crystal": Crystal(p, f); break;
                case "ruin": Ruin(p, f, c); break;
                case "hotrock": HotRock(p, f); break;
                case "void": VoidPocket(p, f); break;
                case "fossil": Fossil(p, f, ln); break;
                case "cache": Cache(p, f); break;
                case "pipe": BuriedPipe(p, f, W); break;
                default:
                    // something is in here; nobody knows what
                    p.Circle(55, 55, 13, Col.Hex(0x0b0d12, 0.55f));
                    p.D("M49 51 q6 -8 12 0 q2.4 6 -6 9.6 l0 3.4"); p.Stroke(Ak.Hazard, 3f); p.Circle(55, 70, 2, Ak.Hazard);
                    break;
            }
            p.Restore();
            // soft edge so neighbouring cells read as blocks without a hard grid
            p.Begin(); p.AddRect(0, 0, W, 2.2f); p.AddRect(0, 0, 2.2f, 110); p.Fill(Col.Black.A(0.14f));
            p.Begin(); p.AddRect(2.2f, 2.2f, W - 2.2f, 0.9f); p.Fill(rock.Light(0.2f).A(0.15f));
            p.Restore();
        }

        /// <summary>Under the topsoil: slabs of somebody's old concrete with the rebar still in, broken brick, and roots in the first row.</summary>
        static void Rubble(Painter p, Rng r, float W, Col rock, Col ln, bool roots)
        {
            Col conc = Col.Lerp(rock, Col.Hex(0x8c8a84), 0.5f), brick = Col.Lerp(rock, Col.Hex(0xa0533a), 0.55f), rust = Col.Lerp(rock, Col.Hex(0xa0602e), 0.65f);
            if (roots)
            {
                Col root = Col.Lerp(rock, Col.Hex(0x22170f), 0.6f);
                int k = 3 + r.Range(0, 2);
                var tip = new float[k * 2];
                p.Begin();
                for (int i = 0; i < k; i++)
                {
                    float x = W * (i + 0.5f) / k + r.Range(-8f, 8f), l = r.Range(18f, 36f), b = r.Range(-9f, 9f);
                    p.AddTaper(2.8f, 0.3f, 0, x, -1, x + b * 0.35f, l * 0.5f, x + b, l);
                    tip[i * 2] = x + b * 0.35f; tip[i * 2 + 1] = l * 0.5f;
                }
                p.Fill(root);
                p.Begin(); for (int i = 0; i < k; i++) { float x = tip[i * 2], y = tip[i * 2 + 1]; p.AddCurve(x, y, x + 5, y + 4, x + 7, y + 11); p.AddCurve(x, y - 4, x - 6, y, x - 8, y + 6); } p.Stroke(root.A(0.75f), 0.8f);
            }
            int n = 2 + r.Range(0, 2);
            var at = new float[n * 3]; var ch = new float[n][];
            for (int i = 0; i < n; i++)
            {
                float x = r.Range(16f, W - 16), y = r.Range(roots ? 46f : 18f, 92f), sz = r.Range(7f, 12f);
                at[i * 3] = x; at[i * 3 + 1] = y; at[i * 3 + 2] = sz; ch[i] = Lump(r, x, y, sz, sz * r.Range(0.55f, 0.8f), 5, 0.28f);
            }
            // the rebar first, so the slab hides its root
            p.Begin(); for (int i = 0; i < n; i++) { float x = at[i * 3], y = at[i * 3 + 1], sz = at[i * 3 + 2], a = r.Range(-160f, -20f); float ex = x + sz * 1.6f * Ak.Cos(a), ey = y + sz * 1.6f * Ak.Sin(a); p.AddLines(x, y, ex, ey, ex + 3, ey - 1.6f); } p.Stroke(rust, 1.4f);
            p.Begin(); for (int i = 0; i < n; i++) p.AddEllipse(at[i * 3] + 1.5f, at[i * 3 + 1] + at[i * 3 + 2] * 0.55f, at[i * 3 + 2] * 1.05f, at[i * 3 + 2] * 0.32f); p.Fill(Col.Black.A(0.25f));
            p.Begin(); for (int i = 0; i < n; i++) p.AddPoly(ch[i]); p.Paint(conc, ln, 1.3f);
            p.Begin(); for (int i = 0; i < n; i++) p.AddPoly(Shrink(ch[i], at[i * 3], at[i * 3 + 1], 0.55f, -at[i * 3 + 2] * 0.15f, -at[i * 3 + 2] * 0.2f)); p.Fill(Col.White.A(0.14f));
            p.Begin(); for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) p.AddCircle(at[i * 3] + r.Range(-0.5f, 0.5f) * at[i * 3 + 2], at[i * 3 + 1] + r.Range(-0.3f, 0.3f) * at[i * 3 + 2], 0.8f); p.Fill(conc.Dark(0.35f));
            p.Begin(); for (int i = 0; i < 2; i++) p.AddRectRot(r.Range(12f, W - 12), r.Range(roots ? 50f : 14f, 100f), 9, 4.4f, r.Range(-30f, 30f), 0.8f); p.Paint(brick, ln, 1f);
        }

        /// <summary>Clay with river pebbles in it: rounded, two kinds, each with a shadow under and a shine on top.</summary>
        static void Pebbles(Painter p, Rng r, float W, Col rock, Col ln)
        {
            int n = 6 + r.Range(0, 3);
            var at = new float[n * 4];
            for (int i = 0; i < n; i++) { at[i * 4] = r.Range(8f, W - 8); at[i * 4 + 1] = r.Range(8f, 102f); at[i * 4 + 2] = r.Range(2.6f, 6.5f); at[i * 4 + 3] = at[i * 4 + 2] * r.Range(0.6f, 0.85f); }
            p.Begin(); for (int i = 0; i < n; i++) p.AddEllipse(at[i * 4] + 1, at[i * 4 + 1] + at[i * 4 + 3] * 0.6f, at[i * 4 + 2], at[i * 4 + 3] * 0.6f); p.Fill(Col.Black.A(0.24f));
            for (int k = 0; k < 2; k++)
            {
                p.Begin();
                for (int i = k; i < n; i += 2) p.AddBlob(0.45f, Lump(r, at[i * 4], at[i * 4 + 1], at[i * 4 + 2], at[i * 4 + 3], 7, 0.12f));
                p.Paint(Col.Lerp(rock, k == 0 ? Col.Hex(0xa08c70) : Col.Hex(0x6c6c74), 0.45f), ln.A(0.8f), 1f);
            }
            p.Begin(); for (int i = 0; i < n; i++) p.AddEllipse(at[i * 4] - at[i * 4 + 2] * 0.3f, at[i * 4 + 1] - at[i * 4 + 3] * 0.35f, at[i * 4 + 2] * 0.42f, at[i * 4 + 3] * 0.3f); p.Fill(Col.White.A(0.22f));
            // smears where the clay was laid down wet
            p.Begin(); for (int i = 0; i < 4; i++) p.AddEllipse(r.Range(10f, W - 10), r.Range(10f, 100f), r.Range(6f, 12f), 0.8f); p.Fill(rock.Light(0.14f).A(0.4f));
        }

        /// <summary>Bedrock: jointed into blocks, the faces catching the light at different angles, a quartz vein through it.</summary>
        static void Bedrock(Painter p, Rng r, float W, Col rock, Col ln)
        {
            float y1 = r.Range(30f, 50f), y2 = r.Range(60f, 84f), xa = r.Range(W * 0.25f, W * 0.45f), xb = r.Range(W * 0.55f, W * 0.8f);
            float m1 = y1 + r.Range(-4f, 4f), m2 = y2 + r.Range(-4f, 4f);
            // faces: lit, shaded
            p.Begin(); p.AddPoly(4, 4, xa - 2, 4, xa + 2, m1 - 2, 4, y1 - 2); p.AddPoly(xb + 2, y2 + 2, W - 4, m2 + 2, W - 4, 106, xb + 6, 106); p.Fill(Col.White.A(0.045f));
            p.Begin(); p.AddPoly(xa + 3, m1 + 2, xb - 2, m2 - 2, xb - 6, 106, xa - 2, 106); p.Fill(Col.Black.A(0.08f));
            // joints, each with a lit lower lip so they read as cut into the face
            var j1 = new[] { 0f, y1, xa, m1, W * 0.62f, y1 + r.Range(-3f, 6f), W, y1 + r.Range(-2f, 2f) };
            var j2 = new[] { 0f, y2, xb, m2, W, y2 + r.Range(-3f, 3f) };
            var j3 = new[] { xa, m1, xa + r.Range(-6f, 6f), (m1 + 110) * 0.5f, xa + r.Range(-4f, 8f), 110f };
            var j4 = new[] { xb, m2, xb + r.Range(-4f, 4f), m2 * 0.5f + 8, xb + r.Range(-6f, 6f), m1 + 4 };
            p.Begin(); foreach (var j in new[] { j1, j2, j3, j4 }) p.AddLines(Shrink(j, 0, 0, 1, 0.8f, 1f)); p.Stroke(rock.Light(0.26f).A(0.3f), 0.9f);
            p.Begin(); foreach (var j in new[] { j1, j2, j3, j4 }) p.AddLines(j); p.Stroke(ln.A(0.85f), 1.3f);
            // now and then, a quartz vein
            if (r.Chance(0.45f))
            {
                float qx = r.Range(10f, W - 34), qy = r.Range(14f, 90f), q = r.Range(-1f, 1f);
                p.Begin(); p.AddCurve(qx, qy, qx + 9, qy + q * 6, qx + 17, qy - q * 3 + 2, qx + 28, qy + q * 4); p.Stroke(Col.Hex(0xdfe4e8, 0.42f), 1.1f);
                p.Begin(); p.AddSparkle(qx + 9, qy + q * 6 - 1, 1.8f); p.Fill(Col.White.A(0.7f));
            }
        }

        /// <summary>Violet slate with crystal flecks growing out of it: the caverns are close.</summary>
        static void Slate(Painter p, Rng r, float W, Col rock)
        {
            Col cy = Col.Hex(0x7de8ff), vi = Col.Hex(0xb48cf2);
            p.Begin(); for (int i = 0; i < 6; i++) { float x = r.Range(8f, W - 14), y = r.Range(10f, 100f), l = r.Range(6f, 12f); p.MoveTo(x, y); p.LineTo(x + l, y + l * 0.35f); } p.Stroke(rock.Dark(0.35f).A(0.7f), 1f, false);
            int n = 3 + r.Range(0, 2);
            var at = new float[n * 2];
            for (int i = 0; i < n; i++) { at[i * 2] = r.Range(14f, W - 14); at[i * 2 + 1] = r.Range(16f, 98f); }
            p.Glows(at, 14, 11, cy.A(0.18f), 3);
            for (int k = 0; k < 2; k++)
            {
                p.Begin();
                for (int i = k; i < n; i += 2)
                    for (int j = 0; j < 3; j++)
                    {
                        float a = -90 + (j - 1) * 30 + r.Range(-8f, 8f), l = r.Range(6f, 10f) * (j == 1 ? 1.35f : 1), x = at[i * 2], y = at[i * 2 + 1];
                        float ex = x + l * Ak.Cos(a), ey = y + l * Ak.Sin(a), nx = -Ak.Sin(a) * 2.1f, ny = Ak.Cos(a) * 2.1f;
                        p.AddPoly(x - nx, y - ny, ex - nx * 0.6f, ey - ny * 0.6f, ex + (ex - x) * 0.18f, ey + (ey - y) * 0.18f, ex + nx * 0.6f, ey + ny * 0.6f, x + nx, y + ny);
                    }
                p.Paint(k == 0 ? cy : vi, Col.Hex(0x1e1a40), 0.9f);
            }
            p.Begin(); for (int i = 0; i < n; i++) p.AddSparkle(at[i * 2] + 2, at[i * 2 + 1] - 11, 2.4f); p.Fill(Col.White.A(0.85f));
        }

        /// <summary>The bit nobody mapped: near-black, with veins of something that glows and does not appear on any chart.</summary>
        static void Deep(Painter p, Rng r, float W, Col rock, float y)
        {
            Col glow = Col.Hex(0x3affc8);
            p.Begin(); for (int i = 0; i < 3; i++) p.AddBlob(0.45f, Lump(r, r.Range(14f, W - 14), r.Range(14f, 96f), r.Range(6f, 11f), r.Range(4f, 7f), 6, 0.2f)); p.Fill(Col.Black.A(0.18f));
            // the seam's ends are fixed for the row, so it runs on through the cells either side; a spur wanders off it
            var v1 = new[] { 0f, y, W * 0.3f, y + r.Range(-14f, 14f), W * 0.62f, y + r.Range(-14f, 14f), W, y };
            float sx = r.Range(0.25f, 0.7f) * W, sy = y + r.Range(-6f, 6f), dn = r.Chance(0.5f) ? 1 : -1;
            var v2 = new[] { sx, sy, sx + r.Range(-6f, 6f), sy + dn * r.Range(10f, 16f), sx + r.Range(-10f, 12f), sy + dn * r.Range(20f, 26f) };
            p.Begin(); p.AddCurve(v1); p.AddCurve(v2); p.Stroke(Col.Hex(0x0d3a33), 3.4f); p.Stroke(glow.A(0.4f), 0.9f);
            var dots = new float[10];
            for (int i = 0; i < 5; i++) { dots[i * 2] = r.Range(8f, W - 8); dots[i * 2 + 1] = r.Range(8f, 102f); }
            p.Glows(dots, 5, 5, glow.A(0.2f), 2);
            p.Begin(); for (int i = 0; i < 5; i++) p.AddCircle(dots[i * 2], dots[i * 2 + 1], i % 2 == 0 ? 1.1f : 0.7f); p.Fill(Col.Hex(0xb6ffe8, 0.9f));
        }

        static void Ore(Painter p, Rng r, Col ln)
        {
            Col gold = Col.Hex(0xe8a93a), gl = Col.Hex(0x6a4410);
            p.Begin(); p.AddCurve(18, 30 + r.Range(-6f, 6f), 44, 46, 66, 58 + r.Range(-6f, 6f), 94, 82); p.Stroke(gl.A(0.8f), 7f); p.Stroke(Col.Hex(0xb9783a), 3.6f);
            p.Begin();
            float[] at = { 26, 34, 48, 49, 70, 62, 88, 78, 58, 34 };
            for (int i = 0; i < at.Length; i += 2) p.AddNgon(at[i] + r.Range(-3f, 3f), at[i + 1] + r.Range(-3f, 3f), r.Range(5f, 8.5f), 5 + r.Range(0, 2), r.Range(0f, 90f));
            p.Paint(gold, gl, 1.6f);
            p.Begin(); for (int i = 0; i < at.Length; i += 2) p.AddCircle(at[i] - 1.6f, at[i + 1] - 2, 1.6f); p.Fill(Col.Hex(0xfff2b0));
            p.Begin(); p.AddSparkle(60, 30, 4.4f); p.AddSparkle(84, 70, 3); p.Fill(Col.White.A(0.9f));
        }

        static void Spring(Painter p, Rng r)
        {
            Col wt = Col.Hex(0x3fa8e0), wl = Col.Hex(0x14446a);
            float x = r.Range(38f, 72f);
            p.Begin(); p.AddBlob(0.5f, x - 30, 74, x - 16, 62, x + 6, 58, x + 28, 66, x + 32, 80, x + 8, 90, x - 18, 88); p.Paint(Col.Hex(0x0f1d2a), wl, 1.6f);
            p.Begin(); p.AddBlob(0.5f, x - 25, 78, x - 10, 70, x + 10, 69, x + 26, 76, x + 22, 84, x + 4, 87, x - 16, 85); p.Fill(wt);
            p.Begin(); p.AddCurve(x - 14, 76, x - 6, 74, x + 2, 76); p.AddCurve(x + 6, 80, x + 12, 78, x + 18, 80); p.Stroke(Col.White.A(0.7f), 1.3f);
            // the seam it trickles down
            p.Begin(); p.AddCurve(x + 10, 8, x + 4, 24, x + 12, 40, x + 2, 60); p.Stroke(wl, 5f); p.Stroke(wt, 2.6f);
            p.Begin(); p.AddDrop(x - 22, 52, 2.6f, 7); p.AddDrop(x + 28, 48, 2, 5.4f); p.AddDrop(x + 20, 26, 1.8f, 5); p.Paint(wt.Light(0.3f), wl, 0.9f);
        }

        static void Fungus(Painter p, Rng r)
        {
            Col cap = Col.Hex(0x9be564), cl = Col.Hex(0x254a12), stem = Col.Hex(0xe8f5c8);
            p.Circle(55, 62, 34, cap.A(0.12f));
            p.Begin(); p.AddBlob(0.5f, 20, 82, 34, 70, 56, 66, 80, 70, 92, 84, 60, 92, 32, 90); p.Fill(Col.Hex(0x0b0d12, 0.5f));
            float[] ms = { 34, 80, 9, 54, 76, 14, 76, 82, 10, 66, 86, 6, 44, 88, 5 };
            for (int i = 0; i < ms.Length; i += 3)
            {
                float x = ms[i] + r.Range(-2f, 2f), y = ms[i + 1], s = ms[i + 2];
                p.Begin(); p.AddTaper(s * 0.42f, s * 0.3f, 0, x, y, x + r.Range(-1.6f, 1.6f), y - s * 1.3f); p.Paint(stem, cl, 1.1f);
                p.Begin(); p.AddSector(x, y - s * 1.2f, s, 180, 360); p.Paint(cap, cl, 1.4f);
                p.Begin(); p.AddCircle(x - s * 0.4f, y - s * 1.6f, s * 0.16f); p.AddCircle(x + s * 0.3f, y - s * 1.75f, s * 0.13f); p.AddCircle(x + s * 0.5f, y - s * 1.4f, s * 0.1f); p.Fill(Col.Hex(0xf4ffd8));
            }
            p.Begin(); p.AddCircle(28, 52, 1.5f); p.AddCircle(80, 48, 1.8f); p.AddCircle(62, 36, 1.2f); p.AddCircle(44, 40, 1f); p.Fill(cap.A(0.8f));
        }

        static void Crystal(Painter p, Rng r)
        {
            Col a = Col.Hex(0x7de8ff), b = Col.Hex(0xb48cf2), ln = Col.Hex(0x2a2a6a);
            p.Circle(55, 60, 36, a.A(0.1f));
            float[] cs = { 40, 88, -22, 30, 9, 56, 90, 2, 46, 12, 72, 88, 24, 34, 9, 28, 90, -48, 18, 6, 84, 90, 50, 16, 6 };
            for (int i = 0; i < cs.Length; i += 5)
            {
                float x = cs[i], y = cs[i + 1], ang = cs[i + 2] + r.Range(-6f, 6f), len = cs[i + 3], wd = cs[i + 4];
                p.Save(); p.Translate(x, y); p.Rotate(ang);
                Col k = (i / 5) % 2 == 0 ? a : b;
                p.Begin(); p.AddPoly(-wd, 0, -wd, -len * 0.78f, 0, -len, wd, -len * 0.78f, wd, 0); p.Paint(k, ln, 1.5f);
                p.Begin(); p.AddPoly(0, 0, 0, -len, wd, -len * 0.78f, wd, 0); p.Fill(k.Dark(0.25f).A(0.8f));
                p.Begin(); p.AddPoly(-wd * 0.7f, -len * 0.2f, -wd * 0.7f, -len * 0.7f, -wd * 0.3f, -len * 0.78f, -wd * 0.3f, -len * 0.2f); p.Fill(Col.White.A(0.55f));
                p.Restore();
            }
            p.Begin(); p.AddSparkle(60, 30, 5); p.AddSparkle(84, 50, 3.4f); p.AddSparkle(26, 56, 3); p.Fill(Col.White);
        }

        static void Ruin(Painter p, Rng r, Pal c)
        {
            Col brick = Col.Hex(0x9a6a52), bl = Col.Hex(0x3a2018), mort = Col.Hex(0xcdbf9c);
            // a buried bit of somebody's cellar: brick arch, broken column
            p.Begin(); p.MoveTo(14, 96); p.LineTo(14, 52); p.CubicTo(14, 22, 66, 22, 66, 52); p.LineTo(66, 96); p.LineTo(54, 96); p.LineTo(54, 54); p.CubicTo(54, 38, 26, 38, 26, 54); p.LineTo(26, 96); p.Close();
            p.Paint(brick, bl, 1.8f);
            p.Begin();
            for (int i = 0; i < 4; i++) { p.MoveTo(14, 90 - i * 11); p.LineTo(26, 90 - i * 11); p.MoveTo(54, 90 - i * 11); p.LineTo(66, 90 - i * 11); }
            for (int i = 0; i < 5; i++) { float a = 200 + i * 35; p.MoveTo(40 + 15 * Ak.Cos(a), 52 + 15 * Ak.Sin(a) * 1.05f); p.LineTo(40 + 26 * Ak.Cos(a), 52 + 28 * Ak.Sin(a)); }
            p.Stroke(mort.A(0.75f), 1.2f, false);
            p.Begin(); p.MoveTo(26, 96); p.LineTo(26, 54); p.CubicTo(26, 38, 54, 38, 54, 54); p.LineTo(54, 96); p.Close(); p.Fill(Col.Hex(0x0b0d12, 0.7f));
            // column drum and a tile with a face on
            p.Rect(76, 60, 18, 36, mort, Col.Hex(0x5a5038), 1.6f, 1.5f);
            p.Begin(); p.AddLines(81, 62, 81, 94); p.AddLines(85, 62, 85, 94); p.AddLines(89, 62, 89, 94); p.Stroke(Col.Hex(0x5a5038, 0.6f), 1f, false);
            p.Begin(); p.AddPoly(73, 60, 97, 60, 94, 54, 90, 57, 84, 52, 78, 56); p.Paint(mort, Col.Hex(0x5a5038), 1.4f);
            p.Begin(); p.AddRectRot(84, 28 + r.Range(-3f, 3f), 16, 16, 12 + r.Range(-10f, 10f), 1.5f); p.Paint(Col.Hex(0x4f9a94), Col.Hex(0x143a36), 1.4f);
            p.Begin(); p.AddCircle(81, 26, 1.6f); p.AddCircle(87, 27.4f, 1.6f); p.Fill(Ak.Paper); p.Begin(); p.AddArc(84, 30, 3.4f, 30, 150); p.Stroke(Ak.Paper, 1.2f);
        }

        static void HotRock(Painter p, Rng r)
        {
            Col hot = Col.Hex(0xff7a1a), core = Col.Hex(0xffe08a);
            p.Circle(55, 58, 40, hot.A(0.14f));
            float[] a = { 16, 24, 34, 40, 30, 58, 52, 66, 60, 88 }, b = { 34, 40, 58, 34, 80, 44, 96, 30 }, d = { 52, 66, 76, 70, 92, 84 };
            for (int i = 2; i < a.Length - 2; i++) a[i] += r.Range(-4f, 4f);
            p.Begin(); p.AddLines(a); p.AddLines(b); p.AddLines(d); p.Stroke(Col.Hex(0x3a0f06), 8.6f); p.Stroke(hot, 5f); p.Stroke(core, 1.8f);
            p.Begin(); p.AddBlob(0.5f, 46, 62, 54, 58, 62, 64, 58, 72, 48, 70); p.Paint(hot, Col.Hex(0x3a0f06), 1.6f); p.Circle(54, 65, 3, core);
            // it is warm enough to be smug about
            p.Begin(); p.AddCurve(24, 16, 27, 11, 23, 6); p.AddCurve(70, 24, 73, 18, 69, 12); p.AddCurve(86, 62, 89, 56, 85, 50); p.Stroke(Col.White.A(0.3f), 1.6f);
            p.Begin(); p.AddCircle(40, 80, 1.6f); p.AddCircle(78, 56, 1.4f); p.AddCircle(22, 44, 1.2f); p.Fill(core.A(0.9f));
        }

        static void VoidPocket(Painter p, Rng r)
        {
            Col v = Col.Hex(0x8a5fe0);
            p.Begin(); p.AddBlob(0.5f, Lump(r, 55, 56, 38, 34, 9, 0.14f)); p.Paint(Col.Hex(0x0a0614), Col.Hex(0x4a2a8a), 2.4f);
            p.Begin(); p.AddArc(55, 56, 24, 200, 330); p.AddArc(55, 56, 16, 20, 150); p.AddArc(55, 56, 9, 190, 320); p.Stroke(v.A(0.75f), 1.8f);
            p.Circle(55, 56, 4, Col.Hex(0xe0c8ff));
            p.Begin(); p.AddSparkle(36, 44, 2.6f); p.AddSparkle(72, 72, 2.2f); p.AddSparkle(70, 38, 1.8f); p.AddCircle(42, 70, 1); p.AddCircle(62, 30, 0.9f); p.Fill(Col.White.A(0.9f));
            // an eye. It was not there a moment ago.
            p.Begin(); p.AddBlob(0.5f, 28, 60, 34, 56, 40, 60, 34, 63); p.Fill(Col.Hex(0xf4ff9a)); p.Begin(); p.AddRect(33.2f, 57, 1.6f, 5.6f, 0.8f); p.Fill(Ak.Ink);
        }

        static void Fossil(Painter p, Rng r, Col ln)
        {
            Col bone = Ak.Bone, bl = Col.Hex(0x6a5a34);
            p.Save(); p.Translate(55, 58); p.Rotate(r.Range(-14f, 14f));
            // spine, ribs, a tail, and a skull with too many eye sockets
            p.Begin(); p.AddCurve(-22, -4, -4, -12, 18, -6, 38, 10); p.Stroke(bl, 5.4f); p.Stroke(bone, 3f);
            p.Begin(); for (int i = 0; i < 5; i++) { float x = -14 + i * 7, y = -9 + Math.Abs(i - 1) * 1.4f; p.AddCurve(x, y, x - 3, y + 12, x + 3, y + 20 - i * 1.6f); } p.Stroke(bl, 3.4f); p.Stroke(bone, 1.6f);
            p.Begin(); p.AddBlob(0.5f, -44, -8, -36, -18, -24, -16, -20, -4, -26, 6, -40, 6); p.Paint(bone, bl, 1.6f);
            p.Begin(); p.AddCircle(-36, -9, 2.6f); p.AddCircle(-29, -10, 2.2f); p.AddCircle(-32, -3, 1.6f); p.Fill(Col.Hex(0x2a2014));
            p.Begin(); p.AddLines(-42, 3, -41, 7); p.AddLines(-38, 4, -37, 8); p.AddLines(-34, 4, -33, 8); p.Stroke(bone, 1.3f);
            p.Begin(); p.AddLines(4, 4, 2, 22, -4, 26); p.AddLines(20, -2, 24, 16, 30, 20); p.Stroke(bl, 3.4f); p.Stroke(bone, 1.6f);
            p.Restore();
        }

        static void Cache(Painter p, Rng r)
        {
            // somebody buried a crate and then forgot the map
            p.Begin(); p.AddBlob(0.5f, 18, 78, 30, 40, 58, 30, 86, 42, 94, 80, 56, 92); p.Fill(Col.Hex(0x0b0d12, 0.55f));
            p.Save(); p.Translate(56, 64); p.Rotate(r.Range(-14f, 14f));
            Col k = Col.Hex(0x5f7a3a), kl = Col.Hex(0x1c2414);
            p.Rect(-22, -15, 44, 30, k, kl, 2f, 2.5f);
            p.Rect(-22, -15, 44, 8, k.Light(0.18f));
            p.Begin(); p.AddRect(-22, -7.6f, 44, 2); p.AddRect(-15, -15, 3, 30); p.AddRect(12, -15, 3, 30); p.Fill(kl.A(0.75f));
            p.Rect(-5, -10, 10, 8, Ak.Gold, Col.Hex(0x7a5310), 1.2f, 1.5f);
            p.Begin(); p.AddStar(0, 6, 6, 2.6f, 5); p.Fill(Ak.Paper.A(0.9f));
            p.Restore();
            p.Begin(); p.AddSparkle(82, 38, 4); p.AddSparkle(28, 46, 2.6f); p.Fill(Col.White.A(0.9f));
        }

        static void BuriedPipe(Painter p, Rng r, float W)
        {
            Col k = Col.Hex(0x6d8a8a), kl = Col.Hex(0x1c2a2c);
            float y = 50 + r.Range(-8f, 8f), x0 = 55 - W * 0.5f - 2, pw = W + 4;
            p.Rect(x0, y - 9, pw, 18, k, kl, 1.8f);
            p.Rect(x0, y - 7, pw, 4, k.Light(0.28f));
            p.Rect(x0, y + 4.6f, pw, 3, kl.A(0.35f));
            // a flanged joint, slightly leaking
            p.Rect(48, y - 12, 12, 24, k.Dark(0.12f), kl, 1.6f, 1.5f);
            p.Begin(); for (int i = 0; i < 3; i++) p.AddCircle(54, y - 8 + i * 8, 1.6f); p.Fill(kl);
            p.Begin(); p.AddBlob(0.5f, 20, y - 9, 28, y - 6, 34, y - 9, 30, y + 1, 22, y - 1); p.AddBlob(0.5f, 76, y + 9, 84, y + 3, 92, y + 9); p.Fill(Col.Hex(0xa8552a, 0.85f));
            p.Begin(); p.AddDrop(54, y + 20, 2.6f, 7); p.AddDrop(57, y + 32, 1.8f, 5); p.Paint(Col.Hex(0x9be564), Col.Hex(0x254a12), 0.9f);
            p.Ellipse(55, y + 44, 12, 3, Col.Hex(0x9be564, 0.7f));
        }

        // ------------------------------------------------------------------ cavity

        /// <summary>
        /// A dug-out cell, drawn in the same perspective as the rooms (the back wall, the cut faces either side, the
        /// floor of packed spoil) so the facility reads as one structure: a timber set at the front, a work light on a
        /// flex, rubble, and one thing somebody left behind.
        /// </summary>
        internal static void CavityImpl(Painter p, float w, float h, uint seed, ThemeDef theme, int depth)
        {
            if (BadBox(p, w, h)) return;
            var c = new Pal(theme);
            var r = new Rng(Rng.Mix(seed, 0xd16d16u));
            float u = h / 110f, W = w / u;
            const float SL = 4f, TOP = 5f, BOT = 106f, T = 11f, F = 96f;
            float L = SL + 8, R = W - SL - 8;
            Col rock = RockTone(c, theme, depth, 0.5f), ln = rock.Dark(0.6f);
            Col wood = Ak.Wood, wl = Col.Hex(0x2e1c0e), warm = Col.Hex(0xffd88a);
            p.Save(); p.Scale(u);
            p.Rect(0, 0, W, 110, rock.Dark(0.55f));
            // back wall, pick-marked, with a boss of harder rock the crew went round
            p.Begin(); p.AddPoly(L, T, R, T, R, F, L, F); p.Fill(rock.Dark(0.4f));
            p.Begin(); for (int i = 0; i < 7; i++) { float x = r.Range(L + 4, R - 10), y = r.Range(T + 10, F - 10), l = r.Range(4f, 8f); p.MoveTo(x, y); p.LineTo(x + l, y + l * 0.6f); } p.Stroke(rock.Dark(0.62f).A(0.85f), 1.4f);
            {
                float bx = r.Range(L + 18, R - 18), by = r.Range(40f, 70f);
                var boss = Lump(r, bx, by, r.Range(9f, 15f), r.Range(6f, 9f), 7, 0.2f);
                p.Begin(); p.AddBlob(0.5f, boss); p.Fill(rock.Dark(0.26f));
                p.Begin(); p.AddBlob(0.5f, Shrink(boss, bx, by, 0.6f, -2, -2.4f)); p.Fill(rock.Dark(0.12f).A(0.8f));
            }
            // ceiling and the two cut faces (the light comes from the front, so the left face is lit a touch more)
            p.Begin(); p.AddPoly(SL, TOP, W - SL, TOP, R, T, L, T); p.Fill(rock.Dark(0.66f));
            p.Begin(); p.AddPoly(SL, TOP, L, T, L, F, SL, BOT); p.Fill(rock.Dark(0.24f));
            p.Begin(); p.AddPoly(W - SL, TOP, R, T, R, F, W - SL, BOT); p.Fill(rock.Dark(0.38f));
            // floor of packed spoil, barrow ruts running out to the front
            Col dirt = Col.Lerp(rock, Col.Hex(0x8a6a48), 0.3f);
            p.Begin(); p.AddPoly(L, F, R, F, W - SL, BOT, SL, BOT); p.Fill(dirt.Dark(0.1f));
            {
                float a = r.Range(0.3f, 0.5f), b = a + 0.1f;
                Func<float, float, float> fx = (fu, fv) => Ak.Lerp(L + (R - L) * fu, SL + (W - 2 * SL) * fu, fv);
                p.Begin(); p.MoveTo(fx(a, 0), F); p.LineTo(fx(a, 1), BOT); p.MoveTo(fx(b, 0), F); p.LineTo(fx(b, 1), BOT); p.Stroke(dirt.Dark(0.4f).A(0.6f), 1f, false);
            }
            // the set further in, in shadow
            p.Begin(); p.AddRect(L + 1, T + 1, 4, F - T - 1); p.AddRect(R - 5, T + 1, 4, F - T - 1); p.AddRect(L - 1, T, R - L + 2, 4); p.Paint(wood.Dark(0.5f), wl, 1f);
            // the hollow swallows the light at its edges
            p.Vignette(SL, TOP, W - 2 * SL, BOT - TOP, 22, Col.Black.A(0.5f), 3, 1.6f);
            // the work light, hung off the front cap on a flex
            float lx = r.Range(W * 0.36f, W * 0.64f), ly = 34 + r.Range(-4f, 6f);
            p.Glow(lx, ly + 6, W * 0.46f, 44, warm.A(0.24f), 5, 1.5f);
            p.Glow(lx, F + 5, W * 0.3f, 6, warm.A(0.26f), 2, 1.2f);
            p.Begin(); p.AddCurve(lx - 6, TOP + 6, lx - 3, (TOP + ly) * 0.5f, lx, ly - 3); p.Stroke(Col.Hex(0x15171a), 1.1f);
            p.Begin(); p.AddRect(lx - 1.6f, ly - 4, 3.2f, 2.4f, 0.6f); p.AddCircle(lx, ly, 2.6f); p.Fill(Col.Hex(0xfff4c8));
            p.Begin(); p.AddLines(lx - 2.6f, ly - 1, lx, ly + 3.4f, lx + 2.6f, ly - 1); p.AddLines(lx - 3, ly, lx + 3, ly); p.Stroke(Col.Hex(0x15171a, 0.8f), 0.7f, false);
            // rubble along the front
            p.Begin();
            int n = 3 + r.Range(0, 3);
            for (int i = 0; i < n; i++) p.AddBlob(0.4f, Lump(r, r.Range(SL + 12, W - SL - 12), BOT - 2 + r.Range(-1.6f, 1f), r.Range(3f, 6.4f), r.Range(2.4f, 4.2f), 5, 0.2f));
            p.Paint(rock.Light(0.1f), ln, 1.1f);
            // one thing somebody left behind
            int extra = r.Range(0, 5);
            if (extra == 0)
            {
                // pick and shovel against the left face
                float x = SL + 12;
                p.Begin(); p.AddLines(x, BOT - 2, x + 7, 62); p.AddLines(x + 10, BOT - 2, x + 14, 60); p.Stroke(wl, 3.2f); p.Stroke(wood, 1.6f);
                p.Begin(); p.AddCurve(x + 1, 58, x + 7, 60, x + 14, 68); p.AddPoly(x + 11, 54, x + 17, 54, x + 17.6f, 62, x + 14, 64.6f, x + 10.6f, 62); p.Stroke(Col.Hex(0x1c2024), 3f);
                p.Begin(); p.AddCurve(x + 1, 58, x + 7, 60, x + 14, 68); p.Stroke(Ak.Steel, 1.4f);
            }
            else if (extra == 1)
            {
                // a barrow
                float x = r.Range(W * 0.3f, W * 0.62f), y = BOT - 6;
                p.Begin(); p.AddLines(x + 12, y - 6, x + 24, y - 10); p.Stroke(wl, 2f);
                p.Begin(); p.AddPoly(x - 10, y - 12, x + 14, y - 12, x + 9, y - 2, x - 5, y - 2); p.Paint(Col.Hex(0x4f7a5a), Col.Hex(0x16241a), 1.2f);
                p.Begin(); p.AddCircle(x - 6, y + 1, 3.4f); p.Paint(Col.Hex(0x23262c), Col.Hex(0x0b0d10), 1f);
            }
            else if (extra == 2)
            {
                // supplies
                float x = R - 22;
                p.Begin(); p.AddRect(x, BOT - 15, 15, 12, 1); p.AddRect(x + 3, BOT - 25, 11, 10, 1); p.Paint(wood.Dark(0.1f), wl, 1.1f);
                p.Begin(); p.AddLines(x, BOT - 9, x + 15, BOT - 9); p.AddLines(x + 3, BOT - 20, x + 14, BOT - 20); p.Stroke(wl.A(0.6f), 0.9f, false);
            }
            else if (extra == 3)
            {
                // the survey stake: somebody has plans for this hole
                float x = r.Range(W * 0.55f, W * 0.72f);
                p.Begin(); p.AddLines(x, BOT - 2, x, BOT - 22); p.Stroke(wl, 2.4f); p.Stroke(wood.Light(0.2f), 1.1f);
                p.Begin(); p.AddPoly(x, BOT - 22, x + 9, BOT - 19, x, BOT - 16); p.Fill(Col.Hex(0xff6a3d));
            }
            // the set at the front: two posts, a cap, knee braces, lit from inside
            p.Begin(); p.AddPoly(SL + 5, TOP + 7, SL + 14, TOP + 7, SL + 5, TOP + 16); p.AddPoly(W - SL - 5, TOP + 7, W - SL - 14, TOP + 7, W - SL - 5, TOP + 16); p.Paint(wood.Dark(0.15f), wl, 1.1f);
            p.Begin(); p.AddRect(SL - 1, TOP + 2, 6, BOT - TOP - 2, 0.8f); p.AddRect(W - SL - 5, TOP + 2, 6, BOT - TOP - 2, 0.8f); p.AddRect(SL - 3, TOP, W - 2 * SL + 6, 7, 1); p.Paint(wood, wl, 1.3f);
            p.Begin(); p.AddRect(SL - 2, TOP + 0.8f, W - 2 * SL + 4, 1.3f); p.AddRect(SL + 3.4f, TOP + 7, 1.2f, BOT - TOP - 8); p.AddRect(W - SL - 4.2f, TOP + 7, 1.2f, BOT - TOP - 8); p.Fill(warm.A(0.3f));
            p.Begin(); p.AddLines(SL + 1.4f, TOP + 10, SL + 1.4f, BOT - 2); p.AddLines(W - SL - 2.6f, TOP + 10, W - SL - 2.6f, BOT - 2); p.AddLines(SL + 6, TOP + 3.6f, W - SL - 6, TOP + 3.6f); p.Stroke(wl.A(0.4f), 0.8f, false);
            // the rock it was cut from: a rough frame round the opening
            {
                var fr = new List<float>();
                int k = 7;
                for (int i = 0; i <= k; i++) { fr.Add(SL + (W - 2 * SL) * i / k); fr.Add(i == 0 || i == k ? TOP : TOP - r.Range(0f, 1.6f)); }
                for (int i = k; i >= 0; i--) { fr.Add(SL + (W - 2 * SL) * i / k); fr.Add(i == 0 || i == k ? BOT : BOT + r.Range(0f, 1.6f)); }
                p.Begin(); p.MoveTo(0, 0); p.LineTo(0, 110); p.LineTo(W, 110); p.LineTo(W, 0); p.Close(); p.AddPoly(fr.ToArray()); p.Fill(rock);
                p.Begin(); p.AddRect(0, 0, W, 0.9f); p.AddRect(0, 0, 0.9f, 110); p.Fill(rock.Light(0.2f).A(0.25f));
                p.Begin(); p.AddRect(0, 109, W, 1); p.AddRect(W - 0.9f, 0, 0.9f, 110); p.Fill(Col.Black.A(0.3f));
            }
            p.Restore();
        }

        // ------------------------------------------------------------------ lift

        static readonly byte[] Seg7 = { 0x3f, 0x06, 0x5b, 0x4f, 0x66, 0x6d, 0x7d, 0x07, 0x7f, 0x6f };

        /// <summary>The lit (or unlit) segments of a seven-segment digit in a dw x dh box, strokes t thick.</summary>
        static void AddDigit(Painter p, float x, float y, float dw, float dh, float t, int digit, bool lit)
        {
            int segs = Seg7[Math.Max(0, Math.Min(9, digit))];
            float hh = dh * 0.5f, vs = hh - t * 1.5f;
            for (int i = 0; i < 7; i++)
            {
                if (((segs >> i & 1) != 0) != lit) continue;
                switch (i)
                {
                    case 0: p.AddRect(x + t, y, dw - 2 * t, t); break;
                    case 1: p.AddRect(x + dw - t, y + t, t, vs); break;
                    case 2: p.AddRect(x + dw - t, y + hh + t * 0.5f, t, vs); break;
                    case 3: p.AddRect(x + t, y + dh - t, dw - 2 * t, t); break;
                    case 4: p.AddRect(x, y + hh + t * 0.5f, t, vs); break;
                    case 5: p.AddRect(x, y + t, t, vs); break;
                    default: p.AddRect(x + t, y + hh - t * 0.5f, dw - 2 * t, t); break;
                }
            }
        }

        /// <summary>
        /// One landing of the lift shaft: a concrete-lined shaft (slabs and walls that line up with the rooms' frames),
        /// guide rails and hoist ropes in front of riveted plate, landing doors with the level on a counter above, and the
        /// car itself waiting at the top landing.
        /// </summary>
        internal static void LiftImpl(Painter p, float w, float h, ThemeDef theme, int depth)
        {
            if (BadBox(p, w, h)) return;
            var c = new Pal(theme);
            float u = h / 110f, W = w / u, cx = W * 0.5f;
            const float SL = 4f, TOP = 5f, BOT = 106f;
            Col dk = Col.Hex(0x0b0e12), plate = Col.Lerp(c.wallD, Col.Hex(0x37414a), 0.5f).Dark(0.2f);
            Col steel = Col.Lerp(Col.Hex(0x8e9aa2), c.wall, 0.25f), lit = c.light;
            bool car = depth == 0;
            p.Save(); p.Scale(u);
            // riveted plate at the back of the shaft
            p.Rect(0, 0, W, 110, plate);
            p.Begin(); p.AddLines(SL, 30, W - SL, 30); p.AddLines(SL, 72, W - SL, 72); p.AddLines(W * 0.27f, TOP, W * 0.27f, BOT); p.AddLines(W * 0.73f, TOP, W * 0.73f, BOT); p.Stroke(dk.A(0.55f), 1f, false);
            p.Begin(); for (float x = SL + 6; x < W - SL - 3; x += 7.5f) { p.AddCircle(x, 27.6f, 0.75f); p.AddCircle(x, 69.6f, 0.75f); } p.Fill(plate.Light(0.25f).A(0.7f));
            float dw = Math.Min(W * 0.42f, 50), d0 = cx - dw * 0.5f, dTop = 50;
            if (!car)
            {
                // landing doors in their frame
                p.Begin(); p.AddRect(d0 - 4, dTop - 4, dw + 8, BOT - dTop + 4, 1); p.Paint(plate.Light(0.16f), dk, 1.2f);
                p.Begin(); p.AddRect(d0, dTop, dw * 0.5f - 0.4f, BOT - dTop); p.AddRect(cx + 0.4f, dTop, dw * 0.5f - 0.4f, BOT - dTop); p.Paint(steel, dk, 1f);
                p.Begin(); p.AddRect(d0 + 2.4f, dTop + 2, 2, BOT - dTop - 10); p.AddRect(cx + 2.8f, dTop + 2, 2, BOT - dTop - 10); p.Fill(Col.White.A(0.3f));
                p.Begin(); p.AddRect(d0, BOT - 8, dw, 8); p.Fill(Ak.Hazard.Dark(0.1f));
                p.Begin(); for (float x = d0; x < d0 + dw - 2; x += 6) p.AddPoly(x, BOT, x + 3, BOT, x + 6, BOT - 8, x + 3, BOT - 8); p.Fill(Ak.HazardDark);
                p.Begin(); p.AddLines(cx, dTop, cx, BOT); p.AddLines(d0 + dw * 0.25f, dTop + 10, d0 + dw * 0.25f, BOT - 12); p.AddLines(d0 + dw * 0.75f, dTop + 10, d0 + dw * 0.75f, BOT - 12); p.Stroke(dk.A(0.55f), 0.9f, false);
                // call button
                p.Rect(d0 + dw + 6, 72, 6, 11, plate.Dark(0.2f), dk, 0.9f, 1);
                p.Circle(d0 + dw + 9, 77.5f, 1.6f, Ak.Red.Light(0.1f));
            }
            // the level counter above the doors
            {
                int level = Math.Max(0, Math.Min(99, depth + 1));
                float pw = 20, px = car ? SL + 12 : cx - pw * 0.5f, py = car ? 11 : 34;
                p.Rect(px, py, pw, 12, Col.Hex(0x07090c), plate.Light(0.2f), 1f, 1.5f);
                if (depth >= 0)
                {
                    p.Glow(px + pw * 0.5f, py + 6, 16, 9, lit.A(0.24f), 2, 1.3f);
                    p.Begin(); AddDigit(p, px + 3, py + 2, 6, 8, 1.3f, level / 10, false); AddDigit(p, px + 11, py + 2, 6, 8, 1.3f, level % 10, false); p.Fill(lit.A(0.1f));
                    p.Begin(); AddDigit(p, px + 3, py + 2, 6, 8, 1.3f, level / 10, true); AddDigit(p, px + 11, py + 2, 6, 8, 1.3f, level % 10, true); p.Fill(lit);
                }
            }
            if (car)
            {
                // the car, waiting at the top with its doors open and its light on
                float x0 = SL + 12, x1 = W - SL - 12, y0 = 30, cw = x1 - x0;
                p.Begin(); p.AddRect(x0, y0, cw, BOT - y0, 1.5f); p.Paint(steel.Dark(0.1f), dk, 1.4f);
                p.Begin(); p.AddRect(x0 + 5, y0 + 6, cw - 10, BOT - y0 - 8); p.Fill(Col.Lerp(c.wall, Col.Hex(0xd8cdb2), 0.3f));
                p.Begin(); for (int i = 1; i < 4; i++) { float x = x0 + 5 + (cw - 10) * i / 4; p.MoveTo(x, y0 + 10); p.LineTo(x, BOT - 8); } p.Stroke(Col.Black.A(0.2f), 0.9f, false);
                p.Glow(cx, y0 + 10, cw * 0.5f, 34, Col.Hex(0xfff2d0, 0.26f), 3, 1.4f);
                p.Begin(); p.AddRect(x0 + 8, y0 + 7, cw - 16, 2, 1); p.Fill(Col.Hex(0xfffbe8));
                p.Begin(); p.AddRect(x0 + 5, BOT - 8, cw - 10, 6); p.Fill(Col.Lerp(c.floor, Col.Hex(0x5a6066), 0.4f));
                p.Begin(); p.AddLines(x0 + 8, 72, x1 - 8, 72); p.Stroke(dk, 2.4f); p.Stroke(Ak.SteelLight, 1.1f);
                p.Begin(); p.AddRect(x0 + 5, y0 + 6, 3, BOT - y0 - 8); p.AddRect(x1 - 8, y0 + 6, 3, BOT - y0 - 8); p.Fill(steel.Dark(0.25f));
                // crosshead and the ropes it hangs from
                p.Begin(); p.AddRect(x0 - 2, y0 - 5, cw + 4, 5, 1); p.Paint(Col.Hex(0x3a4148), dk, 1.1f);
                p.Begin(); p.AddLines(cx - 3, TOP, cx - 3, y0 - 5); p.AddLines(cx + 3, TOP, cx + 3, y0 - 5); p.Stroke(dk, 2.2f, false); p.Stroke(Ak.Steel, 0.9f, false);
            }
            else
            {
                // hoist ropes and the counterweight chain pass through
                float rx = d0 - 10;
                p.Begin(); p.AddLines(rx - 2, TOP, rx - 2, BOT); p.AddLines(rx + 2, TOP, rx + 2, BOT); p.Stroke(dk, 2.2f, false); p.Stroke(Ak.Steel, 0.9f, false);
                p.Begin(); for (float y = TOP + 3; y < BOT; y += 6.4f) p.AddEllipse(d0 + dw + 14, y, 1.2f, 2.2f); p.Stroke(Ak.SteelDark, 0.9f);
            }
            // guide rails either side
            p.Begin(); p.AddRect(SL + 1.5f, TOP, 5, BOT - TOP); p.AddRect(W - SL - 6.5f, TOP, 5, BOT - TOP); p.Paint(Ak.SteelDark, dk, 1f);
            p.Begin(); p.AddRect(SL + 2.8f, TOP, 1.4f, BOT - TOP); p.AddRect(W - SL - 5.2f, TOP, 1.4f, BOT - TOP); p.Fill(Ak.SteelLight.A(0.6f));
            p.Begin(); for (int i = 0; i < 2; i++) { float y = 20 + i * 52; p.AddRect(SL, y, 8, 5, 1); p.AddRect(W - SL - 8, y, 8, 5, 1); } p.Paint(plate.Light(0.1f), dk, 0.9f);
            // a deep shaft: dark at the walls and under the slab above
            p.EdgeShade(SL, TOP, 18, BOT - TOP, Lighting.Left, Col.Black.A(0.42f), 3, 1.4f);
            p.EdgeShade(W - SL - 18, TOP, 18, BOT - TOP, Lighting.Right, Col.Black.A(0.46f), 3, 1.4f);
            p.EdgeShade(SL, TOP, W - 2 * SL, 16, Lighting.Top, Col.Black.A(0.4f), 2, 1.3f);
            // landing lamp
            p.Glow(W - SL - 14, TOP + 9, 20, 16, lit.A(0.36f), 3, 1.6f);
            p.Begin(); p.AddRect(W - SL - 17, TOP + 6, 6, 4, 1.5f); p.Paint(lit, dk, 0.9f);
            // the concrete the shaft is cast in: slabs that line up with the rooms' and a wall either side
            Col conc = Col.Lerp(c.rock, Col.Hex(0x80878b), 0.6f);
            p.Begin(); p.AddRect(0, 0, W, TOP); p.AddRect(0, BOT, W, 110 - BOT); p.AddRect(0, TOP, SL, BOT - TOP); p.AddRect(W - SL, TOP, SL, BOT - TOP); p.Fill(conc);
            p.Begin(); p.AddRect(SL, BOT, W - 2 * SL, 1.8f); p.Fill(Ak.Hazard);
            p.Begin(); for (float x = SL; x < W - SL - 2; x += 5) p.AddPoly(x, BOT + 1.8f, x + 2.5f, BOT + 1.8f, x + 4, BOT, x + 1.5f, BOT); p.Fill(Ak.HazardDark);
            p.Begin(); p.AddRect(0, 0, W, 0.8f); p.AddRect(0, TOP, 0.7f, BOT - TOP); p.Fill(Col.White.A(0.22f));
            p.Begin(); p.AddRect(0, 109, W, 1); p.AddRect(W - 0.8f, 0, 0.8f, 110); p.AddRect(SL, TOP, W - 2 * SL, 0.9f); p.Fill(Col.Black.A(0.4f));
            p.Restore();
        }

        // ------------------------------------------------------------------ surface

        static Col Mix3(Col night, Col dawn, Col day, float sun, float edge)
        {
            // sun: -1 midnight .. +1 noon; edge: how close to the horizon the sun is (1 at sunrise / sunset)
            Col k = sun >= 0 ? Col.Lerp(dawn, day, Ak.Clamp01(sun * 1.6f)) : Col.Lerp(dawn, night, Ak.Clamp01(-sun * 2.2f));
            return Col.Lerp(k, dawn, edge * 0.35f);
        }

        internal static void SurfaceImpl(Painter p, float w, float h, float dayPhase, float t, bool siege, float entrance = 0.5f)
        {
            if (BadBox(p, w, h)) return;
            t = Ak.Safe(t, 0); dayPhase = Ak.Safe(dayPhase, 0.5f); dayPhase -= (float)Math.Floor(dayPhase);
            float u = h / 110f, W = w / u;
            float sun = -(float)Math.Cos(dayPhase * Math.PI * 2);          // -1 midnight, +1 noon
            float edge = 1 - Math.Min(1, Math.Abs(sun) * 2.4f);
            float night = Ak.Clamp01(-sun * 2.4f + 0.15f);
            Col skyTop = Mix3(Col.Hex(0x0c1026), Col.Hex(0x6a4a7a), Col.Hex(0x5fb0d8), sun, edge);
            Col skyLow = Mix3(Col.Hex(0x1c2444), Col.Hex(0xf0935a), Col.Hex(0xbfe0d8), sun, edge);
            Col haze = Mix3(Col.Hex(0x2a3050), Col.Hex(0xf7c66a), Col.Hex(0xe8e8c0), sun, edge);
            if (siege) { skyTop = Col.Lerp(skyTop, Col.Hex(0x3a0c14), 0.6f); skyLow = Col.Lerp(skyLow, Col.Hex(0xc8352b), 0.55f); haze = Col.Lerp(haze, Col.Hex(0xff8a3d), 0.5f); }
            float G = 84;                                                   // ground line
            p.Save(); p.Scale(u);
            p.VRamp(0, 0, W, 110, skyTop, skyLow, 7);
            p.EdgeShade(0, 40, W, 50, Lighting.Bottom, haze.A(0.85f), 4, 1.4f);
            // stars
            if (night > 0.2f)
            {
                var r = new Rng(0x57a45u);
                p.Begin(); int n = (int)Math.Min(90, W / 9f);
                for (int i = 0; i < n; i++) { float x = r.Range(2f, W - 2), y = r.Range(3f, 54f), s = r.Range(0.5f, 1.1f); if (((int)Math.Floor(t * 2) + i) % 11 == 0) s *= 0.4f; p.AddCircle(x, y, s); }
                p.Fill(Col.White.A(0.85f * (night - 0.2f) / 0.8f));
            }
            // sun and moon ride one arc
            float ax = W * 0.34f, arcW = Math.Min(W * 0.3f, 420), arcH = 66;
            float sx = ax - arcW * (float)Math.Sin(dayPhase * Math.PI * 2), sy = G + 4 - arcH * sun;
            if (sun > -0.25f)
            {
                Col sc = Col.Lerp(Col.Hex(0xff8a3d), Col.Hex(0xfff2b0), Ak.Clamp01(sun * 2));
                p.Glow(sx, sy, 58, 34, sc.A(0.42f), 4, 1.7f);
                p.Circle(sx, sy, 11, sc); p.Circle(sx - 2, sy - 2, 6.5f, Col.White.A(0.55f));
            }
            if (sun < 0.25f)
            {
                float mx = ax + (ax - sx), my = G + 4 + arcH * sun;
                p.Glow(mx, my, 34, 30, Col.Hex(0xdfe8ff, 0.28f), 3, 1.8f); p.Circle(mx, my, 9, Col.Hex(0xeef2ff));
                p.Begin(); p.AddCircle(mx - 3, my - 2, 2); p.AddCircle(mx + 3, my + 3, 1.4f); p.AddCircle(mx + 2, my - 4, 1); p.Fill(Col.Hex(0xb8c2de));
            }
            float dark = 0.25f + 0.55f * night;
            // clouds
            {
                var r = new Rng(0xc10dd5u);
                p.Begin();
                for (float x0 = 40; x0 < W + 80; x0 += 210)
                {
                    float x = (x0 + t * 3 + r.Range(-40f, 40f)) % (W + 120) - 60, y = r.Range(14f, 40f), s = r.Range(0.8f, 1.3f);
                    p.AddEllipse(x, y, 22 * s, 5 * s); p.AddEllipse(x - 12 * s, y - 3 * s, 10 * s, 5 * s); p.AddEllipse(x + 8 * s, y - 4.6f * s, 12 * s, 6 * s);
                }
                p.Fill((siege ? Col.Hex(0x4a1c20) : Col.Lerp(Col.White, skyTop, 0.3f + 0.5f * night)).A(0.55f));
            }
            // distant mesas, lost in the haze (atmospheric depth behind the city)
            {
                var r = new Rng(0xfa7u);
                var ridge = new List<float> { -10, G + 2, -10, G - 30 };
                for (float x = 0; x < W + 60; x += r.Range(50f, 110f)) { float y = G - r.Range(18f, 40f); ridge.Add(x); ridge.Add(y); ridge.Add(x + r.Range(18f, 40f)); ridge.Add(y + r.Range(-3f, 2f)); }
                ridge.Add(W + 70); ridge.Add(G + 2);
                p.Begin(); p.AddPoly(ridge.ToArray()); p.Fill(Col.Lerp(haze, skyTop, 0.35f).A(0.5f));
            }
            // far skyline: what is left of the city
            Col far = Col.Lerp(Col.Lerp(skyLow, Col.Hex(0x3a3448), 0.55f), Col.Hex(0x0c1020), dark * 0.6f);
            {
                var r = new Rng(0xc177u);
                p.Begin();
                float x = -10;
                while (x < W + 10)
                {
                    float bw = r.Range(9f, 22f), bh = r.Range(8f, 34f);
                    if (r.Chance(0.3f)) { x += r.Range(14f, 60f); continue; }
                    if (r.Chance(0.45f)) p.AddPoly(x, G, x, G - bh, x + bw * 0.3f, G - bh - 3, x + bw * 0.5f, G - bh + 5, x + bw * 0.8f, G - bh + 1, x + bw, G - bh + 8, x + bw, G);
                    else p.AddRect(x, G - bh, bw, bh);
                    x += bw + r.Range(1f, 12f);
                }
                p.Fill(far);
                // a few windows still lit: nobody knows by whom
                if (night > 0.3f)
                {
                    var r2 = new Rng(0x11d0u);
                    p.Begin(); for (float wx = 30; wx < W; wx += r2.Range(40f, 120f)) p.AddRect(wx, G - r2.Range(8f, 20f), 1.6f, 2);
                    p.Fill(Col.Hex(0xfff2b0, 0.8f));
                }
            }
            // dunes and ground
            Col sand = Col.Lerp(Col.Hex(0xb89a62), Col.Hex(0x1c1c2a), dark), sandD = Col.Lerp(Col.Hex(0x8a6a44), Col.Hex(0x12121e), dark);
            if (siege) { sand = Col.Lerp(sand, Col.Hex(0x7a2a1c), 0.35f); sandD = Col.Lerp(sandD, Col.Hex(0x4a140c), 0.35f); }
            {
                var pts = new List<float> { -4, 110, -4, G - 3 };
                var r = new Rng(0xd00eu);
                for (float x = 30; x < W; x += 70) { pts.Add(x); pts.Add(G - r.Range(0f, 9f)); }
                pts.Add(W + 4); pts.Add(G - 2); pts.Add(W + 4); pts.Add(110);
                p.Begin(); p.AddBlob(0.35f, pts.ToArray()); p.Fill(sandD);
            }
            p.VRamp(0, G + 3, W, 110 - G - 3, sand.Light(0.06f), Col.Lerp(sand, sandD, 0.7f), 4);
            p.Rect(0, G + 3, W, 1.2f, Col.Lerp(sand, haze, 0.5f).A(0.6f));
            p.Begin(); { var r = new Rng(0x9e77u); for (float x = 10; x < W; x += r.Range(14f, 40f)) p.AddEllipse(x, r.Range(G + 8, 100f), r.Range(2f, 6f), 1.1f); } p.Fill(sandD.A(0.7f));
            // dry grass, the only thing still growing up here
            p.Begin(); { var r = new Rng(0x67a55u); for (float x = 6; x < W; x += r.Range(18f, 46f)) { float y = r.Range(G + 6, 99f), s = r.Range(2.4f, 4.4f); p.MoveTo(x - s * 0.6f, y - s); p.LineTo(x, y); p.LineTo(x + s * 0.7f, y - s * 1.1f); p.MoveTo(x, y); p.LineTo(x + 0.4f, y - s * 1.3f); } }
            p.Stroke(Dim(Col.Hex(0x9a9658), dark), 0.9f, false);

            Col ink = Col.Lerp(Col.Hex(0x2a2520), Col.Hex(0x05060c), dark);
            // scenery repeats along the strip so any width is furnished; the entrance sits in the middle
            float ex = W * Ak.Clamp(Ak.Safe(entrance, 0.5f), 0.08f, 0.92f);
            {
                var r = new Rng(0x5ce0e1u);
                int k = 0;
                for (float x = 46; x < W - 30; x += r.Range(96f, 150f), k++)
                {
                    if (Math.Abs(x - ex) < 74) continue;
                    SurfaceProp(p, x, G + 3, (k * 5 + (int)(x / 31f)) % 6, dark, ink, t);
                }
            }
            Entrance(p, ex, G + 3, dark, ink, night, t);

            if (siege)
            {
                // the overdue Extinction Event, arriving
                var r = new Rng(0x51e6eu);
                int n = Math.Max(2, (int)(W / 260f));
                for (int i = 0; i < n; i++)
                {
                    float x = W * (i + 0.5f) / n + r.Range(-40f, 40f) + Ak.Wave(t, 5f + i, i * 0.2f) * 12, y = r.Range(16f, 38f) + Ak.Wave(t, 2.3f, i * 0.3f) * 2, s = r.Range(0.8f, 1.25f);
                    if (Math.Abs(x - ex) < 46) x += 90;
                    p.Begin(); p.AddPoly(x - 5 * s, y + 3 * s, x + 5 * s, y + 3 * s, x + 16 * s, G + 6, x - 16 * s, G + 6); p.Fill(Col.Hex(0xb6ff8a, 0.16f + 0.05f * Ak.Wave(t, 0.4f, i * 0.3f)));
                    p.Begin(); p.AddSector(x, y - 1.6f * s, 7 * s, 180, 360); p.Paint(Col.Hex(0xb6ff8a), Col.Hex(0x12301a), 1.2f);
                    p.Ellipse(x, y, 18 * s, 4.6f * s, Col.Hex(0x59636e), Col.Hex(0x12161c), 1.4f);
                    p.Begin(); for (int j = -2; j <= 2; j++) p.AddCircle(x + j * 6.4f * s, y + 0.6f * s, 1.3f * s); p.Fill(((int)Math.Floor(t * 4) + i) % 2 == 0 ? Ak.Red : Ak.Hazard);
                    p.Ellipse(x, G + 6, 15 * s, 2.4f, Col.Hex(0xb6ff8a, 0.3f));
                }
                // fires on the skyline
                p.Begin(); for (float x = 70; x < W; x += 190) { float fl = 1 + 0.2f * Ak.Wave(t, 0.4f, x * 0.01f); p.AddDrop(x, G - 2, 5, 14 * fl); p.AddDrop(x + 9, G - 1, 3.4f, 9 * fl); } p.Fill(Col.Hex(0xff7a1a, 0.9f));
                p.Begin(); for (float x = 70; x < W; x += 190) { float d = (t * 4) % 10; p.AddCircle(x + 3, G - 22 - d, 5); p.AddCircle(x + 8, G - 32 - d, 7); p.AddCircle(x + 16, G - 44 - d, 9); } p.Fill(Col.Hex(0x1a0c10, 0.4f));
                p.Rect(0, 0, W, 110, Col.Hex(0xc8352b, 0.08f + 0.04f * Ak.Wave(t, 1.2f)));
            }
            else if (night > 0.5f)
            {
                p.Rect(0, 0, W, 110, Col.Hex(0x0c1026, 0.18f));
            }
            // last, and untouched by the sky: the cut through the topsoil, the same earth the first row of rock starts in
            {
                Col soil = Col.Lerp(GroundTone(0), Col.Hex(0x3a2f2a), 0.18f);
                var r = new Rng(0x5011u);
                var cut = new List<float> { -2, 111, -2, 103 };
                for (float x = 0; x <= W + 8; x += 8) { cut.Add(x); cut.Add(102.4f + r.Range(-0.8f, 0.8f)); }
                cut.Add(W + 2); cut.Add(111);
                p.EdgeShade(0, 90, W, 13, Lighting.Bottom, Col.Black.A(0.22f), 2, 1.2f);
                p.Begin(); p.AddPoly(cut.ToArray()); p.Fill(soil);
                p.Begin(); p.AddLines(cut.GetRange(2, cut.Count - 4).ToArray()); p.Stroke(Col.Lerp(sand, soil, 0.5f).A(0.8f), 1.2f);
            }
            p.Restore();
        }

        static Col Dim(Col k, float dark) { return Col.Lerp(k, Col.Hex(0x0c1020), dark * 0.72f); }

        static void SurfaceProp(Painter p, float x, float g, int kind, float dark, Col ink, float t)
        {
            switch (kind)
            {
                case 0:
                    {
                        // dead tree
                        Col k = Dim(Col.Hex(0x5a4634), dark);
                        p.Begin(); p.AddTaper(6, 2, 0, x, g + 2, x - 2, g - 18, x + 3, g - 34); p.AddTaper(3, 1, 0, x - 1, g - 16, x - 12, g - 24, x - 16, g - 34); p.AddTaper(2.6f, 0.8f, 0, x + 1, g - 24, x + 12, g - 30, x + 14, g - 40); p.AddTaper(1.6f, 0.6f, 0, x - 11, g - 24, x - 20, g - 24); p.Paint(k, ink, 1.2f);
                        break;
                    }
                case 1:
                    {
                        // a car that has been here a while
                        Col k = Dim(Col.Hex(0xa8552a), dark);
                        p.Begin(); p.AddRoundPoly(3, x - 22, g + 1, x - 22, g - 8, x - 12, g - 10, x - 6, g - 18, x + 10, g - 18, x + 16, g - 9, x + 24, g - 7, x + 24, g + 1); p.Paint(k, ink, 1.4f);
                        p.Begin(); p.AddPoly(x - 9, g - 10, x - 4, g - 16, x + 1, g - 16, x + 1, g - 10); p.AddPoly(x + 3, g - 16, x + 9, g - 16, x + 13, g - 10, x + 3, g - 10); p.Fill(Dim(Col.Hex(0x2a323b), dark));
                        p.Begin(); p.AddCircle(x - 12, g + 1, 4.6f); p.Paint(Dim(Col.Hex(0x23262c), dark), ink, 1.1f); p.Begin(); p.AddSector(x + 14, g + 2.4f, 4.6f, 180, 360); p.Fill(ink);
                        break;
                    }
                case 2:
                    {
                        // road sign, bent: the place name has been scratched out
                        p.Begin(); p.AddLines(x, g + 2, x + 3, g - 26); p.Stroke(ink, 2.6f); p.Stroke(Dim(Ak.Steel, dark), 1.2f);
                        p.Begin(); p.AddRectRot(x + 3, g - 30, 26, 12, 8, 1.5f); p.Paint(Dim(Col.Hex(0x3f8a6a), dark), ink, 1.3f);
                        p.Begin(); p.AddRectRot(x + 2, g - 31, 16, 2.2f, 8); p.AddRectRot(x + 4, g - 27, 10, 1.6f, 8); p.Fill(Dim(Ak.Paper, dark));
                        break;
                    }
                case 3:
                    {
                        // pylon, leaning
                        Col k = Dim(Col.Hex(0x59636e), dark);
                        p.Save(); p.Translate(x, g + 2); p.Rotate(-7);
                        p.Begin(); p.AddLines(-9, 0, -2, -52); p.AddLines(9, 0, 2, -52); p.AddLines(-14, -40, 14, -40); p.AddLines(-10, -48, 10, -48);
                        for (int i = 0; i < 4; i++) { float y = -i * 10, hw = 9 - i * 1.4f; p.MoveTo(-hw, y); p.LineTo(hw * 0.85f, y - 10); p.MoveTo(hw, y); p.LineTo(-hw * 0.85f, y - 10); }
                        p.Stroke(ink, 2.2f); p.Stroke(k, 0.9f);
                        p.Restore();
                        break;
                    }
                case 4:
                    {
                        // rubble and a shopping trolley
                        Col k = Dim(Col.Hex(0x8a8478), dark);
                        p.Begin(); p.AddPoly(x - 20, g + 2, x - 16, g - 8, x - 6, g - 11, x + 2, g - 5, x + 8, g + 2); p.AddPoly(x + 4, g + 2, x + 9, g - 5, x + 18, g - 4, x + 22, g + 2); p.Paint(k, ink, 1.3f);
                        p.Begin(); p.AddLines(x - 12, g - 11, x - 12, g - 20); p.AddLines(x - 7, g - 10, x - 5, g - 17); p.Stroke(ink, 1.3f);
                        p.Begin(); p.AddPoly(x + 26, g - 12, x + 40, g - 12, x + 38, g - 4, x + 28, g - 4); p.AddLines(x + 26, g - 12, x + 23, g - 15); p.Stroke(Dim(Ak.SteelLight, dark), 1.1f);
                        p.Begin(); p.AddCircle(x + 29, g - 1, 1.6f); p.AddCircle(x + 37, g - 1, 1.6f); p.Fill(ink);
                        break;
                    }
                default:
                    {
                        // cactus that has seen things
                        Col k = Dim(Col.Hex(0x5f8a4a), dark);
                        p.Begin(); p.AddRect(x - 4, g - 26, 8, 28, 4); p.AddRect(x - 14, g - 18, 5, 12, 2.5f); p.AddRect(x - 14, g - 10, 12, 5, 2.5f); p.AddRect(x + 9, g - 22, 5, 11, 2.5f); p.AddRect(x + 2, g - 15, 12, 5, 2.5f); p.Paint(k, ink, 1.3f);
                        p.Begin(); p.AddCircle(x - 1.6f, g - 18, 1.5f); p.AddCircle(x + 1.8f, g - 18, 1.5f); p.Fill(Col.White.A(0.9f)); p.Begin(); p.AddCircle(x - 1.3f, g - 17.6f, 0.7f); p.AddCircle(x + 2.1f, g - 17.6f, 0.7f); p.Fill(Ak.Ink);
                        break;
                    }
            }
        }

        /// <summary>The disguised entrance: a garden shed. Nobody has ever asked about the dish.</summary>
        static void Entrance(Painter p, float x, float g, float dark, Col ink, float night, float t)
        {
            Col wood = Dim(Col.Hex(0x8a6a44), dark), roof = Dim(Col.Hex(0x4f5b52), dark);
            // fence either side, one panel down
            p.Begin();
            for (int i = 0; i < 5; i++) { p.AddRect(x - 64 + i * 6, g - 12, 4, 14, 0.8f); if (i != 2) p.AddRect(x + 38 + i * 6, g - 12, 4, 14, 0.8f); }
            p.Paint(Dim(Col.Hex(0xb89a6a), dark), ink, 1f);
            p.Begin(); p.AddRectRot(x + 52, g - 1, 4, 13, 72, 0.8f); p.Paint(Dim(Col.Hex(0xb89a6a), dark), ink, 1f);
            // the shed
            p.Rect(x - 24, g - 30, 48, 32, wood, ink, 1.6f, 1);
            p.Begin(); for (int i = 1; i < 8; i++) { p.MoveTo(x - 24 + i * 6, g - 29); p.LineTo(x - 24 + i * 6, g + 1); } p.Stroke(ink.A(0.4f), 0.9f, false);
            p.Begin(); p.AddPoly(x - 30, g - 29, x + 30, g - 29, x + 20, g - 43, x - 20, g - 43); p.Paint(roof, ink, 1.6f);
            // blast door behind the shed door (ajar)
            p.Rect(x - 8, g - 23, 16, 25, Dim(Col.Hex(0x39424b), dark), ink, 1.3f, 1);
            p.Begin(); p.AddRect(x - 8, g - 23, 16, 3); p.Fill(Dim(Ak.Hazard, dark * 0.6f));
            p.Begin(); p.AddPoly(x - 8, g - 23, x - 17, g - 21, x - 17, g + 3, x - 8, g + 2); p.Paint(wood.Light(0.1f), ink, 1.3f);
            float glow = 0.5f + 0.2f * Ak.Wave(t, 1.6f);
            p.Begin(); p.AddRect(x - 5, g - 17, 10, 17, 1); p.Fill(Col.Hex(0x9be564, 0.25f + 0.5f * night * glow));
            // the bunker's light spilling out of the door: a giveaway after dark
            if (night > 0.15f) p.Glow(x - 2, g - 6, 30, 14, Col.Hex(0x9be564, 0.34f * night * glow), 3, 1.6f);
            // window, with a face-shaped silhouette pretending to be a rake
            p.Rect(x + 11, g - 22, 9, 9, Col.Lerp(Col.Hex(0xbfe9ff), Col.Hex(0xfff2b0), night), ink, 1.1f, 1);
            p.Begin(); p.AddLines(x + 15.5f, g - 22, x + 15.5f, g - 13); p.AddLines(x + 11, g - 17.5f, x + 20, g - 17.5f); p.Stroke(ink, 0.8f, false);
            // nothing to see here
            p.Begin(); p.AddLines(x - 38, g + 2, x - 38, g - 16); p.Stroke(ink, 2.2f);
            p.Begin(); p.AddRectRot(x - 38, g - 20, 20, 11, -5, 1.2f); p.Paint(Dim(Ak.Paper, dark * 0.7f), ink, 1.1f);
            p.Begin(); p.AddRectRot(x - 38, g - 22, 13, 1.6f, -5); p.AddRectRot(x - 37.6f, g - 19, 10, 1.6f, -5); p.Fill(Dim(Ak.Stamp, dark * 0.5f));
            // the dish, the periscope, the suspiciously thick cable
            p.Begin(); p.AddLines(x + 12, g - 41, x + 12, g - 52); p.Stroke(ink, 2f);
            p.Begin(); p.AddSector(x + 12, g - 54, 9, 20 + Ak.Wave(t, 9f) * 10, 200 + Ak.Wave(t, 9f) * 10); p.Paint(Dim(Ak.SteelLight, dark), ink, 1.3f);
            float sweep = Ak.Wave(t, 6f) * 3;
            p.Begin(); p.AddLines(x - 10, g - 42, x - 10, g - 52, x - 5 + sweep, g - 52); p.Stroke(ink, 3.4f); p.Stroke(Dim(Col.Hex(0x5f7a3a), dark), 1.8f);
            p.Circle(x - 4.4f + sweep, g - 52, 1.6f, Col.Hex(0x9be564));
            p.Begin(); p.AddCurve(x + 24, g - 6, x + 30, g + 1, x + 34, g + 2); p.Stroke(ink, 2.6f);
            // gnome on sentry duty
            float gx = x + 30;
            p.Begin(); p.AddRoundPoly(1.5f, gx - 3, g + 2, gx + 3, g + 2, gx + 2.4f, g - 5, gx - 2.4f, g - 5); p.Paint(Dim(Col.Hex(0x4f7ac8), dark), ink, 0.9f);
            p.Circle(gx, g - 7, 2.6f, Dim(Col.Hex(0xf5c9a2), dark), ink, 0.8f);
            p.Begin(); p.AddPoly(gx - 3, g - 8.4f, gx + 3, g - 8.4f, gx, g - 16); p.Paint(Dim(Ak.Red, dark * 0.7f), ink, 0.9f);
        }
    }
}
