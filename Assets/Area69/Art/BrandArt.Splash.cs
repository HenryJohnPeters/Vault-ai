using System;

namespace Area69.Art
{
    // =====================================================================================
    //  The boot card: the facility's night sky with the radar listening, the sign powering up
    //  out of a single hot line (as old monitors did) and DAVE's checks filling the meter.
    //  Flat nested shapes only, so the game's boot card and the exported Unity splash images
    //  are the same picture and the hand-over between them does not jump.
    // =====================================================================================

    public static partial class BrandArt
    {
        /// <summary>Seconds after which the boot card has finished arriving; it holds still from here.</summary>
        public const float SplashSettled = 2.3f;

        static float Smooth(float u) { u = Ak.Clamp01(u); return u * u * (3 - 2 * u); }

        /// <summary>Back-out ease: 0 to 1 with a small overshoot, for things that arrive with a bit of a bump.</summary>
        static float Pop(float u)
        {
            u = Ak.Clamp01(u);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float v = u - 1f;
            return 1f + c3 * v * v * v + c1 * v * v;
        }

        internal static void SplashImpl(Painter p, float w, float h, float t, bool logo)
        {
            if (Bad(p, w, h)) return;
            t = Ak.Safe(t, SplashSettled);
            if (t < 0) t = 0;
            float cx = w * 0.5f, cy = h * 0.42f, m = Math.Min(w, h), px = m / 720f;

            // the night, brightest behind the sign
            p.Rect(0, 0, w, h, IconDeep);
            p.Glow(cx, cy, w * 0.6f, h * 0.55f, IconCore.A(0.8f), 8, 1.5f);
            var r = new Rng(0x6969u);
            p.Begin();
            for (int i = 0; i < 46; i++) p.AddCircle(r.Range(0, w), r.Range(0, h * 0.82f), r.Range(0.6f, 1.8f) * px);
            p.Fill(Col.Hex(0xe8fff0, 0.55f));

            // the radar: rings, and the sweep going round
            p.Begin(); for (int i = 1; i <= 4; i++) p.AddCircle(cx, cy, m * 0.12f * i); p.Stroke(Col.Hex(0x86e8c8, 0.07f), Math.Max(1f, 1.4f * px));
            float sweep = t * 140f - 90f;
            p.Begin(); p.AddSector(cx, cy, m * 0.5f, sweep - 36, sweep); p.Fill(Ak.Glow.A(0.045f));
            p.Begin(); p.AddSector(cx, cy, m * 0.5f, sweep - 9, sweep); p.Fill(Ak.Glow.A(0.06f));

            // the floor: a hazard band with a lit lip, in shadow towards the bottom
            float by = h * 0.88f, bh = h - by;
            Stripes(p, -bh, by, w + 2 * bh, bh, Ak.Hazard, Ak.HazardDark, bh * 1.6f);
            p.Rect(0, by - 2.5f * px, w, 4 * px, Ink);
            p.Rect(0, by + 1.5f * px, w, 2 * px, Col.White.A(0.35f));
            p.EdgeShade(0, by, w, bh, Lighting.Bottom, Col.Black.A(0.5f), 3, 1.4f);

            float lw = Math.Min(w * 0.6f, h * 1.15f), lh = lw * 300f / 640f;
            if (logo)
            {
                // the sign arrives with a bump, lighting the wall behind it
                float a = Ak.Clamp01((t - 0.3f) / 0.2f);
                if (a > 0)
                {
                    float s = 0.72f + 0.28f * Pop((t - 0.3f) / 0.55f);
                    p.Glow(cx, cy, lw * 0.6f, lh * 0.72f, Ak.Glow.A(0.14f * a), 5, 1.4f);
                    p.Save(); p.Alpha(a); p.Translate(cx, cy); p.Scale(s); p.Translate(-lw * 0.5f, -lh * 0.5f);
                    LogoImpl(p, lw, lh, t);
                    p.Restore();
                }

                // DAVE's boot meter, filling segment by segment
                float ma = Ak.Clamp01((t - 0.55f) / 0.25f);
                if (ma > 0)
                {
                    const int segs = 14;
                    float mw = lw * 0.6f, mh = Math.Max(6f, 11f * px), mx = cx - mw * 0.5f, my = cy + lh * 0.5f + 40 * px;
                    float gap = mh * 0.5f, sw = (mw - gap * (segs - 1)) / segs;
                    int lit = (int)Math.Floor(Ak.Clamp01((t - 0.75f) / 1.35f) * segs + 0.001f);
                    p.Save(); p.Alpha(ma);
                    p.Rect(mx - mh * 0.6f, my - mh * 0.6f, mw + mh * 1.2f, mh * 2.2f, Col.Hex(0x02080c, 0.85f), Col.Hex(0x2a4650), Math.Max(1f, 1.6f * px), mh * 0.6f);
                    p.Begin(); for (int i = lit; i < segs; i++) p.AddRect(mx + i * (sw + gap), my, sw, mh, mh * 0.2f); p.Fill(Col.Hex(0x16313a));
                    if (lit > 0)
                    {
                        p.Begin(); for (int i = 0; i < lit; i++) p.AddRect(mx + i * (sw + gap), my, sw, mh, mh * 0.2f); p.Fill(Ak.Glow);
                        float lx = lit * (sw + gap);
                        p.Glow(mx + lx * 0.5f, my + mh * 0.5f, lx * 0.6f, mh * 2.4f, Ak.Glow.A(0.22f), 3, 1.3f);
                    }
                    p.Restore();
                }
            }

            // power-on: the picture opens out of one hot line
            if (t < 0.5f)
            {
                float open = Smooth((t - 0.1f) / 0.38f), lineW = w * Smooth(t / 0.12f);
                float half = Math.Max(1.5f * px, h * 0.5f * open), top = h * 0.5f - half, bot = h * 0.5f + half;
                if (top > 0) p.Rect(0, 0, w, top, Col.Black);
                if (bot < h) p.Rect(0, bot, w, h - bot, Col.Black);
                float la = 1f - open;
                if (la > 0.01f)
                {
                    float side = (w - lineW) * 0.5f;
                    if (side > 0.5f) { p.Rect(0, top, side, bot - top, Col.Black); p.Rect(w - side, top, side, bot - top, Col.Black); }
                    if (lineW > 1f)
                    {
                        p.Glow(cx, h * 0.5f, lineW * 0.5f, 20 * px, Ak.Glow.A(0.4f * la), 3, 1.2f);
                        p.Rect(side, h * 0.5f - 1.5f * px, lineW, 3 * px, Col.Hex(0xe8ffd8, la));
                    }
                }
            }
        }
    }
}
