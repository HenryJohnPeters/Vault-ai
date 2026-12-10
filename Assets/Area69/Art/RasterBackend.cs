using System;
using System.Collections.Generic;

namespace Area69.Art
{
    /// <summary>
    /// Dependency-free software rasteriser: renders the vector art into an RGBA32 buffer (launcher icon,
    /// store graphics, tests). Curves are flattened, fills use non-zero winding with anti-aliasing from
    /// exact horizontal coverage on several sub-scanlines per pixel row, and strokes are turned into
    /// geometry (a quad per segment plus discs for the round joins and caps). Correctness over speed.
    /// </summary>
    public sealed class RasterBackend : IPainterBackend, IGradientBackend
    {
        public readonly int Width, Height;
        const int SS = 5;                           // sub-scanlines per pixel row
        readonly float[] buf;                       // premultiplied RGBA, 0..1
        readonly float[] cov;                       // coverage accumulator for one pixel row

        // current path: flattened sub-paths
        readonly List<float> pts = new List<float>(512);
        readonly List<int> starts = new List<int>(8);     // index (in points) where each sub-path starts
        readonly List<bool> closed = new List<bool>(8);
        float curX, curY, startX, startY;
        bool open;

        // edge scratch
        readonly List<float> ex0 = new List<float>(1024), ey0 = new List<float>(1024), ex1 = new List<float>(1024), ey1 = new List<float>(1024);
        readonly List<int> edir = new List<int>(1024);

        public RasterBackend(int width, int height)
        {
            Width = Math.Max(1, width); Height = Math.Max(1, height);
            buf = new float[Width * Height * 4];
            cov = new float[Width + 2];
        }

        /// <summary>Fills the whole buffer with a colour (replacing what was there).</summary>
        public void Clear(Col c)
        {
            float a = Clamp01(c.a);
            for (int i = 0; i < buf.Length; i += 4) { buf[i] = Clamp01(c.r) * a; buf[i + 1] = Clamp01(c.g) * a; buf[i + 2] = Clamp01(c.b) * a; buf[i + 3] = a; }
        }

        // ---------------------------------------------------------------- path building

        public void BeginPath() { pts.Clear(); starts.Clear(); closed.Clear(); open = false; }

        public void MoveTo(float x, float y)
        {
            if (!Ok(x, y)) return;
            starts.Add(pts.Count / 2); closed.Add(false);
            pts.Add(x); pts.Add(y);
            curX = startX = x; curY = startY = y; open = true;
        }

        public void LineTo(float x, float y)
        {
            if (!Ok(x, y)) return;
            if (!open)
            {
                if (closed.Count == 0) { MoveTo(x, y); return; }
                MoveTo(curX, curY);          // after a close the pen is back at the sub-path start, as in SVG
            }
            pts.Add(x); pts.Add(y); curX = x; curY = y;
        }

        public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y)
        {
            if (!Ok(c1x, c1y) || !Ok(c2x, c2y) || !Ok(x, y)) return;
            if (!open) { if (closed.Count == 0) MoveTo(c1x, c1y); else MoveTo(curX, curY); }
            float x0 = curX, y0 = curY;
            float len = Len(c1x - x0, c1y - y0) + Len(c2x - c1x, c2y - c1y) + Len(x - c2x, y - c2y);
            int n = (int)(len / 3f) + 3;
            if (n < 4) n = 4; if (n > 64) n = 64;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, v = 1 - u;
                pts.Add(v * v * v * x0 + 3 * v * v * u * c1x + 3 * v * u * u * c2x + u * u * u * x);
                pts.Add(v * v * v * y0 + 3 * v * v * u * c1y + 3 * v * u * u * c2y + u * u * u * y);
            }
            curX = x; curY = y;
        }

        public void ClosePath()
        {
            if (!open || closed.Count == 0) return;
            closed[closed.Count - 1] = true;
            curX = startX; curY = startY;
            open = false;     // a following LineTo starts a fresh sub-path, as in SVG after Z + M
        }

        // ---------------------------------------------------------------- painting

        public void Fill(Col colour)
        {
            if (colour.a <= 0 || pts.Count < 6) return;
            grad = null;
            FillEdges();
            Rasterise(colour);
        }

        /// <summary>Smooth gradient fill of the current path, evaluated per pixel (with a light ordered dither so the
        /// 8-bit PNG does not band).</summary>
        public void FillGradient(GradientFill g)
        {
            if (g.cols == null || g.cols.Length == 0 || pts.Count < 6) return;
            grad = g;
            FillEdges();
            Rasterise(Col.White);
            grad = null;
        }

        GradientFill? grad;

        void FillEdges()
        {
            ClearEdges();
            for (int s = 0; s < starts.Count; s++)
            {
                int a = starts[s], b = (s + 1 < starts.Count ? starts[s + 1] : pts.Count / 2);
                if (b - a < 3) continue;
                for (int i = a; i < b; i++)
                {
                    int j = i + 1 < b ? i + 1 : a;          // fills close every sub-path implicitly
                    Edge(pts[i * 2], pts[i * 2 + 1], pts[j * 2], pts[j * 2 + 1]);
                }
            }
        }

        public void Stroke(Col colour, float width, bool roundCaps)
        {
            if (colour.a <= 0 || !(width > 0) || pts.Count < 2) return;
            float r = width * 0.5f;
            ClearEdges();
            for (int s = 0; s < starts.Count; s++)
            {
                int a = starts[s], b = (s + 1 < starts.Count ? starts[s + 1] : pts.Count / 2);
                int n = b - a;
                if (n <= 0) continue;
                bool cl = closed[s] && n > 1;
                if (n == 1)
                {
                    if (roundCaps) Disc(pts[a * 2], pts[a * 2 + 1], r);
                    continue;
                }
                int segs = cl ? n : n - 1;
                for (int i = 0; i < segs; i++)
                {
                    int i0 = a + i, i1 = a + (i + 1) % n;
                    Quad(pts[i0 * 2], pts[i0 * 2 + 1], pts[i1 * 2], pts[i1 * 2 + 1], r);
                }
                for (int i = 0; i < n; i++)
                {
                    bool end = !cl && (i == 0 || i == n - 1);
                    if (end && !roundCaps) continue;
                    Disc(pts[(a + i) * 2], pts[(a + i) * 2 + 1], r);
                }
            }
            Rasterise(colour);
        }

        // ---------------------------------------------------------------- geometry helpers

        void ClearEdges() { ex0.Clear(); ey0.Clear(); ex1.Clear(); ey1.Clear(); edir.Clear(); }

        void Edge(float x0, float y0, float x1, float y1)
        {
            if (y0 == y1) return;
            if (y0 < y1) { ex0.Add(x0); ey0.Add(y0); ex1.Add(x1); ey1.Add(y1); edir.Add(1); }
            else { ex0.Add(x1); ey0.Add(y1); ex1.Add(x0); ey1.Add(y0); edir.Add(-1); }
        }

        // Every stroke piece is emitted with the same orientation so that their union fills solidly
        // under the non-zero rule.
        void Quad(float ax, float ay, float bx, float by, float r)
        {
            float dx = bx - ax, dy = by - ay, len = Len(dx, dy);
            if (len < 1e-6f) return;
            float nx = -dy / len * r, ny = dx / len * r;
            Edge(ax + nx, ay + ny, bx + nx, by + ny);
            Edge(bx + nx, by + ny, bx - nx, by - ny);
            Edge(bx - nx, by - ny, ax - nx, ay - ny);
            Edge(ax - nx, ay - ny, ax + nx, ay + ny);
        }

        void Disc(float cx, float cy, float r)
        {
            int n = (int)(r * 2.5f) + 8;
            if (n > 64) n = 64;
            float px = cx + r, py = cy;
            for (int i = 1; i <= n; i++)
            {
                double a = -i * Math.PI * 2.0 / n;          // decreasing angle: same orientation as Quad
                float qx = cx + r * (float)Math.Cos(a), qy = cy + r * (float)Math.Sin(a);
                Edge(px, py, qx, qy);
                px = qx; py = qy;
            }
        }

        // ---------------------------------------------------------------- scan conversion

        int[] order = new int[0];
        int[] active = new int[0];
        float[] xs = new float[0];
        int[] xd = new int[0];

        void Rasterise(Col colour)
        {
            int ne = edir.Count;
            if (ne == 0) return;
            float minY = float.MaxValue, maxY = float.MinValue, minX = float.MaxValue, maxX = float.MinValue;
            for (int i = 0; i < ne; i++)
            {
                if (ey0[i] < minY) minY = ey0[i]; if (ey1[i] > maxY) maxY = ey1[i];
                float a = ex0[i], b = ex1[i];
                if (a < minX) minX = a; if (b < minX) minX = b; if (a > maxX) maxX = a; if (b > maxX) maxX = b;
            }
            int y0 = Math.Max(0, (int)Math.Floor(minY)), y1 = Math.Min(Height - 1, (int)Math.Floor(maxY));
            int px0 = Math.Max(0, (int)Math.Floor(minX)), px1 = Math.Min(Width - 1, (int)Math.Floor(maxX));
            if (y0 > y1 || px0 > px1) return;

            if (order.Length < ne) { order = new int[ne * 2]; active = new int[ne * 2]; xs = new float[ne * 2]; xd = new int[ne * 2]; }
            for (int i = 0; i < ne; i++) order[i] = i;
            Array.Sort(order, 0, ne, new EdgeTop(ey0));

            float cr = Clamp01(colour.r), cg = Clamp01(colour.g), cb = Clamp01(colour.b), ca = Clamp01(colour.a);
            int next = 0, na = 0;
            const float inv = 1f / SS;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = px0; x <= px1 + 1; x++) cov[x] = 0;
                bool any = false;
                for (int s = 0; s < SS; s++)
                {
                    float sy = y + (s + 0.5f) * inv;
                    while (next < ne && ey0[order[next]] <= sy) active[na++] = order[next++];
                    int m = 0;
                    for (int k = 0; k < na; k++)
                    {
                        int e = active[k];
                        if (ey1[e] <= sy) { active[k] = active[--na]; k--; continue; }
                        float x = ex0[e] + (sy - ey0[e]) / (ey1[e] - ey0[e]) * (ex1[e] - ex0[e]);
                        // insertion sort by x
                        int j = m++;
                        int d = edir[e];
                        while (j > 0 && xs[j - 1] > x) { xs[j] = xs[j - 1]; xd[j] = xd[j - 1]; j--; }
                        xs[j] = x; xd[j] = d;
                    }
                    int wind = 0; float spanStart = 0;
                    for (int k = 0; k < m; k++)
                    {
                        int before = wind;
                        wind += xd[k];
                        if (before == 0 && wind != 0) spanStart = xs[k];
                        else if (before != 0 && wind == 0) { AddSpan(spanStart, xs[k], px0, px1); any = true; }
                    }
                }
                if (!any) continue;
                int row = y * Width * 4;
                for (int x = px0; x <= px1; x++)
                {
                    float c = cov[x] * inv;
                    if (c <= 0.0005f) continue;
                    if (grad.HasValue)
                    {
                        var gc = grad.Value.At(grad.Value.Param(x + 0.5f, y + 0.5f));
                        float dz = (Bayer[(y & 3) * 4 + (x & 3)] - 7.5f) / (16f * 255f);
                        cr = Clamp01(gc.r + dz); cg = Clamp01(gc.g + dz); cb = Clamp01(gc.b + dz); ca = Clamp01(gc.a);
                    }
                    float a = ca * (c > 1 ? 1 : c), ia = 1 - a;
                    int o = row + x * 4;
                    buf[o] = cr * a + buf[o] * ia;
                    buf[o + 1] = cg * a + buf[o + 1] * ia;
                    buf[o + 2] = cb * a + buf[o + 2] * ia;
                    buf[o + 3] = a + buf[o + 3] * ia;
                }
            }
        }

        static readonly float[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        void AddSpan(float xa, float xb, int px0, int px1)
        {
            if (xb <= xa) return;
            float lo = px0, hi = px1 + 1;
            if (xa < lo) xa = lo; if (xb > hi) xb = hi;
            if (xb <= xa) return;
            int ia = (int)xa, ib = (int)xb;
            if (ia == ib) { cov[ia] += xb - xa; return; }
            cov[ia] += ia + 1 - xa;
            for (int x = ia + 1; x < ib; x++) cov[x] += 1f;
            if (ib <= px1) cov[ib] += xb - ib;
        }

        sealed class EdgeTop : IComparer<int>
        {
            readonly List<float> y;
            public EdgeTop(List<float> y) { this.y = y; }
            public int Compare(int a, int b) { float d = y[a] - y[b]; return d < 0 ? -1 : d > 0 ? 1 : a - b; }
        }

        // ---------------------------------------------------------------- output

        /// <summary>Straight-alpha RGBA32, row 0 at the top.</summary>
        public byte[] ToRgba()
        {
            var o = new byte[Width * Height * 4];
            for (int i = 0; i < buf.Length; i += 4)
            {
                float a = buf[i + 3];
                if (a <= 0.0001f) continue;
                o[i] = B(buf[i] / a); o[i + 1] = B(buf[i + 1] / a); o[i + 2] = B(buf[i + 2] / a); o[i + 3] = B(a);
            }
            return o;
        }

        public byte[] ToPng() { return Png.Encode(ToRgba(), Width, Height); }

        /// <summary>Alpha (0..1) of one pixel: handy for coverage tests.</summary>
        public float AlphaAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return 0;
            return buf[(y * Width + x) * 4 + 3];
        }

        static byte B(float v) { int i = (int)Math.Round(Clamp01(v) * 255f); return (byte)i; }
        static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
        static float Len(float x, float y) { return (float)Math.Sqrt(x * x + y * y); }
        static bool Ok(float x, float y) { return !float.IsNaN(x) && !float.IsNaN(y) && !float.IsInfinity(x) && !float.IsInfinity(y); }
    }
}
