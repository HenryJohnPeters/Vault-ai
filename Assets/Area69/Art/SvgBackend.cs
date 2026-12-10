using System;
using System.Globalization;
using System.Text;

namespace Area69.Art
{
    /// <summary>
    /// Headless backend: accumulates SVG &lt;path&gt; elements. A Fill immediately followed by a Stroke of
    /// the same, unchanged path becomes a single element. Used for previews, tests and share cards.
    /// </summary>
    public sealed class SvgBackend : IPainterBackend, IGradientBackend
    {
        readonly StringBuilder body = new StringBuilder(4096);
        readonly StringBuilder cur = new StringBuilder(256);
        int version;                 // bumped whenever the current path changes
        // pending element (a fill waiting to see whether a stroke of the same path follows)
        bool pending; int pendingVersion; string pendingD; Col pendingFill;
        int count;

        /// <summary>Number of path elements emitted so far.</summary>
        public int PathCount { get { Flush(); return count; } }

        public void Clear() { body.Length = 0; cur.Length = 0; pending = false; count = 0; version++; }

        public void BeginPath() { cur.Length = 0; version++; }
        public void MoveTo(float x, float y) { cur.Append('M'); Num(x); cur.Append(' '); Num(y); version++; }
        public void LineTo(float x, float y) { cur.Append('L'); Num(x); cur.Append(' '); Num(y); version++; }
        public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y)
        {
            cur.Append('C'); Num(c1x); cur.Append(' '); Num(c1y); cur.Append(' '); Num(c2x); cur.Append(' '); Num(c2y); cur.Append(' '); Num(x); cur.Append(' '); Num(y);
            version++;
        }
        public void ClosePath() { cur.Append('Z'); version++; }

        public void Fill(Col colour)
        {
            Flush();
            if (cur.Length == 0) return;
            pending = true; pendingVersion = version; pendingD = cur.ToString(); pendingFill = colour;
        }

        public void Stroke(Col colour, float width, bool roundCaps)
        {
            if (cur.Length == 0 || !(width > 0)) return;
            if (pending && pendingVersion == version)
            {
                Emit(pendingD, true, pendingFill, true, colour, width, roundCaps);
                pending = false;
                return;
            }
            Flush();
            Emit(cur.ToString(), false, Col.Clear, true, colour, width, roundCaps);
        }

        /// <summary>Emits the current path filled with a gradient defined inline. An HTML page may hold many SVGs and
        /// their ids share one namespace, so the id is a hash of the gradient itself: the same gradient always gets
        /// the same id (and the same definition), so output stays deterministic and a clash is harmless.</summary>
        public void FillGradient(GradientFill g)
        {
            Flush();
            if (cur.Length == 0 || g.cols == null || g.cols.Length == 0) return;
            var def = new StringBuilder();
            if (g.radial) def.Append("<radialGradient id=\"{0}\" gradientUnits=\"userSpaceOnUse\" cx=\"").Append(F(g.x0)).Append("\" cy=\"").Append(F(g.y0)).Append("\" r=\"").Append(F(g.r)).Append("\">");
            else def.Append("<linearGradient id=\"{0}\" gradientUnits=\"userSpaceOnUse\" x1=\"").Append(F(g.x0)).Append("\" y1=\"").Append(F(g.y0)).Append("\" x2=\"").Append(F(g.x1)).Append("\" y2=\"").Append(F(g.y1)).Append("\">");
            for (int i = 0; i < g.cols.Length; i++)
            {
                def.Append("<stop offset=\"").Append(F(g.Stop(i))).Append("\" stop-color=\"").Append(Rgb(g.cols[i])).Append('"');
                if (g.cols[i].a < 0.999f) def.Append(" stop-opacity=\"").Append(F(g.cols[i].a < 0 ? 0 : g.cols[i].a)).Append('"');
                def.Append("/>");
            }
            def.Append(g.radial ? "</radialGradient>" : "</linearGradient>");
            string text = def.ToString();
            uint h = 2166136261u;
            unchecked { for (int i = 0; i < text.Length; i++) { h ^= text[i]; h *= 16777619u; } }
            string id = "a69g" + h.ToString("x8", CultureInfo.InvariantCulture);
            body.Append("<defs>").Append(text.Replace("{0}", id)).Append("</defs>");
            count++;
            body.Append("<path d=\"").Append(cur.ToString()).Append("\" fill=\"url(#").Append(id).Append(")\"/>\n");
        }

        void Flush()
        {
            if (!pending) return;
            pending = false;
            Emit(pendingD, true, pendingFill, false, Col.Clear, 0, false);
        }

        void Emit(string d, bool fill, Col fc, bool stroke, Col sc, float width, bool roundCaps)
        {
            count++;
            body.Append("<path d=\"").Append(d).Append('"');
            if (fill)
            {
                body.Append(" fill=\"").Append(Rgb(fc)).Append('"');
                if (fc.a < 0.999f) body.Append(" fill-opacity=\"").Append(F(fc.a < 0 ? 0 : fc.a)).Append('"');
            }
            else body.Append(" fill=\"none\"");
            if (stroke)
            {
                body.Append(" stroke=\"").Append(Rgb(sc)).Append('"');
                if (sc.a < 0.999f) body.Append(" stroke-opacity=\"").Append(F(sc.a < 0 ? 0 : sc.a)).Append('"');
                body.Append(" stroke-width=\"").Append(F(width)).Append("\" stroke-linejoin=\"round\" stroke-linecap=\"").Append(roundCaps ? "round" : "butt").Append('"');
            }
            body.Append("/>\n");
        }

        /// <summary>The path elements only (for embedding in a larger document).</summary>
        public string Inner() { Flush(); return body.ToString(); }

        /// <summary>A complete SVG document of the given size.</summary>
        public string ToSvg(float w, float h)
        {
            Flush();
            var sb = new StringBuilder(body.Length + 200);
            sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"").Append(F(w)).Append("\" height=\"").Append(F(h))
              .Append("\" viewBox=\"0 0 ").Append(F(w)).Append(' ').Append(F(h)).Append("\">\n");
            sb.Append(body);
            sb.Append("</svg>\n");
            return sb.ToString();
        }

        void Num(float v) { cur.Append(F(v)); }

        static string F(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return "0";
            double r = Math.Round(v, 2);
            if (r == 0) return "0";      // avoids "-0"
            return r.ToString("0.##", CultureInfo.InvariantCulture);
        }

        static string Rgb(Col c)
        {
            int R = B(c.r), G = B(c.g), Bl = B(c.b);
            return "#" + R.ToString("x2", CultureInfo.InvariantCulture) + G.ToString("x2", CultureInfo.InvariantCulture) + Bl.ToString("x2", CultureInfo.InvariantCulture);
        }
        static int B(float v) { return (int)Math.Round((v < 0 ? 0 : v > 1 ? 1 : v) * 255); }
    }
}
