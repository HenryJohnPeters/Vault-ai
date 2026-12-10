using System;

namespace Area69.Art
{
    // =====================================================================================
    //  Brand: the AREA 69 lock-up (hand-cut letterforms: there is no font anywhere in the
    //  art layer), the app icon, faction crests, the rubber stamp and the share-card frames.
    //  The mark is the "69" itself: the bowls of the two digits are a pair of worried eyes,
    //  keeping watch on a saucer that is definitely not there.
    // =====================================================================================

    public static partial class BrandArt
    {
        static readonly Col Ink = Col.Hex(0x12161c), Plate = Col.Hex(0x1f2c33), PlateD = Col.Hex(0x162026);

        static bool Bad(Painter p, float w, float h) { return p == null || !(w > 0) || !(h > 0) || !Ak.Finite(w) || !Ak.Finite(h); }

        // ------------------------------------------------------------------ letterforms

        /// <summary>Adds the outer shape of a glyph in a 100 x 140 cell. Only what the name needs: A R E 6 (9 is a 6 having a lie down).</summary>
        static void GlyphPath(Painter p, char ch)
        {
            switch (ch)
            {
                case 'A': p.AddD("M0 140 L30 0 H70 L100 140 H68 L62 110 H38 L32 140 Z"); break;
                case 'R': p.AddD("M0 0 H58 Q100 0 100 43 Q100 74 74 83 L102 140 H66 L44 88 H31 V140 H0 Z"); break;
                case 'E': p.AddD("M0 0 H94 V28 H31 V55 H82 V82 H31 V112 H94 V140 H0 Z"); break;
                default:
                    p.AddCircle(50, 92, 48);
                    p.AddD("M2 92 C2 38 34 2 84 0 L90 30 C64 32 46 44 40 62 Z");
                    break;
            }
        }

        /// <summary>
        /// One letter. x/top/capH in the caller's units; lw is the outline width in the caller's units.
        /// pass 0 = drop shadow, pass 1 = the letter. look = pupil offset (unit vector-ish) for the digits.
        /// </summary>
        static void Letter(Painter p, char ch, float x, float top, float capH, float rot, Col fill, Col hole, float lw, int pass, float lookX, float lookY, float lid, float gloss = 0f, Col rim = default(Col))
        {
            float k = capH / 140f, l = lw / k;
            bool digit = ch == '6' || ch == '9', flip = ch == '9';
            Col ol = Col.Lerp(fill, Ink, 0.78f);
            p.Save();
            p.Translate(x + 50 * k, top + 70 * k); p.Rotate(rot); p.Scale(k); p.Translate(-50, -70);
            if (flip) { p.Translate(100, 140); p.Rotate(180); lookX = -lookX; lookY = -lookY; }
            float sg = flip ? -1 : 1;
            p.Begin(); GlyphPath(p, ch);
            if (pass == 0) { p.Stroke(Col.Hex(0x06090c, 0.55f), 2 * l); p.Fill(Col.Hex(0x06090c, 0.55f)); p.Restore(); return; }
            p.Stroke(ol, 2 * l); p.Fill(fill.Dark(0.26f));
            // the face of the letter sits up and to the left of its own shadow side
            p.Save(); p.Translate(-3.2f * sg, -4.2f * sg); p.Begin(); GlyphPath(p, ch); p.Fill(fill);
            // enamel catching the light along its top-left edges, and the beam's light on the side that faces it
            if (gloss > 0) { p.Begin(); GlossPath(p, ch, flip); p.Stroke(Col.White.A(0.46f * gloss), 6.5f, true); }
            if (rim.a > 0 && digit) { p.Begin(); p.AddArc(50, 92, 42, flip ? -30 : -52, flip ? 36 : 28); p.Stroke(rim, 5f, true); }
            p.Restore();
            if (ch == 'A') { p.D("M43 84 L50 46 L57 84 Z"); p.Paint(hole, ol, l); }
            else if (ch == 'R') { p.D("M31 26 H54 Q69 26 69 44 Q69 62 54 62 H31 Z"); p.Paint(hole, ol, l); }
            else if (digit)
            {
                p.Circle(50, 92, 25, Col.White, ol, l);
                float px = 50 + lookX * 10, py = 92 + lookY * 10;
                p.Circle(px, py, 12.5f, Ink);
                p.Circle(px - 4.4f * sg, py - 4.4f * sg, 4, Col.White);
                if (lid > 0.01f)
                {
                    // a heavy lid: the digit is not paid enough for this
                    float d = -25 + Ak.Clamp01(lid) * 31;
                    float a = (float)(Math.Asin(Ak.Clamp(d / 25f, -1, 1)) * 180 / Math.PI);
                    p.Begin();
                    if (!flip) p.AddArc(50, 92, 25, 180 - a, 360 + a); else p.AddArc(50, 92, 25, -a, 180 + a);
                    p.Close(); p.Paint(fill.Dark(0.12f), ol, l);
                }
            }
            p.Restore();
        }

        /// <summary>The lit edges of a glyph, a few units inside its outline (light comes from the top left).</summary>
        static void GlossPath(Painter p, char ch, bool flip)
        {
            switch (ch)
            {
                case 'A': p.MoveTo(10, 124); p.LineTo(34, 9); p.LineTo(62, 9); break;
                case 'R': p.MoveTo(8, 126); p.LineTo(8, 8); p.LineTo(56, 8); break;
                case 'E': p.MoveTo(8, 126); p.LineTo(8, 8); p.LineTo(88, 8); break;
                default:
                    if (!flip) { p.MoveTo(10, 98); p.CubicTo(10, 48, 38, 12, 76, 8); }   // down the back of the 6
                    else p.AddArc(50, 92, 39, 36, 100);                                  // over the crown of the 9 (it is upside down)
                    break;
            }
        }

        static void Stripes(Painter p, float x, float y, float w, float h, Col a, Col b, float step)
        {
            p.Rect(x, y, w, h, a);
            p.Begin();
            for (float sx = x; sx + step * 0.5f + h <= x + w + 0.01f; sx += step) p.AddPoly(sx, y + h, sx + step * 0.5f, y + h, sx + step * 0.5f + h, y, sx + h, y);
            p.Fill(b);
        }

        /// <summary>The saucer. Origin at the centre of the hull; rx is the half-width.</summary>
        static void Saucer(Painter p, float cx, float cy, float rx, float tilt, float t)
        {
            float ry = rx * 0.24f, lw = Math.Max(rx * 0.06f, 0.6f);
            p.Save(); p.Translate(cx, cy); p.Rotate(tilt);
            p.Begin(); p.AddSector(0, -ry * 0.5f, rx * 0.44f, 180, 360); p.Paint(Col.Hex(0xb6ff8a), Ink, lw);
            // the pilot, who has also lost the map
            p.Begin(); p.AddSector(0, -ry * 0.5f, rx * 0.22f, 180, 360); p.Fill(Col.Hex(0x2f7d4f));
            p.Begin(); p.AddCircle(-rx * 0.08f, -ry * 0.5f - rx * 0.1f, rx * 0.05f); p.AddCircle(rx * 0.08f, -ry * 0.5f - rx * 0.1f, rx * 0.05f); p.Fill(Col.White);
            p.Begin(); p.AddArc(0, -ry * 0.5f, rx * 0.33f, 200, 250); p.Stroke(Col.White.A(0.8f), lw * 0.7f);
            p.Ellipse(0, 0, rx, ry, Col.Hex(0x8c99a3), Ink, lw);
            // the hull's underside, in its own shadow
            p.Save(); p.Scale(1, ry / rx); p.Begin(); p.AddSector(0, 0, rx * 0.96f, 12, 168); p.Fill(Col.Hex(0x1a2630, 0.34f)); p.Restore();
            p.Ellipse(0, -ry * 0.28f, rx * 0.88f, ry * 0.56f, Col.Hex(0xcfd8dd));
            p.Ellipse(-rx * 0.18f, -ry * 0.4f, rx * 0.5f, ry * 0.16f, Col.White.A(0.55f));
            int on = (int)Math.Floor(t * 3);
            for (int i = -2; i <= 2; i++) p.Circle(i * rx * 0.36f, ry * 0.34f - Math.Abs(i) * ry * 0.12f, rx * 0.075f, ((i + on) % 2 == 0) ? Ak.Hazard : Col.Hex(0xff8a3d), Ink, lw * 0.5f);
            // a glint on each lamp
            p.Begin();
            for (int i = -2; i <= 2; i++) p.AddCircle(i * rx * 0.36f - rx * 0.025f, ry * 0.34f - Math.Abs(i) * ry * 0.12f - rx * 0.025f, rx * 0.028f);
            p.Fill(Col.White.A(0.85f));
            p.Restore();
        }

        // ------------------------------------------------------------------ logo

        internal static void LogoImpl(Painter p, float w, float h, float t)
        {
            if (Bad(p, w, h)) return;
            t = Ak.Safe(t, 0);
            float s = Math.Min(w / 640f, h / 300f);
            p.Save(); p.Translate((w - 640 * s) * 0.5f, (h - 300 * s) * 0.5f); p.Scale(s);

            // the sign: enamel plate, one corner lower than the other three
            p.Begin(); p.AddRoundPoly(22, 16, 22, 626, 14, 622, 288, 12, 284); p.Fill(Col.Hex(0x06090c, 0.45f));
            p.Begin(); p.AddRoundPoly(22, 12, 14, 622, 6, 618, 280, 8, 276); p.Stroke(Ink, 15); p.Stroke(Ak.Hazard, 8); p.Fill(Plate);
            p.Begin(); p.AddRoundPoly(14, 26, 27, 608, 20, 605, 226, 24, 224); p.Fill(PlateD);
            // light falls on the sign from above; the recess is darker at its edges
            p.Glow(320, 80, 290, 100, Col.Hex(0x3d6670, 0.3f), 6, 1.6f);
            p.Begin(); p.AddPoly(40, 26, 210, 24, 150, 226, 40, 224); p.Fill(Col.White.A(0.028f));
            // stars, and things that are not stars
            p.Begin(); float[] st = { 60, 52, 2.2f, 326, 44, 1.8f, 372, 86, 2.4f, 96, 96, 1.6f, 590, 44, 2, 342, 152, 1.6f, 44, 150, 1.8f };
            for (int i = 0; i < st.Length; i += 3) p.AddCircle(st[i], st[i + 1], st[i + 2]);
            p.Fill(Col.Hex(0xe8fff0, 0.7f));
            p.Begin(); p.AddSparkle(352, 56, 8); p.Fill(Ak.Glow.A(0.9f));

            // saucer and its beam
            float sx = 196 + 54 * Ak.Wave(t, 7f), sy = 70 + 3 * Ak.Wave(t, 2.2f);
            p.Beams(new[] { sx }, sy + 8, 226, 22, 96, Ak.Glow.A(0.27f), 4, 1.2f);
            p.Glow(sx, 228, 120, 18, Ak.Glow.A(0.3f), 3, 1.3f);

            // hazard strip
            Stripes(p, 26, 236, 588, 26, Ak.Hazard, Ak.HazardDark, 34);
            p.Begin(); p.AddRect(26, 236, 588, 26); p.Stroke(Ink, 3.4f);

            // the name
            string word = "AREA";
            float[] rot = { -3.5f, 2.5f, -2f, 3f }, dy = { 2, -5, 3, -2 };
            float x0 = 40, cap = 102, adv = 82;
            float e69 = 140, x69 = 388, top69 = 84;
            float lx6 = sx - (x69 + 50), ly6 = sy - (top69 + 92), d6 = (float)Math.Sqrt(lx6 * lx6 + ly6 * ly6) + 0.001f;
            float lx9 = sx - (x69 + 162), ly9 = sy - (top69 + 48), d9 = (float)Math.Sqrt(lx9 * lx9 + ly9 * ly9) + 0.001f;
            bool blink = t > 0 && (t % 4.3f) > 4.12f;
            for (int pass = 0; pass < 2; pass++)
            {
                p.Save(); if (pass == 0) p.Translate(7, 8);
                for (int i = 0; i < word.Length; i++) Letter(p, word[i], x0 + i * adv, 226 - cap + dy[i] - 6, cap, rot[i], Ak.Paper, PlateD, 5f, pass, 0, 0, 0, 0.8f);
                Letter(p, '6', x69, top69, e69, -4f, Ak.Hazard, PlateD, 5.4f, pass, lx6 / d6, ly6 / d6, blink ? 1 : 0, 1f);
                Letter(p, '9', x69 + 112, top69 + 2, e69, 4f, Ak.Hazard, PlateD, 5.4f, pass, lx9 / d9, ly9 / d9, blink ? 1 : 0.42f, 1f);
                p.Restore();
            }
            Saucer(p, sx, sy, 58, -7 + 3 * Ak.Wave(t, 3.1f), t);

            // bolts
            p.Begin(); p.AddCircle(30, 30, 5); p.AddCircle(606, 24, 5); p.AddCircle(602, 268, 5); p.AddCircle(28, 264, 5); p.Paint(Ak.Steel, Ink, 2f);
            p.Begin(); p.AddLines(27, 27, 33, 33); p.AddLines(603, 21, 609, 27); p.AddLines(599, 271, 605, 265); p.AddLines(25, 267, 31, 261); p.Stroke(Ink, 1.6f);
            p.Restore();
        }

        // ------------------------------------------------------------------ app icon

        static readonly Col IconDeep = Col.Hex(0x05111a), IconMid = Col.Hex(0x0e2f38), IconCore = Col.Hex(0x1f6b63);

        /// <summary>
        /// The launcher icon, whole (layer 0) or as Android adaptive layers: 1 = background, 2 = foreground. Adaptive
        /// layers are 108 units square; the launcher shows the middle 72 and only the middle 66 circle is safe from
        /// every mask, so the night bleeds out to the edges and the mark is drawn a little smaller.
        /// </summary>
        internal static void AppIconImpl(Painter p, float w, float h, int layer = 0)
        {
            if (Bad(p, w, h)) return;
            float s = Math.Min(w, h) / 100f;
            p.Save(); p.Translate((w - 100 * s) * 0.5f, (h - 100 * s) * 0.5f); p.Scale(s);
            IconBackground(p);
            IconMark(p, false);
            p.Restore();
        }

        /// <summary>
        /// One layer of the Android adaptive icon, in a square w x h (export at 432 for xxxhdpi).
        /// layer: "background" (full bleed) | "foreground" (transparent, the mark inside the 66% safe circle) |
        /// "monochrome" (white line art on transparent, for themed icons on Android 13+).
        /// </summary>
        public static void DrawIconLayer(Painter p, float w, float h, string layer)
        {
            if (Bad(p, w, h)) return;
            float s = Math.Min(w, h) / 100f;
            p.Save(); p.Translate((w - 100 * s) * 0.5f, (h - 100 * s) * 0.5f); p.Scale(s);
            switch (layer ?? "")
            {
                case "background": IconBackground(p); break;
                case "monochrome":
                    p.Translate(50, 52); p.Scale(0.74f); p.Translate(-50, -52);
                    IconMark(p, true);
                    break;
                default:
                    // the safe zone is a circle 66% of the canvas: the mark is drawn for a 72-unit circle, so 0.8 fits
                    p.Translate(50, 52); p.Scale(0.8f); p.Translate(-50, -52);
                    IconMark(p, false);
                    break;
            }
            p.Restore();
        }

        static readonly Col IconNight = Col.Hex(0x0c2228), IconGreen = Col.Hex(0x8fe05f), IconGreenD = Col.Hex(0x4f9e3a), IconLine = Col.Hex(0x0f2614);

        /// <summary>Deep bunker teal with a pool of tractor-beam light falling on the hatch.</summary>
        static void IconBackground(Painter p)
        {
            p.Rect(0, 0, 100, 100, IconNight);
            // a soft pool of light: stacked discs (there are no gradients in the art layer), cut to the square
            float[] rr = { 74, 62, 51, 41, 32 };
            Col[] cc = { Col.Hex(0x12323a), Col.Hex(0x174048), Col.Hex(0x1c4d55), Col.Hex(0x225a60), Col.Hex(0x28666a) };
            for (int i = 0; i < rr.Length; i++) { BoxedDisc(p, 50, 46, rr[i]); p.Fill(cc[i]); }
            // the beam, from somewhere above that is definitely not a saucer
            p.Begin(); p.AddPoly(36, 0, 64, 0, 90, 80, 10, 80); p.Fill(Ak.Glow.A(0.11f));
            p.Begin(); p.AddPoly(43, 0, 57, 0, 74, 80, 26, 80); p.Fill(Ak.Glow.A(0.12f));
            p.Begin(); float[] st = { 14, 16, 1.1f, 86, 22, 1.3f, 79, 9, 0.8f, 22, 34, 0.8f, 90, 46, 0.9f, 10, 58, 0.8f };
            for (int i = 0; i < st.Length; i += 3) p.AddCircle(st[i], st[i + 1], st[i + 2]);
            p.Fill(Col.Hex(0xe8fff0, 0.75f));
        }

        /// <summary>
        /// A disc intersected with the 100 x 100 icon square. The art layer has no clipping, and a disc centred
        /// inside a box is cut exactly by clamping its outline to the box.
        /// </summary>
        static void BoxedDisc(Painter p, float cx, float cy, float r)
        {
            const int n = 72;
            p.Begin();
            for (int i = 0; i < n; i++)
            {
                double a = i * 2 * Math.PI / n;
                float x = Ak.Clamp(cx + r * (float)Math.Cos(a), 0, 100), y = Ak.Clamp(cy + r * (float)Math.Sin(a), 0, 100);
                if (i == 0) p.MoveTo(x, y); else p.LineTo(x, y);
            }
            p.Close();
        }

        // the hatch: an ellipse ring, rim between the outer and inner ellipse
        const float HcX = 50, HcY = 76, HoX = 35, HoY = 11.5f, HiX = 27.5f, HiY = 7.6f;

        static void RingPath(Painter p, float a0, float a1)
        {
            int n = 24;
            p.Begin();
            for (int i = 0; i <= n; i++)
            {
                double a = (a0 + (a1 - a0) * i / n) * Math.PI / 180;
                float x = HcX + HoX * (float)Math.Cos(a), y = HcY + HoY * (float)Math.Sin(a);
                if (i == 0) p.MoveTo(x, y); else p.LineTo(x, y);
            }
            for (int i = n; i >= 0; i--)
            {
                double a = (a0 + (a1 - a0) * i / n) * Math.PI / 180;
                p.LineTo(HcX + HiX * (float)Math.Cos(a), HcY - 0.6f + HiY * (float)Math.Sin(a));
            }
            p.Close();
        }

        static void EllipseArc(Painter p, float cx, float cy, float rx, float ry, float a0, float a1)
        {
            int n = 24;
            p.Begin();
            for (int i = 0; i <= n; i++)
            {
                double a = (a0 + (a1 - a0) * i / n) * Math.PI / 180;
                float x = cx + rx * (float)Math.Cos(a), y = cy + ry * (float)Math.Sin(a);
                if (i == 0) p.MoveTo(x, y); else p.LineTo(x, y);
            }
        }

        static void RingStripes(Painter p, float a0, float a1)
        {
            p.Begin();
            for (float a = a0 + 6; a < a1 - 4; a += 30)
            {
                double b0 = a * Math.PI / 180, b1 = (a + 13) * Math.PI / 180, k0 = (a + 7) * Math.PI / 180, k1 = (a + 20) * Math.PI / 180;
                p.AddPoly(HcX + HoX * (float)Math.Cos(b0), HcY + HoY * (float)Math.Sin(b0), HcX + HoX * (float)Math.Cos(b1), HcY + HoY * (float)Math.Sin(b1),
                    HcX + HiX * (float)Math.Cos(k1), HcY - 0.6f + HiY * (float)Math.Sin(k1), HcX + HiX * (float)Math.Cos(k0), HcY - 0.6f + HiY * (float)Math.Sin(k0));
            }
            p.Fill(Ak.HazardDark);
        }

        /// <summary>The head of the alien: one rounded dome, wider at the jaw.</summary>
        static void HeadPath(Painter p)
        {
            p.Begin();
            // the jaw runs on behind the front of the rim: the head is climbing out, not sitting on the floor
            p.MoveTo(28, 84); p.CubicTo(25.5f, 62, 27, 44, 36, 35); p.CubicTo(41, 30, 46, 28.5f, 50, 28.5f);
            p.CubicTo(54, 28.5f, 59, 30, 64, 35); p.CubicTo(73, 44, 74.5f, 62, 72, 84); p.Close();
        }

        /// <summary>
        /// The mark: a worried alien peeking out of a hazard-ringed bunker hatch. The right eye has the logo's heavy
        /// lid (the "9" is not paid enough either). mono = white line art for themed icons.
        /// </summary>
        static void IconMark(Painter p, bool mono)
        {
            Col W = Col.White;
            if (mono)
            {
                const float L = 4.2f;
                p.Begin(); p.AddEllipse(HcX, HcY, HoX, HoY); p.Stroke(W, L);
                HeadPath(p); p.Stroke(W, L);
                p.Circle(39.5f, 52, 10.5f, Col.Clear, W, L * 0.85f); p.Circle(41.2f, 50, 4.6f, W);
                p.Circle(61, 51, 11.5f, Col.Clear, W, L * 0.85f); p.Circle(62.6f, 50.5f, 4.8f, W);
                p.Begin(); p.MoveTo(49.5f, 29); p.LineTo(54.5f, 15.5f); p.Stroke(W, L * 0.8f);
                p.Circle(55.2f, 13.6f, 4.2f, W);
                p.Begin(); p.MoveTo(42, 66); p.QuadTo(42, 66, 50, 70, 58, 66); p.Stroke(W, L * 0.75f);
                return;
            }
            // shadow the hatch casts on the bunker floor
            p.Ellipse(HcX, HcY + 5, HoX + 4, HoY + 3, Col.Hex(0x020507, 0.45f));
            // back of the rim, and the dark inside of the hatch
            RingPath(p, 180, 360); p.Paint(Ak.Hazard.Dark(0.12f), Ak.Ink, 2.2f);
            RingStripes(p, 180, 360);
            p.Ellipse(HcX, HcY - 0.6f, HiX, HiY, Col.Hex(0x05080a));
            p.Ellipse(HcX, HcY + 2.2f, HiX - 4, HiY - 3.4f, Ak.Glow.A(0.16f));
            // antenna behind the head, with a lamp that has opinions
            p.Begin(); p.MoveTo(49.5f, 30); p.LineTo(54.5f, 15.5f); p.Stroke(IconLine, 3.4f); p.Stroke(IconGreenD, 1.6f);
            p.Circle(55.2f, 13.6f, 7.5f, Ak.Hazard.A(0.22f));
            p.Circle(55.2f, 13.6f, 4.2f, Ak.Hazard, IconLine, 1.6f);
            p.Circle(54, 12.4f, 1.3f, Col.White.A(0.85f));
            // the head
            HeadPath(p); p.Paint(IconGreen, IconLine, 2.6f);
            // form shadow down the right side, light on the crown
            p.Begin(); p.MoveTo(64, 35); p.CubicTo(73, 44, 74.5f, 62, 72, 84); p.LineTo(63, 84); p.CubicTo(67, 62, 67, 46, 60, 33.5f); p.Close(); p.Fill(IconGreenD.A(0.55f));
            p.Begin(); p.AddEllipseRot(39, 37, 7, 3.2f, -32); p.Fill(Col.White.A(0.35f));
            // eyes: the left one worried, the right one under a heavy lid
            p.Circle(39.5f, 52, 10.5f, Col.White, IconLine, 2.2f);
            p.Circle(41.2f, 49.6f, 5f, Ak.Ink); p.Circle(39.6f, 48, 1.8f, Col.White);
            p.Circle(61, 51, 11.5f, Col.White, IconLine, 2.2f);
            p.Circle(62.6f, 50.4f, 5.3f, Ak.Ink); p.Circle(61, 48.8f, 1.9f, Col.White);
            p.Begin(); p.AddArc(61, 51, 11.5f, 196, 344); p.Close(); p.Paint(IconGreen.Dark(0.1f), IconLine, 2.2f);
            // brows: one up, one flat. Concern, rationed.
            p.Begin(); p.MoveTo(31.5f, 38.5f); p.QuadTo(31.5f, 38.5f, 38, 35, 45, 38); p.Stroke(IconLine, 2.4f);
            // a nervous grin with one tooth
            p.Begin(); p.MoveTo(42.5f, 65.5f); p.CubicTo(46, 69.5f, 54, 69.5f, 57.5f, 65); p.Stroke(IconLine, 2.2f);
            p.Begin(); p.AddRect(48.6f, 66.6f, 3.4f, 3, 0.6f); p.Paint(Col.White, IconLine, 1f);
            // front of the rim over the head, and the fingers gripping it
            RingPath(p, 0, 180); p.Paint(Ak.Hazard, Ak.Ink, 2.2f);
            RingStripes(p, 0, 180);
            // outline and a glint along the front half only (the back half is behind the head)
            EllipseArc(p, HcX, HcY, HoX, HoY, 0, 180); p.Stroke(Ak.Ink, 2.2f);
            EllipseArc(p, HcX, HcY + 0.4f, HoX - 2.2f, HoY - 1.6f, 28, 152); p.Stroke(Col.White.A(0.35f), 1.1f);
            for (int side = -1; side <= 1; side += 2)
            {
                float fx = 50 + side * 21, fy = 85.4f;
                p.Begin(); for (int k = -1; k <= 1; k++) p.AddEllipse(fx + k * 3.6f, fy - Math.Abs(k) * 0.6f, 2.2f, 3); p.Paint(IconGreen, IconLine, 1.4f);
            }
        }

        // ------------------------------------------------------------------ factions

        internal static void FactionImpl(Painter p, float w, float h, string factionId)
        {
            if (Bad(p, w, h)) return;
            float s = Math.Min(w, h) / 100f;
            const float LW = 3f;
            p.Save(); p.Translate((w - 100 * s) * 0.5f, (h - 100 * s) * 0.5f); p.Scale(s);
            switch (factionId ?? "")
            {
                case "ai":
                    {
                        // OPTIMA: one lens, no doubts
                        Col k = Col.Hex(0xff5252), ol = Col.Lerp(k, Ink, 0.75f), dk = Col.Hex(0x1c1216);
                        p.Begin(); p.AddNgon(50, 50, 46, 6); p.Paint(k, ol, LW);
                        p.Begin(); p.AddNgon(50, 50, 36, 6); p.Paint(dk, ol, 2f);
                        p.Begin(); p.AddLines(50, 14, 50, 28); p.AddLines(19, 68, 31, 61); p.AddLines(81, 68, 69, 61); p.AddLines(26, 38, 34, 42); p.AddLines(74, 38, 66, 42); p.Stroke(k.A(0.75f), 2.4f);
                        p.Begin(); p.AddCircle(50, 29, 2.6f); p.AddCircle(32, 60, 2.6f); p.AddCircle(68, 60, 2.6f); p.Fill(k);
                        p.Circle(50, 50, 20, k.A(0.22f));
                        p.Circle(50, 50, 14.5f, Col.Hex(0xfff0ea), ol, 2.4f);
                        p.Circle(50, 50, 9.5f, k); p.Circle(50, 50, 4.4f, dk); p.Circle(46.4f, 46.4f, 2.2f, Col.White);
                        // the brow: permanently unimpressed
                        p.Begin(); p.AddPoly(33, 33.5f, 67, 36.5f, 67, 43, 33, 40); p.Fill(dk);
                        break;
                    }
                case "aliens":
                    {
                        // The Vrell Concordat: a ringed world that is looking at you
                        Col k = Col.Hex(0xb388ff), ol = Col.Lerp(k, Ink, 0.75f), dk = Col.Hex(0x1d1233);
                        p.Circle(50, 50, 45, k, ol, LW);
                        p.Circle(50, 50, 36.5f, dk, ol, 2f);
                        p.Begin(); p.AddCircle(26, 34, 1.4f); p.AddCircle(74, 70, 1.6f); p.AddCircle(70, 28, 1.1f); p.AddCircle(30, 72, 1.1f); p.Fill(Col.White);
                        p.Begin(); p.AddSparkle(75, 33, 5); p.Fill(Ak.Glow);
                        // back of the ring, the world, front of the ring
                        p.Save(); p.Translate(50, 51); p.Rotate(-18);
                        p.Begin(); p.MoveTo(-31, 0); p.CubicTo(-31, -9, 31, -9, 31, 0); p.Stroke(ol, 6.4f); p.Stroke(Col.Hex(0xe8d8ff), 3f);
                        p.Restore();
                        p.Circle(50, 51, 18, Col.Hex(0xc8a8ff), ol, 2.4f);
                        p.Begin(); p.AddSector(50, 51, 18, 20, 160); p.Fill(Col.Hex(0x9a70e8));
                        p.Circle(50, 49, 9.5f, Col.White, ol, 1.8f); p.Circle(51.5f, 49, 4.6f, dk); p.Circle(49.8f, 47.2f, 1.6f, Col.White);
                        p.Save(); p.Translate(50, 51); p.Rotate(-18);
                        p.Begin(); p.MoveTo(-31, 0); p.CubicTo(-31, 10, 31, 10, 31, 0); p.Stroke(ol, 6.4f); p.Stroke(Col.Hex(0xe8d8ff), 3f);
                        p.Restore();
                        break;
                    }
                case "humans":
                    {
                        // The Remnant: tin hat, stiff upper lip
                        Col k = Col.Hex(0xffd54f), ol = Col.Lerp(k, Ink, 0.75f), dk = Col.Hex(0x1e2c3a);
                        p.D("M10 12 H90 V50 Q90 82 50 95 Q10 82 10 50 Z"); p.Paint(k, ol, LW);
                        p.D("M18.5 20 H81.5 V50 Q81.5 75 50 86 Q18.5 75 18.5 50 Z"); p.Paint(dk, ol, 2f);
                        // helmet
                        p.Begin(); p.AddSector(50, 46, 20, 180, 360); p.Paint(k, ol, 2.4f);
                        p.Begin(); p.AddArc(50, 46, 14, 205, 250); p.Stroke(Col.White.A(0.8f), 2.2f);
                        p.Begin(); p.AddRoundPoly(3, 23, 44, 77, 44, 80, 51, 20, 51); p.Paint(k.Dark(0.12f), ol, 2.4f);
                        // moustache
                        p.Begin();
                        p.MoveTo(50, 62); p.CubicTo(44, 56, 34, 60, 30, 68); p.CubicTo(27, 73, 31, 76, 33, 72); p.CubicTo(38, 74, 47, 72, 50, 66);
                        p.CubicTo(53, 72, 62, 74, 67, 72); p.CubicTo(69, 76, 73, 73, 70, 68); p.CubicTo(66, 60, 56, 56, 50, 62); p.Close();
                        p.Paint(Col.Hex(0xf5efe0), ol, 2f);
                        break;
                    }
                case "wild":
                    {
                        // nobody's: claws, mostly
                        Col k = Col.Hex(0x9be564), ol = Col.Lerp(k, Ink, 0.75f), dk = Col.Hex(0x16261a);
                        p.Begin(); p.AddStar(50, 50, 47, 39, 11, -90); p.Paint(k, ol, LW);
                        p.Circle(50, 50, 32, dk, ol, 2f);
                        p.Begin(); p.AddBlob(0.5f, 36, 66, 40, 55, 50, 51, 60, 55, 64, 66, 57, 72, 50, 69, 43, 72); p.AddEllipseRot(33, 46, 5, 7, -24); p.AddEllipse(44, 37, 5, 7.4f); p.AddEllipse(56, 37, 5, 7.4f); p.AddEllipseRot(67, 46, 5, 7, 24); p.Fill(k);
                        p.Begin(); p.AddPoly(29, 38, 31, 30, 34, 38); p.AddPoly(42, 28.6f, 44, 20.6f, 46.6f, 28.6f); p.AddPoly(54, 28.6f, 56, 20.6f, 58.6f, 28.6f); p.AddPoly(66, 38, 69, 30, 71, 38); p.Fill(Col.Hex(0xf5efe0));
                        break;
                    }
                default:
                    {
                        Col k = Ak.Steel, ol = Col.Lerp(k, Ink, 0.75f);
                        p.Circle(50, 50, 44, k, ol, LW); p.Circle(50, 50, 35, Col.Hex(0x232b33), ol, 2f);
                        p.D("M40 42 Q40 30 50 30 Q61 30 61 40 Q61 47 54 51 Q50 53 50 60"); p.Stroke(k, 6f);
                        p.Circle(50, 70, 3.6f, k);
                        break;
                    }
            }
            p.Restore();
        }

        // ------------------------------------------------------------------ stamp

        static float[] RoundRectPts(float x, float y, float w, float h, float r, int perCorner, int perSide)
        {
            r = Math.Min(r, Math.Min(w, h) * 0.5f);
            var o = new System.Collections.Generic.List<float>();
            float[] cx = { x + w - r, x + w - r, x + r, x + r }, cy = { y + r, y + h - r, y + h - r, y + r };
            for (int c = 0; c < 4; c++)
            {
                for (int i = 0; i <= perCorner; i++)
                {
                    float a = -90 + c * 90 + 90f * i / perCorner;
                    o.Add(cx[c] + r * Ak.Cos(a)); o.Add(cy[c] + r * Ak.Sin(a));
                }
                int n = c;
                int m = (c + 1) % 4;
                float ax = o[o.Count - 2], ay = o[o.Count - 1];
                float a2 = -90 + m * 90;
                float bx = cx[m] + r * Ak.Cos(a2), by = cy[m] + r * Ak.Sin(a2);
                for (int i = 1; i < perSide; i++) { o.Add(Ak.Lerp(ax, bx, (float)i / perSide)); o.Add(Ak.Lerp(ay, by, (float)i / perSide)); }
                if (n == 3) { o.Add(bx); o.Add(by); }
            }
            return o.ToArray();
        }

        /// <summary>Strokes a closed outline as an under-inked stamp would: in runs, with the odd skip.</summary>
        static void Patchy(Painter p, float[] pts, Rng r, int minRun, int maxRun)
        {
            int n = pts.Length / 2, i = 0;
            p.Begin();
            while (i < n - 1)
            {
                int run = r.Range(minRun, maxRun);
                p.MoveTo(pts[i * 2], pts[i * 2 + 1]);
                int end = Math.Min(n - 1, i + run);
                for (int j = i + 1; j <= end; j++) p.LineTo(pts[j * 2], pts[j * 2 + 1]);
                i = end + 1;
            }
        }

        internal static void StampImpl(Painter p, float w, float h, Col ink)
        {
            if (Bad(p, w, h)) return;
            float u = Math.Min(w, h) / 100f;
            const float tilt = -3f;
            float padX = w * 0.045f + 3 * u, padY = h * 0.05f + 3 * u + w * 0.5f * Ak.Sin(3f);
            float fw = w - padX * 2, fh = h - padY * 2;
            if (fw <= 0 || fh <= 0) { p.Rect(w * 0.1f, h * 0.1f, w * 0.8f, h * 0.8f, ink.A(0.5f)); return; }
            var r = new Rng(0x57a3bu);
            Col k = ink.A(ink.a * 0.88f);
            p.Save(); p.Translate(w * 0.5f, h * 0.5f); p.Rotate(tilt); p.Translate(-fw * 0.5f, -fh * 0.5f);
            // a ghost of the first, lighter, attempt
            p.Begin(); p.AddRect(2.4f * u, 2 * u, fw, fh, 9 * u); p.Stroke(ink.A(ink.a * 0.14f), 5 * u);
            Patchy(p, RoundRectPts(0, 0, fw, fh, 9 * u, 6, 14), r, 9, 26); p.Stroke(k, 6 * u, false);
            Patchy(p, RoundRectPts(8 * u, 8 * u, fw - 16 * u, fh - 16 * u, 4 * u, 4, 12), r, 7, 18); p.Stroke(k, 1.8f * u, false);
            // stars at either end, rules top and bottom: the word goes between
            float sr = Math.Min(fh * 0.13f, fw * 0.045f), sxl = 8 * u + sr * 1.9f;
            p.Begin(); p.AddStar(sxl, fh * 0.5f, sr, sr * 0.45f, 5); p.AddStar(fw - sxl, fh * 0.5f, sr, sr * 0.45f, 5); p.Fill(k);
            p.Begin();
            float rx0 = fw * 0.22f, rx1 = fw * 0.78f;
            p.MoveTo(rx0, 15 * u); p.LineTo(rx0 + (rx1 - rx0) * 0.44f, 15 * u); p.MoveTo(rx0 + (rx1 - rx0) * 0.5f, 15 * u); p.LineTo(rx1, 15 * u);
            p.MoveTo(rx0, fh - 15 * u); p.LineTo(rx0 + (rx1 - rx0) * 0.7f, fh - 15 * u); p.MoveTo(rx0 + (rx1 - rx0) * 0.76f, fh - 15 * u); p.LineTo(rx1, fh - 15 * u);
            p.Stroke(k, 2.2f * u, false);
            // ink where ink should not be
            p.Begin();
            for (int i = 0; i < 7; i++)
            {
                bool top = r.Chance(0.5f);
                p.AddCircle(r.Range(fw * 0.06f, fw * 0.94f), top ? r.Range(-1.5f, 3f) * u : fh - r.Range(-1.5f, 3f) * u, r.Range(0.5f, 1.3f) * u);
            }
            p.Fill(k);
            p.Restore();
        }

        // ------------------------------------------------------------------ share-card frames

        internal static void CardFrameImpl(Painter p, float w, float h, string style)
        {
            if (Bad(p, w, h)) return;
            bool gold = style == "gold";
            float u = Math.Min(w, h) / 630f;
            Col paper = gold ? Col.Hex(0x17130a) : Col.Hex(0xe9d7a8);
            Col edge = gold ? Col.Hex(0xe8c36a) : Col.Hex(0xb39b63);
            Col back = gold ? Col.Hex(0x0c0a05) : Col.Hex(0xc9b077);
            Col mark = gold ? Col.Hex(0xe8c36a) : Col.Hex(0x7a5a2c);
            p.Rect(0, 0, w, h, back);
            if (gold)
            {
                // foil rays
                p.Begin(); for (int i = 0; i < 12; i++) p.AddSector(w * 0.5f, h * 0.5f, Math.Min(w, h) * 0.62f, i * 30, i * 30 + 12); p.Fill(edge.A(0.085f));
            }
            // folder tab and sheet
            float tabW = Math.Min(300 * u, w * 0.42f);
            p.Begin(); p.AddRoundPoly(8 * u, 36 * u, 62 * u, 46 * u, 14 * u, 26 * u + tabW, 14 * u, 36 * u + tabW, 62 * u); p.Paint(paper, edge, 3 * u);
            p.Rect(18 * u, 46 * u, w - 36 * u, h - 64 * u, paper, edge, 3 * u, 10 * u);
            p.Rect(40 * u, 44 * u, tabW - 6 * u, 8 * u, paper);
            // tab label: reference number, redacted
            p.Rect(54 * u, 26 * u, tabW * 0.34f, 9 * u, mark.A(gold ? 0.8f : 0.55f), 2 * u);
            p.Rect(54 * u + tabW * 0.4f, 26 * u, tabW * 0.2f, 9 * u, gold ? edge.A(0.35f) : Ink.A(0.8f), 2 * u);
            p.Circle(26 * u + tabW - 22 * u, 30 * u, 6 * u, gold ? edge : Ak.Stamp);
            // ruled lines
            p.Begin(); for (float y = 110 * u; y < h - 48 * u; y += 34 * u) p.AddRect(40 * u, y, w - 80 * u, 1.5f * u); p.Fill(edge.A(gold ? 0.1f : 0.22f));
            if (!gold)
            {
                // coffee ring, because of course
                p.Begin(); p.AddArc(w - 150 * u, h - 132 * u, 62 * u, 20, 330); p.Stroke(mark.A(0.13f), 7 * u);
                p.Begin(); p.AddCircle(w - 146 * u, h - 129 * u, 55 * u); p.Stroke(mark.A(0.06f), 3 * u);
                // margin rule and punch holes, as issued
                p.Rect(74 * u, 49 * u, 1.6f * u, h - 100 * u, Ak.Stamp.A(0.22f));
            }
            else
            {
                p.Begin(); p.AddRect(30 * u, 58 * u, w - 60 * u, h - 104 * u, 6 * u); p.Stroke(edge.A(0.5f), 1.6f * u);
                p.Begin(); p.AddSparkle(w - 70 * u, 96 * u, 16 * u); p.AddSparkle(w - 104 * u, 124 * u, 7 * u); p.AddSparkle(62 * u, h - 96 * u, 11 * u); p.Fill(edge.A(0.85f));
            }
            // hazard strip along the bottom
            Stripes(p, 18 * u + 6 * u, h - 36 * u, w - 48 * u, 16 * u, gold ? edge : Ak.Hazard, gold ? paper : Col.Hex(0x1d1702), 26 * u);
            // corner brackets
            p.Begin();
            float c0 = 8 * u, cl = 34 * u;
            p.AddLines(c0, c0 + cl, c0, c0, c0 + cl, c0); p.AddLines(w - c0 - cl, c0, w - c0, c0, w - c0, c0 + cl);
            p.AddLines(w - c0, h - c0 - cl, w - c0, h - c0, w - c0 - cl, h - c0); p.AddLines(c0 + cl, h - c0, c0, h - c0, c0, h - c0 - cl);
            p.Stroke(gold ? edge : Col.Hex(0x7a6a44), 4 * u, false);
            // paperclip, top right
            {
                float px = w - 92 * u, py = 20 * u; Col clip = gold ? edge : Ak.Steel;
                p.Begin();
                p.MoveTo(px, py + 70 * u); p.LineTo(px, py + 12 * u); p.CubicTo(px, py - 4 * u, px + 22 * u, py - 4 * u, px + 22 * u, py + 12 * u);
                p.LineTo(px + 22 * u, py + 84 * u); p.CubicTo(px + 22 * u, py + 96 * u, px + 8 * u, py + 96 * u, px + 8 * u, py + 84 * u); p.LineTo(px + 8 * u, py + 26 * u);
                p.Stroke(Col.Lerp(clip, Ink, 0.7f), 7 * u); p.Stroke(clip, 3.4f * u);
            }
        }
    }
}
