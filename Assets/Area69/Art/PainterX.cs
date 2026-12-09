using System;
using System.Collections.Generic;
using System.Globalization;

namespace Area69.Art
{
    /// <summary>
    /// Extra path builders for <see cref="Painter"/>. The "Add" family appends a sub-path to the
    /// current path WITHOUT beginning a new one, so many small shapes (spots, teeth, rivets) can
    /// be painted as a single path: this is what keeps the art inside its path budget.
    /// </summary>
    public static class PainterX
    {
        const float K = 0.5522848f;
        const float Deg = (float)Math.PI / 180f;

        // ---------------------------------------------------------------- sub-path adders

        public static void AddEllipse(this Painter p, float cx, float cy, float rx, float ry)
        {
            p.MoveTo(cx + rx, cy);
            p.CubicTo(cx + rx, cy + ry * K, cx + rx * K, cy + ry, cx, cy + ry);
            p.CubicTo(cx - rx * K, cy + ry, cx - rx, cy + ry * K, cx - rx, cy);
            p.CubicTo(cx - rx, cy - ry * K, cx - rx * K, cy - ry, cx, cy - ry);
            p.CubicTo(cx + rx * K, cy - ry, cx + rx, cy - ry * K, cx + rx, cy);
            p.Close();
        }

        public static void AddCircle(this Painter p, float cx, float cy, float r) { p.AddEllipse(cx, cy, r, r); }

        /// <summary>Ellipse rotated about its centre (degrees, clockwise on screen).</summary>
        public static void AddEllipseRot(this Painter p, float cx, float cy, float rx, float ry, float deg)
        {
            p.Save(); p.Translate(cx, cy); p.Rotate(deg); p.AddEllipse(0, 0, rx, ry); p.Restore();
        }

        public static void AddRect(this Painter p, float x, float y, float w, float h, float radius = 0)
        {
            float r = Math.Max(0, Math.Min(radius, Math.Min(w, h) / 2f));
            if (r <= 0.01f)
            {
                p.MoveTo(x, y); p.LineTo(x + w, y); p.LineTo(x + w, y + h); p.LineTo(x, y + h); p.Close();
                return;
            }
            float k = r * (1 - K);
            p.MoveTo(x + r, y);
            p.LineTo(x + w - r, y); p.CubicTo(x + w - k, y, x + w, y + k, x + w, y + r);
            p.LineTo(x + w, y + h - r); p.CubicTo(x + w, y + h - k, x + w - k, y + h, x + w - r, y + h);
            p.LineTo(x + r, y + h); p.CubicTo(x + k, y + h, x, y + h - k, x, y + h - r);
            p.LineTo(x, y + r); p.CubicTo(x, y + k, x + k, y, x + r, y);
            p.Close();
        }

        /// <summary>Rectangle rotated about its centre.</summary>
        public static void AddRectRot(this Painter p, float cx, float cy, float w, float h, float deg, float radius = 0)
        {
            p.Save(); p.Translate(cx, cy); p.Rotate(deg); p.AddRect(-w / 2, -h / 2, w, h, radius); p.Restore();
        }

        public static void AddPoly(this Painter p, params float[] xy)
        {
            for (int i = 0; i + 1 < xy.Length; i += 2)
            {
                if (i == 0) p.MoveTo(xy[0], xy[1]); else p.LineTo(xy[i], xy[i + 1]);
            }
            p.Close();
        }

        /// <summary>Open poly-line sub-path (for stroking).</summary>
        public static void AddLines(this Painter p, params float[] xy)
        {
            for (int i = 0; i + 1 < xy.Length; i += 2)
            {
                if (i == 0) p.MoveTo(xy[0], xy[1]); else p.LineTo(xy[i], xy[i + 1]);
            }
        }

        /// <summary>Polygon with rounded corners.</summary>
        public static void AddRoundPoly(this Painter p, float radius, params float[] xy)
        {
            int n = xy.Length / 2;
            if (n < 3) { p.AddPoly(xy); return; }
            for (int i = 0; i < n; i++)
            {
                float px = xy[((i - 1 + n) % n) * 2], py = xy[((i - 1 + n) % n) * 2 + 1];
                float cx = xy[i * 2], cy = xy[i * 2 + 1];
                float nx = xy[((i + 1) % n) * 2], ny = xy[((i + 1) % n) * 2 + 1];
                float d1 = Dist(px, py, cx, cy), d2 = Dist(nx, ny, cx, cy);
                float r = Math.Min(radius, Math.Min(d1, d2) * 0.5f);
                float ax = cx + (px - cx) * (d1 > 0 ? r / d1 : 0), ay = cy + (py - cy) * (d1 > 0 ? r / d1 : 0);
                float bx = cx + (nx - cx) * (d2 > 0 ? r / d2 : 0), by = cy + (ny - cy) * (d2 > 0 ? r / d2 : 0);
                if (i == 0) p.MoveTo(ax, ay); else p.LineTo(ax, ay);
                p.QuadTo(ax, ay, cx, cy, bx, by);
            }
            p.Close();
        }

        public static void RoundPolyPath(this Painter p, float radius, params float[] xy) { p.Begin(); p.AddRoundPoly(radius, xy); }

        /// <summary>Smooth closed blob through the points (Catmull-Rom), as a sub-path.</summary>
        public static void AddBlob(this Painter p, float tension, params float[] xy)
        {
            int n = xy.Length / 2;
            if (n < 3) { p.AddPoly(xy); return; }
            float t = tension / 3f * 2f;
            p.MoveTo(xy[0], xy[1]);
            for (int i = 0; i < n; i++)
            {
                int i0 = (i - 1 + n) % n, i1 = i, i2 = (i + 1) % n, i3 = (i + 2) % n;
                float x1 = xy[i1 * 2], y1 = xy[i1 * 2 + 1], x2 = xy[i2 * 2], y2 = xy[i2 * 2 + 1];
                p.CubicTo(x1 + (x2 - xy[i0 * 2]) * t / 2f, y1 + (y2 - xy[i0 * 2 + 1]) * t / 2f,
                          x2 - (xy[i3 * 2] - x1) * t / 2f, y2 - (xy[i3 * 2 + 1] - y1) * t / 2f, x2, y2);
            }
            p.Close();
        }

        /// <summary>Smooth open curve through the points, as a sub-path (for stroking).</summary>
        public static void AddCurve(this Painter p, params float[] xy)
        {
            int n = xy.Length / 2;
            if (n < 2) return;
            p.MoveTo(xy[0], xy[1]);
            for (int i = 0; i < n - 1; i++)
            {
                int i0 = Math.Max(0, i - 1), i3 = Math.Min(n - 1, i + 2);
                float x1 = xy[i * 2], y1 = xy[i * 2 + 1], x2 = xy[i * 2 + 2], y2 = xy[i * 2 + 3];
                p.CubicTo(x1 + (x2 - xy[i0 * 2]) / 6f, y1 + (y2 - xy[i0 * 2 + 1]) / 6f,
                          x2 - (xy[i3 * 2] - x1) / 6f, y2 - (xy[i3 * 2 + 1] - y1) / 6f, x2, y2);
            }
        }

        public static void CurvePath(this Painter p, params float[] xy) { p.Begin(); p.AddCurve(xy); }

        /// <summary>Open arc sub-path (degrees, clockwise from +x on screen).</summary>
        public static void AddArc(this Painter p, float cx, float cy, float r, float fromDeg, float toDeg, bool lineTo = false)
        {
            int segs = Math.Max(1, (int)Math.Ceiling(Math.Abs(toDeg - fromDeg) / 45f));
            float step = (toDeg - fromDeg) / segs * Deg, ang = fromDeg * Deg;
            float k = 4f / 3f * (float)Math.Tan(step / 4f);
            float px = cx + r * (float)Math.Cos(ang), py = cy + r * (float)Math.Sin(ang);
            if (lineTo) p.LineTo(px, py); else p.MoveTo(px, py);
            for (int i = 0; i < segs; i++)
            {
                float a2 = ang + step;
                float qx = cx + r * (float)Math.Cos(a2), qy = cy + r * (float)Math.Sin(a2);
                p.CubicTo(px - k * r * (float)Math.Sin(ang), py + k * r * (float)Math.Cos(ang),
                          qx + k * r * (float)Math.Sin(a2), qy - k * r * (float)Math.Cos(a2), qx, qy);
                ang = a2; px = qx; py = qy;
            }
        }

        /// <summary>Closed pie slice.</summary>
        public static void AddSector(this Painter p, float cx, float cy, float r, float fromDeg, float toDeg)
        {
            p.MoveTo(cx, cy);
            p.AddArc(cx, cy, r, fromDeg, toDeg, true);
            p.Close();
        }

        /// <summary>Closed ring segment between two radii.</summary>
        public static void AddRingSeg(this Painter p, float cx, float cy, float r0, float r1, float fromDeg, float toDeg)
        {
            p.AddArc(cx, cy, r1, fromDeg, toDeg);
            p.AddArc(cx, cy, r0, toDeg, fromDeg, true);
            p.Close();
        }

        public static void AddStar(this Painter p, float cx, float cy, float rOuter, float rInner, int points, float rotDeg = -90)
        {
            for (int i = 0; i < points * 2; i++)
            {
                float a = (rotDeg + i * 180f / points) * Deg, r = (i & 1) == 0 ? rOuter : rInner;
                float x = cx + r * (float)Math.Cos(a), y = cy + r * (float)Math.Sin(a);
                if (i == 0) p.MoveTo(x, y); else p.LineTo(x, y);
            }
            p.Close();
        }

        public static void AddNgon(this Painter p, float cx, float cy, float r, int sides, float rotDeg = -90)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = (rotDeg + i * 360f / sides) * Deg;
                float x = cx + r * (float)Math.Cos(a), y = cy + r * (float)Math.Sin(a);
                if (i == 0) p.MoveTo(x, y); else p.LineTo(x, y);
            }
            p.Close();
        }

        /// <summary>Cog wheel outline (teeth as a star-ish polygon). Punch the hole with a separate fill.</summary>
        public static void AddGear(this Painter p, float cx, float cy, float rOuter, float rRoot, int teeth, float rotDeg = 0)
        {
            int n = teeth * 4;
            for (int i = 0; i < n; i++)
            {
                int q = i % 4;
                float a = (rotDeg + (i - 0.5f) * 360f / n) * Deg, r = (q == 0 || q == 1) ? rOuter : rRoot;
                float x = cx + r * (float)Math.Cos(a), y = cy + r * (float)Math.Sin(a);
                if (i == 0) p.MoveTo(x, y); else p.LineTo(x, y);
            }
            p.Close();
        }

        /// <summary>Teardrop with its point at (x, y - h) and round bottom at y.</summary>
        public static void AddDrop(this Painter p, float x, float y, float r, float h)
        {
            p.MoveTo(x, y - h);
            p.CubicTo(x + r * 0.2f, y - h * 0.6f, x + r, y - r * 1.1f, x + r, y - r);
            p.CubicTo(x + r, y + r * 0.35f, x - r, y + r * 0.35f, x - r, y - r);
            p.CubicTo(x - r, y - r * 1.1f, x - r * 0.2f, y - h * 0.6f, x, y - h);
            p.Close();
        }

        /// <summary>Lightning bolt in a box of the given size centred on (cx, cy).</summary>
        public static void AddBolt(this Painter p, float cx, float cy, float w, float h)
        {
            float x = cx - w / 2, y = cy - h / 2;
            p.AddPoly(x + w * 0.62f, y, x + w * 0.08f, y + h * 0.56f, x + w * 0.44f, y + h * 0.56f,
                      x + w * 0.3f, y + h, x + w * 0.94f, y + h * 0.38f, x + w * 0.56f, y + h * 0.38f, x + w * 0.9f, y);
        }

        /// <summary>Four-point sparkle.</summary>
        public static void AddSparkle(this Painter p, float cx, float cy, float r)
        {
            float k = r * 0.22f;
            p.MoveTo(cx, cy - r);
            p.QuadTo(cx, cy - r, cx + k * 0.4f, cy - k * 0.4f, cx + r, cy);
            p.QuadTo(cx + r, cy, cx + k * 0.4f, cy + k * 0.4f, cx, cy + r);
            p.QuadTo(cx, cy + r, cx - k * 0.4f, cy + k * 0.4f, cx - r, cy);
            p.QuadTo(cx - r, cy, cx - k * 0.4f, cy - k * 0.4f, cx, cy - r);
            p.Close();
        }

        /// <summary>Heart with its bottom point at (cx, cy + r).</summary>
        public static void AddHeart(this Painter p, float cx, float cy, float r)
        {
            p.MoveTo(cx, cy + r);
            p.CubicTo(cx - r * 1.5f, cy + r * 0.1f, cx - r * 1.15f, cy - r * 1.1f, cx, cy - r * 0.35f);
            p.CubicTo(cx + r * 1.15f, cy - r * 1.1f, cx + r * 1.5f, cy + r * 0.1f, cx, cy + r);
            p.Close();
        }

        /// <summary>
        /// Closed tapered shape following a smooth curve through the points: width w0 at the start,
        /// w1 at the end (tentacles, tails, horns, necks). bulge fattens the middle.
        /// </summary>
        public static void AddTaper(this Painter p, float w0, float w1, float bulge, params float[] xy)
        {
            float[] c = Spline.Sample(xy, false, 6);
            int n = c.Length / 2;
            if (n < 2) return;
            var lx = new float[n]; var ly = new float[n]; var rx = new float[n]; var ry = new float[n];
            for (int i = 0; i < n; i++)
            {
                int a = Math.Max(0, i - 1), b = Math.Min(n - 1, i + 1);
                float dx = c[b * 2] - c[a * 2], dy = c[b * 2 + 1] - c[a * 2 + 1];
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 1e-5f) { dx = 1; dy = 0; len = 1; }
                float u = i / (float)(n - 1);
                float hw = (w0 + (w1 - w0) * u + bulge * (float)Math.Sin(u * Math.PI)) * 0.5f;
                float nx = -dy / len * hw, ny = dx / len * hw;
                lx[i] = c[i * 2] + nx; ly[i] = c[i * 2 + 1] + ny; rx[i] = c[i * 2] - nx; ry[i] = c[i * 2 + 1] - ny;
            }
            p.MoveTo(lx[0], ly[0]);
            for (int i = 1; i < n; i++) p.LineTo(lx[i], ly[i]);
            for (int i = n - 1; i >= 0; i--) p.LineTo(rx[i], ry[i]);
            p.Close();
        }

        public static void TaperPath(this Painter p, float w0, float w1, float bulge, params float[] xy) { p.Begin(); p.AddTaper(w0, w1, bulge, xy); }

        /// <summary>A fat outlined limb: a smooth curve stroked twice (outline colour, then fill colour).</summary>
        public static void Limb(this Painter p, Col fill, Col line, float width, float lineWidth, params float[] xy)
        {
            p.Begin(); p.AddCurve(xy);
            p.Stroke(line, width + lineWidth * 2f);
            p.Stroke(fill, width);
        }

        // ---------------------------------------------------------------- path strings

        /// <summary>Begins a path from a compact SVG-style string: M L H V C Q Z (upper = absolute, lower = relative).</summary>
        public static void D(this Painter p, string d) { p.Begin(); p.AddD(d); }

        public static void AddD(this Painter p, string d)
        {
            if (string.IsNullOrEmpty(d)) return;
            int i = 0, n = d.Length;
            float cx = 0, cy = 0, sx = 0, sy = 0;
            char cmd = 'M';
            var a = new float[6];
            while (i < n)
            {
                char ch = d[i];
                if (ch == ' ' || ch == ',' || ch == '\n' || ch == '\t' || ch == '\r') { i++; continue; }
                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z'))
                {
                    cmd = ch; i++;
                    if (cmd == 'Z' || cmd == 'z') { p.Close(); cx = sx; cy = sy; }
                    continue;
                }
                bool rel = cmd >= 'a';
                char up = rel ? (char)(cmd - 32) : cmd;
                int need = up == 'C' ? 6 : up == 'Q' ? 4 : (up == 'H' || up == 'V') ? 1 : 2;
                for (int k = 0; k < need; k++) a[k] = Num(d, ref i);
                switch (up)
                {
                    case 'M':
                        if (rel) { a[0] += cx; a[1] += cy; }
                        p.MoveTo(a[0], a[1]); cx = sx = a[0]; cy = sy = a[1];
                        cmd = rel ? 'l' : 'L';
                        break;
                    case 'L':
                        if (rel) { a[0] += cx; a[1] += cy; }
                        p.LineTo(a[0], a[1]); cx = a[0]; cy = a[1];
                        break;
                    case 'H':
                        if (rel) a[0] += cx;
                        p.LineTo(a[0], cy); cx = a[0];
                        break;
                    case 'V':
                        if (rel) a[0] += cy;
                        p.LineTo(cx, a[0]); cy = a[0];
                        break;
                    case 'C':
                        if (rel) { a[0] += cx; a[1] += cy; a[2] += cx; a[3] += cy; a[4] += cx; a[5] += cy; }
                        p.CubicTo(a[0], a[1], a[2], a[3], a[4], a[5]); cx = a[4]; cy = a[5];
                        break;
                    case 'Q':
                        if (rel) { a[0] += cx; a[1] += cy; a[2] += cx; a[3] += cy; }
                        p.QuadTo(cx, cy, a[0], a[1], a[2], a[3]); cx = a[2]; cy = a[3];
                        break;
                    default:
                        return; // unknown command: stop quietly rather than throw
                }
            }
        }

        static float Num(string d, ref int i)
        {
            int n = d.Length;
            while (i < n && (d[i] == ' ' || d[i] == ',' || d[i] == '\n' || d[i] == '\t' || d[i] == '\r')) i++;
            int s = i;
            if (i < n && (d[i] == '-' || d[i] == '+')) i++;
            while (i < n && ((d[i] >= '0' && d[i] <= '9') || d[i] == '.')) i++;
            if (i == s) { i++; return 0; }
            float v;
            return float.TryParse(d.Substring(s, i - s), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        static float Dist(float x1, float y1, float x2, float y2) { return (float)Math.Sqrt((x1 - x2) * (x1 - x2) + (y1 - y2) * (y1 - y2)); }
    }

    /// <summary>Catmull-Rom sampling shared by the path helpers and the creature rig.</summary>
    public static class Spline
    {
        /// <summary>Samples the smooth curve through the points; returns x,y pairs.</summary>
        public static float[] Sample(float[] xy, bool closed, int perSegment, float tension = 0.5f)
        {
            int n = xy.Length / 2;
            if (n < 2) return (float[])xy.Clone();
            int segs = closed ? n : n - 1;
            var o = new List<float>(segs * perSegment * 2 + 2);
            float t = tension / 3f * 2f;
            for (int i = 0; i < segs; i++)
            {
                int i0, i1 = i, i2, i3;
                if (closed) { i0 = (i - 1 + n) % n; i2 = (i + 1) % n; i3 = (i + 2) % n; }
                else { i0 = Math.Max(0, i - 1); i2 = i + 1; i3 = Math.Min(n - 1, i + 2); }
                float x1 = xy[i1 * 2], y1 = xy[i1 * 2 + 1], x2 = xy[i2 * 2], y2 = xy[i2 * 2 + 1];
                float k = closed ? t / 2f : 1f / 6f;
                float c1x = x1 + (x2 - xy[i0 * 2]) * k, c1y = y1 + (y2 - xy[i0 * 2 + 1]) * k;
                float c2x = x2 - (xy[i3 * 2] - x1) * k, c2y = y2 - (xy[i3 * 2 + 1] - y1) * k;
                for (int s = 0; s < perSegment; s++)
                {
                    float u = s / (float)perSegment, v = 1 - u;
                    o.Add(v * v * v * x1 + 3 * v * v * u * c1x + 3 * v * u * u * c2x + u * u * u * x2);
                    o.Add(v * v * v * y1 + 3 * v * v * u * c1y + 3 * v * u * u * c2y + u * u * u * y2);
                }
            }
            if (!closed) { o.Add(xy[n * 2 - 2]); o.Add(xy[n * 2 - 1]); }
            return o.ToArray();
        }

        /// <summary>Horizontal extent of a closed polygon at height y. Returns false when the line misses it.</summary>
        public static bool Span(float[] poly, float y, out float left, out float right)
        {
            left = float.MaxValue; right = float.MinValue;
            int n = poly.Length / 2;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float y1 = poly[i * 2 + 1], y2 = poly[j * 2 + 1];
                if ((y1 <= y && y2 > y) || (y2 <= y && y1 > y))
                {
                    float x = poly[i * 2] + (y - y1) / (y2 - y1) * (poly[j * 2] - poly[i * 2]);
                    if (x < left) left = x;
                    if (x > right) right = x;
                }
            }
            return left <= right;
        }

        public static bool Inside(float[] poly, float x, float y)
        {
            bool c = false;
            int n = poly.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float yi = poly[i * 2 + 1], yj = poly[j * 2 + 1];
                if ((yi > y) != (yj > y) && x < (poly[j * 2] - poly[i * 2]) * (y - yi) / (yj - yi) + poly[i * 2]) c = !c;
            }
            return c;
        }
    }

    /// <summary>Backend that only measures: the bounding box of everything that would be painted.</summary>
    public sealed class BoundsBackend : IPainterBackend
    {
        float px0, py0, px1, py1; bool any;
        public float X0 = float.MaxValue, Y0 = float.MaxValue, X1 = float.MinValue, Y1 = float.MinValue;
        public bool Empty { get { return X0 > X1; } }

        void Add(float x, float y)
        {
            if (!any) { px0 = px1 = x; py0 = py1 = y; any = true; return; }
            if (x < px0) px0 = x; if (x > px1) px1 = x; if (y < py0) py0 = y; if (y > py1) py1 = y;
        }
        void Commit(float grow)
        {
            if (!any) return;
            if (px0 - grow < X0) X0 = px0 - grow; if (px1 + grow > X1) X1 = px1 + grow;
            if (py0 - grow < Y0) Y0 = py0 - grow; if (py1 + grow > Y1) Y1 = py1 + grow;
        }
        public void BeginPath() { any = false; }
        public void MoveTo(float x, float y) { Add(x, y); }
        public void LineTo(float x, float y) { Add(x, y); }
        public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y) { Add(c1x, c1y); Add(c2x, c2y); Add(x, y); }
        public void ClosePath() { }
        public void Fill(Col colour) { Commit(0); }
        public void Stroke(Col colour, float width, bool roundCaps) { Commit(width * 0.5f); }
    }

    internal delegate void DrawFn(Painter p);

    /// <summary>Shared palette and layout helpers for the art programs.</summary>
    internal static class Ak
    {
        public static readonly Col Ink = Col.Hex(0x161a22);
        public static readonly Col Hazard = Col.Hex(0xf2c11d);
        public static readonly Col HazardDark = Col.Hex(0x2a2520);
        public static readonly Col Stamp = Col.Hex(0xc8352b);
        public static readonly Col Glow = Col.Hex(0x9be564);
        public static readonly Col Paper = Col.Hex(0xeee6cf);
        public static readonly Col PaperDark = Col.Hex(0xcdbf9c);
        public static readonly Col Steel = Col.Hex(0x9aa7b0);
        public static readonly Col SteelDark = Col.Hex(0x5b6770);
        public static readonly Col SteelLight = Col.Hex(0xcfd8dd);
        public static readonly Col Wood = Col.Hex(0x9a6b3f);
        public static readonly Col WoodDark = Col.Hex(0x6b4527);
        public static readonly Col Bone = Col.Hex(0xf1e7c9);
        public static readonly Col Pink = Col.Hex(0xf29bb4);
        public static readonly Col Red = Col.Hex(0xe2483d);
        public static readonly Col Blue = Col.Hex(0x4fa3e0);
        public static readonly Col Gold = Col.Hex(0xf0c040);
        public static readonly Col Screen = Col.Hex(0x10261f);
        public static readonly Col Void = Col.Hex(0x241538);

        /// <summary>"#rrggbb" (as used by the data tables) to a colour; anything else gives the fallback.</summary>
        public static Col Parse(string hex, Col fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            string s = hex[0] == '#' ? hex.Substring(1) : hex;
            int v;
            if (s.Length != 6 || !int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return fallback;
            return Col.Hex(v);
        }

        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
        public static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Sin(float deg) { return (float)Math.Sin(deg * Math.PI / 180.0); }
        public static float Cos(float deg) { return (float)Math.Cos(deg * Math.PI / 180.0); }
        /// <summary>Sine wave of time: period in seconds, value -1..1; exactly 0 at t = 0.</summary>
        public static float Wave(float t, float period, float phase = 0) { return (float)Math.Sin((t / period + phase) * Math.PI * 2.0) - (float)Math.Sin(phase * Math.PI * 2.0); }
        public static bool Finite(float v) { return !float.IsNaN(v) && !float.IsInfinity(v); }
        public static float Safe(float v, float fallback) { return Finite(v) ? v : fallback; }

        /// <summary>
        /// Draws a figure authored in its own unit space so that it fits the box (0,0)-(w,h): the bounding box
        /// of the still pose is measured first, then the live pose is drawn bottom-aligned and centred.
        /// sizeK (0..1] shrinks the figure about its feet; pad is the margin as a fraction of the box.
        /// </summary>
        public static void FitDraw(Painter p, float w, float h, DrawFn still, DrawFn live, float sizeK = 1f, float pad = 0.05f, float axisPull = 0.5f)
        {
            if (!(w > 0) || !(h > 0) || !Finite(w) || !Finite(h)) return;
            var bb = new BoundsBackend();
            still(new Painter(bb));
            if (bb.Empty) return;
            float bw = Math.Max(1e-3f, bb.X1 - bb.X0), bh = Math.Max(1e-3f, bb.Y1 - bb.Y0);
            float k = Math.Min(w * (1 - 2 * pad) / bw, h * (1 - 2 * pad) / bh) * Clamp(sizeK, 0.2f, 1f);
            // Horizontal anchor: part way between the figure's own axis (x = 0) and the centre of its bounds,
            // so a long tail does not shove the face out of the middle but nothing leaves the box either.
            float mid = (bb.X0 + bb.X1) * 0.5f;
            float ax = Lerp(mid, 0, axisPull);
            float tx = w * 0.5f - ax * k;
            float minTx = w * pad - bb.X0 * k, maxTx = w * (1 - pad) - bb.X1 * k;
            if (minTx <= maxTx) tx = Clamp(tx, minTx, maxTx); else tx = w * 0.5f - mid * k;
            p.Save();
            p.Translate(tx, h * (1 - pad) - bb.Y1 * k);
            p.Scale(k);
            live(p);
            p.Restore();
        }
    }
}
