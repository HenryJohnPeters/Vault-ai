using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  The facility's own machines (one design per RobotDef model; the seed changes trim
    //  colour, aerial, unit markings and dents) and DAVE, the facility AI, who is a
    //  second-hand CRT monitor with opinions. Friendly machines have green or cyan eyes;
    //  red is reserved for the ones trying to kill you.
    // =====================================================================================

    public static partial class RobotArt
    {
        internal static void DrawImpl(Painter p, float w, float h, string modelId, uint seed, float t, bool glitching)
        {
            if (p == null) return;
            var r = new R(modelId ?? "", seed);
            float time = Ak.Safe(t, 0);
            if (!glitching)
            {
                Ak.FitDraw(p, w, h, q => r.Paint(q, 0f, false), q => r.Paint(q, time, false), 1f, 0.05f, 0.6f);
                return;
            }
            // Glitching: colour-split ghosts either side, then the robot itself with its eye on the blink.
            int step = (int)Math.Floor(time * 9);
            float j = ((Rng.Mix(seed, (uint)step) & 255) / 255f - 0.5f) * 2f;
            Ak.FitDraw(p, w, h, q => r.Paint(q, 0f, false), q =>
            {
                q.Save(); q.Translate(-3.4f - j * 1.6f, 0.8f); r.Paint(q.Fork(new TintBackend(q.Backend, Col.Hex(0xff3b6b, 0.55f))), time, true); q.Restore();
                q.Save(); q.Translate(3.4f + j * 1.6f, -0.8f); r.Paint(q.Fork(new TintBackend(q.Backend, Col.Hex(0x3be8ff, 0.55f))), time, true); q.Restore();
                q.Save(); q.Translate(j * 0.9f, 0); r.Paint(q, time, true); q.Restore();
                r.GlitchFx(q, time, step);
            }, 0.9f, 0.06f, 0.6f);
        }

        /// <summary>Repaints everything solid in one flat translucent colour (for the glitch ghosts).</summary>
        sealed class TintBackend : IPainterBackend
        {
            readonly IPainterBackend b; readonly Col c;
            public TintBackend(IPainterBackend inner, Col colour) { b = inner; c = colour; }
            public void BeginPath() { b.BeginPath(); }
            public void MoveTo(float x, float y) { b.MoveTo(x, y); }
            public void LineTo(float x, float y) { b.LineTo(x, y); }
            public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y) { b.CubicTo(c1x, c1y, c2x, c2y, x, y); }
            public void ClosePath() { b.ClosePath(); }
            public void Fill(Col colour) { if (colour.a >= 0.9f && colour.r + colour.g + colour.b > 0.9f) b.Fill(c); }
            public void Stroke(Col colour, float width, bool roundCaps) { }
        }

        sealed class R
        {
            const float LW = 2.6f;
            static readonly Col ML = Col.Hex(0x232a33), Tyre = Col.Hex(0x2b2e35), TyreL = Col.Hex(0x101216);
            static readonly int[] Trims = { 0xf2c11d, 0xff7a3d, 0x4fc3e0, 0x9be564, 0xe86fa8, 0xb48cf2 };

            readonly string model; readonly uint seed;
            readonly Col trim, trimD, eye;
            readonly int aerial, marks, dentAt;
            Painter p; float t; bool glitch;

            public R(string modelId, uint s)
            {
                model = modelId; seed = s;
                var rng = new Rng(Rng.Mix(s, Rng.Hash("robot")));
                trim = Col.Hex(Trims[rng.Range(0, Trims.Length)]); trimD = trim.Dark(0.5f);
                eye = rng.Chance(0.5f) ? Col.Hex(0x7dffb0) : Col.Hex(0x7de8ff);
                aerial = rng.Range(0, 3); marks = 1 + rng.Range(0, 4); dentAt = rng.Range(0, 4);
            }

            public void Paint(Painter painter, float time, bool glitching)
            {
                p = painter; t = time; glitch = glitching;
                switch (model)
                {
                    case "secdrone": case "drone": SecDrone(); break;
                    case "combat": case "mech": Mech(); break;
                    case "repair": case "fixer": Fixer(); break;
                    case "medic": case "nurse": Nurse(); break;
                    case "scav": case "scavdrone": Scav(); break;
                    case "builder": case "digger": Digger(); break;
                    case "recon": case "eye": Recon(); break;
                    case "toaster": Toaster(); break;
                    default: Generic(); break;
                }
            }

            public void GlitchFx(Painter q, float time, int step)
            {
                var rng = new Rng(Rng.Mix(seed, (uint)(step * 7919 + 13)));
                q.Begin();
                for (int i = 0; i < 5; i++) q.AddRect(rng.Range(-30f, 24f), rng.Range(-62f, -6f), rng.Range(4f, 15f), rng.Range(1.2f, 3.4f));
                q.Fill(Col.White.A(0.75f));
                q.Begin();
                for (int i = 0; i < 3; i++) q.AddRect(rng.Range(-30f, 24f), rng.Range(-62f, -6f), rng.Range(3f, 9f), rng.Range(2f, 4f));
                q.Fill(Col.Hex(0x3be8ff, 0.8f));
                q.Begin(); q.AddBolt(rng.Range(-24f, -14f), rng.Range(-58f, -40f), 6, 10); q.AddBolt(rng.Range(16f, 26f), rng.Range(-34f, -16f), 5, 8);
                q.Paint(Ak.Hazard, Col.Hex(0x7a5a00), 0.9f);
            }

            // ------------------------------------------------------------------ shared bits

            void Shadow(float hw, float a = 0.2f) { p.Glow(0, 0, hw * 1.15f, 4.4f, Col.Black.A(Math.Min(0.6f, a * 1.6f)), 3, 1.1f); }
            float Bob(float period = 2.2f, float amp = 1.5f) { return Ak.Wave(t, period) * amp; }

            /// <summary>A friendly lens. When glitching it shows a cross or a flat line instead.</summary>
            void Eye(float x, float y, float r)
            {
                p.Circle(x, y, r, Col.Hex(0x0f1d1c), ML, LW * 0.6f);
                if (glitch)
                {
                    bool cross = ((int)Math.Floor(t * 9) & 1) == 0;
                    p.Begin();
                    if (cross) { p.MoveTo(x - r * 0.5f, y - r * 0.5f); p.LineTo(x + r * 0.5f, y + r * 0.5f); p.MoveTo(x + r * 0.5f, y - r * 0.5f); p.LineTo(x - r * 0.5f, y + r * 0.5f); }
                    else { p.MoveTo(x - r * 0.6f, y); p.LineTo(x + r * 0.6f, y); }
                    p.Stroke(Col.Hex(0xff5a6e), r * 0.3f);
                    return;
                }
                bool blink = t > 0 && (t % 4.3f) > 4.15f;
                if (blink) { p.Begin(); p.MoveTo(x - r * 0.6f, y); p.LineTo(x + r * 0.6f, y); p.Stroke(eye, r * 0.26f); return; }
                float gl = Ak.Wave(t, 3.7f) * r * 0.14f;
                p.Circle(x + gl, y, r * 0.66f, eye);
                p.Circle(x + gl, y, r * 0.3f, Col.Hex(0x0f1d1c));
                p.Circle(x + gl - r * 0.26f, y - r * 0.28f, r * 0.2f, Col.White);
            }

            void Wheels(float y, float r, params float[] xs)
            {
                p.Begin(); for (int i = 0; i < xs.Length; i++) p.AddCircle(xs[i], y, r); p.Paint(Tyre, TyreL, LW * 0.8f);
                p.Begin(); for (int i = 0; i < xs.Length; i++) p.AddCircle(xs[i], y, r * 0.42f); p.Fill(Ak.SteelLight);
            }

            void Tracks(float x0, float x1, float h)
            {
                p.Rect(x0, -h, x1 - x0, h, Tyre, TyreL, LW * 0.85f, h * 0.5f);
                p.Begin();
                int n = Math.Max(2, (int)((x1 - x0) / (h * 0.9f)));
                float spin = (t * 6) % 1f;
                for (int i = 0; i < n; i++) p.AddCircle(x0 + h * 0.5f + (x1 - x0 - h) * i / (n - 1), -h * 0.5f, h * 0.27f);
                p.Fill(Ak.SteelDark);
                p.Begin(); for (int i = 0; i < n; i++) { float cx = x0 + h * 0.5f + (x1 - x0 - h) * i / (n - 1); p.MoveTo(cx, -h * 0.5f); p.LineTo(cx + h * 0.24f * Ak.Cos(spin * 360), -h * 0.5f + h * 0.24f * Ak.Sin(spin * 360)); }
                p.Stroke(TyreL, 1f);
            }

            /// <summary>Aerial variant chosen by the seed.</summary>
            void Aerial(float x, float y, float len)
            {
                float sw = Ak.Wave(t, 1.9f) * 1.6f;
                if (aerial == 0)
                {
                    p.Begin(); p.AddLines(x, y, x + sw, y - len); p.Stroke(ML, 1.8f);
                    p.Circle(x + sw, y - len - 1.5f, 2.4f, trim, ML, 1f);
                }
                else if (aerial == 1)
                {
                    p.Begin(); p.AddCurve(x, y, x + 2, y - len * 0.5f, x - 2 + sw, y - len * 0.8f, x + 1 + sw, y - len); p.Stroke(ML, 1.8f);
                    p.Begin(); p.AddArc(x + 1 + sw, y - len, 3.4f, 200, 340); p.AddArc(x + 1 + sw, y - len, 6, 215, 325); p.Stroke(trim, 1.2f);
                }
                else
                {
                    p.Begin(); p.AddLines(x, y, x, y - len * 0.7f); p.Stroke(ML, 1.8f);
                    p.Begin(); p.AddSector(x, y - len * 0.7f, 4.6f, 180, 360); p.Paint(Ak.SteelLight, ML, 1f);
                    p.Circle(x, y - len * 0.7f - 4, 1.3f, trim);
                }
            }

            /// <summary>Unit tally marks and a dent or two, placed by the seed.</summary>
            void Marks(float x, float y, float dx, float dentX, float dentY)
            {
                p.Begin(); for (int i = 0; i < marks; i++) p.AddRect(x + i * dx, y, dx * 0.55f, dx * 1.6f, dx * 0.2f); p.Fill(trim);
                float ox = (dentAt % 2) * 5 - 2.5f, oy = (dentAt / 2) * 4 - 2;
                p.Begin(); p.AddArc(dentX + ox, dentY + oy, 2.8f, 200, 330); p.AddLines(dentX + ox + 3.5f, dentY + oy + 2, dentX + ox + 6, dentY + oy + 4.5f); p.Stroke(ML.A(0.45f), 1.1f);
            }

            void Light(float x, float y, float r, Col on)
            {
                bool lit = ((int)Math.Floor(t * 2.5f) & 1) == 0;
                if (lit) p.Circle(x, y, r * 2.1f, on.A(0.25f));
                p.Circle(x, y, r, lit ? on : on.Dark(0.5f), ML, 1f);
            }

            // ------------------------------------------------------------------ the models

            void SecDrone()
            {
                Shadow(18, 0.12f);
                Col body = Col.Hex(0xe8eef2), bodyD = Col.Hex(0xb5c2cb), blue = Col.Hex(0x3f6fd8);
                float bob = Bob(2f, 2.2f);
                p.Save(); p.Translate(0, -30 + bob);
                // rotor
                p.Begin(); p.AddLines(0, -19, 0, -27); p.Stroke(ML, 2.4f);
                float spin = 0.5f + 0.5f * (float)Math.Abs(Math.Cos(t * 26));
                p.Ellipse(0, -28, 22 * spin + 3, 2.4f, Col.White.A(0.45f));
                p.Circle(0, -27.5f, 2.6f, Ak.SteelDark, ML, 1.1f);
                // taser prongs
                p.Begin(); p.AddLines(-6, 15, -8, 23); p.AddLines(6, 15, 8, 23); p.Stroke(ML, 3.4f); p.Stroke(Ak.SteelLight, 1.5f);
                p.Begin(); p.AddBolt(0, 22, 5 * (0.8f + 0.3f * Ak.Wave(t, 0.2f)), 7); p.Fill(Col.Hex(0x9fe8ff));
                // pod
                p.Ellipse(0, 0, 21, 19, bodyD, ML, LW);
                p.Ellipse(-1.5f, -1.8f, 18.5f, 16.2f, body);
                // chequered band
                p.Begin(); for (int i = 0; i < 6; i++) p.AddRect(-19.5f + i * 6.6f, 8 + (i & 1) * 2.6f, 6.6f, 2.6f); p.Fill(blue);
                p.Begin(); p.AddArc(0, 0, 20.5f, 22, 158); p.Stroke(ML.A(0.4f), 1f);
                Eye(0, -3, 9);
                p.Begin(); p.AddSector(0, -17.5f, 5, 180, 360); p.Paint(((int)Math.Floor(t * 3) & 1) == 0 ? blue.Light(0.3f) : blue, ML, 1.1f);
                Marks(11, -13, 2.2f, -12, -10);
                Aerial(13, -14, 11);
                p.Restore();
            }

            void Mech()
            {
                Shadow(30);
                Col body = Col.Hex(0x3f8f8a), bodyL = Col.Hex(0x5cb3ac), bodyD = Col.Hex(0x2a6763);
                float stomp = Bob(1.6f, 1f);
                // legs
                p.Begin(); p.AddLines(-11, -28, -14, -15, -12, -6); p.AddLines(11, -28, 14, -15, 12, -6); p.Stroke(ML, 10.5f); p.Stroke(Ak.SteelDark, 7f);
                p.Begin(); p.AddRoundPoly(2.5f, -23, 0, -21, -8, -5, -8, -3, 0); p.AddRoundPoly(2.5f, 3, 0, 5, -8, 21, -8, 23, 0); p.Paint(body, ML, LW);
                p.Begin(); p.AddCircle(-14, -15, 3.6f); p.AddCircle(14, -15, 3.6f); p.Paint(trim, ML, 1.3f);
                p.Save(); p.Translate(0, stomp);
                // arms: a blaster, and a hand that is giving a thumbs-up
                p.Begin(); p.AddLines(-22, -50, -30, -40); p.Stroke(ML, 9.5f); p.Stroke(bodyL, 6.2f);
                p.Rect(-43, -43, 19, 11, Ak.SteelDark, ML, LW * 0.85f, 3);
                p.Rect(-50, -40.5f, 8, 6, Ak.Ink, ML, 1.1f, 1.5f);
                p.Begin(); p.AddRect(-39, -41, 8, 2); p.Fill(trim);
                p.Begin(); p.AddLines(22, -50, 31, -44, 33, -54); p.Stroke(ML, 9.5f); p.Stroke(bodyL, 6.2f);
                p.Circle(33.5f, -57, 5, Ak.SteelLight, ML, LW * 0.8f);
                p.Begin(); p.AddLines(33.5f, -60, 33.5f, -66); p.Stroke(ML, 5f); p.Stroke(Ak.SteelLight, 2.4f);
                // torso
                p.Begin(); p.AddRoundPoly(7, -20, -28, 20, -28, 25, -60, -25, -60); p.Paint(body, ML, LW);
                p.Begin(); p.AddRoundPoly(5, -15, -33, 11, -33, 15, -56, -20, -56); p.Fill(bodyL);
                p.Begin(); p.AddPoly(-19, -54, -10, -54, -15, -47, -24, -47); p.AddPoly(-7, -54, 2, -54, -3, -47, -12, -47); p.Fill(trim);
                p.Begin(); p.AddRect(-12, -40, 24, 2.6f, 1.3f); p.AddRect(-12, -35.6f, 24, 2.6f, 1.3f); p.Fill(bodyD);
                Marks(6, -55, 2.4f, 8, -44);
                // head
                p.Rect(-10, -74, 20, 15, bodyD, ML, LW * 0.85f, 4.5f);
                p.Rect(-7.6f, -71, 15.2f, 7, Col.Hex(0x0f1d1c), ML, 1f, 3);
                if (glitch) { p.Begin(); p.AddRect(-5, -68.4f, 3, 1.6f); p.AddRect(1, -67, 4, 1.6f); p.Fill(Col.Hex(0xff5a6e)); }
                else { p.Begin(); p.AddCircle(-3.4f + Ak.Wave(t, 3f), -67.5f, 2); p.AddCircle(3.4f + Ak.Wave(t, 3f), -67.5f, 2); p.Fill(eye); }
                Aerial(6, -74, 10);
                p.Restore();
            }

            void Fixer()
            {
                Shadow(24);
                Col body = Col.Hex(0xe07b2e), bodyL = Col.Hex(0xf29a50), bodyD = Col.Hex(0xa8551a);
                float bob = Bob(1.4f, 0.8f);
                Wheels(-6, 6, -13, 0, 13);
                p.Save(); p.Translate(0, bob);
                // tool arms
                p.Begin(); p.AddCurve(-16, -30, -27, -36, -29, -48); p.Stroke(ML, 5.2f); p.Stroke(Ak.SteelLight, 2.6f);
                p.Save(); p.Translate(-29, -48); p.Rotate(-14 + Ak.Wave(t, 0.9f) * 8);
                p.Begin(); p.AddRect(-1.7f, -8, 3.4f, 10, 1.4f); p.AddRingSeg(0, -12, 2.2f, 5.6f, -48, 228); p.Paint(Ak.SteelLight, ML, 1.2f);
                p.Restore();
                p.Begin(); p.AddCurve(16, -30, 26, -30, 30, -22); p.Stroke(ML, 5.2f); p.Stroke(Ak.SteelLight, 2.6f);
                p.Begin(); p.AddPoly(28, -23, 33, -24, 36, -13, 33, -12); p.Paint(Ak.SteelDark, ML, 1.1f);
                float fl = 0.8f + 0.3f * Ak.Wave(t, 0.14f);
                p.Begin(); p.AddDrop(35, -5, 2.2f * fl, -8 * fl); p.Fill(Col.Hex(0x7de8ff, 0.9f));
                // barrel body
                p.Begin(); p.AddRoundPoly(6, -18, -11, 18, -11, 16, -40, -16, -40); p.Paint(body, ML, LW);
                p.Begin(); p.AddRoundPoly(4, -14, -15, 9, -15, 8, -37, -13, -37); p.Fill(bodyL);
                p.Rect(-18.5f, -20, 37, 4.4f, bodyD, ML, 1.1f, 1.5f);
                p.Rect(-8, -19.4f, 16, 7.5f, Ak.SteelDark, ML, 1f, 1.5f);
                p.Begin(); p.AddRect(-6, -17.6f, 3, 4, 0.8f); p.AddRect(-1.5f, -17.6f, 3, 4, 0.8f); p.AddRect(3, -17.6f, 3, 4, 0.8f); p.Fill(trim);
                Marks(-12, -36, 2.2f, 9, -32);
                // goggle eyes under a hard hat
                p.Begin(); p.AddRect(-13, -31, 26, 3, 1.5f); p.Fill(ML);
                Eye(-6, -29, 5.6f); Eye(6, -29, 5.6f);
                p.Begin(); p.AddSector(0, -39, 13.5f, 180, 360); p.Paint(Ak.Hazard, Col.Hex(0x6b5208), LW * 0.85f);
                p.Rect(-16, -41, 32, 3.4f, Ak.Hazard, Col.Hex(0x6b5208), 1.2f, 1.6f);
                p.Rect(-1.7f, -53, 3.4f, 12, Col.Hex(0xffd84a), Col.Hex(0x6b5208), 1f, 1.5f);
                Aerial(10, -50, 9);
                p.Restore();
            }

            void Nurse()
            {
                Shadow(20);
                Col body = Col.Hex(0xf6f4ee), bodyD = Col.Hex(0xc9d3d6), mint = Col.Hex(0x8fd8cc);
                float bob = Bob(2.2f, 1.2f);
                p.Circle(0, -6, 6.4f, Tyre, TyreL, LW * 0.8f); p.Circle(0, -6, 2.6f, Ak.SteelLight);
                p.Save(); p.Translate(0, bob);
                // arms: syringe (large) and a lollipop (for afterwards)
                p.Begin(); p.AddCurve(-16, -36, -26, -34, -29, -44); p.Stroke(ML, 5); p.Stroke(bodyD, 2.6f);
                p.Save(); p.Translate(-29, -46); p.Rotate(-24 + Ak.Wave(t, 1.1f) * 5);
                p.Rect(-3, -15, 6, 15, Col.Hex(0xdff4ff, 0.75f), ML, 1.2f, 1.2f);
                p.Rect(-3, -8, 6, 8, Ak.Glow.A(0.9f), 1);
                p.Begin(); p.AddLines(0, -15, 0, -23); p.Stroke(ML, 1.4f);
                p.Begin(); p.AddRect(-4.4f, -1, 8.8f, 2.4f, 1); p.AddRect(-1.2f, 1, 2.4f, 5); p.Paint(Ak.SteelLight, ML, 0.9f);
                p.Begin(); p.AddDrop(0, -24.5f + Ak.Wave(t, 0.8f), 1.2f, -3.4f); p.Fill(Ak.Glow);
                p.Restore();
                p.Begin(); p.AddCurve(16, -36, 25, -32, 27, -24); p.Stroke(ML, 5); p.Stroke(bodyD, 2.6f);
                p.Begin(); p.AddLines(27, -24, 30, -14); p.Stroke(Col.White, 1.4f);
                p.Circle(30.5f, -11, 4.4f, Ak.Pink, Col.Hex(0x9b2f4c), 1.1f);
                p.Begin(); p.AddArc(30.5f, -11, 2.2f, 0, 300); p.Stroke(Col.White.A(0.8f), 1f);
                // pill-shaped body
                p.Rect(-17, -56, 34, 46, bodyD, ML, LW, 16);
                p.Rect(-17, -56, 31, 44, body, 15);
                p.Begin(); p.AddRect(-17, -27, 34, 4); p.Fill(mint);
                p.Begin(); p.AddRect(-2.4f, -22, 4.8f, 11); p.AddRect(-5.5f, -18.9f, 11, 4.8f); p.Fill(Ak.Red);
                Marks(7, -20, 2f, -11, -16);
                // face screen: a heart-rate line for a mouth
                p.Rect(-12, -51, 24, 20, Ak.Screen, ML, 1.3f, 5);
                if (glitch) { p.Begin(); p.AddLines(-9, -36, 9, -36); p.Stroke(Col.Hex(0xff5a6e), 1.5f); }
                else
                {
                    p.Begin(); p.AddArc(-5.4f, -44, 2.6f, 180, 360); p.AddArc(5.4f, -44, 2.6f, 180, 360); p.Stroke(eye, 1.8f);
                    float beat = Ak.Wave(t, 0.9f) * 1.2f;
                    p.Begin(); p.AddLines(-9, -36, -4, -36, -2, -39.5f - beat, 0.5f, -33.5f, 2.5f, -36, 9, -36); p.Stroke(eye, 1.4f);
                }
                // cap
                p.Rect(-8, -62, 16, 8, Col.White, Col.Hex(0x6d7f8a), 1.3f, 2.6f);
                p.Begin(); p.AddRect(-1, -60.6f, 2, 5.2f); p.AddRect(-2.6f, -59, 5.2f, 2); p.Fill(Ak.Red);
                p.Restore();
            }

            void Scav()
            {
                Shadow(28);
                Col body = Col.Hex(0x7a8a4a), bodyL = Col.Hex(0x9fb060), bodyD = Col.Hex(0x55632e);
                float scuttle = Bob(0.5f, 0.8f);
                // six spindly legs
                p.Begin();
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 3; i++)
                    {
                        float bx = s * (8 + i * 5), kx = s * (20 + i * 5.5f), fx = s * (17 + i * 8.5f), ky = -24 + i * 3 + ((i + (s > 0 ? 1 : 0)) % 2 == 0 ? scuttle : -scuttle);
                        p.AddLines(bx, -17, kx, ky, fx, -1.5f);
                    }
                p.Stroke(ML, 4.2f); p.Stroke(Ak.SteelLight, 1.9f);
                p.Save(); p.Translate(0, scuttle * 0.5f);
                // the haul: a net bag of treasures on its back
                p.Begin(); p.AddBlob(0.5f, -3, -30, 0, -44, 12, -50, 24, -44, 25, -31, 12, -26); p.Paint(Col.Hex(0xb89a62), Col.Hex(0x4a3a1c), LW * 0.85f);
                p.Begin(); p.AddRectRot(15, -52, 9, 6, 24, 1); p.Paint(Ak.SteelLight, ML, 1f);
                p.Begin(); p.AddCircle(6, -50, 3.6f); p.Paint(trim, ML, 1f);
                p.Begin(); p.AddLines(22, -48, 27, -58); p.Stroke(ML, 2.6f); p.Stroke(Ak.Bone, 1.2f);
                p.Begin(); p.MoveTo(1, -40); p.LineTo(22, -34); p.MoveTo(4, -46); p.LineTo(24, -40); p.MoveTo(8, -47); p.LineTo(6, -28); p.MoveTo(17, -48); p.LineTo(16, -28); p.Stroke(Col.Hex(0x4a3a1c, 0.6f), 0.9f, false);
                // magnet arm
                p.Begin(); p.AddCurve(-18, -24, -28, -30, -30, -40); p.Stroke(ML, 4.8f); p.Stroke(Ak.SteelLight, 2.2f);
                p.Save(); p.Translate(-30, -44); p.Rotate(-20 + Ak.Wave(t, 1.3f) * 6);
                p.Begin(); p.AddRingSeg(0, 0, 2.6f, 6.4f, 180, 360); p.AddRect(-6.4f, 0, 3.8f, 4); p.AddRect(2.6f, 0, 3.8f, 4); p.Paint(Ak.Red, Col.Hex(0x5a120e), 1.1f);
                p.Begin(); p.AddRect(-6.4f, 2.6f, 3.8f, 2.6f); p.AddRect(2.6f, 2.6f, 3.8f, 2.6f); p.Fill(Ak.SteelLight);
                p.Restore();
                // body: an upturned bin
                p.Begin(); p.AddRoundPoly(4, -19, -14, 13, -14, 10, -33, -16, -33); p.Paint(body, ML, LW);
                p.Begin(); p.AddRoundPoly(3, -15, -17, 6, -17, 4, -30, -13, -30); p.Fill(bodyL);
                p.Rect(-20.5f, -17.4f, 35, 4, bodyD, ML, 1.1f, 1.6f);
                Marks(2, -29, 2f, 4, -23);
                // binocular eyes on a stalk
                p.Begin(); p.AddLines(-9, -33, -10, -39); p.Stroke(ML, 4.4f); p.Stroke(Ak.SteelDark, 2f);
                p.Rect(-19, -49, 19, 10.5f, bodyD, ML, LW * 0.8f, 4);
                Eye(-14.4f, -43.8f, 4.3f); Eye(-4.8f, -43.8f, 4.3f);
                Aerial(-3, -49, 8);
                p.Restore();
            }

            void Digger()
            {
                Shadow(34);
                Col body = Ak.Hazard, bodyL = Col.Hex(0xffdf62), bodyD = Col.Hex(0xb88a0a), bl = Col.Hex(0x5a4406);
                float rumble = Ak.Wave(t, 0.12f) * 0.4f, lift = Ak.Wave(t, 2.4f) * 4;
                Tracks(-25, 23, 11);
                p.Save(); p.Translate(0, rumble);
                // excavator arm and bucket
                p.Begin(); p.AddLines(-12, -32, -30, -52 + lift, -40, -32 + lift); p.Stroke(bl, 8.6f); p.Stroke(body, 5.4f);
                p.Circle(-30, -52 + lift, 3.4f, Ak.SteelDark, ML, 1.1f);
                p.Begin(); p.AddPoly(-47, -34 + lift, -34, -34 + lift, -35, -22 + lift, -44, -19 + lift, -49, -24 + lift); p.Paint(Ak.SteelDark, ML, LW * 0.85f);
                p.Begin(); p.AddPoly(-49, -24 + lift, -44, -19 + lift, -46, -15 + lift); p.AddPoly(-45.5f, -20.5f + lift, -40, -20.5f + lift, -42, -15 + lift); p.AddPoly(-40.5f, -21 + lift, -35, -22 + lift, -37, -16 + lift); p.Paint(Ak.SteelLight, ML, 0.9f);
                // body and cab
                p.Begin(); p.AddRoundPoly(4, -20, -11, 25, -11, 25, -30, -14, -30); p.Paint(body, bl, LW);
                p.Begin(); p.AddRoundPoly(3, -15, -14.5f, 18, -14.5f, 18, -27, -11, -27); p.Fill(bodyL);
                p.Begin(); p.AddPoly(8, -14, 14, -14, 20, -22, 14, -22); p.AddPoly(16, -14, 22, -14, 25, -18, 25, -22, 22, -22); p.Fill(ML);
                p.Begin(); p.AddRoundPoly(3.4f, -12, -29, 12, -29, 9, -50, -9, -50); p.Paint(body, bl, LW);
                p.Rect(-7.6f, -47, 15.2f, 13, Col.Hex(0x0f1d1c), ML, 1.2f, 3);
                if (glitch) { p.Begin(); p.AddLines(-4.6f, -42.5f, -1.6f, -39.5f); p.AddLines(-1.6f, -42.5f, -4.6f, -39.5f); p.AddLines(1.6f, -41, 5, -41); p.Stroke(Col.Hex(0xff5a6e), 1.4f); }
                else
                {
                    p.Begin(); p.AddCircle(-3.4f + Ak.Wave(t, 3.1f) * 0.6f, -41.5f, 2.3f); p.AddCircle(3.4f + Ak.Wave(t, 3.1f) * 0.6f, -41.5f, 2.3f); p.Fill(eye);
                    p.Begin(); p.MoveTo(-2.6f, -37); p.CubicTo(-1, -35.6f, 1, -35.6f, 2.6f, -37); p.Stroke(eye, 1.1f);
                }
                // exhaust and beacon
                p.Rect(15, -40, 4.4f, 11, Ak.SteelDark, ML, 1.1f, 1.5f);
                p.Begin(); p.AddCircle(17.5f, -44 - (t * 5) % 5, 2.4f); p.AddCircle(20, -49 - (t * 5) % 5, 1.7f); p.Fill(Col.Hex(0xb7bec4, 0.55f));
                Light(0, -52.5f, 2.8f, Col.Hex(0xff8a2b));
                Marks(-8, -24.5f, 2.2f, 6, -20);
                p.Restore();
            }

            void Recon()
            {
                Shadow(15, 0.1f);
                Col body = Col.Hex(0x59636e), bodyL = Col.Hex(0x7d8a96);
                float bob = Bob(1.7f, 2.4f), flap = Ak.Wave(t, 0.16f) * 14;
                p.Save(); p.Translate(0, -32 + bob);
                // little wings
                for (int s = -1; s <= 1; s += 2)
                {
                    p.Save(); p.Translate(s * 13, -8); p.Scale(s, 1); p.Rotate(-18 - flap);
                    p.Begin(); p.AddBlob(0.5f, 0, 0, 10, -9, 22, -10, 17, -2, 8, 3); p.Paint(Col.White.A(0.8f), Col.Hex(0x6d7f8a), 1.2f);
                    p.Restore();
                }
                // dish on its back
                p.Begin(); p.AddLines(8, -13, 13, -21); p.Stroke(ML, 2.2f);
                p.Begin(); p.AddSector(14, -23, 6, 120, 300); p.Paint(Ak.SteelLight, ML, 1.1f);
                p.Circle(15.6f, -25.4f, 1.3f, trim);
                // dangling legs
                p.Begin(); p.AddLines(-5, 14, -6, 22, -9, 23); p.AddLines(5, 14, 6, 22, 9, 23); p.Stroke(ML, 2.6f); p.Stroke(Ak.SteelLight, 1.1f);
                // the body is nearly all eye
                p.Circle(0, 0, 16, body, ML, LW);
                p.Circle(-1.2f, -1.4f, 13.6f, bodyL);
                p.Begin(); p.AddRingSeg(0, 0, 13.8f, 16, 30, 150); p.Fill(trim);
                Eye(0, 0, 10.5f);
                // telephoto hood
                p.Begin(); p.AddArc(0, 0, 12.2f, 200, 340); p.Stroke(ML, 2.6f);
                Marks(-4, 10.5f, 1.8f, -11, -9);
                p.Restore();
            }

            void Toaster()
            {
                Shadow(24);
                Col body = Col.Hex(0xf1e7c9), bodyD = Col.Hex(0xcdbf9c), bl = Col.Hex(0x4d4532);
                float hop = -Math.Abs(Ak.Wave(t, 0.8f)) * 1.4f;
                // little legs in slippers
                p.Begin(); p.AddLines(-10, -9, -11, -3); p.AddLines(10, -9, 11, -3); p.Stroke(ML, 4.4f); p.Stroke(Ak.SteelLight, 2f);
                p.Begin(); p.AddEllipse(-13, -2.4f, 6, 2.6f); p.AddEllipse(13, -2.4f, 6, 2.6f); p.Paint(Ak.Pink, Col.Hex(0x9b2f4c), 1.2f);
                p.Save(); p.Translate(0, hop);
                // toast, done on one side
                p.Begin(); p.AddRoundPoly(3, -15, -40, -3, -40, -3, -54, -15, -54); p.AddRoundPoly(3, 4, -40, 16, -40, 16, -51, 4, -51); p.Paint(Col.Hex(0xe0b06a), Col.Hex(0x6b3f17), LW * 0.8f);
                p.Begin(); p.AddRoundPoly(2, -12.5f, -44, -5.5f, -44, -5.5f, -51.5f, -12.5f, -51.5f); p.Fill(Col.Hex(0xf2d59a));
                // arms: a tray with a cup of tea on it
                p.Begin(); p.AddCurve(-23, -24, -30, -22, -31, -30); p.Stroke(ML, 4.6f); p.Stroke(Ak.SteelLight, 2.2f);
                p.Begin(); p.AddCurve(23, -24, 31, -24, 33, -32); p.Stroke(ML, 4.6f); p.Stroke(Ak.SteelLight, 2.2f);
                p.Rect(24, -35, 19, 2.6f, Ak.SteelDark, ML, 1f, 1.2f);
                p.Begin(); p.AddRoundPoly(1.6f, 29, -35, 38, -35, 37, -43, 30, -43); p.Paint(Col.White, Col.Hex(0x6d7f8a), 1.1f);
                p.Begin(); p.AddArc(38.6f, -39.6f, 2.4f, -80, 80); p.Stroke(Col.Hex(0x6d7f8a), 1.2f);
                p.Begin(); p.AddCurve(32, -46, 33.5f, -49 + Bob(1.2f, 0.8f), 32, -52); p.AddCurve(35.5f, -46, 37, -49 - Bob(1.2f, 0.8f), 35.5f, -52); p.Stroke(Col.White.A(0.6f), 1.1f);
                p.Circle(-31, -32, 3, Ak.SteelLight, ML, 1.1f);
                // body
                p.Rect(-23, -42, 46, 34, bodyD, bl, LW, 9);
                p.Rect(-23, -42, 42, 31, body, 8);
                p.Begin(); p.AddRect(-18, -41.4f, 15, 3.6f, 1.8f); p.AddRect(3, -41.4f, 15, 3.6f, 1.8f); p.Fill(bl);
                p.Rect(23, -30, 4.6f, 8, trim, trimD, 1.2f, 2);
                Eye(-8, -28, 5.4f); Eye(8, -28, 5.4f);
                if (!glitch) { p.Begin(); p.MoveTo(-5, -19.5f); p.CubicTo(-2, -16.5f, 2, -16.5f, 5, -19.5f); p.Stroke(bl, 1.8f); }
                else { p.Begin(); p.AddLines(-5, -18, -2.5f, -19.5f, 0, -18, 2.5f, -19.5f, 5, -18); p.Stroke(bl, 1.6f); }
                // bow tie: it takes the job seriously
                p.Begin(); p.AddPoly(-6, -14.5f, 0, -12, -6, -9.5f); p.AddPoly(6, -14.5f, 0, -12, 6, -9.5f); p.Paint(trim, trimD, 1f);
                Marks(-18, -16, 1.8f, 13, -18);
                p.Restore();
            }

            void Generic()
            {
                Shadow(22);
                Col body = Col.Hex(0x8fa3b5), bodyL = Col.Hex(0xb5c5d3), bodyD = Col.Hex(0x66788a);
                float bob = Bob(1.8f, 1f);
                p.Begin(); p.AddLines(-8, -16, -9, -4); p.AddLines(8, -16, 9, -4); p.Stroke(ML, 7.6f); p.Stroke(bodyD, 4.6f);
                p.Begin(); p.AddRect(-15, -4.8f, 11, 4.8f, 2); p.AddRect(4, -4.8f, 11, 4.8f, 2); p.Paint(bodyD, ML, 1.3f);
                p.Save(); p.Translate(0, bob);
                p.Begin(); p.AddCurve(-16, -36, -25, -30, -24, -19); p.AddCurve(16, -36, 25, -30, 24, -19); p.Stroke(ML, 7.2f); p.Stroke(bodyD, 4.4f);
                p.Begin(); p.AddCircle(-24, -17, 3.4f); p.AddCircle(24, -17, 3.4f); p.Paint(Ak.SteelLight, ML, 1.1f);
                p.Rect(-16, -44, 32, 30, body, ML, LW, 6);
                p.Rect(-13, -41, 23, 24, bodyL, 4);
                p.Rect(-9, -28, 18, 8, Ak.Screen, ML, 1f, 2);
                p.Begin(); p.AddLines(-6, -24, -3, -24, -1, -26.5f, 1.5f, -22, 3, -24, 6, -24); p.Stroke(eye, 1.1f);
                Marks(-11, -39, 2.2f, 6, -36);
                p.Rect(-13, -66, 26, 20, body, ML, LW, 6);
                Eye(-5.4f, -56, 4.6f); Eye(5.4f, -56, 4.6f);
                Aerial(0, -66, 9);
                p.Restore();
            }
        }

        // =================================================================================
        //  DAVE
        // =================================================================================

        internal static void DaveImpl(Painter p, float w, float h, string mood, float t)
        {
            if (p == null) return;
            string m = mood ?? "calm";
            float time = Ak.Safe(t, 0);
            Ak.FitDraw(p, w, h, q => Dave(q, "calm", 0f), q => Dave(q, m, time), 1f, 0.04f, 1f);
        }

        static void Dave(Painter p, string mood, float t)
        {
            const float LW = 2.8f;
            Col caseC = Col.Hex(0xd9cfb4), caseD = Col.Hex(0xb3a686), caseL = Col.Hex(0xece4cf), line = Col.Hex(0x453d2c);
            bool alarm = mood == "alarm", sad = mood == "sad", glitch = mood == "glitch", smug = mood == "smug", proud = mood == "proud";
            Col screen = alarm ? Col.Hex(0x2c0d10) : sad ? Col.Hex(0x0e1b2e) : glitch ? Col.Hex(0x1a1026) : Col.Hex(0x0d2219);
            Col ph = alarm ? Col.Hex(0xff5a4a) : sad ? Col.Hex(0x7db8ff) : glitch ? Col.Hex(0xff6be0) : proud ? Col.Hex(0xffe27a) : Col.Hex(0x8dff9a);
            float shake = alarm ? Ak.Wave(t, 0.08f) * 0.7f : glitch ? (((int)Math.Floor(t * 11) * 37) % 5 - 2) * 0.5f : 0;
            float bob = Ak.Wave(t, 3.4f) * 0.5f;

            p.Glow(0, 0, 46, 5f, Col.Black.A(0.34f), 3, 1.1f);
            // stand
            p.Begin(); p.AddRoundPoly(2, -22, 0, 22, 0, 16, -6, -16, -6); p.Paint(caseD, line, LW * 0.85f);
            p.Rect(-8, -12, 16, 8, caseD, line, LW * 0.8f, 1);
            p.Save(); p.Translate(shake, bob);
            // aerial, bent, with tin foil
            p.Begin(); p.AddLines(20, -76, 31, -92); p.AddLines(14, -76, 6, -90); p.Stroke(line, 2f);
            p.Begin(); p.AddPoly(28, -92, 34, -95, 35, -89, 31, -87); p.Paint(Ak.SteelLight, Ak.SteelDark, 0.9f);
            p.Circle(6, -91, 1.8f, alarm && ((int)Math.Floor(t * 5) & 1) == 0 ? Ak.Red : caseD, line, 0.9f);
            // casing
            p.Rect(-44, -78, 88, 68, caseD, line, LW, 9);
            p.Rect(-44, -78, 84, 65, caseC, 8);
            p.Begin(); p.AddRect(-40, -76, 76, 3, 1.5f); p.Fill(caseL);
            // screen
            p.Rect(-37, -72, 60, 52, line, 8);
            p.Rect(-35, -70, 56, 48, screen, 7);
            // phosphor bloom from the middle of the tube, falling off into a darker rim
            p.Glow(-7, -46, 40, 32, ph.A(0.22f), 3, 1.3f);
            p.Vignette(-35, -70, 56, 48, 9, Col.Black.A(0.38f), 3, 1.6f);
            // side panel: speaker grille, knobs, power light
            p.Begin(); for (int i = 0; i < 5; i++) p.AddRect(27, -69 + i * 4.4f, 12, 1.8f, 0.9f); p.Fill(caseD.Dark(0.25f));
            p.Begin(); p.AddCircle(30.5f, -40, 3.2f); p.AddCircle(30.5f, -30, 3.2f); p.Paint(caseL, line, 1.1f);
            p.Begin(); p.AddLines(30.5f, -40, 32.5f, -42); p.AddLines(30.5f, -30, 28.5f, -31.5f); p.Stroke(line, 1.1f);
            p.Circle(37, -20, 1.8f, alarm ? Ak.Red : Ak.Glow);
            // sticky note and a mug ring
            p.Begin(); p.AddRectRot(-36, -14.5f, 10, 8, -8); p.Paint(Ak.Hazard, Col.Hex(0x8a6a08), 0.9f);
            p.Begin(); p.MoveTo(-39, -15.5f); p.LineTo(-33.4f, -16.3f); p.MoveTo(-38.6f, -13); p.LineTo(-34.6f, -13.6f); p.Stroke(Col.Hex(0x8a6a08), 0.8f);
            p.Begin(); p.AddArc(8, -14.5f, 3.2f, 20, 320); p.Stroke(caseD.Dark(0.2f), 0.9f);

            // ---- the face: one eye, a brow and a mouth of phosphor
            float cx = -7, cy = -48;
            float look = glitch ? 0 : Ak.Wave(t, 4.4f) * 2.2f;
            bool blink = t > 0 && (t % 4.7f) > 4.55f && !alarm && !glitch;
            if (glitch)
            {
                // torn in three, each slice out of register
                int st = (int)Math.Floor(t * 7);
                for (int i = 0; i < 3; i++)
                {
                    float off = (((st + i * 3) * 29) % 9 - 4) * 1.3f + (i - 1) * 3.4f;
                    Col c = i == 1 ? ph : i == 0 ? Col.Hex(0x5af0ff) : Col.Hex(0xfff27a);
                    p.Begin(); p.AddRingSeg(cx + off, cy, 6.5f, 13, 200 + i * 120, 310 + i * 120); p.Fill(c);
                }
                p.Rect(cx - 3 + ((st * 13) % 7 - 3), cy - 3, 7, 6, ph);
                p.Begin();
                for (int i = 0; i < 6; i++) { int r = (st * 31 + i * 57) % 97; p.AddRect(-33 + (r * 7) % 46, -68 + (r * 13) % 42, 4 + r % 9, 1.6f + (r % 3)); }
                p.Fill(Col.White.A(0.5f));
                p.Begin(); p.AddLines(cx - 12, cy + 18, cx - 6, cy + 15.5f, cx, cy + 18.6f, cx + 6, cy + 15.5f, cx + 12, cy + 18); p.Stroke(ph, 1.8f);
            }
            else if (proud || blink)
            {
                p.Begin(); p.AddArc(cx, cy + 4, 11, 200, 340); p.Stroke(ph, 3.4f);
            }
            else
            {
                float r = alarm ? 14.5f : 12.5f;
                p.Glow(cx, cy, r + 9f, r + 9f, ph.A(0.3f), 3, 1.4f);
                p.Begin(); p.AddCircle(cx, cy, r); p.Stroke(ph, 2.8f);
                float pr = alarm ? 2.6f : 5.2f;
                p.Circle(cx + look, cy + (sad ? 2.4f : smug ? 1 : 0), pr, ph);
                if (!alarm) p.Circle(cx + look - 1.6f, cy - 1.6f + (sad ? 2.4f : 0), 1.3f, screen);
                // lids are blocks of screen colour with a bright edge
                if (smug)
                {
                    p.Begin(); p.AddPoly(cx - r - 3, cy - r - 3, cx + r + 3, cy - r - 3, cx + r + 3, cy - 3.5f, cx - r - 3, cy - 0.5f); p.AddPoly(cx - r - 3, cy + r + 3, cx + r + 3, cy + r + 3, cx + r + 3, cy + 6.5f, cx - r - 3, cy + 7.5f); p.Fill(screen);
                    p.Begin(); p.MoveTo(cx - r + 0.6f, cy - 0.6f); p.LineTo(cx + r - 0.6f, cy - 3.4f); p.MoveTo(cx - r + 3, cy + 7.4f); p.LineTo(cx + r - 2.6f, cy + 6.6f); p.Stroke(ph, 2.2f);
                }
                else if (sad)
                {
                    p.Begin(); p.AddPoly(cx - r - 3, cy - r - 3, cx + r + 3, cy - r - 3, cx + r + 3, cy + 1, cx - r - 3, cy - 6); p.Fill(screen);
                    p.Begin(); p.MoveTo(cx - r + 2.4f, cy - 5.6f); p.LineTo(cx + r - 0.4f, cy + 0.8f); p.Stroke(ph, 2.2f);
                    float drop = (t * 0.5f) % 1f;
                    p.Begin(); p.AddDrop(cx + r - 2, cy + 12 + drop * 6, 2.2f, 5.4f); p.Fill(ph.A(1 - drop * 0.6f));
                }
                else if (!alarm)
                {
                    p.Begin(); p.AddPoly(cx - r - 3, cy - r - 3, cx + r + 3, cy - r - 3, cx + r + 3, cy - 5, cx - r - 3, cy - 5); p.Fill(screen);
                    p.Begin(); p.MoveTo(cx - r + 1.6f, cy - 5); p.LineTo(cx + r - 1.6f, cy - 5); p.Stroke(ph, 2.2f);
                }
            }
            // brow
            p.Begin();
            if (alarm) { p.MoveTo(cx - 12, cy - 20.5f); p.LineTo(cx, cy - 19); p.MoveTo(cx + 2, cy - 19); p.LineTo(cx + 13, cy - 20.5f); }
            else if (smug) { p.MoveTo(cx - 11, cy - 13); p.LineTo(cx + 12, cy - 19.5f); }
            else if (sad) { p.MoveTo(cx - 11, cy - 16.5f); p.LineTo(cx + 11, cy - 11.5f); }
            else if (proud) { p.MoveTo(cx - 11, cy - 13); p.CubicTo(cx - 4, cy - 18, cx + 4, cy - 18, cx + 11, cy - 13); }
            else if (!glitch) { p.MoveTo(cx - 10, cy - 15.5f); p.LineTo(cx + 10, cy - 15.5f); }
            p.Stroke(ph, 2.2f);
            // mouth
            p.Begin();
            float my = cy + 18;
            if (alarm) { p.AddEllipse(cx, my + 0.5f, 4.4f, 3 + Ak.Wave(t, 0.3f) * 0.6f); }
            else if (smug) { p.MoveTo(cx - 6, my + 1); p.CubicTo(cx - 1, my + 2.4f, cx + 5, my + 1.6f, cx + 9, my - 2.6f); }
            else if (sad) { p.MoveTo(cx - 7, my + 2); p.CubicTo(cx - 3, my - 1.6f, cx + 3, my - 1.6f, cx + 7, my + 2); }
            else if (proud) { p.MoveTo(cx - 8, my - 1.5f); p.CubicTo(cx - 4, my + 4, cx + 4, my + 4, cx + 8, my - 1.5f); }
            else if (!glitch) { p.MoveTo(cx - 6, my); p.LineTo(cx + 6, my); }
            p.Stroke(ph, 2.2f);
            // mood garnish
            if (alarm)
            {
                bool on = ((int)Math.Floor(t * 4) & 1) == 0;
                p.Begin(); p.AddRoundPoly(1.2f, 10, -56, 18, -56, 14, -64); p.AddRoundPoly(1.2f, -33, -27, -25, -27, -29, -35); p.Stroke(ph.A(on ? 1f : 0.45f), 1.8f);
                p.Begin(); p.AddRect(13.4f, -61, 1.4f, 2.6f); p.AddRect(-29.6f, -32, 1.4f, 2.6f); p.Fill(ph.A(on ? 1f : 0.45f));
            }
            else if (proud)
            {
                float tw = 0.8f + 0.25f * Ak.Wave(t, 0.7f);
                p.Begin(); p.AddSparkle(12, -60, 4.4f * tw); p.AddSparkle(-28, -34, 3.2f * tw); p.AddStar(13, -32, 5.4f, 2.3f, 5); p.Fill(ph);
            }
            else if (sad)
            {
                p.Begin(); for (int i = 0; i < 3; i++) { p.MoveTo(-30 + i * 3, -66); p.LineTo(-31.5f + i * 3, -60); } p.Stroke(ph.A(0.5f), 1.1f);
            }
            else if (smug)
            {
                p.Begin(); p.AddSparkle(14, -62, 3.2f); p.Fill(ph.A(0.8f));
            }
            else if (!glitch)
            {
                // a calm little prompt
                bool on = t <= 0 || ((int)Math.Floor(t * 1.6f) & 1) == 0;
                p.Begin(); p.AddLines(-31, -29, -28, -27, -31, -25); p.Stroke(ph.A(0.8f), 1.3f);
                if (on) p.Rect(-26, -26.4f, 4.4f, 1.4f, ph.A(0.8f));
            }
            // scan lines and glass glare
            p.Begin(); float so = (t * 6) % 6; for (int i = 0; i < 8; i++) { float y = -68 + i * 6 + so; if (y > -23.5f) continue; p.MoveTo(-34, y); p.LineTo(20, y); } p.Stroke(Col.Black.A(0.16f), 1.2f, false);
            p.Begin(); p.AddArc(-27, -62, 6, 185, 265); p.Stroke(Col.White.A(0.35f), 2f);
            // the curve of the glass catches the room light
            p.Begin(); p.MoveTo(-33, -40); p.CubicTo(-33, -62, -22, -68, 4, -68.5f); p.CubicTo(-16, -64, -27, -56, -33, -40); p.Close(); p.Fill(Col.White.A(0.07f));
            // the casing turns away from the light on its right and underside
            p.Begin(); p.AddRect(36, -74, 3.4f, 60, 1.5f); p.Fill(Col.Black.A(0.08f));
            p.Restore();
        }
    }
}
