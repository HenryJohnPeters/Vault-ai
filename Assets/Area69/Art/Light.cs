using System;

namespace Area69.Art
{
    // =====================================================================================
    //  Lighting helpers. The painter contract is flat colour only (Painter2D in Unity 2022.3
    //  has no gradient fills), so light and shade are built from NESTED translucent shapes:
    //  n shapes, each smaller than the last, painted largest first. Every layer's alpha is
    //  solved so that the stacked coverage follows a smooth falloff curve, which gives soft
    //  glows, ambient occlusion and volumetric beams that look the same on every backend
    //  (SVG preview, software raster, Painter2D). Each helper costs one path per step, and
    //  rows of lamps share their paths, so the cost does not grow with the number of lights.
    //
    //  Smooth true gradients exist only for export-time art (launcher icon, splash and store
    //  graphics) through Painter.FillGradient, which falls back to a flat fill on backends
    //  that cannot do it. In-game art never depends on that capability.
    // =====================================================================================

    public static class Lighting
    {
        /// <summary>
        /// Per-layer alphas for n nested shapes whose stacked coverage follows peak * (1 - s)^gamma, where s is the
        /// normalised distance from the brightest point (0) to the outer edge (1). Layer 0 is the largest shape.
        /// </summary>
        public static float[] NestAlphas(int n, float peak, float gamma)
        {
            if (n < 1) n = 1;
            var al = new float[n];
            float prev = 0f;
            peak = Math.Max(0f, Math.Min(0.995f, peak));
            for (int j = 0; j < n; j++)
            {
                float s = (n - j - 0.5f) / n;
                float target = peak * (float)Math.Pow(1f - s, gamma);
                if (target < prev) target = prev;
                al[j] = prev >= 0.999f ? 0f : 1f - (1f - target) / (1f - prev);
                prev = target;
            }
            return al;
        }

        // ------------------------------------------------------------------ opaque ramps

        /// <summary>Stepped vertical colour ramp over a rectangle (overlapping bands, so there are no seams).</summary>
        public static void VRamp(this Painter p, float x, float y, float w, float h, Col top, Col bottom, int steps)
        {
            if (!(w > 0) || !(h > 0)) return;
            steps = Math.Max(1, steps);
            p.Rect(x, y, w, h, top);
            for (int k = 1; k < steps; k++)
            {
                float yk = y + h * k / steps;
                p.Rect(x, yk, w, y + h - yk, Col.Lerp(top, bottom, k / (steps - 1f)));
            }
        }

        /// <summary>Stepped horizontal colour ramp over a rectangle.</summary>
        public static void HRamp(this Painter p, float x, float y, float w, float h, Col left, Col right, int steps)
        {
            if (!(w > 0) || !(h > 0)) return;
            steps = Math.Max(1, steps);
            p.Rect(x, y, w, h, left);
            for (int k = 1; k < steps; k++)
            {
                float xk = x + w * k / steps;
                p.Rect(xk, y, x + w - xk, h, Col.Lerp(left, right, k / (steps - 1f)));
            }
        }

        // ------------------------------------------------------------------ shade (ambient occlusion)

        public const int Top = 0, Bottom = 1, Left = 2, Right = 3;

        /// <summary>
        /// Translucent shade strongest along one edge of a rectangle, fading to nothing across it (ambient occlusion
        /// in corners, the shadow under a ceiling, the dark at the bottom of a pit). c.a is the strength at the edge.
        /// </summary>
        public static void EdgeShade(this Painter p, float x, float y, float w, float h, int edge, Col c, int steps = 4, float gamma = 1.6f)
        {
            EdgeShades(p, new[] { x, y, w, h }, edge, c, steps, gamma);
        }

        /// <summary>Several edge shades that share their paths: rects is x, y, w, h quadruples, all shaded from the same edge.</summary>
        public static void EdgeShades(this Painter p, float[] rects, int edge, Col c, int steps = 4, float gamma = 1.6f)
        {
            if (rects == null || rects.Length < 4) return;
            var al = NestAlphas(steps, c.a, gamma);
            for (int k = 0; k < steps; k++)
            {
                if (al[k] <= 0.002f) continue;
                float f = (steps - k) / (float)steps;
                p.Begin();
                for (int i = 0; i + 3 < rects.Length; i += 4)
                {
                    float x = rects[i], y = rects[i + 1], w = rects[i + 2], h = rects[i + 3];
                    if (!(w > 0) || !(h > 0)) continue;
                    switch (edge)
                    {
                        case Top: p.AddRect(x, y, w, h * f); break;
                        case Bottom: p.AddRect(x, y + h * (1 - f), w, h * f); break;
                        case Left: p.AddRect(x, y, w * f, h); break;
                        default: p.AddRect(x + w * (1 - f), y, w * f, h); break;
                    }
                }
                p.Fill(c.A(al[k]));
            }
        }

        /// <summary>Darkens all four edges of a rectangle: a frame of shade 'depth' deep (vignette / recessed box).</summary>
        public static void Vignette(this Painter p, float x, float y, float w, float h, float depth, Col c, int steps = 4, float gamma = 1.8f)
        {
            float d = Math.Min(depth, Math.Min(w, h) * 0.5f);
            var al = NestAlphas(steps, c.a, gamma);
            for (int k = 0; k < steps; k++)
            {
                if (al[k] <= 0.002f) continue;
                float f = d * (steps - k) / steps;
                // a frame: outer rect minus inner rect via opposite winding
                p.Begin();
                p.MoveTo(x, y); p.LineTo(x + w, y); p.LineTo(x + w, y + h); p.LineTo(x, y + h); p.Close();
                p.MoveTo(x + f, y + f); p.LineTo(x + f, y + h - f); p.LineTo(x + w - f, y + h - f); p.LineTo(x + w - f, y + f); p.Close();
                p.Fill(c.A(al[k]));
            }
        }

        // ------------------------------------------------------------------ light

        /// <summary>Soft radial glow: c.a at the centre fading to nothing at (rx, ry).</summary>
        public static void Glow(this Painter p, float cx, float cy, float rx, float ry, Col c, int steps = 4, float gamma = 1.5f)
        {
            Glows(p, new[] { cx, cy }, rx, ry, c, steps, gamma);
        }

        /// <summary>The same glow at several centres (cx, cy pairs), one path per step.</summary>
        public static void Glows(this Painter p, float[] centres, float rx, float ry, Col c, int steps = 4, float gamma = 1.5f)
        {
            if (centres == null || centres.Length < 2 || !(rx > 0) || !(ry > 0)) return;
            var al = NestAlphas(steps, c.a, gamma);
            for (int k = 0; k < steps; k++)
            {
                if (al[k] <= 0.002f) continue;
                float f = (steps - k) / (float)steps;
                p.Begin();
                for (int i = 0; i + 1 < centres.Length; i += 2) p.AddEllipse(centres[i], centres[i + 1], rx * f, ry * f);
                p.Fill(c.A(al[k]));
            }
        }

        /// <summary>
        /// Volumetric beams falling from fixtures at x positions: a trapezoid from half-width topHalf at y0 to botHalf at
        /// y1, densest along its axis. One path per step whatever the number of beams.
        /// </summary>
        public static void Beams(this Painter p, float[] xs, float y0, float y1, float topHalf, float botHalf, Col c, int steps = 3, float gamma = 1.2f)
        {
            if (xs == null || xs.Length == 0) return;
            var al = NestAlphas(steps, c.a, gamma);
            for (int k = 0; k < steps; k++)
            {
                if (al[k] <= 0.002f) continue;
                float f = (steps - k) / (float)steps;
                float th = topHalf * (0.55f + 0.45f * f), bh = botHalf * f;
                p.Begin();
                for (int i = 0; i < xs.Length; i++) p.AddPoly(xs[i] - th, y0, xs[i] + th, y0, xs[i] + bh, y1, xs[i] - bh, y1);
                p.Fill(c.A(al[k]));
            }
        }

        /// <summary>A thin bright line along the top of a shape and a dark one along the bottom: the cheapest bevel.</summary>
        public static void Bevel(this Painter p, float x, float y, float w, float h, float t, Col hi, Col lo)
        {
            p.Begin(); p.AddRect(x, y, w, t); p.AddRect(x, y + t, t, h - 2 * t); p.Fill(hi);
            p.Begin(); p.AddRect(x, y + h - t, w, t); p.AddRect(x + w - t, y + t, t, h - 2 * t); p.Fill(lo);
        }

        /// <summary>Glossy highlight: a pale crescent across the upper part of an ellipse (orbs, eyes, lenses, domes).</summary>
        public static void Gloss(this Painter p, float cx, float cy, float rx, float ry, Col c)
        {
            p.Begin();
            p.MoveTo(cx - rx * 0.78f, cy - ry * 0.05f);
            p.CubicTo(cx - rx * 0.78f, cy - ry * 0.72f, cx + rx * 0.62f, cy - ry * 0.9f, cx + rx * 0.7f, cy - ry * 0.32f);
            p.CubicTo(cx + rx * 0.3f, cy - ry * 0.6f, cx - rx * 0.5f, cy - ry * 0.55f, cx - rx * 0.78f, cy - ry * 0.05f);
            p.Close();
            p.Fill(c);
        }

        // ------------------------------------------------------------------ smooth gradients (export-time art)

        /// <summary>Linear gradient fill of the current path from (x0, y0) to (x1, y1). Smooth on backends that support it,
        /// otherwise a flat fill in the middle colour. stops: offsets 0..1 matching cols (null = evenly spaced).</summary>
        public static void FillLinear(this Painter p, float x0, float y0, float x1, float y1, Col[] cols, float[] stops = null)
        {
            p.FillGradient(false, x0, y0, x1, y1, 0, cols, stops);
        }

        /// <summary>Radial gradient fill of the current path centred on (cx, cy) out to radius r.</summary>
        public static void FillRadial(this Painter p, float cx, float cy, float r, Col[] cols, float[] stops = null)
        {
            p.FillGradient(true, cx, cy, cx, cy, r, cols, stops);
        }
    }

    /// <summary>A gradient fill as a backend receives it: already in device space.</summary>
    public struct GradientFill
    {
        public bool radial;
        public float x0, y0, x1, y1, r;
        public Col[] cols;
        public float[] stops;

        /// <summary>Colour at parameter u (0..1) along the gradient.</summary>
        public Col At(float u)
        {
            int n = cols.Length;
            if (n == 1) return cols[0];
            if (u <= Stop(0)) return cols[0];
            for (int i = 1; i < n; i++)
            {
                float s0 = Stop(i - 1), s1 = Stop(i);
                if (u <= s1) return Col.Lerp(cols[i - 1], cols[i], s1 - s0 <= 1e-5f ? 1f : (u - s0) / (s1 - s0));
            }
            return cols[n - 1];
        }

        public float Stop(int i) { return stops != null && i < stops.Length ? stops[i] : i / (float)(cols.Length - 1); }

        /// <summary>Gradient parameter of a device-space point.</summary>
        public float Param(float x, float y)
        {
            float u;
            if (radial) u = r > 1e-4f ? (float)Math.Sqrt((x - x0) * (x - x0) + (y - y0) * (y - y0)) / r : 1f;
            else
            {
                float dx = x1 - x0, dy = y1 - y0, l2 = dx * dx + dy * dy;
                u = l2 > 1e-6f ? ((x - x0) * dx + (y - y0) * dy) / l2 : 0f;
            }
            return u < 0 ? 0 : u > 1 ? 1 : u;
        }
    }

    /// <summary>Optional backend capability: smooth gradient fills of the current path (non-zero winding).</summary>
    public interface IGradientBackend
    {
        void FillGradient(GradientFill g);
    }
}
