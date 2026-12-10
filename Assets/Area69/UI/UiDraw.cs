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

        // ------------------------------------------------------------------ console chrome
        //  The bunker's own surfaces, drawn once per size (static draw keys) and laid behind the UI.

        /// <summary>Hazard stripes as ONE path (the edge under the HUD runs the full width of the screen), with a lit
        /// top lip and a shadow underneath so the strip reads as a painted steel band.</summary>
        public static void HazardStrip(Painter p, float w, float h, Col a, Col b)
        {
            p.Rect(0, 0, w, h, a);
            float band = Math.Max(4f, h * 1.25f), step = band * 2f;
            p.Begin();
            for (float x = -h; x < w + h; x += step)
                p.AddPoly(Clamp(x + h, 0, w), 0, Clamp(x + h + band, 0, w), 0, Clamp(x + band, 0, w), h, Clamp(x, 0, w), h);
            p.Fill(b);
            p.Rect(0, 0, w, Math.Max(1f, h * 0.16f), Col.White.A(0.35f));
            p.Rect(0, h - Math.Max(1f, h * 0.22f), w, Math.Max(1f, h * 0.22f), Col.Black.A(0.4f));
        }

        /// <summary>Full-screen backdrop: riveted wall plates under a faint ceiling light, falling into shadow at the edges.</summary>
        public static void Backdrop(Painter p, float w, float h, Col top, Col bottom, Col seam, Col glint, Col tint, float glowX = 0.5f, float glowY = -0.05f, float glowR = 0.62f)
        {
            p.VRamp(0, 0, w, h, top, bottom, 10);
            p.Glow(w * glowX, h * glowY, w * glowR, h * 0.75f, tint, 7, 1.4f);
            // wall plates: an engraved seam (dark line with a lit edge under it)
            float pw = 320, ph = 240;
            int cols = Math.Max(1, (int)Math.Round(w / pw)), rows = Math.Max(1, (int)Math.Round(h / ph));
            pw = w / cols; ph = h / rows;
            p.Begin();
            for (int i = 1; i < cols; i++) p.AddRect(i * pw - 1, 0, 2, h);
            for (int j = 1; j < rows; j++) p.AddRect(0, j * ph - 1, w, 2);
            p.Fill(seam);
            p.Begin();
            for (int i = 1; i < cols; i++) p.AddRect(i * pw + 1, 0, 1, h);
            for (int j = 1; j < rows; j++) p.AddRect(0, j * ph + 1, w, 1);
            p.Fill(glint);
            // rivets near each plate corner
            p.Begin();
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                {
                    float x0 = i * pw, y0 = j * ph;
                    p.AddCircle(x0 + 12, y0 + 12, 2.6f); p.AddCircle(x0 + pw - 12, y0 + 12, 2.6f);
                    p.AddCircle(x0 + 12, y0 + ph - 12, 2.6f); p.AddCircle(x0 + pw - 12, y0 + ph - 12, 2.6f);
                }
            p.Fill(seam);
            p.Begin();
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                {
                    float x0 = i * pw, y0 = j * ph;
                    p.AddCircle(x0 + 11.3f, y0 + 11.3f, 1.1f); p.AddCircle(x0 + pw - 12.7f, y0 + 11.3f, 1.1f);
                    p.AddCircle(x0 + 11.3f, y0 + ph - 12.7f, 1.1f); p.AddCircle(x0 + pw - 12.7f, y0 + ph - 12.7f, 1.1f);
                }
            p.Fill(glint.A(Math.Min(1f, glint.a * 2.2f)));
            p.Vignette(0, 0, w, h, Math.Min(w, h) * 0.3f, Col.Black.A(0.42f), 9, 1.7f);
        }

        /// <summary>The HUD / header bar: a dark console strip, lit along its top, with rivets at the ends.</summary>
        public static void ConsoleBar(Painter p, float w, float h, Col top, Col bottom, Col hi, Col seam)
        {
            p.VRamp(0, 0, w, h, top, bottom, 6);
            p.Rect(0, 0, w, 1.5f, hi);
            // fine horizontal brushing
            p.Begin(); for (float y = 6; y < h - 4; y += 5) p.AddRect(0, y, w, 1); p.Fill(Col.White.A(0.012f));
            p.Begin(); p.AddCircle(9, h * 0.5f, 2.6f); p.AddCircle(w - 9, h * 0.5f, 2.6f); p.Fill(seam);
            p.Begin(); p.AddCircle(8.3f, h * 0.5f - 0.7f, 1.1f); p.AddCircle(w - 9.7f, h * 0.5f - 0.7f, 1.1f); p.Fill(hi);
        }

        /// <summary>The navigation rail's panel: darker towards the screen edge, a lit seam on the inside.</summary>
        public static void RailPanel(Painter p, float w, float h, Col outer, Col inner, Col hi, Col seam)
        {
            p.HRamp(0, 0, w, h, outer, inner, 5);
            p.Rect(w - 2, 0, 2, h, seam);
            p.Rect(w - 3.2f, 0, 1.2f, h, hi);
            p.EdgeShade(0, 0, w, 60, Lighting.Top, Col.Black.A(0.45f), 3, 1.4f);
        }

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
    }
}
