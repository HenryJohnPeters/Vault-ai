using Area69.Art;
using UnityEngine;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// IPainterBackend over UI Toolkit's Painter2D (valid only inside generateVisualContent).
    /// Col is plain sRGB 0..1 and is passed straight through as a UnityEngine.Color: the project is
    /// set to the Gamma colour space (see ProjectSetup) so UI colours are what-you-see-is-what-you-get.
    ///
    /// The contract says the path stays current after Fill / Stroke (fill then outline is the house
    /// style, and a path may even be extended after it was drawn). Whether Painter2D keeps its path
    /// after a draw call is native behaviour that could not be verified when this was written, so the
    /// backend does not rely on it: path commands are recorded, and any draw after the first one on a
    /// path rebuilds the path from the record before drawing. That is correct under either behaviour
    /// and only costs re-submitting a few points.
    /// </summary>
    public sealed class UnityPainterBackend : IPainterBackend
    {
        const float OpMove = 0f, OpLine = 1f, OpCubic = 2f, OpClose = 3f;

        Painter2D p;
        float ox, oy;

        float[] rec = new float[256];       // op, args... (absolute, offset already applied)
        int recLen;
        bool drawn;                         // the recorded path has been filled / stroked at least once

        /// <summary>Binds the painter for one paint; (offsetX, offsetY) is the element's content origin.</summary>
        public void Bind(Painter2D painter, float offsetX, float offsetY)
        {
            p = painter; ox = offsetX; oy = offsetY;
            recLen = 0; drawn = false;
            if (p != null) { p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; }
        }

        public void Unbind() { p = null; recLen = 0; drawn = false; }

        public static Color ToColor(Col c) { return new Color(c.r, c.g, c.b, c.a); }

        public void BeginPath()
        {
            recLen = 0; drawn = false;
            if (p != null) p.BeginPath();
        }

        public void MoveTo(float x, float y)
        {
            x += ox; y += oy;
            Push(OpMove, x, y);
            if (p != null && !drawn) p.MoveTo(new Vector2(x, y));
        }

        public void LineTo(float x, float y)
        {
            x += ox; y += oy;
            Push(OpLine, x, y);
            if (p != null && !drawn) p.LineTo(new Vector2(x, y));
        }

        public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y)
        {
            c1x += ox; c1y += oy; c2x += ox; c2y += oy; x += ox; y += oy;
            Need(7);
            rec[recLen++] = OpCubic;
            rec[recLen++] = c1x; rec[recLen++] = c1y; rec[recLen++] = c2x; rec[recLen++] = c2y; rec[recLen++] = x; rec[recLen++] = y;
            if (p != null && !drawn) p.BezierCurveTo(new Vector2(c1x, c1y), new Vector2(c2x, c2y), new Vector2(x, y));
        }

        public void ClosePath()
        {
            Need(1);
            rec[recLen++] = OpClose;
            if (p != null && !drawn) p.ClosePath();
        }

        public void Fill(Col colour)
        {
            if (p == null || recLen == 0) return;
            if (!(colour.a > 0f)) return;
            Prepare();
            p.fillColor = ToColor(colour);
            p.Fill(FillRule.NonZero);
        }

        public void Stroke(Col colour, float width, bool roundCaps)
        {
            if (p == null || recLen == 0) return;
            if (!(colour.a > 0f) || !(width > 0f)) return;
            Prepare();
            p.strokeColor = ToColor(colour);
            p.lineWidth = width;
            p.lineJoin = LineJoin.Round;
            p.lineCap = roundCaps ? LineCap.Round : LineCap.Butt;
            p.Stroke();
        }

        /// <summary>First draw on a path: it is already in the painter. Later draws: rebuild it from the record.</summary>
        void Prepare()
        {
            if (!drawn) { drawn = true; return; }
            p.BeginPath();
            int i = 0;
            while (i < recLen)
            {
                float op = rec[i++];
                if (op == OpMove) { p.MoveTo(new Vector2(rec[i], rec[i + 1])); i += 2; }
                else if (op == OpLine) { p.LineTo(new Vector2(rec[i], rec[i + 1])); i += 2; }
                else if (op == OpCubic)
                {
                    p.BezierCurveTo(new Vector2(rec[i], rec[i + 1]), new Vector2(rec[i + 2], rec[i + 3]), new Vector2(rec[i + 4], rec[i + 5]));
                    i += 6;
                }
                else p.ClosePath();
            }
        }

        void Push(float op, float x, float y)
        {
            Need(3);
            rec[recLen++] = op; rec[recLen++] = x; rec[recLen++] = y;
        }

        void Need(int n)
        {
            if (recLen + n <= rec.Length) return;
            var bigger = new float[Mathf.Max(rec.Length * 2, recLen + n)];
            System.Array.Copy(rec, bigger, recLen);
            rec = bigger;
        }
    }
}
