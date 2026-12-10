using System;
using System.Collections.Generic;

namespace Area69.Art
{
    /// <summary>Linear-free, plain sRGB colour (0..1 floats). Engine independent.</summary>
    public struct Col
    {
        public float r, g, b, a;
        public Col(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }

        public static readonly Col Clear = new Col(0, 0, 0, 0);
        public static readonly Col Black = new Col(0, 0, 0, 1);
        public static readonly Col White = new Col(1, 1, 1, 1);

        /// <summary>0xRRGGBB.</summary>
        public static Col Hex(int rgb, float a = 1f)
        {
            return new Col(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }

        /// <summary>h 0..360, s 0..1, l 0..1.</summary>
        public static Col Hsl(float h, float s, float l, float a = 1f)
        {
            h = ((h % 360f) + 360f) % 360f / 360f;
            float q = l < 0.5f ? l * (1 + s) : l + s - l * s, p = 2 * l - q;
            return new Col(Hue(p, q, h + 1f / 3f), Hue(p, q, h), Hue(p, q, h - 1f / 3f), a);
        }

        static float Hue(float p, float q, float t)
        {
            if (t < 0) t += 1; if (t > 1) t -= 1;
            if (t < 1f / 6f) return p + (q - p) * 6 * t;
            if (t < 0.5f) return q;
            if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6;
            return p;
        }

        public Col A(float alpha) { return new Col(r, g, b, alpha); }
        public Col Mul(float k) { return new Col(Clamp(r * k), Clamp(g * k), Clamp(b * k), a); }
        public Col Dark(float amount = 0.25f) { return Lerp(this, new Col(0.04f, 0.03f, 0.08f, a), amount); }
        public Col Light(float amount = 0.25f) { return Lerp(this, new Col(1, 1, 1, a), amount); }
        public static Col Lerp(Col x, Col y, float t)
        {
            return new Col(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }
        static float Clamp(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        /// <summary>CSS colour string: #rrggbb or rgba(...).</summary>
        public string Css()
        {
            int R = (int)Math.Round(Clamp(r) * 255), G = (int)Math.Round(Clamp(g) * 255), B = (int)Math.Round(Clamp(b) * 255);
            if (a >= 0.999f) return "#" + R.ToString("x2") + G.ToString("x2") + B.ToString("x2");
            return "rgba(" + R + "," + G + "," + B + "," + Clamp(a).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + ")";
        }
    }

    /// <summary>
    /// The minimal vector surface a rendering backend has to provide. All coordinates arrive already
    /// transformed into the target's pixel space (y down). Implementations: SvgBackend (headless
    /// previews, share cards in tests) and the Unity Painter2D backend (Area69.Unity).
    /// </summary>
    public interface IPainterBackend
    {
        void BeginPath();
        void MoveTo(float x, float y);
        void LineTo(float x, float y);
        void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y);
        void ClosePath();
        /// <summary>Fills the current path (non-zero winding) with a flat colour. The path stays current.</summary>
        void Fill(Col colour);
        /// <summary>Strokes the current path with round joins; round caps when asked. The path stays current.</summary>
        void Stroke(Col colour, float width, bool roundCaps);
    }

    /// <summary>
    /// The drawing API all art in the game is written against: an affine transform stack, global
    /// alpha and shape helpers layered over <see cref="IPainterBackend"/>. Art programs are pure
    /// functions of (data, size, time) so the same code renders in Unity and in headless SVG.
    /// The art style is flat colour + bold outline; there are deliberately no gradients, no text
    /// and no bitmaps (text is always a UI label laid over art).
    /// </summary>
    public sealed class Painter
    {
        readonly IPainterBackend b;
        // affine: x' = a*x + c*y + e ; y' = bb*x + d*y + f
        float a = 1, bb = 0, c = 0, d = 1, e = 0, f = 0;
        float alpha = 1f;
        readonly Stack<float[]> stack = new Stack<float[]>();

        public Painter(IPainterBackend backend) { b = backend; }
        public IPainterBackend Backend { get { return b; } }

        // ---------------------------------------------------------------- state

        public void Save() { stack.Push(new[] { a, bb, c, d, e, f, alpha }); }
        public void Restore()
        {
            if (stack.Count == 0) return;
            var s = stack.Pop(); a = s[0]; bb = s[1]; c = s[2]; d = s[3]; e = s[4]; f = s[5]; alpha = s[6];
        }
        public void Translate(float x, float y) { e += a * x + c * y; f += bb * x + d * y; }
        public void Scale(float sx, float sy) { a *= sx; bb *= sx; c *= sy; d *= sy; }
        public void Scale(float s) { Scale(s, s); }
        /// <summary>Clockwise on screen (y down), degrees.</summary>
        public void Rotate(float degrees)
        {
            float r = degrees * (float)Math.PI / 180f, cs = (float)Math.Cos(r), sn = (float)Math.Sin(r);
            float na = a * cs + c * sn, nb = bb * cs + d * sn, nc = c * cs - a * sn, nd = d * cs - bb * sn;
            a = na; bb = nb; c = nc; d = nd;
        }
        /// <summary>Multiplies the alpha of everything drawn until the matching Restore.</summary>
        public void Alpha(float k) { alpha *= k; }
        /// <summary>Average scale of the current transform (used to scale stroke widths).</summary>
        public float ScaleFactor { get { return (float)Math.Sqrt(Math.Abs(a * d - bb * c)); } }

        /// <summary>A new painter over another backend that starts with this painter's current transform and
        /// alpha. Lets art wrap the backend (silhouettes, measuring) without losing the caller's transform.</summary>
        public Painter Fork(IPainterBackend backend)
        {
            var q = new Painter(backend);
            q.a = a; q.bb = bb; q.c = c; q.d = d; q.e = e; q.f = f; q.alpha = alpha;
            return q;
        }

        // ---------------------------------------------------------------- paths

        public void Begin() { b.BeginPath(); }
        public void MoveTo(float x, float y) { b.MoveTo(a * x + c * y + e, bb * x + d * y + f); }
        public void LineTo(float x, float y) { b.LineTo(a * x + c * y + e, bb * x + d * y + f); }
        public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y)
        {
            b.CubicTo(a * c1x + c * c1y + e, bb * c1x + d * c1y + f, a * c2x + c * c2y + e, bb * c2x + d * c2y + f, a * x + c * y + e, bb * x + d * y + f);
        }
        /// <summary>Quadratic curve from the given current point (the backend has no notion of one that we can read).</summary>
        public void QuadTo(float fromX, float fromY, float cx, float cy, float x, float y)
        {
            CubicTo(fromX + (cx - fromX) * 2f / 3f, fromY + (cy - fromY) * 2f / 3f, x + (cx - x) * 2f / 3f, y + (cy - y) * 2f / 3f, x, y);
        }
        public void Close() { b.ClosePath(); }
        public void Fill(Col colour) { colour.a *= alpha; if (colour.a > 0.003f) b.Fill(colour); }
        /// <summary>Width is in local units; it is scaled by the current transform.</summary>
        public void Stroke(Col colour, float width, bool roundCaps = true)
        {
            colour.a *= alpha;
            if (colour.a > 0.003f && width > 0) b.Stroke(colour, width * ScaleFactor, roundCaps);
        }
        /// <summary>
        /// Gradient fill of the current path (see Lighting.FillLinear / FillRadial). Coordinates are local; they are
        /// transformed here. Backends without <see cref="IGradientBackend"/> get a flat fill in the middle colour, so
        /// only export-time art (icon, splash, store graphics) should rely on the gradient being smooth.
        /// </summary>
        public void FillGradient(bool radial, float x0, float y0, float x1, float y1, float r, Col[] cols, float[] stops)
        {
            if (cols == null || cols.Length == 0) return;
            var cs = new Col[cols.Length];
            float maxA = 0;
            for (int i = 0; i < cols.Length; i++) { cs[i] = cols[i]; cs[i].a *= alpha; if (cs[i].a > maxA) maxA = cs[i].a; }
            if (maxA <= 0.003f) return;
            var gb = b as IGradientBackend;
            if (gb == null)
            {
                var g0 = new GradientFill { cols = cs, stops = stops };
                b.Fill(g0.At(0.5f));
                return;
            }
            var g = new GradientFill
            {
                radial = radial,
                x0 = a * x0 + c * y0 + e, y0 = bb * x0 + d * y0 + f,
                x1 = a * x1 + c * y1 + e, y1 = bb * x1 + d * y1 + f,
                r = r * ScaleFactor, cols = cs, stops = stops,
            };
            gb.FillGradient(g);
        }

        /// <summary>Fill then outline the current path.</summary>
        public void Paint(Col fill, Col outline, float width)
        {
            Fill(fill);
            Stroke(outline, width);
        }

        // ---------------------------------------------------------------- shapes (each begins its own path)

        const float K = 0.5522848f;

        public void EllipsePath(float cx, float cy, float rx, float ry)
        {
            Begin();
            MoveTo(cx + rx, cy);
            CubicTo(cx + rx, cy + ry * K, cx + rx * K, cy + ry, cx, cy + ry);
            CubicTo(cx - rx * K, cy + ry, cx - rx, cy + ry * K, cx - rx, cy);
            CubicTo(cx - rx, cy - ry * K, cx - rx * K, cy - ry, cx, cy - ry);
            CubicTo(cx + rx * K, cy - ry, cx + rx, cy - ry * K, cx + rx, cy);
            Close();
        }
        public void CirclePath(float cx, float cy, float r) { EllipsePath(cx, cy, r, r); }

        public void RectPath(float x, float y, float w, float h, float radius = 0)
        {
            Begin();
            float r = Math.Max(0, Math.Min(radius, Math.Min(w, h) / 2f));
            if (r <= 0.01f)
            {
                MoveTo(x, y); LineTo(x + w, y); LineTo(x + w, y + h); LineTo(x, y + h); Close();
                return;
            }
            float k = r * (1 - K);
            MoveTo(x + r, y);
            LineTo(x + w - r, y); CubicTo(x + w - k, y, x + w, y + k, x + w, y + r);
            LineTo(x + w, y + h - r); CubicTo(x + w, y + h - k, x + w - k, y + h, x + w - r, y + h);
            LineTo(x + r, y + h); CubicTo(x + k, y + h, x, y + h - k, x, y + h - r);
            LineTo(x, y + r); CubicTo(x, y + k, x + k, y, x + r, y);
            Close();
        }

        /// <summary>Closed (or open) polygon from x,y pairs.</summary>
        public void PolyPath(bool closed, params float[] xy)
        {
            Begin();
            for (int i = 0; i + 1 < xy.Length; i += 2)
            {
                if (i == 0) MoveTo(xy[0], xy[1]); else LineTo(xy[i], xy[i + 1]);
            }
            if (closed) Close();
        }

        /// <summary>Smooth closed blob through the given points (Catmull-Rom); tension 0..1 (0.5 = natural).</summary>
        public void BlobPath(float tension, params float[] xy)
        {
            int n = xy.Length / 2;
            Begin();
            if (n < 3) { PolyPath(true, xy); return; }
            float t = tension / 3f * 2f;
            MoveTo(xy[0], xy[1]);
            for (int i = 0; i < n; i++)
            {
                int i0 = (i - 1 + n) % n, i1 = i, i2 = (i + 1) % n, i3 = (i + 2) % n;
                float x1 = xy[i1 * 2], y1 = xy[i1 * 2 + 1], x2 = xy[i2 * 2], y2 = xy[i2 * 2 + 1];
                float c1x = x1 + (x2 - xy[i0 * 2]) * t / 2f, c1y = y1 + (y2 - xy[i0 * 2 + 1]) * t / 2f;
                float c2x = x2 - (xy[i3 * 2] - x1) * t / 2f, c2y = y2 - (xy[i3 * 2 + 1] - y1) * t / 2f;
                CubicTo(c1x, c1y, c2x, c2y, x2, y2);
            }
            Close();
        }

        /// <summary>Open arc as a path (degrees, clockwise from +x on screen).</summary>
        public void ArcPath(float cx, float cy, float r, float fromDeg, float toDeg)
        {
            Begin();
            int segs = Math.Max(1, (int)Math.Ceiling(Math.Abs(toDeg - fromDeg) / 45f));
            float step = (toDeg - fromDeg) / segs * (float)Math.PI / 180f, ang = fromDeg * (float)Math.PI / 180f;
            float k = 4f / 3f * (float)Math.Tan(step / 4f);
            float px = cx + r * (float)Math.Cos(ang), py = cy + r * (float)Math.Sin(ang);
            MoveTo(px, py);
            for (int i = 0; i < segs; i++)
            {
                float a2 = ang + step;
                float qx = cx + r * (float)Math.Cos(a2), qy = cy + r * (float)Math.Sin(a2);
                CubicTo(px - k * r * (float)Math.Sin(ang), py + k * r * (float)Math.Cos(ang),
                        qx + k * r * (float)Math.Sin(a2), qy - k * r * (float)Math.Cos(a2), qx, qy);
                ang = a2; px = qx; py = qy;
            }
        }

        // ---------------------------------------------------------------- one-call conveniences

        public void Circle(float cx, float cy, float r, Col fill) { CirclePath(cx, cy, r); Fill(fill); }
        public void Circle(float cx, float cy, float r, Col fill, Col outline, float width) { CirclePath(cx, cy, r); Paint(fill, outline, width); }
        public void Ellipse(float cx, float cy, float rx, float ry, Col fill) { EllipsePath(cx, cy, rx, ry); Fill(fill); }
        public void Ellipse(float cx, float cy, float rx, float ry, Col fill, Col outline, float width) { EllipsePath(cx, cy, rx, ry); Paint(fill, outline, width); }
        public void Rect(float x, float y, float w, float h, Col fill, float radius = 0) { RectPath(x, y, w, h, radius); Fill(fill); }
        public void Rect(float x, float y, float w, float h, Col fill, Col outline, float width, float radius = 0) { RectPath(x, y, w, h, radius); Paint(fill, outline, width); }
        public void Line(float x1, float y1, float x2, float y2, Col colour, float width) { Begin(); MoveTo(x1, y1); LineTo(x2, y2); Stroke(colour, width); }
        public void Poly(Col fill, params float[] xy) { PolyPath(true, xy); Fill(fill); }
        public void Poly(Col fill, Col outline, float width, params float[] xy) { PolyPath(true, xy); Paint(fill, outline, width); }
    }
}
