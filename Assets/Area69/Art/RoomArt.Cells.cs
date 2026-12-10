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

        internal static void RockImpl(Painter p, float w, float h, uint seed, string feature, ThemeDef theme)
        {
            if (BadBox(p, w, h)) return;
            var c = new Pal(theme);
            var r = new Rng(Rng.Mix(seed, 0x0c0ffee1u));
            Col rock = c.rock, dk = rock.Dark(0.3f), lt = rock.Light(0.1f), ln = rock.Dark(0.55f);
            p.Save(); p.Scale(w / 110f, h / 110f);
            p.Rect(0, 0, 110, 110, rock);
            // strata lenses
            p.Begin();
            int bands = 2 + r.Range(0, 2);
            for (int i = 0; i < bands; i++)
            {
                float y = 16 + i * (80f / bands) + r.Range(-6f, 6f), x = r.Range(20f, 90f), rx = r.Range(26f, 46f), ry = r.Range(4f, 7.5f);
                rx = Math.Min(rx, Math.Min(x - 4, 106 - x));      // lenses stop at the cell wall
                p.AddBlob(0.5f, x - rx, y, x - rx * 0.4f, y - ry, x + rx * 0.5f, y - ry * 0.7f, x + rx, y + 1, x + rx * 0.3f, y + ry, x - rx * 0.5f, y + ry * 0.8f);
            }
            p.Fill(dk.A(0.55f));
            // stones, each with a contact shadow below and a catch-light on its upper face
            int stones = 3 + r.Range(0, 3);
            var st = new float[stones * 4];
            for (int i = 0; i < stones; i++) { st[i * 4] = r.Range(12f, 98f); st[i * 4 + 1] = r.Range(12f, 98f); st[i * 4 + 2] = r.Range(4f, 9f); st[i * 4 + 3] = r.Range(3f, 6.5f); }
            p.Begin(); for (int i = 0; i < stones; i++) p.AddEllipse(st[i * 4] + 1.2f, st[i * 4 + 1] + st[i * 4 + 3] * 0.7f, st[i * 4 + 2] * 1.05f, st[i * 4 + 3] * 0.55f); p.Fill(Col.Black.A(0.22f));
            p.Begin();
            for (int i = 0; i < stones; i++) p.AddBlob(0.45f, Lump(r, st[i * 4], st[i * 4 + 1], st[i * 4 + 2], st[i * 4 + 3], 6, 0.22f));
            p.Paint(lt, ln.A(0.7f), 1.2f);
            p.Begin(); for (int i = 0; i < stones; i++) p.AddEllipse(st[i * 4] - st[i * 4 + 2] * 0.22f, st[i * 4 + 1] - st[i * 4 + 3] * 0.32f, st[i * 4 + 2] * 0.5f, st[i * 4 + 3] * 0.34f); p.Fill(rock.Light(0.32f).A(0.55f));
            // cracks (with a lit lower lip, so they read as cut into the face) and grit
            var cr = new float[12];
            for (int i = 0; i < 2; i++)
            {
                float x = r.Range(14f, 96f), y = r.Range(14f, 96f), a = r.Range(0f, 360f), l = r.Range(7f, 13f);
                cr[i * 6] = x; cr[i * 6 + 1] = y; cr[i * 6 + 2] = x + l * Ak.Cos(a); cr[i * 6 + 3] = y + l * Ak.Sin(a);
                cr[i * 6 + 4] = cr[i * 6 + 2] + l * 0.7f * Ak.Cos(a + 50); cr[i * 6 + 5] = cr[i * 6 + 3] + l * 0.7f * Ak.Sin(a + 50);
            }
            p.Begin(); for (int i = 0; i < 2; i++) p.AddLines(cr[i * 6] + 0.9f, cr[i * 6 + 1] + 1.1f, cr[i * 6 + 2] + 0.9f, cr[i * 6 + 3] + 1.1f, cr[i * 6 + 4] + 0.9f, cr[i * 6 + 5] + 1.1f); p.Stroke(rock.Light(0.28f).A(0.35f), 1f);
            p.Begin(); for (int i = 0; i < 2; i++) p.AddLines(cr[i * 6], cr[i * 6 + 1], cr[i * 6 + 2], cr[i * 6 + 3], cr[i * 6 + 4], cr[i * 6 + 5]); p.Stroke(ln.A(0.75f), 1.3f);
            p.Begin(); for (int i = 0; i < 7; i++) p.AddCircle(r.Range(6f, 104f), r.Range(6f, 104f), r.Range(0.8f, 1.6f)); p.Fill(dk.A(0.8f));
            p.Begin(); for (int i = 0; i < 6; i++) p.AddCircle(r.Range(6f, 104f), r.Range(6f, 104f), r.Range(0.5f, 1f)); p.Fill(rock.Light(0.3f).A(0.45f));

            var f = new Rng(Rng.Mix(seed, 0xfea7u));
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
                case "pipe": BuriedPipe(p, f); break;
                default:
                    // something is in here; nobody knows what
                    p.Circle(55, 55, 13, Col.Hex(0x0b0d12, 0.55f));
                    p.D("M49 51 q6 -8 12 0 q2.4 6 -6 9.6 l0 3.4"); p.Stroke(Ak.Hazard, 3f); p.Circle(55, 70, 2, Ak.Hazard);
                    break;
            }
            // soft edge so neighbouring cells read as blocks without a hard grid
            p.Begin(); p.AddRect(0, 0, 110, 2.4f); p.AddRect(0, 0, 2.4f, 110); p.Fill(Col.Black.A(0.16f));
            p.Begin(); p.AddRect(2.4f, 2.4f, 107.6f, 1f); p.Fill(rock.Light(0.2f).A(0.18f));
            p.Restore();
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

        static void BuriedPipe(Painter p, Rng r)
        {
            Col k = Col.Hex(0x6d8a8a), kl = Col.Hex(0x1c2a2c);
            float y = 50 + r.Range(-8f, 8f);
            p.Rect(-2, y - 9, 114, 18, k, kl, 1.8f);
            p.Rect(-2, y - 7, 114, 4, k.Light(0.28f));
            p.Rect(-2, y + 4.6f, 114, 3, kl.A(0.35f));
            // a flanged joint, slightly leaking
            p.Rect(48, y - 12, 12, 24, k.Dark(0.12f), kl, 1.6f, 1.5f);
            p.Begin(); for (int i = 0; i < 3; i++) p.AddCircle(54, y - 8 + i * 8, 1.6f); p.Fill(kl);
            p.Begin(); p.AddBlob(0.5f, 20, y - 9, 28, y - 6, 34, y - 9, 30, y + 1, 22, y - 1); p.AddBlob(0.5f, 76, y + 9, 84, y + 3, 92, y + 9); p.Fill(Col.Hex(0xa8552a, 0.85f));
            p.Begin(); p.AddDrop(54, y + 20, 2.6f, 7); p.AddDrop(57, y + 32, 1.8f, 5); p.Paint(Col.Hex(0x9be564), Col.Hex(0x254a12), 0.9f);
            p.Ellipse(55, y + 44, 12, 3, Col.Hex(0x9be564, 0.7f));
        }

        // ------------------------------------------------------------------ cavity

        internal static void CavityImpl(Painter p, float w, float h, uint seed, ThemeDef theme)
        {
            if (BadBox(p, w, h)) return;
            var c = new Pal(theme);
            var r = new Rng(Rng.Mix(seed, 0xd16d16u));
            Col rock = c.rock, back = rock.Dark(0.62f), ln = rock.Dark(0.55f);
            p.Save(); p.Scale(w / 110f, h / 110f);
            p.Rect(0, 0, 110, 110, back);
            // the hollow recedes: darker at the edges, a little light reaching the middle
            p.Glow(55, 60, 46, 40, rock.Light(0.05f).A(0.32f), 3, 1.3f);
            p.Vignette(0, 0, 110, 110, 30, Col.Black.A(0.45f), 3, 1.6f);
            // pick marks on the back wall
            p.Begin();
            for (int i = 0; i < 6; i++) { float x = r.Range(12f, 98f), y = r.Range(22f, 84f), l = r.Range(5f, 9f); p.MoveTo(x, y); p.LineTo(x + l, y + l * 0.6f); }
            p.Stroke(rock.Dark(0.35f).A(0.8f), 1.6f);
            p.Begin(); p.AddBlob(0.5f, Lump(r, r.Range(30f, 80f), r.Range(36f, 60f), 16, 9, 7, 0.2f)); p.Fill(rock.Dark(0.48f));
            // ragged ceiling and floor
            var top = new List<float> { 0, 0 };
            var bot = new List<float> { 0, 110 };
            for (int i = 0; i <= 6; i++) { float x = i * 110f / 6; top.Add(x); top.Add(i == 0 || i == 6 ? 9 : r.Range(6f, 15f)); bot.Add(x); bot.Add(i == 0 || i == 6 ? 100 : r.Range(95f, 103f)); }
            top.Add(110); top.Add(0); bot.Add(110); bot.Add(110);
            p.Begin(); p.AddPoly(top.ToArray()); p.AddPoly(bot.ToArray()); p.Paint(rock, ln, 1.6f);
            p.Begin(); p.AddPoly(0, 99, 110, 99, 110, 101.6f, 0, 101.6f); p.Fill(rock.Light(0.14f).A(0.5f));
            // pit props: two posts and a cap
            Col wood = Ak.Wood, wl = Col.Hex(0x33200f);
            p.Begin(); p.AddRect(7, 12, 7, 90, 1); p.AddRect(96, 12, 7, 90, 1); p.Paint(wood, wl, 1.5f);
            p.Rect(2, 8, 106, 8, wood.Light(0.1f), wl, 1.5f, 1.5f);
            p.Begin(); p.AddLines(9.6f, 22, 9.6f, 96); p.AddLines(98.6f, 22, 98.6f, 96); p.AddLines(8, 11, 100, 11); p.Stroke(wl.A(0.4f), 1f, false);
            p.Begin(); p.AddPoly(14, 16, 26, 16, 14, 30); p.AddPoly(96, 16, 84, 16, 96, 30); p.Paint(wood.Dark(0.12f), wl, 1.3f);
            // rubble
            p.Begin();
            int n = 3 + r.Range(0, 3);
            for (int i = 0; i < n; i++) p.AddBlob(0.4f, Lump(r, r.Range(20f, 90f), 98 + r.Range(-1.6f, 1f), r.Range(3f, 6.4f), r.Range(2.4f, 4.4f), 5, 0.2f));
            p.Paint(rock.Light(0.12f), ln, 1.2f);
            // one of three leftovers
            int extra = r.Range(0, 4);
            if (extra == 0)
            {
                // a lantern somebody means to come back for
                float x = r.Range(30f, 80f);
                p.Glow(x, 88, 40, 26, Col.Hex(0xffd88a, 0.42f), 4, 1.6f);
                p.Rect(x - 4, 84, 8, 11, Col.Hex(0xfff2b0), Col.Hex(0x1c2024), 1.2f, 1.5f); p.Rect(x - 5, 82, 10, 2.6f, Col.Hex(0x1c2024)); p.Begin(); p.AddArc(x, 81.6f, 3.4f, 180, 360); p.Stroke(Col.Hex(0x1c2024), 1.2f);
            }
            else if (extra == 1)
            {
                // pickaxe
                float x = r.Range(34f, 76f);
                p.Begin(); p.AddLines(x - 10, 97, x + 8, 70); p.Stroke(wl, 3.6f); p.Stroke(wood, 1.8f);
                p.Begin(); p.AddCurve(x - 4, 66, x + 8, 68, x + 18, 78); p.Stroke(Col.Hex(0x1c2024), 4f); p.Stroke(Ak.Steel, 2f);
            }
            else if (extra == 2)
            {
                // cobweb
                p.Begin(); p.AddLines(14, 16, 36, 16); p.AddLines(14, 16, 14, 38); p.AddLines(14, 16, 31, 33); p.AddArc(14, 16, 10, 0, 90); p.AddArc(14, 16, 17, 0, 90); p.Stroke(Col.White.A(0.35f), 0.8f);
            }
            p.Restore();
        }

        // ------------------------------------------------------------------ lift

        internal static void LiftImpl(Painter p, float w, float h, ThemeDef theme)
        {
            if (BadBox(p, w, h)) return;
            var c = new Pal(theme);
            float u = h / 110f, W = w / u;
            Col dk = Col.Hex(0x0b0e12);
            p.Save(); p.Scale(u);
            p.Rect(0, 0, W, 110, c.wallD.Dark(0.45f));
            // back plates
            p.Rect(9, 0, W - 18, 110, c.wallD.Dark(0.2f));
            p.Begin(); p.AddLines(9, 55, W - 9, 55); p.Stroke(dk.A(0.5f), 1.2f, false);
            // cross-brace
            p.Begin(); p.AddLines(12, 2, W - 12, 53); p.AddLines(W - 12, 2, 12, 53); p.AddLines(12, 57, W - 12, 108); p.AddLines(W - 12, 57, 12, 108); p.Stroke(dk.A(0.75f), 4.4f, false); p.Stroke(c.wall.Dark(0.1f), 2.4f, false);
            p.Begin(); p.AddCircle(W * 0.5f, 27.5f, 2.6f); p.AddCircle(W * 0.5f, 82.5f, 2.6f); p.Fill(c.trim.A(0.8f));
            // cables and the counterweight chain
            float cx = W * 0.5f;
            p.Begin(); p.AddLines(cx - 5, 0, cx - 5, 110); p.AddLines(cx + 5, 0, cx + 5, 110); p.Stroke(dk, 2.6f, false); p.Stroke(Ak.Steel, 1.1f, false);
            p.Begin(); for (float y = 4; y < 110; y += 7.3f) p.AddEllipse(cx + 14, y, 1.3f, 2.4f); p.Stroke(Ak.SteelDark, 1f);
            // guide rails
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? 2 : W - 10;
                p.Rect(x, 0, 8, 110, Ak.SteelDark, dk, 1.2f);
                p.Rect(x + 1.6f, 0, 2, 110, Ak.Steel.A(0.7f));
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(x - 1, 8 + i * 27.5f, 10, 5.4f, 1); p.Paint(c.wall.Light(0.1f), dk, 1f);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddCircle(x + 4, 10.7f + i * 27.5f, 1.1f); p.Fill(dk);
            }
            // hazard lip at each landing, floor indicator lamp
            p.Rect(0, 104, W, 6, Ak.Hazard);
            p.Begin(); for (float x = -2; x < W; x += 9) p.AddPoly(x, 110, x + 4.5f, 110, x + 9, 104, x + 4.5f, 104); p.Fill(Ak.HazardDark);
            p.Rect(0, 103, W, 1.4f, dk);
            // the shaft is deep: shade both walls, and let the landing lamp throw a little light
            p.EdgeShade(9, 0, 16, 103, Lighting.Left, Col.Black.A(0.4f), 3, 1.4f);
            p.EdgeShade(W - 25, 0, 16, 103, Lighting.Right, Col.Black.A(0.4f), 3, 1.4f);
            p.Glow(W - 16, 12, 22, 18, c.light.A(0.42f), 3, 1.8f);
            p.Circle(W - 16, 12, 2.6f, c.light, dk, 0.9f);
            p.Restore();
        }

        // ------------------------------------------------------------------ surface

        static Col Mix3(Col night, Col dawn, Col day, float sun, float edge)
        {
            // sun: -1 midnight .. +1 noon; edge: how close to the horizon the sun is (1 at sunrise / sunset)
            Col k = sun >= 0 ? Col.Lerp(dawn, day, Ak.Clamp01(sun * 1.6f)) : Col.Lerp(dawn, night, Ak.Clamp01(-sun * 2.2f));
            return Col.Lerp(k, dawn, edge * 0.35f);
        }

        internal static void SurfaceImpl(Painter p, float w, float h, float dayPhase, float t, bool siege)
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
            p.Rect(0, 104, W, 6, sandD);
            p.Begin(); { var r = new Rng(0x9e77u); for (float x = 10; x < W; x += r.Range(14f, 40f)) p.AddEllipse(x, r.Range(G + 8, 102f), r.Range(2f, 6f), 1.1f); } p.Fill(sandD.A(0.7f));

            Col ink = Col.Lerp(Col.Hex(0x2a2520), Col.Hex(0x05060c), dark);
            // scenery repeats along the strip so any width is furnished; the entrance sits in the middle
            float ex = W * 0.5f;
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
            // the ground swallows the light just above the first floor of the facility
            p.EdgeShade(0, 96, W, 14, Lighting.Bottom, Col.Black.A(0.4f), 2, 1.2f);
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
