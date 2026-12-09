using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  Icons. Authored on a 24 x 24 grid with a two-unit margin, in three inks only:
    //    c  the colour the caller asked for,
    //    d  a "cut" tone derived from it (dark on a light icon, light on a dark one) for
    //       holes and inner detail, so icons work on any background without knockouts,
    //    one fixed accent per icon, at most.
    //  Shapes are chunky and strokes are two units or more so everything survives 24 px.
    // =====================================================================================

    public static partial class IconArt
    {
        static readonly Col Green = Col.Hex(0x9be564), Violet = Col.Hex(0xb48cf2);

        static readonly Dictionary<string, Action<G>> Glyphs = Build();

        /// <summary>Every icon id this class can draw (case-sensitive: RAD is the element, rad the status).</summary>
        public static IEnumerable<string> Ids { get { return Glyphs.Keys; } }

        static Action<G> Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Action<G> fn;
            if (Glyphs.TryGetValue(id, out fn)) return fn;
            if (Glyphs.TryGetValue(id.ToLowerInvariant(), out fn)) return fn;
            return null;
        }

        internal static bool HasImpl(string iconId) { return Find(iconId) != null; }

        internal static void DrawImpl(Painter p, float w, float h, string iconId, Col colour)
        {
            if (p == null || !(w > 0) || !(h > 0) || !Ak.Finite(w) || !Ak.Finite(h)) return;
            float s = Math.Min(w, h) / 24f;
            p.Save(); p.Translate((w - 24 * s) * 0.5f, (h - 24 * s) * 0.5f); p.Scale(s);
            var fn = Find(iconId);
            if (fn == null) p.Circle(12, 12, 5, colour);          // unknown id: a neutral dot
            else fn(new G(p, colour));
            p.Restore();
        }

        internal sealed class G
        {
            public readonly Painter p; public readonly Col c, d;
            public G(Painter painter, Col colour)
            {
                p = painter; c = colour;
                float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
                d = lum > 0.45f ? c.Dark(0.74f) : c.Light(0.74f);
            }
            public void B() { p.Begin(); }
            public void F() { p.Fill(c); }
            public void S(float w = 2.2f) { p.Stroke(c, w); }
            public void Fd() { p.Fill(d); }
            public void Sd(float w = 1.5f) { p.Stroke(d, w); }
            /// <summary>The accent, unless the icon itself has been asked for in (nearly) that colour: then the cut tone keeps it visible.</summary>
            Col Acc(Col k)
            {
                if (Math.Abs(k.r - c.r) + Math.Abs(k.g - c.g) + Math.Abs(k.b - c.b) < 0.3f) k = new Col(d.r, d.g, d.b, k.a);
                k.a *= c.a; return k;
            }
            public void Fa(Col k) { p.Fill(Acc(k)); }
            public void Sa(Col k, float w = 2f) { p.Stroke(Acc(k), w); }
            public void L(params float[] xy) { p.AddLines(xy); }
            public void Arrow(float deg)
            {
                p.Save(); p.Translate(12, 12); p.Rotate(deg);
                B(); L(0, 7.5f, 0, -6.5f); L(-6, -1, 0, -7.5f, 6, -1); S(3f);
                p.Restore();
            }
            public void Trefoil(float cx, float cy, float r0, float r1)
            {
                p.AddRingSeg(cx, cy, r0, r1, 60, 120); p.AddRingSeg(cx, cy, r0, r1, 180, 240); p.AddRingSeg(cx, cy, r0, r1, 300, 360);
            }
            public void Sword()
            {
                B(); p.AddPoly(-1.6f, 4, -1.6f, -8.5f, 0, -11, 1.6f, -8.5f, 1.6f, 4); p.AddRect(-4.5f, 4, 9, 2.2f, 1); p.AddRect(-1.1f, 6, 2.2f, 4); p.AddCircle(0, 10.3f, 1.6f); F();
            }
            public void Bust(float x, float y, float k, Col col)
            {
                B(); p.AddCircle(x, y, 4.2f * k);
                p.MoveTo(x - 8 * k, y + 12.5f * k); p.CubicTo(x - 8 * k, y + 5 * k, x - 4 * k, y + 5.4f * k, x, y + 5.4f * k); p.CubicTo(x + 4 * k, y + 5.4f * k, x + 8 * k, y + 5 * k, x + 8 * k, y + 12.5f * k); p.Close();
                p.Fill(col);
            }
            public void Page(Col header)
            {
                B(); p.AddRect(3.5f, 5.5f, 17, 15.5f, 2); F();
                B(); p.AddRect(3.5f, 5.5f, 17, 4.6f, 2); p.AddRect(3.5f, 8, 17, 2.1f); Fa(header);
                B(); p.AddRect(7, 3, 2.2f, 5, 1.1f); p.AddRect(14.8f, 3, 2.2f, 5, 1.1f); F();
            }
            public void Face()
            {
                B(); p.AddCircle(12, 12, 9.6f); F();
            }
        }

        static Dictionary<string, Action<G>> Build()
        {
            var m = new Dictionary<string, Action<G>>(StringComparer.Ordinal);

            // ------------------------------------------------------------- resources
            m["food"] = g =>
            {
                var p = g.p;
                g.B(); p.AddBlob(0.5f, 12, 8.4f, 16.5f, 6.6f, 20, 10.5f, 19, 16.5f, 15.2f, 20.6f, 12, 19.6f, 8.8f, 20.6f, 5, 16.5f, 4, 10.5f, 7.5f, 6.6f); g.F();
                g.B(); g.L(12, 8.6f, 12.8f, 4.4f); g.S(1.8f);
                g.B(); p.AddEllipseRot(16, 4.6f, 2.8f, 1.5f, -25); g.Fa(Green);
                g.B(); p.AddArc(12, 13.5f, 5.4f, 185, 245); g.Sd(1.4f);
            };
            m["water"] = g =>
            {
                g.B(); g.p.AddDrop(12, 21, 7, 18.5f); g.F();
                g.B(); g.p.AddArc(12, 14, 4, 95, 170); g.Sd(1.6f);
            };
            m["scrap"] = g =>
            {
                var p = g.p;
                g.B(); p.AddNgon(9.5f, 13.5f, 7.6f, 6, 0); g.F();
                g.B(); p.AddCircle(9.5f, 13.5f, 3.1f); g.Fd();
                g.B(); p.AddPoly(15, 3, 21, 2.5f, 19, 8); p.AddPoly(19.5f, 11, 22, 15.5f, 18, 14.5f); g.F();
            };
            m["materials"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(2.5f, 13.5f, 9, 6.5f, 1.2f); p.AddRect(12.5f, 13.5f, 9, 6.5f, 1.2f); p.AddRect(7.5f, 5.5f, 9, 6.5f, 1.2f); g.F();
                g.B(); g.L(9.5f, 7.6f, 14.5f, 7.6f); g.L(4.5f, 15.6f, 9.5f, 15.6f); g.L(14.5f, 15.6f, 19.5f, 15.6f); g.Sd(1.2f);
            };
            m["vouchers"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12, 12); p.Rotate(-12);
                g.B(); p.AddRect(-9.6f, -5.6f, 19.2f, 11.2f, 1.6f); g.F();
                g.B(); p.AddCircle(-9.6f, 0, 1.9f); p.AddCircle(9.6f, 0, 1.9f); g.Fd();
                g.B(); g.L(-4.6f, -3.6f, -4.6f, -1.6f); g.L(-4.6f, 1.6f, -4.6f, 3.6f); g.Sd(1.2f);
                g.B(); p.AddStar(2, 0, 3.8f, 1.6f, 5); g.Fa(Ak.Gold);
                p.Restore();
            };
            m["data"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(4, 6, 16, 12); p.AddEllipse(12, 6, 8, 3.2f); p.AddEllipse(12, 18, 8, 3.2f); g.F();
                g.B(); p.AddCurve(4, 10.2f, 8, 12.6f, 12, 13.2f, 16, 12.6f, 20, 10.2f); p.AddCurve(4, 14.6f, 8, 17, 12, 17.6f, 16, 17, 20, 14.6f); g.Sd(1.4f);
                g.B(); p.AddEllipse(12, 6, 5, 1.5f); g.Fd();
            };
            Action<G> dna = g =>
            {
                var p = g.p;
                var a = new float[20]; var b = new float[20];
                for (int i = 0; i < 10; i++) { float y = 2.5f + i * 19f / 9f, s = 5.4f * Ak.Sin(i * 40f); a[i * 2] = 12 + s; a[i * 2 + 1] = y; b[i * 2] = 12 - s; b[i * 2 + 1] = y; }
                g.B(); for (int i = 1; i < 9; i += 1) { if (i == 4 || i == 5) continue; p.MoveTo(a[i * 2], a[i * 2 + 1]); p.LineTo(b[i * 2], b[i * 2 + 1]); } g.S(1.3f);
                g.B(); p.AddCurve(a); g.S(2.4f);
                g.B(); p.AddCurve(b); g.Sa(Green, 2.4f);
            };
            m["dna"] = dna;
            m["biomass"] = g =>
            {
                var p = g.p;
                g.B(); p.AddBlob(0.5f, 3.5f, 15.5f, 6, 9.5f, 11, 8, 14, 10.5f, 19, 9.5f, 21, 15.5f, 18, 20.5f, 7, 20.5f); g.F();
                g.B(); p.AddCircle(9, 13.5f, 1.9f); p.AddCircle(15.5f, 15.5f, 1.4f); g.Fd();
                g.B(); p.AddCircle(16.5f, 4.5f, 2); p.AddCircle(8, 4, 1.3f); g.Fa(Green);
            };
            m["circuits"] = g =>
            {
                var p = g.p;
                g.B(); for (int i = 0; i < 3; i++) { float v = 8.5f + i * 3.5f; g.L(v, 2.5f, v, 21.5f); g.L(2.5f, v, 21.5f, v); } p.Stroke(g.c, 1.8f, false);
                g.B(); p.AddRect(5.5f, 5.5f, 13, 13, 2); g.F();
                g.B(); p.AddRect(9.2f, 9.2f, 5.6f, 5.6f, 1); g.Fd();
            };
            m["medicine"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12, 12); p.Rotate(-45);
                g.B(); p.AddRect(-9.5f, -4.6f, 19, 9.2f, 4.6f); g.F();
                g.B(); p.AddRect(0, -4.6f, 9.5f, 9.2f, 4.6f); p.AddRect(0, -4.6f, 4.6f, 9.2f); g.Fa(Ak.Red);
                g.B(); g.L(-6, -2, -2.4f, -2); g.Sd(1.3f);
                p.Restore();
            };
            m["ammo"] = g =>
            {
                var p = g.p;
                g.B(); for (int i = 0; i < 3; i++) { float x = 5.5f + i * 6.5f; p.AddEllipse(x, 8.6f, 2.4f, 5.6f); p.AddRect(x - 2.4f, 9, 4.8f, 11.5f, 0.8f); } g.F();
                g.B(); for (int i = 0; i < 3; i++) p.AddRect(3.1f + i * 6.5f, 16.4f, 4.8f, 1.5f); g.Fd();
            };

            // ------------------------------------------------------------- room categories
            m["infra"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(1.5f, 13.5f, 21, 6, 1); p.AddRect(5.5f, 12, 2.6f, 9, 0.8f); p.AddRect(15.9f, 12, 2.6f, 9, 0.8f); p.AddRect(11, 7, 2, 7); g.F();
                g.B(); p.AddRect(6.5f, 4.2f, 11, 3.2f, 1.6f); g.Fa(Ak.Red);
            };
            m["science"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRoundPoly(1.4f, 9.6f, 3.5f, 14.4f, 3.5f, 14.4f, 9, 20.4f, 19.4f, 18.8f, 21.5f, 5.2f, 21.5f, 3.6f, 19.4f, 9.6f, 9); p.AddRect(8.4f, 2.4f, 7.2f, 2.2f, 1.1f); g.F();
                g.B(); p.AddPoly(7.4f, 14.6f, 16.6f, 14.6f, 18.8f, 19.2f, 18, 20.2f, 6, 20.2f, 5.2f, 19.2f); g.Fa(Green);
                g.B(); p.AddCircle(11, 11.6f, 1); p.AddCircle(13, 8.6f, 0.8f); g.Fd();
            };
            m["military"] = g =>
            {
                g.B(); for (int i = 0; i < 3; i++) { float y = 4.5f + i * 5.6f; g.L(4.5f, y + 4.5f, 12, y, 19.5f, y + 4.5f); } g.S(2.8f);
            };
            m["life"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(3.5f, 9, 13, 11.5f, 2.4f); g.F();
                g.B(); p.AddArc(16.5f, 14.5f, 3.6f, -80, 80); g.S(2f);
                g.B(); p.AddCurve(7.5f, 6.6f, 8.6f, 5, 7.5f, 3.4f, 8.6f, 1.8f); p.AddCurve(12, 6.6f, 13.1f, 5, 12, 3.4f, 13.1f, 1.8f); g.S(1.5f);
                g.B(); p.AddHeart(10, 14.4f, 3); g.Fa(Ak.Pink);
            };

            // ------------------------------------------------------------- elements
            m["RAD"] = g => { g.B(); g.Trefoil(12, 12, 3.6f, 10.4f); g.p.AddCircle(12, 12, 2.1f); g.F(); };
            m["MOIST"] = g =>
            {
                var p = g.p;
                g.B(); p.AddDrop(12, 10.5f, 3.4f, 9); g.F();
                g.B(); p.AddCurve(2.5f, 15, 5.5f, 13.4f, 9, 15, 12.5f, 16.6f, 15.5f, 15, 18.5f, 13.4f, 21.5f, 15); p.AddCurve(2.5f, 20, 5.5f, 18.4f, 9, 20, 12.5f, 21.6f, 15.5f, 20, 18.5f, 18.4f, 21.5f, 20); g.S(2.2f);
            };
            m["SPARK"] = g => { g.B(); g.p.AddBolt(12, 12, 13, 20.5f); g.F(); };
            m["MIND"] = g =>
            {
                var p = g.p;
                g.B(); p.MoveTo(2.5f, 14); p.QuadTo(2.5f, 14, 12, 5.5f, 21.5f, 14); p.QuadTo(21.5f, 14, 12, 22.5f, 2.5f, 14); p.Close(); g.F();
                g.B(); p.AddCircle(12, 14, 3.8f); g.Fd();
                g.B(); p.AddCircle(12, 14, 1.7f); g.Fa(Violet);
                g.B(); g.L(12, 1.5f, 12, 4); g.L(5.6f, 3.6f, 7, 5.8f); g.L(18.4f, 3.6f, 17, 5.8f); g.S(1.8f);
            };
            m["FLESH"] = g =>
            {
                var p = g.p;
                g.B(); g.L(14, 14, 19, 19); g.S(2.8f);
                g.B(); p.AddEllipseRot(9.6f, 9.6f, 7.4f, 5.8f, -40); p.AddCircle(18.4f, 20.6f, 1.8f); p.AddCircle(20.6f, 18.4f, 1.8f); g.F();
                g.B(); p.AddArc(9.4f, 9.4f, 3.8f, 170, 255); g.Sd(1.4f);
            };
            m["STEEL"] = g =>
            {
                g.B(); g.p.AddRoundPoly(0.7f, 1.8f, 7.6f, 8, 5.6f, 21.5f, 5.6f, 21.5f, 10, 15.2f, 11.8f, 15.2f, 14.6f, 18.4f, 17.6f, 18.4f, 20.4f, 5.6f, 20.4f, 5.6f, 17.6f, 8.8f, 14.6f, 8.8f, 11.8f, 6, 10.6f); g.F();
                g.B(); g.L(9.5f, 7.8f, 19, 7.8f); g.Sd(1.2f);
            };
            m["VOID"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRingSeg(12, 12, 5.6f, 8, 20, 165); p.AddRingSeg(12, 12, 5.6f, 8, 200, 345); g.F();
                g.B(); p.AddArc(12, 12, 10.6f, 290, 350); p.AddArc(12, 12, 10.6f, 110, 170); g.S(1.7f);
                g.B(); p.AddCircle(12, 12, 3.3f); g.Fa(Violet);
            };
            m["ADMIN"] = g =>
            {
                var p = g.p;
                g.B(); p.AddCircle(12, 5.4f, 3.6f); p.AddPoly(10.4f, 7.6f, 13.6f, 7.6f, 15.4f, 13.6f, 8.6f, 13.6f); p.AddRect(4.2f, 13.4f, 15.6f, 4.4f, 1.2f); g.F();
                g.B(); p.AddRect(4.6f, 19.6f, 14.8f, 2, 1); g.Fa(Ak.Stamp);
            };

            // ------------------------------------------------------------- item slots
            m["weapon"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(2.5f, 7, 15, 5.4f, 1.6f); p.AddRect(17, 8.4f, 3.2f, 2.6f); p.AddPoly(4.4f, 12, 10, 12, 8.4f, 20.6f, 3.6f, 20.6f); p.AddPoly(5.5f, 7.2f, 8.6f, 3.4f, 12, 7.2f); g.F();
                g.B(); p.AddArc(11.6f, 12.4f, 2.6f, 0, 170); g.S(1.4f);
                g.B(); p.AddCircle(21.2f, 9.7f, 1.7f); g.Fa(Green);
                g.B(); g.L(12.4f, 9.7f, 15, 9.7f); g.Sd(1.3f);
            };
            m["armour"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRoundPoly(1.1f, 6, 3, 9.2f, 3, 12, 6.4f, 14.8f, 3, 18, 3, 21.4f, 8, 18.6f, 10.2f, 18.6f, 21, 5.4f, 21, 5.4f, 10.2f, 2.6f, 8); g.F();
                g.B(); g.L(12, 9, 12, 20.4f); g.Sd(1.3f);
                g.B(); p.AddRect(7.2f, 13, 3.2f, 2.6f, 0.5f); p.AddRect(13.6f, 13, 3.2f, 2.6f, 0.5f); g.Fd();
            };
            m["gadget"] = g =>
            {
                var p = g.p;
                g.B(); g.L(9.4f, 7, 9.4f, 2.4f); g.S(2f);
                g.B(); p.AddRect(6.8f, 6.8f, 10.4f, 14.6f, 2); g.F();
                g.B(); p.AddRect(8.8f, 9, 6.4f, 3.6f, 0.6f); p.AddCircle(10, 15.4f, 1); p.AddCircle(14, 15.4f, 1); p.AddCircle(10, 18.4f, 1); p.AddCircle(14, 18.4f, 1); g.Fd();
                g.B(); p.AddCircle(14.8f, 4.2f, 1.5f); g.Fa(Ak.Red);
            };
            m["cyber"] = g =>
            {
                var p = g.p;
                g.B(); g.L(1.5f, 12, 4, 12); g.L(20, 12, 22.5f, 12); g.S(1.8f);
                g.B(); p.AddNgon(12, 12, 9.4f, 6, 0); g.F();
                g.B(); p.AddCircle(12, 12, 5.4f); g.Fd();
                g.B(); p.AddCircle(12, 12, 2.6f); g.Fa(Ak.Red);
            };
            m["gear"] = g =>
            {
                var p = g.p;
                g.B(); p.AddEllipse(12, 9.4f, 8.4f, 4.8f); g.S(3f);
                g.B(); p.AddCircle(5.6f, 12.2f, 0.9f); p.AddCircle(18.4f, 12.2f, 0.9f); p.AddCircle(8.4f, 5.6f, 0.9f); p.AddCircle(15.6f, 5.6f, 0.9f); g.Fd();
                g.B(); p.AddCircle(12, 18, 3.2f); g.Fa(Ak.Gold);
            };

            // ------------------------------------------------------------- catalyst kinds
            m["biological"] = g =>
            {
                var p = g.p;
                g.B(); g.L(5.4f, 7, 3, 4.6f); g.L(18.6f, 6, 20.6f, 3.6f); g.L(19.6f, 16.6f, 22, 18.6f); g.L(6.4f, 18.4f, 4, 21); g.S(1.7f);
                g.B(); p.AddBlob(0.5f, 4.6f, 12, 7, 6.4f, 13, 4.8f, 18.8f, 8, 19.4f, 15, 14, 19.4f, 7, 18); g.F();
                g.B(); p.AddCircle(10.6f, 11, 2.7f); p.AddCircle(15.4f, 13.6f, 1.2f); p.AddCircle(10.4f, 15.8f, 1); g.Fd();
            };
            m["radioactive"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(5, 3.5f, 14, 17.5f, 2.2f); p.AddRect(4.2f, 6.4f, 15.6f, 1.8f, 0.9f); p.AddRect(4.2f, 16.4f, 15.6f, 1.8f, 0.9f); g.F();
                g.B(); p.AddCircle(12, 12.2f, 3.9f); g.Fd();
                g.B(); g.Trefoil(12, 12.2f, 1, 3.4f); g.Fa(Ak.Hazard);
            };
            m["environmental"] = g =>
            {
                var p = g.p;
                g.B(); g.L(5, 19, 2.6f, 21.6f); g.S(2f);
                g.B(); p.MoveTo(4.4f, 19.6f); p.QuadTo(4.4f, 19.6f, 3, 5.6f, 20.5f, 3.5f); p.QuadTo(20.5f, 3.5f, 19.4f, 20, 4.4f, 19.6f); p.Close(); g.F();
                g.B(); g.L(6, 18, 16.5f, 7.5f); g.L(9.6f, 14.4f, 9.4f, 9.6f); g.L(12.6f, 11.4f, 17, 11.6f); g.Sd(1.3f);
            };
            m["cybernetic"] = g =>
            {
                var p = g.p;
                g.B(); p.AddCurve(12, 17, 12, 20, 15, 21.4f, 19.5f, 20.8f); g.S(2f);
                g.B(); p.AddRect(8.6f, 3, 2.2f, 6.6f, 0.7f); p.AddRect(13.2f, 3, 2.2f, 6.6f, 0.7f); p.AddRoundPoly(1.5f, 6.6f, 8.6f, 17.4f, 8.6f, 17.4f, 13.8f, 14.2f, 17.6f, 9.8f, 17.6f, 6.6f, 13.8f); g.F();
                g.B(); p.AddBolt(12, 12.8f, 4, 6.4f); g.Fd();
            };
            m["admin"] = g =>
            {
                var p = g.p;
                g.B(); p.AddPoly(9.4f, 2.6f, 14.6f, 2.6f, 13.6f, 6.8f, 10.4f, 6.8f); p.AddPoly(10.4f, 7.6f, 13.6f, 7.6f, 16.2f, 17.4f, 12, 21.8f, 7.8f, 17.4f); g.F();
                g.B(); g.L(9.8f, 11.4f, 14.4f, 13.4f); g.L(8.9f, 15, 15, 17.6f); g.Sd(1.4f);
            };
            m["rare"] = g =>
            {
                var p = g.p;
                g.B(); p.AddPoly(7, 4.5f, 17, 4.5f, 21.5f, 10, 12, 21.5f, 2.5f, 10); g.F();
                g.B(); g.L(2.5f, 10, 21.5f, 10); g.L(7, 4.5f, 9.4f, 10, 12, 21.5f); g.L(17, 4.5f, 14.6f, 10, 12, 21.5f); g.Sd(1.2f);
                g.B(); p.AddSparkle(19.6f, 4.2f, 3.2f); g.Fa(Ak.Gold);
            };
            m["serum"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12, 12); p.Rotate(45);
                g.B(); g.L(0, -6, 0, -10.4f); g.L(-3, -10.6f, 3, -10.6f); g.L(-4.6f, -6, 4.6f, -6); g.S(1.9f);
                g.B(); g.L(0, 5, 0, 10.8f); g.S(1.4f);
                g.B(); p.AddRect(-3.1f, -6, 6.2f, 11.4f, 1.2f); g.F();
                g.B(); p.AddRect(-1.8f, -1.6f, 3.6f, 5.8f, 0.5f); g.Fa(Green);
                p.Restore();
            };

            // ------------------------------------------------------------- factions
            m["ai"] = g =>
            {
                var p = g.p;
                g.B(); p.AddNgon(12, 12, 10.4f, 4); g.F();
                g.B(); p.MoveTo(5.6f, 12); p.QuadTo(5.6f, 12, 12, 6.6f, 18.4f, 12); p.QuadTo(18.4f, 12, 12, 17.4f, 5.6f, 12); p.Close(); g.Fd();
                g.B(); p.AddCircle(12, 12, 2.3f); g.Fa(Ak.Red);
            };
            m["aliens"] = g =>
            {
                var p = g.p;
                g.B(); p.AddBlob(0.5f, 12, 2.5f, 18.6f, 5, 20.4f, 11, 16.4f, 18.4f, 12, 21.6f, 7.6f, 18.4f, 3.6f, 11, 5.4f, 5); g.F();
                g.B(); p.AddEllipseRot(8.3f, 11.4f, 2.3f, 3.7f, -28); p.AddEllipseRot(15.7f, 11.4f, 2.3f, 3.7f, 28); g.Fd();
                g.B(); g.L(10.6f, 17.4f, 13.4f, 17.4f); g.Sd(1.1f);
            };
            m["humans"] = g =>
            {
                var p = g.p;
                g.Bust(12, 9.4f, 1.02f, g.c);
                g.B(); p.AddSector(12, 8.4f, 4.9f, 180, 360); p.AddRect(11, 7.2f, 8.6f, 1.8f, 0.9f); g.Fd();
                g.B(); p.AddStar(12, 18.4f, 2.2f, 0.95f, 5); g.Fa(Ak.Gold);
            };
            m["wild"] = g =>
            {
                var p = g.p;
                g.B(); p.AddBlob(0.5f, 6.8f, 17, 9, 13, 12, 11.8f, 15, 13, 17.2f, 17, 14.6f, 20.4f, 9.4f, 20.4f);
                p.AddEllipse(4.6f, 10.8f, 2.1f, 2.9f); p.AddEllipse(9.2f, 6.2f, 2.1f, 2.9f); p.AddEllipse(14.8f, 6.2f, 2.1f, 2.9f); p.AddEllipse(19.4f, 10.8f, 2.1f, 2.9f); g.F();
            };

            // ------------------------------------------------------------- statuses
            m["poison"] = g =>
            {
                var p = g.p;
                g.B(); p.AddCircle(11, 14.6f, 7); p.AddRect(9, 4.4f, 4, 5); p.AddRect(8.2f, 2.6f, 5.6f, 2.6f, 0.9f); g.F();
                g.B(); g.L(8.6f, 12.2f, 13.4f, 17); g.L(13.4f, 12.2f, 8.6f, 17); g.Sd(1.9f);
                g.B(); p.AddDrop(20, 9.4f, 1.8f, 5); p.AddCircle(19.4f, 13.6f, 1.1f); g.Fa(Green);
            };
            m["rad"] = g =>
            {
                var p = g.p;
                g.B();
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60 - 90;
                    g.L(12 + 5.8f * Ak.Cos(a), 12 + 5.8f * Ak.Sin(a), 12 + 7.6f * Ak.Cos(a + 11), 12 + 7.6f * Ak.Sin(a + 11), 12 + 8.8f * Ak.Cos(a - 9), 12 + 8.8f * Ak.Sin(a - 9), 12 + 10.6f * Ak.Cos(a), 12 + 10.6f * Ak.Sin(a));
                }
                g.Sa(Green, 1.7f);
                g.B(); p.AddCircle(12, 12, 4); g.F();
                g.B(); p.AddCircle(12, 12, 1.5f); g.Fd();
            };
            m["bleed"] = g =>
            {
                var p = g.p;
                g.B(); p.AddDrop(8.6f, 20.6f, 5.4f, 14.5f); g.F();
                g.B(); p.AddArc(8.6f, 15.2f, 3, 100, 170); g.Sd(1.3f);
                g.B(); p.AddDrop(17.6f, 10.6f, 2.6f, 7); p.AddDrop(18.4f, 20.6f, 1.9f, 5.2f); g.Fa(Ak.Red);
            };
            m["burn"] = g =>
            {
                var p = g.p;
                g.B(); p.AddD("M12 2 C13 7 19.5 9 19.5 15 C19.5 19 16 21.6 12 21.6 C8 21.6 4.5 19 4.5 15 C4.5 12 6.6 10.4 7.6 7.8 C8.8 10 10.4 10.4 10.4 8.8 C10.4 6 11 4 12 2 Z"); g.F();
                g.B(); p.AddDrop(12, 20, 3.3f, 8.6f); g.Fa(Ak.Hazard);
            };
            m["shock"] = g =>
            {
                var p = g.p;
                g.B(); p.AddStar(12, 12, 10.8f, 6.2f, 8, -79); g.F();
                g.B(); p.AddBolt(12, 12, 6, 10.4f); g.Fd();
            };
            m["disrupt"] = g =>
            {
                var p = g.p;
                g.B(); p.AddArc(12, 19.5f, 5.6f, 222, 318); p.AddArc(12, 19.5f, 10, 222, 318); p.AddArc(12, 19.5f, 14.4f, 228, 312); g.S(2.2f);
                g.B(); p.AddCircle(12, 19.5f, 1.9f); g.F();
                g.B(); g.L(5, 3.5f, 19.5f, 21); g.Sa(Ak.Red, 2.3f);
            };
            m["pin"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12.5f, 11.5f); p.Rotate(35);
                g.B(); p.AddPoly(-1, 1, 1, 1, 0, 10.6f); p.AddRect(-5.6f, -1.6f, 11.2f, 2.8f, 1.3f); g.F();
                g.B(); p.AddRect(-4.6f, -10.2f, 9.2f, 3.2f, 1.3f); p.AddPoly(-3, -7.2f, 3, -7.2f, 2.3f, -1.4f, -2.3f, -1.4f); g.Fa(Ak.Red);
                p.Restore();
            };
            m["tangle"] = g =>
            {
                var p = g.p;
                g.B(); p.AddEllipseRot(9, 11.5f, 6.8f, 4, 45); p.AddEllipseRot(15, 11.5f, 6.8f, 4, -45); g.L(3, 21, 5.6f, 17.6f); g.L(21, 21, 18.4f, 17.6f); g.S(2.3f);
                g.B(); p.AddEllipseRot(12, 3.4f, 2.4f, 1.3f, -30); p.AddEllipseRot(19.6f, 5.6f, 2, 1.1f, 30); g.Fa(Green);
            };
            m["fear"] = g =>
            {
                var p = g.p;
                g.Face();
                g.B(); p.AddCircle(8.4f, 10, 2.6f); p.AddCircle(15.6f, 10, 2.6f); g.Fd();
                g.B(); g.L(7.4f, 16.6f, 9.7f, 15, 12, 16.6f, 14.3f, 15, 16.6f, 16.6f); g.Sd(1.5f);
                g.B(); p.AddDrop(21, 7.4f, 1.9f, 5.4f); g.Fa(Ak.Blue);
            };
            m["mark"] = g =>
            {
                var p = g.p;
                g.B(); p.AddCircle(12, 12, 7.4f); g.L(12, 1.5f, 12, 6.5f); g.L(12, 17.5f, 12, 22.5f); g.L(1.5f, 12, 6.5f, 12); g.L(17.5f, 12, 22.5f, 12); g.S(2.1f);
                g.B(); p.AddCircle(12, 12, 2.3f); g.Fa(Ak.Red);
            };
            m["slow"] = g =>
            {
                var p = g.p;
                g.B(); g.L(4.2f, 15.6f, 3, 11.4f); g.L(6.4f, 15.2f, 7, 11); g.S(1.4f);
                g.B(); p.AddCircle(14, 11.2f, 6.8f); p.AddRoundPoly(1.5f, 2.4f, 20, 2.8f, 15.4f, 6, 14.8f, 8.4f, 17.2f, 20.6f, 17.2f, 21.8f, 20); p.AddCircle(3, 10.8f, 1.2f); p.AddCircle(7, 10.4f, 1.2f); g.F();
                g.B(); p.AddArc(14, 11.2f, 3.8f, -70, 190); p.AddArc(14.6f, 11.8f, 1.4f, 170, 420); g.Sd(1.4f);
            };
            m["charm"] = g =>
            {
                var p = g.p;
                g.B(); g.L(2.6f, 19.6f, 6, 17); g.Sa(Ak.Pink, 1.9f);
                g.B(); p.AddHeart(12, 12, 7.4f); g.F();
                g.B(); g.L(16, 9, 21, 5); g.L(2.6f, 19.6f, 2.6f, 16.4f); g.L(2.6f, 19.6f, 5.8f, 19.6f); g.Sa(Ak.Pink, 1.9f);
                g.B(); p.AddPoly(22, 4, 17.2f, 5, 20.8f, 8.8f); g.Fa(Ak.Pink);
            };
            m["bored"] = g =>
            {
                g.B(); g.L(3.5f, 11.5f, 10.5f, 11.5f, 3.5f, 20, 10.5f, 20); g.S(2.5f);
                g.B(); g.L(12.5f, 6, 17.5f, 6, 12.5f, 12, 17.5f, 12); g.S(2f);
                g.B(); g.L(18.6f, 2.2f, 21.8f, 2.2f, 18.6f, 5.6f, 21.8f, 5.6f); g.S(1.5f);
            };
            m["shield"] = g =>
            {
                var p = g.p;
                g.B(); p.AddD("M12 2.4 L20.6 5.4 V11.4 Q20.6 18 12 21.6 Q3.4 18 3.4 11.4 V5.4 Z"); g.F();
                g.B(); p.AddD("M12 2.4 L20.6 5.4 V11.4 Q20.6 18 12 21.6 Z"); p.Fill(g.d.A(g.d.a * 0.32f));
            };
            m["regen"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(7.5f, 8.5f, 5, 13, 1.3f); p.AddRect(3.5f, 12.5f, 13, 5, 1.3f); g.F();
                g.B(); g.L(18.6f, 2.4f, 18.6f, 8); g.L(15.8f, 5.2f, 21.4f, 5.2f); g.Sa(Green, 2f);
                g.B(); g.L(19.8f, 12.4f, 19.8f, 16); g.L(18, 14.2f, 21.6f, 14.2f); g.Sa(Green, 1.5f);
            };
            m["guard"] = g =>
            {
                var p = g.p;
                g.B(); p.AddPoly(5, 3, 8, 3, 8, 5.6f, 10.5f, 5.6f, 10.5f, 3, 13.5f, 3, 13.5f, 5.6f, 16, 5.6f, 16, 3, 19, 3, 19, 9, 17, 11, 17, 17.6f, 19.6f, 17.6f, 19.6f, 21, 4.4f, 21, 4.4f, 17.6f, 7, 17.6f, 7, 11, 5, 9); g.F();
                g.B(); p.AddRect(10.3f, 13, 3.4f, 8, 1.7f); p.AddRect(10.3f, 16, 3.4f, 5); g.Fd();
            };
            m["taunt"] = g =>
            {
                var p = g.p;
                g.Face();
                g.B(); p.AddArc(8.2f, 10.6f, 2, 200, 340); g.L(7.2f, 14, 16.8f, 14); g.Sd(1.6f);
                g.B(); p.AddCircle(15.6f, 9.8f, 1.7f); g.Fd();
                g.B(); p.AddRect(10.4f, 14, 4.8f, 6, 2.4f); g.Fa(Ak.Red);
            };
            m["haste"] = g =>
            {
                var p = g.p;
                // an arrow in a hurry
                g.B(); g.L(10.5f, 12, 20.5f, 12); g.L(15.5f, 6.5f, 21.5f, 12, 15.5f, 17.5f); g.S(3.2f);
                g.B(); g.L(3, 7, 10, 7); g.L(1.5f, 12, 6.5f, 12); g.L(3, 17, 10, 17); g.S(1.9f);
            };
            m["rage"] = g =>
            {
                g.B();
                for (int i = 0; i < 4; i++)
                {
                    float sx = (i & 1) == 0 ? -1 : 1, sy = i < 2 ? -1 : 1;
                    g.p.AddCurve(12 + sx * 3, 12 + sy * 10, 12 + sx * 3.4f, 12 + sy * 5, 12 + sx * 5, 12 + sy * 3.4f, 12 + sx * 10, 12 + sy * 3);
                }
                g.S(2.9f);
            };
            m["cloak"] = g =>
            {
                var p = g.p;
                g.B(); p.AddD("M12 2 C18 4.5 20.6 10 20.6 21.6 H3.4 C3.4 10 6 4.5 12 2 Z"); g.F();
                g.B(); p.AddD("M12 7 C15.2 8.5 16.2 12 16.2 17.4 H7.8 C7.8 12 8.8 8.5 12 7 Z"); g.Fd();
                g.B(); p.AddCircle(10.2f, 13.2f, 1.1f); p.AddCircle(13.8f, 13.2f, 1.1f); g.F();
            };
            m["summoned"] = g =>
            {
                var p = g.p;
                g.B(); p.AddEllipse(12, 18.4f, 8.6f, 3); g.S(2.1f);
                g.B(); p.AddSparkle(12, 8.4f, 6.4f); g.F();
                g.B(); p.AddSparkle(4.6f, 6, 2.5f); p.AddSparkle(19.6f, 4.6f, 2.1f); g.Fa(Violet);
            };

            // ------------------------------------------------------------- the UI set
            m["build"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12, 12); p.Rotate(38);
                g.B(); p.AddRect(-7.5f, -10, 15, 6.4f, 1.6f); p.AddRect(-1.6f, -4, 3.2f, 14.5f, 1.6f); g.F();
                p.Restore();
            };
            m["dig"] = g =>
            {
                var p = g.p;
                g.B(); g.L(5.5f, 20.5f, 16, 8); g.S(2.8f);
                g.B(); p.AddTaper(1.2f, 1.2f, 3.6f, 6.6f, 5.6f, 12.6f, 4.8f, 17.4f, 7.2f, 20, 11.6f, 20.6f, 17.4f); g.F();
            };
            m["people"] = g =>
            {
                g.Bust(16.6f, 8.4f, 0.8f, g.c.A(g.c.a * 0.55f));
                g.Bust(9, 9.4f, 0.96f, g.c);
            };
            m["robots"] = g =>
            {
                var p = g.p;
                g.B(); g.L(12, 7, 12, 3.6f); g.S(1.8f);
                g.B(); p.AddRect(4.5f, 7, 15, 13.5f, 3); p.AddRect(2.2f, 11, 2.3f, 5.4f, 1); p.AddRect(19.5f, 11, 2.3f, 5.4f, 1); g.F();
                g.B(); p.AddCircle(8.8f, 12.4f, 2.1f); p.AddCircle(15.2f, 12.4f, 2.1f); p.AddRect(8.4f, 16.2f, 7.2f, 1.8f, 0.9f); g.Fd();
                g.B(); p.AddCircle(12, 3, 1.7f); g.Fa(Ak.Red);
            };
            m["lab"] = g =>
            {
                var p = g.p;
                for (int i = 0; i < 2; i++)
                {
                    p.Save(); p.Translate(i == 0 ? 8 : 16, 12.4f); p.Rotate(i == 0 ? -12 : 12);
                    g.B(); p.AddRect(-2.7f, -9, 5.4f, 18.4f, 2.7f); p.AddRect(-3.7f, -9.8f, 7.4f, 2, 1); g.F();
                    g.B(); p.AddRect(-1.6f, i == 0 ? -1 : 2, 3.2f, i == 0 ? 9 : 6, 1.6f); g.Fa(Green);
                    p.Restore();
                }
            };
            m["research"] = g =>
            {
                var p = g.p;
                g.B(); p.AddEllipseRot(12, 12, 10.4f, 4.2f, 0); p.AddEllipseRot(12, 12, 10.4f, 4.2f, 60); p.AddEllipseRot(12, 12, 10.4f, 4.2f, 120); g.S(1.5f);
                g.B(); p.AddCircle(12, 12, 2.5f); g.Fa(Green);
            };
            m["craft"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12, 12); p.Rotate(45);
                g.B(); p.AddRect(-1.6f, -6, 3.2f, 16, 1.6f); p.AddRingSeg(0, -7.6f, 1.7f, 4.5f, -55, 235); g.F();
                p.Restore();
                p.Save(); p.Translate(12, 12); p.Rotate(-45);
                g.B(); p.AddRect(-1, -9, 2, 12.5f); p.AddRect(-1.7f, -10.8f, 3.4f, 2.2f, 0.5f); g.F();
                g.B(); p.AddRect(-2.3f, 2.4f, 4.6f, 8.6f, 2); g.Fa(Ak.Red);
                p.Restore();
            };
            m["map"] = g =>
            {
                var p = g.p;
                g.B(); p.AddPoly(2.6f, 6.4f, 9, 4.2f, 15, 6.8f, 21.4f, 4.6f, 21.4f, 18.4f, 15, 20.6f, 9, 18, 2.6f, 20.2f); g.F();
                g.B(); g.L(9, 4.6f, 9, 17.6f); g.L(15, 7.2f, 15, 20.2f); g.Sd(1.2f);
                g.B(); p.AddCircle(5.6f, 15.6f, 0.8f); p.AddCircle(7.4f, 13.4f, 0.8f); p.AddCircle(10.8f, 13.6f, 0.8f); g.Fd();
                g.B(); p.AddCircle(16.4f, 9.6f, 2.7f); p.AddPoly(14.2f, 11, 18.6f, 11, 16.4f, 15); g.Fa(Ak.Red);
            };
            m["battle"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12, 12); p.Rotate(42); g.Sword(); p.Restore();
                p.Save(); p.Translate(12, 12); p.Rotate(-42); g.Sword(); p.Restore();
            };
            m["sword"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12, 12); p.Rotate(42); p.Scale(1.06f); g.Sword();
                g.B(); g.L(0, 2, 0, -7.6f); g.Sd(0.9f);
                p.Restore();
            };
            m["shop"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(4.4f, 12, 15.2f, 9.2f, 1); p.AddPoly(3, 9, 5, 3.4f, 19, 3.4f, 21, 9);
                for (int i = 0; i < 4; i++) p.AddSector(5.25f + i * 4.5f, 9, 2.25f, 0, 180);
                g.F();
                g.B(); p.AddSector(9.75f, 9, 2.25f, 0, 180); p.AddSector(18.75f, 9, 2.25f, 0, 180); p.AddPoly(8.5f, 3.4f, 12, 3.4f, 12, 9, 7.5f, 9); p.AddPoly(15.5f, 3.4f, 19, 3.4f, 21, 9, 16.5f, 9); g.Fa(Ak.Red);
                g.B(); p.AddRect(13, 14.4f, 4.2f, 6.8f, 0.6f); p.AddRect(6.4f, 14.4f, 4.6f, 3.6f, 0.6f); g.Fd();
            };
            m["settings"] = g =>
            {
                g.B(); g.p.AddGear(12, 12, 10.4f, 7.6f, 8); g.F();
                g.B(); g.p.AddCircle(12, 12, 3.3f); g.Fd();
            };
            m["codex"] = g =>
            {
                var p = g.p;
                g.B(); p.AddPoly(2.4f, 5.4f, 11.2f, 7, 11.2f, 20.4f, 2.4f, 18.8f); p.AddPoly(21.6f, 5.4f, 12.8f, 7, 12.8f, 20.4f, 21.6f, 18.8f); g.F();
                g.B(); g.L(4.8f, 9.8f, 9, 10.6f); g.L(4.8f, 13, 9, 13.8f); g.L(15, 13.8f, 19.2f, 13); g.L(15, 16.8f, 19.2f, 16); g.Sd(1.2f);
                g.B(); p.AddPoly(15.4f, 6.5f, 18.4f, 6, 18.4f, 11.4f, 16.9f, 10.2f, 15.4f, 11.8f); g.Fa(Ak.Red);
            };
            m["calendar"] = g =>
            {
                g.Page(Ak.Red);
                g.B(); for (int j = 0; j < 2; j++) for (int i = 0; i < 4; i++) g.p.AddRect(5.8f + i * 3.4f, 12.4f + j * 3.8f, 2.2f, 2.2f, 0.4f); g.Fd();
            };
            m["weekly"] = g =>
            {
                g.Page(Ak.Gold);
                g.B(); g.L(8.6f, 12.4f, 15.4f, 12.4f, 11.4f, 19); g.Sd(2.2f);
            };
            m["daily"] = g =>
            {
                g.B(); for (int i = 0; i < 8; i++) { float a = i * 45; g.L(12 + 7.4f * Ak.Cos(a), 12 + 7.4f * Ak.Sin(a), 12 + 10.2f * Ak.Cos(a), 12 + 10.2f * Ak.Sin(a)); } g.S(2.1f);
                g.B(); g.p.AddCircle(12, 12, 4.8f); g.F();
                g.B(); g.L(9.8f, 12.2f, 11.4f, 13.8f, 14.4f, 10.4f); g.Sd(1.4f);
            };
            m["trophy"] = g =>
            {
                var p = g.p;
                g.B(); p.AddArc(6.2f, 7.4f, 3, 90, 270); p.AddArc(17.8f, 7.4f, 3, -90, 90); g.S(1.9f);
                g.B(); p.AddD("M6 3.4 H18 V8 Q18 14.4 12 14.4 Q6 14.4 6 8 Z"); p.AddRect(11, 14, 2, 4); p.AddRect(7.4f, 17.6f, 9.2f, 3.4f, 1); g.F();
                g.B(); p.AddStar(12, 8.2f, 3, 1.3f, 5); g.Fd();
            };
            m["dave"] = g =>
            {
                var p = g.p;
                g.B(); g.L(8.4f, 4.4f, 6, 1.6f); g.L(15.6f, 4.4f, 18, 1.6f); g.S(1.5f);
                g.B(); p.AddRect(2.4f, 4, 19.2f, 14.4f, 3); p.AddRect(7.6f, 18.6f, 8.8f, 2.4f, 1); g.F();
                g.B(); p.AddRect(4.8f, 6.4f, 14.4f, 9.6f, 2); g.Fd();
                g.B(); p.AddCircle(12, 11.2f, 3); g.Fa(Green);
                g.B(); p.AddCircle(12, 11.2f, 1.2f); g.Fd();
            };
            m["lock"] = g =>
            {
                var p = g.p;
                g.B(); p.AddD("M8 11 V8 Q8 3.6 12 3.6 Q16 3.6 16 8 V11"); g.S(2.5f);
                g.B(); p.AddRect(4.8f, 10.4f, 14.4f, 10.8f, 2.2f); g.F();
                g.B(); p.AddCircle(12, 14.8f, 1.8f); p.AddRect(11.2f, 15, 1.6f, 3.4f, 0.5f); g.Fd();
            };
            m["check"] = g => { g.B(); g.L(4.5f, 12.5f, 9.5f, 17.5f, 19.5f, 6.5f); g.S(3.3f); };
            m["cross"] = g => { g.B(); g.L(6, 6, 18, 18); g.L(18, 6, 6, 18); g.S(3.3f); };
            m["plus"] = g => { g.B(); g.L(12, 4.5f, 12, 19.5f); g.L(4.5f, 12, 19.5f, 12); g.S(3.3f); };
            m["minus"] = g => { g.B(); g.L(4.5f, 12, 19.5f, 12); g.S(3.3f); };
            m["close"] = g => { g.B(); g.p.AddCircle(12, 12, 10); g.F(); g.B(); g.L(8, 8, 16, 16); g.L(16, 8, 8, 16); g.Sd(2.4f); };
            m["info"] = g => { g.B(); g.p.AddCircle(12, 12, 10); g.F(); g.B(); g.p.AddCircle(12, 7.4f, 1.6f); g.p.AddRect(10.8f, 10.4f, 2.4f, 7.6f, 1); g.Fd(); };
            m["warn"] = g => { g.B(); g.p.AddRoundPoly(1.6f, 12, 2.4f, 22.2f, 20.4f, 1.8f, 20.4f); g.F(); g.B(); g.p.AddRect(10.9f, 8.4f, 2.2f, 6.6f, 1); g.p.AddCircle(12, 17.3f, 1.3f); g.Fd(); };
            m["clock"] = g => { g.B(); g.p.AddCircle(12, 12, 10); g.F(); g.B(); g.L(12, 6.4f, 12, 12, 15.8f, 14.4f); g.Sd(1.9f); };
            m["heart"] = g => { g.B(); g.p.AddHeart(12, 11.6f, 8.6f); g.F(); };
            m["star"] = g => { g.B(); g.p.AddStar(12, 12.6f, 10.8f, 4.5f, 5); g.F(); };
            m["skull"] = g =>
            {
                var p = g.p;
                g.B(); p.AddCircle(12, 10, 7.8f); p.AddRect(7.8f, 13.6f, 8.4f, 7.2f, 1.6f); g.F();
                g.B(); p.AddCircle(8.8f, 10.6f, 2.3f); p.AddCircle(15.2f, 10.6f, 2.3f); p.AddPoly(12, 12.8f, 10.9f, 15, 13.1f, 15); g.Fd();
                g.B(); g.L(10.6f, 18, 10.6f, 20.6f); g.L(13.4f, 18, 13.4f, 20.6f); g.Sd(1.1f);
            };
            m["share"] = g =>
            {
                var p = g.p;
                g.B(); g.L(6, 12, 17.5f, 5.5f); g.L(6, 12, 17.5f, 18.5f); g.S(1.9f);
                g.B(); p.AddCircle(6, 12, 3.2f); p.AddCircle(17.5f, 5.5f, 3.2f); p.AddCircle(17.5f, 18.5f, 3.2f); g.F();
            };
            m["back"] = g => { g.B(); g.L(15, 4.5f, 7.5f, 12, 15, 19.5f); g.S(3.3f); };
            m["menu"] = g => { g.B(); g.L(4.5f, 6.5f, 19.5f, 6.5f); g.L(4.5f, 12, 19.5f, 12); g.L(4.5f, 17.5f, 19.5f, 17.5f); g.S(2.9f); };
            m["play"] = g => { g.B(); g.p.AddRoundPoly(1.6f, 6, 3.4f, 20.6f, 12, 6, 20.6f); g.F(); };
            m["pause"] = g => { g.B(); g.p.AddRect(5.4f, 4, 4.8f, 16, 1.3f); g.p.AddRect(13.8f, 4, 4.8f, 16, 1.3f); g.F(); };
            m["speed"] = g => { g.B(); g.p.AddRoundPoly(1, 2.4f, 5, 11.6f, 12, 2.4f, 19); g.p.AddRoundPoly(1, 12, 5, 21.2f, 12, 12, 19); g.F(); };
            m["gift"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(4, 11, 16, 10, 1.5f); p.AddRect(3, 7.4f, 18, 4.2f, 1.1f); g.F();
                g.B(); p.AddRect(10.7f, 7.4f, 2.6f, 13.6f); p.AddEllipseRot(9, 5, 3.3f, 2, 25); p.AddEllipseRot(15, 5, 3.3f, 2, -25); g.Fa(Ak.Red);
            };
            m["ad"] = g =>
            {
                var p = g.p;
                g.B(); g.L(8.5f, 2.4f, 12, 6, 15.5f, 2.4f); g.L(7, 19, 6, 21.6f); g.L(17, 19, 18, 21.6f); g.S(1.7f);
                g.B(); p.AddRect(2.4f, 5.8f, 19.2f, 13.4f, 2.6f); g.F();
                g.B(); p.AddPoly(9.8f, 9.2f, 15.6f, 12.5f, 9.8f, 15.8f); g.Fd();
            };
            m["sound"] = g =>
            {
                var p = g.p;
                g.B(); p.AddPoly(2.6f, 9.4f, 6.8f, 9.4f, 12, 4.8f, 12, 19.2f, 6.8f, 14.6f, 2.6f, 14.6f); g.F();
                g.B(); p.AddArc(12, 12, 4.6f, -45, 45); p.AddArc(12, 12, 8.8f, -45, 45); g.S(2.1f);
            };
            m["music"] = g =>
            {
                var p = g.p;
                g.B(); g.L(9, 17.6f, 9, 5.6f, 19, 3.6f, 19, 15.6f); g.S(2.3f);
                g.B(); p.AddEllipseRot(6.6f, 17.8f, 3.3f, 2.5f, -20); p.AddEllipseRot(16.6f, 15.8f, 3.3f, 2.5f, -20); g.F();
            };
            m["haptic"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(7.8f, 3, 8.4f, 18, 2); g.F();
                g.B(); p.AddRect(9.5f, 5.4f, 5, 11.4f, 0.6f); g.Fd();
                g.B(); g.L(4.6f, 8, 4.6f, 16); g.L(1.9f, 10, 1.9f, 14); g.L(19.4f, 8, 19.4f, 16); g.L(22.1f, 10, 22.1f, 14); g.S(1.7f);
            };
            m["save"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRoundPoly(1.5f, 3.4f, 3.4f, 17, 3.4f, 20.6f, 7, 20.6f, 20.6f, 3.4f, 20.6f); g.F();
                g.B(); p.AddRect(7.4f, 3.4f, 8.4f, 5.6f); p.AddRect(6.4f, 12.8f, 11.2f, 7.8f, 0.8f); g.Fd();
                g.B(); p.AddRect(12.4f, 4.4f, 2.2f, 3.6f); g.F();
            };
            m["trash"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(3.4f, 5.4f, 17.2f, 2.8f, 1.3f); p.AddRect(9.4f, 2.8f, 5.2f, 3.2f, 1); p.AddRoundPoly(1.5f, 5.4f, 9.4f, 18.6f, 9.4f, 17.4f, 21.2f, 6.6f, 21.2f); g.F();
                g.B(); g.L(9.4f, 12, 9.7f, 18.6f); g.L(12, 12, 12, 18.6f); g.L(14.6f, 12, 14.3f, 18.6f); g.Sd(1.3f);
            };
            m["edit"] = g =>
            {
                var p = g.p;
                p.Save(); p.Translate(12, 12); p.Rotate(45);
                g.B(); p.AddRect(-2.6f, -8.6f, 5.2f, 13.6f, 0.5f); p.AddPoly(-2.6f, 5.6f, 2.6f, 5.6f, 0, 10.6f); g.F();
                g.B(); p.AddRect(-2.6f, -11.2f, 5.2f, 2.8f, 1.1f); g.Fa(Ak.Pink);
                g.B(); p.AddPoly(-1, 8.7f, 1, 8.7f, 0, 10.6f); g.Fd();
                p.Restore();
            };
            m["swap"] = g =>
            {
                g.B(); g.L(4, 8, 19.4f, 8); g.L(15.2f, 3.8f, 19.4f, 8, 15.2f, 12.2f); g.L(20, 16, 4.6f, 16); g.L(8.8f, 11.8f, 4.6f, 16, 8.8f, 20.2f); g.S(2.5f);
            };
            m["up"] = g => g.Arrow(0);
            m["right"] = g => g.Arrow(90);
            m["down"] = g => g.Arrow(180);
            m["left"] = g => g.Arrow(270);
            m["home"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(16, 3.4f, 2.6f, 6); p.AddRoundPoly(1, 12, 2.4f, 22.2f, 11.8f, 1.8f, 11.8f); p.AddRect(4.8f, 11, 14.4f, 10.2f, 1); g.F();
                g.B(); p.AddRect(10.1f, 14.4f, 3.8f, 6.8f, 0.6f); g.Fd();
            };
            m["incident"] = g =>
            {
                var p = g.p;
                g.B(); g.L(12, 1.4f, 12, 3.6f); g.L(4.6f, 4.4f, 6.2f, 6); g.L(19.4f, 4.4f, 17.8f, 6); g.L(1.8f, 11, 4, 11); g.L(20, 11, 22.2f, 11); g.Sa(Ak.Red, 1.9f);
                g.B(); p.AddD("M7 16.4 V11 Q7 6 12 6 Q17 6 17 11 V16.4 Z"); p.AddRect(4.4f, 16, 15.2f, 4.8f, 1.3f); g.F();
                g.B(); p.AddRect(10.9f, 9, 2.2f, 4.8f, 1.1f); g.Fd();
            };
            m["report"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRect(4.4f, 4.4f, 15.2f, 17.2f, 2); p.AddRect(8.4f, 2.2f, 7.2f, 4, 1.3f); g.F();
                g.B(); g.L(8, 10.4f, 16, 10.4f); g.L(8, 13.8f, 16, 13.8f); g.L(8, 17.2f, 13, 17.2f); g.Sd(1.4f);
                g.B(); p.AddCircle(12, 4.2f, 0.9f); g.Fd();
            };
            m["trade"] = g =>
            {
                var p = g.p;
                g.B(); g.L(12, 4, 12, 19.6f); g.L(4, 7, 20, 7); g.S(2f);
                g.B(); g.L(7.4f, 20.2f, 16.6f, 20.2f); g.S(2.5f);
                g.B(); g.L(5, 7, 2.2f, 13.6f); g.L(5, 7, 7.8f, 13.6f); g.L(19, 7, 16.2f, 13.6f); g.L(19, 7, 21.8f, 13.6f); g.S(1.1f);
                g.B(); p.AddSector(5, 13.4f, 3.8f, 0, 180); p.AddSector(19, 13.4f, 3.8f, 0, 180); p.AddCircle(12, 4, 1.7f); g.F();
            };
            m["boot"] = g =>
            {
                var p = g.p;
                g.B(); p.AddRoundPoly(1.5f, 7, 2.8f, 13.6f, 2.8f, 13.6f, 12.6f, 20, 15.2f, 21.2f, 21, 5.4f, 21, 7, 13); g.F();
                g.B(); g.L(10.4f, 6.4f, 13.6f, 6.4f); g.L(10.4f, 9.6f, 13.6f, 9.6f); g.L(5.6f, 18.2f, 21, 18.2f); g.Sd(1.3f);
            };
            m["brain"] = g =>
            {
                var p = g.p;
                g.B(); p.AddBlob(0.5f, 3.6f, 12, 5.4f, 6.4f, 10, 3.8f, 15, 4.4f, 19.6f, 7.4f, 20.6f, 13, 17, 17.4f, 13.6f, 17.4f, 12.6f, 20.8f, 9.4f, 20.2f, 9, 17.4f, 5.4f, 16); g.F();
                g.B(); p.AddCurve(8, 8.4f, 10.4f, 10.4f, 9, 13.6f); p.AddCurve(12.6f, 6, 14, 9, 12.6f, 12, 14.6f, 14.6f); p.AddCurve(16.6f, 8.4f, 17.6f, 11, 16, 13); g.Sd(1.3f);
            };
            m["egg"] = g =>
            {
                var p = g.p;
                g.B(); p.AddD("M12 2.4 C17.6 2.4 20.2 11 20.2 14.6 C20.2 19 16.6 21.6 12 21.6 C7.4 21.6 3.8 19 3.8 14.6 C3.8 11 6.4 2.4 12 2.4 Z"); g.F();
                g.B(); p.AddCircle(8.8f, 12, 1.7f); p.AddCircle(14.6f, 8.6f, 1.3f); p.AddCircle(14.2f, 16.2f, 2.1f); g.Fa(Green);
            };
            return m;
        }
    }
}
