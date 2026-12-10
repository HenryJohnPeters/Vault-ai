using System;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>Tiny vector decorations that belong to the UI rather than to the game's art (pointers, stripes, scan-lines).</summary>
    public static class UiDraw
    {
        /// <summary>Chunky pointer arrow for the tutorial. down = points downwards.</summary>
        public static void Arrow(Painter p, float w, float h, bool down, Col fill, Col outline)
        {
            p.Save();
            if (!down) { p.Translate(0, h); p.Scale(1, -1); }
            float cx = w / 2, sw = w * 0.2f, top = h * 0.06f, neck = h * 0.52f, tip = h * 0.95f, wing = w * 0.44f;
            p.PolyPath(true, cx - sw, top, cx + sw, top, cx + sw, neck, cx + wing, neck, cx, tip, cx - wing, neck, cx - sw, neck);
            p.Paint(fill, outline, Math.Max(2.5f, w * 0.07f));
            p.Restore();
        }

        /// <summary>Diagonal hazard stripes (yellow/black) filling the box.</summary>
        public static void Stripes(Painter p, float w, float h, Col a, Col b)
        {
            p.Rect(0, 0, w, h, a);
            float step = h * 1.6f;
            for (float x = -h; x < w + h; x += step)
            {
                // parallelogram, clipped to the strip by clamping its corners
                p.PolyPath(true, Clamp(x + h, 0, w), 0, Clamp(x + h + step / 2, 0, w), 0, Clamp(x + step / 2, 0, w), h, Clamp(x, 0, w), h);
                p.Fill(b);
            }
        }

        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }

        /// <summary>Faint CRT scan-lines over a w×h box.</summary>
        public static void Scanlines(Painter p, float w, float h, Col c, float pitch = 6f)
        {
            for (float y = 0; y < h; y += pitch) p.Rect(0, y, w, Math.Max(1f, pitch * 0.34f), c);
        }

        /// <summary>A bracket-cornered frame (targeting reticle) used for placement highlights.</summary>
        public static void Corners(Painter p, float w, float h, Col c, float inset = 6f, float len = 18f, float width = 4f)
        {
            float l = inset, t = inset, r = w - inset, b = h - inset;
            len = Math.Min(len, Math.Min(w, h) * 0.3f);
            p.Begin(); p.MoveTo(l, t + len); p.LineTo(l, t); p.LineTo(l + len, t); p.Stroke(c, width);
            p.Begin(); p.MoveTo(r - len, t); p.LineTo(r, t); p.LineTo(r, t + len); p.Stroke(c, width);
            p.Begin(); p.MoveTo(r, b - len); p.LineTo(r, b); p.LineTo(r - len, b); p.Stroke(c, width);
            p.Begin(); p.MoveTo(l + len, b); p.LineTo(l, b); p.LineTo(l, b - len); p.Stroke(c, width);
        }

        /// <summary>
        /// The house edge: 45-degree hazard stripes of a fixed pitch (so a 6px band and a 60px plate read the same),
        /// with a hairline of shadow along the bottom so the band sits proud of whatever is beneath it.
        /// </summary>
        public static void HazardBand(Painter p, float w, float h, Col yellow, Col ink, float pitch = 22f, bool shadow = true)
        {
            p.Rect(0, 0, w, h, yellow);
            float half = pitch / 2f;
            for (float x = -h; x < w + h; x += pitch)
            {
                p.PolyPath(true, Clamp(x + h, 0, w), 0, Clamp(x + h + half, 0, w), 0, Clamp(x + half, 0, w), h, Clamp(x, 0, w), h);
                p.Fill(ink);
            }
            if (shadow && h >= 4) p.Rect(0, h - 1, w, 1, new Col(0, 0, 0, 0.45f));
        }

        /// <summary>
        /// Bunker wall behind a screen's panels: enamel steel plates with engraved seams, a few rivets and a soft
        /// vignette. Deliberately low contrast (within a few percent of the base) so panels always read on top of it.
        /// Painted once per size (static draw key), so it costs nothing per frame.
        /// </summary>
        public static void BunkerWall(Painter p, float w, float h, Col baseCol, Col shade, Col lit)
        {
            p.Rect(0, 0, w, h, baseCol);
            int n = Math.Max(2, (int)Math.Round(w / 300f));
            float pw = w / n;
            float hy = (float)Math.Round(h * 0.58f);
            // alternate plates a hair lighter/darker, like panels from different batches of paint
            for (int i = 0; i < n; i++)
            {
                if (i % 2 == 1) p.Rect(i * pw, 0, pw, hy, lit.A(0.035f));
                else p.Rect(i * pw, hy, pw, h - hy, lit.A(0.03f));
            }
            // engraved seams: shadow line, light catching the far lip
            for (int i = 1; i < n; i++)
            {
                float x = (float)Math.Round(i * pw);
                p.Rect(x - 1, 0, 2, h, shade.A(0.5f));
                p.Rect(x + 1, 0, 1, h, lit.A(0.12f));
            }
            p.Rect(0, hy - 1, w, 2, shade.A(0.5f));
            p.Rect(0, hy + 1, w, 1, lit.A(0.12f));
            // rivets at the plate corners
            Col rivet = Col.Lerp(baseCol, lit, 0.32f);
            for (int i = 0; i <= n; i++)
            {
                float x = (float)Math.Round(i * pw);
                float[] ys = { 12f, hy - 12f, hy + 13f, h - 12f };
                for (int k = 0; k < ys.Length; k++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float rx = x + side * 12f;
                        if (rx < 4 || rx > w - 4) continue;
                        p.Circle(rx, ys[k] + 0.8f, 3.2f, shade.A(0.55f));
                        p.Circle(rx, ys[k], 2.6f, rivet);
                        p.Circle(rx - 0.8f, ys[k] - 0.8f, 0.9f, lit.A(0.35f));
                    }
                }
            }
            // vignette: stacked translucent frames, darkest at the very edge
            const int steps = 7;
            for (int k = 0; k < steps; k++)
            {
                float a = 0.07f * (1f - k / (float)steps);
                float tb = 6f + k * 6f, lr = 8f + k * 9f;
                Col v = shade.A(a);
                p.Rect(0, 0, w, tb, v);
                p.Rect(0, h - tb, w, tb, v);
                p.Rect(0, 0, lr, h, v);
                p.Rect(w - lr, 0, lr, h, v);
            }
        }
    }
}
