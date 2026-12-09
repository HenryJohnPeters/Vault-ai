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
    }
}
