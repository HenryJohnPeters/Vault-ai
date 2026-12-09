using Area69.Art;
using UnityEngine;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// IPainterBackend over UI Toolkit's Painter2D (valid only inside generateVisualContent).
    /// Col is plain sRGB 0..1 and is passed straight through as a UnityEngine.Color: the project is
    /// set to the Gamma colour space (see ProjectSetup) so UI colours are what-you-see-is-what-you-get.
    /// </summary>
    public sealed class UnityPainterBackend : IPainterBackend
    {
        Painter2D p;
        float ox, oy;

        /// <summary>Binds the painter for one paint; (offsetX, offsetY) is the element's content origin.</summary>
        public void Bind(Painter2D painter, float offsetX, float offsetY)
        {
            p = painter; ox = offsetX; oy = offsetY;
            if (p != null) { p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; }
        }

        public void Unbind() { p = null; }

        public static Color ToColor(Col c) { return new Color(c.r, c.g, c.b, c.a); }

        public void BeginPath() { if (p != null) p.BeginPath(); }
        public void MoveTo(float x, float y) { if (p != null) p.MoveTo(new Vector2(x + ox, y + oy)); }
        public void LineTo(float x, float y) { if (p != null) p.LineTo(new Vector2(x + ox, y + oy)); }

        public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y)
        {
            if (p != null) p.BezierCurveTo(new Vector2(c1x + ox, c1y + oy), new Vector2(c2x + ox, c2y + oy), new Vector2(x + ox, y + oy));
        }

        public void ClosePath() { if (p != null) p.ClosePath(); }

        public void Fill(Col colour)
        {
            if (p == null || !(colour.a > 0f)) return;
            p.fillColor = ToColor(colour);
            p.Fill(FillRule.NonZero);
        }

        public void Stroke(Col colour, float width, bool roundCaps)
        {
            if (p == null || !(colour.a > 0f) || !(width > 0f)) return;
            p.strokeColor = ToColor(colour);
            p.lineWidth = width;
            p.lineJoin = LineJoin.Round;
            p.lineCap = roundCaps ? LineCap.Round : LineCap.Butt;
            p.Stroke();
        }
    }
}
