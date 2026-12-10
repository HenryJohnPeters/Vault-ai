using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  Staff. A parametric cartoon person: every HumanLook field changes something you can
    //  see, the specialisation decides the outfit, hat and whatever they are carrying, and
    //  the mood decides the face and the arms. Drawn in a fixed virtual box (not fitted to
    //  its own bounds) so that everybody in a room is drawn to the same scale.
    //  Rig space: x = 0 axis, y = 0 ground, up negative.
    // =====================================================================================

    public static partial class HumanArt
    {
        internal static void DrawImpl(Painter p, float w, float h, HumanLook look, string classId, float t, bool bust, string mood)
        {
            if (p == null || !(w > 0) || !(h > 0) || !Ak.Finite(w) || !Ak.Finite(h)) return;
            var r = new H(look ?? new HumanLook(), classId ?? "", mood ?? "idle", bust);
            float time = Ak.Safe(t, 0);
            p.Save();
            if (bust)
            {
                float k = Math.Min(w * 0.96f / 50f, h * 0.97f / 51f);
                p.Translate(w * 0.5f, h - 1.2f * k); p.Scale(k);
            }
            else
            {
                float k = Math.Min(w * 0.94f / 74f, h * 0.95f / 95f);
                p.Translate(w * 0.5f, h * 0.975f - 3f * k); p.Scale(k);
            }
            r.Paint(p, time);
            p.Restore();
        }

        sealed class H
        {
            const float LW = 2.2f;
            static readonly int[] Skins = { 0xffe0c4, 0xf5c9a2, 0xe0a878, 0xc68a5c, 0x9a643f, 0x6f4a30 };
            static readonly int[] Hairs = { 0x26222a, 0x4a2f1c, 0x8a5a2b, 0xd0682a, 0xe8c66a, 0x3fb8a8, 0xc3c8cd };
            static readonly int[] Accents = { 0xe2483d, 0x4fa3e0, 0xf0c040, 0x9be564, 0xb06fd8, 0xff8a3d };
            static readonly int[] Suits = { 0xe07b2e, 0x2f8f8a, 0x5873a8, 0x8a9440, 0x9a4458, 0x7c8894 };

            readonly HumanLook k; readonly string cls, mood; readonly bool bust;
            Painter p; float t;
            // geometry
            readonly float sh, hip, torsoH, legH, shY, hipY, hcY, limbW;
            readonly float wT, wM, wJ, hT, hB;
            // colours
            readonly Col skin, skinD, skinLine, hair, hairLine, accent;
            Col main, mainD, mainLine, trousers, boots, sleeve, glove;
            bool gloves, hatted, longCoat, visor;

            public H(HumanLook look, string classId, string moodId, bool bustOnly)
            {
                k = look; cls = classId; mood = moodId; bust = bustOnly;
                int body = Mod(k.body, 4);
                switch (body)
                {
                    case 1: sh = 11.2f; hip = 9f; torsoH = 26; legH = 23; limbW = 4.6f; break;
                    case 2: sh = 16.5f; hip = 14.5f; torsoH = 25; legH = 19; limbW = 6f; break;
                    case 3: sh = 12.2f; hip = 10f; torsoH = 28; legH = 26; limbW = 4.8f; break;
                    default: sh = 13.2f; hip = 10.8f; torsoH = 25; legH = 21; limbW = 5.2f; break;
                }
                if (cls == "heavy") { sh += 2.6f; hip += 1.5f; limbW += 0.8f; }
                switch (Mod(k.face, 5))
                {
                    case 1: wT = 12.4f; wM = 12.6f; wJ = 12.2f; hT = 12.4f; hB = 11.6f; break;      // square jaw
                    case 2: wT = 10.6f; wM = 10.8f; wJ = 8.4f; hT = 14f; hB = 13.6f; break;         // long
                    case 3: wT = 13.4f; wM = 14.6f; wJ = 12f; hT = 11.4f; hB = 10.6f; break;        // wide
                    case 4: wT = 12.6f; wM = 12.4f; wJ = 6.4f; hT = 12.4f; hB = 13.6f; break;       // pointed chin
                    default: wT = 12.2f; wM = 12.6f; wJ = 9.6f; hT = 12.4f; hB = 12f; break;        // round
                }
                if (bust) { shY = -14; hipY = 6; }
                else { shY = -(legH + torsoH); hipY = -legH; }
                hcY = shY - hB + 3.2f;

                skin = Col.Hex(Skins[Mod(k.skin, Skins.Length)]);
                skinD = Col.Lerp(skin, Col.Hex(0x8a3a2a), 0.22f);
                skinLine = Col.Lerp(skin, Col.Hex(0x2a1410), 0.66f);
                hair = Col.Hex(Hairs[Mod(k.hairCol, Hairs.Length)]);
                hairLine = hair.Dark(0.62f);
                accent = Col.Hex(Accents[Mod(k.outfit, Accents.Length)]);
                Outfit();
            }

            static int Mod(int v, int n) { return ((v % n) + n) % n; }

            void Outfit()
            {
                boots = Col.Hex(0x2a2520); gloves = false; glove = skin;
                switch (cls)
                {
                    case "scientist": main = Col.Hex(0xf2f4f0); trousers = Col.Hex(0x4a5560); longCoat = true; break;
                    case "geneticist": main = Col.Hex(0xe6f2e2); trousers = Col.Hex(0x3f5a55); longCoat = true; gloves = true; glove = Col.Hex(0x7ad04a); break;
                    case "soldier": main = Col.Hex(0x6d8a3e); trousers = Col.Hex(0x566f31); boots = Col.Hex(0x1d1b1a); hatted = true; break;
                    case "engineer": main = Col.Lerp(accent, Col.Hex(0x5873a8), 0.55f); trousers = Col.Hex(0x3c4654); hatted = true; break;
                    case "medic": main = Col.Hex(0x8fd8cc); trousers = Col.Hex(0x6fbfb2); boots = Col.Hex(0xf1ede2); hatted = true; break;
                    case "scout": main = Col.Hex(0xc9aa6a); trousers = Col.Hex(0x8a7444); boots = Col.Hex(0x5a3d24); hatted = true; break;
                    case "sniper": main = Col.Hex(0x4c6a40); trousers = Col.Hex(0x3d5535); boots = Col.Hex(0x1d1b1a); hatted = true; gloves = true; glove = Col.Hex(0x2f3a2c); break;
                    case "heavy": main = Col.Hex(0x55606c); trousers = Col.Hex(0x3b444e); boots = Col.Hex(0x1d1b1a); hatted = true; gloves = true; glove = Col.Hex(0x2b2e35); break;
                    case "technician": main = Col.Lerp(accent, Col.White, 0.25f); trousers = Col.Hex(0x3f6fa8); hatted = true; break;
                    case "hacker": main = Col.Hex(0x33364a); trousers = Col.Hex(0x23262e); boots = Col.Hex(0xe8eef2); hatted = true; break;
                    case "roboticist": main = Col.Hex(0x8c97a3); trousers = Col.Hex(0x4a5560); hatted = true; gloves = true; glove = Col.Hex(0xb9783a); break;
                    case "handler": main = Col.Hex(0xc98b45); trousers = Col.Hex(0x7a5a34); gloves = true; glove = Col.Hex(0x6b4527); break;
                    case "survivalist": main = Col.Hex(0x7a6a44); trousers = Col.Hex(0x4f4a3c); boots = Col.Hex(0x3a2a1c); hatted = true; break;
                    case "cyberop": main = Col.Hex(0x282b36); trousers = Col.Hex(0x1f222b); boots = Col.Hex(0x14161c); visor = true; gloves = true; glove = Col.Hex(0x9aa7b0); break;
                    default: main = Col.Hex(Suits[Mod(k.outfit, Suits.Length)]); trousers = main.Dark(0.08f); break;
                }
                sleeve = cls == "technician" ? main : main;
                mainD = main.Dark(0.22f); mainLine = Col.Lerp(main, Col.Hex(0x12141c), 0.68f);
            }

            bool Is(string m) { return mood == m; }

            // ------------------------------------------------------------------ assembly

            public void Paint(Painter painter, float time)
            {
                p = painter; t = time;
                float lean = Is("scared") ? -4f : Is("hurt") ? 5f : Is("sleepy") ? 3f : 0f;
                float hop = Is("happy") ? -Math.Abs(Ak.Wave(t, 0.7f)) * 1.6f : 0;
                float shake = Is("scared") ? Ak.Wave(t, 0.09f) * 0.5f : 0;
                if (!bust) p.Glow(0, 0, sh + 11, 4.2f, Col.Black.A(0.32f), 3, 1.1f);
                p.Save();
                p.Translate(shake, hop);
                if (!bust) p.Rotate(lean);
                BackProp();
                if (!bust) Legs();
                Torso();
                if (!bust) Arms();
                float tilt = Is("sleepy") ? 11f + Ak.Wave(t, 3f) * 2 : Is("hurt") ? -7f : Is("happy") ? Ak.Wave(t, 1.4f) * 3 : Ak.Wave(t, 4.2f) * 1.2f;
                p.Save();
                p.Translate(0, hcY + hB - 2 + Ak.Wave(t, 3.2f) * 0.35f); p.Rotate(tilt); p.Translate(0, -hB + 2);
                Head();
                p.Restore();
                Fx();
                p.Restore();
            }

            // ------------------------------------------------------------------ lower half

            void Legs()
            {
                float fw = limbW + 1.6f, fx = hip * 0.6f + 0.6f;
                Col tl = Col.Lerp(trousers, Col.Hex(0x12141c), 0.68f);
                if (cls == "scout")
                {
                    // shorts, bare knees, long socks
                    p.Begin(); p.AddLines(-fx, hipY - 2, -fx - 0.5f, -4); p.AddLines(fx, hipY - 2, fx + 0.5f, -4);
                    p.Stroke(skinLine, fw - 1 + LW * 1.8f); p.Stroke(skin, fw - 1);
                    p.Begin(); p.AddLines(-fx - 0.3f, -legH * 0.4f, -fx - 0.5f, -4); p.AddLines(fx + 0.3f, -legH * 0.4f, fx + 0.5f, -4);
                    p.Stroke(Col.Hex(0xe8e2d0), fw - 1, false);
                    float hem = hipY + legH * 0.42f;
                    p.Begin(); p.AddPoly(-hip - 0.6f, hipY - 3, hip + 0.6f, hipY - 3, hip + 1.6f, hem, 1f, hem, 0, hipY + 4, -1f, hem, -hip - 1.6f, hem);
                    p.Paint(trousers, tl, LW * 0.9f);
                }
                else
                {
                    p.Begin(); p.AddLines(-fx, hipY - 2, -fx - 0.5f, -4); p.AddLines(fx, hipY - 2, fx + 0.5f, -4);
                    p.Stroke(tl, fw + LW * 1.8f); p.Stroke(trousers, fw);
                    if (cls == "cyberop") { p.Begin(); p.AddLines(-fx - 0.2f, hipY + 5, -fx - 0.4f, -7); p.AddLines(fx + 0.2f, hipY + 5, fx + 0.4f, -7); p.Stroke(accent.A(0.9f), 1.1f); }
                }
                p.Begin(); p.AddRect(-fx - fw * 0.5f - 3.2f, -5.2f, fw + 4.4f, 5.2f, 2.3f); p.AddRect(fx - fw * 0.5f - 0.6f, -5.2f, fw + 4.4f, 5.2f, 2.3f);
                p.Paint(boots, Col.Lerp(boots, Col.Hex(0x0c0d12), 0.7f), LW * 0.85f);
            }

            // ------------------------------------------------------------------ torso

            void Torso()
            {
                float top = shY, bot = bust ? 0 : hipY + 3;
                if (bust)
                {
                    float sw = sh + 3;
                    p.Begin();
                    p.MoveTo(-sw, 0); p.LineTo(-sw, top + 7); p.QuadTo(-sw, top + 7, -sw, top, -sw + 7, top);
                    p.LineTo(sw - 7, top); p.QuadTo(sw - 7, top, sw, top, sw, top + 7); p.LineTo(sw, 0); p.Close();
                    p.Paint(main, mainLine, LW);
                    p.Begin(); p.AddRoundPoly(2.4f, sw * 0.4f, top + 1.2f, sw - 4.4f, top + 1.2f, sw - 0.9f, top + 6, sw - 0.9f, -0.9f, sw * 0.4f, -0.9f); p.Fill(Col.Black.A(0.13f));
                }
                else
                {
                    float hem = longCoat ? hipY + legH * 0.5f : bot;
                    float hw = longCoat ? hip + 2.2f : hip + 0.4f;
                    p.Begin(); p.AddRoundPoly(4.2f, -sh, top, sh, top, hw, hem, -hw, hem); p.Paint(main, mainLine, LW);
                    // the far side of the body turns away from the light
                    p.Begin(); p.AddRoundPoly(2.4f, sh * 0.42f, top + 1.2f, sh - 0.9f, top + 1.2f, hw - 0.9f, hem - 0.9f, hw * 0.3f, hem - 0.9f); p.Fill(Col.Black.A(0.13f));
                }
                // skin at the neck
                p.Begin(); p.AddRect(-3.6f, top - 3, 7.2f, 5.5f, 1.5f); p.Fill(skinD);
                Detail(top, bot);
            }

            void Belt(float y, Col c, Col buckle)
            {
                if (bust) return;
                p.Rect(-hip - 0.9f, y - 3.2f, hip * 2 + 1.8f, 3.6f, c, Ak.Ink, 1f, 1);
                p.Rect(-2.2f, y - 3.6f, 4.4f, 4.4f, buckle, Ak.Ink, 0.9f, 0.8f);
            }

            void Collar(Col c)
            {
                p.Begin(); p.AddPoly(-6, shY - 0.5f, -1, shY + 0.2f, -3.6f, shY + 5); p.AddPoly(6, shY - 0.5f, 1, shY + 0.2f, 3.6f, shY + 5); p.Paint(c, mainLine, 1f);
            }

            void Detail(float top, float bot)
            {
                float low = bust ? -1 : bot - 1;
                switch (cls)
                {
                    case "scientist":
                    case "geneticist":
                    {
                        bool gen = cls == "geneticist";
                        float v = gen ? 8 : 13;
                        p.Begin(); p.AddPoly(-4.6f, top - 0.2f, 4.6f, top - 0.2f, 0, top + v); p.Fill(gen ? accent : Col.Lerp(accent, Col.White, 0.55f));
                        if (!gen) { p.Begin(); p.AddPoly(-1.4f, top + 2, 1.4f, top + 2, 1.9f, top + 9, 0, top + 11.5f, -1.9f, top + 9); p.Paint(accent, accent.Dark(0.5f), 0.9f); }
                        p.Begin(); p.AddLines(-4.6f, top - 0.2f, 0, top + v, 4.6f, top - 0.2f); p.MoveTo(0, top + v); p.LineTo(0, bust ? -1 : hipY + legH * 0.5f - 1);
                        p.Stroke(mainLine.A(0.75f), 1.2f);
                        // breast pocket and pens (or a biohazard-ish badge)
                        if (gen)
                        {
                            p.Circle(-sh * 0.52f, top + 9.5f, 3, Col.Hex(0x7ad04a), mainLine, 0.9f);
                            p.Begin(); p.AddCircle(-sh * 0.52f, top + 8.3f, 0.8f); p.AddCircle(-sh * 0.52f - 1.1f, top + 10.2f, 0.8f); p.AddCircle(-sh * 0.52f + 1.1f, top + 10.2f, 0.8f); p.Fill(Ak.Ink);
                            p.Begin(); p.AddLines(-sh + 1.2f, top + 4, -sh + 1.2f, low); p.AddLines(sh - 1.2f, top + 4, sh - 1.2f, low); p.Stroke(Col.Hex(0x7ad04a), 1.5f, false);
                        }
                        else
                        {
                            p.Rect(sh * 0.3f, top + 8, 5.6f, 4.6f, mainD, mainLine, 0.9f, 0.8f);
                            p.Begin(); p.AddLines(sh * 0.3f + 1.5f, top + 9, sh * 0.3f + 1.5f, top + 5.6f); p.Stroke(Ak.Blue, 1.3f);
                            p.Begin(); p.AddLines(sh * 0.3f + 3.8f, top + 9, sh * 0.3f + 3.8f, top + 6.2f); p.Stroke(Ak.Red, 1.3f);
                        }
                        break;
                    }
                    case "soldier":
                        Collar(mainD);
                        p.Begin(); p.AddLines(-6.4f, top + 1, -4.6f, low); p.AddLines(6.4f, top + 1, 4.6f, low); p.Stroke(Col.Hex(0x3d4a26), 2.4f, false);
                        p.Rect(1.2f, top + 7, 6.6f, 2.6f, accent, mainLine, 0.8f, 0.6f);
                        p.Begin(); p.AddRect(-sh + 2.4f, top + 8, 4.4f, 5, 1); p.Paint(mainD, mainLine, 0.9f);
                        Belt(hipY + 1.5f, Col.Hex(0x3d4a26), Ak.Gold);
                        if (!bust) { p.Begin(); p.AddRect(-hip + 0.6f, hipY - 2.4f, 4, 4.6f, 1); p.AddRect(hip - 4.6f, hipY - 2.4f, 4, 4.6f, 1); p.Paint(Col.Hex(0x4f6030), Ak.Ink, 0.9f); }
                        break;
                    case "engineer":
                    {
                        Collar(mainD);
                        float b2 = bust ? 0 : bot - 1.2f, hb = bust ? sh + 1 : hip - 0.8f;
                        p.Begin();
                        p.AddPoly(-sh + 1.6f, top + 1.2f, -3.2f, top + 1.2f, -1.6f, b2, -hb, b2);
                        p.AddPoly(sh - 1.6f, top + 1.2f, 3.2f, top + 1.2f, 1.6f, b2, hb, b2);
                        p.Paint(Ak.Hazard, Col.Hex(0x6b5208), 1.1f);
                        p.Begin(); p.AddRect(-sh + 1.4f, top + 10, sh - 3.4f, 2.6f); p.AddRect(2f, top + 10, sh - 3.4f, 2.6f); p.Fill(Col.Hex(0xe8eef2));
                        Belt(hipY + 1.5f, Col.Hex(0x3a2a1c), Ak.Steel);
                        break;
                    }
                    case "medic":
                        p.Begin(); p.AddPoly(-4.4f, top - 0.2f, 4.4f, top - 0.2f, 0, top + 6.5f); p.Paint(skin, mainLine, 1f);
                        p.Begin(); p.AddRect(sh * 0.45f - 1.2f, top + 6.5f, 2.4f, 7); p.AddRect(sh * 0.45f - 3.5f, top + 8.8f, 7, 2.4f); p.Fill(Ak.Red);
                        // stethoscope
                        p.Begin(); p.AddCurve(-5, top + 0.5f, -7, top + 9, -3.4f, top + 13.5f); p.AddCurve(5, top + 0.5f, 3, top + 5, 0, top + 6.5f); p.Stroke(Col.Hex(0x39424b), 1.5f);
                        p.Circle(-3.2f, top + 14.2f, 2, Ak.SteelLight, Col.Hex(0x39424b), 0.9f);
                        if (!bust) { p.Begin(); p.AddLines(-hip - 0.2f, hipY - 0.5f, hip + 0.2f, hipY - 0.5f); p.Stroke(accent, 1.6f, false); }
                        break;
                    case "scout":
                        p.Begin(); p.AddRect(-sh + 2.2f, top + 7.5f, 5, 5, 1); p.AddRect(sh - 7.2f, top + 7.5f, 5, 5, 1); p.Paint(mainD, mainLine, 0.9f);
                        p.Begin(); p.AddPoly(-6.6f, top - 0.4f, 6.6f, top - 0.4f, 0, top + 8.5f); p.Paint(accent, accent.Dark(0.55f), 1f);
                        p.Circle(0, top + 2.6f, 1.6f, accent.Dark(0.3f));
                        if (!bust)
                        {
                            // binoculars on a strap
                            p.Begin(); p.AddLines(-5, top + 3, -3.2f, top + 14); p.AddLines(5, top + 3, 3.2f, top + 14); p.Stroke(Col.Hex(0x3a2a1c), 1.2f);
                            p.Begin(); p.AddRect(-6, top + 13, 5.4f, 6.4f, 1.6f); p.AddRect(0.6f, top + 13, 5.4f, 6.4f, 1.6f); p.Paint(Col.Hex(0x2b2e35), Ak.Ink, 1f);
                            p.Begin(); p.AddCircle(-3.3f, top + 17.4f, 1.5f); p.AddCircle(3.3f, top + 17.4f, 1.5f); p.Fill(Col.Hex(0x8fd3ff));
                            Belt(hipY + 1.5f, Col.Hex(0x5a3d24), Ak.Gold);
                        }
                        break;
                    case "sniper":
                    {
                        // ghillie cape: ragged leaves over the shoulders
                        float e = bust ? sh + 3.6f : sh + 2.4f;
                        p.Begin();
                        p.AddPoly(-e, top + 1, -5, top - 1, -3, top + 6, -6, top + 4.5f, -6.5f, top + 10, -9.5f, top + 7, -e + 1.5f, top + 12.5f, -e - 0.5f, top + 7.5f);
                        p.AddPoly(e, top + 1, 5, top - 1, 3, top + 6, 6, top + 4.5f, 6.5f, top + 10, 9.5f, top + 7, e - 1.5f, top + 12.5f, e + 0.5f, top + 7.5f);
                        p.Paint(Col.Hex(0x6f8a3a), Col.Hex(0x26331c), 1.1f);
                        p.Rect(-6.5f, top - 2.2f, 13, 5, Col.Lerp(accent, Col.Hex(0x5a5a3a), 0.6f), mainLine, 1f, 2.4f);
                        Belt(hipY + 1.5f, Col.Hex(0x2f3a2c), Ak.SteelDark);
                        break;
                    }
                    case "heavy":
                    {
                        float pb = bust ? -1.5f : top + 17;
                        p.Begin(); p.AddRoundPoly(2.6f, -sh + 2.6f, top + 2.6f, sh - 2.6f, top + 2.6f, sh - 4.2f, pb, -sh + 4.2f, pb); p.Paint(Ak.Steel, Col.Hex(0x23272e), 1.3f);
                        p.Begin(); p.AddPoly(-sh + 4.4f, top + 9, -sh + 9, top + 9, -sh + 6.4f, top + 13, -sh + 4.6f, top + 13); p.AddPoly(-sh + 11, top + 9, -sh + 15.6f, top + 9, -sh + 13, top + 13, -sh + 8.4f, top + 13); p.Fill(Ak.Hazard);
                        p.Circle(sh - 7, top + 8, 2.2f, accent, Col.Hex(0x23272e), 0.9f);
                        if (!bust)
                        {
                            Belt(hipY + 1.5f, Col.Hex(0x23272e), Ak.Hazard);
                            p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(-hip + 1 + i * 2.6f, hipY - 2.2f, 1.8f, 4.4f, 0.8f); p.Fill(Ak.Gold);
                        }
                        break;
                    }
                    case "technician":
                    {
                        Collar(mainD);
                        float b2 = bust ? 0 : bot;
                        p.Begin(); p.AddLines(-5.4f, top + 0.6f, -5.4f, top + 7); p.AddLines(5.4f, top + 0.6f, 5.4f, top + 7); p.Stroke(Col.Lerp(trousers, Col.Hex(0x12141c), 0.68f), 4.2f, false); p.Stroke(trousers, 2.6f, false);
                        p.Begin(); p.AddRoundPoly(1.6f, -7, top + 6.5f, 7, top + 6.5f, bust ? sh + 1 : hip, b2, bust ? -sh - 1 : -hip, b2); p.Paint(trousers, Col.Lerp(trousers, Col.Hex(0x12141c), 0.68f), 1.2f);
                        p.Begin(); p.AddCircle(-5.2f, top + 8.6f, 1.2f); p.AddCircle(5.2f, top + 8.6f, 1.2f); p.Fill(Ak.Gold);
                        p.Rect(-3.2f, top + 10.5f, 6.4f, 4.4f, trousers.Dark(0.2f), Col.Lerp(trousers, Col.Hex(0x12141c), 0.68f), 0.9f, 0.8f);
                        if (!bust)
                        {
                            Belt(hipY + 1.5f, Col.Hex(0x6b4527), Ak.Steel);
                            p.Begin(); p.AddRect(-hip + 0.4f, hipY - 1, 2.2f, 6.5f, 0.8f); p.Fill(Ak.Red);
                            p.Begin(); p.AddRect(-hip + 3.4f, hipY - 1, 1.8f, 5.5f, 0.6f); p.AddRect(hip - 3.4f, hipY - 1, 2.4f, 6, 0.8f); p.Fill(Ak.SteelLight);
                        }
                        break;
                    }
                    case "hacker":
                        p.Begin(); p.AddLines(-2.6f, top + 1, -3.2f, top + 9.5f); p.AddLines(2.6f, top + 1, 3.1f, top + 8); p.Stroke(Col.Hex(0xe8eef2), 1.2f);
                        p.Begin(); p.AddLines(sh * 0.2f, top + 8.2f, sh * 0.2f + 3, top + 10.4f, sh * 0.2f, top + 12.6f); p.AddLines(sh * 0.2f + 4.4f, top + 12.8f, sh * 0.2f + 8, top + 12.8f); p.Stroke(accent, 1.5f);
                        if (!bust) { p.Begin(); p.AddRoundPoly(2.4f, -7.5f, hipY - 8, 7.5f, hipY - 8, 9.5f, hipY - 0.5f, -9.5f, hipY - 0.5f); p.Paint(mainD, mainLine, 1f); }
                        break;
                    case "roboticist":
                    {
                        Collar(mainD);
                        float b2 = bust ? 0 : bot + 5;
                        p.Begin(); p.AddLines(-5.6f, top + 5, -3.8f, top); p.AddLines(5.6f, top + 5, 3.8f, top); p.Stroke(Col.Hex(0x4a2f1c), 1.5f);
                        p.Begin(); p.AddRoundPoly(2.2f, -7.4f, top + 4.5f, 7.4f, top + 4.5f, bust ? sh : hip + 1.4f, b2, bust ? -sh : -hip - 1.4f, b2); p.Paint(Col.Hex(0xa9683a), Col.Hex(0x3d2413), 1.3f);
                        p.Rect(-4.6f, top + 9.5f, 9.2f, 5, Col.Hex(0x8a5230), Col.Hex(0x3d2413), 0.9f, 0.8f);
                        p.Begin(); p.AddLines(-2.6f, top + 10.5f, -2.6f, top + 6.6f); p.Stroke(Ak.SteelLight, 1.4f);
                        p.Begin(); p.AddLines(1.6f, top + 10.5f, 1.6f, top + 7.4f); p.Stroke(accent, 1.5f);
                        if (!bust) { p.Begin(); p.AddCircle(-4, hipY - 4, 1.6f); p.AddCircle(3, hipY + 1.5f, 1.2f); p.Fill(Col.Hex(0x3d2413, 0.6f)); }
                        break;
                    }
                    case "handler":
                    {
                        // padded suit: quilting, a whistle, and evidence of the job
                        p.Begin();
                        for (int i = -1; i <= 1; i++) { p.MoveTo(i * 6.4f - 3, top + 2); p.LineTo(i * 6.4f + 3, low); p.MoveTo(i * 6.4f + 3, top + 2); p.LineTo(i * 6.4f - 3, low); }
                        p.Stroke(mainD, 1.1f, false);
                        p.Rect(-6.4f, top - 2, 12.8f, 4.6f, accent.Dark(0.15f), mainLine, 1f, 2.2f);
                        p.Begin(); p.AddLines(-3.6f, top + 2, 0, top + 9.5f, 3.6f, top + 2); p.Stroke(Col.Hex(0x3a2a1c), 1.1f);
                        p.Rect(-2.2f, top + 9, 5.4f, 3, Ak.SteelLight, Ak.Ink, 0.8f, 1.2f);
                        // bite taken out of the shoulder
                        float bx = sh - 2.6f;
                        p.Begin(); p.AddSector(bx + 1, top + 2.2f, 4.2f, 60, 250); p.Fill(Col.Hex(0xf6efe0));
                        p.Begin(); p.AddArc(bx + 1, top + 2.2f, 4.2f, 60, 250); p.Stroke(mainLine, 1f);
                        Belt(hipY + 1.5f, Col.Hex(0x5a3d24), Ak.Gold);
                        break;
                    }
                    case "survivalist":
                        p.Begin(); p.AddLines(-sh + 3.6f, top + 2, -sh + 4.6f, low); p.AddLines(sh - 3.6f, top + 2, sh - 4.6f, low); p.Stroke(Col.Hex(0x3a2a1c), 2.2f, false);
                        p.Begin(); for (int i = 0; i < 3; i++) { float y = top + 8 + i * 5.2f; if (bust && y > -2) break; p.MoveTo(-2.4f, y); p.LineTo(2.4f, y); } p.Stroke(Col.Hex(0x2d241a), 1.8f);
                        // fur collar
                        p.Begin(); for (int i = -3; i <= 3; i++) p.AddCircle(i * 2.7f, top + 0.6f + Math.Abs(i) * -0.5f, 3.1f); p.Paint(Ak.Bone, Col.Hex(0x7a6a4a), 1f);
                        Belt(hipY + 1.5f, Col.Hex(0x3a2a1c), Ak.Steel);
                        break;
                    case "cyberop":
                        p.Rect(-5.4f, top - 2.6f, 10.8f, 5, main, mainLine, 1f, 1.6f);
                        p.Begin();
                        p.AddLines(-sh + 2.6f, top + 3, -4.4f, top + 9, -4.4f, low); p.AddLines(sh - 2.6f, top + 3, 4.4f, top + 9, 4.4f, low);
                        p.Stroke(accent, 1.3f);
                        p.Begin(); p.AddNgon(0, top + 9.5f, 2.8f, 6); p.Paint(accent.Light(0.3f), accent.Dark(0.5f), 0.9f);
                        break;
                    default:
                    {
                        // boiler suit: zip, pocket, name badge
                        Collar(mainD);
                        p.Begin(); p.MoveTo(0, top + 1); p.LineTo(0, low); p.Stroke(mainLine.A(0.7f), 1.2f);
                        p.Circle(0, top + 3.4f, 1.3f, Ak.SteelLight);
                        p.Rect(sh * 0.28f, top + 7.5f, 5.8f, 5, mainD, mainLine, 0.9f, 0.8f);
                        p.Rect(-sh * 0.28f - 6.4f, top + 7.2f, 6.4f, 4.2f, Col.White, mainLine, 0.8f, 0.8f);
                        p.Begin(); p.AddRect(-sh * 0.28f - 6.4f, top + 7.2f, 6.4f, 1.5f); p.Fill(Ak.Stamp);
                        Belt(hipY + 1.5f, mainD.Dark(0.2f), Ak.Steel);
                        break;
                    }
                }
            }

            // ------------------------------------------------------------------ things on the back

            void BackProp()
            {
                switch (cls)
                {
                    case "survivalist":
                        if (!bust) p.Rect(-sh - 3, shY + 1.5f, sh * 2 + 6, torsoH - 4, Col.Hex(0x5a4a34), Col.Hex(0x221a12), LW * 0.9f, 4);
                        p.Rect(-sh - 1.5f, shY - 5.5f, sh * 2 + 3, 7, Col.Lerp(accent, Col.Hex(0x6a6a4a), 0.45f), Col.Hex(0x221a12), LW * 0.8f, 3.4f);
                        p.Begin(); p.AddLines(-sh * 0.5f, shY - 5.5f, -sh * 0.5f, shY + 1.5f); p.AddLines(sh * 0.5f, shY - 5.5f, sh * 0.5f, shY + 1.5f); p.Stroke(Col.Hex(0x221a12), 1.3f, false);
                        break;
                    case "heavy":
                        p.Rect(-sh + 1, shY - 6, sh * 2 - 2, 12, Col.Hex(0x3b444e), Col.Hex(0x16181e), LW * 0.85f, 3);
                        p.Begin(); p.AddRect(-sh + 3.4f, shY - 4, 5, 2.2f, 1); p.Fill(Ak.Hazard);
                        break;
                    case "scout":
                        p.Rect(-sh + 2, shY - 4.5f, sh * 2 - 4, 9, Col.Hex(0x6b7a44), Col.Hex(0x26301a), LW * 0.8f, 3.6f);
                        break;
                    case "cyberop":
                        // aerial
                        p.Begin(); p.AddLines(-sh + 3, shY + 2, -sh - 1, shY - 13); p.Stroke(Col.Hex(0x16181e), 1.8f);
                        p.Circle(-sh - 1.2f, shY - 14, 1.7f, accent);
                        break;
                }
            }

            // ------------------------------------------------------------------ arms and what they hold

            float SX(int s) { return s * (sh - 1.6f); }
            float SY { get { return shY + 3.6f; } }

            void Arm(int s, float ex, float ey, float hx, float hy, Col col)
            {
                p.Limb(col, Col.Lerp(col, Col.Hex(0x12141c), 0.68f), limbW, LW * 0.85f, SX(s), SY, ex, ey, hx, hy);
            }

            void Hand(float x, float y)
            {
                p.Circle(x, y, limbW * 0.62f, glove, Col.Lerp(glove, Col.Hex(0x1a0d0a), 0.62f), LW * 0.75f);
            }

            /// <summary>The free arm (screen left) follows the mood.</summary>
            void FreeArm(int s, out float hx, out float hy, out float ex, out float ey)
            {
                float o = sh;
                if (Is("happy")) { float wv = Ak.Wave(t, 0.5f) * 2.4f; ex = s * (o + 6.5f); ey = shY + 1.5f; hx = s * (o + 8.5f + wv); hy = shY - 10.5f; }
                else if (Is("scared")) { ex = s * (o + 6.5f); ey = shY + 6; hx = s * (o + 3.5f); hy = shY - 6.5f + Ak.Wave(t, 0.11f); }
                else if (Is("angry")) { ex = s * (o + 6.6f); ey = shY + 11; hx = s * (hip + 0.5f); hy = shY + 19; }
                else if (Is("hurt")) { ex = s * (o + 3); ey = shY + 13.5f; hx = s * (o - 9); hy = shY + 13; }
                else { float sw = Ak.Wave(t, 3.2f) * 0.5f; ex = s * (o + 3.4f); ey = shY + 12.5f; hx = s * (o + 2.4f + sw); hy = shY + 22.5f; }
            }

            void Arms()
            {
                float lx, ly, lex, ley;
                FreeArm(-1, out lx, out ly, out lex, out ley);
                bool expressive = Is("happy") || Is("scared");
                float o = sh, hx, hy;
                switch (cls)
                {
                    case "scientist":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 9.5f; hy = shY + 9;
                        Arm(1, o + 4.6f, shY + 13, hx, hy, sleeve);
                        // conical flask, mid-experiment
                        p.Begin(); p.AddPoly(hx - 1.7f, hy - 13.5f, hx + 1.7f, hy - 13.5f, hx + 1.7f, hy - 9, hx + 6.6f, hy - 1, hx - 6.6f, hy - 1, hx - 1.7f, hy - 9); p.Paint(Col.Hex(0xdff4ff, 0.55f), Col.Hex(0x4d6470), 1.2f);
                        p.Begin(); p.AddPoly(hx - 3.6f, hy - 6, hx + 3.6f, hy - 6, hx + 6f, hy - 1.6f, hx - 6f, hy - 1.6f); p.Fill(Ak.Glow);
                        float bub = Ak.Wave(t, 1.1f) * 1.5f;
                        p.Begin(); p.AddCircle(hx + 0.5f, hy - 16.5f + bub, 1.5f); p.AddCircle(hx - 2.2f, hy - 20 + bub, 1.1f); p.AddCircle(hx + 1, hy - 4, 0.9f); p.Fill(Ak.Glow.Light(0.35f));
                        Hand(hx, hy);
                        break;
                    }
                    case "geneticist":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 9.5f; hy = shY + 9.5f;
                        Arm(1, o + 4.6f, shY + 13.5f, hx, hy, sleeve);
                        // specimen jar; the specimen is looking back
                        p.Rect(hx - 5.6f, hy - 14, 11.2f, 13, Col.Hex(0xc8f5b0, 0.75f), Col.Hex(0x3f5a3a), 1.2f, 2.6f);
                        p.Rect(hx - 6.2f, hy - 16.6f, 12.4f, 3.4f, Ak.SteelDark, Ak.Ink, 1f, 1.2f);
                        float bob = Ak.Wave(t, 1.6f) * 0.8f;
                        p.Circle(hx, hy - 7 + bob, 3.6f, Col.Hsl(300, 0.5f, 0.6f), Col.Hsl(300, 0.5f, 0.25f), 1f);
                        p.Circle(hx, hy - 7.4f + bob, 1.9f, Col.White); p.Circle(hx + 0.4f, hy - 7.2f + bob, 0.9f, Ak.Ink);
                        Hand(hx, hy);
                        break;
                    }
                    case "soldier":
                    {
                        // rifle at port arms
                        float ax = -o - 7, ay = shY + 21, bx = o + 9, by = shY - 2;
                        float rx = Ak.Lerp(ax, bx, 0.66f), ry = Ak.Lerp(ay, by, 0.66f), fx2 = Ak.Lerp(ax, bx, 0.3f), fy2 = Ak.Lerp(ay, by, 0.3f);
                        if (expressive) Arm(-1, lex, ley, lx, ly, sleeve); else Arm(-1, -o - 3.5f, shY + 13, fx2, fy2, sleeve);
                        Arm(1, o + 4, shY + 12.5f, rx, ry, sleeve);
                        p.Begin(); p.AddLines(ax, ay, bx, by); p.Stroke(Ak.Ink, 5f, false); p.Stroke(Col.Hex(0x4a525c), 2.6f, false);
                        p.Begin(); p.AddLines(ax, ay, Ak.Lerp(ax, bx, 0.24f), Ak.Lerp(ay, by, 0.24f)); p.Stroke(Ak.Ink, 7.4f, false); p.Stroke(Ak.Wood, 5f, false);
                        p.Begin(); p.AddLines(Ak.Lerp(ax, bx, 0.48f) + 1.5f, Ak.Lerp(ay, by, 0.48f) + 1.5f, Ak.Lerp(ax, bx, 0.48f) + 4, Ak.Lerp(ay, by, 0.48f) + 6.5f); p.Stroke(Ak.Ink, 3.4f);
                        Hand(rx, ry); if (expressive) Hand(lx, ly); else Hand(fx2, fy2);
                        break;
                    }
                    case "sniper":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 8.5f; hy = shY + 13;
                        Arm(1, o + 4.6f, shY + 12, hx, hy, sleeve);
                        // a rifle taller than they are, held like a staff
                        float topY = hcY - hT - 6;
                        p.Begin(); p.AddLines(hx + 0.5f, -1.5f, hx + 0.5f, topY); p.Stroke(Ak.Ink, 4.4f, false); p.Stroke(Col.Hex(0x4a525c), 2.2f, false);
                        p.Begin(); p.AddLines(hx + 0.5f, -1.5f, hx + 0.5f, -15); p.Stroke(Ak.Ink, 7.6f, false); p.Stroke(Col.Hex(0x5d6b3c), 5.2f, false);
                        p.Rect(hx + 2, hy - 16, 4.2f, 12, Col.Hex(0x23272e), Ak.Ink, 1f, 2);
                        p.Circle(hx + 4.1f, hy - 16, 1.7f, Col.Hex(0x8fd3ff));
                        p.Rect(hx - 1.3f, topY - 3, 3.6f, 5, Col.Hex(0x23272e), Ak.Ink, 0.9f, 1);
                        Hand(hx, hy);
                        break;
                    }
                    case "engineer":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 9; hy = shY - 0.5f;
                        Arm(1, o + 6.5f, shY + 9, hx, hy, sleeve);
                        p.Save(); p.Translate(hx, hy); p.Rotate(18 + Ak.Wave(t, 1.2f) * 5);
                        p.Begin(); p.AddRect(-1.8f, -19, 3.6f, 23, 1.6f); p.AddRingSeg(0, -23, 2.3f, 6.2f, -48, 228); p.Paint(Ak.SteelLight, Col.Hex(0x39424b), 1.3f);
                        p.Restore();
                        Hand(hx, hy);
                        break;
                    }
                    case "medic":
                    case "technician":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 3.4f; hy = shY + 21;
                        Arm(1, o + 4, shY + 12.5f, hx, hy, sleeve);
                        bool med = cls == "medic";
                        p.Begin(); p.AddArc(hx + 0.5f, hy + 3.6f, 4.2f, 180, 360); p.Stroke(Ak.Ink, 2f);
                        p.Rect(hx - 7.5f, hy + 3, 16, 11, med ? Col.Hex(0xf6f2ea) : Ak.Red, med ? Col.Hex(0x6d6450) : Col.Hex(0x5a120e), LW * 0.85f, 2.2f);
                        if (med) { p.Begin(); p.AddRect(hx - 0.7f, hy + 5, 2.4f, 7); p.AddRect(hx - 3, hy + 7.3f, 7, 2.4f); p.Fill(Ak.Red); }
                        else { p.Begin(); p.AddRect(hx - 7.5f, hy + 6.4f, 16, 1.6f); p.Fill(Col.Hex(0x5a120e)); p.Rect(hx - 1.4f, hy + 5.4f, 3.8f, 3.4f, Ak.SteelLight, Ak.Ink, 0.8f, 0.8f); }
                        Hand(hx, hy);
                        break;
                    }
                    case "scout":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 9; hy = shY + 9.5f;
                        Arm(1, o + 4.6f, shY + 13.5f, hx, hy, sleeve);
                        // the map. It is upside down.
                        p.Save(); p.Translate(hx + 1, hy - 7); p.Rotate(8);
                        p.Rect(-7.5f, -8, 15, 15, Ak.Paper, Col.Hex(0x7a705a), 1.2f, 1);
                        p.Begin(); p.MoveTo(-2.5f, -8); p.LineTo(-2.5f, 7); p.MoveTo(2.5f, -8); p.LineTo(2.5f, 7); p.Stroke(Ak.PaperDark, 0.9f, false);
                        p.Begin(); p.AddCurve(-5.5f, 3.5f, -2, -0.5f, 1.5f, 1.5f, 4.5f, -3.5f); p.Stroke(Col.Hex(0x7a705a), 1f);
                        p.Begin(); p.MoveTo(3, -6); p.LineTo(6, -3); p.MoveTo(6, -6); p.LineTo(3, -3); p.Stroke(Ak.Stamp, 1.4f);
                        p.Restore();
                        Hand(hx, hy);
                        break;
                    }
                    case "heavy":
                    {
                        // something with far too many barrels, carried at the hip
                        float gy = shY + 17.5f, gx0 = -o - 12, gx1 = o + 5;
                        if (expressive) Arm(-1, lex, ley, lx, ly, sleeve); else Arm(-1, -o - 4.5f, shY + 12, -o + 3, gy - 1, sleeve);
                        Arm(1, o + 4.6f, shY + 12, o - 1, gy - 1, sleeve);
                        p.Begin(); p.AddRect(gx0, gy - 2.8f, 12, 1.7f); p.AddRect(gx0, gy + 0.1f, 12, 1.7f); p.AddRect(gx0, gy + 3, 12, 1.7f); p.Paint(Col.Hex(0x39424b), Ak.Ink, 1f);
                        p.Rect(gx0 + 2.5f, gy - 4, 3, 9.6f, Ak.SteelDark, Ak.Ink, 0.9f, 0.8f);
                        p.Rect(gx0 + 10, gy - 5.6f, gx1 - gx0 - 10, 12.4f, Col.Hex(0x6d7b88), Ak.Ink, LW * 0.85f, 3);
                        p.Begin(); p.AddRect(gx0 + 13, gy - 3.4f, 9, 2.4f, 1); p.Fill(Ak.Hazard);
                        p.Begin(); p.AddCurve(gx0 + 17, gy + 6.5f, gx0 + 19, gy + 13, gx0 + 26, gy + 12); p.Stroke(Ak.Ink, 4.2f); p.Stroke(Ak.Gold, 2.2f);
                        Hand(o - 1, gy - 1); if (expressive) Hand(lx, ly); else Hand(-o + 3, gy - 1);
                        break;
                    }
                    case "hacker":
                    {
                        hx = o + 8.5f; hy = shY + 11;
                        Arm(1, o + 4.6f, shY + 14, hx, hy, sleeve);
                        // laptop, balanced on one forearm
                        p.Begin(); p.AddPoly(hx - 9, hy - 14, hx + 6.5f, hy - 14, hx + 7.5f, hy - 1.5f, hx - 8, hy - 1.5f); p.Paint(Col.Hex(0x23272e), Ak.Ink, 1.2f);
                        p.Begin(); p.AddPoly(hx - 7.4f, hy - 12.4f, hx + 5, hy - 12.4f, hx + 5.8f, hy - 3.2f, hx - 6.6f, hy - 3.2f); p.Fill(Ak.Screen);
                        p.Begin(); for (int i = 0; i < 3; i++) { p.MoveTo(hx - 5.6f, hy - 10.6f + i * 2.6f); p.LineTo(hx - 5.6f + 4 + ((i * 5) % 7), hy - 10.6f + i * 2.6f); } p.Stroke(accent, 1.1f, false);
                        p.Begin(); p.AddPoly(hx - 8, hy - 1.5f, hx + 7.5f, hy - 1.5f, hx + 9.5f, hy + 1.6f, hx - 6, hy + 1.6f); p.Paint(Col.Hex(0x4a525c), Ak.Ink, 1.1f);
                        Hand(hx + 0.5f, hy + 2);
                        if (expressive) { Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly); }
                        else { float ty = hy - 3 + Ak.Wave(t, 0.22f) * 0.8f; Arm(-1, -o - 3.6f, shY + 13, -o + 9, shY + 14.5f, sleeve); Hand(-o + 9.5f, ty + 4.5f); }
                        break;
                    }
                    case "roboticist":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 9.5f; hy = shY + 9.5f;
                        Arm(1, o + 4.6f, shY + 13.5f, hx, hy, sleeve);
                        // a robot's head. It is still switched on.
                        p.Begin(); p.AddLines(hx - 2, hy - 2, hx - 3, hy + 3.4f); p.AddLines(hx + 2.4f, hy - 2, hx + 3, hy + 2.4f); p.Stroke(Ak.Red, 1.1f);
                        p.Begin(); p.AddLines(hx + 2, hy - 13, hx + 3.6f, hy - 18); p.Stroke(Ak.Ink, 1.3f); p.Circle(hx + 3.8f, hy - 18.8f, 1.5f, accent);
                        p.Rect(hx - 6.6f, hy - 13.4f, 13.2f, 11.4f, Ak.SteelLight, Col.Hex(0x39424b), 1.3f, 2.6f);
                        p.Begin(); p.AddCircle(hx - 2.6f, hy - 8.4f, 2.1f); p.AddCircle(hx + 2.8f, hy - 8.4f, 2.1f); p.Fill(((int)(t * 2) & 1) == 0 ? Ak.Red : Col.Hex(0x5a120e));
                        p.Begin(); p.AddRect(hx - 3, hy - 5, 6, 1.4f); p.Fill(Col.Hex(0x39424b));
                        Hand(hx, hy);
                        break;
                    }
                    case "handler":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 8.5f; hy = shY + 12.5f;
                        Arm(1, o + 4.6f, shY + 12, hx, hy, sleeve);
                        // butterfly net, optimistic gauge
                        float topY = hcY - hT + 1;
                        p.Begin(); p.AddLines(hx - 0.5f, -1.5f, hx + 2.5f, topY); p.Stroke(Ak.Ink, 3.6f, false); p.Stroke(Ak.Wood, 1.8f, false);
                        p.Begin(); p.AddBlob(0.5f, hx - 4.5f, topY - 1, hx + 10, topY - 1, hx + 8.5f, topY + 9, hx + 2.6f, topY + 13.5f, hx - 2.6f, topY + 8); p.Paint(Col.White.A(0.4f), Col.Hex(0xe8eef2), 1f);
                        p.Begin(); p.MoveTo(hx - 1, topY); p.LineTo(hx + 1.6f, topY + 12); p.MoveTo(hx + 3, topY); p.LineTo(hx + 3, topY + 13); p.MoveTo(hx + 7, topY); p.LineTo(hx + 5, topY + 11); p.MoveTo(hx - 3.6f, topY + 4); p.LineTo(hx + 9, topY + 4); p.MoveTo(hx - 2, topY + 8); p.LineTo(hx + 8, topY + 8); p.Stroke(Col.White.A(0.55f), 0.7f, false);
                        p.Ellipse(hx + 2.8f, topY - 1, 7.4f, 2.4f, Col.White.A(0.15f), Ak.Ink, 1.6f);
                        Hand(hx, hy);
                        break;
                    }
                    case "survivalist":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 9; hy = shY + 1;
                        Arm(1, o + 6.5f, shY + 9.5f, hx, hy, sleeve);
                        // frying pan: cooks, and also persuades
                        p.Save(); p.Translate(hx, hy); p.Rotate(24 + Ak.Wave(t, 1.3f) * 5);
                        p.Begin(); p.AddRect(-1.5f, -9, 3, 12, 1.4f); p.Paint(Col.Hex(0x3a2a1c), Ak.Ink, 1f);
                        p.Circle(0, -15.5f, 8, Col.Hex(0x2f343c), Ak.Ink, LW * 0.85f);
                        p.Circle(0, -15.5f, 5.8f, Col.Hex(0x474e58));
                        p.Begin(); p.AddBlob(0.5f, -3.4f, -15, -1.4f, -18.6f, 2.6f, -18, 3.6f, -14.6f, 0.6f, -12.4f); p.Fill(Col.White);
                        p.Circle(0.4f, -15.6f, 1.6f, Ak.Gold);
                        p.Restore();
                        Hand(hx, hy);
                        break;
                    }
                    case "cyberop":
                    {
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        hx = o + 8.5f; hy = shY + 8.5f;
                        // the right arm is the expensive one
                        p.Limb(Ak.Steel, Col.Hex(0x23272e), limbW, LW * 0.85f, SX(1), SY, o + 4.8f, shY + 13.5f, hx, hy);
                        p.Circle(o + 4.8f, shY + 13.5f, 2.2f, accent, Col.Hex(0x23272e), 0.9f);
                        float pu = 0.8f + 0.2f * Ak.Wave(t, 0.8f);
                        p.Circle(hx + 0.6f, hy - 6.5f, 6.4f * pu, accent.A(0.3f));
                        p.Begin(); p.AddNgon(hx + 0.6f, hy - 6.5f, 3.6f, 4, t * 60); p.Paint(accent.Light(0.4f), accent.Dark(0.4f), 0.9f);
                        Hand(hx, hy);
                        break;
                    }
                    default:
                    {
                        float rx, ry, rex, rey;
                        Arm(-1, lex, ley, lx, ly, sleeve); Hand(lx, ly);
                        if (Is("happy") || Is("scared")) FreeArm(1, out rx, out ry, out rex, out rey);
                        else { rex = o + 3.4f; rey = shY + 12.5f; rx = o + 2.4f; ry = shY + 22.5f; }
                        Arm(1, rex, rey, rx, ry, sleeve); Hand(rx, ry);
                        break;
                    }
                }
                if (cls == "heavy")
                {
                    p.Begin(); p.AddSector(-sh + 0.5f, shY + 5.5f, 7, 170, 370); p.AddSector(sh - 0.5f, shY + 5.5f, 7, 170, 370);
                    p.Paint(Ak.Steel, Col.Hex(0x23272e), 1.3f);
                }
            }

            // ------------------------------------------------------------------ head

            void Head()
            {
                // head space: centre (0,0), crown at -hT, chin at +hB
                int style = Mod(k.hair, 10);
                bool topFree = !hatted;
                HairBack(style, topFree);
                // ears
                p.Begin(); p.AddCircle(-wM + 0.4f, 2, 3.2f); p.AddCircle(wM - 0.4f, 2, 3.2f); p.Paint(skin, skinLine, LW * 0.8f);
                // two-tone face: the whole head in shade, then a lit copy nudged up and left
                p.Begin(); p.AddBlob(0.5f, 0, -hT, wT * 0.74f, -hT * 0.74f, wM, 0, wJ, hB * 0.62f, 0, hB, -wJ, hB * 0.62f, -wM, 0, -wT * 0.74f, -hT * 0.74f);
                p.Paint(Col.Lerp(skin, skinD, 0.85f), skinLine, LW);
                p.Save(); p.Translate(-0.9f, -0.8f); p.Scale(0.9f);
                p.Begin(); p.AddBlob(0.5f, 0, -hT, wT * 0.74f, -hT * 0.74f, wM, 0, wJ, hB * 0.62f, 0, hB, -wJ, hB * 0.62f, -wM, 0, -wT * 0.74f, -hT * 0.74f);
                p.Fill(skin);
                p.Restore();
                p.Begin(); p.AddEllipseRot(-wM * 0.45f, -hT * 0.42f, wM * 0.26f, hT * 0.14f, -20); p.Fill(Col.White.A(0.22f));
                float my = hB * 0.52f, ey = 1.2f, dx = wM * 0.42f;
                // cheeks
                p.Begin(); p.AddEllipse(-wM * 0.62f, hB * 0.36f, 2.6f, 1.7f); p.AddEllipse(wM * 0.62f, hB * 0.36f, 2.6f, 1.7f); p.Fill(Col.Hex(0xe2483d, Is("happy") ? 0.4f : 0.22f));
                int extra = Mod(k.extra, 9);
                if (extra == 3)
                {
                    p.Begin(); p.AddBlob(0.5f, -wM * 0.96f, hB * 0.12f, -wJ * 1.02f, hB * 0.7f, 0, hB + 2.6f, wJ * 1.02f, hB * 0.7f, wM * 0.96f, hB * 0.12f, wJ * 0.62f, hB * 0.3f, 0, hB * 0.2f, -wJ * 0.62f, hB * 0.3f);
                    p.Paint(hair, hairLine, 1.1f);
                }
                if (extra == 4)
                {
                    p.Begin();
                    for (int i = 0; i < 3; i++) { p.AddCircle(-dx - 2.4f + i * 2.2f, ey + 5.2f + (i & 1) * 1.2f, 0.65f); p.AddCircle(dx - 2 + i * 2.2f, ey + 5.2f + ((i + 1) & 1) * 1.2f, 0.65f); }
                    p.Fill(skinD.Dark(0.15f));
                }
                Mouth(my);
                if (visor) Visor(ey); else Eyes(ey, dx, extra == 5);
                // nose
                p.Begin(); p.AddArc(0, ey + 3.6f, 1.5f, 10, 170); p.Stroke(skinLine.A(0.6f), 1.2f);
                Extras(extra, ey, dx, my);
                HairFront(style, topFree);
                Hat();
            }

            void HairBack(int style, bool topFree)
            {
                if (cls == "hacker")
                {
                    p.Begin(); p.AddBlob(0.5f, 0, -hT - 5, wM + 5, -hT * 0.5f, wM + 5.6f, hB * 0.5f, wM - 1, hB + 3.5f, -wM + 1, hB + 3.5f, -wM - 5.6f, hB * 0.5f, -wM - 5, -hT * 0.5f);
                    p.Paint(main, mainLine, LW);
                    p.Begin(); p.AddBlob(0.5f, 0, -hT - 2, wM + 2, -hT * 0.4f, wM + 2.4f, hB * 0.4f, wM - 2, hB + 1.5f, -wM + 2, hB + 1.5f, -wM - 2.4f, hB * 0.4f, -wM - 2, -hT * 0.4f); p.Fill(Col.Hex(0x1a1c26));
                }
                if (style == 0 || style == 7) return;
                p.Begin();
                if (topFree || style == 3 || style == 4 || style == 6)
                    p.AddBlob(0.5f, 0, -hT - 2.2f, wM + 2, -hT * 0.5f, wM + 1.5f, 1, -wM - 1.5f, 1, -wM - 2, -hT * 0.5f);
                switch (style)
                {
                    case 3:
                        p.AddBlob(0.5f, 0, -hT - 2.4f, wM + 3, -hT * 0.3f, wM + 3.6f, hB * 0.66f, wM - 2.5f, hB + 1, wM - 3.5f, 0, -wM + 3.5f, 0, -wM + 2.5f, hB + 1, -wM - 3.6f, hB * 0.66f, -wM - 3, -hT * 0.3f);
                        break;
                    case 4:
                        for (int s = -1; s <= 1; s += 2)
                            p.AddBlob(0.5f, s * (wM + 2.6f), -hT * 0.3f, s * (wM + 4.6f), hB + 3, s * (wM + 2), hB + 12.5f, s * (wM - 3.6f), hB + 10, s * (wM - 2.6f), hB - 2, s * (wM - 2), -3);
                        break;
                    case 5:
                        p.AddTaper(6.4f, 2.4f, 2.4f, wM - 1, -hT * 0.62f, wM + 8.5f, -hT * 0.5f, wM + 10.5f, hB * 0.55f);
                        break;
                    case 6:
                        if (topFree) { p.AddCircle(0, -hT * 0.35f, wM + 7); p.AddCircle(-wM - 2, -hT * 0.75f, 5.4f); p.AddCircle(wM + 2, -hT * 0.75f, 5.4f); p.AddCircle(0, -hT - 5, 6); }
                        else { p.AddCircle(-wM - 1.5f, 1, 6.5f); p.AddCircle(wM + 1.5f, 1, 6.5f); }
                        break;
                    case 8:
                        if (topFree) p.AddCircle(0, -hT - 4.6f, 5.6f);
                        break;
                }
                p.Paint(hair, hairLine, LW * 0.9f);
                if (style == 5) { p.Begin(); p.AddRectRot(wM + 3.6f, -hT * 0.58f, 2.4f, 6.4f, 8, 1); p.Fill(accent); }
            }

            void HairFront(int style, bool topFree)
            {
                float hl = -hT * 0.46f;
                p.Begin();
                switch (style)
                {
                    case 0:
                        if (topFree) { p.AddArc(-wM * 0.3f, -hT * 0.5f, 4.4f, 200, 280); p.Stroke(Col.White.A(0.7f), 1.5f); }
                        if (Mod(k.hairCol, 7) == 6 && topFree) { p.Begin(); p.AddCircle(-wM - 0.4f, -3.2f, 2.8f); p.AddCircle(wM + 0.4f, -3.2f, 2.8f); p.Paint(hair, hairLine, 1f); }
                        return;
                    case 2:
                        p.AddBlob(0.5f, -wM - 0.6f, 0, -wM * 0.92f, -hT * 0.75f, 0, -hT - 2, wM * 0.92f, -hT * 0.75f, wM + 0.8f, 1, wM * 0.8f, hl + 1, wM * 0.2f, hl - 2.8f, -wM * 0.5f, hl + 2.6f, -wM * 0.86f, hl + 3.6f);
                        break;
                    case 3:
                        p.AddBlob(0.5f, -wM - 1, 2, -wM * 0.94f, -hT * 0.75f, 0, -hT - 2, wM * 0.94f, -hT * 0.75f, wM + 1, 2, wM * 0.8f, hl + 2.4f, 0, hl + 1.8f, -wM * 0.8f, hl + 2.4f);
                        break;
                    case 4:
                        p.AddBlob(0.5f, -wM - 1, 3, -wM * 0.94f, -hT * 0.75f, 0, -hT - 2, wM * 0.94f, -hT * 0.75f, wM + 1, 3, wM * 0.7f, hl + 2.6f, 0, hl - 4.6f, -wM * 0.7f, hl + 2.6f);
                        break;
                    case 7:
                        if (!topFree) return;
                        p.AddBlob(0.5f, -3.4f, hl + 1, -3.8f, -hT - 2, -1, -hT - 8.5f, 2.6f, -hT - 6, 3.8f, -hT - 1, 3.4f, hl + 1, 0, hl + 2.6f);
                        break;
                    case 9:
                        p.AddCircle(-wM * 0.82f, -hT * 0.5f, 4.8f); p.AddCircle(-wM * 0.4f, -hT * 0.9f, 5.4f); p.AddCircle(wM * 0.14f, -hT * 0.98f, 5.8f); p.AddCircle(wM * 0.68f, -hT * 0.66f, 5.2f); p.AddCircle(wM * 0.1f, -hT * 0.62f, 4.6f); p.AddCircle(wM * 0.94f, -hT * 0.26f, 3.6f);
                        break;
                    case 5:
                    case 8:
                        p.AddBlob(0.5f, -wM - 0.5f, -1, -wM * 0.9f, -hT * 0.75f, 0, -hT - 1.6f, wM * 0.9f, -hT * 0.75f, wM + 0.5f, -1, wM * 0.76f, hl + 1, 0, hl - 3.2f, -wM * 0.76f, hl + 1);
                        break;
                    default:
                        p.AddBlob(0.5f, -wM - 0.5f, -1.5f, -wM * 0.9f, -hT * 0.75f, 0, -hT - 1.5f, wM * 0.9f, -hT * 0.75f, wM + 0.5f, -1.5f, wM * 0.74f, hl, 0, hl - 1.2f, -wM * 0.74f, hl);
                        break;
                }
                p.Paint(hair, hairLine, LW * 0.8f);
            }

            void Eyes(float ey, float dx, bool patch)
            {
                int style = Mod(k.eyes, 6);
                bool blink = t > 0 && (t % 3.7f) > 3.55f;
                float r = style == 3 ? 4.3f : style == 5 ? 2.7f : 3.3f;
                if (style == 5) dx *= 0.82f;
                Col ink = Col.Hex(0x1c1820);
                int from = patch ? 1 : -1;     // the patched (screen-left) eye is not drawn
                if (Is("happy"))
                {
                    p.Begin(); for (int s = from; s <= 1; s += 2) p.AddArc(s * dx, ey + 1.6f, 3, 205, 335); p.Stroke(ink, 1.9f);
                }
                else if (blink || Is("sleepy"))
                {
                    p.Begin(); for (int s = from; s <= 1; s += 2) p.AddArc(s * dx, ey - 1.2f, 3, 25, 155); p.Stroke(ink, 1.8f);
                }
                else if (Is("hurt"))
                {
                    p.Begin();
                    if (!patch) { p.MoveTo(-dx - 2.4f, ey - 2.4f); p.LineTo(-dx + 2.4f, ey + 2.4f); p.MoveTo(-dx + 2.4f, ey - 2.4f); p.LineTo(-dx - 2.4f, ey + 2.4f); }
                    p.AddLines(dx - 2.6f, ey - 2.4f, dx + 2.2f, ey, dx - 2.6f, ey + 2.4f);
                    p.Stroke(ink, 1.8f);
                }
                else
                {
                    bool scared = Is("scared"), angry = Is("angry");
                    if ((style == 1 || style == 4) && !scared)
                    {
                        p.Begin();
                        for (int s = from; s <= 1; s += 2)
                        {
                            if (style == 1) p.AddCircle(s * dx, ey, 1.9f);
                            else p.AddRect(s * dx - 2.6f, ey - 1, 5.2f, 2.2f, 1.1f);
                        }
                        p.Fill(ink);
                    }
                    else
                    {
                        float rr = scared ? r + 0.9f : r;
                        p.Begin(); for (int s = from; s <= 1; s += 2) p.AddEllipse(s * dx, ey, rr, rr * 1.14f); p.Paint(Col.White, skinLine, 1.1f);
                        float gl = Ak.Wave(t, 4.6f) * 0.5f, pr = scared ? rr * 0.26f : rr * 0.5f;
                        p.Begin(); for (int s = from; s <= 1; s += 2) p.AddCircle(s * dx + gl + (style == 5 ? -s * 0.5f : 0), ey + (scared ? 0 : 0.5f), pr); p.Fill(ink);
                        if (style == 3 && !scared) { p.Begin(); for (int s = from; s <= 1; s += 2) p.AddCircle(s * dx + gl - 0.9f, ey - 0.6f, 0.8f); p.Fill(Col.White); }
                        if ((style == 2 || angry) && !scared)
                        {
                            // heavy lids (slanted when cross)
                            p.Begin();
                            for (int s = from; s <= 1; s += 2)
                            {
                                float lo = angry ? ey - rr * 0.75f : ey - rr * 0.2f, li = angry ? ey - rr * 0.05f : ey - rr * 0.2f;
                                p.AddPoly(s * dx - s * rr * 1.25f, ey - rr * 1.5f, s * dx + s * rr * 1.25f, ey - rr * 1.5f, s * dx + s * rr * 1.25f, lo, s * dx - s * rr * 1.25f, li);
                            }
                            p.Fill(skin);
                            p.Begin();
                            for (int s = from; s <= 1; s += 2)
                            {
                                float lo = angry ? ey - rr * 0.75f : ey - rr * 0.2f, li = angry ? ey - rr * 0.05f : ey - rr * 0.2f;
                                p.MoveTo(s * dx + s * rr * 1.2f, lo); p.LineTo(s * dx - s * rr * 1.2f, li);
                            }
                            p.Stroke(skinLine, 1.3f);
                        }
                    }
                }
                // brows
                float by = ey - r - 2.6f, bw = style == 5 ? 2.6f : 1.7f;
                float tiltIn = Is("angry") ? 2.6f : (Is("scared") || Is("hurt")) ? -2.2f : Is("sleepy") ? -0.6f : 0f;
                float lift = Is("happy") || Is("scared") ? -1.4f : Is("angry") ? 1.6f : 0;
                Col bc = Mod(k.hair, 10) == 0 ? skinLine : hairLine;
                p.Begin();
                for (int s = from; s <= 1; s += 2) { p.MoveTo(s * (dx + 3.2f), by + lift - tiltIn * 0.5f); p.LineTo(s * (dx - 2.8f), by + lift + tiltIn * 0.5f); }
                p.Stroke(bc, bw);
            }

            void Visor(float ey)
            {
                p.Rect(-wM - 1.2f, ey - 4.4f, wM * 2 + 2.4f, 8.2f, Col.Hex(0x14161c), Col.Hex(0x05060a), 1.2f, 3.6f);
                float scan = Ak.Wave(t, 1.8f) * (wM - 4);
                Col c = accent.Light(0.25f);
                p.Begin();
                if (Is("sleepy")) { p.AddRect(-wM + 2.5f, ey - 0.3f, wM * 2 - 5, 1.1f); }
                else if (Is("angry")) { p.AddPoly(-wM + 2, ey - 2.4f, -1.5f, ey + 0.4f, -1.5f, ey + 1.8f, -wM + 2, ey - 0.2f); p.AddPoly(wM - 2, ey - 2.4f, 1.5f, ey + 0.4f, 1.5f, ey + 1.8f, wM - 2, ey - 0.2f); }
                else if (Is("hurt")) { p.AddRect(-wM + 3, ey - 0.6f, 4, 1.4f); p.AddRect(-2, ey + 0.6f, 5, 1.4f); p.AddRect(wM - 6, ey - 1.2f, 3, 1.4f); }
                else if (Is("happy")) { p.AddRingSeg(-wM * 0.42f, ey + 1.6f, 1.8f, 3.2f, 200, 340); p.AddRingSeg(wM * 0.42f, ey + 1.6f, 1.8f, 3.2f, 200, 340); }
                else if (Is("scared")) { p.AddCircle(-wM * 0.42f, ey, 2.6f); p.AddCircle(wM * 0.42f, ey, 2.6f); }
                else { p.AddRect(-wM + 2.5f, ey - 1.1f, wM * 2 - 5, 2.2f, 1.1f); }
                p.Fill(c);
                if (Is("idle") || mood.Length == 0) p.Circle(scan, ey, 1.5f, Col.White);
            }

            void Mouth(float my)
            {
                Col lip = Col.Lerp(skinLine, Col.Hex(0x7a1f2a), 0.4f), inside = Col.Hex(0x5a1622);
                if (Is("happy"))
                {
                    p.Begin(); p.MoveTo(-4.8f, my - 1.6f); p.CubicTo(-2, my - 0.6f, 2, my - 0.6f, 4.8f, my - 1.6f); p.CubicTo(3.6f, my + 4.2f, -3.6f, my + 4.2f, -4.8f, my - 1.6f); p.Close(); p.Paint(inside, lip, 1.2f);
                    p.Begin(); p.AddEllipse(0, my + 2, 2.2f, 1.1f); p.Fill(Col.Hex(0xf2708c));
                }
                else if (Is("angry"))
                {
                    p.Rect(-4.2f, my - 1.8f, 8.4f, 3.8f, Col.White, lip, 1.2f, 1.2f);
                    p.Begin(); p.MoveTo(-1.4f, my - 1.8f); p.LineTo(-1.4f, my + 2); p.MoveTo(1.4f, my - 1.8f); p.LineTo(1.4f, my + 2); p.MoveTo(-4.2f, my + 0.1f); p.LineTo(4.2f, my + 0.1f); p.Stroke(lip.A(0.7f), 0.8f, false);
                }
                else if (Is("scared"))
                {
                    p.Begin(); p.AddBlob(0.5f, -3.4f, my - 1 + Ak.Wave(t, 0.13f) * 0.3f, 0, my - 2.2f, 3.4f, my - 1, 2.6f, my + 3, 0, my + 3.8f, -2.6f, my + 3); p.Paint(inside, lip, 1.2f);
                }
                else if (Is("hurt"))
                {
                    p.Begin(); p.AddLines(-4.4f, my + 0.6f, -2.2f, my - 1, 0, my + 0.6f, 2.2f, my - 1, 4.4f, my + 0.6f); p.Stroke(lip, 1.6f);
                }
                else if (Is("sleepy"))
                {
                    p.Circle(0.6f, my + 0.4f, 1.7f, inside, lip, 1f);
                    p.Begin(); p.AddDrop(3.2f, my + 5 + Ak.Wave(t, 2f), 1.1f, 3.6f); p.Fill(Col.Hex(0xbfe9ff));
                }
                else
                {
                    switch (Mod(k.mouth, 6))
                    {
                        case 1: p.Begin(); p.MoveTo(-4, my - 0.8f); p.CubicTo(-2, my + 2, 2, my + 2, 4, my - 0.8f); p.Stroke(lip, 1.6f); break;
                        case 2: p.Begin(); p.MoveTo(-3.4f, my + 0.6f); p.CubicTo(-1, my + 1.2f, 2.4f, my + 0.8f, 4.4f, my - 2); p.Stroke(lip, 1.6f); break;
                        case 3:
                            p.Begin(); p.MoveTo(-3.8f, my - 1.2f); p.LineTo(3.8f, my - 1.2f); p.CubicTo(3, my + 3.2f, -3, my + 3.2f, -3.8f, my - 1.2f); p.Close(); p.Paint(inside, lip, 1.1f);
                            p.Begin(); p.AddRect(-2.6f, my - 1.1f, 5.2f, 1.3f); p.Fill(Col.White);
                            break;
                        case 4: p.Begin(); p.MoveTo(-3.6f, my + 1); p.CubicTo(-1.6f, my - 1, 1.6f, my - 1, 3.6f, my + 1); p.Stroke(lip, 1.6f); break;
                        case 5:
                            p.Begin(); p.MoveTo(-4, my - 1); p.CubicTo(-2, my + 1.2f, 2, my + 1.2f, 4, my - 1); p.Stroke(lip, 1.6f);
                            p.Begin(); p.AddRect(-2.1f, my - 0.2f, 2, 2.8f, 0.5f); p.AddRect(0.1f, my - 0.2f, 2, 2.8f, 0.5f); p.Paint(Col.White, lip, 0.7f);
                            break;
                        default: p.Begin(); p.MoveTo(-3, my); p.LineTo(3, my); p.Stroke(lip, 1.6f); break;
                    }
                }
            }

            void Extras(int extra, float ey, float dx, float my)
            {
                switch (extra)
                {
                    case 1:
                        p.Begin(); p.AddCircle(-dx, ey, 4.8f); p.AddCircle(dx, ey, 4.8f); p.Fill(Col.White.A(0.16f));
                        p.Begin(); p.AddCircle(-dx, ey, 4.8f); p.AddCircle(dx, ey, 4.8f); p.MoveTo(-dx + 4.8f, ey - 0.6f); p.LineTo(dx - 4.8f, ey - 0.6f); p.MoveTo(-dx - 4.8f, ey - 0.6f); p.LineTo(-wM + 0.5f, ey - 1.6f); p.MoveTo(dx + 4.8f, ey - 0.6f); p.LineTo(wM - 0.5f, ey - 1.6f);
                        p.Stroke(Col.Hex(0x1c1820), 1.3f);
                        break;
                    case 2:
                        p.Begin(); p.AddBlob(0.5f, -6, my - 2.2f, -2.8f, my - 5, 0, my - 4, 2.8f, my - 5, 6, my - 2.2f, 2.8f, my - 2, 0, my - 2.8f, -2.8f, my - 2); p.Paint(hair, hairLine, 0.9f);
                        break;
                    case 5:
                        p.Begin(); p.MoveTo(-wM + 0.6f, ey - 6); p.LineTo(wM - 1, ey - 2.5f); p.Stroke(Col.Hex(0x1c1820), 1.4f);
                        p.Begin(); p.AddBlob(0.5f, -dx - 4, ey - 3.6f, -dx + 4, ey - 3, -dx + 3.4f, ey + 3, -dx, ey + 4.6f, -dx - 3.4f, ey + 2.6f); p.Fill(Col.Hex(0x1c1820));
                        break;
                    case 6:
                        p.Begin(); p.MoveTo(dx + 1.5f, ey - 8); p.LineTo(dx + 3.4f, ey + 6.5f); p.MoveTo(dx + 0.6f, ey - 5); p.LineTo(dx + 3.8f, ey - 5.6f); p.MoveTo(dx + 1.6f, ey + 4); p.LineTo(dx + 4.8f, ey + 3.4f);
                        p.Stroke(Col.Lerp(skin, Col.Hex(0xb03a3a), 0.6f), 1.2f);
                        break;
                    case 7:
                        p.Begin(); p.AddCircle(-wM + 0.2f, 6.4f, 1.8f); p.AddCircle(wM - 0.2f, 6.4f, 1.8f); p.Paint(Ak.Gold, Col.Hex(0x7a5310), 0.8f);
                        break;
                    case 8:
                        p.Begin(); p.AddRectRot(wM * 0.5f, hB * 0.3f, 6.4f, 3, -24, 1.2f); p.Paint(Col.Hex(0xf1d6b8), Col.Hex(0x9a7a5a), 0.8f);
                        p.Begin(); p.AddRectRot(wM * 0.5f, hB * 0.3f, 2, 3, -24); p.Fill(Col.Hex(0xe0bb96));
                        break;
                }
            }

            void Dome(Col c, Col line, float extraH, float brimDrop)
            {
                p.Begin(); p.AddBlob(0.5f, -wM - 2.2f, -hT * 0.3f + brimDrop, -wM * 0.96f, -hT * 0.94f, 0, -hT - 3.6f - extraH, wM * 0.96f, -hT * 0.94f, wM + 2.2f, -hT * 0.3f + brimDrop, 0, -hT * 0.44f + brimDrop);
                p.Paint(c, line, LW * 0.9f);
            }

            void Hat()
            {
                float hl = -hT * 0.42f;
                switch (cls)
                {
                    case "soldier":
                        Dome(Col.Hex(0x5f7a3a), Col.Hex(0x232e14), 0.4f, 0);
                        p.Begin(); p.AddArc(0, -hT * 0.35f, wM * 0.94f, 205, 335); p.Stroke(Col.Hex(0x232e14, 0.5f), 1.1f);
                        p.Begin(); p.AddBlob(0.5f, -wM * 0.5f, -hT * 0.9f, -wM * 0.2f, -hT * 1.05f, -wM * 0.16f, -hT * 0.8f); p.AddBlob(0.5f, wM * 0.3f, -hT * 0.76f, wM * 0.62f, -hT * 0.82f, wM * 0.5f, -hT * 0.6f); p.Fill(Col.Hex(0x4c6430));
                        p.Begin(); p.AddLines(-wM + 0.4f, -hT * 0.2f, -wM * 0.7f, hB * 0.72f); p.AddLines(wM - 0.4f, -hT * 0.2f, wM * 0.7f, hB * 0.72f); p.Stroke(Col.Hex(0x232e14), 1.1f);
                        break;
                    case "engineer":
                        Dome(Ak.Hazard, Col.Hex(0x6b5208), 0.6f, 0);
                        p.Rect(-1.9f, -hT - 5.4f, 3.8f, hT * 0.56f + 5, Col.Hex(0xffd84a), Col.Hex(0x6b5208), 1f, 1.6f);
                        p.Rect(-wM - 3.6f, hl - 1.2f, wM * 2 + 7.2f, 3.2f, Ak.Hazard, Col.Hex(0x6b5208), 1.2f, 1.6f);
                        break;
                    case "medic":
                        p.Rect(-7.4f, -hT - 4, 14.8f, hT * 0.56f + 3, Col.White, Col.Hex(0x6d7f8a), 1.3f, 2.6f);
                        p.Begin(); p.AddRect(-1.1f, -hT - 2.6f, 2.2f, 6); p.AddRect(-3, -hT - 0.7f, 6, 2.2f); p.Fill(Ak.Red);
                        break;
                    case "scout":
                        p.Ellipse(0, hl, wM + 7, 3.2f, Col.Hex(0xb3925a), Col.Hex(0x4a3a1c), LW * 0.85f);
                        p.Begin(); p.AddRoundPoly(3, -wM * 0.76f, hl, -wM * 0.62f, -hT - 5.6f, wM * 0.62f, -hT - 5.6f, wM * 0.76f, hl); p.Paint(Col.Hex(0xc9aa6a), Col.Hex(0x4a3a1c), LW * 0.85f);
                        p.Begin(); p.AddRect(-wM * 0.74f, hl - 3.8f, wM * 1.48f, 2.8f); p.Fill(accent);
                        break;
                    case "sniper":
                        Dome(Col.Hex(0x3f5a3a), Col.Hex(0x1a2618), 0.6f, 0);
                        p.Rect(-wM - 1.6f, hl - 2.4f, wM * 2 + 3.2f, 4, Col.Hex(0x4f6c44), Col.Hex(0x1a2618), 1.1f, 1.8f);
                        p.Begin(); p.AddEllipseRot(-wM * 0.7f, -hT - 2.6f, 1.8f, 4.6f, -32); p.AddEllipseRot(-wM * 0.1f, -hT - 5.6f, 1.8f, 4.6f, 6); p.AddEllipseRot(wM * 0.56f, -hT - 3.6f, 1.8f, 4.6f, 36); p.Paint(Col.Hex(0x7a9a3a), Col.Hex(0x26331c), 0.9f);
                        break;
                    case "heavy":
                        p.Begin(); p.AddBlob(0.5f, -wM - 3, 4, -wM - 2.6f, -hT * 0.6f, 0, -hT - 4.4f, wM + 2.6f, -hT * 0.6f, wM + 3, 4, wM - 1.6f, 3, wM * 0.8f, hl, 0, hl - 1.4f, -wM * 0.8f, hl, -wM + 1.6f, 3);
                        p.Paint(Ak.Steel, Col.Hex(0x23272e), LW * 0.9f);
                        p.Begin(); p.AddPoly(-2.6f, -hT - 4, 2.6f, -hT - 4, 2.2f, hl - 1.6f, -2.2f, hl - 1.6f); p.Fill(Ak.Hazard);
                        break;
                    case "technician":
                        Dome(accent, accent.Dark(0.6f), 0, 0);
                        p.Begin(); p.AddBlob(0.5f, -wM * 0.96f, hl - 0.6f, 0, hl - 2.4f, wM * 0.96f, hl - 0.6f, wM * 0.6f, hl + 2.6f, 0, hl + 3.6f, -wM * 0.6f, hl + 2.6f); p.Paint(accent.Dark(0.25f), accent.Dark(0.6f), 1.1f);
                        p.Circle(0, -hT - 3.4f, 1.5f, accent.Dark(0.3f));
                        break;
                    case "hacker":
                        // headphones over the hood
                        p.Begin(); p.AddArc(0, -1, wM + 3.4f, 198, 342); p.Stroke(Col.Hex(0x0d0e14), 4f); p.Stroke(Col.Hex(0x4a525c), 2f);
                        p.Begin(); p.AddRect(-wM - 5, -4.6f, 5.6f, 10.5f, 2.4f); p.AddRect(wM - 0.6f, -4.6f, 5.6f, 10.5f, 2.4f); p.Paint(Col.Hex(0x23272e), Col.Hex(0x0d0e14), 1.2f);
                        p.Begin(); p.AddRect(-wM - 4.4f, -1.4f, 1.6f, 4, 0.8f); p.AddRect(wM + 2.8f, -1.4f, 1.6f, 4, 0.8f); p.Fill(accent);
                        break;
                    case "geneticist":
                        p.Rect(-wM - 0.4f, -hT * 0.64f - 1.5f, wM * 2 + 0.8f, 3, Col.Hex(0x23272e));
                        p.Begin(); p.AddCircle(-4.7f, -hT * 0.64f, 4.2f); p.AddCircle(4.7f, -hT * 0.64f, 4.2f); p.Paint(Col.Hex(0x9be564, 0.85f), Col.Hex(0x39424b), 1.4f);
                        p.Begin(); p.AddArc(-5.2f, -hT * 0.64f - 0.4f, 2.4f, 190, 270); p.AddArc(4.2f, -hT * 0.64f - 0.4f, 2.4f, 190, 270); p.Stroke(Col.White.A(0.8f), 1f);
                        break;
                    case "roboticist":
                        // welding mask, flipped up
                        p.Begin(); p.AddRoundPoly(3, -wM * 0.9f, hl + 1, wM * 0.9f, hl + 1, wM * 0.78f, -hT - 7, -wM * 0.78f, -hT - 7); p.Paint(Col.Hex(0x4a525c), Col.Hex(0x16181e), LW * 0.9f);
                        p.Rect(-5.4f, -hT - 3.4f, 10.8f, 4.6f, Col.Hex(0x10261f), Col.Hex(0x16181e), 1f, 1);
                        p.Begin(); p.AddRect(-4.4f, -hT - 2.6f, 3.4f, 1.2f); p.Fill(Ak.Glow.A(0.7f));
                        p.Begin(); p.AddCircle(-wM * 0.9f, hl + 0.4f, 1.7f); p.AddCircle(wM * 0.9f, hl + 0.4f, 1.7f); p.Paint(Ak.SteelLight, Col.Hex(0x16181e), 0.8f);
                        break;
                    case "survivalist":
                        Dome(Col.Hex(0x6b4a2c), Col.Hex(0x2a1c0e), 0, 0);
                        p.Begin(); p.AddRect(-wM - 3.4f, -hT * 0.3f, 5.4f, hB * 0.6f + hT * 0.3f, 2.6f); p.AddRect(wM - 2, -hT * 0.3f, 5.4f, hB * 0.6f + hT * 0.3f, 2.6f); p.Paint(Col.Hex(0x6b4a2c), Col.Hex(0x2a1c0e), 1.2f);
                        p.Begin(); for (int i = -3; i <= 3; i++) p.AddCircle(i * (wM + 1) / 3.2f, hl - 1.4f - (3 - Math.Abs(i)) * 0.5f, 3); p.Paint(Ak.Bone, Col.Hex(0x7a6a4a), 1f);
                        break;
                }
            }

            // ------------------------------------------------------------------ mood effects

            void Fx()
            {
                float hx = wM + 5, hy = hcY - hT * 0.6f;
                if (Is("angry"))
                {
                    float pu = 1f + 0.12f * Ak.Wave(t, 0.5f);
                    p.Save(); p.Translate(hx + 1, hy - 3); p.Scale(pu);
                    p.Begin();
                    p.AddArc(-2.6f, -2.6f, 2, 0, 90); p.AddArc(2.6f, -2.6f, 2, 90, 180); p.AddArc(2.6f, 2.6f, 2, 180, 270); p.AddArc(-2.6f, 2.6f, 2, 270, 360);
                    p.Stroke(Ak.Red, 1.7f);
                    p.Restore();
                }
                else if (Is("scared"))
                {
                    float f = (t * 0.9f) % 1f;
                    p.Begin(); p.AddDrop(-hx - 0.5f, hy + 4 + f * 4, 1.6f, 4.6f); p.AddDrop(hx + 1.5f, hy + 9 + f * 3, 1.3f, 3.8f); p.AddDrop(-hx + 2.5f, hy - 5 + f * 2, 1.1f, 3.2f);
                    p.Paint(Col.Hex(0xbfe9ff), Col.Hex(0x4f86a8), 0.8f);
                }
                else if (Is("hurt"))
                {
                    float rot = t * 140;
                    p.Begin();
                    for (int i = 0; i < 3; i++) { float a = rot + i * 120; p.AddStar(Ak.Cos(a) * (wM + 1), hcY - hT - 4.5f + Ak.Sin(a) * 2.6f, 2.9f, 1.25f, 5, a); }
                    p.Paint(Ak.Gold, Col.Hex(0x7a5310), 0.8f);
                }
                else if (Is("sleepy"))
                {
                    float f = Ak.Wave(t, 2.4f) * 1.2f;
                    p.Begin();
                    Zed(hx - 1, hy - 5 - f, 2.6f); Zed(hx + 4.5f, hy - 11 - f * 1.4f, 3.4f);
                    p.Stroke(Col.Hex(0xcfe3ff), 1.5f);
                }
                else if (Is("happy"))
                {
                    float pu = 0.8f + 0.25f * Ak.Wave(t, 0.6f);
                    p.Begin(); p.AddSparkle(-hx - 2, hy - 5, 3.2f * pu); p.AddSparkle(hx + 2, hy + 6, 2.2f * pu); p.Fill(Ak.Gold);
                }
            }

            void Zed(float x, float y, float s)
            {
                p.MoveTo(x - s, y - s); p.LineTo(x + s, y - s); p.LineTo(x - s, y + s); p.LineTo(x + s, y + s);
            }
        }
    }
}
