using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  Hostiles. One hand-built drawing per EnemyDef.sig, in the same rig space as the
    //  creatures (x = 0 axis, y = 0 ground, up negative, roughly 70 units tall). Unknown
    //  sigs fall back on the enemy kind. They are meant to look cross rather than scary.
    // =====================================================================================

    public static partial class EnemyArt
    {
        internal static void DrawImpl(Painter p, float w, float h, EnemyDef def, float t)
        {
            if (p == null) return;
            var e = new E(def ?? new EnemyDef { id = "", kind = "beast", hue = 0 });
            float time = Ak.Safe(t, 0);
            Ak.FitDraw(p, w, h, q => e.Paint(q, 0f), q => e.Paint(q, time), 1f, 0.05f, 0.6f);
        }

        sealed class E
        {
            const float LW = 2.6f;
            static readonly Col Metal = Ak.Steel, MetalL = Ak.SteelLight, MetalD = Ak.SteelDark, ML = Col.Hex(0x262d35);
            static readonly Col Skin1 = Col.Hex(0xf2c9a0), SkinLine = Col.Hex(0x6a4430), EyeRed = Col.Hex(0xff3b2f);

            readonly EnemyDef d;
            readonly Col c, cd, cl, ln;
            Painter p; float t;

            public E(EnemyDef def)
            {
                d = def;
                c = Col.Hsl(d.hue, 0.5f, 0.52f); cd = Col.Hsl(d.hue + 14, 0.5f, 0.38f); cl = Col.Hsl(d.hue - 8, 0.55f, 0.7f);
                ln = Col.Hsl(d.hue + 18, 0.5f, 0.16f);
            }

            public void Paint(Painter painter, float time)
            {
                p = painter; t = time;
                switch (d.sig ?? "")
                {
                    case "toaster": Toaster(); break;
                    case "hoover": Hoover(); break;
                    case "fridge": Fridge(); break;
                    case "mower": Mower(); break;
                    case "trolley": Trolley(); break;
                    case "drone": Drone(); break;
                    case "subbot": SubBot(); break;
                    case "pensioner": Pensioner(); break;
                    case "raider": Raider(); break;
                    case "rival": Rival(); break;
                    case "cultist": Cultist(); break;
                    case "grunt": Vrell(0); break;
                    case "zapper": Vrell(1); break;
                    case "officer": Vrell(2); break;
                    case "probe": Probe(); break;
                    case "saucer": Saucer(); break;
                    case "rat": Rat(); break;
                    case "corgi": Corgi(); break;
                    case "bog": Bog(); break;
                    case "swan": Swan(); break;
                    case "cybermutant": CyberMutant(); break;
                    case "moleman": MoleMan(); break;
                    case "wyrm": Wyrm(); break;
                    case "voidling": Voidling(); break;
                    case "node": Node(); break;
                    case "hunter": Hunter(); break;
                    case "warbot": Warbot(); break;
                    case "tripod": Tripod(); break;
                    case "hovertank": HoverTank(); break;
                    case "gerald": Gerald(); break;
                    case "admin": Admin(); break;
                    case "cannon": Cannon(); break;
                    case "glorb": Glorb(); break;
                    case "optima": Optima(); break;
                    default:
                        switch (d.kind ?? "")
                        {
                            case "robot": GenericRobot(); break;
                            case "alien": Vrell(0); break;
                            case "human": Raider(); break;
                            case "boss": Gerald(); break;
                            case "structure": Cannon(); break;
                            default: GenericBeast(); break;
                        }
                        break;
                }
            }

            // ------------------------------------------------------------------ shared bits

            void Shadow(float hw, float x = 0, float a = 0.2f) { p.Glow(x, 0, hw * 1.15f, 4.4f, Col.Black.A(Math.Min(0.6f, a * 1.6f)), 3, 1.1f); }
            float Bob(float period = 2.2f, float amp = 1.5f) { return Ak.Wave(t, period) * amp; }

            /// <summary>Two cross eyes with slanted lids.</summary>
            void Eyes(float x, float y, float dx, float r, Col lid, Col outline, float anger = 1f)
            {
                p.Begin(); p.AddEllipse(x - dx, y, r, r * 1.1f); p.AddEllipse(x + dx, y, r, r * 1.1f);
                p.Paint(Col.White, outline, LW * 0.7f);
                float gl = Ak.Wave(t, 4.1f) * r * 0.12f;
                p.Begin(); p.AddCircle(x - dx + r * 0.22f + gl, y + r * 0.2f, r * 0.46f); p.AddCircle(x + dx - r * 0.22f + gl, y + r * 0.2f, r * 0.46f);
                p.Fill(Ak.Ink);
                if (anger <= 0) return;
                float lo = -0.95f + 0.25f * (1 - anger), hi = -0.05f;
                p.Begin();
                p.AddPoly(x - dx - r * 1.3f, y - r * 1.5f, x - dx + r * 1.3f, y - r * 1.5f, x - dx + r * 1.3f, y + r * hi, x - dx - r * 1.3f, y + r * lo);
                p.AddPoly(x + dx + r * 1.3f, y - r * 1.5f, x + dx - r * 1.3f, y - r * 1.5f, x + dx - r * 1.3f, y + r * hi, x + dx + r * 1.3f, y + r * lo);
                p.Fill(lid);
                p.Begin();
                p.MoveTo(x - dx - r * 1.35f, y + r * lo); p.LineTo(x - dx + r * 1.35f, y + r * hi);
                p.MoveTo(x + dx + r * 1.35f, y + r * lo); p.LineTo(x + dx - r * 1.35f, y + r * hi);
                p.Stroke(outline, LW * 0.9f);
            }

            /// <summary>A hostile machine's lens: dark socket, red glow, hot centre.</summary>
            void Lens(float x, float y, float r, bool glow = true)
            {
                float pu = 0.8f + 0.2f * Ak.Wave(t, 0.9f);
                if (glow) p.Circle(x, y, r * 1.7f, EyeRed.A(0.25f * pu));
                p.Circle(x, y, r, Col.Hex(0x2a0a0a), ML, LW * 0.6f);
                p.Circle(x, y, r * 0.68f, EyeRed);
                p.Circle(x - r * 0.18f, y - r * 0.2f, r * 0.26f, Col.Hex(0xffe0b0));
            }

            void Wheels(float y, float r, params float[] xs)
            {
                p.Begin(); for (int i = 0; i < xs.Length; i++) p.AddCircle(xs[i], y, r);
                p.Paint(Col.Hex(0x2b2e35), Col.Hex(0x101216), LW * 0.8f);
                p.Begin(); for (int i = 0; i < xs.Length; i++) p.AddCircle(xs[i], y, r * 0.42f);
                p.Fill(MetalL);
            }

            void Teeth(float x0, float x1, float y, float h, int n, bool down)
            {
                p.Begin();
                float w = (x1 - x0) / n;
                for (int i = 0; i < n; i++) p.AddPoly(x0 + i * w, y, x0 + (i + 1) * w, y, x0 + (i + 0.5f) * w, y + (down ? h : -h));
                p.Paint(Col.Hex(0xfffbe9), ML, 0.9f);
            }

            void Limb(Col fill, Col outline, float w, params float[] xy) { p.Limb(fill, outline, w, LW * 0.85f, xy); }

            void Spark(float x, float y, float s)
            {
                float f = 0.8f + 0.3f * Ak.Wave(t, 0.15f);
                p.Begin(); p.AddBolt(x, y, s * 0.7f * f, s * f); p.Paint(Ak.Hazard, Col.Hex(0x7a5a00), 0.9f);
            }

            // ------------------------------------------------------------------ rogue appliances

            void Toaster()
            {
                Shadow(26);
                float hop = -Math.Abs(Ak.Wave(t, 0.5f)) * 2f;
                // flex and plug trailing behind
                p.CurvePath(22, -14, 34, -10, 30, -22, 39, -27); p.Stroke(ML, 2.6f);
                p.Begin(); p.AddRectRot(41, -29, 6, 5, -35, 1); p.Paint(Col.Hex(0xf1ede2), ML, 1.2f);
                Limb(MetalD, ML, 4.4f, -11, -8, -13, -2); Limb(MetalD, ML, 4.4f, 11, -8, 13, -2);
                p.Save(); p.Translate(0, hop);
                // toast, one slice making a break for it
                p.Begin(); p.AddRoundPoly(3, -17, -40, -5, -40, -5, -55, -17, -55); p.Paint(Col.Hex(0xd9a35a), Col.Hex(0x6b3f17), LW * 0.8f);
                p.Save(); p.Translate(11, -58 + Bob(0.7f, 3)); p.Rotate(18 + t * 60);
                p.Begin(); p.AddRoundPoly(3, -6, -7, 6, -7, 6, 8, -6, 8); p.Paint(Col.Hex(0x3a2412), Col.Hex(0x1c0f06), LW * 0.8f);
                p.Restore();
                p.Rect(-24, -44, 48, 36, MetalL, ML, LW, 9);
                p.Begin(); p.AddRect(-21, -17, 42, 9, 4); p.Fill(Metal);
                p.Begin(); p.AddRect(-19, -43.5f, 15, 4, 2); p.AddRect(4, -43.5f, 15, 4, 2); p.Fill(ML);
                p.Rect(24, -31, 5, 8, Col.Hsl(d.hue, 0.85f, 0.5f), ML, 1.3f, 2);
                Eyes(0, -31, 8.5f, 5.6f, MetalL, ML);
                p.Begin(); p.MoveTo(-7, -19); p.CubicTo(-3, -23, 3, -23, 7, -19); p.Stroke(ML, 2f);
                p.Begin(); p.AddEllipseRot(-17, -37, 1.6f, 5, 30); p.Fill(Col.White.A(0.7f));
                p.Restore();
            }

            void Hoover()
            {
                Shadow(27);
                Col body = Col.Hsl(d.hue, 0.7f, 0.5f), bd = Col.Hsl(d.hue, 0.7f, 0.34f), bl = Col.Hsl(d.hue + 10, 0.7f, 0.18f);
                float sway = Bob(1.6f, 2.5f);
                // hose reared up like a cobra, nozzle for a head
                p.CurvePath(12, -34, 30, -44, 31 + sway, -62, 16 + sway, -70);
                p.Stroke(ML, 8.6f); p.Stroke(Col.Hex(0x4a525c), 5.6f);
                p.CurvePath(12, -34, 30, -44, 31 + sway, -62, 16 + sway, -70); p.Stroke(Metal.A(0.6f), 1.2f, false);
                p.Begin(); p.AddRoundPoly(2, 18 + sway, -76, 1 + sway, -76, -6 + sway, -63, 20 + sway, -64); p.Paint(Col.Hex(0x3a4149), ML, LW * 0.8f);
                Teeth(-3 + sway, 18 + sway, -64, 4, 5, true);
                Wheels(-8, 8, -17, 15);
                p.Begin(); p.AddBlob(0.5f, -26, -14, -24, -36, -6, -46, 16, -42, 26, -26, 24, -12);
                p.Paint(body, bl, LW);
                p.Begin(); p.AddBlob(0.5f, -22, -18, -20, -34, -6, -42, 10, -39, 18, -30, 10, -22); p.Fill(Col.Hsl(d.hue, 0.75f, 0.6f));
                p.Rect(-24, -17, 46, 6, bd, bl, 1.4f, 2);
                Eyes(-3, -31, 8, 5.4f, body, bl);
                p.Begin(); p.MoveTo(-9, -21); p.LineTo(-5, -23); p.LineTo(-1, -21); p.LineTo(3, -23); p.LineTo(7, -21); p.Stroke(bl, 1.8f);
                // dust
                p.Begin(); p.AddCircle(-32, -5, 3.4f + Bob(0.9f, 0.6f)); p.AddCircle(-37, -9, 2.2f); p.AddCircle(-29, -10, 1.8f); p.Fill(Col.Hex(0xb9b0a0, 0.6f));
            }

            void Fridge()
            {
                Shadow(24);
                Col body = Col.Hsl(d.hue, 0.22f, 0.86f), bd = Col.Hsl(d.hue, 0.25f, 0.68f), bl = Col.Hsl(d.hue + 10, 0.35f, 0.22f);
                float rock = Ak.Wave(t, 1.2f) * 1.5f;
                p.Begin(); p.AddRect(-19, -5, 9, 5, 1.5f); p.AddRect(10, -5, 9, 5, 1.5f); p.Paint(MetalD, ML, 1.4f);
                p.Save(); p.Rotate(rock);
                p.Rect(-22, -82, 44, 78, bd, bl, LW, 6);
                p.Rect(-22, -82, 40, 78, body, bl, LW, 6);
                // freezer drawer hangs open: that is the mouth
                p.Rect(-18, -30, 32, 19, Col.Hex(0x16222c), bl, 1.6f, 3);
                Teeth(-16, 12, -29, 6.5f, 5, true);
                p.Begin(); p.AddDrop(-10, -13, 1.4f, 5); p.AddDrop(4, -14, 1.2f, 4); p.Fill(Col.Hex(0xbfe9ff));
                p.Begin(); p.MoveTo(-22, -36); p.LineTo(18, -36); p.Stroke(bl, 1.8f);
                p.Rect(11, -60, 3.4f, 18, MetalL, bl, 1.2f, 1.6f);
                Eyes(-4, -63, 8.5f, 5.8f, body, bl);
                // a shopping list and a magnet
                p.Begin(); p.AddRectRot(-11, -45, 8, 9, -8); p.Paint(Ak.Paper, Col.Hex(0x7a705a), 0.9f);
                p.Begin(); p.MoveTo(-14, -47); p.LineTo(-9, -47.6f); p.MoveTo(-13.6f, -44.6f); p.LineTo(-9.4f, -45.2f); p.Stroke(Col.Hex(0x7a705a), 0.8f);
                p.Circle(-11.5f, -49.5f, 1.7f, Ak.Red);
                p.Begin(); p.AddEllipseRot(-16.5f, -74, 1.5f, 5, 12); p.Fill(Col.White.A(0.8f));
                p.Restore();
            }

            void Mower()
            {
                Shadow(32);
                Col body = Col.Hsl(d.hue, 0.6f, 0.42f), bl = Col.Hsl(d.hue + 10, 0.6f, 0.15f);
                float rattle = Ak.Wave(t, 0.1f) * 0.5f;
                // handle
                p.Begin(); p.AddLines(14, -18, 34, -52, 26, -56); p.Stroke(ML, 5f); p.Stroke(MetalL, 2.4f);
                p.Rect(22, -59, 9, 5, Col.Hex(0x23252c), ML, 1.2f, 2.5f);
                // grass bag
                p.Begin(); p.AddBlob(0.5f, 14, -8, 16, -26, 30, -28, 38, -16, 34, -7); p.Paint(Col.Hex(0x6b6f52), ML, LW * 0.85f);
                Wheels(-7, 7, -22, 17);
                p.Save(); p.Translate(0, rattle);
                p.Begin(); p.AddRoundPoly(4, -34, -8, -30, -22, -10, -27, 18, -24, 22, -8); p.Paint(body, bl, LW);
                p.Rect(-12, -36, 20, 12, Col.Hex(0x3a4149), ML, LW * 0.8f, 3);
                p.Begin(); p.AddRect(-9, -40, 4, 5); p.Fill(ML);
                Eyes(-17, -17, 6.5f, 4.4f, body, bl);
                p.Restore();
                // the blade, enthusiastically exposed
                Teeth(-37, -12, -3.5f, 5.5f, 5, false);
                p.Begin(); p.MoveTo(-38, -3); p.LineTo(-11, -3); p.Stroke(ML, 2.2f);
                p.Begin(); p.AddPoly(-40, -2, -44, -9, -41, -3); p.AddPoly(-45, -1, -50, -6, -46, -1.5f); p.AddPoly(-42, -1, -47, -13, -43.5f, -2); p.Fill(Col.Hex(0x7bd14a));
            }

            void Trolley()
            {
                Shadow(27);
                float lean = Ak.Wave(t, 0.8f) * 2.5f;
                p.Save(); p.Rotate(-6 + lean);
                p.Begin(); p.AddLines(-18, -12, -14, -4); p.AddLines(14, -12, 18, -5); p.AddLines(-20, -12, 18, -12);
                p.Stroke(ML, 4.4f); p.Stroke(MetalL, 2f);
                Wheels(-3.8f, 4, -15, 19);
                // basket
                p.Begin(); p.AddRoundPoly(3, -27, -48, 23, -48, 18, -15, -20, -15); p.Paint(Col.Hsl(d.hue, 0.25f, 0.8f, 0.35f), ML, LW);
                p.Begin();
                for (int i = 1; i < 6; i++) { float u = i / 6f; p.MoveTo(Ak.Lerp(-27, 23, u), -48); p.LineTo(Ak.Lerp(-20, 18, u), -15); }
                for (int i = 1; i < 4; i++) { float y = -48 + i * 8.2f; p.MoveTo(-27 + i * 1.7f, y); p.LineTo(23 - i * 1.2f, y); }
                p.Stroke(MetalL, 1.4f);
                // handle and the coin lock
                p.Begin(); p.AddLines(23, -48, 31, -56); p.Stroke(ML, 4.6f); p.Stroke(Col.Hsl(d.hue, 0.75f, 0.5f), 2.4f);
                p.Rect(27, -62, 9, 5.5f, Col.Hsl(d.hue, 0.75f, 0.5f), ML, 1.3f, 2);
                Eyes(-4, -36, 8, 5.4f, Col.Hsl(d.hue, 0.3f, 0.72f), ML);
                Teeth(-12, 8, -22, 4.5f, 5, false);
                p.Restore();
                // the wheel that always pulls left
                p.Circle(-21, -3.6f, 4.2f, Col.Hex(0x2b2e35), Col.Hex(0x101216), LW * 0.8f);
                p.Begin(); p.AddArc(-28, -6, 4, 120, 250); p.AddArc(-31, -6, 4, 120, 250); p.Stroke(Col.White.A(0.6f), 1.2f);
            }

            void Drone()
            {
                Shadow(20, 0, 0.12f);
                float bob = Bob(1.8f, 2.2f);
                Col body = Col.Hex(0x3b444e), bodyL = Col.Hex(0x58646f);
                p.Save(); p.Translate(0, -34 + bob);
                // rotor arms
                p.Begin(); p.AddLines(-12, -6, -27, -14); p.AddLines(12, -6, 27, -14); p.Stroke(ML, 5f); p.Stroke(Metal, 2.4f);
                float spin = 0.55f + 0.45f * (float)Math.Abs(Math.Cos(t * 30));
                p.Begin(); p.AddEllipse(-27, -16.5f, 13 * spin, 2.2f); p.AddEllipse(27, -16.5f, 13 * spin, 2.2f); p.Fill(Col.White.A(0.45f));
                p.Begin(); p.AddCircle(-27, -15, 2.4f); p.AddCircle(27, -15, 2.4f); p.Paint(MetalD, ML, 1.2f);
                p.Ellipse(0, 0, 17, 13, body, ML, LW);
                p.Begin(); p.AddEllipse(-2, -3, 13, 8.5f); p.Fill(bodyL);
                p.Begin(); p.AddRect(-17, 2.5f, 34, 3.4f); p.Fill(Ak.Hazard);
                Lens(0, -1.5f, 6.6f);
                // taser prongs
                p.Begin(); p.AddLines(-5, 12, -6, 20); p.AddLines(5, 12, 6, 20); p.Stroke(ML, 3.2f); p.Stroke(MetalL, 1.4f);
                Spark(0, 22, 9);
                p.Begin(); p.AddCircle(11, -8, 1.5f); p.Fill(((int)(t * 3) & 1) == 0 ? Col.Hex(0x7dff7a) : Col.Hex(0x2c6b3a));
                p.Restore();
            }

            void SubBot()
            {
                Shadow(20);
                Col body = Col.Hsl(d.hue, 0.5f, 0.6f), bl = Col.Hsl(d.hue + 10, 0.5f, 0.18f), bd = Col.Hsl(d.hue, 0.5f, 0.42f);
                float lean = Ak.Wave(t, 1.6f) * 2;
                p.Circle(0, -6, 6, Col.Hex(0x2b2e35), Col.Hex(0x101216), LW * 0.8f);
                p.Save(); p.Rotate(lean);
                p.Begin(); p.AddRoundPoly(4, -13, -12, 13, -12, 17, -44, -17, -44); p.Paint(body, bl, LW);
                // necktie: it is in sales
                p.Begin(); p.AddPoly(-2, -42, 2, -42, 3.4f, -27, 0, -23, -3.4f, -27); p.Paint(Ak.Red, Col.Hex(0x6d0f0f), 1.1f);
                // arms: a contract and a pen
                Limb(bd, bl, 4.2f, -16, -38, -26, -32, -27, -22);
                p.Begin(); p.AddRectRot(-29, -17, 12, 15, -10, 1); p.Paint(Ak.Paper, Col.Hex(0x7a705a), 1.1f);
                p.Begin(); for (int i = 0; i < 4; i++) { p.MoveTo(-33, -22 + i * 3f); p.LineTo(-25.5f, -23.2f + i * 3f); } p.Stroke(Col.Hex(0x7a705a), 0.8f);
                p.Circle(-27, -12, 1.5f, Ak.Stamp);
                Limb(bd, bl, 4.2f, 16, -38, 27, -40, 30, -51 + Bob(0.5f, 1.5f));
                p.Begin(); p.AddLines(30, -51 + Bob(0.5f, 1.5f), 33, -60 + Bob(0.5f, 1.5f)); p.Stroke(ML, 2.4f);
                // screen head with a fixed smile
                p.Rect(-19, -72, 38, 28, MetalL, ML, LW, 6);
                p.Rect(-15, -68.5f, 30, 21, Ak.Screen, ML, 1.3f, 3.5f);
                Col px = Col.Hex(0x7dffc8);
                p.Begin(); p.AddArc(-7, -59, 3.2f, 180, 360); p.AddArc(7, -59, 3.2f, 180, 360); p.Stroke(px, 2f);
                p.Begin(); p.MoveTo(-8, -55); p.CubicTo(-4, -49, 4, -49, 8, -55); p.Close(); p.Fill(px);
                p.Begin(); p.AddLines(0, -72, 0, -79); p.Stroke(ML, 2f); p.Circle(0, -80.5f, 2.4f, Ak.Hazard, ML, 1f);
                p.Restore();
            }

            // ------------------------------------------------------------------ people

            void HumanLegs(Col trousers, Col boots, float hip = 9, float len = 22)
            {
                p.Begin(); p.AddLines(-hip * 0.6f, -len, -hip, -3); p.AddLines(hip * 0.6f, -len, hip, -3);
                p.Stroke(SkinLine.Dark(0.5f), 7.4f + LW * 1.6f); p.Stroke(trousers, 7.4f);
                p.Begin(); p.AddRect(-hip - 6, -5, 11, 5, 2.4f); p.AddRect(hip - 5, -5, 11, 5, 2.4f); p.Paint(boots, Ak.Ink, LW * 0.75f);
            }

            void HumanHead(float y, float r, Col skin)
            {
                p.Circle(0, y, r, skin, SkinLine, LW * 0.9f);
            }

            void Pensioner()
            {
                Shadow(22);
                Col coat = Col.Hsl(d.hue, 0.38f, 0.5f), coatD = Col.Hsl(d.hue, 0.4f, 0.34f), cline = Col.Hsl(d.hue + 10, 0.4f, 0.16f);
                float shake = Ak.Wave(t, 0.4f) * 6;
                // tartan shopping trolley-bag
                p.Begin(); p.AddLines(-30, -34, -27, -8); p.Stroke(ML, 2.2f);
                p.Rect(-34, -27, 14, 20, Col.Hex(0xb33a3a), Col.Hex(0x4a1212), LW * 0.8f, 3);
                p.Begin(); p.MoveTo(-34, -20); p.LineTo(-20, -20); p.MoveTo(-34, -14); p.LineTo(-20, -14); p.MoveTo(-29, -27); p.LineTo(-29, -7); p.MoveTo(-24.5f, -27); p.LineTo(-24.5f, -7); p.Stroke(Col.Hex(0xf2d27a, 0.8f), 1f, false);
                p.Circle(-27, -4, 3.6f, Col.Hex(0x2b2e35), Col.Hex(0x101216), 1.4f);
                // legs: thick tights, sensible shoes
                p.Begin(); p.AddLines(-6, -14, -6.5f, -3); p.AddLines(6, -14, 6.5f, -3); p.Stroke(cline, 5f + LW * 1.5f); p.Stroke(Col.Hex(0xb98f6c), 5f);
                p.Begin(); p.AddRect(-12, -4.5f, 9.5f, 4.5f, 2); p.AddRect(3, -4.5f, 9.5f, 4.5f, 2); p.Paint(Col.Hex(0x4a3a30), Ak.Ink, LW * 0.7f);
                // coat
                p.Begin(); p.AddBlob(0.5f, -15, -13, -15, -36, -7, -45, 7, -45, 15, -36, 16, -13); p.Paint(coat, cline, LW);
                p.Begin(); p.MoveTo(0, -44); p.LineTo(0, -14); p.Stroke(cline.A(0.7f), 1.4f);
                p.Begin(); p.AddCircle(2.6f, -36, 1.3f); p.AddCircle(2.6f, -29, 1.3f); p.AddCircle(2.6f, -22, 1.3f); p.Fill(coatD);
                // handbag arm, mid-swing
                p.Save(); p.Translate(13, -39); p.Rotate(-58 + shake);
                Limb(coat, cline, 5.6f, 0, 0, 13, 0);
                p.Begin(); p.AddArc(20, 0, 5, 150, 390); p.Stroke(Col.Hex(0x3a2418), 2f);
                p.Rect(13.5f, 2, 13, 11, Col.Hex(0x7b4a2a), Col.Hex(0x2d190c), LW * 0.8f, 2.5f);
                p.Circle(20, 4, 1.4f, Ak.Gold);
                p.Restore();
                Limb(coat, cline, 5.6f, -13, -39, -22, -34, -29, -35);
                // head: set hair, glasses, pursed mouth
                p.Begin(); p.AddCircle(-8.5f, -58, 6); p.AddCircle(0, -62.5f, 7); p.AddCircle(8.5f, -58, 6); p.AddCircle(-10, -51, 4.6f); p.AddCircle(10, -51, 4.6f);
                p.Paint(Col.Hex(0xe6e0f0), Col.Hex(0x6c6384), LW * 0.8f);
                HumanHead(-52, 9.6f, Skin1);
                p.Begin(); p.AddCircle(-4.2f, -52.5f, 3.6f); p.AddCircle(4.2f, -52.5f, 3.6f); p.Paint(Col.White.A(0.85f), Ak.Ink, 1.2f);
                p.Begin(); p.AddCircle(-3.6f, -52, 1.2f); p.AddCircle(3.6f, -52, 1.2f); p.Fill(Ak.Ink);
                p.Begin(); p.MoveTo(-8.5f, -57.5f); p.LineTo(-1.5f, -55.5f); p.MoveTo(8.5f, -57.5f); p.LineTo(1.5f, -55.5f); p.Stroke(SkinLine, 1.6f);
                p.Begin(); p.MoveTo(-2.6f, -45.6f); p.CubicTo(-1, -47, 1, -47, 2.6f, -45.6f); p.Stroke(Col.Hex(0xa1304a), 1.7f);
            }

            void Raider()
            {
                Shadow(22);
                Col vest = Ak.Hazard, tr = Col.Hex(0x3c4654);
                float sw = Ak.Wave(t, 1.1f) * 4;
                HumanLegs(tr, Col.Hex(0x2a2520));
                p.Begin(); p.AddBlob(0.5f, -13, -20, -15, -40, -7, -47, 7, -47, 15, -40, 13, -20); p.Paint(Col.Hsl(d.hue, 0.35f, 0.34f), Ak.Ink, LW);
                // hi-vis vest
                p.Begin(); p.AddPoly(-13, -21, -14.5f, -41, -5, -46, -2, -22); p.AddPoly(13, -21, 14.5f, -41, 5, -46, 2, -22); p.Paint(vest, Col.Hex(0x6b5208), 1.4f);
                p.Begin(); p.AddRect(-13.6f, -31, 11, 2.6f); p.AddRect(2.6f, -31, 11, 2.6f); p.Fill(Col.Hex(0xe8eef2));
                // ticket machine on a stick, as a club
                p.Save(); p.Translate(14, -41); p.Rotate(-50 + sw);
                Limb(Col.Hsl(d.hue, 0.35f, 0.34f), Ak.Ink, 5.6f, 0, 0, 12, 0);
                p.Begin(); p.AddLines(12, 6, 12, -22); p.Stroke(ML, 4.2f); p.Stroke(Ak.Wood, 2f);
                p.Rect(6, -36, 12, 15, Col.Hex(0x4f5b66), ML, LW * 0.8f, 2);
                p.Begin(); p.AddRect(8, -34, 8, 4.5f, 1); p.Fill(Col.Hex(0x9be564));
                p.Begin(); p.AddRect(9, -26.5f, 6, 1.6f); p.Fill(Ak.Ink);
                p.Restore();
                Limb(Col.Hsl(d.hue, 0.35f, 0.34f), Ak.Ink, 5.6f, -14, -41, -23, -34, -20, -25);
                // head: bandana mask, traffic cone for a helmet
                HumanHead(-55, 9.6f, Col.Hex(0xd9a57c));
                p.Begin(); p.AddBlob(0.5f, -9.6f, -53, 9.6f, -53, 8, -45.5f, 0, -43, -8, -45.5f); p.Paint(Ak.Stamp, Col.Hex(0x5a120e), 1.3f);
                p.Begin(); p.AddCircle(-3.8f, -57, 1.5f); p.AddCircle(3.8f, -57, 1.5f); p.Fill(Ak.Ink);
                p.Begin(); p.MoveTo(-7.5f, -61); p.LineTo(-1.6f, -59); p.MoveTo(7.5f, -61); p.LineTo(1.6f, -59); p.Stroke(SkinLine, 1.8f);
                p.Begin(); p.AddPoly(-12, -62, 12, -62, 3.5f, -84, -3.5f, -84); p.Paint(Col.Hex(0xff7a1a), Col.Hex(0x7a3306), LW * 0.85f);
                p.Begin(); p.AddPoly(-8.4f, -69, 8.4f, -69, 6.4f, -74, -6.4f, -74); p.Fill(Col.White);
                p.Rect(-14.5f, -64, 29, 3.6f, Col.Hex(0xff7a1a), Col.Hex(0x7a3306), 1.3f, 1.2f);
            }

            void Rival()
            {
                Shadow(22);
                Col uni = Col.Hsl(d.hue, 0.45f, 0.42f), uniD = Col.Hsl(d.hue, 0.5f, 0.28f), ul = Col.Hsl(d.hue + 10, 0.5f, 0.13f);
                HumanLegs(uniD, Col.Hex(0x15171c), 9, 22);
                p.Begin(); p.AddRect(-15, -5.6f, 11, 1.6f); p.AddRect(4, -5.6f, 11, 1.6f); p.Fill(Col.White.A(0.5f));   // very shiny boots
                p.Begin(); p.AddBlob(0.5f, -14, -20, -16, -41, -7, -47, 7, -47, 16, -41, 14, -20); p.Paint(uni, ul, LW);
                p.Rect(-14, -25, 28, 4, Col.Hex(0x15171c), ul, 1.1f); p.Rect(-3, -26, 6, 6, Ak.Gold, Col.Hex(0x7a5310), 1f, 1);
                p.Begin(); p.AddRect(-11.5f, -41, 7, 2); p.AddRect(-11.5f, -38, 7, 2); p.Fill(Ak.Gold);
                // rifle held smartly across the chest
                p.Begin(); p.AddLines(-20, -24, 18, -44); p.Stroke(Ak.Ink, 5.4f); p.Stroke(Col.Hex(0x4a525c), 2.8f);
                p.Begin(); p.AddLines(-22, -23, -14, -27); p.Stroke(Ak.Ink, 7.4f); p.Stroke(Ak.Wood, 4.6f);
                Limb(uni, ul, 5.6f, -15, -41, -20, -32, -11, -29); Limb(uni, ul, 5.6f, 15, -41, 17, -33, 8, -38);
                HumanHead(-55, 9.6f, Col.Hex(0xe8b48c));
                // sunglasses, smirk, beret
                p.Begin(); p.AddRect(-9, -58.5f, 8, 5, 2); p.AddRect(1, -58.5f, 8, 5, 2); p.AddRect(-2, -57.4f, 4, 1.4f); p.Fill(Ak.Ink);
                p.Begin(); p.MoveTo(-3, -49.5f); p.CubicTo(0, -48, 4, -48.6f, 6, -51.5f); p.Stroke(SkinLine, 1.7f);
                p.Begin(); p.AddBlob(0.5f, -11, -61, -8, -69, 4, -70.5f, 14, -66, 10, -60.5f); p.Paint(Col.Hex(0x8c1d2b), Col.Hex(0x3d0911), LW * 0.8f);
                p.Circle(-5, -65, 2, Ak.Gold, Col.Hex(0x7a5310), 0.9f);
            }

            void Cultist()
            {
                Shadow(22);
                Col robe = Col.Hsl(d.hue, 0.45f, 0.4f), robeD = Col.Hsl(d.hue, 0.5f, 0.25f), rl = Col.Hsl(d.hue + 10, 0.5f, 0.12f);
                Col glow = Col.Hex(0x7df0ff);
                float sway = Ak.Wave(t, 2.4f) * 2, pu = 0.7f + 0.3f * Ak.Wave(t, 1.3f);
                p.Save(); p.Rotate(sway * 0.6f);
                p.Begin(); p.AddBlob(0.4f, -20, 0, -16, -34, -9, -50, 9, -50, 16, -34, 20, 0, 8, -2.5f, 0, 0, -8, -2.5f); p.Paint(robe, rl, LW);
                p.Begin(); p.AddPoly(-3.4f, -40, 3.4f, -40, 5, 0, -5, 0); p.Fill(robeD);
                // the sacred progress wheel
                p.Circle(0, -27, 7.4f, robeD, rl, 1.2f);
                float rot = t * 120;
                p.Begin(); p.AddArc(0, -27, 4.6f, rot, rot + 250); p.Stroke(glow.A(pu), 2.2f);
                // arms raised with the holy tablet
                Limb(robe, rl, 6.4f, -15, -40, -25, -48, -22, -60);
                Limb(robe, rl, 6.4f, 15, -40, 25, -48, 22, -60);
                p.Circle(0, -66, 12, glow.A(0.18f * pu));
                p.Rect(-9, -72, 18, 12, Col.Hex(0x1b232b), rl, 1.4f, 2.4f);
                p.Rect(-7, -70.3f, 14, 8.6f, glow.A(0.9f), 1.4f);
                p.Begin(); p.AddRect(-5, -67, 6 + 3 * Ak.Wave(t, 3f), 2); p.Fill(Col.White);
                // hood
                p.Begin(); p.AddBlob(0.5f, -13, -41, -14, -57, 0, -67, 14, -57, 13, -41, 0, -37); p.Paint(robe, rl, LW);
                p.Begin(); p.AddBlob(0.5f, -8.6f, -44, -9, -55, 0, -60, 9, -55, 8.6f, -44, 0, -41.5f); p.Fill(Col.Hex(0x120a1c));
                p.Begin(); p.AddEllipse(-3.8f, -50.5f, 2.2f, 1.6f); p.AddEllipse(3.8f, -50.5f, 2.2f, 1.6f); p.Fill(glow);
                p.Restore();
            }

            // ------------------------------------------------------------------ the Vrell (alien forces)

            /// <summary>rank 0 infantry, 1 zapper with a gun bigger than it is, 2 officer.</summary>
            void Vrell(int rank)
            {
                Shadow(22);
                Col skin = Col.Hsl(d.hue, 0.5f, 0.6f), skinD = Col.Hsl(d.hue + 14, 0.5f, 0.42f), sl = Col.Hsl(d.hue + 18, 0.55f, 0.16f);
                Col arm = rank == 2 ? Col.Hex(0x3a2a55) : Col.Hex(0x4a5560), armL = rank == 2 ? Col.Hex(0x5a4384) : Col.Hex(0x6d7b88);
                float bob = Bob(1.9f, 1f);
                if (rank == 2)
                {
                    // cape
                    p.Begin(); p.AddBlob(0.4f, -11, -40, 11, -40, 24, -3, 8, -6, -8, -6, -24, -3); p.Paint(Col.Hex(0xb3243c), Col.Hex(0x4d0c1a), LW);
                }
                // three toes each
                p.Begin(); p.AddLines(-6, -16, -8, -3); p.AddLines(6, -16, 8, -3); p.Stroke(sl, 5.6f + LW * 1.5f); p.Stroke(skinD, 5.6f);
                p.Begin(); p.AddEllipse(-10, -2.6f, 7, 2.8f); p.AddEllipse(10, -2.6f, 7, 2.8f); p.Paint(skinD, sl, LW * 0.8f);
                p.Save(); p.Translate(0, bob);
                // armoured torso
                p.Begin(); p.AddRoundPoly(5, -13, -14, 13, -14, 15, -40, -15, -40); p.Paint(arm, ML, LW);
                p.Begin(); p.AddRoundPoly(3, -9, -19, 9, -19, 11, -36, -11, -36); p.Fill(armL);
                p.Circle(0, -27.5f, 3.4f, Col.Hsl(d.hue + 150, 0.9f, 0.65f), ML, 1.1f);
                if (rank == 2) { p.Begin(); p.AddStar(-7, -33, 2.6f, 1.1f, 5); p.AddStar(7, -33, 2.6f, 1.1f, 5); p.AddStar(-7, -22, 2.2f, 1f, 5); p.Fill(Ak.Gold); }
                // head: wide and flat like an anvil, with two feelers
                p.Begin(); p.AddCurve(-9, -60, -14, -70, -19 + bob, -75); p.AddCurve(9, -60, 14, -70, 19 - bob, -75); p.Stroke(sl, 2.4f + LW * 1.3f); p.Stroke(skin, 2.4f);
                p.Begin(); p.AddCircle(-19 + bob, -75, 2.8f); p.AddCircle(19 - bob, -75, 2.8f); p.Paint(Col.Hsl(d.hue + 150, 0.9f, 0.65f), sl, 1.1f);
                p.Begin(); p.AddBlob(0.5f, -24, -52, -19, -62, 0, -66, 19, -62, 24, -52, 12, -41, 0, -39, -12, -41); p.Paint(skin, sl, LW);
                p.Begin(); p.AddBlob(0.5f, -19, -53, -15, -60, 0, -63, 12, -60, 10, -50, -8, -46); p.Fill(Col.Hsl(d.hue - 8, 0.55f, 0.7f));
                Eyes(0, -52, 9.5f, 5.6f, skin, sl, rank == 1 ? 0.3f : 1f);
                p.Begin(); p.MoveTo(-4.5f, -43.5f); p.CubicTo(-2, -45.5f, 2, -45.5f, 4.5f, -43.5f); p.Stroke(sl, 1.8f);
                if (rank == 1)
                {
                    // goggles pushed up, and The Big Gun
                    p.Begin(); p.AddRect(-13, -64.5f, 11, 5, 2.4f); p.AddRect(2, -64.5f, 11, 5, 2.4f); p.Paint(Col.Hex(0xffd36a), ML, 1.1f);
                    Limb(skin, sl, 4.6f, -13, -36, -22, -28); Limb(skin, sl, 4.6f, 13, -36, 9, -26);
                    p.Save(); p.Translate(-4, -26); p.Rotate(-7 + Ak.Wave(t, 0.9f) * 2);
                    p.Rect(-34, -8, 50, 14, Col.Hex(0x59636e), ML, LW, 5);
                    p.Rect(-46, -5.5f, 14, 9, Col.Hex(0x39424b), ML, LW * 0.8f, 2);
                    p.Begin(); p.AddRect(-27, -11, 6, 4); p.AddRect(-14, -11, 6, 4); p.AddRect(-1, -11, 6, 4); p.Fill(Col.Hsl(d.hue + 150, 0.9f, 0.65f));
                    p.Circle(-48, -1, 5.5f + Ak.Wave(t, 0.3f), Col.Hsl(d.hue + 150, 0.95f, 0.7f, 0.8f));
                    p.Circle(-48, -1, 2.4f, Col.White);
                    p.Restore();
                }
                else if (rank == 2)
                {
                    // tall officer's crest and a swagger stick, pointing the wrong way
                    p.Begin(); p.AddPoly(-8, -64, 8, -64, 6, -79, 0, -84, -6, -79); p.Paint(Col.Hex(0x3a2a55), ML, LW * 0.85f);
                    p.Rect(-9, -66.5f, 18, 4, Ak.Gold, Col.Hex(0x7a5310), 1.1f, 1);
                    p.Begin(); p.AddStar(0, -74, 3.2f, 1.4f, 5); p.Fill(Ak.Gold);
                    Limb(skin, sl, 4.6f, -14, -36, -20, -27);
                    p.Save(); p.Translate(14, -37); p.Rotate(-28 + Ak.Wave(t, 0.7f) * 8);
                    Limb(skin, sl, 4.6f, 0, 0, 12, 0);
                    p.Begin(); p.AddLines(10, 1, 31, -3); p.Stroke(ML, 3.4f); p.Stroke(Ak.Gold, 1.5f);
                    p.Restore();
                }
                else
                {
                    // bowl helmet and a ray rifle
                    p.Begin(); p.AddSector(0, -58, 17, 195, 345); p.Paint(Col.Hex(0x6d7b88), ML, LW * 0.85f);
                    Limb(skin, sl, 4.6f, 13, -36, 20, -28);
                    Limb(skin, sl, 4.6f, -13, -36, -19, -30);
                    p.Save(); p.Translate(-17, -29); p.Rotate(-12);
                    p.Rect(-16, -3, 26, 6.5f, Col.Hex(0x59636e), ML, LW * 0.8f, 2.5f);
                    p.Circle(-18, 0.2f, 3.2f, Col.Hsl(d.hue + 150, 0.95f, 0.7f), ML, 1f);
                    p.Restore();
                }
                p.Restore();
            }

            void Probe()
            {
                Shadow(16, 0, 0.12f);
                Col body = Col.Hsl(d.hue, 0.3f, 0.66f), bd = Col.Hsl(d.hue, 0.35f, 0.44f), bl = Col.Hsl(d.hue + 10, 0.4f, 0.16f);
                float bob = Bob(2f, 2.4f), sw = Ak.Wave(t, 1.3f) * 3;
                p.Save(); p.Translate(0, -42 + bob);
                // dangling instruments. You know what they are for.
                p.Begin(); p.AddCurve(-8, 12, -12 + sw, 22, -7 + sw, 31); p.AddCurve(8, 12, 13 - sw, 21, 10 - sw, 29); p.AddCurve(0, 14, 1 + sw * 0.5f, 24, 0, 34);
                p.Stroke(bl, 4.2f); p.Stroke(MetalL, 1.8f);
                p.Begin(); p.AddArc(-7 + sw, 34, 3, 200, 520); p.Stroke(bl, 1.8f);
                p.Circle(10 - sw, 31, 2.6f, Col.Hsl(d.hue + 150, 0.9f, 0.6f), bl, 1f);
                p.Begin(); p.AddPoly(-1.6f, 34, 1.6f, 34, 0, 41); p.Paint(MetalL, bl, 0.9f);
                p.Begin(); p.AddLines(4, -15, 9, -25); p.Stroke(bl, 2f); p.Circle(9.5f, -26.5f, 2.2f, Ak.Red, bl, 0.9f);
                p.Circle(0, 0, 16.5f, bd, bl, LW);
                p.Circle(-1.4f, -1.6f, 14, body);
                p.Begin(); p.AddRingSeg(0, 0, 14.6f, 16.5f, 20, 160); p.Fill(Col.Hsl(d.hue + 150, 0.8f, 0.6f, 0.9f));
                p.Circle(0, -1, 8.4f, Col.White, bl, LW * 0.7f);
                p.Circle(1 + Ak.Wave(t, 3f), 0, 4.4f, Col.Hsl(d.hue + 150, 0.8f, 0.45f));
                p.Circle(1 + Ak.Wave(t, 3f), 0, 2.2f, Ak.Ink);
                p.Begin(); p.AddEllipseRot(-9, -9, 1.6f, 4.4f, 40); p.Fill(Col.White.A(0.7f));
                p.Restore();
            }

            void Saucer()
            {
                Shadow(24, 0, 0.12f);
                Col hull = Col.Hsl(d.hue, 0.25f, 0.68f), hullD = Col.Hsl(d.hue, 0.3f, 0.46f), hl = Col.Hsl(d.hue + 10, 0.4f, 0.16f);
                float bob = Bob(1.7f, 2.2f), tilt = -8 + Ak.Wave(t, 2.6f) * 4;
                // tractor beam
                p.Begin(); p.AddPoly(-8, -32 + bob, 8, -32 + bob, 19, 0, -19, 0); p.Fill(Col.Hex(0xb6ff8a, 0.28f));
                p.Save(); p.Translate(0, -42 + bob); p.Rotate(tilt);
                // dome with a small furious pilot
                p.Begin(); p.AddSector(0, -3, 15, 180, 360); p.Paint(Col.Hex(0xbfefff, 0.7f), hl, LW * 0.85f);
                p.Begin(); p.AddSector(0, -3, 8, 180, 360); p.Fill(Col.Hsl(d.hue - 30, 0.5f, 0.55f));
                p.Begin(); p.AddCircle(-3, -7, 1.6f); p.AddCircle(3, -7, 1.6f); p.Fill(Ak.Ink);
                p.Begin(); p.AddEllipseRot(-9, -11, 1.4f, 4, 40); p.Fill(Col.White.A(0.8f));
                p.Ellipse(0, 0, 33, 9, hullD, hl, LW);
                p.Ellipse(0, -2.2f, 31, 6.6f, hull);
                p.Begin(); p.AddSector(0, 6, 12, 0, 180); p.Paint(hullD, hl, LW * 0.8f);
                int lit = (int)(t * 6);
                p.Begin(); for (int i = 0; i < 5; i++) p.AddCircle(-22 + i * 11, 1.6f - Math.Abs(i - 2) * 1.2f, 2.3f);
                p.Paint(Col.Hex(0xfff09a), hl, 0.9f);
                p.Circle(-22 + (lit % 5) * 11, 1.6f - Math.Abs(lit % 5 - 2) * 1.2f, 2.3f, Ak.Red);
                // go-faster stripe and a dent
                p.Begin(); p.AddArc(18, -3, 4, 200, 300); p.Stroke(hl.A(0.6f), 1.2f);
                p.Restore();
            }

            // ------------------------------------------------------------------ beasts

            void Rat()
            {
                Shadow(27);
                Col fur = Col.Hsl(d.hue, 0.8f, 0.55f), furD = Col.Hsl(d.hue + 14, 0.75f, 0.38f), fl = Col.Hsl(d.hue + 20, 0.7f, 0.16f);
                float pu = 1f + 0.04f * Ak.Wave(t, 1.3f), tw = Ak.Wave(t, 0.9f) * 3;
                p.Ellipse(2, -16, 34 * pu, 23 * pu, Col.Hsl(d.hue, 1f, 0.6f, 0.2f));
                // tail
                p.TaperPath(4.6f, 1.2f, 0, 22, -8, 36, -4, 44, -14 + tw, 38, -26 + tw); p.Paint(Ak.Pink, Col.Hex(0x8e3c58), LW * 0.8f);
                p.Begin(); p.AddEllipse(-6, -3, 6, 3); p.AddEllipse(16, -3, 7, 3); p.Paint(Ak.Pink, Col.Hex(0x8e3c58), LW * 0.7f);
                p.Begin(); p.AddBlob(0.5f, -30, -10, -24, -22, -8, -30, 14, -30, 26, -20, 26, -6, 6, -3, -20, -4); p.Paint(fur, fl, LW);
                p.Begin(); p.AddBlob(0.5f, -22, -12, -16, -21, -4, -26, 10, -25, 16, -17, 4, -10); p.Fill(Col.Hsl(d.hue - 10, 0.9f, 0.68f));
                // ears
                p.Begin(); p.AddCircle(-12, -31, 7.5f); p.AddCircle(-23, -27, 6.4f); p.Paint(fur, fl, LW * 0.9f);
                p.Begin(); p.AddCircle(-12, -31, 4.4f); p.AddCircle(-23, -27, 3.6f); p.Fill(Ak.Pink);
                Eyes(-21, -17, 5.6f, 3.8f, fur, fl);
                p.Circle(-31.5f, -10, 2.6f, Ak.Pink, Col.Hex(0x8e3c58), 1f);
                p.Begin(); p.AddRect(-28, -7, 2.6f, 4.6f, 0.6f); p.AddRect(-25, -7, 2.6f, 4.4f, 0.6f); p.Paint(Col.Hex(0xfffbe9), fl, 0.9f);
                p.Begin(); p.MoveTo(-30, -9); p.LineTo(-40, -12); p.MoveTo(-30, -8); p.LineTo(-40, -6); p.Stroke(fl.A(0.6f), 0.9f);
            }

            void Corgi()
            {
                Shadow(30);
                Col fur = Col.Hsl(d.hue, 0.75f, 0.56f), fl = Col.Hsl(d.hue + 8, 0.7f, 0.18f), white = Col.Hex(0xfff6ea);
                float wag = Ak.Wave(t, 0.3f) * 8, pant = Ak.Wave(t, 0.5f) * 0.8f;
                // legs: there is not much of them
                p.Begin(); p.AddRect(-14, -9, 7, 9, 3); p.AddRect(-3, -9, 7, 9, 3); p.AddRect(14, -9, 7, 9, 3); p.AddRect(24, -9, 7, 9, 3); p.Paint(white, fl, LW * 0.8f);
                // fluffy rear and nub tail
                p.Save(); p.Translate(31, -21); p.Rotate(wag); p.Ellipse(4, -3, 4.6f, 3.4f, fur, fl, LW * 0.8f); p.Restore();
                p.Begin(); p.AddBlob(0.5f, -16, -8, -18, -24, 0, -29, 24, -28, 34, -18, 32, -8); p.Paint(fur, fl, LW);
                p.Begin(); p.AddBlob(0.5f, -14, -8, -12, -15, 4, -13, 20, -12, 26, -8); p.Fill(white);
                // two heads, one slightly ahead of the other
                for (int i = 1; i >= 0; i--)
                {
                    float hx = -20 + i * 15, hy = -34 - i * 9 + (i == 0 ? pant : -pant);
                    p.Begin(); p.AddPoly(hx - 11, hy - 5, hx - 13, hy - 21, hx - 3, hy - 11); p.AddPoly(hx + 11, hy - 5, hx + 13, hy - 21, hx + 3, hy - 11); p.Paint(fur, fl, LW * 0.9f);
                    p.Begin(); p.AddPoly(hx - 9.5f, hy - 8, hx - 11.5f, hy - 17, hx - 5.5f, hy - 11); p.AddPoly(hx + 9.5f, hy - 8, hx + 11.5f, hy - 17, hx + 5.5f, hy - 11); p.Fill(Ak.Pink);
                    p.Circle(hx, hy, 12, fur, fl, LW);
                    p.Begin(); p.AddBlob(0.5f, hx - 2, hy - 11, hx + 2, hy - 11, hx + 7.5f, hy + 4, hx, hy + 10.5f, hx - 7.5f, hy + 4); p.Fill(white);
                    Eyes(hx, hy - 2.5f, 5.2f, 3.1f, fur, fl, i == 0 ? 1f : 0.4f);
                    p.Begin(); p.AddBlob(0.5f, hx - 2.4f, hy + 2.6f, hx + 2.4f, hy + 2.6f, hx, hy + 5.4f); p.Fill(Ak.Ink);
                    if (i == 0) { p.Begin(); p.AddPoly(hx - 4.6f, hy + 7, hx - 2.6f, hy + 10.5f, hx - 0.8f, hy + 7.2f); p.AddPoly(hx + 4.6f, hy + 7, hx + 2.6f, hy + 10.5f, hx + 0.8f, hy + 7.2f); p.Paint(Col.Hex(0xfffbe9), fl, 0.8f); }
                    else { p.Begin(); p.AddRect(hx - 1.8f, hy + 7, 3.8f, 5.5f + pant, 1.8f); p.Paint(Col.Hex(0xf2708c), Col.Hex(0x9b2f4c), 0.9f); }
                }
            }

            void Bog()
            {
                Shadow(30);
                Col mud = Col.Hsl(d.hue, 0.34f, 0.34f), mudL = Col.Hsl(d.hue - 10, 0.4f, 0.46f), ml = Col.Hsl(d.hue + 14, 0.4f, 0.12f);
                float heave = Ak.Wave(t, 2.6f) * 1.5f;
                // reeds
                p.Begin(); p.AddLines(8, -50, 13, -72); p.AddLines(14, -48, 22, -64); p.Stroke(Col.Hex(0x5f7a2c), 2f);
                p.Begin(); p.AddEllipseRot(13.6f, -74, 2.2f, 5.5f, 12); p.AddEllipseRot(23, -66, 2, 5, 26); p.Fill(Col.Hex(0x6b4423));
                // raised mud arms
                p.TaperPath(11, 6, 3, -20, -26, -32, -38, -31, -54 + heave); p.Paint(mud, ml, LW);
                p.TaperPath(11, 6, 3, 20, -26, 33, -36, 34, -50 - heave); p.Paint(mud, ml, LW);
                p.Begin(); p.AddDrop(-32, -42, 2, 6); p.AddDrop(35, -38, 1.8f, 5.5f); p.Paint(mud, ml, 1.2f);
                p.Begin(); p.AddBlob(0.5f, -30, 0, -27, -20, -19, -42, -4, -54 - heave, 12, -50 - heave, 24, -34, 29, -14, 31, 0, 14, -3, 0, 0, -14, -3); p.Paint(mud, ml, LW);
                p.Begin(); p.AddBlob(0.5f, -22, -12, -19, -30, -6, -46 - heave, 8, -44 - heave, 16, -32, 12, -16, -6, -8); p.Fill(mudL);
                // lily pad hat
                p.Begin(); p.AddSector(-5, -53.5f - heave, 9, 200, 510); p.Paint(Col.Hex(0x7bbf4a), Col.Hex(0x2f5a1a), 1.3f);
                p.Circle(-4, -57 - heave, 2.4f, Ak.Pink, Col.Hex(0x8e3c58), 0.9f);
                // glowing eyes and a wide, dripping mouth
                p.Begin(); p.AddEllipse(-7, -36, 5, 5.6f); p.AddEllipse(8, -37, 5.6f, 6.2f); p.Paint(Col.Hex(0xf4ff9a), ml, LW * 0.7f);
                p.Begin(); p.AddCircle(-6, -35.5f, 2); p.AddCircle(9, -36.5f, 2.2f); p.Fill(Ak.Ink);
                p.Begin(); p.MoveTo(-13, -42); p.LineTo(-3, -39.5f); p.MoveTo(15, -44); p.LineTo(4, -40.5f); p.Stroke(ml, 2.2f);
                p.Begin(); p.MoveTo(-13, -24); p.CubicTo(-6, -28, 8, -28, 15, -24); p.CubicTo(8, -14, -6, -14, -13, -24); p.Close(); p.Paint(Col.Hex(0x1c1410), ml, LW * 0.7f);
                p.Begin(); p.AddDrop(-5, -15, 1.5f, 7); p.AddDrop(6, -14, 1.3f, 6); p.Fill(mudL);
                p.Begin(); p.AddCircle(-18, -9, 2.4f); p.AddCircle(20, -20, 1.8f); p.AddCircle(-23, -23, 1.5f); p.Fill(ml.A(0.5f));
            }

            void Swan()
            {
                Shadow(30);
                Col white = Col.Hex(0xfbfbf4), shade = Col.Hex(0xd5dde2), wl = Col.Hex(0x4d5a66);
                float flap = Ak.Wave(t, 0.9f) * 6, hiss = Ak.Wave(t, 0.4f) * 1.5f;
                // feet
                p.Begin(); p.AddLines(-4, -8, -5, -2); p.AddLines(8, -8, 9, -2); p.Stroke(Ak.Ink, 4.6f); p.Stroke(Col.Hex(0x3a3f45), 2.4f);
                p.Begin(); p.AddPoly(-12, -1, -5, -4.5f, 0, -1); p.AddPoly(2, -1, 9, -4.5f, 15, -1); p.Paint(Col.Hex(0x3a3f45), Ak.Ink, 1.2f);
                // wings up: it means business
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Save(); p.Translate(side * 6 + 3, -26); p.Scale(side, 1); p.Rotate(-flap);
                    p.Begin(); p.AddBlob(0.5f, 0, 2, 12, -18, 30, -34, 38, -28, 33, -18, 35, -9, 26, -5, 26, 3, 14, 5); p.Paint(side < 0 ? shade : white, wl, LW);
                    p.Begin(); p.MoveTo(10, -4); p.LineTo(30, -24); p.MoveTo(10, 0); p.LineTo(27, -10); p.MoveTo(9, 3); p.LineTo(22, 0); p.Stroke(wl.A(0.5f), 1.2f);
                    p.Restore();
                }
                p.Begin(); p.AddBlob(0.5f, -16, -10, -14, -26, 0, -33, 16, -30, 24, -20, 20, -8, 2, -5); p.Paint(white, wl, LW);
                p.Begin(); p.AddBlob(0.5f, -10, -8, -6, -14, 8, -12, 18, -10, 4, -6); p.Fill(shade);
                // S-bend neck, lowered to hiss
                p.TaperPath(8.5f, 6.5f, 0, -8, -26, -21, -40, -6, -52, -17 + hiss, -64); p.Paint(white, wl, LW);
                p.Circle(-18 + hiss, -66, 7.6f, white, wl, LW);
                p.Begin(); p.AddPoly(-24 + hiss, -70, -24 + hiss, -62.5f, -38 + hiss, -63.5f); p.Paint(Col.Hsl(24, 0.95f, 0.55f), Col.Hex(0x6b2a06), LW * 0.75f);
                p.Circle(-24.5f + hiss, -68.5f, 3, Ak.Ink);
                p.Begin(); p.AddPoly(-25 + hiss, -64, -36 + hiss, -63.2f, -26 + hiss, -59.5f); p.Paint(Col.Hex(0x3b0f22), Col.Hex(0x6b2a06), 1f);
                p.Circle(-17 + hiss, -67.5f, 2.4f, Ak.Ink);
                p.Begin(); p.MoveTo(-21 + hiss, -72.5f); p.LineTo(-13.5f + hiss, -69.6f); p.Stroke(Ak.Ink, 2f);
            }

            void CyberMutant()
            {
                Shadow(25);
                Col flesh = Col.Hsl(d.hue, 0.45f, 0.62f), fd = Col.Hsl(d.hue + 12, 0.45f, 0.44f), fl = Col.Hsl(d.hue + 16, 0.5f, 0.17f);
                float tw = Ak.Wave(t, 0.25f) * 1.2f;
                // legs: one of each
                Limb(fd, fl, 7, -8, -18, -9, -4); p.Ellipse(-11, -2.6f, 6.5f, 2.8f, fd, fl, LW * 0.8f);
                p.Begin(); p.AddLines(8, -18, 11, -10, 9, -3); p.Stroke(ML, 6.6f); p.Stroke(MetalL, 3.8f);
                p.Rect(4, -5, 12, 5, MetalD, ML, 1.3f, 2);
                // exhaust
                p.Begin(); p.AddLines(15, -44, 22, -58); p.Stroke(ML, 6f); p.Stroke(MetalD, 3.4f);
                p.Begin(); p.AddCircle(24, -63 - tw, 3.2f); p.AddCircle(28, -69 - tw, 2.4f); p.Fill(Col.Hex(0x8d949b, 0.6f));
                // torso: flesh on its right, salvage on its left
                p.Begin(); p.AddBlob(0.5f, -17, -16, -20, -36, -10, -52, 0, -55, 0, -14); p.Paint(flesh, fl, LW);
                p.Begin(); p.AddRoundPoly(4, 0, -14, 0, -55, 13, -52, 20, -36, 17, -16); p.Paint(MetalL, ML, LW);
                p.Begin(); p.AddRect(3, -30, 12, 9, 1.5f); p.Fill(MetalD);
                p.Begin(); p.AddCircle(5.5f, -33.5f, 1.1f); p.AddCircle(13, -33.5f, 1.1f); p.AddCircle(5.5f, -18.5f, 1.1f); p.AddCircle(13, -18.5f, 1.1f); p.Fill(ML);
                p.Begin(); for (int i = 0; i < 6; i++) { float y = -51 + i * 6.6f; p.MoveTo(-2.4f, y); p.LineTo(2.4f, y + 1.2f); } p.MoveTo(0, -55); p.LineTo(0, -14); p.Stroke(fl, 1.3f);
                // arms: a sad claw and an enthusiastic piston
                Limb(flesh, fl, 6, -18, -40, -27, -30, -26, -20);
                p.Save(); p.Translate(18, -42); p.Rotate(-30 + Ak.Wave(t, 0.6f) * 12);
                p.Begin(); p.AddLines(0, 0, 12, 0); p.Stroke(ML, 8); p.Stroke(MetalL, 5.2f);
                p.Rect(11, -5.5f, 13, 11, MetalD, ML, LW * 0.8f, 2);
                p.Begin(); p.AddRect(13, -4, 9, 2); p.Fill(Ak.Hazard);
                p.Restore();
                // head
                p.Circle(0, -62, 12.5f, flesh, fl, LW);
                p.Begin(); p.AddSector(0, -62, 12.5f, -90, 90); p.Paint(MetalL, ML, LW * 0.8f);
                p.Begin(); p.AddEllipse(-5, -63, 4, 4.6f); p.Paint(Col.White, fl, LW * 0.7f);
                p.Circle(-4.4f, -62.5f, 1.8f, Ak.Ink);
                p.Begin(); p.MoveTo(-10, -68.5f); p.LineTo(-2, -66.5f); p.Stroke(fl, 2f);
                Lens(5.5f, -63, 4.2f);
                p.Begin(); p.MoveTo(-6, -54.5f); p.LineTo(-3, -56); p.LineTo(0, -54.5f); p.LineTo(3, -56); p.LineTo(6, -54.5f); p.Stroke(fl, 1.7f);
            }

            void MoleMan()
            {
                Shadow(24);
                Col fur = Col.Hsl(d.hue, 0.34f, 0.36f), furL = Col.Hsl(d.hue - 6, 0.36f, 0.5f), fl = Col.Hsl(d.hue + 10, 0.4f, 0.12f);
                float sw = Ak.Wave(t, 1f) * 5;
                // pickaxe over the shoulder
                p.Save(); p.Translate(15, -36); p.Rotate(-38 + sw);
                p.Begin(); p.AddLines(0, 6, 0, -34); p.Stroke(Ak.Ink, 5f); p.Stroke(Ak.Wood, 2.6f);
                p.TaperPath(5, 1.2f, 1.5f, 0, -34, -11, -38, -19, -31); p.Paint(MetalL, ML, 1.4f);
                p.TaperPath(5, 1.2f, 1.5f, 0, -34, 11, -38, 19, -31); p.Paint(MetalL, ML, 1.4f);
                p.Restore();
                p.Begin(); p.AddEllipse(-10, -3, 8, 3.2f); p.AddEllipse(10, -3, 8, 3.2f); p.Paint(Ak.Pink, Col.Hex(0x8e3c58), LW * 0.8f);
                p.Begin(); p.AddBlob(0.5f, -19, -6, -21, -30, -12, -50, 0, -55, 12, -50, 21, -30, 19, -6, 0, -3); p.Paint(fur, fl, LW);
                p.Begin(); p.AddEllipse(0, -19, 11, 11); p.Fill(furL);
                // digging claws
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Save(); p.Translate(side * 19, -28); p.Scale(side, 1);
                    p.Begin(); p.AddPoly(2, -3, 12, -6, 3, 0); p.AddPoly(2, 0, 13, 0, 3, 3); p.AddPoly(2, 3, 11, 6.5f, 2, 6); p.Paint(Ak.Bone, fl, 1.1f);
                    p.Circle(0, 1.5f, 5.4f, Ak.Pink, Col.Hex(0x8e3c58), LW * 0.8f);
                    p.Restore();
                }
                // snout, whiskers, welding goggles, miner's helmet
                p.Ellipse(0, -36, 5.5f, 4.2f, Ak.Pink, Col.Hex(0x8e3c58), LW * 0.7f);
                p.Begin(); for (int side = -1; side <= 1; side += 2) for (int k = -1; k <= 1; k++) { p.MoveTo(side * 7, -36 + k); p.LineTo(side * 17, -36.5f + k * 4); } p.Stroke(fl.A(0.6f), 0.9f);
                p.Begin(); p.AddCircle(-5.5f, -44.5f, 4.4f); p.AddCircle(5.5f, -44.5f, 4.4f); p.Paint(Col.Hex(0x1c2b24), ML, LW * 0.7f);
                p.Begin(); p.AddCircle(-5.5f, -44.5f, 2.2f); p.AddCircle(5.5f, -44.5f, 2.2f); p.Fill(Col.Hex(0x9be564));
                p.Begin(); p.AddSector(0, -49, 14, 180, 360); p.Paint(Ak.Hazard, Col.Hex(0x6b5208), LW * 0.85f);
                p.Rect(-16, -51, 32, 3.4f, Ak.Hazard, Col.Hex(0x6b5208), 1.2f, 1.5f);
                p.Circle(0, -57, 4.4f, Col.Hex(0xfff7c2), ML, 1.2f);
                p.Circle(0, -57, 9, Col.Hex(0xfff7c2, 0.25f));
                p.Begin(); p.MoveTo(-4.5f, -28.5f); p.CubicTo(-2, -26.5f, 2, -26.5f, 4.5f, -28.5f); p.Stroke(fl, 1.6f);
                p.Begin(); p.AddRect(-2.2f, -28, 2, 3.4f); p.AddRect(0.2f, -28, 2, 3.4f); p.Fill(Col.Hex(0xfffbe9));
            }

            void Wyrm()
            {
                bool boss = d.boss;
                Shadow(boss ? 40 : 30);
                Col skin = Col.Hsl(d.hue, 0.5f, boss ? 0.46f : 0.56f), belly = Col.Hsl(d.hue + 22, 0.55f, 0.72f), sl = Col.Hsl(d.hue + 10, 0.55f, 0.15f);
                float sway = Ak.Wave(t, 2.2f) * 2.5f;
                Col cone = Col.Hex(0xff7a1a), coneL = Col.Hex(0x7a3306);
                // far coil breaking the tarmac
                p.Begin(); p.AddBlob(0.5f, 20, 0, 22, -16, 32, -22, 42, -15, 43, 0); p.Paint(skin, sl, LW);
                p.Begin(); p.AddArc(32, -6, 9, 200, 340); p.AddArc(32, -1, 11.5f, 205, 335); p.Stroke(sl.A(0.5f), 1.3f);
                // main body rearing up
                float hx = -6 + sway, hy = boss ? -70 : -60;
                p.TaperPath(26, 24, 4, 4, 6, 12, -22, 4, -44, hx + 2, hy + 8); p.Paint(skin, sl, LW);
                p.TaperPath(10, 12, 3, 1, 4, 7, -22, -1, -42, hx - 1, hy + 10); p.Fill(belly);
                p.Begin();
                for (int i = 0; i < 4; i++) { float y = -8 - i * 11; p.MoveTo(-5 + i, y); p.CubicTo(0 + i, y + 3, 6 + i, y + 3, 10 + i * 0.5f, y - 1); }
                p.Stroke(sl.A(0.55f), 1.3f);
                // rubble
                p.Begin(); p.AddPoly(-16, 0, -12, -7, -5, -1); p.AddPoly(15, 0, 19, -6, 24, 0); p.AddPoly(-26, 0, -23, -4, -19, 0); p.Paint(Col.Hex(0x4a4d55), Ak.Ink, 1.3f);
                // head: mostly mouth
                p.Circle(hx, hy, boss ? 21 : 18, skin, sl, LW);
                float open = 0.9f + 0.1f * Ak.Wave(t, 0.8f);
                p.Circle(hx - 2, hy + 1, (boss ? 14 : 12) * open, Col.Hex(0x3b0f22), sl, LW * 0.8f);
                p.Begin();
                int teeth = boss ? 11 : 9; float tr = (boss ? 14 : 12) * open;
                for (int i = 0; i < teeth; i++)
                {
                    float a = i * 360f / teeth + 8;
                    p.AddPoly(hx - 2 + tr * Ak.Cos(a - 10), hy + 1 + tr * Ak.Sin(a - 10), hx - 2 + tr * Ak.Cos(a + 10), hy + 1 + tr * Ak.Sin(a + 10), hx - 2 + tr * 0.52f * Ak.Cos(a), hy + 1 + tr * 0.52f * Ak.Sin(a));
                }
                p.Paint(Col.Hex(0xfffbe9), sl, 0.9f);
                p.Circle(hx - 2, hy + 1, tr * 0.28f, Col.Hex(0xf2708c));
                // little eyes on top, and the cones it could not finish
                p.Begin(); p.AddCircle(hx - 9, hy - (boss ? 20 : 17), 4); p.AddCircle(hx + 6, hy - (boss ? 21 : 18), 4.4f); p.Paint(Col.White, sl, LW * 0.7f);
                p.Begin(); p.AddCircle(hx - 8.4f, hy - (boss ? 19.6f : 16.6f), 1.7f); p.AddCircle(hx + 6.6f, hy - (boss ? 20.6f : 17.6f), 1.9f); p.Fill(Ak.Ink);
                p.Save(); p.Translate(hx + 15, hy + 10); p.Rotate(118);
                p.Begin(); p.AddPoly(-6, 0, 6, 0, 1.8f, -15, -1.8f, -15); p.Paint(cone, coneL, LW * 0.75f);
                p.Begin(); p.AddPoly(-4, -5, 4, -5, 2.9f, -9, -2.9f, -9); p.Fill(Col.White);
                p.Restore();
                if (boss)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        p.Save(); p.Translate(hx + 12 + i * 2.5f, hy - 14 + i * 13 + 8); p.Rotate(62 + i * 14);
                        p.Begin(); p.AddPoly(-5, 0, 5, 0, 1.5f, -13, -1.5f, -13); p.Paint(cone, coneL, LW * 0.7f);
                        p.Begin(); p.AddPoly(-3.4f, -4, 3.4f, -4, 2.5f, -7.5f, -2.5f, -7.5f); p.Fill(Col.White);
                        p.Restore();
                    }
                    // a road sign it is still chewing
                    p.Save(); p.Translate(hx - 20, hy + 6); p.Rotate(-28);
                    p.Begin(); p.AddLines(0, 0, -14, 0); p.Stroke(ML, 3.2f); p.Stroke(MetalL, 1.4f);
                    p.Begin(); p.AddNgon(-19, 0, 8, 3, 180); p.Paint(Col.White, Ak.Stamp, 2.2f);
                    p.Restore();
                }
            }

            void Voidling()
            {
                Shadow(16, 0, 0.1f);
                Col rim = Col.Hsl(d.hue, 0.8f, 0.72f), body = Col.Hsl(d.hue, 0.5f, 0.2f);
                float bob = Bob(2.4f, 2.5f), wv = Ak.Wave(t, 1.2f) * 2;
                p.Save(); p.Translate(0, -36 + bob);
                p.Circle(0, -2, 27, rim.A(0.14f));
                // drifting shards of elsewhere
                float rot = t * 30;
                p.Begin();
                for (int i = 0; i < 4; i++) { float a = rot + i * 90 + 30; p.AddRectRot(26 * Ak.Cos(a), -2 + 20 * Ak.Sin(a), 5, 5, a * 2); }
                p.Paint(body, rim, 1.2f);
                p.Begin(); p.AddBlob(0.5f, -15, -6, -12, -20, 0, -25, 12, -20, 15, -6, 13 + wv, 12, 7, 22 - wv, 2, 12, -3 - wv, 26, -8, 13, -13 + wv, 20); p.Paint(body, rim, LW);
                p.Begin(); p.AddSparkle(-6, 5, 2.2f); p.AddSparkle(7, 8, 1.6f); p.AddCircle(2, -17, 0.8f); p.AddCircle(-9, -13, 0.7f); p.AddCircle(9, -1, 0.7f); p.Fill(Col.White.A(0.9f));
                p.Begin(); p.AddArc(0, 2, 6, 20, 240); p.Stroke(rim.A(0.6f), 1.2f);
                p.Begin(); p.AddEllipseRot(-5.5f, -9, 3.4f, 4.6f, -14); p.AddEllipseRot(5.5f, -9, 3.4f, 4.6f, 14); p.Fill(Col.White);
                p.Begin(); p.AddCircle(-5, -8.4f, 1.3f); p.AddCircle(5, -8.4f, 1.3f); p.Fill(body);
                p.Restore();
            }

            // ------------------------------------------------------------------ hostile AI

            void Node()
            {
                Shadow(22);
                Col body = Col.Hsl(d.hue, 0.25f, 0.3f), bodyL = Col.Hsl(d.hue, 0.3f, 0.44f), glow = Col.Hsl(d.hue, 0.95f, 0.65f);
                float bob = Bob(2f, 1.2f);
                // tripod stand
                p.Begin(); p.AddLines(0, -22, -18, -2); p.AddLines(0, -22, 18, -2); p.AddLines(0, -22, 0, -2); p.Stroke(ML, 5); p.Stroke(Metal, 2.4f);
                // cables
                p.Begin(); p.AddCurve(-10, -30, -24, -18, -30, -2); p.AddCurve(10, -34, 26, -24, 31, -2); p.Stroke(Ak.Ink, 2.4f);
                // floating data blocks
                p.Begin(); p.AddRectRot(-27, -56 + bob * 2, 6, 6, 18 + t * 40); p.AddRectRot(27, -46 - bob * 2, 5, 5, -10 - t * 40); p.AddRectRot(24, -68 + bob, 4, 4, 30); p.Paint(glow.A(0.85f), ML, 1f);
                p.Save(); p.Translate(0, bob);
                p.Rect(-13, -74, 26, 54, body, ML, LW, 4);
                p.Rect(-10, -71, 17, 48, bodyL, 3);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(-8, -42 + i * 5, 16, 2.4f, 1); p.Fill(Ak.Ink);
                int lit = (int)(t * 5) % 4;
                p.Begin(); for (int i = 0; i < 4; i++) p.AddCircle(-6 + i * 4, -26, 1.2f); p.Fill(glow);
                p.Rect(-8 + lit * 4 - 1.2f, -43 + lit * 5 + 1, 5, 2.4f, glow);
                Lens(0, -58, 7.4f);
                // judgemental eyebrow
                p.Begin(); p.MoveTo(-9, -70); p.LineTo(8, -66.5f); p.Stroke(ML, 2.4f);
                p.Restore();
            }

            void Hunter()
            {
                Shadow(32);
                Col body = Col.Hex(0x4c5766), bodyL = Col.Hex(0x738296);
                float stalk = Ak.Wave(t, 1.3f) * 1.5f;
                // blade tail
                p.TaperPath(4, 1, 0, 26, -24, 38, -30, 44, -44 + stalk); p.Paint(bodyL, ML, LW * 0.8f);
                p.Begin(); p.AddPoly(42, -44 + stalk, 47, -60 + stalk, 49, -43 + stalk); p.Paint(MetalL, ML, 1.2f);
                // legs: four, bent like a cat's
                p.Begin();
                p.AddLines(-20, -20, -27, -11, -22, -2); p.AddLines(-12, -20, -15, -10, -9, -2);
                p.AddLines(18, -20, 25, -11, 20, -2); p.AddLines(26, -22, 33, -12, 30, -2);
                p.Stroke(ML, 6); p.Stroke(bodyL, 3.2f);
                p.Begin(); p.AddRect(-27, -3.6f, 9, 3.6f, 1.6f); p.AddRect(-13, -3.6f, 9, 3.6f, 1.6f); p.AddRect(16, -3.6f, 9, 3.6f, 1.6f); p.AddRect(26, -3.6f, 9, 3.6f, 1.6f); p.Paint(Ak.Ink, ML, 1f);
                p.Save(); p.Translate(0, stalk * 0.5f);
                p.Begin(); p.AddBlob(0.5f, -26, -18, -24, -30, -4, -35, 20, -33, 30, -26, 28, -17, 4, -14); p.Paint(body, ML, LW);
                p.Begin(); p.AddBlob(0.5f, -20, -22, -18, -29, -2, -32, 14, -30, 6, -24); p.Fill(bodyL);
                // the loading spinner it never quite gets rid of
                float rot = t * 300;
                p.Begin(); p.AddArc(10, -24, 4.2f, rot, rot + 260); p.Stroke(Col.White.A(0.85f), 1.7f);
                // head: a low wedge with one long visor
                p.Begin(); p.AddRoundPoly(3, -24, -22, -44, -27, -48, -34, -32, -41, -20, -36); p.Paint(body, ML, LW);
                p.Begin(); p.AddPoly(-45, -31, -31, -36.5f, -29, -33, -44, -28); p.Fill(EyeRed);
                p.Begin(); p.AddCircle(-37 + Ak.Wave(t, 1.6f) * 5, -32, 1.7f); p.Fill(Col.Hex(0xffe0b0));
                p.Circle(-38, -31.5f, 10, EyeRed.A(0.16f));
                p.Begin(); p.AddPoly(-30, -40, -24, -49, -22, -38); p.Paint(bodyL, ML, 1.2f);
                p.Restore();
            }

            void Warbot()
            {
                Shadow(34);
                Col body = Col.Hsl(d.hue, 0.22f, 0.42f), bodyL = Col.Hsl(d.hue, 0.25f, 0.56f), bodyD = Col.Hsl(d.hue, 0.25f, 0.28f);
                float stomp = Ak.Wave(t, 1.4f) * 1.2f;
                // legs
                p.Begin(); p.AddLines(-13, -32, -17, -18, -14, -6); p.AddLines(13, -32, 17, -18, 14, -6); p.Stroke(ML, 11); p.Stroke(bodyD, 7.6f);
                p.Begin(); p.AddRoundPoly(2.5f, -25, 0, -23, -8, -6, -8, -4, 0); p.AddRoundPoly(2.5f, 4, 0, 6, -8, 23, -8, 25, 0); p.Paint(body, ML, LW);
                p.Begin(); p.AddCircle(-17, -18, 4); p.AddCircle(17, -18, 4); p.Paint(bodyL, ML, 1.4f);
                p.Save(); p.Translate(0, stomp);
                // missile pod
                p.Rect(15, -79, 19, 15, bodyD, ML, LW * 0.85f, 2.5f);
                p.Begin(); for (int i = 0; i < 6; i++) p.AddCircle(19.5f + (i % 3) * 5.2f, -75 + (i / 3) * 6.4f, 1.9f); p.Fill(Ak.Red);
                // cannon arm and claw arm
                p.Begin(); p.AddLines(-24, -54, -33, -42); p.Stroke(ML, 10); p.Stroke(bodyL, 6.6f);
                p.Rect(-46, -45, 20, 11, bodyD, ML, LW * 0.85f, 3);
                p.Rect(-55, -43, 10, 7, Ak.Ink, ML, 1.2f, 1.5f);
                p.Begin(); p.AddLines(24, -54, 32, -40, 30, -29); p.Stroke(ML, 10); p.Stroke(bodyL, 6.6f);
                p.Begin(); p.AddArc(30, -23, 5.4f, -60, 240); p.Stroke(ML, 3.4f);
                // torso
                p.Begin(); p.AddRoundPoly(6, -22, -30, 22, -30, 27, -64, -27, -64); p.Paint(body, ML, LW);
                p.Begin(); p.AddRoundPoly(4, -17, -35, 12, -35, 16, -60, -21, -60); p.Fill(bodyL);
                p.Begin(); p.AddRect(-14, -44, 28, 3); p.AddRect(-14, -39.5f, 28, 3); p.Fill(bodyD);
                p.Begin(); p.AddPoly(-20, -58, -10, -58, -16, -50, -26, -50); p.AddPoly(-7, -58, 3, -58, -3, -50, -13, -50); p.Fill(Ak.Hazard);
                // little head
                p.Rect(-9, -76, 18, 13, bodyD, ML, LW * 0.85f, 3.5f);
                p.Begin(); p.AddRect(-7, -72.5f, 14, 4.4f, 2); p.Fill(EyeRed);
                p.Begin(); p.AddCircle(-2 + Ak.Wave(t, 1.8f) * 3.5f, -70.3f, 1.5f); p.Fill(Col.Hex(0xffe0b0));
                p.Begin(); p.AddLines(-5, -76, -8, -84); p.Stroke(ML, 1.8f);
                p.Restore();
            }

            void Tripod()
            {
                Shadow(34);
                Col hull = Col.Hsl(d.hue, 0.35f, 0.46f), hullL = Col.Hsl(d.hue, 0.4f, 0.62f), hl = Col.Hsl(d.hue + 10, 0.45f, 0.13f);
                float sway = Ak.Wave(t, 2.4f) * 2;
                // three legs, each with a knee too many
                p.Begin();
                p.AddLines(-8 + sway, -62, -24, -40, -18, -20, -30, -2);
                p.AddLines(8 + sway, -62, 26, -42, 20, -22, 32, -2);
                p.AddLines(sway, -60, 3, -36, -2, -18, 4, -2);
                p.Stroke(hl, 6.4f); p.Stroke(Metal, 3.2f);
                p.Begin(); p.AddCircle(-24, -40, 3); p.AddCircle(-18, -20, 3); p.AddCircle(26, -42, 3); p.AddCircle(20, -22, 3); p.AddCircle(3, -36, 3); p.AddCircle(-2, -18, 3); p.Paint(hull, hl, 1.2f);
                p.Begin(); p.AddEllipse(-31, -1.6f, 5.4f, 2.2f); p.AddEllipse(33, -1.6f, 5.4f, 2.2f); p.AddEllipse(4, -1.6f, 5.4f, 2.2f); p.Paint(hull, hl, 1.2f);
                p.Save(); p.Translate(sway, 0);
                // heat-ray on a dangly arm
                p.CurvePath(-14, -66, -30, -60, -32, -48); p.Stroke(hl, 4.4f); p.Stroke(Metal, 2f);
                p.Begin(); p.AddPoly(-36, -49, -28, -49, -26, -40, -38, -40); p.Paint(hull, hl, 1.3f);
                p.Circle(-32, -39, 4 + Ak.Wave(t, 0.4f), Col.Hex(0xff8a2b, 0.85f)); p.Circle(-32, -39, 1.8f, Col.Hex(0xfff09a));
                // pod
                p.Begin(); p.AddBlob(0.5f, -22, -66, -18, -80, 0, -86, 18, -80, 22, -66, 12, -58, -12, -58); p.Paint(hull, hl, LW);
                p.Begin(); p.AddBlob(0.5f, -17, -68, -14, -78, 0, -82, 10, -78, 8, -68, -6, -63); p.Fill(hullL);
                p.Circle(2, -71, 9.4f, Col.White, hl, LW * 0.8f);
                p.Circle(2 + Ak.Wave(t, 2.2f) * 3, -70, 5, Col.Hsl(d.hue + 150, 0.8f, 0.5f)); p.Circle(2 + Ak.Wave(t, 2.2f) * 3, -70, 2.4f, Ak.Ink);
                p.Begin(); p.AddPoly(-9, -82, 14, -82, 14, -74, -9, -79); p.Fill(hull);
                p.Begin(); p.MoveTo(-9, -79.5f); p.LineTo(14, -74.5f); p.Stroke(hl, 2.2f);
                p.Restore();
            }

            void HoverTank()
            {
                Shadow(34, 0, 0.14f);
                Col hull = Col.Hsl(d.hue, 0.32f, 0.44f), hullL = Col.Hsl(d.hue, 0.36f, 0.6f), hl = Col.Hsl(d.hue + 10, 0.45f, 0.13f);
                Col glow = Col.Hsl(d.hue + 140, 0.95f, 0.68f);
                float bob = Bob(1.9f, 1.6f);
                p.Begin(); p.AddEllipse(0, -5, 26, 2.6f); p.AddEllipse(0, -2, 17, 1.6f); p.Stroke(glow.A(0.7f), 1.5f);
                p.Save(); p.Translate(0, bob);
                p.Ellipse(0, -11, 31, 3.6f, glow.A(0.85f));
                // barrel
                p.Save(); p.Translate(-4, -38); p.Rotate(-9 + Ak.Wave(t, 3f) * 3);
                p.Rect(-40, -3.6f, 36, 7.2f, hull, hl, LW * 0.85f, 2);
                p.Rect(-46, -5, 8, 10, hullL, hl, 1.3f, 2);
                p.Circle(-48, 0, 3.4f + Ak.Wave(t, 0.4f) * 0.6f, glow);
                p.Restore();
                // hull
                p.Begin(); p.AddRoundPoly(5, -36, -12, 36, -12, 30, -27, -30, -27); p.Paint(hull, hl, LW);
                p.Begin(); p.AddRoundPoly(3, -30, -16, 26, -16, 22, -24, -26, -24); p.Fill(hullL);
                p.Begin(); p.AddPoly(-33, -13, -24, -13, -19, -19, -28, -19); p.AddPoly(-18, -13, -9, -13, -4, -19, -13, -19); p.Fill(Ak.Hazard);
                // turret
                p.Begin(); p.AddSector(2, -27, 17, 180, 360); p.Paint(hull, hl, LW);
                p.Begin(); p.AddSector(1, -28, 12, 190, 330); p.Fill(hullL);
                Lens(8, -33, 4.2f, false);
                p.Begin(); p.AddLines(14, -41, 19, -53); p.Stroke(hl, 1.8f); p.Circle(19.5f, -54.5f, 2, glow, hl, 0.9f);
                p.Restore();
            }

            // ------------------------------------------------------------------ bosses

            void Gerald()
            {
                Shadow(40);
                Col skin = Col.Hsl(d.hue, 0.75f, 0.5f), skinD = Col.Hsl(d.hue + 16, 0.7f, 0.35f), skinL = Col.Hsl(d.hue - 12, 0.85f, 0.66f), sl = Col.Hsl(d.hue + 22, 0.7f, 0.13f);
                float breathe = 1f + 0.015f * Ak.Wave(t, 2.6f), pu = 1f + 0.03f * Ak.Wave(t, 1.4f);
                p.Ellipse(0, -38, 50 * pu, 44 * pu, Col.Hsl(d.hue - 10, 1f, 0.6f, 0.16f));
                // feet
                p.Begin(); p.AddEllipse(-19, -4, 13, 5); p.AddEllipse(19, -4, 13, 5); p.Paint(skinD, sl, LW);
                p.Save(); p.Scale(1, breathe);
                // great hunched body
                p.Begin(); p.AddBlob(0.5f, -33, -8, -40, -34, -32, -60, -12, -74, 12, -74, 32, -60, 40, -34, 33, -8, 0, -3); p.Paint(skinD, sl, LW);
                p.Begin(); p.AddBlob(0.5f, -30, -12, -36, -34, -29, -57, -12, -70, 8, -69, 24, -56, 30, -36, 22, -14, -4, -8); p.Fill(skin);
                p.Ellipse(0, -28, 20, 17, skinL.A(0.8f));
                // glowing blotches
                p.Begin(); p.AddCircle(-24, -44, 4.4f); p.AddCircle(26, -40, 3.6f); p.AddCircle(18, -62, 3); p.AddCircle(-27, -24, 2.6f); p.Fill(Col.Hsl(d.hue - 30, 1f, 0.8f, 0.8f));
                // knuckle-dragging arms
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Begin(); p.AddCurve(side * 34, -52, side * 48, -38, side * 46, -16); p.Stroke(sl, 14 + LW * 2); p.Stroke(skin, 14);
                    p.Circle(side * 46, -11, 10, skin, sl, LW);
                    p.Begin(); p.AddArc(side * 46, -9, 6, 20, 160); p.Stroke(sl.A(0.6f), 1.3f);
                }
                // small head, enormous jaw
                p.Begin(); p.AddBlob(0.5f, -15, -62, -14, -80, 0, -86, 14, -80, 15, -62, 0, -56); p.Paint(skin, sl, LW);
                Eyes(0, -74, 6.4f, 4.2f, skin, sl, 0.5f);
                p.Begin(); p.MoveTo(-11, -64.5f); p.CubicTo(-5, -61, 5, -61, 11, -64.5f); p.CubicTo(7, -56.5f, -7, -56.5f, -11, -64.5f); p.Close(); p.Paint(Col.Hex(0x3b0f22), sl, LW * 0.7f);
                p.Begin(); p.AddPoly(-8, -63.5f, -5, -63, -6.5f, -67.5f); p.AddPoly(8, -63.5f, 5, -63, 6.5f, -67.5f); p.Paint(Col.Hex(0xfffbe9), sl, 0.8f);
                // a single proud hair, and his name badge
                p.Begin(); p.AddCurve(0, -86, 3, -92, -2, -96); p.Stroke(sl, 1.6f);
                p.Begin(); p.AddRectRot(14, -44, 17, 11, 8, 1.6f); p.Paint(Col.White, Ak.Stamp, 1.6f);
                p.Begin(); p.AddRectRot(14.4f, -46.6f, 16, 3.4f, 8); p.Fill(Ak.Stamp);
                p.Begin(); p.AddLines(9, -42.5f, 19, -41.2f); p.Stroke(Ak.Ink, 1.5f);
                p.Restore();
            }

            void Admin()
            {
                Shadow(30, 0, 0.14f);
                Col body = Col.Hsl(d.hue, 0.3f, 0.26f), bodyL = Col.Hsl(d.hue, 0.34f, 0.4f), glow = Col.Hsl(d.hue, 0.95f, 0.66f);
                float bob = Bob(2.4f, 2f), sw = Ak.Wave(t, 1.7f) * 3;
                // cable tentacles
                p.Begin();
                p.AddCurve(-14, -22, -26 + sw, -10, -34, -2); p.AddCurve(14, -22, 27 - sw, -12, 36, -2); p.AddCurve(-6, -20, -10 - sw, -8, -14, -1); p.AddCurve(6, -20, 10 + sw, -8, 12, -1);
                p.Stroke(Ak.Ink, 4.4f); p.Stroke(bodyL, 1.8f);
                p.Save(); p.Translate(0, bob);
                // permission dialogs orbiting it
                p.Begin(); p.AddRectRot(-36, -64, 15, 11, -10, 1.5f); p.AddRectRot(37, -44, 14, 10, 8, 1.5f); p.Paint(Col.Hex(0xe8eef2), ML, 1.2f);
                p.Begin(); p.AddRectRot(-36.6f, -67.4f, 15, 3, -10); p.AddRectRot(37.5f, -47, 14, 3, 8); p.Fill(glow);
                p.Begin(); p.AddRectRot(-33, -60.5f, 5, 3, -10, 1); p.AddRectRot(40, -41, 5, 3, 8, 1); p.Fill(Ak.Stamp);
                // monolith
                p.Begin(); p.AddRoundPoly(5, -20, -18, 20, -18, 24, -86, -24, -86); p.Paint(body, ML, LW);
                p.Begin(); p.AddRoundPoly(3, -16, -22, 12, -22, 15, -82, -20, -82); p.Fill(bodyL);
                p.Begin(); for (int i = 0; i < 5; i++) p.AddRect(-14, -44 + i * 4.4f, 28, 2, 1); p.Fill(Ak.Ink.A(0.7f));
                // the padlock that is also its face
                p.Begin(); p.AddArc(0, -68, 8, 180, 360); p.Stroke(ML, 6.4f); p.Stroke(MetalL, 3.2f);
                p.Rect(-12, -68, 24, 19, Ak.Gold, Col.Hex(0x7a5310), LW * 0.85f, 3);
                Lens(0, -59.5f, 5.2f);
                p.Begin(); p.MoveTo(-9, -66.5f); p.LineTo(-2, -64.6f); p.MoveTo(9, -66.5f); p.LineTo(2, -64.6f); p.Stroke(Col.Hex(0x7a5310), 1.8f);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddCircle(-9 + i * 6, -28, 1.5f); p.Fill(glow);
                p.Restore();
            }

            void Cannon()
            {
                Shadow(40);
                Col hull = Col.Hsl(d.hue, 0.32f, 0.4f), hullL = Col.Hsl(d.hue, 0.38f, 0.56f), hl = Col.Hsl(d.hue + 10, 0.45f, 0.12f);
                Col glow = Col.Hsl(d.hue - 100, 0.95f, 0.68f);
                float charge = 0.7f + 0.3f * Ak.Wave(t, 1.2f), recoil = Ak.Wave(t, 1.2f) * 1.2f;
                // landing claws dug in
                p.Begin(); p.AddPoly(-44, 0, -30, -18, -22, -12, -32, 0); p.AddPoly(44, 0, 30, -18, 22, -12, 32, 0); p.Paint(hull, hl, LW);
                // barrel
                p.Save(); p.Translate(-2, -40); p.Rotate(-52);
                p.Rect(-8 + recoil, -70, 16, 62, hull, hl, LW, 3);
                p.Rect(-5 + recoil, -66, 6, 54, hullL, 2);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(-10 + recoil, -60 + i * 13, 20, 4.4f, 1.5f); p.Paint(hullL, hl, 1.3f);
                p.Rect(-11 + recoil, -78, 22, 10, hull, hl, LW * 0.85f, 3);
                p.Circle(recoil, -82, 11 * charge, glow.A(0.35f));
                p.Circle(recoil, -80, 6 * charge, glow); p.Circle(recoil, -80, 2.6f, Col.White);
                p.Restore();
                // dome base
                p.Begin(); p.AddSector(0, -8, 34, 180, 360); p.Paint(hull, hl, LW);
                p.Begin(); p.AddSector(-3, -10, 27, 190, 320); p.Fill(hullL);
                p.Rect(-37, -11, 74, 9, hull, hl, LW, 3);
                p.Begin(); for (int i = 0; i < 7; i++) p.AddCircle(-30 + i * 10, -6.5f, 1.9f); p.Fill(glow);
                // an eye that looks rather pleased to still be working
                p.Circle(10, -26, 8, Col.White, hl, LW * 0.8f);
                p.Circle(8, -27, 4, Col.Hsl(d.hue - 100, 0.8f, 0.45f)); p.Circle(8, -27, 1.9f, Ak.Ink);
                p.Begin(); p.AddPoly(0, -37, 20, -37, 20, -29.5f, 0, -33); p.Fill(hull);
                p.Begin(); p.MoveTo(1, -33.4f); p.LineTo(19, -29.8f); p.Stroke(hl, 2.2f);
            }

            void Glorb()
            {
                Col holo = Col.Hsl(d.hue, 0.9f, 0.72f), holoD = Col.Hsl(d.hue, 0.7f, 0.5f);
                float flick = 0.8f + 0.2f * Ak.Wave(t, 0.17f) * Ak.Wave(t, 0.61f), bob = Bob(2.6f, 1.5f);
                Shadow(22);
                // projector
                p.Begin(); p.AddRoundPoly(2, -13, 0, 13, 0, 9, -8, -9, -8); p.Paint(MetalD, ML, LW * 0.85f);
                p.Ellipse(0, -8, 9, 2.4f, holo, ML, 1.2f);
                p.Begin(); p.AddPoly(-8, -8, 8, -8, 30, -34, -30, -34); p.Fill(holo.A(0.16f));
                p.Save(); p.Translate(0, bob); p.Alpha(flick);
                // robes
                p.Begin(); p.AddBlob(0.4f, -26, -18, -19, -46, -9, -56, 9, -56, 19, -46, 26, -18, 10, -22, 0, -18, -10, -22); p.Paint(holoD.A(0.6f), holo, LW * 0.85f);
                p.Begin(); p.AddPoly(-4, -52, 4, -52, 7, -20, -7, -20); p.Fill(holo.A(0.5f));
                // arms flung wide: he thinks you can hear him
                p.Begin(); p.AddCurve(-18, -46, -32, -52, -38, -64); p.AddCurve(18, -46, 32, -50, 40, -58); p.Stroke(holo, 5f);
                // great bulbous head and a crown
                p.Begin(); p.AddBlob(0.5f, -17, -62, -21, -78, -10, -90, 10, -90, 21, -78, 17, -62, 0, -55); p.Paint(holoD.A(0.6f), holo, LW * 0.85f);
                p.Begin(); p.AddEllipseRot(-8, -72, 5, 7.4f, 18); p.AddEllipseRot(8, -72, 5, 7.4f, -18); p.Fill(Col.White.A(0.9f));
                p.Begin(); p.AddCircle(-7, -71, 2); p.AddCircle(7, -71, 2); p.Fill(holoD);
                p.Begin(); p.AddEllipse(0, -60.5f, 3.6f, 2.4f + Ak.Wave(t, 0.3f)); p.Fill(Col.White.A(0.9f));
                p.Begin(); p.AddPoly(-10, -89, -12, -100, -5, -94, 0, -103, 5, -94, 12, -100, 10, -89); p.Paint(Ak.Gold.A(0.9f), holo, 1.3f);
                // scan lines
                p.Begin(); for (int i = 0; i < 9; i++) { float y = -96 + i * 9 + (t * 12) % 9; p.MoveTo(-28, y); p.LineTo(28, y); } p.Stroke(Col.White.A(0.22f), 1.1f, false);
                p.Restore();
                // "you're on mute"
                p.Save(); p.Translate(34, -84);
                p.Circle(0, 0, 9, Col.Hex(0x1b232b), Ak.Stamp, 1.8f);
                p.Rect(-2.2f, -5.5f, 4.4f, 7.5f, Col.White, 2.2f);
                p.Begin(); p.AddArc(0, 0, 4.4f, 20, 160); p.MoveTo(0, 4.4f); p.LineTo(0, 6.5f); p.Stroke(Col.White, 1.3f);
                p.Begin(); p.MoveTo(-6, -6); p.LineTo(6, 6); p.Stroke(Ak.Stamp, 2.2f);
                p.Restore();
            }

            void Optima()
            {
                Shadow(36, 0, 0.16f);
                Col body = Col.Hex(0x1c2028), bodyL = Col.Hex(0x343b47);
                float bob = Bob(3f, 1.8f), pu = 0.8f + 0.2f * Ak.Wave(t, 1.1f);
                // cables into the ground
                p.Begin(); p.AddCurve(-16, -20, -30, -10, -40, -1); p.AddCurve(16, -20, 30, -10, 41, -1); p.AddCurve(-6, -18, -8, -8, -16, -1); p.AddCurve(6, -18, 9, -8, 17, -1);
                p.Stroke(Ak.Ink, 5); p.Stroke(bodyL, 2);
                p.Save(); p.Translate(0, bob);
                p.Circle(0, -60, 46 * pu, EyeRed.A(0.12f));
                // floating performance review
                p.Save(); p.Translate(40, -70); p.Rotate(8 + Ak.Wave(t, 2f) * 3);
                p.Rect(-11, -14, 22, 28, Ak.Paper, Col.Hex(0x6d6450), 1.4f, 2);
                p.Rect(-5, -17, 10, 5, MetalD, ML, 1f, 1.5f);
                p.Begin(); p.AddLines(-7, -4, -2, 1, 2, -2, 7, 8); p.Stroke(Ak.Stamp, 1.8f);
                p.Begin(); p.AddPoly(7, 8, 3.4f, 6.6f, 6.6f, 3.6f); p.Fill(Ak.Stamp);
                p.Restore();
                p.Begin(); p.AddRectRot(-41, -52, 12, 12, -12, 2); p.AddRectRot(-38, -84, 9, 9, 20, 2); p.Paint(bodyL, EyeRed, 1.3f);
                // obelisk
                p.Begin(); p.AddPoly(-22, -16, 22, -16, 27, -88, 0, -104, -27, -88); p.Paint(body, Ak.Ink, LW);
                p.Begin(); p.AddPoly(-18, -20, -3, -20, -3, -98, -23, -86); p.Fill(bodyL);
                p.Begin(); for (int i = 0; i < 6; i++) { p.MoveTo(-14, -24 - i * 3.6f); p.LineTo(14 - (i % 3) * 5, -24 - i * 3.6f); } p.Stroke(EyeRed.A(0.7f), 1.3f, false);
                // the eye
                p.Begin(); p.MoveTo(-21, -64); p.CubicTo(-10, -80, 10, -80, 21, -64); p.CubicTo(10, -50, -10, -50, -21, -64); p.Close(); p.Paint(Col.Hex(0x2a0a0a), Ak.Ink, LW * 0.85f);
                p.Circle(Ak.Wave(t, 3.2f) * 4, -64.5f, 9.4f, EyeRed);
                p.Circle(Ak.Wave(t, 3.2f) * 4, -64.5f, 4.2f, Col.Hex(0x2a0a0a));
                p.Circle(Ak.Wave(t, 3.2f) * 4 - 3, -68, 2.2f, Col.Hex(0xffe0b0));
                p.Begin(); p.MoveTo(-23, -78); p.LineTo(-4, -72.5f); p.MoveTo(23, -78); p.LineTo(4, -72.5f); p.Stroke(Ak.Ink, 3f);
                p.Begin(); p.AddNgon(0, -93, 4, 3); p.Fill(EyeRed);
                p.Restore();
            }

            // ------------------------------------------------------------------ fallbacks by kind

            void GenericRobot()
            {
                Shadow(22);
                Col body = Col.Hsl(d.hue, 0.25f, 0.55f), bodyD = Col.Hsl(d.hue, 0.28f, 0.38f);
                float bob = Bob(1.6f, 1f);
                Limb(bodyD, ML, 5, -8, -16, -9, -3); Limb(bodyD, ML, 5, 8, -16, 9, -3);
                p.Begin(); p.AddRect(-15, -4.5f, 11, 4.5f, 2); p.AddRect(4, -4.5f, 11, 4.5f, 2); p.Paint(bodyD, ML, 1.3f);
                p.Save(); p.Translate(0, bob);
                Limb(bodyD, ML, 4.6f, -16, -36, -25, -28, -24, -18); Limb(bodyD, ML, 4.6f, 16, -36, 25, -28, 24, -18);
                p.Rect(-16, -44, 32, 30, body, ML, LW, 6);
                p.Begin(); p.AddRect(-10, -28, 20, 3, 1.5f); p.AddRect(-10, -23, 20, 3, 1.5f); p.Fill(bodyD);
                p.Rect(-13, -66, 26, 20, body, ML, LW, 6);
                Lens(0, -56, 5.6f);
                p.Begin(); p.MoveTo(-9, -64); p.LineTo(-1, -61); p.MoveTo(9, -64); p.LineTo(1, -61); p.Stroke(ML, 2.2f);
                p.Begin(); p.AddLines(0, -66, 0, -73); p.Stroke(ML, 2); p.Circle(0, -74.5f, 2.4f, Ak.Red, ML, 1f);
                p.Restore();
            }

            void GenericBeast()
            {
                Shadow(26);
                float breathe = 1f + 0.02f * Ak.Wave(t, 2.2f);
                p.Begin(); p.AddEllipse(-11, -3, 8, 3.2f); p.AddEllipse(11, -3, 8, 3.2f); p.Paint(cd, ln, LW * 0.8f);
                p.Save(); p.Scale(1, breathe);
                p.Begin(); p.AddPoly(-14, -46, -20, -62, -6, -52); p.AddPoly(14, -46, 20, -62, 6, -52); p.Paint(c, ln, LW);
                p.Begin(); p.AddBlob(0.5f, -24, -6, -26, -32, -14, -52, 14, -52, 26, -32, 24, -6, 0, -3); p.Paint(c, ln, LW);
                p.Ellipse(0, -18, 14, 10, cl.A(0.8f));
                Eyes(0, -38, 8.5f, 5.6f, c, ln);
                p.Begin(); p.MoveTo(-10, -27); p.CubicTo(-5, -30, 5, -30, 10, -27); p.CubicTo(5, -19, -5, -19, -10, -27); p.Close(); p.Paint(Col.Hex(0x3b0f22), ln, LW * 0.7f);
                Teeth(-8, 8, -28, 4.5f, 5, true);
                p.Restore();
            }
        }
    }
}
