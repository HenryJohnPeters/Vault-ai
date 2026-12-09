using System;
using System.Collections.Generic;

namespace Area69.Art
{
    public static partial class CreatureArt
    {
        // Species signature flourishes. Each one hangs off a slot and is only drawn while that slot still
        // carries the species' own default gene: mutate the slot and the flourish goes with it.
        internal sealed partial class Rig
        {
            float Fx { get { return faces[0][0]; } }
            float Fy { get { return faces[0][1]; } }
            float Fs { get { return faces[0][2]; } }
            float TopX { get { return tops[0][0]; } }
            float TopY { get { return tops[0][1]; } }

            /// <summary>A band across the body between two heights, sagging like cloth.</summary>
            bool Band(float y0, float y1, float inset, float sag)
            {
                float l0, r0, l1, r1;
                if (!Spline.Span(poly, y0, out l0, out r0) || !Spline.Span(poly, y1, out l1, out r1)) return false;
                l0 += inset; r0 -= inset; l1 += inset; r1 -= inset;
                if (r0 - l0 < 4 || r1 - l1 < 4) return false;
                p.MoveTo(l0, y0); p.CubicTo(Ak.Lerp(l0, r0, 0.3f), y0 + sag, Ak.Lerp(l0, r0, 0.7f), y0 + sag, r0, y0);
                p.LineTo(r1, y1); p.CubicTo(Ak.Lerp(l1, r1, 0.7f), y1 + sag, Ak.Lerp(l1, r1, 0.3f), y1 + sag, l1, y1);
                p.Close();
                return true;
            }

            void SigBehind()
            {
                if (sig.Length == 0) return;
                float top = -lift - H, s = Fs, fx = Fx, fy = Fy;
                if (Own("back", "prince"))
                {
                    // royal cape
                    float hw = HalfAt(cy) + 9, sy = -lift - H * 0.62f;
                    float sw = Ak.Wave(t, 2.8f) * 1.5f;
                    p.Begin(); p.AddBlob(0.4f, -hw * 0.55f, sy, hw * 0.55f, sy, hw + 2 + sw, -lift + 6, hw * 0.4f, -lift + 9, 0, -lift + 6.5f, -hw * 0.4f, -lift + 9, -hw - 2 + sw, -lift + 6);
                    p.Paint(Col.Hex(0xb3243c), Col.Hex(0x4d0c1a), LW);
                }
                if (Own("back", "custard"))
                {
                    // somebody left the spoon in
                    float x = W * 0.42f, y = top + 7;
                    p.Begin(); p.AddLines(x, y, x + 9, y - 15);
                    p.Stroke(MLine, 4.4f); p.Stroke(Ak.SteelLight, 2.2f);
                    p.Begin(); p.AddEllipseRot(x + 11.5f, y - 19.5f, 4.2f, 6f, 30);
                    p.Paint(Ak.SteelLight, MLine, 1.4f);
                }
                if (head == "bald" && Own("head"))
                {
                    float hw = slug || twin ? 10 : HalfAt(fy - 2 * s);
                    switch (sig)
                    {
                        case "wifi":
                            // big pointed goblin ears
                            p.Begin();
                            p.AddPoly(fx - hw + 3, fy - 6, fx - hw - 13, fy - 11, fx - hw + 2, fy + 4);
                            p.AddPoly(fx + hw - 3, fy - 6, fx + hw + 13, fy - 11, fx + hw - 2, fy + 4);
                            p.Paint(skinC, line, LW);
                            p.Begin();
                            p.AddPoly(fx - hw + 1, fy - 4.5f, fx - hw - 8, fy - 8, fx - hw + 0.5f, fy + 1);
                            p.AddPoly(fx + hw - 1, fy - 4.5f, fx + hw + 8, fy - 8, fx + hw - 0.5f, fy + 1);
                            p.Fill(skinD);
                            break;
                        case "binfox":
                        case "nutter":
                        {
                            float th = HalfAt(top + 8), ex = Math.Max(6, th * 0.7f), tall = sig == "binfox" ? 15 : 11;
                            p.Begin();
                            p.AddPoly(-ex - 5.5f, top + 9, -ex - 2, top - tall + 3, -ex + 5.5f, top + 6);
                            p.AddPoly(ex + 5.5f, top + 9, ex + 2, top - tall + 3, ex - 5.5f, top + 6);
                            p.Paint(skinC, line, LW);
                            p.Begin();
                            p.AddPoly(-ex - 3, top + 7, -ex - 1.6f, top - tall + 8.5f, -ex + 2.5f, top + 5.5f);
                            p.AddPoly(ex + 3, top + 7, ex + 1.6f, top - tall + 8.5f, ex - 2.5f, top + 5.5f);
                            p.Fill(sig == "binfox" ? Col.Hex(0x3a2418) : skinD);
                            break;
                        }
                        case "hamster":
                        {
                            float ex = HalfAt(top + 9) * 0.92f;
                            p.Begin(); p.AddCircle(-ex, top + 6, 6.6f); p.AddCircle(ex, top + 6, 6.6f);
                            p.Paint(skinC, line, LW);
                            p.Begin(); p.AddCircle(-ex, top + 6.4f, 3.6f); p.AddCircle(ex, top + 6.4f, 3.6f);
                            p.Fill(Ak.Pink);
                            break;
                        }
                        case "grandma":
                            // the bun
                            p.Circle(TopX + 1, top - 2.5f, 7.2f, Col.Hex(0xe3dcef), Col.Hex(0x6c6384), LW * 0.9f);
                            break;
                    }
                }
            }

            void SigBody()
            {
                if (sig.Length == 0) return;
                float top = -lift - H, s = Fs, fx = Fx, fy = Fy;

                if (Own("body", "monitor"))
                {
                    // the face is on a cathode-ray screen
                    float x0 = -W + 5, y0 = top + 5, w = W * 2 - 10, h = H * 0.68f;
                    p.Rect(x0, y0, w, h, Ak.Screen, MLine, LW * 0.8f, 6);
                    p.Begin();
                    for (float y = y0 + 5; y < y0 + h - 3; y += 5) { p.MoveTo(x0 + 3, y); p.LineTo(x0 + w - 3, y); }
                    p.Stroke(Col.Hex(0x3ad6a0, 0.16f), 1.4f, false);
                    p.Begin(); p.AddCircle(W - 8, -lift - 6.5f, 2f); p.AddCircle(W - 14.5f, -lift - 6.5f, 2f); p.AddRect(-W + 7, -lift - 8, 13, 1.4f); p.AddRect(-W + 7, -lift - 5.4f, 13, 1.4f);
                    p.Fill(MLine.A(0.85f));
                }
                if (Own("body", "vending"))
                {
                    // glass front, shelves of snacks, a flap and a coin slot
                    float x0 = -W + 4, y0 = top + 5, w = W * 2 - 8, h = H * 0.56f;
                    p.Rect(x0, y0, w, h, Col.Hex(0x16323d), MLine, LW * 0.8f, 3);
                    p.Begin(); p.MoveTo(x0 + 1, y0 + h * 0.36f); p.LineTo(x0 + w - 1, y0 + h * 0.36f); p.MoveTo(x0 + 1, y0 + h * 0.72f); p.LineTo(x0 + w - 1, y0 + h * 0.72f);
                    p.Stroke(Ak.Steel.A(0.8f), 1.3f, false);
                    p.Begin(); p.AddRect(x0 + 2.5f, y0 + h * 0.36f - 5.5f, 4, 5.5f, 1); p.AddRect(x0 + w - 7, y0 + h * 0.72f - 5, 4.5f, 5, 1); p.AddCircle(x0 + w - 5, y0 + h * 0.36f - 2.6f, 2.4f);
                    p.Fill(Ak.Hazard);
                    p.Begin(); p.AddRect(x0 + 3, y0 + h * 0.72f - 4.6f, 5, 4.6f, 1); p.AddRect(x0 + w - 8, y0 + h - 6.5f, 5, 5.5f, 1); p.AddCircle(x0 + 5, y0 + h - 3.6f, 2.3f);
                    p.Fill(Col.Hex(0x6ad3ff));
                    p.Rect(-W * 0.62f, -lift - 13, W * 1.24f, 7.5f, Col.Hex(0x11151a), MLine, 1.4f, 2);
                    p.Begin(); p.AddRect(W - 8.5f, top + H * 0.66f, 4.6f, 7, 1); p.Fill(Ak.SteelLight);
                    p.Begin(); p.AddRect(W - 7, top + H * 0.66f + 1.4f, 1.6f, 4.2f); p.Fill(MLine);
                    p.Begin(); p.AddEllipseRot(x0 + 5, y0 + 9, 1.4f, 6.5f, 20); p.Fill(Col.White.A(0.25f));
                }
                if (Own("body", "accountant") || Own("body", "rdave"))
                {
                    // collar and tie; Dave's has been loosened since the incident
                    bool loose = sig == "rdave";
                    float ny = fy + 21 * s, tl = loose ? 13 : 17;
                    Col tie = loose ? Col.Hex(0x3d6fd1) : acc, tieD = loose ? Col.Hex(0x1c2f66) : accD;
                    p.Begin(); p.AddPoly(-6.5f, ny - 3.2f, -0.6f, ny + 0.5f, -4.5f, ny + 4.5f); p.AddPoly(6.5f, ny - 3.2f, 0.6f, ny + 0.5f, 4.5f, ny + 4.5f);
                    p.Paint(Col.White, line, LW * 0.6f);
                    p.Save(); p.Translate(0, ny + (loose ? 2.5f : 0)); p.Rotate(loose ? 9 : 0);
                    p.Begin(); p.AddPoly(-2.2f, 0, 2.2f, 0, 1.4f, 3.2f, 3.2f, tl - 3, 0, tl, -3.2f, tl - 3, -1.4f, 3.2f);
                    p.Paint(tie, tieD, LW * 0.6f);
                    if (loose) { p.Begin(); p.MoveTo(-2.2f, 6); p.LineTo(2.6f, 8); p.MoveTo(-2.9f, 9.5f); p.LineTo(2.4f, 11.6f); p.Stroke(Col.White.A(0.7f), 1.1f); }
                    p.Restore();
                }
                if (Own("body", "intern"))
                {
                    // lanyard and a visitor's pass
                    float ny = fy + 18 * s, by = chestY + 2;
                    float l, rr;
                    if (Spline.Span(poly, ny, out l, out rr))
                    {
                        p.Begin(); p.AddLines(l + 2, ny, 0, by - 3, rr - 2, ny);
                        p.Stroke(Col.Hex(0x2f7de0), 1.7f);
                        p.Rect(-4.2f, by - 3.5f, 8.4f, 10.5f, Col.White, MLine, 1.1f, 1.2f);
                        p.Begin(); p.AddRect(-2.7f, by - 1.6f, 3.6f, 3.6f); p.AddRect(-2.7f, by + 3.4f, 5.4f, 1.1f); p.Fill(skinD);
                    }
                }
                if (Own("body", "grandma"))
                {
                    // pearls
                    float ny = fy + 19.5f * s, l, rr;
                    if (Spline.Span(poly, ny, out l, out rr))
                    {
                        p.Begin();
                        int n = 7;
                        for (int i = 0; i < n; i++)
                        {
                            float u = i / (n - 1f), x = Ak.Lerp(l + 3, rr - 3, u), y = ny + 4.2f * (float)Math.Sin(u * Math.PI);
                            p.AddCircle(x, y, 1.75f);
                        }
                        p.Paint(Col.Hex(0xfdf6ea), Col.Hex(0x8c7d92), 0.8f);
                    }
                }
                if (Own("body", "prince"))
                {
                    // ermine collar
                    float ny = fy + 18.5f * s;
                    p.Begin();
                    if (Band(ny, ny + 6.5f, 0.6f, 3.2f))
                    {
                        p.Paint(Col.Hex(0xfffaf0), line, LW * 0.6f);
                        float l, rr; Spline.Span(poly, ny + 3, out l, out rr);
                        p.Begin();
                        for (int i = 1; i < 5; i++) { float u = i / 5f; p.AddEllipse(Ak.Lerp(l, rr, u), ny + 3.2f + 2.6f * (float)Math.Sin(u * Math.PI), 0.9f, 1.5f); }
                        p.Fill(Ak.Ink);
                    }
                }
                if (Own("skin", "warden"))
                {
                    // hi-vis sash
                    float y0 = chestY - H * 0.2f;
                    p.Begin();
                    if (Band(y0, y0 + 7.5f, 1f, 1.5f)) p.Paint(Ak.Hazard, Col.Hex(0x6b5208), LW * 0.5f);
                    p.Begin();
                    if (Band(y0 + 2.6f, y0 + 4.9f, 1.5f, 1.5f)) p.Fill(Col.Hex(0xe8eef2));
                }
                if (Own("skin", "pigeon"))
                {
                    // the iridescent collar every pigeon is so proud of
                    float y0 = fy + 17 * s;
                    p.Begin(); if (Band(y0, y0 + 5f, 2.6f, 2f)) p.Fill(Col.Hex(0x35c79a, 0.85f));
                    p.Begin(); if (Band(y0 + 4f, y0 + 7.5f, 2.6f, 2f)) p.Fill(Col.Hex(0xb061e8, 0.8f));
                }
                if (Own("skin", "moth"))
                {
                    // a ruff of pale fluff under the chin
                    float y0 = fy + 15 * s, l, rr;
                    if (Spline.Span(poly, y0, out l, out rr))
                    {
                        l += 1; rr -= 1;
                        var z = new List<float>();
                        int n = 6;
                        z.Add(l); z.Add(y0 - 2);
                        for (int i = 0; i <= n * 2; i++) { z.Add(Ak.Lerp(l, rr, i / (n * 2f))); z.Add(y0 + ((i & 1) == 0 ? 3 : 8.5f)); }
                        z.Add(rr); z.Add(y0 - 2);
                        p.PolyPath(true, z.ToArray());
                        p.Paint(Col.Hex(0xf1ead8), line, LW * 0.6f);
                    }
                }
                if (Own("skin", "kevin"))
                {
                    // there is a small galaxy on him. He will tell you about it.
                    var r = R("galaxy");
                    float x, y;
                    p.Begin();
                    for (int i = 0; i < 9; i++)
                    {
                        RandIn(r, 3.5f, out x, out y);
                        if (NearEyes(x, y) || NearMouth(x, y, 8)) continue;
                        if (i < 3) p.AddSparkle(x, y, r.Range(1.8f, 2.8f)); else p.AddCircle(x, y, r.Range(0.5f, 0.9f));
                    }
                    p.Fill(Col.White.A(0.85f));
                }
                if (Own("skin", "custard"))
                {
                    // the skin on top
                    float y0 = top + 3.5f, l, rr;
                    if (Spline.Span(poly, y0 + 4, out l, out rr))
                    {
                        p.Begin(); p.AddBlob(0.5f, l + 2.5f, y0 + 4, Ak.Lerp(l, rr, 0.3f), y0 - 1.5f, Ak.Lerp(l, rr, 0.7f), y0 - 1.5f, rr - 2.5f, y0 + 4, Ak.Lerp(l, rr, 0.75f), y0 + 5.5f, Ak.Lerp(l, rr, 0.5f), y0 + 3.6f, Ak.Lerp(l, rr, 0.25f), y0 + 5.5f);
                        p.Fill(Col.Hsl(g.hue - 14, 0.8f, 0.46f, 0.85f));
                        p.Begin(); p.AddCurve(Ak.Lerp(l, rr, 0.3f), y0 + 1.5f, Ak.Lerp(l, rr, 0.45f), y0 + 0.4f, Ak.Lerp(l, rr, 0.6f), y0 + 1.6f);
                        p.Stroke(line.A(0.4f), 1f);
                    }
                }
                if (Own("skin", "gary"))
                {
                    // perpetually clammy
                    float sw = Ak.Wave(t, 1.2f) * 1.5f;
                    p.Begin(); p.AddDrop(fx - W - 3, fy - 2 + sw, 1.7f, 5f); p.AddDrop(fx + W + 4, fy + 6 - sw, 1.4f, 4.2f); p.AddDrop(fx + W * 0.6f, -lift - H - 3 + sw, 1.3f, 4f);
                    p.Paint(Col.Hex(0xc9f1ff), Col.Hex(0x3b88a8), 0.9f);
                }
                if (Own("brain", "idiot"))
                {
                    // budding: the next one is already on the way
                    float bx = slug ? 18 : shRx + 2.5f, by = slug ? -lift - 25 : shY - H * 0.2f;
                    float wob = Ak.Wave(t, 1.1f) * 1.2f;
                    p.Circle(bx, by + wob, 7.2f, skinC, line, LW * 0.85f);
                    p.Begin(); p.AddCircle(bx - 2.2f, by - 1.4f + wob, 2.6f); p.AddCircle(bx + 2.6f, by - 1 + wob, 2.1f);
                    p.Paint(Col.White, line, 1f);
                    p.Begin(); p.AddCircle(bx - 1.6f, by - 0.9f + wob, 1f); p.AddCircle(bx + 2.2f, by - 1.5f + wob, 0.9f); p.Fill(Ak.Ink);
                    p.CurvePath(bx - 2.5f, by + 2.8f + wob, bx, by + 4.4f + wob, bx + 2.8f, by + 2.6f + wob); p.Stroke(line, 1.1f);
                }
            }

            /// <summary>Things that belong under the mouth and eyes: muzzles, cheeks, wattles.</summary>
            void SigPreFace()
            {
                if (sig.Length == 0) return;
                float s = Fs, fx = Fx, fy = Fy;
                if (Own("mouth", "binfox"))
                {
                    p.Begin(); p.AddBlob(0.5f, fx - 9.5f * s, fy + 9 * s, fx, fy + 4.5f * s, fx + 9.5f * s, fy + 9 * s, fx + 6 * s, fy + 17.5f * s, fx - 6 * s, fy + 17.5f * s);
                    p.Fill(Col.Hex(0xfff6ea));
                }
                if (Own("mouth", "hamster"))
                {
                    p.Begin(); p.AddEllipse(fx - 10.5f * s, fy + 9.5f * s, 8f * s, 6.4f * s); p.AddEllipse(fx + 10.5f * s, fy + 9.5f * s, 8f * s, 6.4f * s);
                    p.Fill(belly);
                    p.Begin();
                    for (int side = -1; side <= 1; side += 2)
                        for (int k = -1; k <= 1; k++) { p.MoveTo(fx + side * 13 * s, fy + (10 + k * 1.2f) * s); p.LineTo(fx + side * 23 * s, fy + (10 + k * 4f) * s); }
                    p.Stroke(line.A(0.55f), 0.9f);
                }
                if (Own("mouth", "chicken"))
                {
                    float sw = Ak.Wave(t, 0.8f) * 0.6f;
                    p.Begin(); p.AddEllipse(fx - 1.9f * s + sw, fy + 20 * s, 2.4f * s, 4.2f * s); p.AddEllipse(fx + 1.9f * s + sw, fy + 20.6f * s, 2.4f * s, 4.4f * s);
                    p.Paint(Ak.Red, Col.Hex(0x6d0f0f), LW * 0.6f);
                }
            }

            void SigFace()
            {
                if (sig.Length == 0) return;
                float s = Fs, fx = Fx, fy = Fy;
                if (Own("eyes", "accountant")) Glasses(Ak.Ink, 8.6f, 0);
                if (Own("eyes", "grandma")) Glasses(Col.Hex(0xb8902a), 6.4f, 3.2f);
                if (Own("eyes", "goose"))
                {
                    // geese are born cross
                    p.Begin();
                    p.MoveTo(fx - 13.5f * s, fy - 9.5f * s); p.LineTo(fx - 3.5f * s, fy - 5.6f * s);
                    p.MoveTo(fx + 13.5f * s, fy - 9.5f * s); p.LineTo(fx + 3.5f * s, fy - 5.6f * s);
                    p.Stroke(line, 2.6f * s);
                }
                if (Own("eyes", "nutter"))
                {
                    // the red scanning eye
                    float pu = 0.7f + 0.3f * (float)Math.Cos(t * 4);
                    p.Circle(fx, fy + 1.5f * s, 7.2f * s, Col.Hex(0xff2d20, 0.9f));
                    p.Circle(fx, fy + 1.5f * s, 3.4f * s, Col.Hex(0xffd0a0).A(pu));
                    p.Begin(); p.MoveTo(fx - 10.5f * s, fy + 1.5f * s); p.LineTo(fx + 10.5f * s, fy + 1.5f * s); p.Stroke(Col.Hex(0xff2d20, 0.55f), 1.2f);
                }
                if (Own("mouth", "barry"))
                {
                    // a nose like a warning light and one continuous eyebrow
                    p.Circle(fx, fy + 6 * s, 3.5f * s, Col.Hex(0xff6a5a), line, LW * 0.6f);
                    p.Begin(); p.AddCircle(fx - 1.1f * s, fy + 4.9f * s, 1f * s); p.Fill(Col.White.A(0.8f));
                    if (eyes == "two") { p.CurvePath(fx - 13.5f * s, fy - 8 * s, fx, fy - 10.6f * s, fx + 13.5f * s, fy - 8 * s); p.Stroke(line, 2.8f * s); }
                }
                if (Own("mouth", "binfox"))
                {
                    p.Begin(); p.AddBlob(0.5f, fx - 2.6f * s, fy + 5.6f * s, fx + 2.6f * s, fy + 5.6f * s, fx, fy + 8.8f * s);
                    p.Fill(Ak.Ink);
                }
                if (Own("mouth", "hamster"))
                {
                    p.Begin(); p.AddRect(fx - 2.3f * s, fy + 13 * s, 2.1f * s, 3.4f * s, 0.5f); p.AddRect(fx + 0.2f * s, fy + 13 * s, 2.1f * s, 3.4f * s, 0.5f);
                    p.Paint(Tooth, line, 0.9f);
                    p.Begin(); p.AddBlob(0.5f, fx - 1.8f * s, fy + 7.2f * s, fx + 1.8f * s, fy + 7.2f * s, fx, fy + 9.6f * s); p.Fill(Ak.Pink.Dark(0.2f));
                }
                if (Own("mouth", "idiot") && smile > 0)
                {
                    // tongue out, drooling slightly
                    float lol = 1f + 0.08f * Ak.Wave(t, 1.3f);
                    p.Begin(); p.AddRect(fx + 1.5f * s, fy + 14.5f * s, 5.4f * s, 8.5f * s * lol, 2.7f * s);
                    p.Paint(Tongue, Col.Hex(0x9b2f4c), LW * 0.6f);
                    p.Begin(); p.MoveTo(fx + 4.2f * s, fy + 15.5f * s); p.LineTo(fx + 4.2f * s, fy + 20 * s); p.Stroke(Col.Hex(0x9b2f4c, 0.6f), 0.9f);
                    p.Begin(); p.AddDrop(fx - 5 * s, fy + 22 * s + Ak.Wave(t, 2f) * 1.5f, 1.2f, 3.6f); p.Fill(Col.Hex(0xc9f1ff));
                }
                if (Own("eyes", "mole"))
                {
                    // nothing to see with, so the nose does everything
                    float tw = Ak.Wave(t, 0.7f) * 0.5f;
                    p.Ellipse(fx, fy - 1.5f * s + tw, 4.6f * s, 3.5f * s, Ak.Pink, Col.Hex(0x8e3c58), LW * 0.7f);
                    p.Begin(); p.AddCircle(fx - 1.5f * s, fy - 2.6f * s + tw, 1.1f * s); p.Fill(Col.White.A(0.8f));
                    p.Begin();
                    for (int side = -1; side <= 1; side += 2)
                        for (int k = -1; k <= 1; k++) { p.MoveTo(fx + side * 6.5f * s, fy + (-1 + k * 1.2f) * s); p.LineTo(fx + side * 16 * s, fy + (-1.5f + k * 4.2f) * s); }
                    p.Stroke(line.A(0.6f), 0.9f);
                }
                if (Own("arms", "intern") && (mood == Idle || mood == Sleepy || mood == Hurt) && !slug)
                {
                    // the coffee run
                    float hx = shRx - 1.5f + 9.5f, hy = shY + (-shY) - 4.5f;
                    p.Begin(); p.AddPoly(hx - 3.4f, hy - 10.5f, hx + 3.4f, hy - 10.5f, hx + 2.5f, hy - 1, hx - 2.5f, hy - 1);
                    p.Paint(Col.White, MLine, 1.1f);
                    p.Begin(); p.AddRect(hx - 3.1f, hy - 7.5f, 6.2f, 3.6f); p.Fill(Col.Hex(0xa9794a));
                    p.Begin(); p.AddRect(hx - 4, hy - 12.2f, 8, 2.2f, 1); p.Fill(MLine);
                }
            }

            void Glasses(Col frame, float r, float drop)
            {
                float s = Fs, fx = Fx, fy = Fy + drop * s;
                if (eyes != "two") return;
                p.Begin();
                p.AddCircle(fx - 7.5f * s, fy, r * s); p.AddCircle(fx + 7.7f * s, fy, r * s);
                p.MoveTo(fx - 7.5f * s + r * s, fy - 1); p.CubicTo(fx - 1, fy - 3.5f * s, fx + 1, fy - 3.5f * s, fx + 7.7f * s - r * s, fy - 1);
                p.Stroke(frame, 1.6f);
                p.Begin(); p.AddEllipseRot(fx - 10.5f * s, fy - 3 * s, 0.9f * s, 2.8f * s, 38); p.AddEllipseRot(fx + 4.7f * s, fy - 3 * s, 0.9f * s, 2.8f * s, 38);
                p.Fill(Col.White.A(0.6f));
            }

            void SigTop()
            {
                if (sig.Length == 0 || !Own("head") || head != "bald") return;
                float tx = TopX, ty = TopY - brainLift;
                switch (sig)
                {
                    case "grandma":
                    {
                        // set and rinsed
                        float hw = HalfAt(TopY + 8) + 1.2f, y = TopY;
                        p.Begin(); p.AddBlob(0.5f, -hw, y + 10, -hw * 0.8f, y + 1.5f, 0, y - 3, hw * 0.8f, y + 1.5f, hw, y + 10, hw * 0.55f, y + 5.5f, 0, y + 7.5f, -hw * 0.55f, y + 5.5f);
                        p.Paint(Col.Hex(0xe3dcef), Col.Hex(0x6c6384), LW * 0.8f);
                        break;
                    }
                    case "gary":
                    {
                        // the comb-over
                        float hw = HalfAt(TopY + 6);
                        p.Begin();
                        p.AddCurve(-hw * 0.7f, ty + 4.5f, 0, ty - 2.2f, hw * 0.75f, ty + 3.5f);
                        p.AddCurve(-hw * 0.6f, ty + 6.5f, 0, ty + 0.6f, hw * 0.6f, ty + 6f);
                        p.AddCurve(-hw * 0.72f, ty + 3, -hw * 0.9f, ty - 2, -hw * 0.5f, ty - 5);
                        p.Stroke(line, 1.3f);
                        break;
                    }
                    case "mole":
                    {
                        // Mole BARON, thank you
                        p.Save(); p.Translate(tx + 2, ty + 2.5f); p.Rotate(9);
                        p.Ellipse(0, 0, 11.5f, 3f, Col.Hex(0x23252c), Ak.Ink, 1.4f);
                        p.Rect(-7, -14.5f, 14, 14.5f, Col.Hex(0x2d3038), Ak.Ink, 1.4f, 1.6f);
                        p.Begin(); p.AddRect(-7, -5.2f, 14, 3.6f); p.Fill(Ak.Stamp);
                        p.Begin(); p.AddEllipseRot(-4, -9.5f, 0.9f, 3.2f, 8); p.Fill(Col.White.A(0.3f));
                        p.Restore();
                        break;
                    }
                    case "leech":
                    {
                        // a nice cup of tea, balanced with great care
                        float st = Ak.Wave(t, 2.2f);
                        p.Save(); p.Translate(tx + 1, ty + 1.5f); p.Scale(0.9f);
                        p.Begin(); p.AddCurve(-2, -13, -4 + st, -17.5f, -1.5f, -21); p.AddCurve(3, -13.5f, 1.5f - st, -18, 4, -22.5f);
                        p.Stroke(Col.White.A(0.7f), 1.4f);
                        p.Begin(); p.AddArc(7.6f, -6.5f, 3.3f, -80, 100); p.Stroke(MLine, 3.6f); p.Stroke(Col.White, 1.6f);
                        p.Ellipse(0, 0, 10.5f, 2.6f, Col.White, MLine, 1.2f);
                        p.Begin(); p.AddPoly(-7.6f, -11.5f, 7.6f, -11.5f, 5.4f, -1, -5.4f, -1);
                        p.Paint(Col.White, MLine, 1.3f);
                        p.Begin(); p.AddRect(-7, -8.6f, 14, 2.2f); p.Fill(Col.Hex(0x4f8fe0));
                        p.Ellipse(0, -11.5f, 7.6f, 1.8f, Col.Hex(0xa9682c), MLine, 1f);
                        p.Restore();
                        break;
                    }
                }
            }

            void WardenCap()
            {
                float tx = TopX, ty = TopY - brainLift, hw = Math.Max(11, HalfAt(TopY + 6));
                Col cap = Col.Hex(0x1f2b3a), capL = Col.Hex(0x33455c);
                p.Save(); p.Translate(tx, ty + 3); p.Rotate(-4);
                p.Begin(); p.AddBlob(0.5f, -hw - 2, 0, -hw - 3.5f, -8, 0, -13.5f, hw + 3.5f, -8, hw + 2, 0);
                p.Paint(cap, Ak.Ink, LW * 0.85f);
                p.Rect(-hw - 1, -3.6f, hw * 2 + 2, 3.8f, Ak.Hazard, Ak.Ink, 1.1f);
                p.Begin(); p.AddBlob(0.5f, -hw - 1, 0.2f, hw + 1, 0.2f, hw + 5, 4.2f, 0, 5.6f, -hw - 5, 4.2f);
                p.Paint(capL, Ak.Ink, LW * 0.8f);
                p.Begin(); p.AddNgon(0, -8, 3.2f, 6); p.Paint(Ak.Gold, Col.Hex(0x7a5310), 0.9f);
                p.Restore();
            }

            void MothAntennae()
            {
                float tx = TopX, ty = TopY - brainLift, sw = Ak.Wave(t, 2.4f) * 2f;
                Col c = Col.Hex(0xf1ead8);
                p.Begin();
                for (int side = -1; side <= 1; side += 2)
                    p.AddTaper(2.2f, 6.2f, 5.5f, tx + side * 4, ty + 4, tx + side * (9 + sw * 0.4f), ty - 9, tx + side * (17 + sw), ty - 15);
                p.Paint(c, line, LW * 0.8f);
                p.Begin();
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 4; i++)
                    {
                        float u = 0.3f + i * 0.2f, x = tx + side * Ak.Lerp(5, 17, u), y = ty + Ak.Lerp(2, -15, u);
                        p.MoveTo(x - side * 2.2f, y - 2.6f); p.LineTo(x + side * 2.2f, y + 2.6f);
                    }
                p.Stroke(line.A(0.5f), 0.9f);
            }
        }
    }
}
