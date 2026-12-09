using System;
using System.Collections.Generic;

namespace Area69.Art
{
    public static partial class CreatureArt
    {
        internal sealed partial class Rig
        {
            static readonly Col MouthDark = Col.Hex(0x3b0f22), Tongue = Col.Hex(0xf2708c), Tooth = Col.Hex(0xfffbe9);
            static readonly Col MLine = Col.Hex(0x2a323a), BrainPink = Col.Hex(0xf59ab0), BrainDark = Col.Hex(0xb9506f);

            // ================================================================== eyes

            void Eyes(int fi)
            {
                float fx = faces[fi][0], fy = faces[fi][1], s = faces[fi][2];
                var r = R("eyes" + fi);
                float glance = Ak.Wave(t, 5.3f, 0.2f) * 0.22f;
                float lookX = glance, lookY = 0.12f, pupilK = 0.44f;
                if (mood == Sleepy) lookY = 0.5f;
                if (mood == Loose) { lookX = 0.65f; pupilK = 0.3f; }
                if (mood == Hurt) pupilK = 0.26f;
                if (mood == Angry) { lookY = 0.3f; pupilK = 0.36f; }
                var e = new List<float[]>();     // x, y, rx, ry, rot, pupilR, lookX, lookY, iris(0/1)

                switch (eyes)
                {
                    case "none":
                    {
                        // nothing to see with: a couple of sensing ripples beside the head instead
                        float hw = slug || twin ? 11 * s : HalfAt(fy) + 3;
                        float rp = 1f + 0.15f * Ak.Wave(t, 1.7f);
                        p.Begin();
                        p.AddArc(fx - hw, fy, 3.2f * rp, 130, 230); p.AddArc(fx - hw, fy, 6.2f * rp, 140, 220);
                        p.AddArc(fx + hw, fy, 3.2f * rp, -50, 50); p.AddArc(fx + hw, fy, 6.2f * rp, -40, 40);
                        p.Stroke(line.A(0.55f), 1.3f);
                        return;
                    }
                    case "laser":
                    {
                        float dx = 7.4f * s, pulse = 0.8f + 0.2f * Ak.Wave(t, 0.9f);
                        Col red = Col.Hex(0xff3b2f);
                        p.Begin(); p.AddCircle(fx - dx, fy, 8.6f * s * pulse); p.AddCircle(fx + dx, fy, 8.6f * s * pulse); p.Fill(red.A(0.26f));
                        float tilt = mood == Angry ? 22 : mood == Sleepy ? -6 : 12;
                        float open = blink > 0 || mood == Sleepy ? 1.3f : 3.7f;
                        p.Begin(); p.AddEllipseRot(fx - dx, fy, 6.3f * s, open * s, tilt); p.AddEllipseRot(fx + dx, fy, 6.3f * s, open * s, -tilt);
                        p.Paint(Col.Hex(0x4a0808), line, LW * 0.75f);
                        if (open > 2)
                        {
                            p.Begin(); p.AddEllipseRot(fx - dx, fy, 4.5f * s, 2.3f * s, tilt); p.AddEllipseRot(fx + dx, fy, 4.5f * s, 2.3f * s, -tilt); p.Fill(red);
                            p.Begin(); p.AddEllipse(fx - dx + lookX * 2, fy, 2f * s, 1.05f * s); p.AddEllipse(fx + dx + lookX * 2, fy, 2f * s, 1.05f * s);
                            p.AddSparkle(fx + dx + 6.5f * s, fy - 4f * s, 2.6f * s * pulse);
                            p.Fill(Col.Hex(0xfff2b0));
                        }
                        return;
                    }
                    case "compound":
                    {
                        float dx = 8.2f * s;
                        float sq = blink > 0 ? 0.18f : mood == Sleepy ? 0.55f : 1f;
                        p.Begin(); p.AddEllipseRot(fx - dx, fy, 7.5f * s, 9.2f * s * sq, 14); p.AddEllipseRot(fx + dx, fy, 7.5f * s, 9.2f * s * sq, -14);
                        p.Paint(accD, line, LW * 0.8f);
                        if (sq > 0.5f)
                        {
                            p.Begin();
                            for (int side = -1; side <= 1; side += 2)
                                for (int row = -1; row <= 1; row++)
                                    for (int col = -1; col <= 1; col++)
                                    {
                                        if (row != 0 && col != 0 && ((row + col) & 1) == 0 && row == -1 && col == -side) continue;
                                        float ox = (col * 3.3f + (row & 1) * 1.6f) * s, oy = row * 4.4f * s * sq;
                                        p.AddCircle(fx + side * dx + ox, fy + oy, 1.35f * s);
                                    }
                            p.Fill(acc.Light(0.15f));
                            p.Begin(); p.AddEllipseRot(fx - dx - 2.4f * s, fy - 4.4f * s, 1.5f * s, 3f * s, 30); p.AddEllipseRot(fx + dx - 2.4f * s, fy - 4.4f * s, 1.5f * s, 3f * s, 30);
                            p.Fill(Col.White.A(0.8f));
                        }
                        if (mood == Angry) Brows(fx, fy, dx, 8.5f * s, s);
                        return;
                    }
                    case "cyclops":
                        e.Add(new[] { fx, fy + 1.5f * s, 11.2f * s, 11.6f * s, 0, 4.1f * s, lookX, lookY, 1 });
                        break;
                    case "googly":
                    {
                        float a1 = r.Range(0f, 360f) + t * 140f, a2 = r.Range(0f, 360f) - t * 190f;
                        e.Add(new[] { fx - 7.6f * s, fy - 3.2f * s, 8.6f * s, 8.6f * s, 0, 2.7f * s, Ak.Cos(a1) * 1.15f, Ak.Sin(a1) * 1.15f, 0 });
                        e.Add(new[] { fx + 7.8f * s, fy - 1.6f * s, 6.9f * s, 6.9f * s, 0, 2.3f * s, Ak.Cos(a2) * 1.15f, Ak.Sin(a2) * 1.15f, 0 });
                        pupilK = 0.5f;
                        break;
                    }
                    case "many":
                    {
                        float[] o = { 0, -1, 5.4f, -9.5f, 1, 3.9f, 9.5f, 0, 4.3f, -5.4f, -9.5f, 3.1f, 5.2f, -10f, 2.7f, -14, -6.5f, 2.3f, 14, -7.5f, 2.5f };
                        int n = faces.Count > 1 ? 3 : 5 + r.Range(0, 3);
                        for (int i = 0; i < n; i++)
                            e.Add(new[] { fx + o[i * 3] * s, fy + o[i * 3 + 1] * s, o[i * 3 + 2] * s, o[i * 3 + 2] * s * 1.08f, 0, o[i * 3 + 2] * s * 0.48f, lookX + r.Range(-0.3f, 0.3f), lookY + r.Range(-0.2f, 0.2f), 0 });
                        break;
                    }
                    case "stalks":
                    {
                        float sway = Ak.Wave(t, 2.7f) * 1.6f;
                        float lxT = fx - 9.5f * s + sway, rxT = fx + 10f * s + sway * 0.7f, lyT = fy - 20f * s, ryT = fy - 22.5f * s;
                        p.Begin();
                        p.AddCurve(fx - 4.5f * s, fy - 2 * s, fx - 5.5f * s, fy - 11 * s, lxT, lyT);
                        p.AddCurve(fx + 4.5f * s, fy - 2 * s, fx + 6.5f * s, fy - 12 * s, rxT, ryT);
                        p.Stroke(line, 3.4f * s + LW * 1.5f);
                        p.Stroke(skinC, 3.4f * s);
                        e.Add(new[] { lxT, lyT, 6.3f * s, 6.6f * s, 0, 2.9f * s, lookX + 0.15f, lookY, 0 });
                        e.Add(new[] { rxT, ryT, 6.8f * s, 7.1f * s, 0, 3.1f * s, lookX - 0.15f, lookY, 0 });
                        break;
                    }
                    default: // two
                    {
                        float k = 1f + r.Range(-0.03f, 0.08f);
                        e.Add(new[] { fx - 7.5f * s, fy, 6.3f * s, 7.4f * s, 0, 3.2f * s, lookX + 0.22f, lookY, 0 });
                        e.Add(new[] { fx + 7.7f * s, fy - 0.4f * s, 6.3f * s * k, 7.4f * s * k, 0, 3.2f * s * k, lookX - 0.22f, lookY, 0 });
                        break;
                    }
                }

                // whites, irises, pupils, glints: one path each however many eyes there are
                p.Begin();
                for (int i = 0; i < e.Count; i++) p.AddEllipseRot(e[i][0], e[i][1], e[i][2], e[i][3], e[i][4]);
                p.Paint(Col.White, line, LW * 0.8f);
                bool anyIris = false;
                for (int i = 0; i < e.Count; i++) if (e[i][8] > 0) anyIris = true;
                if (anyIris)
                {
                    p.Begin();
                    for (int i = 0; i < e.Count; i++)
                        if (e[i][8] > 0) p.AddCircle(e[i][0] + e[i][6] * e[i][2] * 0.3f, e[i][1] + e[i][7] * e[i][3] * 0.3f, e[i][5] * 1.75f);
                    p.Fill(acc);
                }
                p.Begin();
                for (int i = 0; i < e.Count; i++)
                {
                    float pr = e[i][5] * (pupilK / 0.44f);
                    float k = e[i][8] > 0 ? 0.3f : 0.42f;
                    p.AddCircle(e[i][0] + e[i][6] * e[i][2] * k, e[i][1] + e[i][7] * e[i][3] * k, pr);
                }
                p.Fill(Ak.Ink);
                p.Begin();
                for (int i = 0; i < e.Count; i++)
                {
                    float pr = e[i][5], k = e[i][8] > 0 ? 0.3f : 0.42f;
                    p.AddCircle(e[i][0] + e[i][6] * e[i][2] * k - pr * 0.36f, e[i][1] + e[i][7] * e[i][3] * k - pr * 0.42f, Math.Max(0.6f, pr * 0.36f));
                }
                p.Fill(Col.White);

                // lids
                bool shut = blink > 0;
                if (shut || mood != Idle)
                {
                    p.Begin();
                    for (int i = 0; i < e.Count; i++)
                    {
                        float side = e[i][0] < fx - 0.5f ? -1 : e[i][0] > fx + 0.5f ? 1 : 0;
                        bool wink = mood == Hurt && (side < 0 || (side == 0 && e.Count > 1 && (i & 1) == 1));
                        if (shut || wink) { p.AddEllipseRot(e[i][0], e[i][1], e[i][2] * 1.03f, e[i][3] * 1.03f, e[i][4]); continue; }
                        switch (mood)
                        {
                            case Happy: Lid(e[i], 22, 158, 0); break;                       // cheeks push up from below
                            case Angry: Lid(e[i], 196, 344, side == 0 ? 0 : side * -24f); break;
                            case Sleepy: Lid(e[i], 172, 368, side * 8f); break;
                            case Loose: Lid(e[i], 205, 335, side == 0 ? 0 : side * -14f); break;
                        }
                    }
                    p.Paint(skinD, line, LW * 0.7f);
                }
                if (mood == Angry && e.Count <= 2) Brows(fx, fy + (eyes == "stalks" ? -21 * s : 0), e.Count == 1 ? 5f * s : 7.6f * s, (e.Count == 1 ? 13 : 9f) * s, s);
            }

            void Lid(float[] e, float from, float to, float rot)
            {
                p.Save();
                p.Translate(e[0], e[1]); p.Rotate(e[4] + rot); p.Scale(e[2] * 1.04f, e[3] * 1.04f);
                p.AddArc(0, 0, 1, from, to);
                p.Close();
                p.Restore();
            }

            void Brows(float fx, float fy, float dx, float up, float s)
            {
                p.Begin();
                p.MoveTo(fx - dx - 5.5f * s, fy - up - 2.5f * s); p.LineTo(fx - dx + 4.5f * s, fy - up + 1.6f * s);
                p.MoveTo(fx + dx + 5.5f * s, fy - up - 2.5f * s); p.LineTo(fx + dx - 4.5f * s, fy - up + 1.6f * s);
                p.Stroke(line, 2.6f * s);
            }

            // ================================================================== mouth

            /// <summary>Closed lens: both edges run from (-hw,0) to (hw,0); top and bot are the control offsets.</summary>
            void Lens(float x, float y, float hw, float top, float bot)
            {
                p.MoveTo(x - hw, y);
                p.CubicTo(x - hw * 0.5f, y + top, x + hw * 0.5f, y + top, x + hw, y);
                p.CubicTo(x + hw * 0.55f, y + bot, x - hw * 0.55f, y + bot, x - hw, y);
                p.Close();
            }

            void Mouth(int fi)
            {
                float fx = faces[fi][0], fy = faces[fi][1], s = faces[fi][2];
                bool high = eyes == "none" || eyes == "stalks";
                float mx = fx, my = fy + (high ? 5.5f : eyes == "cyclops" ? 16f : 11.5f) * s;
                float o = LW * 0.75f / s;
                float talk = mood == Happy || mood == Loose ? 0.6f + 0.4f * Ak.Wave(t, 0.5f) * 0.5f : 0f;
                p.Save();
                p.Translate(mx, my);
                p.Scale(s);
                switch (mouth)
                {
                    case "tiny":
                        if (mood == Sleepy) { p.Ellipse(0, 1, 1.5f, 1.9f, MouthDark, line, o * 0.8f); }
                        else if (mood == Hurt) { p.CurvePath(-3.2f, 0.8f, -1.2f, -0.6f, 1.0f, 1.2f, 3.2f, -0.2f); p.Stroke(line, 1.7f); }
                        else if (mood == Happy) { p.Begin(); Lens(0, 0, 2.8f, 0.2f, 4.2f); p.Paint(MouthDark, line, o * 0.9f); }
                        else { p.CurvePath(-2.7f, 0, 0, 1.9f * smile, 2.7f, 0); p.Stroke(line, 1.8f); }
                        break;

                    case "fangs":
                    {
                        float w = 6.6f;
                        p.Begin();
                        if (smile >= 0) Lens(0, 0, w, 0.6f, 3.6f + 3.4f * smile + talk * 2); else Lens(0, 1, w, -4.2f, 2f);
                        p.Paint(MouthDark, line, o);
                        float ty = smile >= 0 ? 0.3f : -1.7f;
                        p.Begin();
                        p.AddPoly(-5f, ty + 0.2f, -1.9f, ty, -3.4f, ty + 6.6f);
                        p.AddPoly(1.9f, ty, 5f, ty + 0.2f, 3.4f, ty + 6.6f);
                        p.AddPoly(-1.3f, ty + 0.1f, 1.3f, ty + 0.1f, 0, ty + 2.2f);
                        p.Paint(Tooth, line, o * 0.55f);
                        break;
                    }

                    case "beak":
                    {
                        Col bc = Col.Hsl(38, 0.95f, 0.57f), bd = Col.Hsl(24, 0.9f, 0.45f), bl = Col.Hsl(22, 0.85f, 0.2f);
                        float open = mood == Angry ? 3.4f : mood == Happy || mood == Loose ? 1.6f + talk * 2.4f : mood == Hurt ? 2.2f : 0f;
                        p.Begin();
                        p.MoveTo(-4.6f, 0.5f); p.CubicTo(-3.6f, 6.5f + open, 3.6f, 6.5f + open, 4.6f, 0.5f); p.Close();
                        p.Paint(open > 0.5f ? MouthDark : bd, bl, o);
                        if (open > 1.5f) { p.Ellipse(0, 3.2f + open * 0.5f, 1.8f, 1.1f, Tongue); }
                        p.Begin();
                        p.MoveTo(-7f, -2.2f); p.CubicTo(-3, -5.6f, 3, -5.6f, 7f, -2.2f);
                        p.CubicTo(5.2f, 1.8f, 2.2f, 5.6f, 0, 6.6f); p.CubicTo(-2.2f, 5.6f, -5.2f, 1.8f, -7f, -2.2f);
                        p.Close();
                        p.Paint(bc, bl, o);
                        p.Begin(); p.AddCircle(-1.7f, -1.6f, 0.65f); p.AddCircle(1.7f, -1.6f, 0.65f); p.Fill(bl);
                        p.Begin(); p.AddEllipseRot(-3.2f, -2.6f, 0.8f, 2f, 62); p.Fill(Col.White.A(0.55f));
                        break;
                    }

                    case "sucker":
                    {
                        float pu = 1f + 0.06f * Ak.Wave(t, 1.3f) + (mood == Angry ? 0.18f : 0);
                        Col lip = Col.Lerp(skinL, Ak.Pink, 0.55f);
                        p.Circle(0, 1, 5.8f * pu, lip, line, o);
                        p.Begin(); p.AddCircle(0, 1, 4.1f * pu); p.Fill(MouthDark);
                        p.Begin();
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * 45f + 22.5f, r0 = 4.1f * pu, r1 = 2.2f * pu;
                            p.AddPoly(r0 * Ak.Cos(a - 13), 1 + r0 * Ak.Sin(a - 13), r0 * Ak.Cos(a + 13), 1 + r0 * Ak.Sin(a + 13), r1 * Ak.Cos(a), 1 + r1 * Ak.Sin(a));
                        }
                        p.Fill(Tooth);
                        break;
                    }

                    case "multi":
                    {
                        p.Begin(); MiniGrin(0, 0, 5.6f, 0, false);
                        p.Paint(MouthDark, line, o);
                        p.Begin(); MiniGrin(0, 0, 5.6f, 0, true);
                        p.Fill(Tooth);
                        break;
                    }

                    case "megaphone":
                    {
                        float big = 1f + (mood == Angry || mood == Happy ? 0.14f + 0.06f * Ak.Wave(t, 0.25f) : 0);
                        Col horn = acc, hornL = accL, hl = accD;
                        p.Begin(); p.AddPoly(-3, -2.5f, 3, -2.5f, 8.4f * big, 5, -8.4f * big, 5);
                        p.Paint(horn, hl, o);
                        p.Ellipse(0, 5.4f, 9.6f * big, 5.8f * big, hornL, hl, o);
                        p.Begin(); p.AddEllipse(0, 5.8f, 7f * big, 3.9f * big); p.Fill(MouthDark);
                        p.Begin(); p.AddEllipse(0, 6.6f, 2.6f * big, 1.5f * big); p.Fill(Tongue);
                        float wv = 1f + 0.12f * Ak.Wave(t, 0.4f);
                        p.Begin();
                        p.AddArc(0, 5.5f, 13.5f * wv, -28, 22); p.AddArc(0, 5.5f, 17.5f * wv, -22, 16);
                        p.AddArc(0, 5.5f, 13.5f * wv, 158, 208); p.AddArc(0, 5.5f, 17.5f * wv, 164, 202);
                        p.Stroke(line.A(0.6f), 1.4f);
                        break;
                    }

                    case "zipper":
                    {
                        p.Rotate(-smile * 4f);
                        p.Rect(-8.6f, -1.7f, 17.2f, 3.4f, Ak.SteelLight, MLine, o, 1.7f);
                        p.Begin();
                        for (float x = -6.6f; x <= 5.2f; x += 2.15f) { p.MoveTo(x, -1.7f); p.LineTo(x, 1.7f); }
                        p.Stroke(MLine, 0.85f, false);
                        p.Begin(); p.AddRect(6.2f, -1.2f, 3.6f, 6.4f, 1.2f);
                        p.Paint(Ak.Hazard, MLine, o * 0.8f);
                        p.Begin(); p.AddCircle(8f, 3.3f, 0.8f); p.Fill(MLine);
                        break;
                    }

                    default: // grin
                    {
                        float w = 8.6f;
                        if (smile >= 0)
                        {
                            float d = 3.6f + 5.2f * smile + talk * 2.2f;
                            p.Begin(); Lens(0, 0, w, 0.9f, d);
                            p.Paint(MouthDark, line, o);
                            if (smile > 0.3f) { p.Begin(); p.AddEllipse(0.6f, d * 0.6f, 3.2f, 1.5f + talk); p.Fill(Tongue); }
                            p.Begin(); Lens(0, 0.35f, w * 0.83f, 0.8f, 3.3f);
                            p.Fill(Tooth);
                        }
                        else
                        {
                            // gritted teeth
                            p.Begin();
                            p.MoveTo(-w * 0.86f, 2.2f); p.CubicTo(-w * 0.4f, -2.4f, w * 0.4f, -2.4f, w * 0.86f, 2.2f);
                            p.LineTo(w * 0.72f, 5.8f); p.CubicTo(w * 0.35f, 2.4f, -w * 0.35f, 2.4f, -w * 0.72f, 5.8f);
                            p.Close();
                            p.Paint(Tooth, line, o);
                            p.Begin(); p.MoveTo(-3f, -0.6f); p.LineTo(-3.1f, 3.5f); p.MoveTo(0, -1.2f); p.LineTo(0, 3f); p.MoveTo(3f, -0.6f); p.LineTo(3.1f, 3.5f);
                            p.Stroke(line.A(0.7f), 0.9f);
                        }
                        break;
                    }
                }
                p.Restore();

                // the Multiple Mouths gene scatters two more about the body
                if (mouth == "multi" && fi == 0)
                {
                    float x1 = slug ? 1 : cx - W * 0.44f, y1 = slug ? -lift - 9 : cy + H * 0.16f;
                    float x2 = slug ? 20 : cx + W * 0.42f, y2 = slug ? -lift - 8f : cy + H * 0.02f;
                    p.Begin(); MiniGrin(x1, y1, 4.4f, -16, false); MiniGrin(x2, y2, 3.8f, 14, false);
                    p.Paint(MouthDark, line, LW * 0.7f);
                    p.Begin(); MiniGrin(x1, y1, 4.4f, -16, true); MiniGrin(x2, y2, 3.8f, 14, true);
                    p.Fill(Tooth);
                }
            }

            void MiniGrin(float x, float y, float hw, float rot, bool teeth)
            {
                p.Save(); p.Translate(x, y); p.Rotate(rot);
                float d = smile >= 0 ? 3f + 3.4f * smile : 2.6f;
                if (!teeth) { if (smile >= 0) Lens(0, 0, hw, 0.7f, d * hw / 5.6f); else Lens(0, 1.5f, hw, -3.4f, 1.2f); }
                else if (smile >= 0) Lens(0, 0.3f, hw * 0.82f, 0.6f, 2.5f * hw / 5.6f);
                else Lens(0, 1.3f, hw * 0.8f, -2.8f, -0.6f);
                p.Restore();
            }

            // ================================================================== arms

            float ArmAngle(int side)
            {
                switch (mood)
                {
                    case Happy: return -50 + Ak.Wave(t, 0.5f, side * 0.1f) * 10;
                    case Angry: return 6;
                    case Sleepy: return 76;
                    case Hurt: return 60;
                    case Loose: return side > 0 ? -60 + Ak.Wave(t, 0.36f) * 14 : 28;
                    default: return 40 + Ak.Wave(t, 2.6f, side * 0.13f) * 3.5f;
                }
            }

            void ArmSide(int side, float dy = 0)
            {
                float x = side < 0 ? shLx : shRx, y = shY + dy;
                if (dy != 0 && !slug)
                {
                    float l, rr;
                    if (Spline.Span(poly, y, out l, out rr)) x = side < 0 ? l : rr;
                }
                int dir = side;
                p.Save();
                p.Translate(x - dir * 1.5f, y);
                p.Scale(dir, 1);
                if (slug) p.Scale(0.82f);
            }

            void Arms()
            {
                if (arms == "noarms") return;
                float hs = -shY;
                switch (arms)
                {
                    case "long":
                    {
                        float sw = Ak.Wave(t, 2.4f) * 1.5f;
                        var hx = new float[2]; var hy = new float[2];
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2)
                        {
                            ArmSide(side);
                            bool up = mood == Happy || (mood == Loose && side > 0);
                            int i = side < 0 ? 0 : 1;
                            if (up) { p.AddCurve(0, 0, 9, -7, 5.5f + sw, -17, 11, -25); hx[i] = 11; hy[i] = -25; }
                            else if (mood == Angry) { p.AddCurve(0, 0, 11, 3, 10, 11, 3, 10.5f); hx[i] = 3; hy[i] = 10.5f; }
                            else { p.AddCurve(0, 0, 9.5f, hs * 0.26f, 4.5f + sw, hs * 0.6f, 9.5f, hs - 4.5f); hx[i] = 9.5f; hy[i] = hs - 4.5f; }
                            p.Restore();
                        }
                        p.Stroke(line, 3.6f + LW * 1.7f);
                        p.Stroke(skinC, 3.6f);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); int i = side < 0 ? 0 : 1; p.AddCircle(hx[i], hy[i], 3.5f); p.Restore(); }
                        p.Paint(skinC, line, LW * 0.8f);
                        break;
                    }

                    case "claws":
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); p.Rotate(ArmAngle(side) + 10); p.AddLines(-2, 0, 7, 0); p.Restore(); }
                        p.Stroke(line, 6.4f + LW * 1.7f); p.Stroke(skinC, 6.4f);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2)
                        {
                            ArmSide(side); p.Rotate(ArmAngle(side) + 10);
                            for (int k = -1; k <= 1; k++)
                            {
                                float a = k * 36f, bx = 9.5f + 3.6f * Ak.Cos(a), by = 3.6f * Ak.Sin(a);
                                float nx = -Ak.Sin(a) * 2.4f, ny = Ak.Cos(a) * 2.4f;
                                p.AddPoly(bx + nx, by + ny, bx - nx, by - ny, 9.5f + 14.5f * Ak.Cos(a), 14.5f * Ak.Sin(a) + 1.5f);
                            }
                            p.Restore();
                        }
                        p.Paint(Ak.Bone, line, LW * 0.6f);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); p.Rotate(ArmAngle(side) + 10); p.AddCircle(9.5f, 0, 5.2f); p.Restore(); }
                        p.Paint(skinC, line, LW * 0.8f);
                        break;

                    case "four":
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2)
                        {
                            ArmSide(side, -3); p.Rotate(Math.Min(ArmAngle(side), 30) - 58); p.AddLines(-2, 0, 10.5f, 0); p.Restore();
                            ArmSide(side, 9); p.Rotate(ArmAngle(side) * 0.5f + 22); p.AddLines(-2, 0, 10.5f, 0); p.Restore();
                        }
                        p.Stroke(line, 5.4f + LW * 1.7f); p.Stroke(skinC, 5.4f);
                        break;

                    case "tentacles":
                    {
                        float sw = Ak.Wave(t, 2.1f) * 1.6f;
                        bool up = mood == Happy || mood == Angry || mood == Loose;
                        var suck = new List<float>();
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2)
                        {
                            ArmSide(side);
                            float[] c = up ? new[] { -2f, 0, 9, -5, 13 + sw, -14, 8, -20, 4.5f, -16 }
                                           : new[] { -2f, 1, 9, 5, 15 + sw, 0, 13, -8, 8.5f, -7 };
                            p.AddTaper(7f, 1.5f, 0.6f, c);
                            p.Restore();
                            float[] smp = Spline.Sample(c, false, 3);
                            for (int k = 3; k < smp.Length / 2 - 2; k += 2) { suck.Add((side < 0 ? shLx + 1.5f : shRx - 1.5f) + side * smp[k * 2]); suck.Add(shY + smp[k * 2 + 1]); }
                        }
                        p.Paint(skinC, line, LW * 0.85f);
                        p.Begin();
                        for (int i = 0; i + 1 < suck.Count; i += 2) p.AddCircle(suck[i], suck[i + 1], 1.05f);
                        p.Fill(accL);
                        break;
                    }

                    case "cyberarms":
                    {
                        float bend = mood == Happy ? -30 : 28;
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); p.Rotate(ArmAngle(side) + 8); p.AddLines(0, 0, 7, 0, 7 + 6.5f * Ak.Cos(bend), 6.5f * Ak.Sin(bend)); p.Restore(); }
                        p.Stroke(MLine, 5.2f + 2.8f); p.Stroke(Ak.SteelLight, 5.2f);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2)
                        {
                            ArmSide(side); p.Rotate(ArmAngle(side) + 8);
                            float ex = 7 + 6.5f * Ak.Cos(bend), ey = 6.5f * Ak.Sin(bend);
                            p.AddArc(ex + 3.8f * Ak.Cos(bend), ey + 3.8f * Ak.Sin(bend), 3.8f, bend + 55, bend + 305);
                            p.Restore();
                        }
                        p.Stroke(MLine, 3f);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); p.Rotate(ArmAngle(side) + 8); p.AddCircle(0, 0, 3.9f); p.AddCircle(7, 0, 3.2f); p.Restore(); }
                        p.Paint(Ak.SteelDark, MLine, 1.3f);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); p.Rotate(ArmAngle(side) + 8); p.AddCircle(0, 0, 1.3f); p.Restore(); }
                        p.Fill(acc.Light(0.2f));
                        break;
                    }

                    case "pincers":
                    {
                        float snap = 6 + 6 * Ak.Wave(t, 0.8f) * 0.5f + (mood == Angry ? 10 : 0);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); p.Rotate(ArmAngle(side) - 2); p.AddLines(-2, 0, 7, 0); p.Restore(); }
                        p.Stroke(line, 5f + LW * 1.7f); p.Stroke(skinC, 5f);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2)
                        {
                            ArmSide(side); p.Rotate(ArmAngle(side) - 2);
                            p.Save(); p.Translate(8, 0); p.Rotate(-snap); p.AddTaper(9.5f, 1.4f, 4f, 0, -1, 6, -7.5f, 14.5f, -5f); p.Restore();
                            p.Save(); p.Translate(8, 0); p.Rotate(snap * 0.6f); p.AddTaper(6.5f, 1.2f, 2f, 0, 1.5f, 6, 5f, 13.5f, 1.2f); p.Restore();
                            p.Restore();
                        }
                        p.Paint(acc, accD, LW * 0.85f);
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); p.Rotate(ArmAngle(side) - 2); p.AddCircle(8, 0, 4.8f); p.Restore(); }
                        p.Paint(acc, accD, LW * 0.8f);
                        break;
                    }

                    default: // stubby
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2) { ArmSide(side); p.Rotate(ArmAngle(side)); p.AddLines(-2, 0, 8.5f, 0); p.Restore(); }
                        p.Stroke(line, 6.6f + LW * 1.7f); p.Stroke(skinC, 6.6f);
                        break;
                }
            }

            // ================================================================== legs

            void Legs()
            {
                float by = -lift;
                float[] hips = slug ? new[] { -16f, 15f } : new[] { -hipX, hipX };
                float hw = slug ? 30 : HalfAt(by - 4);
                float step = Ak.Wave(t, 0.5f);
                bool walk = mood == Loose;
                switch (legs)
                {
                    case "hoppers":
                    {
                        Col foot = Own("legs", "goose") || Own("legs", "chicken") || Own("legs", "pigeon") ? Col.Hsl(30, 0.95f, 0.55f) : skinD;
                        p.Begin();
                        for (int i = 0; i < 2; i++)
                        {
                            float x = hips[i], d = i == 0 ? -1 : 1;
                            p.AddLines(x, by - 2, x + d * 7f, -lift * 0.5f, x + d * 1.5f, -3.2f);
                        }
                        p.Stroke(line, 4.3f + LW * 1.7f); p.Stroke(foot, 4.3f);
                        p.Begin();
                        for (int i = 0; i < 2; i++) { float x = hips[i], d = i == 0 ? -1 : 1; p.AddLines(x + d * 1.5f, -2.6f, x + d * 11.5f, -2.4f); }
                        p.Stroke(line, 4.6f + LW * 1.7f); p.Stroke(foot, 4.6f);
                        break;
                    }
                    case "slugfoot":
                    {
                        float x0 = slug ? -32 : -hw - 5, x1 = slug ? 40 : hw + 5;
                        var b = new List<float>();
                        b.Add(x0 + 6); b.Add(by - 4.5f); b.Add(x1 - 6); b.Add(by - 4.5f); b.Add(x1); b.Add(-2.6f);
                        int n = Math.Max(4, (int)((x1 - x0) / 7.5f));
                        float ph = t * 2.2f;
                        for (int i = n - 1; i >= 1; i--) { b.Add(x0 + (x1 - x0) * i / n); b.Add((i & 1) == 0 ? -2.6f - 0.5f * (float)Math.Sin(ph + i) : 0.6f); }
                        b.Add(x0); b.Add(-2.6f);
                        p.BlobPath(0.5f, b.ToArray());
                        p.Paint(Col.Lerp(skinD, belly, 0.4f), line, LW * 0.9f);
                        break;
                    }
                    case "tentaclewalk":
                    {
                        float[] xs = slug ? new[] { -20f, -8f, 10f, 24f } : new[] { -hw * 0.82f, -hw * 0.3f, hw * 0.3f, hw * 0.82f };
                        float wg = Ak.Wave(t, 1.3f) * 1.2f;
                        p.Begin();
                        for (int i = 0; i < 4; i++)
                        {
                            float x = xs[i], d = i < 2 ? -1 : 1, k = (i == 1 || i == 2) ? 0.6f : 1f;
                            p.AddTaper(6.4f, 1.6f, 0.4f, x, by - 3, x + d * 3 * k, -5, x + d * 8.5f * k, -1.8f, x + d * (12.5f * k + wg), -3.6f, x + d * 13 * k, -7.5f);
                        }
                        p.Paint(skinD, line, LW * 0.85f);
                        break;
                    }
                    case "spider":
                    {
                        float ox = slug ? cx : 0;
                        float rw = slug ? 22 : hw * 0.78f;
                        p.Begin();
                        for (int side = -1; side <= 1; side += 2)
                            for (int i = 0; i < 3; i++)
                            {
                                float liftY = walk || t > 0 ? Math.Max(0, (float)Math.Sin(t * 9 + i * 2.1f + side)) * 1.6f : 0;
                                p.AddLines(ox + side * rw, by - 3 - i * 3.4f,
                                           ox + side * (rw + 8.5f + i * 4.6f), by - 13 + i * 4.4f,
                                           ox + side * (rw + 12.5f + i * 6.6f), -0.9f - liftY);
                            }
                        p.Stroke(line, 2.2f + LW * 1.5f); p.Stroke(skinD, 2.2f);
                        break;
                    }
                    case "wheels":
                    {
                        float x0 = slug ? -17 : -hipX - 3.5f, x1 = slug ? 21 : hipX + 3.5f, wy = -7.3f, wr = 7.3f;
                        p.Rect(x0, wy - 1.4f, x1 - x0, 2.8f, Ak.SteelDark, MLine, 1.2f);
                        p.Begin(); p.AddCircle(x0, wy, wr); p.AddCircle(x1, wy, wr);
                        p.Paint(Col.Hex(0x2b2e35), Col.Hex(0x121418), LW * 0.85f);
                        p.Begin(); p.AddCircle(x0, wy, 3.5f); p.AddCircle(x1, wy, 3.5f);
                        p.Paint(Ak.SteelLight, MLine, 1.2f);
                        float spin = t * 220f;
                        p.Begin();
                        for (int w = 0; w < 2; w++)
                        {
                            float wx = w == 0 ? x0 : x1;
                            for (int k = 0; k < 3; k++) { float a = spin + k * 60; p.MoveTo(wx - 3.1f * Ak.Cos(a), wy - 3.1f * Ak.Sin(a)); p.LineTo(wx + 3.1f * Ak.Cos(a), wy + 3.1f * Ak.Sin(a)); }
                        }
                        p.Stroke(MLine, 0.9f);
                        break;
                    }
                    case "cyberlegs":
                    {
                        p.Begin();
                        for (int i = 0; i < 2; i++) { float x = hips[i], d = i == 0 ? -1 : 1; p.AddLines(x, by - 1, x + d * 3.6f, -8.6f, x + d * 1f, -3.4f); }
                        p.Stroke(MLine, 4f + 2.6f); p.Stroke(Ak.SteelLight, 4f);
                        p.Begin();
                        for (int i = 0; i < 2; i++) { float x = hips[i], d = i == 0 ? -1 : 1; p.AddRect(x + d * 2.4f - 5.6f, -4.7f, 11.2f, 4.5f, 1.9f); p.AddCircle(x + d * 3.6f, -8.6f, 2.9f); }
                        p.Paint(Ak.SteelDark, MLine, 1.3f);
                        p.Begin();
                        for (int i = 0; i < 2; i++) { float x = hips[i], d = i == 0 ? -1 : 1; p.AddCircle(x + d * 3.6f, -8.6f, 1.2f); }
                        p.Fill(acc.Light(0.2f));
                        break;
                    }
                    case "hover":
                    {
                        float ox = slug ? cx : 0, rw = slug ? 25 : Math.Max(11, hw * 0.86f);
                        float pulse = 0.5f + 0.5f * (float)Math.Cos(t * 5f);
                        p.Begin(); p.AddEllipse(ox, -6.6f, rw * 0.62f, 1.9f); p.AddEllipse(ox, -2.8f, rw * (0.34f + 0.08f * pulse), 1.2f);
                        p.Stroke(acc.A(0.75f), 1.5f);
                        p.Ellipse(ox, by + 4.6f, rw * 0.66f, 2.6f, accL);
                        p.Ellipse(ox, by + 1.6f, rw, 3.9f, Ak.SteelDark, MLine, 1.5f);
                        break;
                    }
                    case "digger":
                    {
                        p.Begin();
                        for (int i = 0; i < 2; i++) { float x = hips[i], d = i == 0 ? -1 : 1; p.AddLines(x, by - 3, x + d * 2.5f, -4.2f); }
                        p.Stroke(line, 7.2f + LW * 1.7f); p.Stroke(skinD, 7.2f);
                        p.Begin();
                        for (int i = 0; i < 2; i++)
                        {
                            float x = hips[i], d = i == 0 ? -1 : 1, fx = x + d * 4.5f;
                            for (int k = -1; k <= 1; k++)
                            {
                                float bx = fx + k * 3f, tx = fx + k * 6.4f + d * 4.5f;
                                p.AddPoly(bx - 1.7f, -5.4f, bx + 1.7f, -5.4f, tx, -0.2f);
                            }
                        }
                        p.Paint(Ak.Bone, line, LW * 0.6f);
                        float dx = slug ? 36 : hipX + 15;
                        p.Begin(); p.AddEllipse(dx, -1.4f, 5.5f, 2.6f); p.AddCircle(dx + 6.5f, -0.9f, 1.3f); p.AddCircle(dx - 2, -4.2f, 1.1f);
                        p.Fill(Col.Hex(0x7b5a3c));
                        break;
                    }
                    default: // stubs
                    {
                        p.Begin();
                        for (int i = 0; i < 2; i++)
                        {
                            float x = hips[i], d = i == 0 ? -1 : 1;
                            float up = walk ? Math.Max(0, step * d) * 2 : 0;
                            p.AddLines(x, by - 3, x + d * 1.2f, -3.6f - up);
                        }
                        p.Stroke(line, 6.8f + LW * 1.7f); p.Stroke(skinD, 6.8f);
                        p.Begin();
                        for (int i = 0; i < 2; i++) { float x = hips[i], d = i == 0 ? -1 : 1; float up = walk ? Math.Max(0, step * d) * 2 : 0; p.AddEllipse(x + d * 3.2f, -2.5f - up, 6.2f, 2.7f); }
                        p.Paint(skinD, line, LW * 0.8f);
                        break;
                    }
                }
            }

            // ================================================================== back

            /// <summary>Where a ray from the body centre at the given angle leaves the outline.</summary>
            void Rim(float deg, out float x, out float y)
            {
                float dx = Ak.Cos(deg), dy = Ak.Sin(deg), lo = 0, hi = 90;
                for (int i = 0; i < 14; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (Inside(cx + dx * mid, cy + dy * mid)) lo = mid; else hi = mid;
                }
                x = cx + dx * lo; y = cy + dy * lo;
            }

            void BackBehind()
            {
                float top = -lift - H;
                if (skin == "radioactive")
                {
                    float pulse = 1f + 0.03f * Ak.Wave(t, 1.4f);
                    Col gl = Col.Hsl(g.hue - 10, 1f, 0.62f);
                    p.Save(); p.Translate(cx, cy); p.Scale(1.2f * pulse); p.Translate(-cx, -cy); TraceSmooth(); p.Fill(gl.A(0.2f)); p.Restore();
                    p.Save(); p.Translate(cx, cy); p.Scale(1.1f * pulse); p.Translate(-cx, -cy); TraceSmooth(); p.Fill(gl.A(0.28f)); p.Restore();
                }
                switch (back)
                {
                    case "tail":
                    {
                        float bx = slug ? 33 : shRx * 0.72f, by = slug ? -lift - 5 : -lift - 6.5f;
                        float wag = Ak.Wave(t, mood == Happy ? 0.35f : 1.7f) * (mood == Happy ? 9 : 4);
                        p.Save(); p.Translate(bx, by); p.Rotate(wag);
                        if (Own("back", "nutter"))
                        {
                            // the squirrel's great brush of a tail
                            p.TaperPath(8f, 9f, 13f, 0, 0, 15, -2, 22, -21, 11, -37);
                            p.Paint(skinC, line, LW);
                            p.TaperPath(3f, 3f, 6f, 6, -2, 15, -7, 17, -21, 11, -31);
                            p.Fill(skinL.A(0.8f));
                        }
                        else if (Own("back", "binfox"))
                        {
                            p.TaperPath(6.5f, 3f, 9f, 0, 0, 12, 1, 21, -9, 18, -24);
                            p.Paint(skinC, line, LW);
                            p.TaperPath(6.5f, 2.2f, 1f, 21, -15, 19.4f, -20, 18, -24.5f);
                            p.Paint(Col.White, line, LW * 0.7f);
                        }
                        else
                        {
                            p.TaperPath(7.6f, 2.4f, 0.8f, 0, 0, 11, 3, 19, -6, 16, -17, 10.5f, -15);
                            p.Paint(skinC, line, LW);
                            p.Circle(10.5f, -15, 3.1f, acc, accD, LW * 0.7f);
                        }
                        p.Restore();
                        break;
                    }
                    case "spikes":
                    {
                        p.Begin();
                        if (slug)
                        {
                            float[] sx = { 3, 10, 19, 26, 32 }, sy = { -27, -21.5f, -18.5f, -13.5f, -8.5f };
                            for (int i = 0; i < 5; i++) { float x = sx[i], y = sy[i] - lift; p.AddPoly(x - 3.6f, y + 3, x + 3.8f, y + 4.5f, x + 3.5f, y - 9.5f + i); }
                        }
                        else
                        {
                            float[] angs = { -168, -138, -112, -68, -42, -12 };
                            for (int i = 0; i < angs.Length; i++)
                            {
                                float x, y; Rim(angs[i], out x, out y);
                                float dx = Ak.Cos(angs[i]), dy = Ak.Sin(angs[i]), ln = (i == 2 || i == 3) ? 11.5f : 9.5f;
                                p.AddPoly(x - dx * 3 - dy * 4.2f, y - dy * 3 + dx * 4.2f, x - dx * 3 + dy * 4.2f, y - dy * 3 - dx * 4.2f, x + dx * ln, y + dy * ln);
                            }
                        }
                        p.Paint(acc, accD, LW * 0.9f);
                        break;
                    }
                    case "shell":
                    {
                        Col sc = Col.Hsl(g.hue2, 0.5f, 0.5f), sl = Col.Hsl(g.hue2 - 8, 0.55f, 0.66f), sline = Col.Hsl(g.hue2 + 15, 0.5f, 0.2f);
                        if (slug)
                        {
                            float sx = backX + 3, sy = backY - 6, sr = 17;
                            if (Own("back", "mollusc")) { DiscoBall(sx, sy, sr); break; }
                            p.Circle(sx, sy, sr, sc, sline, LW);
                            p.Circle(sx - 1.5f, sy - 1.5f, sr * 0.72f, sl);
                            p.Begin();
                            p.AddArc(sx, sy, sr * 0.62f, 200, 520); p.AddArc(sx + 1.4f, sy, sr * 0.32f, 160, 470, true);
                            p.Stroke(sline.A(0.8f), 1.6f);
                        }
                        else
                        {
                            float rx = HalfAt(cy) + 11f, ry = H * 0.56f, sy = cy - 1;
                            if (Own("back", "mollusc")) { DiscoBall(0, sy, Math.Max(rx, ry)); break; }
                            p.Ellipse(0, sy, rx, ry, sc, sline, LW);
                            p.Ellipse(-1.2f, sy - 1.6f, rx - 4.5f, ry - 4.5f, sl);
                            p.Begin();
                            for (int i = 0; i < 10; i++) { float a = i * 36f + 18; p.MoveTo(0, sy); p.LineTo((rx - 1.5f) * Ak.Cos(a), sy + (ry - 1.5f) * Ak.Sin(a)); }
                            p.Stroke(sline.A(0.75f), 1.6f);
                        }
                        break;
                    }
                    case "wings":
                    {
                        float flap = (mood == Happy || mood == Loose ? 12 : 5) * Ak.Wave(t, mood == Happy || mood == Loose ? 0.3f : 2.2f) - (mood == Sleepy ? -14 : 0);
                        bool feather = skin == "furry";
                        bool mothy = Own("back", "moth");
                        float k = Ak.Clamp(H / 50f, 0.9f, 1.2f) * (slug ? 0.95f : 1.22f);
                        for (int pass = 0; pass < 2; pass++)
                        {
                            p.Begin();
                            for (int side = -1; side <= 1; side += 2)
                            {
                                p.Save(); p.Translate(backX + side * (slug ? 3 : HalfAt(backY - 5) * 0.55f), backY - 5); p.Scale(side * k, k); p.Rotate(-flap);
                                if (mothy)
                                {
                                    if (pass == 0) { p.AddBlob(0.5f, 2, 0, 15, -21, 31, -23, 34, -7, 20, 3); p.AddBlob(0.5f, 4, 2, 22, 5, 26, 17, 15, 22, 5, 13); }
                                    else { p.AddCircle(24, -12, 5f); p.AddCircle(17, 11, 3.2f); }
                                }
                                else if (feather)
                                {
                                    if (pass == 0) p.AddBlob(0.5f, 2, 2, 13, -13, 29, -18, 34, -9, 28, -2, 30, 6, 22, 8, 21, 15, 13, 13, 4, 10);
                                    else { p.MoveTo(9, 0); p.LineTo(26, -6); p.MoveTo(9, 4); p.LineTo(23, 3); p.MoveTo(8, 7); p.LineTo(16, 10); }
                                }
                                else
                                {
                                    if (pass == 0) p.AddPoly(2, 5, 10, -11, 31, -25, 28, -10, 21.5f, -4.5f, 23, 6, 14.5f, 3.5f, 13.5f, 12, 4, 10);
                                    else { p.MoveTo(4, 2); p.LineTo(30, -23.5f); p.MoveTo(4, 3); p.LineTo(22.5f, 5); p.MoveTo(4, 5); p.LineTo(13.5f, 11); }
                                }
                                p.Restore();
                            }
                            if (pass == 0)
                            {
                                if (mothy) p.Paint(Col.Hsl(g.hue2 + 20, 0.4f, 0.6f), accD, LW * 0.9f);
                                else if (feather) p.Paint(Col.Lerp(skinL, Col.White, 0.35f), line, LW * 0.9f);
                                else p.Paint(acc, accD, LW * 0.9f);
                            }
                            else if (mothy) p.Paint(accL, accD, LW * 0.8f);
                            else p.Stroke(feather ? line.A(0.5f) : accD, 1.3f);
                        }
                        break;
                    }
                    case "antenna":
                    {
                        float bx = slug ? backX : 0, y0 = slug ? backY : top + H * 0.3f, tp = slug ? backY - 9 : top;
                        float w = slug ? 12 : Math.Max(12, W * 0.8f);
                        float x1 = bx - w * 0.7f, x2 = bx + w * 0.42f, x3 = bx + w * 0.95f;
                        p.Begin();
                        p.AddLines(x1 + 3, y0, x1 - 4, tp - 7);
                        p.AddLines(x2, y0, x2 + 1, tp - 21);
                        p.AddLines(x3 - 3, y0, x3 + 4, tp - 11);
                        p.AddLines(x2 - 4.5f, tp - 9, x2 + 6.5f, tp - 9.4f);
                        p.AddLines(x2 - 3.2f, tp - 13.5f, x2 + 5.2f, tp - 13.8f);
                        p.Stroke(MLine, 3.6f); p.Stroke(Ak.SteelLight, 1.5f);
                        p.Begin(); p.AddCircle(x1 - 4, tp - 7, 2.3f); p.AddCircle(x2 + 1, tp - 21, 2.6f); p.AddCircle(x3 + 4, tp - 11, 2.3f);
                        float bl = 0.5f + 0.5f * (float)Math.Cos(t * 4);
                        p.Paint(Col.Lerp(Ak.Red, Col.Hex(0xffb0a0), bl * 0.6f), MLine, 1.2f);
                        float rp = 1f + 0.2f * Ak.Wave(t, 1.1f);
                        p.Begin(); p.AddArc(x2 + 1, tp - 21, 5.5f * rp, -70, 20); p.AddArc(x2 + 1, tp - 21, 8.8f * rp, -62, 12);
                        p.Stroke(acc.A(0.8f), 1.3f);
                        break;
                    }
                    case "fin":
                    {
                        float x0 = slug ? 3 : -3, y0 = slug ? -lift - 24 : top + 7;
                        float x1 = slug ? 26 : HalfAt(cy) * 0.9f + 1, y1 = slug ? -lift - 12 : cy + 2;
                        float tx = slug ? 25 : W * 0.5f + 9, ty = slug ? -lift - 41 : top - 15;
                        p.Begin();
                        p.MoveTo(x0, y0);
                        p.CubicTo(x0 + (tx - x0) * 0.2f, ty + 2, tx - 7, ty + 1, tx, ty);
                        p.CubicTo(tx - 1, ty + (y1 - ty) * 0.45f, x1 - 1, ty + (y1 - ty) * 0.7f, x1 + 5, y1);
                        p.Close();
                        p.Paint(acc, accD, LW);
                        p.Begin();
                        p.MoveTo(Ak.Lerp(x0, x1, 0.35f), Ak.Lerp(y0, y1, 0.35f)); p.LineTo(Ak.Lerp(x0, tx, 0.72f) + 1, Ak.Lerp(y0, ty, 0.72f) + 4);
                        p.MoveTo(Ak.Lerp(x0, x1, 0.65f), Ak.Lerp(y0, y1, 0.65f)); p.LineTo(tx - 1.5f, ty + (y1 - ty) * 0.36f);
                        p.Stroke(accD.A(0.75f), 1.3f);
                        break;
                    }
                    case "jetpack":
                    {
                        float fl = 2.5f * Ak.Wave(t, 0.13f) + 1.2f * Ak.Wave(t, 0.31f);
                        if (slug) { p.Save(); p.Translate(backX + 6, backY - 9.5f); p.Rotate(-80); JetTank(0, -11, 20, fl); p.Restore(); }
                        else
                        {
                            float dx = HalfAt(cy) + 3.6f, th = Math.Min(27, H * 0.5f);
                            JetTank(-dx, cy - th * 0.72f, th, fl);
                            JetTank(dx, cy - th * 0.72f, th, -fl * 0.7f);
                        }
                        break;
                    }
                }
            }

            void JetTank(float x, float yTop, float h, float flick)
            {
                float yb = yTop + h;
                p.Begin();
                p.MoveTo(x - 3.3f, yb + 3); p.CubicTo(x - 4, yb + 9, x - 0.6f, yb + 10, x, yb + 15 + flick);
                p.CubicTo(x + 0.6f, yb + 10, x + 4, yb + 9, x + 3.3f, yb + 3); p.Close();
                p.Fill(Col.Hex(0xff8a2b));
                p.Begin();
                p.MoveTo(x - 1.8f, yb + 3); p.CubicTo(x - 2, yb + 6.5f, x - 0.3f, yb + 7, x, yb + 9.5f + flick * 0.6f);
                p.CubicTo(x + 0.3f, yb + 7, x + 2, yb + 6.5f, x + 1.8f, yb + 3); p.Close();
                p.Fill(Col.Hex(0xfff09a));
                p.Ellipse(x, yTop + 1, 4.6f, 5.2f, Ak.Red, MLine, 1.4f);
                p.Begin(); p.AddPoly(x - 3.1f, yb - 1, x + 3.1f, yb - 1, x + 4.6f, yb + 3.6f, x - 4.6f, yb + 3.6f);
                p.Paint(Ak.SteelDark, MLine, 1.3f);
                p.Rect(x - 4.8f, yTop + 1, 9.6f, h - 1, Ak.SteelLight, MLine, 1.5f, 2.4f);
                p.Begin(); p.AddRect(x - 4.8f, yTop + h * 0.45f, 9.6f, 2.6f); p.Fill(Ak.Hazard);
            }

            void DiscoBall(float x, float y, float r)
            {
                Col ml = Col.Hex(0x39424d);
                p.Circle(x, y, r, Col.Hex(0xc9d6e2), ml, LW);
                p.Begin();
                for (int i = -2; i <= 2; i++)
                {
                    float yy = y + i * r * 0.36f, hw = (float)Math.Sqrt(Math.Max(0, r * r - Sq(yy - y)));
                    p.MoveTo(x - hw, yy); p.LineTo(x + hw, yy);
                    float k = i / 2.6f;
                    p.MoveTo(x + k * r, y - r * (float)Math.Sqrt(1 - k * k)); p.CubicTo(x + k * r * 1.35f, y - r * 0.4f, x + k * r * 1.35f, y + r * 0.4f, x + k * r, y + r * (float)Math.Sqrt(1 - k * k));
                }
                p.Stroke(ml.A(0.55f), 1.1f);
                float tw = t * 1.3f;
                p.Begin();
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60 + 20, rr = r * (0.82f + 0.12f * (i & 1));
                    p.AddRectRot(x + rr * Ak.Cos(a) * 0.9f, y + rr * Ak.Sin(a) * 0.9f, r * 0.2f, r * 0.2f, a);
                }
                p.Fill(Col.Hsl(g.hue + 60 * (float)Math.Floor(tw % 6), 0.9f, 0.7f, 0.9f));
                p.Begin(); p.AddSparkle(x - r * 0.75f, y - r * 0.8f, r * 0.3f); p.AddSparkle(x + r * 0.95f, y - r * 0.3f, r * 0.2f);
                p.Fill(Col.White);
            }

            void BackFront()
            {
                if (back != "jetpack" || slug) return;
                // harness straps over the shoulders
                float y = shY - H * 0.16f, l, rr;
                if (!Spline.Span(poly, y, out l, out rr)) return;
                p.Begin();
                p.MoveTo(l + 1.5f, y); p.CubicTo(l + 6, y + 5, l + 6, y + 10, l + 2.2f, y + 15);
                p.MoveTo(rr - 1.5f, y); p.CubicTo(rr - 6, y + 5, rr - 6, y + 10, rr - 2.2f, y + 15);
                p.Stroke(MLine.A(0.85f), 2.2f);
            }

            // ================================================================== brain

            /// <summary>Draws the cranium feature and returns how far it raises whatever is worn on the head.</summary>
            float Brain()
            {
                float raise = 0;
                for (int ti = 0; ti < tops.Count; ti++)
                {
                    float tx = tops[ti][0], ty = tops[ti][1];
                    float k = tops.Count > 1 || slug ? 0.72f : Ak.Clamp(HalfAt(ty + 6) / 13f, 0.7f, 1.15f);
                    p.Save(); p.Translate(tx, ty); p.Scale(k);
                    float o = 1f / k;
                    switch (brain)
                    {
                        case "feral":
                            // a throbbing vein and a scruff of hair that will not lie flat
                            p.Begin();
                            p.AddLines(-5, 2.5f, -7.5f, -4.5f, -2.5f, 0.5f, -1.5f, -7, 1.5f, 0.5f, 5, -5.5f, 5, 2.5f);
                            p.Paint(skinD, line, LW * 0.8f * o);
                            p.Begin();
                            float th = 1f + 0.12f * Ak.Wave(t, 0.45f);
                            p.AddArc(9.5f, 7.5f, 2.3f * th, 180, 270); p.AddArc(14.2f, 7.5f, 2.3f * th, 270, 360);
                            p.AddArc(9.5f, 12.2f, 2.3f * th, 90, 180); p.AddArc(14.2f, 12.2f, 2.3f * th, 0, 90);
                            p.Stroke(Ak.Red, 1.5f * o);
                            raise = 3 * k;
                            break;
                        case "smoothbrain":
                            // a tiny, perfectly smooth brain rattling about under glass
                            p.Begin(); p.AddSector(0, 2.5f, 8.6f, 180, 360);
                            p.Paint(Col.Hex(0xcfeaf2, 0.55f), line, LW * 0.8f * o);
                            p.Ellipse(1.2f + Ak.Wave(t, 1.9f) * 1.2f, 0.2f, 3.5f, 2.5f, BrainPink, BrainDark, 1f * o);
                            p.Begin(); p.AddEllipseRot(-4.6f, -2.6f, 1f, 2.6f, 35); p.Fill(Col.White.A(0.8f));
                            raise = 6.6f * k;
                            break;
                        case "clever":
                        {
                            // the cranium could not keep up
                            float pu = 1f + 0.03f * Ak.Wave(t, 1.2f);
                            p.Begin(); p.AddBlob(0.5f, -11.5f, 3, -11 * pu, -4, -5.5f, -9.5f * pu, 0, -8.2f, 5.5f, -9.8f * pu, 11 * pu, -4, 11.5f, 3);
                            p.Paint(BrainPink, BrainDark, LW * 0.8f * o);
                            p.Begin();
                            p.AddCurve(0, -8, -0.8f, -3, 0.5f, 3);
                            p.AddCurve(-8.5f, -1, -5.5f, -4.5f, -3.2f, -1.5f); p.AddCurve(-7, 2.5f, -4, 0.8f, -2.5f, 3);
                            p.AddCurve(8.5f, -1, 5.8f, -4.8f, 3.2f, -2f); p.AddCurve(7.5f, 2.5f, 4.5f, 0.5f, 2.6f, 2.6f);
                            p.Stroke(BrainDark, 1.2f * o);
                            raise = 8.8f * k;
                            break;
                        }
                        case "hive":
                        {
                            p.Begin(); p.AddNgon(-4.2f, 3.2f, 4.1f, 6, 0); p.AddNgon(4.2f, 3.2f, 4.1f, 6, 0); p.AddNgon(0, -2.8f, 4.1f, 6, 0);
                            p.Paint(accL, accD, 1.2f * o);
                            float pu = 0.6f + 0.4f * (float)Math.Cos(t * 3);
                            p.Begin(); p.AddCircle(-4.2f, 3.2f, 1.4f); p.AddCircle(4.2f, 3.2f, 1.4f); p.AddCircle(0, -2.8f, 1.4f);
                            p.Fill(acc.A(0.55f + 0.45f * pu));
                            // two drones in a holding pattern
                            float a = t * 90f;
                            p.Begin(); p.AddCircle(13 * Ak.Cos(a), -6 + 4 * Ak.Sin(a), 1.9f); p.AddCircle(-13 * Ak.Cos(a), -8 - 4 * Ak.Sin(a), 1.5f);
                            p.Paint(skinC, line, 1f * o);
                            raise = 5.8f * k;
                            break;
                        }
                        case "processor":
                        {
                            p.Begin();
                            for (int i = 0; i < 4; i++) { float x = 0.2f + i * 2.6f; p.MoveTo(x, -6.5f); p.LineTo(x, 4.5f); p.MoveTo(-1.6f, -4.8f + i * 2.5f); p.LineTo(9.6f, -4.8f + i * 2.5f); }
                            p.Stroke(Ak.SteelLight, 1f * o, false);
                            p.Rect(-0.2f, -5.2f, 8.4f, 8.4f, Col.Hex(0x1f3a36), MLine, 1.2f * o, 1.2f);
                            bool on = ((int)(t * 2.5f) & 1) == 0;
                            p.Circle(2.2f, -2.8f, 1.2f, on ? Col.Hex(0x7dff7a) : Col.Hex(0x2c6b3a));
                            p.Begin(); p.AddLines(-0.2f, 1.5f, -4.5f, 4.5f, -5.2f, 9.5f); p.Stroke(Ak.Hazard, 1.1f * o);
                            raise = 5.6f * k;
                            break;
                        }
                        case "twinbrain":
                        {
                            float pu = Ak.Wave(t, 0.9f) * 0.4f;
                            p.Begin();
                            p.AddBlob(0.5f, -12, 3, -12.5f, -3.5f - pu, -7.5f, -8.5f - pu, -2, -6.5f, -0.6f, 3);
                            p.AddBlob(0.5f, 12, 3, 12.5f, -4.5f + pu, 7.5f, -9.5f + pu, 2, -7.5f, 0.6f, 3);
                            p.Paint(BrainPink, BrainDark, LW * 0.8f * o);
                            p.Begin();
                            p.AddCurve(-10, -1, -7, -4.5f, -4.5f, -1.5f); p.AddCurve(-8.5f, 2, -5.5f, 0.2f, -3, 2);
                            p.AddCurve(10, -2, 7, -5.5f, 4.5f, -2.5f); p.AddCurve(8.5f, 1.5f, 5.5f, -0.4f, 3, 1.6f);
                            p.Stroke(BrainDark, 1.2f * o);
                            raise = 8.4f * k;
                            break;
                        }
                        case "psychic":
                        {
                            float pu = 1f + 0.06f * Ak.Wave(t, 1.6f);
                            p.Begin(); p.AddEllipse(0, -1, 16 * pu, 6.2f * pu); p.AddEllipse(0, -1, 22 * pu, 9 * pu);
                            p.Stroke(accL.A(0.75f), 1.4f * o);
                            p.Begin(); p.AddSector(0, 3, 7.4f, 180, 360);
                            p.Paint(skinL, line, LW * 0.8f * o);
                            p.Begin(); p.AddArc(0, -0.6f, 4f, 30, 330); p.AddArc(0.8f, -0.6f, 2f, 200, 480, true);
                            p.Stroke(accD, 1.3f * o);
                            p.Begin(); p.AddSparkle(-17, -10, 2.6f); p.AddSparkle(19, -7, 2f); p.AddSparkle(4, -13, 1.6f);
                            p.Fill(accL);
                            raise = 5.4f * k;
                            break;
                        }
                    }
                    p.Restore();
                }
                return raise;
            }

            // ================================================================== head

            void Head()
            {
                if (head == "bald") return;
                // species that swap a gene's usual look for their own
                if (Own("head", "warden") && head == "crest") { WardenCap(); return; }
                if (Own("head", "moth") && head == "antlers") { MothAntennae(); return; }
                for (int ti = 0; ti < tops.Count; ti++)
                {
                    float tx = tops[ti][0], ty = tops[ti][1] - brainLift;
                    float hw = tops.Count > 1 || slug ? 9f : HalfAt(tops[ti][1] + 7);
                    float k = tops.Count > 1 || slug ? 0.7f : Ak.Clamp(hw / 13f, 0.75f, 1.2f);
                    bool raised = brainLift > 4;
                    p.Save(); p.Translate(tx, ty); p.Scale(k);
                    float o = 1f / k;
                    switch (head)
                    {
                        case "horns":
                        {
                            float sp2 = raised ? 12.5f : Math.Min(11f, hw / k * 0.72f);
                            float dy = raised ? brainLift / k + 3 : 5;
                            p.Begin();
                            p.AddTaper(6.6f, 1.2f, 0.5f, -sp2 + 1, dy, -sp2 - 4.5f, dy - 9, -sp2 - 2, dy - 18);
                            p.AddTaper(6.6f, 1.2f, 0.5f, sp2 - 1, dy, sp2 + 4.5f, dy - 9, sp2 + 2, dy - 18);
                            p.Paint(Ak.Bone, Col.Hex(0x6b5a3a), LW * 0.85f * o);
                            p.Begin();
                            p.MoveTo(-sp2 - 5.2f, dy - 5); p.LineTo(-sp2 + 0.2f, dy - 6.5f); p.MoveTo(sp2 + 5.2f, dy - 5); p.LineTo(sp2 - 0.2f, dy - 6.5f);
                            p.Stroke(Col.Hex(0x6b5a3a, 0.6f), 1.1f * o);
                            break;
                        }
                        case "crest":
                        {
                            float sway = Ak.Wave(t, 2.5f) * 2f;
                            float[] an = { -38, -14, 10, 34 }, ln = { 13, 19, 17, 12 };
                            p.Begin();
                            for (int i = 0; i < 4; i++)
                            {
                                float a = an[i] + sway - 90, ex = ln[i] * Ak.Cos(a), ey = 3 + ln[i] * Ak.Sin(a);
                                p.AddTaper(3.6f, 2.2f, 4.6f, 0, 3.5f, ex * 0.5f - 1, ey * 0.5f, ex, ey);
                            }
                            p.Paint(acc, accD, LW * 0.85f * o);
                            break;
                        }
                        case "antlers":
                        {
                            float sp2 = Math.Min(8f, hw / k * 0.55f);
                            p.Begin();
                            for (int side = -1; side <= 1; side += 2)
                            {
                                p.AddLines(side * sp2, 4, side * (sp2 + 4.5f), -7, side * (sp2 + 10), -17);
                                p.AddLines(side * (sp2 + 4.5f), -7, side * (sp2 + 12), -7.5f);
                                p.AddLines(side * (sp2 + 7), -11.5f, side * (sp2 + 2), -18.5f);
                                p.AddLines(side * (sp2 + 1.8f), -1, side * (sp2 - 3), -8);
                            }
                            p.Stroke(Col.Hex(0x4a3320), 2.7f + 2.2f * o); p.Stroke(Col.Hex(0xc49a62), 2.7f);
                            break;
                        }
                        case "bulb":
                        {
                            float sw = Ak.Wave(t, 2.2f) * 1.8f, bx = -9 + sw, by = -11;
                            float pu = 0.75f + 0.25f * (float)Math.Cos(t * 3.2f);
                            Col gl = Col.Hsl(g.hue2, 1f, 0.72f);
                            p.Begin(); p.AddCurve(2, 4, 6.5f, -9, 0.5f, -19, bx, by - 3.6f);
                            p.Stroke(line, 2f + LW * 1.4f * o); p.Stroke(skinC, 2f);
                            p.Circle(bx, by, 8.5f, gl.A(0.3f * pu));
                            p.Circle(bx, by, 4.1f, Col.Lerp(gl, Col.White, 0.35f), line, LW * 0.7f * o);
                            p.Begin(); p.AddCircle(bx - 1.3f, by - 1.4f, 1.2f); p.Fill(Col.White);
                            break;
                        }
                        case "mohawk":
                        {
                            p.Begin();
                            p.AddPoly(-8.5f, 4.5f, -9.5f, -5, -5.6f, -1.5f, -4.8f, -11.5f, -1.6f, -4, 0.5f, -15, 2.8f, -4.5f, 6.2f, -12, 6.6f, -1.5f, 10.5f, -5.5f, 8.5f, 4.5f);
                            p.Paint(acc, accD, LW * 0.85f * o);
                            p.Begin(); p.MoveTo(-4.5f, 2); p.LineTo(-3.8f, -5); p.MoveTo(0.4f, 2); p.LineTo(0.6f, -8); p.MoveTo(5, 2); p.LineTo(5.6f, -5.5f);
                            p.Stroke(accL.A(0.8f), 1.2f * o);
                            break;
                        }
                        case "crown":
                        {
                            p.Rotate(8);
                            Col gd = Col.Hex(0xf6c53c), gdD = Col.Hex(0x7a5310);
                            p.Begin(); p.AddPoly(-8.5f, 3.5f, -10, -8.5f, -4.6f, -3, 0, -11.5f, 4.6f, -3, 10, -8.5f, 8.5f, 3.5f);
                            p.Paint(gd, gdD, LW * 0.8f * o);
                            p.Begin(); p.AddRect(-8.5f, 0.4f, 17, 3.1f); p.Fill(Col.Hex(0xd99a1c));
                            p.Begin(); p.AddCircle(0, -11.5f, 1.9f); p.AddCircle(-10, -8.5f, 1.6f); p.AddCircle(10, -8.5f, 1.6f); p.AddCircle(0, 1.9f, 1.5f);
                            p.Paint(Ak.Red, gdD, 0.9f * o);
                            p.Begin(); p.AddCircle(-5, 1.9f, 1.1f); p.AddCircle(5, 1.9f, 1.1f); p.Fill(Col.Hex(0x5fd0ff));
                            break;
                        }
                        case "aerial":
                        {
                            float tilt = -28 + Ak.Wave(t, 3.4f) * 7;
                            p.Begin(); p.AddLines(0, 4, 0, -7);
                            p.Stroke(MLine, 3.8f); p.Stroke(Ak.Steel, 1.8f);
                            p.Save(); p.Translate(0, -9); p.Rotate(tilt);
                            p.Begin(); p.AddSector(0, -1, 10.5f, 0, 180);
                            p.Paint(Ak.SteelLight, MLine, 1.4f * o);
                            p.Ellipse(0, -1, 10.5f, 3.4f, Ak.Steel, MLine, 1.2f * o);
                            p.Begin(); p.AddLines(0, -1, 0, -9); p.Stroke(MLine, 1.3f * o);
                            p.Circle(0, -9.6f, 1.9f, Ak.Red, MLine, 0.9f * o);
                            float rp = 1f + 0.2f * Ak.Wave(t, 1f);
                            p.Begin(); p.AddArc(0, -9.6f, 5f * rp, 230, 310); p.AddArc(0, -9.6f, 8.4f * rp, 236, 304);
                            p.Stroke(acc.A(0.85f), 1.3f * o);
                            p.Restore();
                            break;
                        }
                    }
                    p.Restore();
                }
            }

            // ================================================================== core organ

            void Core()
            {
                if (core == "plain") return;
                float s = chestS;
                p.Save(); p.Translate(chestX, chestY); p.Scale(s);
                float o = 1f / s;
                switch (core)
                {
                    case "gland":
                    {
                        Col gc = Col.Hex(0x8ff0c8), gd = Col.Hex(0x1f7a5c);
                        float pu = 1f + 0.05f * Ak.Wave(t, 1.5f);
                        p.Begin(); p.AddDrop(4.6f, 10 + 1.5f * Ak.Wave(t, 2f, 0.2f), 1.7f, 6f);
                        p.Paint(gc, gd, 1f * o);
                        p.Begin(); p.AddBlob(0.5f, -6.5f * pu, 0, -3.5f, -5.4f * pu, 3.5f, -5 * pu, 6.8f * pu, 0.5f, 3, 5.2f * pu, -3.8f, 4.8f * pu);
                        p.Paint(gc, gd, 1.4f * o);
                        p.Begin(); p.AddRect(-1, -3.2f, 2, 6.4f, 0.6f); p.AddRect(-3.2f, -1, 6.4f, 2, 0.6f); p.Fill(Col.White.A(0.9f));
                        break;
                    }
                    case "regen":
                    {
                        Col fresh = Col.Hex(0xffb3c6), fd = Col.Hex(0xb04a6a);
                        p.Begin(); p.AddBlob(0.5f, -7, -1, -2, -5, 5, -3.5f, 7.5f, 1.5f, 2, 5, -5, 4);
                        p.Fill(fresh.A(0.92f));
                        p.Begin();
                        p.AddCurve(-6, 2.5f, 0, -1.5f, 6.5f, -1);
                        for (int i = 0; i < 4; i++) { float x = -4.5f + i * 3.2f, y = 1.6f - i * 0.95f; p.MoveTo(x - 0.8f, y - 2.2f); p.LineTo(x + 0.8f, y + 2.2f); }
                        p.Stroke(fd, 1.2f * o);
                        float pu = 0.7f + 0.3f * (float)Math.Cos(t * 2.4f);
                        p.Begin(); p.AddRect(8.6f, -7.2f, 1.4f, 5, 0.5f); p.AddRect(6.8f, -5.4f, 5, 1.4f, 0.5f); p.AddRect(-9.6f, 5.2f, 1.1f, 3.8f, 0.4f); p.AddRect(-10.9f, 6.5f, 3.8f, 1.1f, 0.4f);
                        p.Fill(Col.Hex(0x7dffa0).A(pu));
                        break;
                    }
                    case "spore":
                    {
                        Col sc = Col.Hsl(g.hue2 + 40, 0.5f, 0.62f), sd = Col.Hsl(g.hue2 + 50, 0.55f, 0.25f);
                        p.Begin(); p.AddCircle(-3, 0.5f, 4.6f); p.AddCircle(3.6f, -1.6f, 3.6f); p.AddCircle(2.4f, 4.2f, 2.8f);
                        p.Paint(sc, sd, 1.3f * o);
                        p.Begin(); p.AddCircle(-4.2f, -0.5f, 1.2f); p.AddCircle(-1.6f, 2, 0.9f); p.AddCircle(4, -2.2f, 1f); p.AddCircle(2.6f, 4.4f, 0.8f);
                        p.Fill(sd.A(0.8f));
                        float up = (t * 3f) % 6f;
                        p.Begin();
                        for (int i = 0; i < 5; i++) p.AddCircle(6.5f + i * 2.6f + (float)Math.Sin(i * 1.7f) * 1.5f, -6 - i * 3.4f - up * 0.4f, 1.15f - i * 0.12f);
                        p.Fill(sc.A(0.85f));
                        break;
                    }
                    case "battery":
                    {
                        p.Rect(7.4f, -1.8f, 2.4f, 3.6f, Ak.SteelDark, MLine, 1f * o, 0.6f);
                        p.Rect(-7.6f, -4.4f, 15.2f, 8.8f, Ak.SteelLight, MLine, 1.4f * o, 2f);
                        int bars = 1 + (int)((t * 1.5f) % 3f + 2) % 3;
                        if (t <= 0) bars = 3;
                        p.Begin();
                        for (int i = 0; i < bars; i++) p.AddRect(-5.6f + i * 4.1f, -2.5f, 3f, 5f, 0.5f);
                        p.Fill(Col.Hex(0x57d957));
                        p.Begin(); p.AddBolt(0, -9.5f, 4.5f, 6.5f); p.Fill(Ak.Hazard);
                        break;
                    }
                    case "reactor":
                    {
                        float pu = 0.8f + 0.2f * Ak.Wave(t, 1.1f);
                        Col hot = Col.Hex(0xe4ff6a);
                        p.Circle(0, 0, 11.5f * pu, hot.A(0.3f));
                        p.Circle(0, 0, 7.4f, Ak.SteelDark, MLine, 1.5f * o);
                        p.Circle(0, 0, 5.3f, hot);
                        p.Begin();
                        float rot = t * 40f;
                        for (int i = 0; i < 3; i++) p.AddRingSeg(0, 0, 1.7f, 4.7f, rot - 90 + i * 120 - 30, rot - 90 + i * 120 + 30);
                        p.AddCircle(0, 0, 0.95f);
                        p.Fill(Col.Hex(0x2a2f1a));
                        break;
                    }
                    case "bureau":
                    {
                        // a filing drawer, slightly open, with a form sticking out
                        p.Begin(); p.AddPoly(-4.5f, -4, -3.2f, -10.5f, 3.6f, -9.4f, 3.2f, -4);
                        p.Paint(Ak.Paper, Col.Hex(0x6d6450), 1f * o);
                        p.Begin(); p.MoveTo(-2.2f, -8.2f); p.LineTo(2.2f, -7.6f); p.MoveTo(-2.5f, -6.3f); p.LineTo(1.5f, -5.8f);
                        p.Stroke(Col.Hex(0x6d6450, 0.7f), 0.8f * o);
                        p.Rect(-7.8f, -4.4f, 15.6f, 9.4f, Col.Hex(0x8c9a83), Col.Hex(0x2f3a2e), 1.4f * o, 1.2f);
                        p.Begin(); p.AddRect(-3.6f, -2.6f, 7.2f, 3f, 0.4f); p.Fill(Ak.Paper);
                        p.Begin(); p.AddRect(-2.4f, 2.2f, 4.8f, 1.5f, 0.7f); p.Fill(Col.Hex(0x2f3a2e));
                        p.Circle(5.6f, -8, 2.6f, Ak.Stamp.A(0.9f));
                        break;
                    }
                    case "voidsac":
                    {
                        float rot = t * 50f;
                        Col rim = Col.Hex(0xb58cff);
                        p.Ellipse(0, 0, 8.4f, 7.2f, Ak.Void, rim, 1.5f * o);
                        p.Begin(); p.AddArc(0, 0, 5.2f, rot + 20, rot + 250); p.AddArc(0.6f, 0, 2.6f, rot + 200, rot + 470, true);
                        p.Stroke(rim.A(0.85f), 1.2f * o);
                        p.Begin(); p.AddSparkle(-4.4f, -3, 1.5f); p.AddSparkle(4.6f, 2.6f, 1.2f); p.AddCircle(3.4f, -3.8f, 0.6f); p.AddCircle(-3, 3.8f, 0.5f);
                        p.Fill(Col.White);
                        break;
                    }
                }
                p.Restore();
            }
        }
    }
}
