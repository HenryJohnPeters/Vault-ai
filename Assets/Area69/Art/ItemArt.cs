using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  Equipment, supplies and catalysts. Each picture is authored in a 100 x 100 box with
    //  the same chunky outline as everything else, and sits on a disc in its rarity colour
    //  (rarer = a busier disc). Unknown ids fall back on the slot / kind, stencilled on a box.
    // =====================================================================================

    public static partial class ItemArt
    {
        static readonly Col[] Rarity = { Col.Hex(0xb0bec5), Col.Hex(0x69f0ae), Col.Hex(0x40c4ff), Col.Hex(0xe040fb), Col.Hex(0xffd740) };

        internal static void DrawImpl(Painter p, float w, float h, string defId, int rarity)
        {
            if (p == null || !(w > 0) || !(h > 0) || !Ak.Finite(w) || !Ak.Finite(h)) return;
            float s = Math.Min(w, h) / 100f;
            p.Save(); p.Translate((w - 100 * s) * 0.5f, (h - 100 * s) * 0.5f); p.Scale(s);
            var it = new It(p);
            it.Backdrop(rarity < 0 ? 0 : rarity > 4 ? 4 : rarity);
            it.Draw(defId ?? "");
            p.Restore();
        }

        sealed class It
        {
            const float LW = 3f;
            readonly Painter p;
            static readonly Col Ink = Col.Hex(0x12161c), Dk = Col.Hex(0x2a323b), Dk2 = Col.Hex(0x39424b), Wh = Col.Hex(0xf3f5f2), Glass = Col.Hex(0xcfeeff, 0.6f),
                Cyan = Col.Hex(0x7de8ff), Violet = Col.Hex(0x8a5fe0), Copper = Col.Hex(0xb9783a), Card = Col.Hex(0xc8a468);
            public It(Painter painter) { p = painter; }

            static Col Ol(Col k) { return Col.Lerp(new Col(k.r, k.g, k.b, 1), Ink, 0.7f); }
            void P(Col k) { p.Paint(k, Ol(k), LW); }
            void P(Col k, float lw) { p.Paint(k, Ol(k), lw); }
            void B() { p.Begin(); }
            void L(params float[] xy) { p.AddLines(xy); }
            /// <summary>Outlined rod: dark stroke underneath, colour on top.</summary>
            void Rod(Col k, float width, params float[] xy) { B(); p.AddLines(xy); p.Stroke(Ol(k), width + LW * 1.6f); p.Stroke(k, width); }
            void Curve(Col k, float width, params float[] xy) { B(); p.AddCurve(xy); p.Stroke(Ol(k), width + LW * 1.6f); p.Stroke(k, width); }
            void Shine(float x, float y, float w, float h) { p.Rect(x, y, w, h, Col.White.A(0.55f), Math.Min(w, h) * 0.5f); }
            void Trefoil(float x, float y, float r, Col k) { B(); p.AddRingSeg(x, y, r * 0.3f, r, 60, 120); p.AddRingSeg(x, y, r * 0.3f, r, 180, 240); p.AddRingSeg(x, y, r * 0.3f, r, 300, 360); p.AddCircle(x, y, r * 0.17f); p.Fill(k); }

            public void Backdrop(int rarity)
            {
                Col rc = Rarity[rarity];
                if (rarity >= 4) { B(); for (int i = 0; i < 12; i++) p.AddSector(50, 52, 49, i * 30 - 6, i * 30 + 6); p.Fill(rc.A(0.2f)); }
                p.Circle(50, 52, 43, rc.A(0.15f));
                B(); p.AddCircle(50, 52, 43); p.Stroke(rc.A(0.5f), 1.8f);
                if (rarity >= 2) { B(); p.AddArc(50, 52, 38.5f, 200, 250); p.AddArc(50, 52, 38.5f, 20, 70); p.Stroke(rc.A(0.5f), 1.6f); }
                if (rarity >= 3) { B(); p.AddSparkle(10, 14, 6); p.AddSparkle(91, 86, 5); p.AddSparkle(90, 16, 3.6f); p.AddSparkle(9, 88, 3.6f); p.Fill(rc); }
                p.Ellipse(50, 91, 27, 4, Col.Black.A(0.2f));
            }

            public void Draw(string id)
            {
                switch (id)
                {
                    case "w_bat": Bat(); break;
                    case "w_stapler": Stapler(); break;
                    case "w_pistol": Pistol(); break;
                    case "w_nailgun": NailGun(); break;
                    case "w_rifle": Rifle(); break;
                    case "w_mortar": Mortar(); break;
                    case "w_tesla": Tesla(); break;
                    case "w_cutter": Cutter(); break;
                    case "w_laser": Laser(); break;
                    case "w_ray": Ray(); break;
                    case "a_hivis": HiVis(); break;
                    case "a_cardigan": Cardigan(); break;
                    case "a_riot": Riot(); break;
                    case "a_hazmat": Hazmat(); break;
                    case "a_weave": Weave(); break;
                    case "a_power": Power(); break;
                    case "g_thermos": Thermos(); break;
                    case "g_clipboard": Clipboard(); break;
                    case "g_torch": Torch(); break;
                    case "g_medkit": Medkit(); break;
                    case "g_geiger": Geiger(); break;
                    case "g_pants": Pants(); break;
                    case "g_multitool": Multitool(); break;
                    case "g_binoc": Binoc(); break;
                    case "g_phrasebook": Phrasebook(); break;
                    case "g_jammer": Jammer(); break;
                    case "c_eye": Eye(); break;
                    case "c_arm": Arm(); break;
                    case "c_legs": Legs(); break;
                    case "c_brain": Brain(); break;
                    case "c_heart": Heart(); break;
                    case "x_collar": Collar(); break;
                    case "x_helmet": Helmet(); break;
                    case "x_spikes": Spikes(); break;
                    case "x_snack": Snack(); break;
                    case "x_goggles": Goggles(); break;
                    case "x_booster": Booster(); break;
                    case "x_bowtie": BowTie(); break;
                    case "x_crown": Crown(); break;
                    case "net": Net(); break;
                    case "repairkit": RepairKit(); break;
                    case "manual": Manual(); break;
                    case "treat": Treat(); break;
                    case "limbs": Limbs(); break;
                    case "eyedrops": EyeDrops(); break;
                    case "sludge": Sludge(); break;
                    case "protein": Protein(); break;
                    case "pigeon": Pigeon(); break;
                    case "moist": Moist(); break;
                    case "brainjuice": BrainJuice(); break;
                    case "fungus": Fungus(); break;
                    case "cyberkit": CyberKit(); break;
                    case "paperwork": Paperwork(); break;
                    case "voidshard": VoidShard(); break;
                    case "goo": Goo(); break;
                    case "stabiliser": Stabiliser(); break;
                    default: Fallback(id); break;
                }
            }

            // ------------------------------------------------------------- fallbacks

            void Fallback(string id)
            {
                string slot = null, kind = null;
                var def = ItemData.Get(id);
                if (def != null) slot = def.slot;
                else if (id == "weapon" || id == "armour" || id == "gadget" || id == "cyber" || id == "gear") slot = id;
                if (slot == null)
                {
                    CatalystDef cat = null;
                    if (id.Length > 0) { try { cat = GeneData.Catalyst(id); } catch (Exception) { cat = null; } }
                    if (cat != null) kind = cat.kind;
                    else if (id == "biological" || id == "radioactive" || id == "environmental" || id == "cybernetic" || id == "admin" || id == "rare" || id == "serum") kind = id;
                }
                if (kind != null) { Flask(kind); return; }
                // a box, stencilled with what is supposedly inside
                B(); p.AddRoundPoly(3, 16, 36, 84, 36, 80, 88, 20, 88); P(Card);
                B(); p.AddPoly(16, 36, 28, 22, 50, 30, 50, 36); p.AddPoly(84, 36, 72, 22, 50, 30, 50, 36); P(Card.Light(0.16f));
                p.Rect(44, 36, 12, 16, Ak.Paper.A(0.9f));
                bool known = slot != null && IconArt.HasImpl(slot);
                p.Save(); p.Translate(34, 50);
                if (known) IconArt.DrawImpl(p, 32, 32, slot, Ol(Card));
                else if (ItemData.Supply(id) != null) { B(); p.AddStar(16, 16, 13, 5.6f, 5); p.Fill(Ol(Card)); }
                else { p.D("M9 10 q7 -9 14 0 q3 7 -7 11 l0 4"); p.Stroke(Ol(Card), 4.4f); p.Circle(16, 31, 2.6f, Ol(Card)); }
                p.Restore();
            }

            void Flask(string kind)
            {
                Col liquid = kind == "radioactive" ? Col.Hex(0xb8f23a) : kind == "biological" ? Col.Hex(0xe86fa8) : kind == "environmental" ? Col.Hex(0x69c24a)
                    : kind == "cybernetic" ? Cyan : kind == "admin" ? Ak.Paper : kind == "serum" ? Col.Hex(0x4fc3f7) : Violet;
                B(); p.AddRoundPoly(5, 42, 14, 58, 14, 58, 36, 80, 78, 74, 88, 26, 88, 20, 78, 42, 36); P(Glass);
                B(); p.AddPoly(34, 56, 66, 56, 76, 78, 72, 84, 28, 84, 24, 78); p.Fill(liquid);
                p.Rect(38, 10, 24, 7, Card, Ol(Card), 2.4f, 3);
                Shine(45, 20, 4, 14);
                p.Save(); p.Translate(38, 58);
                if (IconArt.HasImpl(kind)) IconArt.DrawImpl(p, 24, 24, kind, Ol(liquid));
                p.Restore();
            }

            // ------------------------------------------------------------- weapons

            void Bat()
            {
                Col w = Col.Hex(0xd9b77a);
                p.Save(); p.Translate(50, 52); p.Rotate(38);
                p.Rect(-4.5f, -44, 9, 36, Col.Hex(0x7a2a2a), Ink, LW, 3.5f);
                B(); for (int i = 0; i < 5; i++) p.AddRect(-4.5f, -39 + i * 6, 9, 1.8f); p.Fill(Col.Black.A(0.3f));
                B(); p.AddRoundPoly(5, -9, -12, 9, -12, 11.5f, 42, -11.5f, 42); P(w);
                B(); L(0, -6, 0, 38); p.Stroke(Ol(w).A(0.35f), 1.8f);
                p.Circle(2, 24, 5.4f, Ak.Red.A(0.6f));
                B(); p.AddRectRot(-1, 6, 24, 6, -18, 1.5f); p.Paint(Ak.Paper, Ol(Ak.Paper), 2f);
                p.Restore();
            }

            void Stapler()
            {
                B(); p.AddRoundPoly(3, 12, 70, 88, 70, 88, 80, 12, 80); P(Dk2);
                p.Rect(58, 64, 26, 6, Ak.SteelLight, Ol(Ak.Steel), 2f, 1);
                B(); p.AddRoundPoly(6, 12, 50, 76, 34, 90, 42, 88, 58, 12, 68); P(Ak.Red);
                Shine(24, 50, 34, 4);
                p.Circle(20, 64, 4.4f, Ak.SteelLight, Ink, 2f);
                // it has opinions and it is firing them
                B(); L(62, 20, 60, 12, 70, 10, 72, 18); L(80, 28, 82, 20, 91, 23, 89, 31); L(46, 24, 46, 17, 54, 17, 54, 24); p.Stroke(Ink, 5f); p.Stroke(Ak.SteelLight, 2.4f);
            }

            void Pistol()
            {
                Col fr = Col.Hex(0x4a545e), sl = Col.Hex(0x7d8b98);
                B(); p.AddArc(56, 56, 9, 0, 180); p.Stroke(Ink, 6f); p.Stroke(fr, 2.6f);
                B(); p.AddRoundPoly(3, 20, 46, 64, 46, 62, 56, 46, 58, 54, 84, 30, 88, 22, 58); P(fr);
                B(); p.AddRoundPoly(2.5f, 12, 30, 86, 30, 86, 47, 12, 47); P(sl);
                B(); p.AddRoundPoly(2, 31, 62, 44, 61, 49, 80, 35, 83); p.Fill(Ak.Wood);
                p.Rect(86, 34, 4, 9, Ink);
                B(); for (int i = 0; i < 5; i++) { p.MoveTo(17 + i * 4, 34); p.LineTo(19 + i * 4, 44); } p.Stroke(Ol(sl).A(0.6f), 1.8f);
                Shine(40, 33, 34, 3.4f);
                // the rattle
                p.Circle(76, 66, 3.4f, Ak.SteelLight, Ink, 1.8f);
                B(); p.AddArc(76, 66, 8, -40, 40); p.AddArc(76, 66, 8, 140, 220); p.Stroke(Wh.A(0.7f), 1.6f);
            }

            void NailGun()
            {
                B(); p.AddRoundPoly(3, 22, 50, 40, 50, 46, 86, 28, 88); P(Dk);
                B(); p.AddRoundPoly(2.5f, 56, 50, 70, 50, 60, 84, 46, 84); P(Ak.Steel);
                p.Rect(76, 37, 10, 9, Ak.SteelLight, Ink, 2.4f, 1);
                B(); p.AddPoly(86, 39.6f, 96, 41.5f, 86, 43.4f); p.Paint(Ak.SteelLight, Ink, 1.6f);
                B(); p.AddRoundPoly(5, 12, 26, 70, 26, 78, 35, 78, 51, 12, 51); P(Ak.Hazard);
                p.Rect(20, 32, 32, 4.4f, Ak.HazardDark, 2.2f);
                p.Rect(42, 53, 4.4f, 9, Ak.Red, Ink, 1.6f, 1.5f);
                B(); for (int i = 0; i < 4; i++) { p.MoveTo(50 + i * 3.4f, 60 + i * 1.2f); p.LineTo(47.4f + i * 3.4f, 70 + i * 1.2f); } p.Stroke(Ol(Ak.Steel).A(0.6f), 1.6f);
            }

            void Rifle()
            {
                p.Save(); p.Translate(50, 50); p.Rotate(-20);
                B(); p.AddRoundPoly(3, -47, -3, -22, -7, -22, 7, -45, 15); P(Ak.Wood);
                p.Rect(16, -5.5f, 30, 5, Col.Hex(0x23282f), Ink, 2.2f, 1);
                p.Rect(42, -8, 6, 10, Col.Hex(0x23282f), Ink, 2.2f, 1.5f);
                B(); p.AddRoundPoly(2, -6, 6, 5, 6, 10, 26, -1, 28); P(Col.Hex(0x23282f));
                B(); p.AddRoundPoly(2, -19, 6, -10, 6, -12, 21, -21, 21); P(Dk);
                B(); p.AddRoundPoly(2.5f, -23, -9, 17, -9, 17, 7, -23, 7); P(Dk2);
                p.Rect(15, -8, 17, 10, Ak.WoodDark, Ink, 2.2f, 2);
                p.Rect(-12, -14, 12, 5, Dk, Ink, 2f, 1.5f);
                Shine(-18, -6, 26, 2.6f);
                p.Restore();
                // one careful owner
                B(); L(36, 60, 30, 72); p.Stroke(Ink, 1.6f);
                B(); p.AddRectRot(28, 79, 15, 11, -14, 2); p.Paint(Ak.Paper, Ol(Ak.Paper), 2f);
                B(); p.AddRectRot(28, 78, 9, 1.6f, -14); p.AddRectRot(28.6f, 81.4f, 7, 1.6f, -14); p.Fill(Ak.Stamp);
            }

            void Mortar()
            {
                Rod(Ak.SteelDark, 3, 52, 50, 74, 88); Rod(Ak.SteelDark, 3, 52, 50, 46, 88);
                p.Rect(10, 81, 32, 8, Ak.SteelDark, Ink, LW, 2.5f);
                p.Save(); p.Translate(27, 82); p.Rotate(36);
                p.Rect(-9, -64, 18, 66, Col.Hex(0x5f7a3a), Ink, LW, 3);
                p.Rect(-11.5f, -67, 23, 7, Col.Hex(0x6f8a4a), Ink, LW, 2.5f);
                p.Rect(-9, -30, 18, 5, Ak.Hazard);
                p.Restore();
                // King Edward, outbound
                B(); L(70, 26, 76, 20); L(64, 20, 70, 14); L(74, 32, 80, 27); p.Stroke(Wh.A(0.8f), 2f);
                B(); p.AddBlob(0.5f, 74, 14, 82, 6, 92, 8, 95, 17, 88, 25, 78, 23); P(Col.Hex(0xc8a45a), 2.6f);
                B(); p.AddCircle(82, 13, 1.3f); p.AddCircle(88, 18, 1.3f); p.AddCircle(89, 11, 1); p.Fill(Col.Hex(0x6a4a1c));
            }

            void Tesla()
            {
                B(); p.AddArc(24, 60, 15, 95, 265); p.Stroke(Ink, 9f); p.Stroke(Dk2, 4.4f);
                B(); p.AddPoly(70, 52, 88, 40, 92, 47, 74, 64); P(Ak.SteelLight);
                p.Rect(44, 22, 8, 16, Copper, Ink, 2.2f);
                B(); for (int i = 0; i < 4; i++) { p.MoveTo(44, 25 + i * 3.4f); p.LineTo(52, 26.6f + i * 3.4f); } p.Stroke(Ol(Copper), 1.2f);
                B(); p.AddRoundPoly(12, 24, 86, 22, 52, 34, 36, 62, 36, 74, 52, 72, 86); P(Ak.SteelLight);
                Shine(30, 48, 5, 28);
                p.Rect(19, 83, 58, 8, Dk2, Ink, LW, 3.5f);
                p.Circle(56, 87, 2.2f, Ak.Red);
                p.Circle(48, 16, 8, Ak.SteelLight, Ink, LW); p.Circle(45.6f, 13.6f, 2.4f, Col.White.A(0.8f));
                B(); L(56, 14, 64, 6, 68, 14, 78, 8); L(40, 12, 32, 6, 28, 13, 18, 10); L(56, 20, 66, 24, 72, 20); p.Stroke(Col.Hex(0x1c3a6a), 4.4f); p.Stroke(Cyan, 2f);
            }

            void Cutter()
            {
                p.Save(); p.Translate(32, 68); p.Rotate(-40);
                B(); p.AddPoly(32, -6, 74, 0, 32, 6); p.Fill(Cyan.A(0.45f));
                B(); p.AddPoly(32, -3.4f, 66, 0, 32, 3.4f); p.Fill(Col.White);
                B(); p.AddRoundPoly(3, -9, 8, 5, 8, 3, 30, -11, 30); P(Dk);
                B(); p.AddPoly(22, -5.4f, 33, -3.4f, 33, 3.4f, 22, 5.4f); P(Ak.SteelLight);
                B(); p.AddRoundPoly(4, -12, -9, 23, -9, 23, 9, -12, 9); P(Col.Hex(0xe07b2e));
                p.Rect(-6, -5, 16, 3.4f, Col.White.A(0.5f), 1.7f);
                p.Circle(14, 2, 3, Cyan, Ink, 1.6f);
                p.Restore();
                p.Circle(84, 24, 9, Cyan.A(0.3f));
                B(); p.AddSparkle(84, 24, 7); p.Fill(Col.White);
            }

            void Laser()
            {
                Col k = Col.Hex(0x7a5fc0);
                p.Save(); p.Translate(50, 50); p.Rotate(-16);
                B(); p.AddTaper(10, 6, 0, -22, 8, -27, 22, -22, 32); P(Col.Hex(0x5a3f9a));
                B(); p.AddPoly(-36, -8, -26, -24, -14, -10); P(Col.Hex(0x5a3f9a));
                B(); p.AddBlob(0.5f, -46, 2, -32, -11, -6, -13, 20, -9, 44, -3.4f, 44, 3.4f, 18, 9, -8, 13, -32, 15); P(k);
                B(); p.AddCircle(-15, 0, 5.6f); p.AddCircle(0, -1, 4.4f); p.AddCircle(12, -1, 3.2f); p.Paint(Ak.Glow, Ol(k), 1.8f);
                B(); p.AddCurve(-36, -4, -20, -9, 0, -9, 22, -5); p.Stroke(Col.White.A(0.45f), 2f);
                p.Circle(46, 0, 8, Ak.Glow.A(0.35f)); p.Circle(46, 0, 4.4f, Ak.Glow, Ol(k), 1.8f);
                p.Restore();
            }

            void Ray()
            {
                p.Save(); p.Translate(46, 46); p.Rotate(-12);
                B(); p.AddPoly(-34, -13, -46, -30, -18, -14); P(Ak.Red);
                B(); p.AddRoundPoly(4, -27, 13, -8, 13, -12, 42, -31, 42); P(Col.Hex(0x8a2a2a));
                p.Rect(10, -4.5f, 30, 9, Ak.Steel, Ink, LW, 2);
                B(); p.AddRoundPoly(9, -36, -15, 12, -15, 12, 15, -36, 15); P(Ak.SteelLight);
                Shine(-29, -10, 30, 4.4f);
                for (int i = 0; i < 3; i++) p.Ellipse(19 + i * 8, 0, 3.2f, 11.5f - i * 2.6f, i == 1 ? Ak.SteelLight : Ak.Red, Ink, 2.2f);
                p.Circle(-12, 1, 5.6f, Ak.Glow, Ink, 2.2f);
                p.Circle(45, 0, 10, Ak.Red.A(0.3f)); p.Circle(45, 0, 6.4f, Ak.Red, Ink, 2.4f); p.Circle(43, -2, 1.8f, Col.White.A(0.85f));
                p.Restore();
            }

            // ------------------------------------------------------------- armour

            void HiVis()
            {
                Col v = Col.Hex(0xd8f23a);
                B(); p.AddRoundPoly(3, 30, 14, 40, 14, 50, 28, 60, 14, 70, 14, 84, 30, 76, 37, 76, 88, 24, 88, 24, 37, 16, 30); P(v);
                B(); p.AddRect(25.5f, 54, 49, 7); p.AddRect(25.5f, 70, 49, 7); p.AddPoly(31, 16, 38, 16, 37, 87, 30, 87); p.AddPoly(62, 16, 69, 16, 70, 87, 63, 87); p.Fill(Ak.SteelLight);
                B(); L(50, 29, 50, 87); p.Stroke(Ol(v).A(0.6f), 1.8f);
                p.Rect(54, 40, 9, 6, Wh, Ol(v), 1.4f, 1);
            }

            void Cardigan()
            {
                Col k = Col.Hex(0x8a3a4a);
                B(); p.AddRoundPoly(5, 30, 16, 42, 14, 50, 30, 58, 14, 70, 16, 92, 46, 81, 56, 72, 46, 72, 88, 28, 88, 28, 46, 19, 56, 8, 46); P(k);
                B(); for (int j = 0; j < 4; j++) for (int i = 0; i < 2; i++) { float x = i == 0 ? 36 : 60, y = 44 + j * 10; L(x - 4, y, x, y + 4, x + 4, y); } p.Stroke(k.Light(0.3f), 1.6f);
                p.Rect(28, 80, 44, 8, k.Dark(0.2f));
                B(); L(50, 30, 50, 88); p.Stroke(Ol(k), 1.8f);
                B(); for (int i = 0; i < 3; i++) p.AddCircle(53.6f, 42 + i * 14, 2.4f); p.Paint(Ak.Gold, Ol(Ak.Gold), 1.4f);
                // steel wool elbow
                B(); p.AddEllipseRot(15, 48, 5.4f, 4.4f, -40); p.Paint(Ak.Steel, Ol(Ak.Steel), 1.6f);
                B(); p.AddArc(15, 48, 2.4f, 0, 300); p.Stroke(Ak.SteelLight, 1f);
            }

            void Riot()
            {
                B(); p.AddEllipse(19, 68, 11, 7); p.AddEllipse(81, 68, 11, 7); P(Dk);
                B(); p.AddRoundPoly(5, 24, 62, 76, 62, 72, 92, 28, 92); P(Dk2);
                B(); L(50, 64, 50, 90); L(30, 76, 70, 76); p.Stroke(Ink.A(0.5f), 1.8f);
                B(); p.AddSector(50, 36, 24, 180, 360); p.AddRect(26, 34, 48, 10, 2); P(Dk);
                B(); p.AddRoundPoly(5, 30, 38, 70, 38, 66, 60, 34, 60); p.Paint(Col.Hex(0xbfe9ff, 0.6f), Ink, 2.4f);
                B(); p.AddPoly(36, 40, 44, 40, 38, 56, 35, 56); p.Fill(Col.White.A(0.5f));
                // the goose was here
                B(); L(60, 16, 66, 24); L(64, 14, 70, 22); L(56, 19, 61, 26); p.Stroke(Ak.SteelLight.A(0.8f), 1.4f);
            }

            void Hazmat()
            {
                Col y = Col.Hex(0xf2d21d);
                B(); p.AddRoundPoly(7, 12, 66, 88, 66, 92, 94, 8, 94); P(y);
                B(); p.AddRoundPoly(15, 24, 10, 76, 10, 80, 64, 20, 64); P(y);
                B(); p.AddRoundPoly(7, 31, 23, 69, 23, 67, 47, 33, 47); p.Paint(Col.Hex(0x1c2a30), Ink, 2.4f);
                B(); p.AddPoly(37, 25, 46, 25, 40, 45, 35, 45); p.Fill(Col.White.A(0.28f));
                p.Circle(50, 59, 9, Dk2, Ink, 2.4f); p.Circle(50, 59, 3.6f, Ak.Steel);
                p.Circle(74, 82, 8, Ak.HazardDark); Trefoil(74, 82, 6.4f, y);
                B(); L(50, 68, 50, 93); p.Stroke(Ol(y).A(0.5f), 1.8f);
            }

            void Weave()
            {
                Col k = Col.Hex(0x5fc8b8);
                B(); p.AddRoundPoly(6, 38, 12, 62, 12, 66, 25, 88, 40, 81, 51, 66, 43, 66, 62, 71, 84, 76, 91, 55, 91, 52, 66, 48, 66, 45, 91, 24, 91, 29, 84, 34, 62, 34, 43, 19, 51, 12, 40, 34, 25); P(k);
                B(); p.AddPoly(36, 26, 44, 20, 66, 56, 62, 62); p.AddPoly(34, 48, 40, 44, 52, 64, 48, 66, 44, 66); p.Fill(Violet.A(0.4f));
                B(); p.AddEllipse(35, 90, 10, 4.4f); p.AddEllipse(65, 90, 10, 4.4f); P(Violet, 2.4f);
                B(); p.AddArc(50, 12, 8, 10, 170); p.Stroke(Ol(k), 2.4f);
                B(); L(50, 22, 50, 62); p.Stroke(Ol(k).A(0.6f), 1.6f);
                B(); p.AddSparkle(76, 22, 5); p.AddSparkle(24, 70, 3.4f); p.Fill(Col.White);
            }

            void Power()
            {
                Col k = Col.Hex(0x7a8fa8);
                // the half we never found
                B();
                float[] ghost = { 50, 16, 74, 18, 90, 30, 90, 52, 78, 60, 74, 88, 50, 88 };
                for (int i = 0; i + 3 < ghost.Length; i += 2)
                {
                    float x1 = ghost[i], y1 = ghost[i + 1], x2 = ghost[i + 2], y2 = ghost[i + 3];
                    for (int s = 0; s < 3; s++) { float a = s / 3f, b = a + 0.2f; p.MoveTo(Ak.Lerp(x1, x2, a), Ak.Lerp(y1, y2, a)); p.LineTo(Ak.Lerp(x1, x2, b), Ak.Lerp(y1, y2, b)); }
                }
                p.Stroke(Wh.A(0.55f), 2f);
                p.D("M66 44 q5 -7 10 0 q2 5 -5 8 l0 3"); p.Stroke(Wh.A(0.55f), 2.6f); p.Circle(71, 61, 1.8f, Wh.A(0.55f));
                B(); p.AddRoundPoly(4, 6, 42, 22, 42, 22, 76, 6, 76); P(k.Dark(0.12f));
                B(); p.AddRoundPoly(4, 50, 14, 50, 90, 26, 90, 22, 60, 12, 52, 12, 30, 26, 16); P(k);
                p.Circle(18, 30, 14, Col.Hex(0x9ab0c8), Ink, LW);
                B(); p.AddArc(18, 30, 9, 190, 280); p.Stroke(Col.White.A(0.5f), 2.4f);
                p.Circle(38, 44, 10, Cyan.A(0.3f)); p.Circle(38, 44, 6, Cyan, Ink, 2.2f);
                B(); L(28, 62, 50, 62); L(30, 76, 50, 76); p.Stroke(Ol(k).A(0.6f), 1.8f);
                B(); p.AddCircle(45, 22, 1.6f); p.AddCircle(45, 84, 1.6f); p.AddCircle(30, 84, 1.6f); p.Fill(Ol(k));
            }

            // ------------------------------------------------------------- gadgets

            void Thermos()
            {
                Col k = Col.Hex(0x9a2a34);
                B(); p.AddArc(66, 58, 10, -75, 75); p.Stroke(Ink, 8f); p.Stroke(Dk2, 3.6f);
                p.Rect(33, 30, 34, 60, k, Ink, LW, 6);
                B(); p.AddRect(41, 31.5f, 4, 57); p.AddRect(56, 31.5f, 4, 57); p.Fill(Col.Hex(0x1f4a2a, 0.7f));
                B(); p.AddRect(34.5f, 46, 31, 4); p.AddRect(34.5f, 68, 31, 4); p.Fill(Ak.Gold.A(0.7f));
                B(); p.AddRoundPoly(4, 36, 12, 64, 12, 67, 32, 33, 32); P(Col.Hex(0xece4cf));
                B(); p.AddCurve(44, 9, 47, 4, 43, -1); p.AddCurve(56, 9, 59, 4, 55, -1); p.Stroke(Col.White.A(0.6f), 2.2f);
            }

            void Clipboard()
            {
                p.Rect(23, 16, 54, 74, Ak.Wood, Ink, LW, 5);
                p.Rect(29, 25, 42, 58, Wh, Ol(Wh), 1.6f, 2);
                for (int i = 0; i < 4; i++)
                {
                    p.Rect(33, 33 + i * 11, 6.4f, 6.4f, Wh, Ink, 1.4f, 1);
                    p.Rect(43, 35 + i * 11, 22 - (i % 2) * 6, 2.6f, Col.Hex(0x7a8088), 1.3f);
                }
                B(); for (int i = 0; i < 3; i++) L(34, 36 + i * 11, 36, 38.4f + i * 11, 40, 32 + i * 11); p.Stroke(Ak.Stamp, 1.8f);
                p.Rect(37, 9, 26, 13, Ak.Steel, Ink, 2.4f, 3.5f); p.Circle(50, 14, 2.2f, Ink);
                B(); p.AddStar(63, 75, 8, 3.6f, 5); p.Paint(Ak.Gold, Ol(Ak.Gold), 1.8f);
            }

            void Torch()
            {
                p.Save(); p.Translate(40, 60); p.Rotate(-32);
                B(); p.AddPoly(24, -12, 66, -32, 66, 32, 24, 12); p.Fill(Col.Hex(0xfff2b0, 0.35f));
                Rod(Dk2, 3, -14, 9, -14, 24, -4, 24);
                p.Circle(-3, 24, 4, Ak.Red, Ink, 2f);
                p.Rect(-36, -9.5f, 46, 19, Col.Hex(0x4f7ac8), Ink, LW, 5);
                B(); for (int i = 0; i < 4; i++) p.AddRect(-28 + i * 6, -9.5f, 2.2f, 19); p.Fill(Col.Black.A(0.2f));
                B(); p.AddPoly(10, -9.5f, 23, -15, 23, 15, 10, 9.5f); P(Ak.SteelLight);
                p.Rect(22, -14, 4, 28, Col.Hex(0xfff2b0), Ink, 1.8f, 1.5f);
                p.Restore();
            }

            void Medkit()
            {
                Col k = Col.Hex(0x3fae5a);
                p.D("M38 36 V24 H62 V36"); p.Stroke(Ink, 9f); p.Stroke(Dk2, 4.4f);
                // the leaflet about feelings
                B(); p.AddRectRot(74, 32, 15, 20, 14, 1.5f); p.Paint(Ak.Paper, Ol(Ak.Paper), 1.8f);
                B(); p.AddHeart(74.6f, 30, 3.6f); p.Fill(Ak.Pink);
                p.Rect(14, 34, 72, 52, k, Ink, LW, 6);
                p.Rect(14, 50, 72, 2.4f, Ol(k).A(0.5f));
                B(); p.AddRect(44, 48, 12, 30, 1.5f); p.AddRect(35, 57, 30, 12, 1.5f); p.Fill(Wh);
                B(); p.AddRect(24, 31, 9, 9, 1.5f); p.AddRect(67, 31, 9, 9, 1.5f); p.Paint(Ak.SteelLight, Ink, 1.8f);
            }

            void Geiger()
            {
                Col k = Col.Hex(0xe8d44a);
                Curve(Dk, 2.6f, 68, 62, 82, 66, 90, 50, 84, 36);
                B(); p.AddRectRot(81, 24, 9, 24, -14, 3.5f); P(Ak.Steel, 2.4f);
                B(); p.AddArc(81, 12, 6, 200, 250); p.AddArc(81, 12, 10, 205, 245); p.Stroke(Ak.Glow, 1.8f);
                p.Rect(28, 26, 30, 11, Dk2, Ink, 2.4f, 5);
                p.Rect(16, 36, 54, 48, k, Ink, LW, 6);
                p.Circle(43, 57, 15, Wh, Ink, 2.4f);
                B(); p.AddRingSeg(43, 59, 8.4f, 11.4f, 315, 345); p.Fill(Ak.Red);
                B(); L(43, 61, 51, 49); p.Stroke(Ink, 2f); p.Circle(43, 61, 2.2f, Ink);
                p.Circle(24, 76, 4.4f, Ak.HazardDark); Trefoil(24, 76, 3.6f, k);
                B(); p.AddCircle(62, 76, 2.4f); p.Fill(Ak.Red);
            }

            void Pants()
            {
                Col k = Col.Hex(0xf0ead6);
                B(); p.AddCurve(22, 18, 25, 12, 21, 6); p.AddCurve(78, 18, 81, 12, 77, 6); p.AddCurve(50, 16, 53, 10, 49, 4); p.Stroke(Ak.Glow.A(0.7f), 2.2f);
                B(); p.AddRoundPoly(4, 16, 26, 84, 26, 82, 52, 64, 82, 55, 62, 45, 62, 36, 82, 18, 52); P(k);
                p.Rect(16, 24, 68, 10, Ak.Red, Ink, 2.4f, 3);
                B(); L(50, 34, 50, 61); L(41, 34, 47, 60); L(50, 44, 44.6f, 47); p.Stroke(Ol(k).A(0.6f), 1.8f);
                for (int s = 0; s < 2; s++)
                {
                    float x = s == 0 ? 30 : 70, y = 48;
                    B(); p.AddCircle(x - 2.4f, y - 2.4f, 2.8f); p.AddCircle(x + 2.4f, y - 2.4f, 2.8f); p.AddCircle(x - 2.4f, y + 2.4f, 2.8f); p.AddCircle(x + 2.4f, y + 2.4f, 2.8f); p.Fill(Col.Hex(0x3fae5a));
                }
                B(); p.AddSparkle(86, 70, 5); p.AddSparkle(14, 66, 3.6f); p.Fill(Ak.Gold);
            }

            void Multitool()
            {
                B(); p.AddPoly(27, 58, 18, 18, 30, 24, 37, 58); P(Ak.SteelLight, 2.4f);
                Rod(Ak.Steel, 2.6f, 72, 58, 88, 26); p.Rect(84, 18, 9, 9, Ak.Steel, Ink, 2f, 1);
                // corkscrews one to three
                for (int i = 0; i < 3; i++)
                {
                    float x = 44 + i * 9, top = 26 + (i % 2) * 8;
                    B(); p.MoveTo(x, 58); for (int k = 1; k <= 6; k++) p.LineTo(x + ((k & 1) == 0 ? -3 : 3), 58 - (58 - top) * k / 6f); p.Stroke(Ink, 4.4f); p.Stroke(Ak.SteelLight, 2f);
                }
                p.Rect(18, 56, 64, 20, Ak.Red, Ink, LW, 10);
                Shine(28, 60, 30, 3.4f);
                p.Circle(64, 66, 5, Wh, Ol(Ak.Red), 1.6f); B(); p.AddStar(64, 66, 3.4f, 1.5f, 5); p.Fill(Ak.Red);
                p.Circle(26, 66, 2, Ak.SteelLight); p.Circle(74, 66, 2, Ak.SteelLight);
            }

            void Binoc()
            {
                p.Rect(40, 42, 20, 14, Dk2, Ink, LW, 3);
                p.Rect(45, 30, 10, 14, Ak.Steel, Ink, 2.4f, 3);
                B(); p.AddCircle(29, 56, 23); p.AddCircle(71, 56, 23); P(Dk);
                B(); p.AddCircle(29, 56, 15.5f); p.AddCircle(71, 56, 15.5f); p.Paint(Col.Hex(0x4fa3e0), Ink, 2.4f);
                B(); p.AddArc(29, 56, 10.4f, 190, 260); p.AddArc(71, 56, 10.4f, 190, 240); p.Stroke(Col.White.A(0.7f), 2.6f);
                // everything has a twin
                B(); L(62, 50, 70, 55, 67, 61, 78, 66); L(70, 55, 78, 50); L(67, 61, 62, 66); p.Stroke(Col.White.A(0.9f), 1.6f);
                Curve(Ak.WoodDark, 2.2f, 10, 44, 6, 20, 30, 10, 50, 12, 70, 10, 94, 20, 90, 44);
            }

            void Phrasebook()
            {
                Col k = Col.Hex(0x5a3f9a);
                p.Save(); p.Translate(50, 52); p.Rotate(-7);
                p.Rect(-25, 32, 54, 7, Ak.Paper, Ol(Ak.Paper), 2f, 2);
                p.Rect(-29, -38, 58, 74, k, Ink, LW, 4);
                p.Rect(-29, -38, 9, 74, k.Dark(0.25f));
                B(); p.AddBlob(0.5f, -6, 4, 4, -2, 14, 4, 12, 18, 4, 26, -4, 18); p.Paint(Ak.Glow, Ol(Ak.Glow), 2f);
                B(); p.AddEllipseRot(0.6f, 11, 2, 3.4f, -24); p.AddEllipseRot(7.6f, 11, 2, 3.4f, 24); p.Fill(Ink);
                B(); p.AddRoundPoly(3, -12, -31, 22, -31, 22, -12, 8, -12, 4, -5, 4, -12, -12, -12); p.Paint(Wh, Ol(Wh), 1.8f);
                B(); L(-7, -25, -2, -19); L(-2, -25, -7, -19); p.AddCircle(4, -22, 2.6f); L(10, -26, 16, -22, 10, -18); p.Stroke(k, 1.6f);
                B(); p.AddPoly(14, -38, 22, -38, 22, -44, 18, -41, 14, -44); p.Fill(Ak.Red);
                p.Restore();
            }

            void Jammer()
            {
                float[] ax = { 28, 42, 58, 72 }, ah = { 30, 14, 22, 36 };
                for (int i = 0; i < 4; i++) { Rod(Ak.Steel, 2.2f, ax[i], 52, ax[i], ah[i]); p.Circle(ax[i], ah[i], 3, i % 2 == 0 ? Ak.Red : Ak.SteelLight, Ink, 1.8f); }
                p.Rect(18, 50, 64, 38, Dk2, Ink, LW, 6);
                p.Rect(24, 57, 26, 12, Col.Hex(0x10261f), Ink, 1.8f, 2);
                B(); L(27, 63, 32, 63, 35, 59, 38, 67, 41, 63, 47, 63); p.Stroke(Ak.Glow, 1.6f);
                B(); p.AddCircle(60, 63, 4); p.AddCircle(72, 63, 4); p.Paint(Ak.Steel, Ink, 1.8f);
                B(); for (int i = 0; i < 6; i++) p.AddRect(25 + i * 9, 76, 5, 5, 1); p.Fill(Ink.A(0.6f));
                // also the radio, the lifts and the microwave
                B(); p.AddArc(86, 22, 6, 150, 260); p.AddArc(86, 22, 11, 155, 255); p.Stroke(Wh.A(0.7f), 2f);
                B(); L(72, 10, 90, 30); p.Stroke(Ak.Red, 2.8f);
            }

            // ------------------------------------------------------------- cybernetics

            void Eye()
            {
                Curve(Ak.Red, 2.4f, 28, 62, 14, 70, 20, 84, 8, 92); Curve(Ak.Blue, 2.4f, 32, 68, 26, 80, 34, 88, 28, 96);
                p.Circle(52, 46, 31, Ak.SteelLight, Ink, LW);
                B(); p.AddArc(52, 46, 25, 200, 270); p.Stroke(Col.White.A(0.7f), 3f);
                p.Circle(57, 47, 18, Dk, Ink, 2.4f);
                p.Circle(57, 47, 12, Ak.Red, Ink, 2f);
                B(); for (int i = 0; i < 6; i++) { float a = i * 60 + 15; p.MoveTo(57 + 12 * Ak.Cos(a), 47 + 12 * Ak.Sin(a)); p.LineTo(57 + 5 * Ak.Cos(a + 50), 47 + 5 * Ak.Sin(a + 50)); } p.Stroke(Col.Hex(0x7a1208), 1.4f);
                p.Circle(57, 47, 4.6f, Ink); p.Circle(54, 43, 2.4f, Col.White.A(0.9f));
                B(); for (int i = 0; i < 5; i++) p.AddCircle(52 + 27 * Ak.Cos(i * 40 + 110), 46 + 27 * Ak.Sin(i * 40 + 110), 1.5f); p.Fill(Ol(Ak.Steel));
            }

            void Arm()
            {
                Col k = Col.Hex(0xe8b23a);
                Rod(Ak.SteelLight, 2.6f, 26, 36, 48, 44);
                p.Limb(k, Ink, 13, LW, 22, 24, 52, 58);
                p.Limb(k, Ink, 11, LW, 52, 58, 74, 36);
                Rod(Ak.SteelLight, 2.6f, 60, 62, 76, 46);
                p.Circle(22, 24, 11, Ak.SteelDark, Ink, LW); p.Circle(22, 24, 4, Ak.SteelLight);
                p.Circle(52, 58, 8.4f, Ak.SteelDark, Ink, LW); p.Circle(52, 58, 3, Ak.SteelLight);
                // the jar-opening end
                p.Circle(76, 34, 6, Ak.SteelDark, Ink, 2.4f);
                B(); p.AddArc(84, 22, 9, 100, 250); p.Stroke(Ink, 8f); p.Stroke(Ak.Steel, 3.6f);
                B(); p.AddArc(88, 34, 9, 190, 330); p.Stroke(Ink, 8f); p.Stroke(Ak.Steel, 3.6f);
                B(); L(30, 34, 44, 50); p.Stroke(Ak.HazardDark, 2.4f);
            }

            void Legs()
            {
                B(); p.MoveTo(34, 70); for (int i = 1; i <= 6; i++) p.LineTo(i % 2 == 1 ? 54 : 30, 70 + i * 3); p.Stroke(Ink, 7f); p.Stroke(Ak.SteelLight, 3.2f);
                p.Rect(26, 87, 34, 6, Dk2, Ink, 2.4f, 2.5f);
                B(); p.AddRoundPoly(6, 30, 10, 54, 10, 54, 44, 78, 52, 84, 70, 22, 70, 30, 44); P(Col.Hex(0x4f7ac8));
                p.Rect(20, 64, 66, 8, Dk, Ink, 2.4f, 3.5f);
                B(); L(38, 20, 54, 20); L(38, 28, 54, 28); L(38, 36, 54, 36); p.Stroke(Wh.A(0.85f), 2f);
                // boing
                B(); p.AddArc(72, 86, 7, -50, 50); p.AddArc(72, 86, 12, -40, 40); p.AddArc(14, 86, 7, 130, 230); p.Stroke(Wh.A(0.7f), 2f);
            }

            void Brain()
            {
                B(); p.AddCurve(70, 14, 73, 8, 69, 2); p.AddCurve(82, 22, 86, 16, 82, 10); p.Stroke(Ak.Red.A(0.8f), 2.2f);
                B(); p.AddBlob(0.5f, 10, 52, 16, 30, 34, 18, 56, 18, 76, 28, 84, 48, 74, 66, 58, 68, 54, 84, 40, 82, 38, 68, 18, 66); P(Ak.Pink);
                B(); p.AddCurve(26, 34, 34, 42, 28, 54); p.AddCurve(44, 24, 48, 36, 42, 46, 48, 58); p.AddCurve(24, 60, 32, 58, 36, 64); p.Stroke(Ol(Ak.Pink).A(0.6f), 2f);
                B(); for (int i = 0; i < 3; i++) { L(52, 38 + i * 7, 47, 38 + i * 7); L(80, 38 + i * 7, 85, 38 + i * 7); L(59 + i * 7, 31, 59 + i * 7, 26); L(59 + i * 7, 59, 59 + i * 7, 64); } p.Stroke(Ak.Gold, 2f);
                p.Rect(52, 31, 28, 28, Col.Hex(0x1f7a5a), Ink, 2.4f, 3);
                p.Rect(59, 38, 14, 14, Col.Hex(0x10261f), 2); p.Circle(66, 45, 2.6f, Ak.Glow);
            }

            void Heart()
            {
                Col k = Col.Hex(0xc8473d);
                B(); p.AddRect(36, 10, 10, 18, 2); p.AddRect(56, 8, 10, 18, 2); P(Ak.Steel, 2.4f);
                B(); p.AddHeart(50, 52, 32); P(k);
                B(); p.AddArc(36, 44, 10, 190, 260); p.Stroke(Col.White.A(0.55f), 3f);
                B(); p.AddPoly(50, 84, 62, 72, 80, 50, 84, 62, 66, 78); p.Fill(Ol(k).A(0.3f));
                p.Rect(34, 48, 32, 14, Dk, Ink, 2.2f, 3);
                B(); for (int i = 0; i < 3; i++) p.AddRect(37 + i * 7.4f, 51, 5.4f, 8, 1); p.Fill(Ak.Glow);
                p.Rect(66, 52, 3, 6, Ink);
                B(); p.AddCircle(28, 40, 1.8f); p.AddCircle(72, 40, 1.8f); p.AddCircle(50, 74, 1.8f); p.Fill(Ak.SteelLight);
            }

            // ------------------------------------------------------------- alien gear

            void Collar()
            {
                B(); p.AddEllipse(50, 40, 35, 17); p.Stroke(Ink, 16f); p.Stroke(Ak.Red, 10f);
                B(); for (int i = 0; i < 5; i++) { float a = 30 + i * 30; p.AddCircle(50 + 35 * Ak.Cos(a), 40 + 17 * Ak.Sin(a), 2.6f); } p.Paint(Ak.Gold, Ol(Ak.Gold), 1.4f);
                p.Circle(36, 68, 10, Ak.Gold, Ink, LW); B(); L(28, 70, 44, 70); L(36, 70, 36, 77); p.Stroke(Ol(Ak.Gold), 2f); p.Circle(33, 64, 2.2f, Col.White.A(0.7f));
                // IF FOUND, RUN
                B(); p.AddRectRot(66, 72, 24, 15, -10, 4); P(Ak.SteelLight, 2.4f);
                B(); p.AddRectRot(66, 69.6f, 15, 1.8f, -10); p.AddRectRot(66.6f, 74, 11, 1.8f, -10); p.Fill(Ol(Ak.Steel));
                p.Circle(58, 60, 2.6f, Ak.Steel, Ink, 1.4f);
            }

            void Helmet()
            {
                Col k = Col.Hex(0x5f7a3a);
                Curve(Ak.Wood, 3, 24, 66, 32, 84, 50, 88, 68, 84, 76, 66);
                p.Rect(45, 84, 10, 7, Ak.Steel, Ink, 2f, 1.5f);
                B(); p.AddSector(50, 60, 30, 180, 360); P(k);
                B(); p.AddArc(50, 60, 23, 200, 260); p.Stroke(Col.White.A(0.4f), 3f);
                B(); p.AddRoundPoly(3.5f, 14, 58, 86, 58, 91, 68, 9, 68); P(k.Dark(0.18f));
                B(); p.AddStar(58, 44, 6.4f, 2.8f, 5); p.Fill(Ak.Paper);
                // for scale
                B(); p.AddHeart(36, 46, 4.4f); p.Fill(Ak.Pink);
            }

            void Spikes()
            {
                B(); p.AddRect(2, 64, 16, 12, 2); p.AddRect(82, 64, 16, 12, 2); P(Ak.Wood, 2.4f);
                B(); p.AddPoly(20, 60, 30, 20, 40, 60); p.AddPoly(40, 60, 50, 10, 60, 60); p.AddPoly(60, 60, 70, 20, 80, 60); P(Ak.SteelLight);
                B(); p.AddPoly(30, 20, 34, 60, 40, 60); p.AddPoly(50, 10, 55, 60, 60, 60); p.AddPoly(70, 20, 74, 60, 80, 60); p.Fill(Ak.SteelDark.A(0.5f));
                B(); p.AddRoundPoly(6, 12, 58, 88, 58, 84, 84, 16, 84); P(Col.Hex(0x59636e));
                B(); for (int i = 0; i < 4; i++) p.AddNgon(24 + i * 17.4f, 71, 4.4f, 6, 0); p.Paint(Ak.SteelLight, Ink, 1.6f);
            }

            void Snack()
            {
                B(); L(18, 14, 82, 86); L(82, 14, 18, 86); p.Stroke(Ink, 13f); p.Stroke(Ak.Wood, 8f);
                p.Circle(50, 50, 9, Ak.SteelLight, Ink, 2.6f); p.Circle(50, 50, 3.4f, Ink);
                // carrot, biscuit, something
                B(); p.AddPoly(20, 44, 30, 44, 25, 70); P(Col.Hex(0xff8a3d), 2.2f);
                B(); p.AddEllipseRot(22, 41, 2.4f, 5, -20); p.AddEllipseRot(28, 41, 2.4f, 5, 20); p.Fill(Col.Hex(0x3fae5a));
                B(); p.AddRoundPoly(4, 12, 58, 38, 58, 36, 84, 14, 84); P(Col.Hex(0x8a6a44));
                p.Rect(12, 58, 26, 7, Col.Hex(0x7a5a38), Ink, 2f, 2);
                p.Circle(76, 54, 9, Col.Hex(0xd9a85a), Ink, 2.2f); B(); p.AddCircle(73, 52, 1.5f); p.AddCircle(79, 55, 1.5f); p.AddCircle(75, 58, 1.3f); p.Fill(Col.Hex(0x5a3a1c));
                B(); p.AddRoundPoly(4, 62, 58, 88, 58, 86, 84, 64, 84); P(Col.Hex(0x8a6a44));
                p.Rect(62, 58, 26, 7, Col.Hex(0x7a5a38), Ink, 2f, 2);
            }

            void Goggles()
            {
                p.Rect(4, 42, 92, 14, Ak.WoodDark, Ink, LW, 5);
                p.Rect(44, 44, 12, 10, Copper, Ink, 2.4f, 3);
                B(); p.AddCircle(31, 49, 21); p.AddCircle(69, 49, 21); P(Copper);
                B(); p.AddCircle(31, 49, 14.5f); p.AddCircle(69, 49, 14.5f); p.Paint(Col.Hex(0x8fd3ff), Ink, 2.4f);
                B(); p.AddArc(31, 49, 9.6f, 195, 265); p.AddArc(69, 49, 9.6f, 195, 265); p.Stroke(Col.White.A(0.8f), 2.8f);
                B(); p.AddCircle(31, 30, 1.6f); p.AddCircle(31, 68, 1.6f); p.AddCircle(69, 30, 1.6f); p.AddCircle(69, 68, 1.6f); p.Fill(Ol(Copper));
            }

            void Booster()
            {
                B(); p.AddPoly(82, 40, 99, 54, 82, 68); p.Fill(Col.Hex(0xff7a1a)); B(); p.AddPoly(82, 46, 92, 54, 82, 62); p.Fill(Ak.Hazard);
                B(); p.AddRect(32, 74, 7, 16, 2); p.AddRect(50, 74, 7, 16, 2); P(Ak.Wood, 2.2f);
                B(); p.AddPoly(66, 44, 83, 36, 83, 72, 66, 64); P(Ak.Steel);
                B(); p.AddRect(28, 24, 9, 12, 1.5f); p.AddRect(51, 24, 9, 12, 1.5f); P(Ak.SteelLight, 2.2f);
                p.Rect(20, 34, 48, 42, Dk, Ink, LW, 4);
                p.Rect(20, 34, 48, 9, Ak.Red, Ink, 2.2f, 3);
                B(); p.AddBolt(44, 59, 14, 22); p.Fill(Ak.Hazard);
                B(); L(26, 52, 32, 52); L(29, 49, 29, 55); L(56, 52, 62, 52); p.Stroke(Wh, 1.8f);
                Curve(Ak.Red, 2.2f, 32, 24, 26, 12, 12, 16, 10, 30); Curve(Dk2, 2.2f, 56, 24, 60, 10, 74, 12, 78, 22);
            }

            void BowTie()
            {
                Col k = Col.Hex(0xc8352b);
                B(); p.AddRoundPoly(6, 8, 28, 46, 44, 46, 60, 8, 76); p.AddRoundPoly(6, 92, 28, 54, 44, 54, 60, 92, 76); P(k);
                B(); L(16, 40, 40, 50); L(16, 64, 40, 54); L(84, 40, 60, 50); L(84, 64, 60, 54); p.Stroke(Ol(k).A(0.5f), 2f);
                B(); p.AddCircle(20, 52, 2.6f); p.AddCircle(30, 42, 2.2f); p.AddCircle(30, 62, 2.2f); p.AddCircle(80, 52, 2.6f); p.AddCircle(70, 42, 2.2f); p.AddCircle(70, 62, 2.2f); p.Fill(Wh);
                p.Rect(41, 40, 18, 24, k.Dark(0.2f), Ink, LW, 6);
                Shine(45, 44, 3.4f, 12);
            }

            void Crown()
            {
                B(); p.AddPoly(14, 80, 14, 34, 30, 54, 40, 24, 50, 52, 60, 24, 70, 54, 86, 34, 86, 80); P(Card);
                B(); for (int i = 0; i < 12; i++) { p.MoveTo(18 + i * 6, 74); p.LineTo(18 + i * 6, 79); } p.Stroke(Ol(Card).A(0.5f), 1.4f);
                B(); L(15, 72, 85, 72); p.Stroke(Ol(Card).A(0.6f), 1.8f);
                // jewels, in felt tip
                p.Circle(30, 64, 5, Ak.Red, Ink, 1.8f); p.Circle(70, 64, 5, Ak.Blue, Ink, 1.8f);
                B(); p.AddNgon(50, 63, 6.6f, 4); p.Paint(Ak.Glow, Ink, 1.8f);
                B(); p.AddStar(40, 30, 4.4f, 2, 5); p.AddStar(60, 30, 4.4f, 2, 5); p.Fill(Ak.Gold);
                B(); p.AddRectRot(80, 50, 18, 7, -24, 1.5f); p.Paint(Ak.Paper.A(0.9f), Ol(Ak.Paper), 1.6f);
            }

            // ------------------------------------------------------------- supplies

            void Net()
            {
                Col rope = Col.Hex(0xd8c08a);
                B(); p.AddBlob(0.4f, 50, 14, 80, 40, 88, 82, 50, 90, 12, 82, 20, 40); p.Paint(rope.A(0.18f), Ol(rope), 2.6f);
                B();
                for (int i = -2; i <= 2; i++) p.AddCurve(50, 14, 50 + i * 12, 44, 50 + i * 17, 88 - Math.Abs(i) * 2.4f);
                for (int j = 0; j < 4; j++) { float y = 34 + j * 14, hw = 17 + j * 6.5f; p.AddCurve(50 - hw, y, 50 - hw * 0.5f, y + 5, 50, y + 6, 50 + hw * 0.5f, y + 5, 50 + hw, y); }
                p.Stroke(rope, 2f);
                B(); p.AddCircle(12, 84, 5); p.AddCircle(88, 84, 5); p.AddCircle(50, 91, 5); P(Ak.Steel, 2.2f);
                p.Circle(50, 13, 5.4f, Ak.Wood, Ink, 2.4f);
            }

            void RepairKit()
            {
                p.D("M36 44 V30 H64 V44"); p.Stroke(Ink, 9f); p.Stroke(Dk2, 4.4f);
                B(); p.AddRectRot(26, 30, 7, 30, -28, 3); P(Ak.SteelLight, 2.2f);
                B(); p.AddRingSeg(18, 14, 3, 7.4f, 210, 500); p.Paint(Ak.SteelLight, Ink, 2.2f);
                p.Rect(12, 42, 76, 46, Ak.Red, Ink, LW, 6);
                p.Rect(12, 56, 76, 3, Ol(Ak.Red).A(0.5f));
                p.Rect(44, 50, 12, 12, Ak.Gold, Ink, 2f, 2);
                // and a roll of the tape that holds the facility up
                B(); p.AddRingSeg(76, 28, 5, 12, 0, 360); p.Paint(Ak.Steel, Ink, 2.4f);
                B(); p.AddRectRot(50, 76, 40, 8, -8, 1.5f); p.Fill(Ak.Steel.A(0.95f));
            }

            void Manual()
            {
                Col k = Col.Hex(0x3f6fa8);
                p.Save(); p.Translate(50, 52); p.Rotate(6);
                p.Rect(-24, 32, 52, 7, Ak.Paper, Ol(Ak.Paper), 2f, 2);
                p.Rect(-28, -38, 56, 74, k, Ink, LW, 4);
                p.Rect(-28, -38, 9, 74, k.Dark(0.25f));
                B(); p.AddStar(5, -10, 14, 6, 5); p.Paint(Ak.Gold, Ol(Ak.Gold), 2f);
                B(); p.AddRect(-12, 12, 34, 4, 2); p.AddRect(-8, 20, 26, 3.4f, 1.7f); p.Fill(Wh.A(0.9f));
                B(); p.AddPoly(12, -38, 21, -38, 21, -22, 16.5f, -27, 12, -22); p.Fill(Ak.Red);
                p.Restore();
                // level up
                B(); L(84, 30, 84, 14); L(78, 20, 84, 13, 90, 20); p.Stroke(Ink, 6f); p.Stroke(Ak.Glow, 2.8f);
            }

            void Treat()
            {
                Col k = Col.Hex(0xc8925a);
                B(); p.AddCurve(30, 22, 33, 16, 29, 10); p.AddCurve(68, 20, 71, 14, 67, 8); p.Stroke(Ak.Glow.A(0.7f), 2.2f);
                p.Save(); p.Translate(50, 54); p.Rotate(-22);
                B(); p.AddRect(-24, -9, 48, 18, 6); p.AddCircle(-26, -9, 9); p.AddCircle(-26, 9, 9); p.AddCircle(26, -9, 9); p.AddCircle(26, 9, 9); p.Stroke(Ink, LW * 2);
                p.Fill(k);
                B(); p.AddCircle(-12, -2, 3); p.AddCircle(2, 4, 2.4f); p.AddCircle(14, -3, 3.2f); p.AddCircle(-26, 8, 2.2f); p.AddCircle(27, -8, 2); p.Fill(Col.Hex(0x69c24a));
                B(); p.AddArc(-26, -9, 5, 180, 270); p.AddArc(26, -9, 5, 200, 290); p.Stroke(Col.White.A(0.5f), 2f);
                p.Restore();
                p.D("M80 62 q5 -6.4 10 0 q2 5 -5 8 l0 3"); p.Stroke(Ink, 5f); p.Stroke(Ak.Hazard, 2.4f); p.Circle(85, 79, 2.4f, Ak.Hazard, Ink, 1.2f);
            }

            // ------------------------------------------------------------- catalysts

            void Limbs()
            {
                Col skin = Col.Hex(0xf1c7a0), grn = Col.Hex(0x69c24a);
                // arms (misc)
                p.Limb(skin, Ink, 8, 2.4f, 36, 56, 30, 34, 24, 22);
                B(); p.AddCircle(23, 18, 6); P(skin, 2.4f); B(); L(19, 14, 16, 8); L(23, 12, 23, 6); L(27, 14, 30, 9); p.Stroke(Ink, 5f); p.Stroke(skin, 2.4f);
                B(); p.AddTaper(9, 3, 1, 52, 54, 58, 30, 50, 12, 56, 6); P(grn, 2.4f);
                B(); p.AddCircle(55.4f, 34, 1.6f); p.AddCircle(53.6f, 24, 1.4f); p.Fill(Col.Hex(0xd8ffb0));
                p.Limb(Ak.Steel, Ink, 7, 2.4f, 66, 56, 74, 36, 80, 26);
                B(); p.AddArc(84, 18, 7, 60, 250); p.Stroke(Ink, 6.4f); p.Stroke(Ak.SteelLight, 3f);
                B(); p.AddArc(50, 48, 30, 10, 170); p.Stroke(Ink, 2.6f);
                B(); p.AddRoundPoly(4, 20, 48, 80, 48, 74, 90, 26, 90); P(Ak.Steel);
                p.Rect(17, 44, 66, 9, Ak.SteelLight, Ink, LW, 4.5f);
                p.Rect(35, 62, 30, 16, Ak.Paper, Ol(Ak.Paper), 1.8f, 2);
                B(); p.AddRect(39, 66, 22, 2.6f); p.AddRect(42, 71.6f, 16, 2.6f); p.Fill(Ol(Ak.Paper));
            }

            void EyeDrops()
            {
                B(); p.AddRoundPoly(5, 43, 8, 57, 8, 60, 28, 40, 28); P(Ak.Red);
                p.Rect(40, 26, 20, 14, Wh, Ink, 2.4f, 3);
                B(); p.AddRoundPoly(7, 32, 40, 68, 40, 68, 90, 32, 90); P(Glass);
                p.Rect(35, 62, 30, 25, Col.Hex(0x9be564, 0.7f), 4);
                p.Rect(32, 50, 36, 22, Wh, Ink, 1.8f);
                // the eye on the label is not happy about it
                B(); p.MoveTo(36, 61); p.QuadTo(36, 61, 50, 50, 64, 61); p.QuadTo(64, 61, 50, 72, 36, 61); p.Close(); p.Paint(Wh, Ink, 1.6f);
                p.Circle(50, 61, 5, Ak.Red, Ink, 1.4f); p.Circle(50, 61, 2, Ink);
                B(); L(40, 54, 46, 57); L(60, 54, 54, 57); p.Stroke(Ink, 1.6f);
                B(); p.AddDrop(82, 60, 6, 15); p.Paint(Ak.Glow, Ol(Ak.Glow), 2.2f);
            }

            void Sludge()
            {
                Col goo = Col.Hex(0xb8f23a);
                p.Circle(50, 60, 40, goo.A(0.16f));
                B(); p.AddRoundPoly(9, 24, 30, 76, 30, 78, 90, 22, 90); P(Glass);
                B(); p.AddBlob(0.5f, 26, 52, 36, 47, 46, 52, 58, 47, 74, 51, 75, 84, 70, 87, 30, 87, 25, 84); p.Fill(goo);
                B(); p.AddCircle(38, 66, 3.4f); p.AddCircle(62, 74, 2.6f); p.AddCircle(54, 60, 1.8f); p.Fill(Col.Hex(0xf0ffb0));
                Shine(30, 36, 4, 22);
                p.Rect(26, 18, 48, 13, Ak.Steel, Ink, LW, 4);
                p.Rect(40, 62, 22, 20, Ak.Hazard, Ink, 1.8f, 2); Trefoil(51, 72, 7.4f, Ak.HazardDark);
                B(); p.AddDrop(80, 58, 3.4f, 20); p.Paint(goo, Ol(goo), 1.8f);
            }

            void Protein()
            {
                // the banana is not accounted for
                B(); p.AddTaper(5, 4, 9, 70, 82, 90, 62, 86, 34); P(Ak.Hazard, 2.4f);
                p.Rect(84, 28, 5, 7, Ak.WoodDark, Ink, 1.6f, 1);
                p.Rect(52, 10, 12, 12, Ak.Red, Ink, 2.4f, 2.5f);
                B(); p.AddRoundPoly(5, 28, 30, 68, 30, 64, 90, 32, 90); P(Dk);
                p.Rect(25, 20, 46, 13, Ak.Red, Ink, LW, 5);
                Shine(33, 38, 3.6f, 40);
                p.Rect(31, 50, 34, 22, Ak.Hazard, Ink, 1.8f);
                p.Circle(48, 59, 6, Ink); p.Rect(44.4f, 62, 7.2f, 7, Ink, 1.5f);
                B(); p.AddCircle(45.6f, 58.6f, 1.6f); p.AddCircle(50.4f, 58.6f, 1.6f); p.Fill(Ak.Hazard);
                B(); for (int i = 0; i < 4; i++) { p.MoveTo(58, 40 + i * 2.6f); p.LineTo(63, 40 + i * 2.6f); } p.Stroke(Wh.A(0.6f), 1.2f);
            }

            void Pigeon()
            {
                Col k = Col.Hex(0xb8b0d0);
                Curve(Dk2, 2, 60, 28, 70, 22, 76, 30);
                p.Circle(80, 34, 8, Ak.Red, Ink, 2.4f);
                p.Rect(40, 20, 20, 13, Ak.Gold, Ink, 2.4f, 3);
                p.Rect(44, 32, 12, 12, Glass, Ink, 2.4f);
                B(); p.AddRoundPoly(9, 28, 44, 72, 44, 76, 90, 24, 90); P(Glass);
                B(); p.AddRoundPoly(6, 28, 62, 72, 62, 73, 87, 27, 87); p.Fill(k.A(0.85f));
                // pigeon, in silhouette, on the label
                p.Rect(36, 56, 28, 24, Wh, Ink, 1.8f, 2);
                B(); p.AddEllipseRot(49, 70, 8, 5.4f, -12); p.AddCircle(56, 63, 3.6f); p.AddPoly(59, 62, 63, 63.4f, 59, 64.6f); p.AddPoly(42, 70, 37, 75, 44, 74); p.Fill(Col.Hex(0x59636e));
                // a feather, for provenance
                B(); p.AddEllipseRot(18, 28, 5.4f, 14, 24); p.Paint(Col.Hex(0xd8dde4), Ol(Ak.Steel), 2f);
                B(); L(12, 40, 23, 16); p.Stroke(Ol(Ak.Steel), 1.4f);
            }

            void Moist()
            {
                Col k = Col.Hex(0x4fa3e0);
                p.Rect(43, 12, 14, 16, Wh, Ink, 2.4f, 2);
                p.Rect(43, 8, 26, 8, Wh, Ink, 2.4f, 4);
                B(); p.AddDrop(66, 30, 3.4f, 9); p.Paint(Col.Hex(0xfdf0f4), Ol(Ak.Pink), 1.6f);
                p.Rect(24, 26, 52, 64, k, Ink, LW, 8);
                B(); p.AddRect(25.5f, 42, 49, 4.4f); p.AddRect(25.5f, 74, 49, 4.4f); p.Fill(Ol(k).A(0.35f));
                Shine(30, 32, 4, 50);
                p.Rect(36, 50, 30, 20, Wh, Ink, 1.8f, 2);
                B(); p.AddDrop(46, 66, 5, 13); p.Fill(k);
                B(); p.AddRect(54, 55, 8, 2.2f); p.AddRect(54, 60, 6, 2.2f); p.Fill(Ol(k).A(0.7f));
            }

            void BrainJuice()
            {
                Col k = Col.Hex(0xf2a23a);
                Rod(Wh, 3, 62, 18, 72, 2); B(); L(66, 11.6f, 68, 8.4f); p.Stroke(Ak.Red, 3f);
                B(); p.AddPoly(30, 32, 40, 16, 60, 16, 70, 32); P(k.Light(0.25f));
                p.Rect(39, 9, 22, 8, k.Light(0.25f), Ink, 2.4f, 1.5f);
                B(); p.AddPoly(30, 32, 70, 32, 70, 90, 30, 90); P(k);
                p.Rect(62, 32, 8, 58, Ol(k).A(0.25f));
                B(); p.AddBlob(0.5f, 36, 60, 38, 50, 46, 45, 54, 46, 60, 52, 60, 62, 54, 68, 50, 68, 49, 73, 44, 72, 44, 68, 38, 66); p.Paint(Ak.Pink, Ol(Ak.Pink), 2f);
                B(); p.AddCurve(42, 52, 45, 57, 42, 62); p.AddCurve(50, 48, 52, 55, 49, 61); p.Stroke(Ol(Ak.Pink).A(0.7f), 1.5f);
                // not from concentrate
                B(); p.AddStar(40, 82, 5.4f, 3.4f, 8); p.Fill(Ak.Red);
                B(); p.AddDrop(76, 62, 3, 8); p.Paint(Ak.Pink, Ol(Ak.Pink), 1.6f);
            }

            void Fungus()
            {
                Col cap = Col.Hex(0xb06fd8), cl = Col.Hex(0x3a1a5a), stem = Col.Hex(0xf0e8d8);
                B(); p.AddRoundPoly(7, 12, 64, 88, 64, 84, 88, 16, 88); P(Col.Hex(0xd9b77a));
                B(); p.AddBlob(0.5f, 14, 66, 24, 58, 40, 62, 56, 56, 74, 62, 86, 66, 80, 72, 60, 70, 40, 74, 20, 72); p.Paint(Col.Hex(0x7aa86a), Col.Hex(0x254a12), 2f);
                float[] ms = { 30, 62, 10, 54, 58, 16, 74, 62, 9 };
                for (int i = 0; i < ms.Length; i += 3)
                {
                    float x = ms[i], y = ms[i + 1], s = ms[i + 2];
                    B(); p.AddTaper(s * 0.5f, s * 0.36f, 0, x, y, x + 1, y - s * 1.4f); p.Paint(stem, cl, 2f);
                    B(); p.AddSector(x + 1, y - s * 1.3f, s, 180, 360); p.Paint(cap, cl, 2.4f);
                    B(); p.AddCircle(x - s * 0.36f, y - s * 1.7f, s * 0.17f); p.AddCircle(x + s * 0.5f, y - s * 1.8f, s * 0.14f); p.Fill(Col.Hex(0xf0d8ff));
                }
                // it was a sandwich once
                B(); p.AddCircle(40, 80, 3); p.AddCircle(54, 80, 3); p.Fill(Wh); B(); p.AddCircle(40.8f, 80.4f, 1.4f); p.AddCircle(54.8f, 80.4f, 1.4f); p.Fill(Ink);
                B(); p.AddCircle(16, 40, 1.6f); p.AddCircle(84, 34, 1.8f); p.AddCircle(40, 24, 1.3f); p.Fill(cap.Light(0.3f));
            }

            void CyberKit()
            {
                B(); p.AddPoly(12, 46, 18, 16, 82, 16, 88, 46); P(Col.Hex(0x4a545e));
                p.Rect(22, 22, 56, 6, Ak.Hazard); B(); for (int i = 0; i < 6; i++) p.AddPoly(24 + i * 9, 28, 28 + i * 9, 28, 31 + i * 9, 22, 27 + i * 9, 22); p.Fill(Ak.HazardDark);
                p.Rect(10, 44, 80, 46, Dk2, Ink, LW, 6);
                p.Rect(17, 51, 66, 32, Col.Hex(0x1a2026), 3);
                // some assembly required
                B(); p.AddRect(26, 66, 14, 13, 3); P(Ak.SteelLight, 2f);
                B(); L(29, 66, 28, 56); L(33, 66, 33, 54); L(37, 66, 38, 56); L(40, 72, 46, 66); p.Stroke(Ink, 5f); p.Stroke(Ak.SteelLight, 2.4f);
                B(); p.AddRectRot(60, 61, 22, 6, -20, 3); P(Ak.Red, 1.8f); B(); L(70, 57.4f, 78, 54.4f); p.Stroke(Ak.SteelLight, 2.2f);
                p.Rect(56, 70, 14, 10, Col.Hex(0x1f7a5a), Ink, 1.6f, 2); p.Circle(63, 75, 2, Ak.Glow);
                p.Rect(46, 41, 8, 8, Ak.Gold, Ink, 2f, 1.5f);
            }

            void Paperwork()
            {
                // in triplicate
                B(); p.AddRectRot(48, 56, 50, 64, -10, 2); P(Ak.Pink.Light(0.3f), 2.2f);
                B(); p.AddRectRot(52, 54, 50, 64, 6, 2); P(Col.Hex(0xfff2b0), 2.2f);
                p.Save(); p.Translate(50, 52); p.Rotate(-2);
                p.Rect(-25, -32, 50, 64, Wh, Ink, 2.4f, 2);
                p.Rect(-19, -26, 26, 4, Ink.A(0.8f));
                B(); for (int i = 0; i < 5; i++) { p.AddRect(-19, -16 + i * 8, 4.4f, 4.4f, 0.6f); } p.Stroke(Ink.A(0.8f), 1.2f);
                B(); for (int i = 0; i < 5; i++) p.AddRect(-11, -15 + i * 8, 26 - (i * 7) % 11, 2.2f); p.Fill(Col.Hex(0x7a8088));
                p.Save(); p.Translate(11, 17); p.Rotate(-16);
                B(); p.AddCircle(0, 0, 10); p.Stroke(Ak.Stamp.A(0.85f), 2.2f);
                B(); p.AddStar(0, 0, 6, 2.6f, 5); p.Fill(Ak.Stamp.A(0.85f));
                p.Restore();
                p.Restore();
                p.D("M30 14 V30 q0 5 4 5 q4 0 4 -5 V16 q0 -3 -2.4 -3"); p.Stroke(Ink, 4f); p.Stroke(Ak.SteelLight, 1.8f);
            }

            void VoidShard()
            {
                Col lit = Col.Hex(0xb48cf2);
                p.Circle(50, 50, 38, Violet.A(0.2f));
                B(); p.AddPoly(18, 70, 24, 60, 28, 72); p.AddPoly(78, 30, 86, 26, 84, 36); p.AddPoly(76, 76, 84, 72, 82, 82); p.Paint(Col.Hex(0x241538), lit, 1.6f);
                B(); p.AddPoly(50, 6, 68, 40, 59, 92, 39, 84, 31, 44); p.Paint(Col.Hex(0x1a0f2e), lit, LW);
                B(); p.AddPoly(50, 6, 50, 54, 59, 92, 68, 40); p.Fill(Col.Hex(0x3a2060));
                B(); L(50, 6, 50, 54, 39, 84); L(50, 54, 31, 44); p.Stroke(lit.A(0.6f), 1.4f);
                B(); p.AddSparkle(44, 36, 5); p.AddSparkle(57, 62, 3.6f); p.AddCircle(54, 30, 1.2f); p.AddCircle(42, 62, 1.2f); p.AddCircle(60, 46, 1); p.Fill(Col.White);
            }

            void Goo()
            {
                Col k = Col.Hex(0xe86fb8);
                // three people have tasted it
                Rod(Ak.SteelLight, 3, 66, 40, 84, 10); p.Ellipse(86, 8, 5, 7, Ak.SteelLight, Ink, 2.2f);
                B(); p.AddBlob(0.5f, 16, 82, 18, 58, 32, 38, 54, 32, 74, 44, 84, 68, 82, 84, 50, 90); P(k);
                B(); p.AddArc(40, 56, 14, 190, 260); p.Stroke(Col.White.A(0.6f), 3.4f);
                B(); p.AddCircle(66, 74, 4); p.AddCircle(30, 74, 2.6f); p.AddCircle(74, 60, 2.2f); p.Fill(k.Light(0.4f));
                p.D("M42 56 q8 -10 16 0 q3 8 -8 12 l0 5"); p.Stroke(Ol(k), 7f); p.Stroke(Wh, 3.6f); p.Circle(50, 80, 3.2f, Wh, Ol(k), 1.6f);
                B(); p.AddDrop(12, 60, 3, 8); p.AddDrop(88, 52, 2.4f, 6); P(k, 1.6f);
            }

            void Stabiliser()
            {
                Col k = Col.Hex(0x4fc3f7);
                p.Circle(50, 54, 36, k.A(0.14f));
                p.Rect(35, 26, 30, 64, Glass, Ink, LW, 9);
                p.Rect(38.5f, 50, 23, 37, k, 7);
                Shine(40, 32, 3.6f, 30);
                p.Rect(32, 14, 36, 13, Ak.SteelLight, Ink, LW, 4);
                p.Rect(35, 56, 30, 18, Wh, Ink, 1.8f);
                B(); p.AddRect(47.6f, 58.6f, 4.8f, 12.8f, 1); p.AddRect(43.6f, 62.6f, 12.8f, 4.8f, 1); p.Fill(k.Dark(0.25f));
                B(); p.AddSparkle(78, 30, 6); p.AddSparkle(20, 66, 4.4f); p.Fill(Col.White);
                // calm, in wave form
                B(); L(70, 76, 76, 76, 79, 70, 83, 82, 86, 76, 94, 76); p.Stroke(k, 2f);
            }
        }
    }
}
