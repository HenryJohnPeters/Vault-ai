using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // The furniture. One method per RoomDef id; each puts its signature props against the
    // back wall and in the side thirds, and adds more as the room levels up.

    public static partial class RoomArt
    {
        sealed partial class Rm
        {
            static readonly Col Dk = Col.Hex(0x232b33), Wh = Col.Hex(0xf3f5f2), Cream = Col.Hex(0xece4cf);

            void Props()
            {
                switch (id)
                {
                    case "command": Command(); break;
                    case "quarters": Quarters(); break;
                    case "reactor": Reactor(); break;
                    case "water": Water(); break;
                    case "hydro": Hydro(); break;
                    case "foodproc": FoodProc(); break;
                    case "warehouse": Warehouse(); break;
                    case "medbay": Medbay(); break;
                    case "workshop": Workshop(); break;
                    case "waste": Waste(); break;
                    case "shelter": Shelter(); break;
                    case "comms": Comms(); break;
                    case "genelab": GeneLab(); break;
                    case "mutation": Mutation(); break;
                    case "contain": Contain(); break;
                    case "lab": Lab(); break;
                    case "cloning": Cloning(); break;
                    case "cyber": Cyber(); break;
                    case "radlab": RadLab(); break;
                    case "breeding": Breeding(); break;
                    case "interro": Interro(); break;
                    case "airesearch": AiResearch(); break;
                    case "server": Server(); break;
                    case "forbidden": Forbidden(); break;
                    case "portal": Portal(); break;
                    case "security": Security(); break;
                    case "armoury": Armoury(); break;
                    case "weapons": Weapons(); break;
                    case "training": Training(); break;
                    case "robotics": Robotics(); break;
                    case "hangar": Hangar(); break;
                    case "defcon": Defcon(); break;
                    case "exphq": ExpHq(); break;
                    case "garage": Garage(); break;
                    case "ufo": Ufo(); break;
                    case "hacking": Hacking(); break;
                    case "checkpoint": Checkpoint(); break;
                    case "turret": Turret(); break;
                    case "laser": Laser(); break;
                    case "shieldgen": ShieldGen(); break;
                    case "traps": Traps(); break;
                    case "canteen": Canteen(); break;
                    case "pub": Pub(); break;
                    case "gym": Gym(); break;
                    case "cinema": Cinema(); break;
                    case "arcade": Arcade(); break;
                    case "nightclub": Nightclub(); break;
                    case "edu": Edu(); break;
                    case "toilet": Toilet(); break;
                    case "complaints": Complaints(); break;
                    case "giftshop": GiftShop(); break;
                    case "corridor": Corridor(); break;
                    default: Unknown(); break;
                }
            }

            float CX { get { return W * 0.5f; } }

            // =============================================================== infrastructure

            void Command()
            {
                float cx = CX;
                Screen(cx - 46, 13, 92, 42, c.accent, 4);
                p.Begin(); for (int i = 1; i < 4; i++) { p.MoveTo(cx - 44 + i * 22, 15); p.LineTo(cx - 44 + i * 22, 53); } p.MoveTo(cx - 44, 34); p.LineTo(cx + 44, 34); p.Stroke(c.accent.A(lampsOff ? 0 : 0.22f), 0.8f, false);
                Screen(cx - 80, 18, 29, 20, c.accent, 1); Screen(cx + 51, 18, 29, 20, c.accent, 2);
                if (lv >= 3) { Screen(cx - 80, 41, 29, 15, Ak.Hazard, 7); Screen(cx + 51, 41, 29, 15, Ak.Hazard, 0, 2); }
                // DAVE's terminal and the comms console
                Console(10, 48, 32, c.wall.Light(0.18f), c.accent, 6);
                Console(W - 62, 52, 30, c.wall.Light(0.18f), c.accent, 3);
                // the Director's chair: tall, red, swivels
                float x = 76;
                p.Begin(); p.AddLines(x, F - 8, x, F + 1); p.AddLines(x - 7, F + 2, x + 7, F + 2); p.Stroke(Dk, 2.6f);
                Box(x - 8, F - 34, 16, 24, Col.Hex(0x9a3434), 5); Box(x - 10, F - 12, 20, 4.6f, Col.Hex(0x7a2626), 2);
                p.Begin(); p.AddCircle(x, F - 27, 1.3f); p.AddCircle(x, F - 21, 1.3f); p.Fill(Col.Hex(0x5a1818));
                // red telephone under a glass dome
                float tx = W - 78;
                Box(tx - 7, F - 14, 14, 15, c.wallD.Light(0.1f), 1);
                p.Rect(tx - 5, F - 19, 10, 5, Ak.Red, Col.Hex(0x5a120e), 1.1f, 1.5f);
                p.Begin(); p.AddArc(tx, F - 19.5f, 5, 190, 350); p.Stroke(Col.Hex(0x5a120e), 2.6f); p.Stroke(Ak.Red, 1.3f);
                p.Begin(); p.AddSector(tx, F - 14, 8.5f, 180, 360); p.Paint(Col.White.A(0.14f), Col.White.A(0.5f), 0.9f);
                if (lv >= 2)
                {
                    // flag
                    p.Begin(); p.AddLines(W - 7.5f, F + 1, W - 7.5f, 28); p.Stroke(Dk, 1.8f);
                    float fl = Ak.Wave(t, 2.2f) * 1.2f;
                    p.Begin(); p.AddPoly(W - 8, 29, W - 23, 31 + fl, W - 8, 41); p.Paint(Ak.Hazard, Ak.HazardDark, 1f);
                    p.Circle(W - 13, 34 + fl * 0.4f, 2.2f, Ak.Ink);
                }
                if (lv >= 4)
                {
                    // hologram of the facility
                    float hx = 34;
                    Glow(hx, F - 44, 11, c.accent, 0.18f);
                    p.Begin(); p.AddCircle(hx, F - 44, 7.5f); p.AddEllipse(hx, F - 44, 7.5f, 2.8f); p.AddEllipse(hx, F - 44, 2.8f, 7.5f); p.Stroke(c.accent.A(lampsOff ? 0.2f : 0.9f), 0.9f);
                    p.Begin(); p.AddPoly(hx - 4, F - 33, hx + 4, F - 33, hx + 8, F - 36.5f, hx - 8, F - 36.5f); p.Fill(c.accent.A(0.14f));
                }
            }

            void Quarters()
            {
                Col b1 = Col.Hex(0x4f7a9a), b2 = Col.Hex(0x9a5a4f);
                // bunk bed, left
                p.Begin(); p.AddLines(9, F + 1, 9, F - 40); p.AddLines(55, F + 1, 55, F - 40); p.AddLines(48, F - 3, 48, F - 26); p.AddLines(52, F - 3, 52, F - 26); p.Stroke(Dk, 3f, false); p.Stroke(Ak.Steel, 1.5f, false);
                Bed(9, 46, true, b1, F + 1); Bed(9, 46, true, b2, F - 23);
                // lockers
                Locker(60, lv >= 3 ? 3 : 2, 12, 38, Col.Hex(0x5f8a84));
                p.Begin(); p.AddRectRot(66, F - 30, 6, 7, -6); p.Paint(Ak.Paper, Line(Ak.Paper), 0.8f);
                // the washing-up rota, strongly worded
                float cx = CX + 14;
                Sign(cx - 11, 22, 22, 27, Ak.Paper, Col.Hex(0x4a4436));
                p.Circle(cx, 23.5f, 1.6f, Ak.Red);
                p.Begin(); p.MoveTo(cx - 8, 42); p.LineTo(cx + 8, 42); p.MoveTo(cx - 8, 44.6f); p.LineTo(cx + 4, 44.6f); p.Stroke(Ak.Red, 1.2f);
                // right: single bed (bunk at level 2+), bedside lamp
                float rx = W - 56;
                if (lv >= 2)
                {
                    p.Begin(); p.AddLines(rx, F + 1, rx, F - 40); p.AddLines(rx + 46, F + 1, rx + 46, F - 40); p.Stroke(Dk, 3f, false); p.Stroke(Ak.Steel, 1.5f, false);
                    Bed(rx, 46, false, Col.Hex(0x7a9a4f), F - 23);
                }
                Bed(rx, 46, false, Col.Hex(0x8a6aa8), F + 1);
                // one sock
                p.Begin(); p.AddRoundPoly(1.2f, rx - 15, F + 3, rx - 12, F + 3, rx - 12, F + 7, rx - 8, F + 7, rx - 8, F + 9.6f, rx - 15, F + 9.6f); p.Paint(Wh, Line(Wh), 0.8f); p.Rect(rx - 15, F + 4.2f, 3, 1.2f, Ak.Red);
                if (lv >= 3) { Poster(CX - 26, 24, 17, 22, Col.Hex(0x3f6fa8)); }
                if (lv >= 4) { Plant(rx - 8, 0.8f); p.Rect(W - 34, 30, 22, 15, Dk, Col.Hex(0x0b0e12), 1.2f, 2); p.Rect(W - 32, 32, 18, 11, Col.Hex(0x7fb8d8, lampsOff ? 0.1f : 0.9f), 1); }
            }

            void Reactor()
            {
                float vx = 14, vw = 60, cxv = vx + vw * 0.5f;
                Col metal = Col.Hex(0x8c9aa6);
                Glow(cxv, 54, 46, c.accent, 0.13f);
                p.Rect(cxv - 7, 4, 14, 18, Ak.SteelDark, Line(Ak.SteelDark), LW);
                Box(vx, 20, vw, F - 19, metal, 12);
                p.Rect(vx + 3, 24, vw * 0.4f, F - 28, metal.Light(0.18f), 10);
                // hazard skirt
                p.Rect(vx, F - 10, vw, 9, Ak.Hazard, Ak.HazardDark, 1.2f, 2);
                p.Begin(); for (float x = vx + 2; x < vx + vw - 6; x += 10) p.AddPoly(x, F - 1.6f, x + 4.5f, F - 1.6f, x + 9, F - 9.4f, x + 4.5f, F - 9.4f); p.Fill(Ak.HazardDark);
                // window on the core
                float pu = lampsOff ? 0.3f : Pulse(1.4f, 0.75f);
                p.Circle(cxv, 52, 17, Col.Hex(0x10201a), Line(metal), 2.2f);
                p.Circle(cxv, 52, 12.5f * pu, c.accent.A(0.55f)); p.Circle(cxv, 52, 7 * pu, c.accent.Light(0.5f));
                p.Begin(); for (int i = -1; i <= 1; i++) p.AddRect(cxv + i * 6 - 1, 40, 2, 24, 1); p.Fill(Col.Hex(0x10201a, 0.55f));
                p.Begin(); for (int i = 0; i < 8; i++) p.AddCircle(cxv + 20 * Ak.Cos(i * 45), 52 + 20 * Ak.Sin(i * 45), 1.2f); p.Fill(Line(metal));
                // coolant pipes over to the controls
                Pipe(14, vx + vw - 2, W - 12, Col.Hex(0x4f86a8)); p.Rect(W - 30, 14, 4, 30, Col.Hex(0x4f86a8), Line(Col.Hex(0x4f86a8)), 1.1f);
                Sign(CX - 2, 24, 22, 22, Ak.Hazard, Ak.Ink, 1);
                Console(W - 68, 56, 36, c.wall.Light(0.18f), c.accent, 1);
                for (int i = 0; i < (lv >= 3 ? 3 : 2); i++) Gauge(W - 58 + i * 15, 50, 5.4f);
                if (lv >= 2) { bool on = Blink(2) && !lampsOff; if (on) p.Circle(W - 16, 26, 8, Ak.Red.A(0.25f)); p.Begin(); p.AddSector(W - 16, 28, 5, 180, 360); p.Paint(on ? Ak.Red : Ak.Red.Dark(0.5f), Ak.Ink, 1f); p.Rect(W - 22, 28, 12, 2.6f, Dk); }
                if (lv >= 4) { Barrel(vx + vw + 6, F + 1, 13, 20, Ak.Hazard, true); Valve(vx + vw + 24, 14, 6, Ak.Red); }
            }

            void Water()
            {
                Col wtr = Col.Hex(0x3fa8e0), pc = Col.Hex(0x5f8fa8);
                TankBack(10, 36, 70, wtr); TankFront(10, 36, 70, Ak.Steel);
                TankBack(50, 30, 54, Col.Hex(0x6fd0c8), 0.6f); TankFront(50, 30, 54, Ak.Steel);
                // before: something floating in the first tank
                p.Begin(); p.AddRoundPoly(1, 20, F - 30, 27, F - 30, 26, F - 24, 21, F - 24); p.Paint(Col.Hex(0x8a6a3a), Col.Hex(0x3a2a14), 0.9f);
                Pipe(18, 28, W - 30, pc); p.Rect(26, 18, 4, 10, pc, Line(pc), 1.1f); p.Rect(W - 34, 18, 4, 36, pc, Line(pc), 1.1f);
                Valve(CX + 4, 20, 7.5f, Ak.Red);
                // drip and puddle
                float f = (t * 0.8f) % 1f;
                p.Begin(); p.AddDrop(CX + 4, 34 + f * 50, 1.5f, 4); p.Fill(wtr);
                p.Ellipse(CX + 4, F + 6, 10, 2.2f, wtr.A(0.55f));
                Machine(W - 62, 50, 46, Col.Hex(0x4f9a94), c.accent);
                p.Begin(); p.AddPoly(W - 52, F - 45, W - 22, F - 45, W - 30, F - 56, W - 44, F - 56); p.Paint(Ak.SteelLight, Line(Ak.Steel), 1.2f);
                Sign(CX - 34, 28, 18, 18, Wh, wtr, 0);
                p.Begin(); p.AddDrop(CX - 25, 43, 3.4f, 9); p.Fill(wtr);
                if (lv >= 3)
                {
                    // the office water cooler, pride of the plant
                    float x = W - 78;
                    Box(x - 5, F - 22, 10, 23, Wh, 1.5f);
                    p.Begin(); p.AddRoundPoly(2.4f, x - 4.6f, F - 22, x + 4.6f, F - 22, x + 4.6f, F - 36, x - 4.6f, F - 36); p.Paint(wtr.A(0.75f), Line(wtr), 1.1f);
                    p.Begin(); p.AddRect(x - 3, F - 16, 2.2f, 2); p.Fill(Ak.Red); p.Begin(); p.AddRect(x + 0.8f, F - 16, 2.2f, 2); p.Fill(Ak.Blue);
                }
                if (lv >= 4) { Gauge(18, 14, 5); Gauge(W - 14, 30, 5); }
            }

            void Hydro()
            {
                Col uv = Col.Hex(0xc77dff), tray = Col.Hex(0x6b4a34), leaf = Col.Hex(0x69c24a), ll = Col.Hex(0x1f4a1c);
                // grow lights
                for (int s = 0; s < 2; s++)
                {
                    float x0 = s == 0 ? 8 : W - 74;
                    if (!lampsOff) { p.Begin(); p.AddPoly(x0 + 4, 19, x0 + 62, 19, x0 + 70, F, x0 - 4, F); p.Fill(uv.A(0.1f)); }
                    p.Rect(x0 + 2, 15.5f, 62, 3.6f, lampsOff ? Dk : uv, Line(uv), 1f, 1.5f);
                }
                // left: three tiers of seedlings
                p.Begin(); p.AddLines(9, F + 1, 9, 26); p.AddLines(69, F + 1, 69, 26); p.Stroke(Dk, 2.8f, false); p.Stroke(Ak.Steel, 1.4f, false);
                int tiers = lv >= 2 ? 3 : 2;
                for (int r = 0; r < tiers; r++)
                {
                    float y = F - 3 - r * 24;
                    p.Begin();
                    for (int i = 0; i < 6; i++) { float x = 16 + i * 9.4f, g = 4 + ((i * 5 + r * 3) % 4) + lv * 0.5f; p.AddEllipseRot(x - 2, y - g, 1.9f, g * 0.55f, -28); p.AddEllipseRot(x + 2, y - g, 1.9f, g * 0.55f, 28); p.AddEllipse(x, y - g * 1.5f, 1.8f, g * 0.5f); }
                    p.Paint(leaf, ll, 0.9f);
                    p.Rect(10, y - 2, 58, 5, tray, Line(tray), 1.2f, 1);
                }
                // right: the vat, with tomatoes up strings and one enormous marrow
                float vx = W - 72;
                p.Begin(); for (int i = 0; i < 4; i++) { float x = vx + 8 + i * 15; p.MoveTo(x, 19); p.LineTo(x, F - 14); } p.Stroke(Wh.A(0.5f), 0.8f, false);
                p.Begin(); for (int i = 0; i < 4; i++) { float x = vx + 8 + i * 15; p.AddCurve(x, F - 14, x + 3, F - 30, x - 3, F - 46, x + 2, F - 60 - (i % 2) * 6); } p.Stroke(Col.Hex(0x3f8a34), 1.8f);
                p.Begin(); for (int i = 0; i < 4; i++) { float x = vx + 8 + i * 15; p.AddEllipseRot(x + 5, F - 30, 2.4f, 5, 60); p.AddEllipseRot(x - 5, F - 44, 2.4f, 5, -60); p.AddEllipseRot(x + 5, F - 56, 2.2f, 4.4f, 50); } p.Paint(leaf, ll, 0.9f);
                p.Begin(); for (int i = 0; i < 4; i++) { float x = vx + 8 + i * 15; p.AddCircle(x - 3.4f, F - 26 - (i % 2) * 4, 3); p.AddCircle(x + 3, F - 40 + (i % 3) * 3, 2.6f); if (lv >= 3) p.AddCircle(x - 2, F - 54, 2.6f); } p.Paint(Ak.Red, Col.Hex(0x5a120e), 0.9f);
                Box(vx, F - 15, 64, 16, tray, 2);
                p.Rect(vx + 2, F - 15, 60, 3.4f, Col.Hex(0x3a2a1c));
                if (lv >= 3) { p.Begin(); p.AddEllipseRot(vx - 14, F - 5, 14, 6.4f, -8); p.Paint(Col.Hex(0x4f9a3a), ll, 1.3f); p.Begin(); p.AddCurve(vx - 26, F - 4, vx - 14, F - 8, vx - 2, F - 7); p.AddCurve(vx - 25, F - 1, vx - 13, F - 4.5f, vx - 2, F - 4); p.Stroke(Col.Hex(0x8fd06a), 1.1f); }
                // irrigation and the watering rota
                Pipe(9, 6, W - 6, Col.Hex(0x5f8fa8), 3);
                float f = (t * 0.7f) % 1f; p.Begin(); p.AddDrop(40, 24 + f * 12, 1, 3); p.AddDrop(W - 40, 24 + ((f + 0.5f) % 1f) * 12, 1, 3); p.Fill(Col.Hex(0x8fd3ff));
                Sign(CX - 10, 28, 20, 24, Ak.Paper, Col.Hex(0x4a7a3a));
                if (lv >= 4) { p.Begin(); p.AddLines(CX + 20, F - 4, CX + 20, F - 34); p.Stroke(Col.Hex(0x3f8a34), 2f); p.Begin(); for (int i = 0; i < 10; i++) p.AddEllipseRot(CX + 20 + 6.5f * Ak.Cos(i * 36), F - 38 + 6.5f * Ak.Sin(i * 36), 2, 4, i * 36 + 90); p.Paint(Ak.Hazard, Col.Hex(0x7a5a00), 0.7f); p.Circle(CX + 20, F - 38, 3.6f, Col.Hex(0x5a3a1c)); }
            }

            void FoodProc()
            {
                Col beige = Col.Hex(0xd9c49a), mc = Col.Hex(0x7a8c5a);
                // hopper of biomass, left
                Box(10, F - 42, 46, 43, mc, 2.5f);
                p.Begin(); p.AddPoly(8, F - 60, 58, F - 60, 48, F - 42, 18, F - 42); p.Paint(Ak.Steel, Line(Ak.Steel), LW);
                p.Begin(); p.AddBlob(0.5f, 12, F - 60, 20, F - 66, 30, F - 63, 40, F - 68, 54, F - 60); p.Paint(Col.Hex(0x6fae3a), Col.Hex(0x254a12), 1.2f);
                p.Begin(); p.AddCircle(24, F - 62, 1.6f); p.AddCircle(42, F - 63, 1.6f); p.Fill(Col.White); p.Begin(); p.AddCircle(24.4f, F - 62, 0.8f); p.AddCircle(42.4f, F - 63, 0.8f); p.Fill(Ak.Ink);
                Gauge(22, F - 28, 6); p.Begin(); p.AddRect(34, F - 33, 16, 2); p.AddRect(34, F - 28, 16, 2); p.AddRect(34, F - 23, 16, 2); p.Fill(Line(mc).A(0.6f));
                // elevated conveyor carrying Nutrient Slab to packing
                float bx0 = 56, bx1 = W - 52, by = 50;
                p.Begin(); p.AddLines(bx0 + 30, 3, bx0 + 30, by); p.AddLines(bx1 - 30, 3, bx1 - 30, by); p.Stroke(Dk, 2.4f, false);
                p.Rect(bx0, by, bx1 - bx0, 5, Dk, Col.Hex(0x0b0e12), 1.2f, 2.5f);
                float sp = lampsOff ? 0 : (t * 9) % 22;
                p.Begin(); for (float x = bx0 + 6 + sp; x < bx1 - 14; x += 22) p.AddRect(x, by - 6, 12, 6, 1.4f); p.Paint(beige, Line(beige), 1f);
                p.Begin(); for (float x = bx0 + 4; x < bx1 - 2; x += 9) p.AddCircle(x, by + 2.5f, 1.2f); p.Fill(Ak.Steel);
                // the stamping press
                float px = CX, press = lampsOff ? 0 : Math.Abs(Ak.Wave(t, 1.1f)) * 5;
                p.Rect(px - 3, 3, 6, 22 + press, Ak.SteelDark, Line(Ak.SteelDark), 1.1f);
                p.Rect(px - 8, 24 + press, 16, 6, Ak.Red, Col.Hex(0x5a120e), 1.2f, 1.5f);
                // flavour chart: Beige, Other Beige, Regret, Limited Edition
                float sx = CX + 22;
                p.Rect(sx, 62, 40, 14, Wh, Line(Wh), 1.1f, 1.5f);
                p.Rect(sx + 2.5f, 64.5f, 7.4f, 9, beige); p.Rect(sx + 11.5f, 64.5f, 7.4f, 9, Col.Hex(0xcdb98a)); p.Rect(sx + 20.5f, 64.5f, 7.4f, 9, Col.Hex(0x8a8a84)); p.Rect(sx + 29.5f, 64.5f, 7.4f, 9, Ak.Gold);
                // packing
                Crate(W - 50, F + 2, 20, Col.Hex(0xb89a62)); Crate(W - 28, F + 2, 18, Col.Hex(0xa88a52)); Crate(W - 42, F - 18, 17, Col.Hex(0xc0a46a));
                p.Begin(); p.AddPoly(bx1 - 4, by + 5, bx1 + 6, by + 5, bx1 + 14, F - 36, bx1 + 6, F - 36); p.Paint(Ak.Steel, Line(Ak.Steel), 1.2f);
                if (lv >= 3) { Box(62, F - 24, 14, 25, Ak.SteelLight, 2); p.Begin(); p.AddCurve(66, F - 26, 64, F - 34, 68, F - 40); p.AddCurve(72, F - 26, 70, F - 33, 74, F - 38); p.Stroke(Col.White.A(0.45f), 1.4f); }
                if (lv >= 4) Sign(CX - 60, 62, 18, 14, Ak.Hazard, Ak.Ink, 2);
            }

            void Warehouse()
            {
                int rows = lv >= 3 ? 4 : 3; float y0 = lv >= 3 ? 30 : 49;
                p.Begin(); p.AddLines(9, F + 1, 9, y0 - 12); p.AddLines(65, F + 1, 65, y0 - 12); p.AddLines(W - 65, F + 1, W - 65, y0 - 12); p.AddLines(W - 9, F + 1, W - 9, y0 - 12); p.Stroke(Dk, 3f, false); p.Stroke(Ak.Hazard.Dark(0.1f), 1.5f, false);
                Shelves(9, y0, 56, rows, 0, 19.4f);
                Shelves(W - 65, y0, 56, rows, lv >= 2 ? 5 : 0, 19.4f);
                // every one of them labelled the same
                Sign(CX - 15, 22, 30, 12, Ak.Hazard, Ak.Ink);
                p.Begin(); p.AddLines(CX - 9, 3, CX - 9, 22); p.AddLines(CX + 9, 3, CX + 9, 22); p.Stroke(Dk, 1.2f);
                Crate(70, F + 2, 17, Col.Hex(0xb08a52));
                if (lv >= 2) { Crate(W - 86, F + 2, 15, Col.Hex(0x9a7a44)); }
                if (lv >= 3) Crate(72, F - 15, 13, Col.Hex(0xc09a5a));
                // sack truck
                float hx = W - 92 - (lv >= 2 ? 0 : -14);
                p.Begin(); p.AddLines(hx, F + 3, hx - 4, F - 30, hx - 9, F - 32); p.AddLines(hx, F + 3, hx + 9, F + 3); p.Stroke(Dk, 3f); p.Stroke(Ak.Red, 1.5f);
                p.Circle(hx - 1, F + 3.5f, 3, Ak.Ink, Col.Hex(0x05060a), 0.8f);
                if (lv >= 4) { Barrel(CX - 44, F + 1, 12, 18, Col.Hex(0x4f7ac8)); p.Begin(); p.AddLines(86, F + 2, 78, 40); p.AddLines(94, F + 2, 86, 40); for (int i = 0; i < 5; i++) { p.MoveTo(85.4f - i * 1.6f, F - 6 - i * 10); p.LineTo(93.4f - i * 1.6f, F - 6 - i * 10); } p.Stroke(Ak.WoodDark, 1.6f); }
            }

            void Medbay()
            {
                Col mint = Col.Hex(0x9fded0);
                Screen(12, 30, 28, 19, Col.Hex(0x7dff9a), 3);
                Bed(10, 52, true, mint, F + 1);
                p.Begin(); p.AddBlob(0.5f, 24, F - 8, 30, F - 13, 46, F - 13, 58, F - 9, 58, F - 6, 24, F - 6); p.Paint(Wh, Line(Wh), 1f);
                // drip stand
                p.Begin(); p.AddLines(68, F + 2, 68, 38); p.AddLines(63, 39, 73, 39); p.AddLines(63, F + 2, 73, F + 2); p.Stroke(Dk, 2.6f); p.Stroke(Ak.SteelLight, 1.2f);
                p.Rect(60, 41, 6.4f, 10, Col.Hex(0xe86a6a, 0.9f), Col.Hex(0x5a120e), 0.9f, 2);
                Cable(Col.Hex(0xe86a6a), 63, 51, 62, 70, 56, F - 12);
                // cabinet with the cross on
                float cx = CX + 6;
                Box(cx - 15, 22, 30, 26, Wh, 2);
                p.Begin(); p.AddRect(cx - 2.6f, 27, 5.2f, 16); p.AddRect(cx - 8, 32.4f, 16, 5.2f); p.Fill(Ak.Red);
                p.Begin(); p.MoveTo(cx, 22); p.LineTo(cx, 26); p.MoveTo(cx, 44); p.LineTo(cx, 48); p.Stroke(Line(Wh).A(0.5f), 1f);
                // privacy curtain, eye chart
                float rx = W - 72;
                p.Begin(); p.AddLines(rx, 26, W - 8, 26); p.Stroke(Dk, 1.8f);
                p.Begin(); p.MoveTo(rx + 2, 27);
                for (int i = 0; i < 5; i++) { float x = rx + 2 + i * 7.6f; p.CubicTo(x + 1.5f, 50, x + 6, 70, x + 7.6f, F - 3); p.LineTo(x + 7.6f, 27); }
                p.LineTo(rx + 2, 27); p.Close(); p.Paint(mint.A(0.92f), Line(mint), 1.1f);
                p.Begin(); for (int i = 1; i < 5; i++) { p.MoveTo(rx + 2 + i * 7.6f, 28); p.LineTo(rx + 2 + i * 7.6f, F - 4); } p.Stroke(Line(mint).A(0.35f), 1f, false);
                p.Rect(W - 28, 32, 17, 28, Wh, Line(Wh), 1.1f, 1);
                p.Begin(); for (int i = 0; i < 5; i++) { float wd = 11 - i * 1.7f; p.AddRect(W - 19.5f - wd * 0.5f, 35 + i * 4.8f, wd, 2.6f - i * 0.3f); } p.Fill(Ak.Ink);
                if (lv >= 2) { Box(W - 30, F - 17, 12, 18, Wh, 1.5f); p.Rect(W - 28, F - 21, 8, 4, Ak.Steel, Line(Ak.Steel), 0.9f, 1); }
                if (lv >= 3) { Sign(cx + 22, 24, 15, 13, Ak.Red, Col.White, 6); }
                if (lv >= 4)
                {
                    // X-ray lightbox: there is a spanner in there
                    Rect2(cx - 48, 22, 24, 26, Col.Hex(0x16222c)); p.Rect(cx - 46, 24, 20, 22, Col.Hex(0x9fd8ff, lampsOff ? 0.1f : 0.5f), 1);
                    p.Begin(); p.AddRect(cx - 37.5f, 27, 3, 15, 1.5f); p.AddCircle(cx - 39.4f, 27, 1.6f); p.AddCircle(cx - 32.6f, 27, 1.6f); p.AddCircle(cx - 39.4f, 42.6f, 1.6f); p.AddCircle(cx - 32.6f, 42.6f, 1.6f); p.Fill(Col.White.A(0.85f));
                }
            }

            void Rect2(float x, float y, float w, float h, Col k) { p.Rect(x, y, w, h, k, Line(k), 1.2f, 1.5f); }

            void Workshop()
            {
                float cx = CX;
                // pegboard with the outline of every tool, and about half the tools
                Rect2(cx - 38, 19, 76, 36, Col.Hex(0xb89a6a));
                p.Begin(); for (int j = 0; j < 4; j++) for (int i = 0; i < 9; i++) p.AddCircle(cx - 33 + i * 8.2f, 24 + j * 8.6f, 0.6f); p.Fill(Col.Hex(0x6b5430, 0.6f));
                p.Begin(); p.AddRect(cx - 31, 25, 3, 20, 1); p.AddRect(cx - 35, 23, 11, 5.4f, 1); p.Paint(Ak.Wood, Dk, 1f);                               // hammer
                p.Begin(); p.AddRect(cx - 17.5f, 30, 3, 19, 1.2f); p.AddRingSeg(cx - 16, 27, 1.8f, 4.8f, -48, 228); p.Paint(Ak.SteelLight, Dk, 1f);  // spanner
                p.Begin(); p.AddPoly(cx - 6, 25, cx + 14, 25, cx + 14, 33, cx - 6, 30); p.Paint(Ak.SteelLight, Dk, 1f); p.Rect(cx + 14, 24, 8, 10, Ak.Wood, Dk, 1f, 2);   // saw
                p.Begin(); p.AddRect(cx - 6, 40, 12, 9, 1.5f); p.AddRect(cx + 25, 26, 6, 22, 1); p.Stroke(Wh.A(0.7f), 1f);                             // outlines of the missing ones
                p.Begin(); p.AddRingSeg(cx + 12, 44, 2.6f, 5.4f, 0, 360); p.Fill(Ak.SteelDark);                                                     // duct tape
                // bench with a vice and a patient
                Desk(8, 60, 22, Ak.Wood);
                p.Rect(12, F - 31, 9, 6, Ak.SteelDark, Dk, 1f, 1); p.Rect(10, F - 34, 13, 3.4f, Ak.Steel, Dk, 1f, 1);
                Box(34, F - 38, 22, 13, Ak.SteelLight, 3);
                p.Begin(); p.AddRect(38, F - 38, 6, 2); p.AddRect(47, F - 38, 6, 2); p.Fill(Dk);
                p.Begin(); p.AddRectRot(45, F - 31.5f, 26, 3.4f, -18); p.AddRectRot(45, F - 31.5f, 26, 3.4f, 16); p.Fill(Ak.Steel.A(0.9f));        // held together with tape
                p.Rect(14, F - 18, 20, 14, Ak.Red, Col.Hex(0x5a120e), 1.2f, 1.5f); p.Rect(20, F - 21, 8, 3.4f, Dk);                                  // toolbox under the bench
                // right: pillar drill, oil drum
                Machine(W - 54, 42, 54, Col.Hex(0x4f7a6a), c.accent);
                p.Rect(W - 36, F - 66, 6, 13, Ak.SteelDark, Dk, 1f, 1);
                Sparks(W - 33, F - 52, 4);
                Barrel(W - 74, F + 1, 15, 22, Col.Hex(0x4f6fb8));
                if (lv >= 3) { p.Begin(); p.AddRingSeg(W - 18, 28, 4.4f, 9, 0, 360); p.Paint(Col.Hex(0x23262c), Col.Hex(0x05060a), 1.2f); p.Begin(); p.AddLines(W - 18, 3, W - 18, 19); p.Stroke(Dk, 1.4f); }
                if (lv >= 4) { Sign(cx - 62, 24, 16, 16, Ak.Hazard, Ak.Ink, 2); p.Begin(); p.AddLines(72, F + 2, 76, F - 30); p.Stroke(Dk, 2.4f); p.Stroke(Ak.Wood, 1.2f); p.Begin(); p.AddPoly(72, F - 30, 80, F - 30, 82, F - 42, 70, F - 42); p.Paint(Ak.SteelDark, Dk, 1f); }
            }

            void Waste()
            {
                float cx = CX;
                // chute from the ceiling
                Box(cx - 9, 3, 18, 22, Ak.SteelDark, 1);
                p.Begin(); p.AddPoly(cx - 9, 25, cx + 9, 25, cx + 12, 31, cx - 12, 31); p.Paint(Ak.Steel, Line(Ak.Steel), 1.2f);
                float f = (t * 0.6f) % 1f;
                p.Begin(); p.AddRectRot(cx - 14 - f * 6, 36 + f * 26, 4, 3, f * 300); p.Fill(Ak.Paper.A(1 - f));
                Bin(8, 27, 34, Col.Hex(0x4f9a4a), true);
                Bin(W - 35, 27, 34, Col.Hex(0x4f7ac8), false);
                if (lv >= 3) Bin(W - 58, 18, 24, Ak.Hazard, false);
                // recycling sign: three arrows chasing each other
                p.Rect(cx - 11, 38, 22, 22, Wh, Line(Wh), 1.2f, 2);
                p.Begin(); p.AddNgon(cx, 50.5f, 6.4f, 3); p.Stroke(Col.Hex(0x3f8a34), 2.2f);
                p.Begin(); for (int i = 0; i < 3; i++) { float a = -90 + i * 120; p.AddNgon(cx + 6.4f * Ak.Cos(a), 50.5f + 6.4f * Ak.Sin(a), 2.6f, 3, a + 120); } p.Fill(Col.Hex(0x3f8a34));
                // flies and a certain atmosphere
                p.Begin(); for (int i = 0; i < 3; i++) { float a = t * (140 + i * 40) + i * 120; p.AddCircle(21 + 9 * Ak.Cos(a), F - 46 + 5 * Ak.Sin(a * 1.7f), 1.1f); } p.Fill(Ak.Ink);
                p.Begin(); for (int i = 0; i < 2; i++) { float x = 14 + i * 12, w = Ak.Wave(t, 1.6f, i * 0.4f) * 1.4f; p.AddCurve(x, F - 42, x + 2.4f + w, F - 48, x - 2.4f - w, F - 54, x + w, F - 60); } p.Stroke(Col.Hex(0x9be564, 0.45f), 1.3f);
                // banana skin
                p.Begin(); p.AddPoly(cx - 2, F + 9, cx + 4, F + 4, cx + 2, F + 9, cx + 9, F + 8, cx + 3, F + 11.5f, cx - 5, F + 11.5f); p.Paint(Ak.Hazard, Col.Hex(0x7a5a00), 0.8f);
                if (lv >= 4) Sign(cx - 9, 64, 18, 10, Ak.Hazard, Ak.Ink);
            }

            void Shelter()
            {
                float cx = CX;
                // the room within the room: an inner bunker wall and its vault door
                Rect2(cx - 44, 12, 88, F - 11, Col.Hex(0x5b6770));
                p.Begin(); p.AddRect(cx - 44, 12, 88, 6); p.Fill(Ak.Hazard);
                p.Begin(); for (float x = cx - 44; x < cx + 38; x += 10) p.AddPoly(x + 1, 18, x + 5.5f, 18, x + 9.5f, 12, x + 5, 12); p.Fill(Ak.HazardDark);
                p.Begin(); for (int i = 0; i < 4; i++) { p.AddCircle(cx - 39, 26 + i * 18, 1.4f); p.AddCircle(cx + 39, 26 + i * 18, 1.4f); } p.Fill(Dk.A(0.7f));
                p.Circle(cx, 56, 30, Ak.SteelDark, Dk, 2f);
                p.Circle(cx, 56, 25.5f, Ak.Steel, Dk, 1.4f);
                p.Circle(cx - 2, 54, 21, Ak.Steel.Light(0.16f));
                p.Begin(); for (int i = 0; i < 12; i++) p.AddCircle(cx + 27.6f * Ak.Cos(i * 30), 56 + 27.6f * Ak.Sin(i * 30), 1.3f); p.Fill(Dk);
                p.Save(); p.Translate(cx, 56); p.Rotate(Ak.Wave(t, 6f) * 8); Valve(0, 0, 11, Ak.Hazard); p.Restore();
                p.Begin(); p.AddRect(cx - 35, 42, 7, 7, 1); p.AddRect(cx - 35, 64, 7, 7, 1); p.Paint(Ak.SteelDark, Dk, 1.1f);
                // provisions
                Shelves(8, lv >= 3 ? 36 : 52, 44, lv >= 3 ? 3 : 2, 5, 16);
                Barrel(10, F + 1, 16, 24, Col.Hex(0x4f8fc8));
                if (lv >= 2) Barrel(29, F + 1, 14, 19, Col.Hex(0x4f8fc8));
                // sandbags and the emergency lamp
                float sx = W - 54;
                p.Begin(); for (int r = 0; r < 3; r++) for (int i = 0; i < 3 - (r == 2 ? 1 : 0); i++) p.AddRect(sx + i * 15 + (r % 2) * 7.5f, F - 6 - r * 7, 15, 7.4f, 3.4f); p.Paint(Col.Hex(0xb8a074), Col.Hex(0x4a3a1c), 1.1f);
                bool on = Blink(1.5f) && !lampsOff; if (on) p.Circle(W - 20, 30, 9, Ak.Red.A(0.22f));
                p.Begin(); p.AddSector(W - 20, 33, 5.5f, 180, 360); p.Paint(on ? Ak.Red : Ak.Red.Dark(0.5f), Ak.Ink, 1f); p.Rect(W - 27, 33, 14, 3, Dk);
                if (lv >= 3)
                {
                    // someone brought a bear
                    float bx = sx + 22, by = F - 21;
                    p.Begin(); p.AddCircle(bx - 3.6f, by - 9.4f, 2); p.AddCircle(bx + 3.6f, by - 9.4f, 2); p.AddCircle(bx, by - 6, 4.6f); p.AddEllipse(bx, by, 5, 4.6f); p.Paint(Col.Hex(0xb07a44), Col.Hex(0x4a2a10), 0.9f);
                    p.Begin(); p.AddCircle(bx - 1.6f, by - 6.6f, 0.7f); p.AddCircle(bx + 1.6f, by - 6.6f, 0.7f); p.Fill(Ak.Ink);
                }
                if (lv >= 4) Sign(W - 48, 44, 16, 14, Wh, Ak.Red, 7);
            }

            void Comms()
            {
                Col olive = Col.Hex(0x6b7a4a);
                Console(8, 60, 38, olive, c.accent, 3);
                p.Begin(); p.AddCircle(20, F - 14, 4); p.AddCircle(34, F - 14, 4); p.Paint(Dk, Col.Hex(0x0b0e12), 1f);
                p.Begin(); p.AddLines(20, F - 14, 22.4f, F - 16.6f); p.AddLines(34, F - 14, 31.4f, F - 16); p.Stroke(Wh, 1f);
                // microphone and headphones
                p.Begin(); p.AddCurve(56, F - 38, 62, F - 50, 58, F - 58); p.Stroke(Dk, 1.8f); p.Rect(54.5f, F - 66, 7, 9, Ak.Steel, Dk, 1f, 3.4f);
                p.Begin(); p.AddArc(78, 44, 6.5f, 180, 360); p.Stroke(Dk, 2f); p.Begin(); p.AddRect(69.6f, 43, 4, 7, 1.6f); p.AddRect(82.4f, 43, 4, 7, 1.6f); p.Fill(Dk); p.Circle(78, 36.5f, 1.3f, Ak.Steel);
                // ON AIR
                float cx = CX + 6; bool air = !lampsOff && (t <= 0 || ((int)Math.Floor(t * 0.8f) & 3) != 3);
                if (air) p.Rect(cx - 19, 14, 38, 17, Ak.Red.A(0.2f), 5);
                p.Rect(cx - 16, 16.5f, 32, 12, air ? Ak.Red : Col.Hex(0x5a1c18), Col.Hex(0x3a0a08), 1.3f, 2);
                p.Begin(); p.AddRect(cx - 12, 20, 6, 5, 1); p.AddRect(cx - 4, 20, 5, 5, 1); p.AddRect(cx + 4, 20, 2, 5); p.AddRect(cx + 8, 20, 5, 5, 1); p.Fill(Col.White.A(air ? 0.95f : 0.3f));
                // adverts pinned to the wall
                p.Begin(); p.AddRectRot(cx - 10, 46, 13, 16, -5); p.AddRectRot(cx + 8, 48, 12, 14, 6); p.Paint(Ak.Paper, Line(Ak.Paper), 0.9f);
                p.Begin(); p.AddCircle(cx - 10, 43.6f, 2.6f); p.AddRect(cx - 14, 48, 8, 1.2f); p.AddRect(cx - 14, 50.6f, 6, 1.2f); p.AddRect(cx + 4.5f, 45, 7, 1.2f); p.AddRect(cx + 4.5f, 48, 7, 1.2f); p.AddRect(cx + 4.5f, 51, 5, 1.2f); p.Fill(Col.Hex(0x7a705a));
                // mast with a dish, broadcasting
                float mx = W - 26;
                p.Begin(); p.AddLines(mx - 9, F + 1, mx - 3, 10); p.AddLines(mx + 9, F + 1, mx + 3, 10); for (int i = 0; i < 6; i++) { float y = F - 6 - i * 14, hw = 8.4f - i * 0.95f; p.MoveTo(mx - hw, y); p.LineTo(mx + hw * 0.86f, y - 14); p.MoveTo(mx + hw, y); p.LineTo(mx - hw * 0.86f, y - 14); }
                p.Stroke(Dk, 2.2f); p.Stroke(Ak.Red, 1f);
                p.Begin(); p.AddSector(mx - 13, 26, 9, 115, 295); p.Paint(Ak.SteelLight, Dk, 1.2f); p.Begin(); p.AddLines(mx - 13, 26, mx - 21, 22); p.Stroke(Dk, 1.2f);
                if (!lampsOff) { float ph = (t * 0.8f) % 1f; p.Begin(); for (int i = 0; i < 3; i++) p.AddArc(mx - 20, 22, 6 + (i + ph) * 6, 150, 250); p.Stroke(c.accent.A(0.55f), 1.3f); }
                // the telephone with the persistent wrong number
                Desk(W - 76, 24, 20, Ak.Wood);
                p.Rect(W - 71, F - 29, 13, 6, Ak.Red, Col.Hex(0x5a120e), 1.1f, 1.5f);
                p.Begin(); p.AddArc(W - 64.5f, F - 30, 6, 195, 345); p.Stroke(Col.Hex(0x5a120e), 2.8f); p.Stroke(Ak.Red, 1.4f);
                p.Begin(); p.AddCurve(W - 71, F - 27, W - 75, F - 22, W - 72, F - 17, W - 76, F - 12, W - 73, F - 7); p.Stroke(Col.Hex(0x5a120e), 1.2f);
                if (lv >= 3) { Screen(W - 78, 22, 26, 17, c.accent, 2); }
                if (lv >= 4) { Rack(66, 16, 40, c.accent); }
            }

            // =============================================================== science

            void GeneLab()
            {
                float cx = CX;
                // the double helix, slowly turning
                Rect2(cx - 14, 13, 28, 50, Col.Hex(0x16222c));
                float ph = t * 60;
                p.Begin(); p.MoveTo(cx + 8 * Ak.Sin(ph), 17); for (int i = 1; i <= 14; i++) p.LineTo(cx + 8 * Ak.Sin(ph + i * 36), 17 + i * 3);
                p.Stroke(Col.Hex(0x5af0ff), 1.8f);
                p.Begin(); p.MoveTo(cx - 8 * Ak.Sin(ph), 17); for (int i = 1; i <= 14; i++) p.LineTo(cx - 8 * Ak.Sin(ph + i * 36), 17 + i * 3);
                p.Stroke(Col.Hex(0xff6be0), 1.8f);
                p.Begin(); for (int i = 0; i <= 14; i += 2) { float s = 8 * Ak.Sin(ph + i * 36); p.MoveTo(cx - s, 17 + i * 3); p.LineTo(cx + s, 17 + i * 3); } p.Stroke(Col.White.A(0.5f), 0.9f);
                // bench: microscope, petri dishes, centrifuge
                Desk(8, 62, 22, Wh);
                p.Begin(); p.AddRect(14, F - 28, 13, 3, 1); p.AddRectRot(23, F - 39, 4, 13, 24, 1.5f); p.Paint(Dk, Col.Hex(0x0b0e12), 1f);
                p.Begin(); p.AddArc(18, F - 34, 8, 200, 330); p.Stroke(Dk, 2.4f);
                p.Begin(); p.AddEllipse(38, F - 27, 5, 1.8f); p.AddEllipse(49, F - 27, 5, 1.8f); p.Paint(Col.Hex(0xdff4ff, 0.8f), Ak.SteelDark, 0.9f);
                p.Begin(); p.AddCircle(37, F - 27, 1); p.AddCircle(50, F - 27.3f, 1.2f); p.AddCircle(47.6f, F - 26.6f, 0.7f); p.Fill(Col.Hex(0x69c24a));
                Box(56, F - 36, 13, 11, Ak.SteelLight, 3); p.Circle(62.5f, F - 30.5f, 3, lampsOff ? Dk : c.accent, Dk, 0.9f);
                // jars: mostly eyes
                Shelves(W - 64, 32, 56, lv >= 2 ? 3 : 2, 1, 18);
                Machine(W - 62, 52, lv >= 2 ? 22 : 30, Col.Hex(0x4f9a94), c.accent);
                if (lv >= 3) { Screen(cx - 50, 20, 28, 20, c.accent, 7); Sign(cx + 22, 22, 18, 18, Ak.Hazard, Ak.Ink, 1); }
                if (lv >= 4)
                {
                    // one specimen has got out and is sitting on the sequencer
                    Alien(W - 20, F - 21, 5.5f, 285, 1);
                }
            }

            void Mutation()
            {
                float tx = 16, tw = 60, th = 84; Col goo = Col.Hex(0x58d84a);
                Glow(tx + tw * 0.5f, 54, 50, goo, 0.12f);
                // hoses to the ceiling
                p.Begin(); p.AddCurve(tx + 14, F - th + 2, tx + 10, 12, tx + 2, 4); p.AddCurve(tx + tw - 14, F - th + 2, tx + tw - 6, 10, tx + tw + 6, 4); p.Stroke(Dk, 5f); p.Stroke(Col.Hex(0x4f5b66), 2.6f);
                TankBack(tx, tw, th, goo, 0.9f);
                // the occupant
                float bob = Ak.Wave(t, 3f) * 1.6f, ox = tx + tw * 0.5f, oy = F - 22 + bob;
                Col body = Col.Hsl(140, 0.55f, 0.36f), bl = Col.Hsl(150, 0.6f, 0.14f);
                p.Begin(); p.AddTaper(5, 1.4f, 0, ox - 8, oy, ox - 16, oy + 8, ox - 13, oy + 15); p.AddTaper(5, 1.4f, 0, ox + 8, oy, ox + 17, oy + 6, ox + 15, oy + 14); p.AddTaper(5, 1.4f, 0, ox, oy + 4, ox + 3, oy + 12, ox - 2, oy + 17); p.Paint(body, bl, 1.1f);
                p.Begin(); p.AddBlob(0.5f, ox - 14, oy, ox - 12, oy - 16, ox, oy - 24, ox + 12, oy - 16, ox + 14, oy, ox, oy + 6); p.Paint(body, bl, 1.4f);
                p.Circle(ox, oy - 10, 6.4f, Col.Hex(0xf4ff9a), bl, 1f); p.Circle(ox + Ak.Wave(t, 4f) * 1.6f, oy - 10, 2.8f, Ak.Ink);
                TankFront(tx, tw, th, Ak.Steel);
                // fingerprints on the glass
                p.Begin(); p.AddEllipseRot(tx + 44, 44, 1.6f, 2.4f, 20); p.AddEllipseRot(tx + 47.6f, 42, 1.6f, 2.4f, 30); p.AddEllipseRot(tx + 50, 45.6f, 1.6f, 2.4f, 10); p.AddEllipseRot(tx + 12, 62, 1.6f, 2.4f, -20); p.AddEllipseRot(tx + 15, 59.6f, 1.6f, 2.4f, -10); p.Fill(Col.White.A(0.38f));
                // DO NOT TAP THE GLASS
                Sign(tx + tw + 5, 30, 28, 17, Ak.Hazard, Ak.Ink);
                p.Begin(); p.MoveTo(tx + tw + 9, 51); p.LineTo(tx + tw + 5, 58); p.Stroke(Dk, 1f);
                // controls: one console, one lever of commitment
                Console(W - 66, 56, 36, c.wall.Light(0.18f), c.accent, 3);
                float lx = W - 78; float ang = -28 + Ak.Wave(t, 5f) * 4;
                Box(lx - 5, F - 16, 10, 17, Dk, 1.5f);
                p.Begin(); p.AddLines(lx, F - 14, lx + 15 * Ak.Sin(ang), F - 14 - 15 * Ak.Cos(ang)); p.Stroke(Dk, 3f); p.Stroke(Ak.Steel, 1.5f);
                p.Circle(lx + 15 * Ak.Sin(ang), F - 14 - 15 * Ak.Cos(ang), 3.2f, Ak.Red, Col.Hex(0x5a120e), 1f);
                if (lv >= 2) { Barrel(W - 22, F + 1, 12, 19, goo.Dark(0.1f), true); }
                if (lv >= 3)
                {
                    // a smaller tank for the ones that did not take
                    float sx = W - 54;
                    p.Rect(sx, 20, 22, 30, goo.A(0.5f), Line(Ak.Steel), 1.3f, 3); p.Rect(sx - 1, 17, 24, 4.4f, Ak.Steel, Line(Ak.Steel), 1.1f, 1.2f);
                    Alien(sx + 11, 46 + bob * 0.5f, 5, 60, 1);
                }
                if (lv >= 4 && !lampsOff) { p.Begin(); p.AddBolt(tx + 8, F - th - 4, 5, 9 * Pulse(0.25f)); p.AddBolt(tx + tw - 8, F - th - 5, 5, 8 * Pulse(0.31f)); p.Paint(Col.Hex(0xd8ffb0), Col.Hex(0x3f8a34), 0.8f); }
            }

            void Cell(float x, float w, float hue, int eyes, bool cross, int no)
            {
                float top = 28;
                Rect2(x, top, w, F - top + 1, Col.Hex(0x141c22));
                p.Rect(x + 3, F - 7, w - 6, 5, Col.Hex(0x232b33));
                Alien(x + w * 0.5f + Ak.Wave(t, 3.1f, no * 0.3f) * 2, F - 4, 10, hue, eyes, cross);
                // energy bars
                if (!lampsOff) { p.Begin(); for (float bx = x + 6; bx < x + w - 3; bx += 8.4f) { p.MoveTo(bx, top + 2); p.LineTo(bx, F - 1); } p.Stroke(c.accent.A(0.4f + 0.25f * Ak.Wave(t, 0.9f, no * 0.2f)), 1.6f, false); }
                else { p.Begin(); for (float bx = x + 6; bx < x + w - 3; bx += 8.4f) { p.MoveTo(bx, top + 2); p.LineTo(bx, F - 1); } p.Stroke(Ak.SteelDark, 1.6f, false); }
                p.Rect(x - 1.5f, top - 4, w + 3, 5, Ak.Steel, Line(Ak.Steel), 1.2f, 1.2f);
                p.Rect(x + w * 0.5f - 5, top - 10, 10, 6, Ak.Hazard, Ak.HazardDark, 1f, 1);
                p.Begin(); for (int i = 0; i < no; i++) p.AddRect(x + w * 0.5f - 3.4f + i * 2.6f, top - 8.5f, 1.4f, 3); p.Fill(Ak.Ink);
            }

            void Contain()
            {
                Cell(10, 60, 150, 2, false, 1);
                Cell(W - 70, 60, 20, 1, true, 2);
                // the minibar. Not complimentary.
                float mx = W - 26;
                Box(mx, F - 18, 13, 16, Wh, 1.5f); p.Begin(); p.AddRect(mx + 10, F - 13, 1.4f, 5); p.Fill(Dk);
                p.Begin(); p.AddRectRot(mx + 4, F - 22, 7, 5, -12, 0.8f); p.Paint(Ak.Hazard, Ak.HazardDark, 0.8f);
                // keypad and camera between the cells
                float cx = CX;
                Rect2(cx - 7, 40, 14, 19, Dk);
                p.Begin(); for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) p.AddRect(cx - 5 + i * 3.6f, 47 + j * 3.6f, 2.4f, 2.4f, 0.5f); p.Fill(Ak.Steel);
                p.Rect(cx - 5, 42, 10, 3.4f, lampsOff ? Dk : (Blink(1.2f) ? Ak.Red : Col.Hex(0x7dff9a)));
                p.Begin(); p.AddLines(cx, 12, cx, 18); p.Stroke(Dk, 2f); p.Begin(); p.AddRectRot(cx + 2, 21, 13, 7, 18 + Ak.Wave(t, 5f) * 10, 1.5f); p.Paint(Ak.SteelLight, Dk, 1.1f);
                p.Circle(cx + 7, 23, 1.6f, lampsOff ? Dk : Ak.Red);
                if (lv >= 2) Sign(cx - 9, 64, 18, 11, Ak.Hazard, Ak.Ink);
                if (lv >= 3)
                {
                    // a hamster-cage annexe for small guests
                    float hx = cx - 15, hy = 68;
                    if (lv < 4) { hx = cx - 15; }
                    p.Rect(hx, hy + 12, 30, 2.4f, Ak.Steel);
                }
                if (lv >= 4)
                {
                    p.Begin(); p.AddRoundPoly(2, CX - 22, F + 12, CX + 22, F + 12, CX + 17, F + 5, CX - 17, F + 5); p.Paint(Col.Hex(0x9a3a4a), Col.Hex(0x4a1420), 1f);
                }
            }

            void Lab()
            {
                float cx = CX - 8;
                Whiteboard(cx - 30, 17, 60, 36);
                // DAYS SINCE LAST INCIDENT: 0
                Sign(cx + 36, 17, 34, 14, Wh, Ak.Red, 5);
                // bench of glassware
                Desk(8, 62, 22, Wh);
                p.Begin(); p.AddPoly(15, F - 25, 27, F - 25, 22.6f, F - 34, 22.6f, F - 39, 19.4f, F - 39, 19.4f, F - 34); p.Paint(Col.Hex(0x69c24a, 0.9f), Line(Ak.Steel), 1f);
                p.Rect(31, F - 35, 9, 10, Col.Hex(0x4fa3e0, 0.85f), Line(Ak.Steel), 1f, 1.2f);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(44 + i * 4, F - 36, 2.6f, 9, 1.3f); p.Paint(Col.Hex(0xff6be0, 0.85f), Line(Ak.Steel), 0.8f); p.Rect(43, F - 29, 17, 3, Ak.Wood);
                // bunsen burner
                p.Rect(63, F - 30, 3, 5, Dk); if (!lampsOff) { p.Begin(); p.AddDrop(64.5f, F - 30, 2.2f, 7 * Pulse(0.2f, 0.8f)); p.Fill(Col.Hex(0x7dc8ff)); }
                float b = (t * 0.6f) % 1f; p.Begin(); p.AddCircle(21, F - 42 - b * 8, 1.5f); p.AddCircle(23, F - 46 - b * 6, 1); p.Fill(Col.Hex(0x9be564, 0.7f * (1 - b)));
                // fume cupboard
                float fx = W - 58;
                p.Rect(fx + 18, 3, 12, 26, Ak.SteelDark, Line(Ak.SteelDark), 1.1f);
                Box(fx, 28, 50, F - 27, Ak.SteelLight, 2);
                p.Rect(fx + 4, 33, 42, 34, Col.Hex(0x1c2a30), Dk, 1.1f, 1);
                p.Begin(); p.AddPoly(fx + 18, 66, fx + 32, 66, fx + 27, 55, fx + 27, 50, fx + 23, 50, fx + 23, 55); p.Paint(Col.Hex(0xb48cf2), Dk, 1f);
                float g = (t * 0.5f) % 1f; p.Begin(); p.AddCircle(fx + 25, 46 - g * 8, 3 + g * 2); p.AddCircle(fx + 30, 42 - g * 6, 2.4f); p.Fill(Col.Hex(0xb48cf2, 0.4f));
                p.Rect(fx + 4, 33, 42, 12, Col.White.A(0.12f), Col.White.A(0.35f), 0.9f);
                p.Begin(); p.AddCircle(fx + 12, F - 14, 3); p.AddCircle(fx + 25, F - 14, 3); p.AddCircle(fx + 38, F - 14, 3); p.Paint(Dk, Col.Hex(0x0b0e12), 0.9f);
                if (lv >= 2) Shelves(10, 46, 52, 1, 3);
                if (lv >= 3)
                {
                    // model of an atom, or possibly a football
                    float ax = cx + 53, ay = 46;
                    p.Begin(); p.AddEllipseRot(ax, ay, 9, 3.4f, 0); p.AddEllipseRot(ax, ay, 9, 3.4f, 60); p.AddEllipseRot(ax, ay, 9, 3.4f, 120); p.Stroke(c.accent, 1f); p.Circle(ax, ay, 2.4f, Ak.Red);
                }
                if (lv >= 4) Sign(cx - 54, 22, 18, 18, Ak.Hazard, Ak.Ink, 2);
            }

            void Cloning()
            {
                // the copier
                float x = 10;
                Box(x, F - 30, 52, 31, Cream, 2.5f);
                p.Rect(x + 3, F - 33, 46, 3.6f, Col.Hex(0xbfe9ff, lampsOff ? 0.3f : 0.9f), Dk, 1f);
                if (!lampsOff) { float sc = (t * 0.5f) % 1f; p.Rect(x + 4 + sc * 40, F - 33, 4, 3.6f, Col.White); }
                p.Begin(); p.AddPoly(x + 1, F - 34, x + 50, F - 34, x + 46, F - 50, x - 3, F - 46); p.Paint(Cream.Dark(0.1f), Line(Cream), LW);
                // somebody is in there
                p.Begin(); p.AddLines(x + 30, F - 34, x + 33, F - 23); p.AddLines(x + 38, F - 34, x + 42, F - 24); p.Stroke(Dk, 4.4f); p.Stroke(Col.Hex(0x4f6d9a), 2.4f);
                p.Begin(); p.AddRect(x + 31, F - 24, 6, 3, 1.4f); p.AddRect(x + 40, F - 25, 6, 3, 1.4f); p.Fill(Ak.Ink);
                p.Begin(); p.AddRect(x + 5, F - 22, 14, 6, 1); p.Fill(Dk); p.Begin(); p.AddCircle(x + 8, F - 19, 1.2f); p.AddCircle(x + 12, F - 19, 1.2f); p.Fill(lampsOff ? Ak.SteelDark : c.accent);
                // out tray: copies of a face
                p.Begin(); p.AddPoly(x + 52, F - 20, x + 68, F - 17, x + 68, F - 14, x + 52, F - 15); p.Paint(Cream.Dark(0.2f), Line(Cream), 1.1f);
                p.Begin(); p.AddRectRot(x + 61, F - 20, 12, 3, 10); p.AddRectRot(x + 62, F - 22, 12, 3, 12); p.Paint(Wh, Line(Wh), 0.8f);
                // the tubes
                Col fluid = Col.Hex(0x6fd8e0), suit = Col.Hex(0xe07b2e);
                int n = lv >= 3 ? 3 : 2; float tw = 24, x0 = W - 10 - n * (tw + 3);
                Pipe(12, x + 20, W - 12, Ak.SteelDark, 3.4f); p.Rect(x + 20, 12, 3.4f, F - 60, Ak.SteelDark, Line(Ak.SteelDark), 1f);
                for (int i = 0; i < n; i++)
                {
                    float tx = x0 + i * (tw + 3);
                    p.Rect(tx + tw * 0.5f - 2, 14, 4, 12, Ak.SteelDark);
                    TankBack(tx, tw, 72, fluid, 0.92f);
                    Keith(tx + tw * 0.5f, F - 12 + Ak.Wave(t, 3f, i * 0.31f), 11, suit, i == n - 1 ? 1 : 0);
                    TankFront(tx, tw, 72, Ak.Steel);
                }
                // face = face = face
                float cx = CX - 8;
                p.Rect(cx - 21, 24, 42, 16, Wh, Line(Wh), 1.1f, 1.5f);
                for (int i = 0; i < 3; i++) { float fx = cx - 13 + i * 13; p.Circle(fx, 32, 4, Col.Hex(0xf5c9a2), Col.Hex(0x6a4430), 0.9f); p.Begin(); p.AddRect(fx - 2.4f, 33, 4.8f, 1.3f); p.Fill(Col.Hex(0x4a2f1c)); }
                p.Begin(); p.AddRect(cx - 8.4f, 30.6f, 3.6f, 1); p.AddRect(cx - 8.4f, 33, 3.6f, 1); p.AddRect(cx + 4.6f, 30.6f, 3.6f, 1); p.AddRect(cx + 4.6f, 33, 3.6f, 1); p.Fill(Ak.Ink);
                if (lv >= 4) Sign(cx - 9, 46, 18, 12, Ak.Hazard, Ak.Ink);
            }

            void MechArm(float x, float y, float len, float deg, Col k)
            {
                p.Save(); p.Translate(x, y); p.Rotate(deg);
                p.Begin(); p.AddLines(0, 0, 0, len); p.Stroke(Dk, 4.4f); p.Stroke(k, 2.4f);
                p.Begin(); p.AddCircle(0, 0, 2.4f); p.AddCircle(0, len * 0.5f, 2); p.Paint(Ak.SteelDark, Dk, 0.9f);
                p.Begin(); p.AddArc(0, len + 3, 3, 200, 520 - 180); p.Stroke(Dk, 1.6f);
                p.Restore();
            }

            void Cyber()
            {
                float cx = CX + 4;
                // the chair
                Col teal = Col.Hex(0x4f9a94);
                p.Begin(); p.AddLines(38, F - 12, 38, F + 1); p.AddLines(28, F + 2, 48, F + 2); p.Stroke(Dk, 3.4f); p.Stroke(Ak.Steel, 1.6f);
                p.Begin(); p.AddRoundPoly(3, 10, F - 34, 22, F - 38, 34, F - 16, 62, F - 16, 64, F - 10, 30, F - 9, 14, F - 20); p.Paint(teal, Line(teal), LW);
                p.Begin(); p.AddRect(22, F - 27, 3, 9, 1); p.AddRect(48, F - 19, 9, 3, 1); p.Fill(Dk);
                // surgical arm from the ceiling, with the attachment nobody wanted
                p.Rect(34, 3, 12, 6, Ak.SteelDark, Dk, 1.1f, 1);
                float sw = Ak.Wave(t, 2.6f) * 6;
                p.Begin(); p.AddLines(40, 9, 52 + sw, 28, 38, 46); p.Stroke(Dk, 5f); p.Stroke(Ak.SteelLight, 2.6f);
                p.Begin(); p.AddCircle(40, 9, 2.6f); p.AddCircle(52 + sw, 28, 2.6f); p.Paint(Ak.SteelDark, Dk, 0.9f);
                p.Save(); p.Translate(38, 46); p.Rotate(t * 300);
                p.Begin(); p.AddGear(0, 0, 6, 4.2f, 10); p.Paint(Ak.SteelLight, Dk, 0.9f); p.Restore();
                // wall of spare parts
                Rect2(cx - 28, 20, 56, 40, c.wallD.Light(0.06f));
                MechArm(cx - 19, 24, 22, 6, Ak.Steel); MechArm(cx - 6, 24, 26, -4, Ak.SteelLight); MechArm(cx + 7, 24, 20, 8, Ak.Gold);
                p.Begin(); p.AddLines(cx + 19, 24, cx + 19, 40, cx + 24, 52); p.Stroke(Dk, 5f); p.Stroke(Ak.Steel, 2.8f); p.Rect(cx + 20, 51, 8, 3.6f, Ak.SteelDark, Dk, 0.9f, 1);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddCircle(cx - 19 + i * 12.8f, 23, 1.5f); p.Fill(Dk);
                // the upgrade machine and the in-tray for consent forms
                Machine(W - 52, 42, 46, Col.Hex(0x7a6aa8), c.accent);
                Screen(W - 48, F - 60, 34, 12, c.accent, 3);
                float tx = W - 76;
                p.Begin(); p.AddPoly(tx, F - 4, tx + 18, F - 4, tx + 20, F - 8, tx - 2, F - 8); p.Paint(Ak.Steel, Dk, 1f);
                p.Begin(); p.AddLines(tx + 1, F - 8, tx + 6, F - 14, tx + 12, F - 8); p.AddLines(tx + 6, F - 14, tx + 6, F - 8); p.AddLines(tx + 3, F - 10.4f, tx + 9.4f, F - 10.4f); p.Stroke(Col.White.A(0.5f), 0.6f);  // cobweb
                if (lv >= 2) Crate(tx - 2, F - 14, 0.1f, Dk);
                if (lv >= 3) { Crate(66, F + 2, 15, Col.Hex(0x8a7a5a)); p.Begin(); p.AddLines(70, F - 13, 68, F - 22, 71, F - 26); p.AddLines(77, F - 13, 80, F - 20); p.Stroke(Dk, 3.4f); p.Stroke(Ak.Steel, 1.8f); }
                if (lv >= 4) Sign(cx - 52, 24, 16, 16, Ak.Hazard, Ak.Ink, 2);
            }

            void Vat(float x, float w, float h, Col goo)
            {
                p.Begin(); p.AddRoundPoly(2, x, F - h, x + w, F - h, x + w - 3, F + 1, x + 3, F + 1); p.Paint(Ak.SteelDark, Dk, LW);
                p.Ellipse(x + w * 0.5f, F - h, w * 0.5f, 3.6f, lampsOff ? goo.Dark(0.5f) : goo, Dk, 1.2f);
                p.Begin(); p.AddDrop(x + w * 0.24f, F - h + 12, 2.2f, 11); p.AddDrop(x + w * 0.7f, F - h + 8, 1.8f, 7); p.Fill(goo);
                float f = (t * 0.7f) % 1f; p.Begin(); p.AddCircle(x + w * 0.4f, F - h - 3 - f * 6, 1.8f * (1 - f) + 0.6f); p.AddCircle(x + w * 0.66f, F - h - 2 - ((f + 0.5f) % 1f) * 5, 1.4f); p.Fill(goo.Light(0.3f));
                p.Begin(); p.AddRect(x + 1, F - h * 0.5f, w - 2, 2); p.Fill(Dk.A(0.5f));
            }

            void RadLab()
            {
                Col goo = Col.Hex(0xd8f23a);
                Glow(36, F - 36, 34, goo, 0.16f);
                Vat(10, 30, 34, goo); Vat(44, 26, 26, goo);
                // lead-glass window on the hot cell
                float cx = CX + 6;
                p.Rect(cx - 27, 19, 54, 34, Ak.Hazard, Ak.HazardDark, 1.3f, 2);
                p.Begin(); for (float x = cx - 27; x < cx + 22; x += 9) { p.AddPoly(x + 1, 19, x + 5, 19, x + 2.4f, 22.5f, x - 1.6f, 22.5f); p.AddPoly(x + 4, 53, x + 8, 53, x + 10.6f, 49.5f, x + 6.6f, 49.5f); } p.Fill(Ak.HazardDark);
                p.Rect(cx - 23, 23, 46, 26, Col.Hex(0x1c3020), Dk, 1.2f, 1.5f);
                if (!lampsOff) p.Circle(cx, 36, 10 * Pulse(1.2f, 0.8f), goo.A(0.4f));
                Trefoil(cx, 36, 7.5f, lampsOff ? Dk : goo);
                p.Begin(); p.AddArc(cx - 14, 31, 5, 190, 260); p.Stroke(Col.White.A(0.35f), 1.4f);
                // barrels and the geiger counter
                Barrel(W - 46, F + 1, 17, 24, Ak.Hazard, true); Barrel(W - 27, F + 1, 17, 24, Ak.Hazard, true);
                if (lv >= 2) Barrel(W - 37, F - 23, 17, 22, Ak.Hazard.Dark(0.1f), true);
                Rect2(W - 68, 28, 18, 22, Col.Hex(0xe8d44a));
                float rx = W - 59, ry = 38, a = -60 + (lampsOff ? 0 : Ak.Wave(t, 0.13f) * 16 + Ak.Wave(t, 1.7f) * 30);
                p.Circle(rx, ry, 6, Wh, Dk, 1f); p.Begin(); p.MoveTo(rx, ry + 2); p.LineTo(rx + 5 * Ak.Sin(a), ry + 2 - 5 * Ak.Cos(a)); p.Stroke(Ak.Red, 1f);
                p.Begin(); p.AddRect(W - 65, 46, 12, 1.6f); p.Fill(Dk);
                // the puddle nobody admits to
                p.Ellipse(W - 86, F + 7, 12, 2.6f, goo.A(lampsOff ? 0.3f : 0.7f));
                Sign(74, 26, 16, 16, Ak.Hazard, Ak.Ink, 1);
                if (lv >= 3) { p.Begin(); p.AddLines(76, F + 2, 76, F - 30); p.Stroke(Dk, 2f); p.Begin(); p.AddRoundPoly(3, 70, F - 30, 82, F - 30, 84, F - 52, 68, F - 52); p.Paint(Col.Hex(0xe8e04a), Line(Col.Hex(0xe8e04a)), 1.2f); p.Rect(71, F - 47, 10, 6, Col.Hex(0x1c2a30), Dk, 0.9f, 2); }
                if (lv >= 4) { Pipe(12, 8, W - 8, Ak.Hazard.Dark(0.2f), 3.4f); Valve(30, 14, 5.5f, Ak.Red); }
            }

            void Breeding()
            {
                Col pink = Col.Hex(0xff8fb8);
                p.Rect(2, 3, W - 4, 93, pink.A(lampsOff ? 0 : 0.09f));
                // swags
                p.Begin(); p.AddBlob(0.5f, 2, 3, 40, 3, 34, 13, 14, 20, 2, 34); p.AddBlob(0.5f, W - 2, 3, W - 40, 3, W - 34, 13, W - 14, 20, W - 2, 34); p.Paint(Col.Hex(0x9a2a4a), Col.Hex(0x4a0f20), 1.2f);
                // neon heart
                float cx = CX;
                Glow(cx, 36, 17, pink, 0.2f);
                p.Begin(); p.AddHeart(cx, 36, 11); p.Stroke(lampsOff ? Dk : pink.Light(0.3f), 2.2f);
                // nests, and two specimens pretending not to notice each other
                float lx = 40, rx = W - 40;
                p.Ellipse(lx, F - 2, 30, 7, Col.Hex(0xb84a8a), Col.Hex(0x4a1438), LW); p.Ellipse(rx, F - 2, 30, 7, Col.Hex(0x8a4ab8), Col.Hex(0x38144a), LW);
                Alien(lx, F - 5, 12, 170, 2); Alien(rx, F - 5, 12, 320, 1);
                // each is looking away: paint the pupils again, pointedly averted
                p.Begin(); p.AddRect(lx - 9, F - 20, 18, 6.5f); p.Fill(Col.Hsl(170, 0.55f, 0.56f));
                p.Begin(); p.AddCircle(lx - 4.6f, F - 16.6f, 3.6f); p.AddCircle(lx + 4.6f, F - 16.6f, 3.6f); p.Paint(Col.White, Col.Hsl(185, 0.5f, 0.2f), 0.8f);
                float gl = Math.Abs(Ak.Wave(t, 5f)) > 0.9f ? 1.6f : -1.6f;
                p.Begin(); p.AddCircle(lx - 4.6f + gl, F - 16.6f, 1.7f); p.AddCircle(lx + 4.6f + gl, F - 16.6f, 1.7f); p.Fill(Ak.Ink);
                // smooth jazz
                float sx = cx + 30;
                Rect2(sx, 24, 14, 18, Ak.WoodDark); p.Begin(); p.AddCircle(sx + 7, 30, 3); p.AddCircle(sx + 7, 37.4f, 2); p.Paint(Dk, Col.Hex(0x0b0e12), 0.8f);
                if (!lampsOff)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float f = (t * 0.3f + i * 0.5f) % 1f, nx = sx + 18 + f * 12 + Ak.Sin(f * 500) * 2, ny = 28 - f * 14;
                        p.Circle(nx, ny, 1.8f, pink.A(1 - f)); p.Begin(); p.AddLines(nx + 1.6f, ny, nx + 1.6f, ny - 6, nx + 4.4f, ny - 5); p.Stroke(pink.A(1 - f), 1.1f);
                    }
                }
                // a rose, a lava lamp, a candle
                float vx = lx + 36;
                p.Begin(); p.AddLines(vx, F - 9, vx + 1, F - 22); p.Stroke(Col.Hex(0x3f8a34), 1.3f);
                p.Circle(vx + 1, F - 24, 3.2f, Ak.Red, Col.Hex(0x5a120e), 0.9f);
                p.Begin(); p.AddRoundPoly(1, vx - 3, F - 9, vx + 3, F - 9, vx + 2, F + 1, vx - 2, F + 1); p.Paint(Col.Hex(0xbfe9ff, 0.85f), Line(Ak.Steel), 0.9f);
                float lvx = rx - 38;
                p.Begin(); p.AddRoundPoly(1.5f, lvx - 4, F - 6, lvx + 4, F - 6, lvx + 2.6f, F - 26, lvx - 2.6f, F - 26); p.Paint(Col.Hex(0xff8a3d, lampsOff ? 0.4f : 0.9f), Dk, 1f);
                p.Begin(); p.AddCircle(lvx, F - 12 - Math.Abs(Ak.Wave(t, 4f)) * 6, 1.8f); p.AddCircle(lvx + 0.6f, F - 20, 1.3f); p.Fill(Ak.Hazard);
                p.Rect(lvx - 5, F - 6, 10, 7, Ak.SteelDark, Dk, 1f, 1);
                if (lv >= 2) { p.Rect(cx - 48, 44, 3.4f, 8, Wh, Line(Wh), 0.7f); p.Begin(); p.AddDrop(cx - 46.3f, 44, 1.6f, 5 * Pulse(0.3f, 0.7f)); p.Fill(Ak.Hazard); p.Rect(cx - 51, 52, 9.4f, 2, Ak.Gold); }
                if (lv >= 3)
                {
                    // results
                    float ex = rx + 30;
                    p.Begin(); p.AddRoundPoly(2, ex - 8, F - 6, ex + 8, F - 6, ex + 6, F + 2, ex - 6, F + 2); p.Paint(Ak.Wood, Ak.WoodDark.Dark(0.4f), 1.1f);
                    p.Ellipse(ex, F - 11, 5, 6.6f, Col.Hex(0xd8f0c8), Col.Hex(0x4a6a3a), 1.1f);
                    p.Begin(); p.AddCircle(ex - 1.6f, F - 12, 1.2f); p.AddCircle(ex + 2, F - 9, 1); p.Fill(Col.Hex(0x8ab86a));
                }
                if (lv >= 4) Sign(cx - 30, 50, 14, 12, pink, Col.White, 6);
            }

            void Interro()
            {
                float x = W * 0.33f;
                // one lamp
                p.Begin(); p.AddLines(x, 3, x, 26); p.Stroke(Dk, 1.4f);
                if (!lampsOff) { p.Begin(); p.AddPoly(x - 7, 33, x + 7, 33, x + 34, F + 4, x - 34, F + 4); p.Fill(Col.Hex(0xfff2b0, 0.16f)); }
                p.Begin(); p.AddPoly(x - 3, 26, x + 3, 26, x + 9, 34, x - 9, 34); p.Paint(Col.Hex(0x3f8a6a), Dk, 1.2f);
                p.Circle(x, 35, 2.6f, lampsOff ? Dk : Col.Hex(0xfff2b0));
                // a very small table, two chairs
                Desk(x - 8, 16, 17, Ak.Steel);
                p.Rect(x - 5, F - 24, 7, 4, Dk, Col.Hex(0x0b0e12), 0.9f, 1); p.Begin(); p.AddCircle(x - 3.2f, F - 22, 1); p.AddCircle(x + 0.2f, F - 22, 1); p.Fill(Ak.Steel);
                Mug(x + 5, F - 20, Wh);
                Chair(x - 24, Ak.SteelDark, true); Chair(x + 24, Ak.SteelDark, false);
                // the interviewee
                Alien(x + 23.4f, F - 11, 8, 95, 2, true);
                // where did you park: an artist's impression
                Screen(12, 22, 30, 22, Col.Hex(0xcfd8dd), 5);
                p.Circle(27, 23, 1.6f, Ak.Red);
                // one-way mirror; the observers think it works both ways
                float mx = W - 86;
                Rect2(mx, 22, 72, 34, Col.Hex(0x1c2a34));
                p.Begin(); p.AddCircle(mx + 20, 41, 6.4f); p.AddRoundPoly(4, mx + 9, 56, mx + 31, 56, mx + 28, 47, mx + 12, 47); p.AddCircle(mx + 46, 39, 6.4f); p.AddRoundPoly(4, mx + 35, 56, mx + 57, 56, mx + 54, 45, mx + 38, 45); p.Fill(Col.Hex(0x0d151b));
                p.Begin(); p.AddRect(mx + 55, 44, 5, 5, 1); p.Fill(Col.Hex(0x0d151b));
                p.Begin(); p.AddPoly(mx + 6, 24, mx + 16, 24, mx + 6, 44); p.AddPoly(mx + 58, 24, mx + 64, 24, mx + 50, 54, mx + 46, 54); p.Fill(Col.White.A(0.09f));
                if (lv >= 2) { p.Begin(); p.AddLines(W - 12, 60, W - 12, 68); p.Stroke(Dk, 1f); p.Circle(W - 12, 60, 2.4f, lampsOff ? Dk : Ak.Red); }
                if (lv >= 3) { Box(W - 40, F - 22, 26, 23, Ak.SteelLight, 1.5f); p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(W - 37, F - 19 + i * 7, 20, 5, 0.8f); p.Stroke(Dk, 0.9f); p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(W - 30, F - 17.4f + i * 7, 6, 1.6f); p.Fill(Dk); }
                if (lv >= 4) { Sign(mx + 10, 62, 20, 11, Ak.Hazard, Ak.Ink); }
            }

            void AiResearch()
            {
                Col red = Col.Hex(0xff3b2f);
                // the prisoner: a hostile core under glass
                float dx = 16, dw = 50, cxd = dx + dw * 0.5f;
                Glow(cxd, F - 44, 30, red, 0.12f);
                Box(dx - 2, F - 16, dw + 4, 17, Dk, 2);
                p.Begin(); p.AddRect(dx + 2, F - 12, dw - 4, 2.6f); p.Fill(Ak.Hazard);
                float bob = Ak.Wave(t, 2.6f) * 1.5f, cy = F - 40 + bob;
                p.Begin(); p.AddLines(cxd - 8, cy + 8, cxd - 16, F - 16); p.AddLines(cxd + 8, cy + 8, cxd + 16, F - 16); p.AddLines(cxd, cy - 12, cxd, F - 72); p.Stroke(Ak.SteelDark, 1.6f);
                p.Begin(); p.AddNgon(cxd, cy, 13, 6, 0); p.Paint(Col.Hex(0x2a2f38), Col.Hex(0x0b0d12), 1.6f);
                p.Circle(cxd, cy, 7, Col.Hex(0x2a0a0a), Col.Hex(0x0b0d12), 1f);
                p.Circle(cxd + Ak.Wave(t, 3.4f) * 2, cy, lampsOff ? 2 : 4, red); p.Circle(cxd + Ak.Wave(t, 3.4f) * 2 - 1.2f, cy - 1.2f, 1, Col.Hex(0xffe0b0));
                p.Begin(); p.MoveTo(cxd - 10, cy - 8.6f); p.LineTo(cxd + 9, cy - 4.6f); p.Stroke(Col.Hex(0x0b0d12), 2f);
                p.Begin(); p.MoveTo(dx, F - 16); p.LineTo(dx, F - 54); p.CubicTo(dx, F - 84, dx + dw, F - 84, dx + dw, F - 54); p.LineTo(dx + dw, F - 16); p.Close(); p.Paint(Col.White.A(0.07f), Col.White.A(0.5f), 1.4f);
                p.Begin(); p.AddArc(cxd - 6, F - 56, 14, 190, 250); p.Stroke(Col.White.A(0.4f), 1.6f);
                p.Rect(cxd - 4, F - 12.6f, 8, 7, Ak.Gold, Col.Hex(0x7a5310), 1f, 1); p.Begin(); p.AddArc(cxd, F - 12.6f, 2.6f, 180, 360); p.Stroke(Col.Hex(0x7a5310), 1.5f);
                // cables to the people studying it
                Cable(Dk, dx + dw + 2, F - 6, CX - 10, F + 9, CX + 30, F + 9, W - 66, F - 2);
                Desk(W - 72, 62, 22, Ak.Steel);
                Screen(W - 68, F - 46, 26, 20, red, 6); Screen(W - 40, F - 44, 26, 18, red, 3);
                p.Rect(W - 60, F - 26.6f, 10, 1.6f, Dk); p.Rect(W - 32, F - 26.6f, 10, 1.6f, Dk);
                Mug(W - 14, F - 25, Wh);
                // in case of emergency
                float cx = CX + 8;
                p.Rect(cx - 15, 22, 30, 16, Ak.Red, Col.Hex(0x5a120e), 1.3f, 1.5f);
                p.Rect(cx - 13, 24, 26, 12, Col.White.A(0.2f));
                p.Begin(); p.AddLines(cx - 10, 33, cx + 8, 27); p.Stroke(Ak.WoodDark, 2f);
                p.Begin(); p.AddPoly(cx + 4, 25, cx + 11, 24, cx + 12, 31, cx + 7, 30); p.Paint(Ak.SteelLight, Dk, 0.8f);
                // DO NOT CONNECT TO THE INTERNET
                Sign(cx - 14, 44, 28, 14, Wh, Ak.Red);
                if (lv >= 2) { p.Begin(); p.AddPoly(cx - 7, 73, cx + 7, 73, cx, 62); p.Paint(Ak.Hazard, Ak.HazardDark, 1.1f); p.Begin(); p.AddRect(cx - 0.8f, 65.5f, 1.6f, 4); p.AddRect(cx - 0.8f, 70.4f, 1.6f, 1.4f); p.Fill(Ak.Ink); }
                if (lv >= 3) Rack(W - 22, 16, 44, red.Lerp2(Ak.Hazard), 1);
                if (lv >= 4) { Screen(dx + dw + 8, 20, 22, 16, red, 1); }
            }

            void Server()
            {
                int n = lv >= 3 ? 3 : 2; float rw = 21;
                for (int i = 0; i < n; i++) { Rack(8 + i * (rw + 2), rw, 72 - (i == 2 ? 6 : 0), c.accent, i); Rack(W - 8 - rw - i * (rw + 2), rw, 72 - (i == 2 ? 6 : 0), Col.Hex(0x7de8ff), i + 3); }
                // cable trays
                p.Rect(6, 10, W - 12, 3.4f, Ak.SteelDark, Line(Ak.SteelDark), 1f);
                p.Begin(); p.AddCurve(20, 13, 50, 22, 80, 16, CX, 24, W - 80, 15, W - 50, 22, W - 20, 13); p.Stroke(Ak.Blue, 1.6f);
                p.Begin(); p.AddCurve(30, 13, 60, 18, 90, 24, CX + 10, 17, W - 70, 22, W - 30, 13); p.Stroke(Ak.Hazard, 1.6f);
                p.Begin(); p.AddCurve(14, 13, 44, 17, 70, 13); p.AddCurve(W - 14, 13, W - 44, 18, W - 70, 13); p.Stroke(Ak.Red, 1.6f);
                // cooling fan
                float cx = CX;
                p.Circle(cx, 44, 15, Dk, Col.Hex(0x0b0e12), 1.6f);
                p.Save(); p.Translate(cx, 44); p.Rotate(lampsOff ? 20 : t * 400);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddEllipseRot(7 * Ak.Cos(i * 90), 7 * Ak.Sin(i * 90), 6, 2.8f, i * 90 + 30); p.Fill(Ak.Steel);
                p.Restore();
                p.Circle(cx, 44, 2.6f, Ak.SteelLight);
                p.Begin(); p.AddCircle(cx, 44, 15); p.AddCircle(cx, 44, 9); p.MoveTo(cx - 15, 44); p.LineTo(cx + 15, 44); p.MoveTo(cx, 29); p.LineTo(cx, 59); p.Stroke(Col.Hex(0x0b0e12, 0.7f), 0.9f);
                // "the lads": a framed group photograph of the racks
                Rect2(cx - 38, 30, 16, 13, Ak.Gold); p.Rect(cx - 36, 32, 12, 9, Col.Hex(0x2a323b));
                p.Begin(); p.AddRect(cx - 34.6f, 34, 2.4f, 6); p.AddRect(cx - 31.2f, 34, 2.4f, 6); p.AddRect(cx - 27.8f, 34, 2.4f, 6); p.Fill(c.accent);
                // a sticky note with a smile on it
                p.Begin(); p.AddRectRot(8 + rw * 0.5f, F - 60, 8, 8, -6); p.Paint(Ak.Hazard, Col.Hex(0x8a6a08), 0.7f);
                p.Begin(); p.AddArc(8 + rw * 0.5f, F - 60, 2.2f, 20, 160); p.Stroke(Ak.Ink, 0.8f); p.Begin(); p.AddCircle(8 + rw * 0.5f - 1.4f, F - 61.4f, 0.6f); p.AddCircle(8 + rw * 0.5f + 1.4f, F - 61.4f, 0.6f); p.Fill(Ak.Ink);
                if (lv >= 2 && !lampsOff) { p.Begin(); p.AddRect(CX - 24, F + 4, 12, 4); p.AddRect(CX + 12, F + 4, 12, 4); p.Fill(Col.Hex(0x7de8ff, 0.3f)); }
                if (lv >= 4) Screen(cx + 22, 30, 18, 13, c.accent, 7);
            }

            void Forbidden()
            {
                Col vio = Col.Hex(0xb06fd8);
                p.Rect(2, 3, W - 4, 93, vio.A(lampsOff ? 0 : 0.1f));
                float cx = CX;
                // the door, which really is trying
                Door(cx - 18, 36, 60, Col.Hex(0x3a424c));
                p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(cx - 21, F - 50 + i * 16, 42, 4, 1); p.Paint(Ak.Steel, Dk, 1f);
                p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(cx - 4 + (i - 1) * 9, F - 49 + i * 16, 7, 6, 1); p.Paint(Ak.Gold, Col.Hex(0x7a5310), 0.9f);
                Tape(cx - 18, F - 58, cx + 18, F - 6);
                p.Rect(cx - 9, F - 74, 18, 10, Ak.Hazard, Ak.HazardDark, 1.1f, 1.5f);
                p.Begin(); p.AddCircle(cx, F - 70, 2.6f); p.AddRect(cx - 1.6f, F - 68.4f, 3.2f, 2.4f); p.Fill(Ak.Ink);
                // and its doormat
                p.Begin(); p.AddPoly(cx - 22, F + 12, cx + 22, F + 12, cx + 18, F + 4.5f, cx - 18, F + 4.5f); p.Paint(Col.Hex(0xb08a52), Col.Hex(0x4a3418), 1.1f);
                p.Begin(); p.AddRect(cx - 12, F + 6.6f, 5, 2.6f); p.AddRect(cx - 5.6f, F + 6.6f, 3.6f, 2.6f); p.AddRect(cx - 0.6f, F + 6.6f, 4.4f, 2.6f); p.AddRect(cx + 5.2f, F + 6.6f, 6.6f, 2.6f); p.Fill(Col.Hex(0x4a3418));
                // left: something with too many suckers
                TankBack(14, 46, 76, vio, 0.9f);
                float w1 = Ak.Wave(t, 2.8f) * 4;
                p.Begin(); p.AddTaper(9, 2.4f, 1, 37, F - 4, 30 + w1, F - 26, 42 - w1, F - 44, 34 + w1, F - 60); p.Paint(Col.Hex(0xe86fa8), Col.Hex(0x6a1c44), 1.3f);
                p.Begin(); p.AddCircle(35 + w1 * 0.4f, F - 18, 1.6f); p.AddCircle(35, F - 30, 1.5f); p.AddCircle(39 - w1 * 0.5f, F - 42, 1.3f); p.Fill(Col.Hex(0xffc0dc));
                TankFront(14, 46, 76, Ak.SteelDark);
                // a brain in a jar, wired up and having ideas
                float bx = 80;
                Box(bx - 12, F - 20, 24, 21, c.wallD.Light(0.1f), 1.5f);
                p.Rect(bx - 9, F - 40, 18, 20, Col.Hex(0xc8f5b0, 0.5f), Line(Ak.Steel), 1.2f, 4);
                p.Begin(); p.AddBlob(0.5f, bx - 6, F - 27, bx - 5, F - 34, bx, F - 36, bx + 5, F - 34, bx + 6, F - 27, bx, F - 24); p.Paint(Ak.Pink, Col.Hex(0x8e3c58), 1f);
                p.Begin(); p.AddCurve(bx, F - 36, bx - 1, F - 31, bx + 1, F - 26); p.Stroke(Col.Hex(0x8e3c58), 0.8f);
                Cable(Ak.Red, bx - 4, F - 40, bx - 10, F - 52, bx - 22, F - 56); Cable(Ak.Blue, bx + 4, F - 40, bx + 14, F - 54, bx + 30, F - 52);
                // right: coils, arcs and a switch you should not throw
                float tx = W - 52;
                for (int i = 0; i < 2; i++)
                {
                    float x = tx + i * 30, h = 58 - i * 16;
                    Box(x - 8, F - 8, 16, 9, Dk, 1.5f);
                    p.Rect(x - 3.4f, F - h, 6.8f, h - 8, Col.Hex(0xb9783a), Col.Hex(0x4a2a10), 1.1f);
                    p.Begin(); for (float y = F - h + 3; y < F - 10; y += 4) { p.MoveTo(x - 3.4f, y); p.LineTo(x + 3.4f, y + 1.6f); } p.Stroke(Col.Hex(0x4a2a10, 0.7f), 0.8f, false);
                    p.Ellipse(x, F - h - 3, 10 - i * 2, 4.4f, Ak.SteelLight, Dk, 1.2f);
                }
                if (!lampsOff)
                {
                    int st = (int)Math.Floor(t * 8); float j = ((st * 37) % 9 - 4);
                    p.Begin(); p.AddLines(tx + 8, F - 61, tx + 14, F - 56 + j, tx + 19, F - 52 - j, tx + 24, F - 46); p.AddLines(tx - 6, F - 64, tx - 16, F - 70 + j, tx - 22, F - 62); p.Stroke(Col.Hex(0xe0c8ff), 1.4f);
                    Glow(tx, F - 61, 12, vio, 0.25f);
                }
                Rect2(W - 100, 30, 18, 24, Dk);
                p.Begin(); p.AddLines(W - 91, 48, W - 84, 32); p.Stroke(Col.Hex(0x0b0e12), 3.4f); p.Stroke(Ak.Gold, 1.8f); p.Circle(W - 84, 32, 2.6f, Ak.Red, Col.Hex(0x5a120e), 0.9f);
                // flasks
                Desk(W - 112, 30, 16, Ak.SteelDark);
                for (int i = 0; i < 3; i++) { float fx = W - 106 + i * 9; Col k = i == 0 ? Ak.Red : i == 1 ? Ak.Glow : Ak.Blue; p.Begin(); p.AddPoly(fx - 3.6f, F - 19, fx + 3.6f, F - 19, fx + 1, F - 25, fx + 1, F - 28, fx - 1, F - 28, fx - 1, F - 25); p.Paint(k.A(0.9f), Dk, 0.9f); }
                if (lv >= 3)
                {
                    // a crate. It blinks.
                    Crate(cx - 76, F + 2, 22, Col.Hex(0x8a6a3a));
                    p.Rect(cx - 73, F - 14, 16, 3.6f, Col.Hex(0x0b0e12));
                    if (lampsOff || !(t > 0 && (t % 3.1f) > 2.9f)) { p.Begin(); p.AddCircle(cx - 68.6f, F - 12.2f, 1.3f); p.AddCircle(cx - 62.6f, F - 12.2f, 1.3f); p.Fill(Ak.Hazard); }
                }
                if (lv >= 4)
                {
                    // a cube from somewhere else, turning
                    float qx = cx + 50, qy = 32 + Ak.Wave(t, 3f) * 2;
                    Glow(qx, qy, 12, vio, 0.25f);
                    p.Begin(); p.AddNgon(qx, qy, 8, 4, t * 40); p.AddNgon(qx, qy, 5, 4, -t * 60 + 20); p.Stroke(Col.Hex(0xe0c8ff), 1.3f);
                }
            }

            void Portal()
            {
                float cx = CX, cy = 49, R = 41;
                Col vio = Col.Hex(0x8a5fe0), cyan = Col.Hex(0x5af0ff);
                // dais
                p.Begin(); p.AddPoly(cx - 60, F + 3, cx + 60, F + 3, cx + 50, F - 7, cx - 50, F - 7); p.Paint(Ak.SteelDark, Dk, LW);
                p.Rect(cx - 50, F - 7, 100, 2.6f, Ak.Hazard);
                Glow(cx, cy, R + 12, vio, 0.14f);
                // the gateway
                p.Circle(cx, cy, R, Ak.Steel, Dk, 2f);
                p.Begin(); p.AddRingSeg(cx, cy, R - 4, R, 200, 250); p.AddRingSeg(cx, cy, R - 4, R, 290, 340); p.Fill(Ak.SteelLight);
                p.Circle(cx, cy, R - 8, lampsOff ? Col.Hex(0x10121a) : Col.Hex(0x241538), Dk, 1.4f);
                if (!lampsOff)
                {
                    // on the other side: Birmingham, in the rain
                    float r = R - 9.5f;
                    p.Begin(); p.AddSector(cx, cy, r, 20, 160); p.Fill(Col.Hex(0x4a5560));
                    p.Begin(); p.AddRect(cx - 18, cy - 4, 7, 16); p.AddRect(cx - 9, cy + 2, 6, 10); p.AddRect(cx + 9, cy - 1, 8, 13); p.AddRect(cx - 1.5f, cy - 10, 8, 22, 2.4f); p.AddRect(cx + 18, cy + 4, 6, 8); p.Fill(Col.Hex(0x6d7884));
                    p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(cx, cy - 7 + i * 5, 5, 1.4f); p.Fill(Col.Hex(0xfff2b0, 0.8f));
                    float f = (t * 1.4f) % 1f; p.Begin(); for (int i = 0; i < 7; i++) { float x = cx - 22 + i * 7.4f, y = cy - 24 + ((i * 13) % 9) * 2 + f * 9; p.MoveTo(x, y); p.LineTo(x - 1.6f, y + 5); } p.Stroke(Col.Hex(0xbfe9ff, 0.55f), 0.9f);
                    // shimmer
                    float rot = t * 50;
                    p.Begin(); p.AddArc(cx, cy, R - 12, rot, rot + 100); p.AddArc(cx, cy, R - 17, rot + 170, rot + 250); p.Stroke(cyan.A(0.7f), 1.8f);
                    p.Begin(); p.AddArc(cx, cy, R - 14.5f, -rot * 1.3f, -rot * 1.3f + 80); p.AddArc(cx, cy, R - 20, -rot * 1.3f + 150, -rot * 1.3f + 210); p.Stroke(Col.Hex(0xff6be0, 0.7f), 1.6f);
                    p.Circle(cx, cy, R - 8, vio.A(0.14f + 0.06f * Ak.Wave(t, 1.3f)));
                }
                // chevron lights round the ring
                int lit = (int)Math.Floor(t * 4) % 9;
                p.Begin(); for (int i = 0; i < 9; i++) if (i != lit || lampsOff) p.AddCircle(cx + (R - 4) * Ak.Cos(i * 40 - 90), cy + (R - 4) * Ak.Sin(i * 40 - 90), 2); p.Fill(lampsOff ? Dk : Ak.Hazard.Dark(0.3f));
                if (!lampsOff) p.Circle(cx + (R - 4) * Ak.Cos(lit * 40 - 90), cy + (R - 4) * Ak.Sin(lit * 40 - 90), 2.4f, Col.Hex(0xfff2b0));
                // dialling console and its lever
                Console(16, 58, 36, c.wall.Light(0.18f), c.accent, 2);
                Cable(Dk, 74, F - 3, 96, F + 8, cx - 62, F + 2);
                // capacitors
                for (int i = 0; i < 2; i++)
                {
                    float x = W - 30 + i * 14, h = 62 - i * 12;
                    p.Begin(); for (float y = F - h; y < F - 4; y += 7) p.AddRect(x - 5, y, 10, 5.4f, 2.4f); p.Paint(Col.Hex(0x4f7ac8), Line(Col.Hex(0x4f7ac8)), 1f);
                    p.Circle(x, F - h - 4, 3.6f, lampsOff ? Dk : cyan, Dk, 1f); Glow(x, F - h - 4, 7, cyan, 0.25f);
                }
                // arrivals board, luggage, umbrella
                Screen(W - 92, 16, 46, 15, Ak.Hazard, 0);
                float lx = W - 92;
                p.Begin(); p.AddLines(lx, F + 2, lx + 34, F + 2); p.AddLines(lx + 32, F + 2, lx + 36, F - 26); p.Stroke(Dk, 2.6f); p.Stroke(Ak.Steel, 1.2f);
                Box(lx + 2, F - 15, 26, 15, Col.Hex(0x8a5a34), 2); Box(lx + 6, F - 26, 18, 11, Ak.Red, 2);
                p.Begin(); p.AddRect(lx + 12, F - 17.4f, 6, 2.6f, 1); p.AddRect(lx + 12, F - 28.4f, 6, 2.6f, 1); p.Fill(Dk);
                p.Begin(); p.AddCircle(lx + 4, F + 3, 2.2f); p.AddCircle(lx + 28, F + 3, 2.2f); p.Fill(Ak.Ink);
                if (lv >= 2) { float ux = lx - 10; p.Begin(); p.AddLines(ux, F + 1, ux + 3, F - 30); p.Stroke(Dk, 1.6f); p.Begin(); p.AddPoly(ux - 2.4f, F - 4, ux + 2.4f, F - 4, ux + 4.6f, F - 26, ux + 1.4f, F - 26); p.Paint(Col.Hex(0x3f6fa8), Dk, 1f); p.Begin(); p.AddArc(ux + 5.4f, F - 30, 2.4f, 180, 400); p.Stroke(Ak.WoodDark, 1.6f); }
                if (lv >= 3) { Screen(20, 18, 30, 20, cyan, 4); Rack(80, 15, 40, cyan); }
                if (lv >= 4) { Sign(W - 40, 36, 20, 12, Wh, Ak.Blue, 4); }
            }

            // =============================================================== military

            void Security()
            {
                int rows = lv >= 3 ? 3 : 2;
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < 3; i++)
                    {
                        bool odd = i == 1 && j == rows - 1;
                        Screen(13 + i * 29, 11 + j * 16.5f, 27, 15, odd ? c.accent : Col.Hex(0xa8c8d8), odd ? 9 : 5, i + j * 3);
                    }
                // desk: mug, doughnut, feet-shaped scuffs
                Desk(8, 50, 17, Ak.Wood);
                Mug(18, F - 20, Wh);
                p.Begin(); p.AddRingSeg(34, F - 21.4f, 1.3f, 3.8f, 0, 360); p.Paint(Ak.Pink, Col.Hex(0x9b2f4c), 0.9f);
                p.Rect(42, F - 23, 13, 3, Dk, Col.Hex(0x0b0e12), 0.8f, 1);
                // hook with the hat and the torch
                float hx = W - 22;
                p.Rect(hx - 10, F - 36, 20, 2.6f, Ak.WoodDark);
                p.Begin(); p.AddSector(hx - 4, F - 30, 5.6f, 180, 360); p.AddRect(hx - 11, F - 30.6f, 14, 2.4f, 1.2f); p.Paint(Col.Hex(0x2a3a5a), Col.Hex(0x0b0e12), 1f);
                p.Circle(hx - 4, F - 33, 1.5f, Ak.Gold);
                p.Rect(hx + 4, F - 33, 3.4f, 13, Dk, Col.Hex(0x0b0e12), 0.9f, 1); p.Rect(hx + 3.2f, F - 35, 5, 3.6f, Ak.Hazard, Dk, 0.8f, 1);
                Chair(64, Col.Hex(0x4a5560), false);
                if (lv >= 2) Sign(W - 32, F - 56, 20, 12, Ak.Hazard, Ak.Ink);
                if (lv >= 4) { Box(W - 30, F - 16, 20, 17, Ak.SteelDark, 1.5f); p.Circle(W - 20, F - 8, 3.4f, Ak.Steel, Dk, 1f); }
            }

            void Rifle(float x, float y, float len, Col stock)
            {
                p.Begin(); p.AddRect(x + len * 0.26f, y - 1, len * 0.74f, 2); p.AddRect(x + len * 0.3f, y - 2.4f, len * 0.3f, 4.2f, 1); p.AddRect(x + len * 0.46f, y + 1, 2.6f, 4.4f, 1); p.Fill(Col.Hex(0x1a1e24));
                p.Begin(); p.AddPoly(x, y - 1, x + len * 0.3f, y - 2, x + len * 0.3f, y + 1.8f, x, y + 4); p.Paint(stock, Line(stock), 0.8f);
            }

            void Armoury()
            {
                float bx = 10, bw = lv >= 2 ? 104 : 80;
                Rect2(bx, 17, bw, 46, c.wallD.Light(0.05f));
                int rows = lv >= 3 ? 4 : 3;
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < (bw > 90 ? 3 : 2); i++)
                        Rifle(bx + 5 + i * 33 + (j % 2) * 3, 24 + j * (38f / rows + 1.6f), 27, j == 1 ? Col.Hex(0x4f5b3a) : Ak.Wood);
                p.Begin(); for (int j = 0; j < rows; j++) { float y = 24 + j * (38f / rows + 1.6f) + 4.4f; p.MoveTo(bx + 2, y); p.LineTo(bx + bw - 2, y); } p.Stroke(Dk.A(0.6f), 1f);
                // armour on stands
                for (int i = 0; i < 2; i++)
                {
                    float x = W - 56 + i * 28; Col k = i == 0 ? Col.Hex(0x5f7a3a) : Col.Hex(0x59636e);
                    p.Begin(); p.AddLines(x, F + 2, x, F - 40); p.AddLines(x - 6, F + 2, x + 6, F + 2); p.Stroke(Dk, 2f);
                    p.Begin(); p.AddRoundPoly(2.5f, x - 10, F - 40, x + 10, F - 40, x + 8, F - 16, x - 8, F - 16); p.Paint(k, Line(k), LW);
                    p.Begin(); p.AddRect(x - 6, F - 34, 12, 2.6f); p.AddRect(x - 6, F - 29, 12, 2.6f); p.Fill(Line(k).A(0.5f));
                    p.Begin(); p.AddSector(x, F - 46, 8, 180, 360); p.Paint(k, Line(k), 1.3f); p.Rect(x - 9, F - 46.6f, 18, 2.6f, k.Dark(0.2f));
                }
                // ammunition
                Crate(12, F + 2, 18, Col.Hex(0x5f6f3a)); Crate(32, F + 2, 14, Col.Hex(0x6b7a44));
                p.Begin(); p.AddRect(15, F - 6, 12, 2.4f); p.Fill(Ak.Hazard);
                // the sign-out sheet. Last entry: Batman.
                float cx = bx + bw + 14;
                p.Rect(cx - 8, 28, 16, 22, Ak.Wood, Line(Ak.Wood), 1.1f, 1.5f); p.Rect(cx - 6.4f, 31, 12.8f, 17.6f, Wh);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(cx - 5, 33.6f + i * 3.4f, 10 - (i % 2) * 3, 1.2f); p.Fill(Col.Hex(0x59636e));
                p.Begin(); p.AddPoly(cx - 4, 47, cx - 2, 44.6f, cx, 46.4f, cx + 2, 44.6f, cx + 4, 47, cx + 2, 46.2f, cx, 47.6f, cx - 2, 46.2f); p.Fill(Ak.Ink);
                p.Rect(cx - 3, 26.6f, 6, 3, Ak.Steel);
                if (lv >= 4) { p.Begin(); p.AddRoundPoly(4, W - 86, F + 1, W - 70, F + 1, W - 68, F - 34, W - 88, F - 34); p.Paint(Col.Hex(0xbfe9ff, 0.35f), Col.Hex(0x4d6470), 1.3f); p.Rect(W - 86, F - 22, 16, 3, Ak.Ink.A(0.5f)); }
            }

            void Weapons()
            {
                float cx = CX;
                // the blueprint
                Rect2(cx - 30, 17, 60, 36, Col.Hex(0x2f5f9a));
                p.Begin(); p.AddRect(cx - 20, 30, 28, 8, 3); p.AddRect(cx + 8, 32, 14, 4); p.AddCircle(cx + 23.4f, 34, 3.4f); p.AddPoly(cx - 14, 38, cx - 7, 38, cx - 9, 48, cx - 16, 48); p.AddLines(cx - 24, 24, cx + 24, 24); p.AddLines(cx - 24, 22.4f, cx - 24, 25.6f); p.AddLines(cx + 24, 22.4f, cx + 24, 25.6f);
                p.Stroke(Col.White.A(0.85f), 1f);
                p.Begin(); p.AddCircle(cx + 23.4f, 34, 8); p.Stroke(Ak.Red, 1.2f);
                // bench: a ray gun, nearly
                Desk(8, 62, 22, Ak.Wood);
                p.Rect(12, F - 30, 9, 5, Ak.SteelDark, Dk, 1f, 1);
                p.Begin(); p.AddRoundPoly(2, 22, F - 38, 46, F - 38, 46, F - 30, 22, F - 30); p.Paint(Ak.Red, Col.Hex(0x5a120e), 1.2f);
                p.Begin(); p.AddRect(46, F - 36, 12, 4); p.AddPoly(26, F - 30, 33, F - 30, 31, F - 25, 25, F - 25); p.Paint(Ak.SteelLight, Dk, 1f);
                p.Begin(); p.AddRect(49, F - 38, 2, 8); p.AddRect(53.4f, F - 38, 2, 8); p.Fill(Ak.Gold);
                p.Circle(60, F - 34, 2.6f, lampsOff ? Dk : c.accent);
                Cable(Ak.Blue, 30, F - 38, 28, F - 44, 34, F - 46); Cable(Ak.Hazard, 38, F - 38, 42, F - 45, 38, F - 48);
                Crate(72, F + 2, 14, Ak.Hazard); p.Begin(); p.AddBolt(79, F - 5, 5, 8); p.Fill(Ak.Ink);
                // press, and evidence of an earlier test
                Machine(W - 56, 46, 48, Col.Hex(0x5a6a5a), c.accent);
                Valve(W - 20, F - 54, 6, Ak.Red);
                p.Begin(); p.AddStar(W - 40, 30, 15, 8, 9, 10); p.Fill(Col.Hex(0x0b0d12, 0.5f));
                p.Begin(); p.AddStar(W - 40, 30, 17, 10, 9, 10); p.Stroke(Wh.A(0.45f), 0.9f);
                // fire extinguisher (empty)
                float ex = W - 68;
                p.Rect(ex - 3.4f, F - 20, 6.8f, 21, Ak.Red, Col.Hex(0x5a120e), 1.1f, 2.4f); p.Rect(ex - 1.4f, F - 23.4f, 2.8f, 4, Dk);
                p.Begin(); p.AddCurve(ex + 1, F - 22, ex + 6, F - 22, ex + 6, F - 12); p.Stroke(Dk, 1.4f);
                if (lv >= 3) { Rifle(cx - 60, 24, 24, Ak.Wood); Rifle(cx - 60, 34, 24, Col.Hex(0x4f5b3a)); }
                if (lv >= 4) Sign(cx - 58, 44, 16, 14, Ak.Hazard, Ak.Ink, 2);
            }

            void Training()
            {
                // punch bag
                float bx = 30, sw = Ak.Wave(t, 1.7f) * 5;
                p.Save(); p.Translate(bx, 3); p.Rotate(sw);
                p.Begin(); p.AddLines(0, 0, 0, 20); p.Stroke(Dk, 1.6f);
                p.Rect(-8, 20, 16, 38, Col.Hex(0x9a3a2a), Col.Hex(0x3a120a), LW, 7);
                p.Begin(); p.AddRectRot(-1, 42, 12, 4, -14); p.AddRectRot(1, 44, 12, 4, 20); p.Fill(Ak.Steel.A(0.9f));
                p.Restore();
                // crash mat
                p.Rect(8, F - 6, 58, 8, Col.Hex(0x3f6fd8), Col.Hex(0x14244a), LW, 2); p.Rect(8, F - 3.6f, 58, 1.6f, Col.Hex(0x14244a, 0.5f));
                // wall bars
                float cx = CX - 4;
                p.Begin(); p.AddLines(cx - 15, 14, cx - 15, 62); p.AddLines(cx + 15, 14, cx + 15, 62); p.Stroke(Ak.WoodDark.Dark(0.3f), 3.4f, false); p.Stroke(Ak.Wood, 2f, false);
                p.Begin(); for (int i = 0; i < 7; i++) { p.MoveTo(cx - 15, 18 + i * 7); p.LineTo(cx + 15, 18 + i * 7); } p.Stroke(Ak.WoodDark.Dark(0.3f), 2.4f, false); p.Stroke(Ak.Wood.Light(0.15f), 1.2f, false);
                // the cardboard alien. HIT ME.
                float ax = W - 46;
                p.Begin(); p.AddLines(ax - 8, F + 2, ax, F - 22, ax + 8, F + 2); p.Stroke(Ak.WoodDark.Dark(0.3f), 2.6f); p.Stroke(Ak.Wood, 1.3f);
                Col card = Col.Hex(0xc09a62);
                p.Begin(); p.AddBlob(0.5f, ax - 14, F - 14, ax - 16, F - 40, ax - 8, F - 58, ax + 8, F - 58, ax + 16, F - 40, ax + 14, F - 14); p.Paint(card, Line(card), LW);
                p.Begin(); p.AddLines(ax - 9, F - 58, ax - 14, F - 68); p.AddLines(ax + 9, F - 58, ax + 14, F - 68); p.Stroke(Line(card), 3f); p.Stroke(card, 1.6f);
                p.Begin(); p.AddEllipseRot(ax - 6, F - 46, 3.4f, 5, 20); p.AddEllipseRot(ax + 6, F - 46, 3.4f, 5, -20); p.Fill(Ak.Ink);
                p.Begin(); p.AddCircle(ax, F - 27, 7); p.AddCircle(ax, F - 27, 3.6f); p.Stroke(Ak.Red, 1.4f); p.Circle(ax, F - 27, 1.3f, Ak.Red);
                p.Begin(); p.AddRect(ax - 8, F - 38.6f, 4, 2.2f); p.AddRect(ax - 3, F - 38.6f, 2, 2.2f); p.AddRect(ax + 1, F - 38.6f, 7, 2.2f); p.Fill(Ak.Ink);
                p.Begin(); p.AddArc(ax + 11, F - 34, 4, 100, 260); p.Stroke(Line(card).A(0.6f), 1f);
                // three traffic cones
                Cone(W - 78, F + 7, 0.95f); Cone(W - 14, F + 6, 0.95f);
                p.Save(); p.Translate(W - 90, F + 7); p.Rotate(-78); Cone(0, 0, 0.9f); p.Restore();
                if (lv >= 2) { p.Circle(cx + 30, 24, 6, Wh, Dk, 1.2f); p.Begin(); p.AddLines(cx + 30, 24, cx + 30, 20); p.AddLines(cx + 30, 24, cx + 33, 25); p.Stroke(Ak.Ink, 1f); }
                if (lv >= 3) { p.Begin(); p.AddRect(72, F - 2, 22, 2.6f, 1.2f); p.Fill(Ak.Steel); p.Begin(); p.AddRect(72, F - 8, 4.4f, 12, 1.5f); p.AddRect(89.6f, F - 8, 4.4f, 12, 1.5f); p.Paint(Dk, Col.Hex(0x0b0e12), 1f); }
                if (lv >= 4) { Sign(cx - 46, 22, 20, 26, Dk, Wh); p.Begin(); p.AddStar(cx - 36, 52, 4, 1.7f, 5); p.Fill(Ak.Gold); }
            }

            void MiniBot(float x, float y, float s, bool done, bool gold = false)
            {
                Col k = gold ? Ak.Gold : Col.Hex(0x8fa3b5);
                p.Begin(); p.AddLines(x - s * 0.3f, y - s * 0.5f, x - s * 0.32f, y); p.AddLines(x + s * 0.3f, y - s * 0.5f, x + s * 0.32f, y); p.Stroke(Dk, s * 0.3f); p.Stroke(Ak.SteelDark, s * 0.16f);
                p.Rect(x - s * 0.5f, y - s * 1.4f, s, s, k, Line(k), 1.2f, s * 0.18f);
                if (done || gold)
                {
                    p.Rect(x - s * 0.4f, y - s * 2.1f, s * 0.8f, s * 0.62f, k, Line(k), 1.2f, s * 0.16f);
                    p.Begin(); p.AddCircle(x - s * 0.17f, y - s * 1.8f, s * 0.11f); p.AddCircle(x + s * 0.17f, y - s * 1.8f, s * 0.11f); p.Fill(lampsOff ? Dk : gold ? Ak.Ink : Col.Hex(0x7dffb0));
                    p.Begin(); p.AddLines(x, y - s * 2.1f, x, y - s * 2.5f); p.Stroke(Dk, 1f);
                }
            }

            void Robotics()
            {
                float cx = CX;
                // assembly belt along the back wall
                float bx0 = 70, bx1 = W - 76, by = 60;
                p.Begin(); p.AddLines(bx0 + 20, by + 5, bx0 + 20, F); p.AddLines(bx1 - 20, by + 5, bx1 - 20, F); p.Stroke(Dk, 3f, false);
                p.Rect(bx0, by, bx1 - bx0, 5, Dk, Col.Hex(0x0b0e12), 1.2f, 2.5f);
                p.Begin(); for (float x = bx0 + 4; x < bx1 - 2; x += 9) p.AddCircle(x, by + 2.5f, 1.2f); p.Fill(Ak.Steel);
                MiniBot(bx0 + 22, by, 9, false); MiniBot(cx + 2, by, 9, false); MiniBot(bx1 - 22, by, 9, true);
                // the arm fits a head
                float sw = Ak.Wave(t, 2.2f) * 5;
                p.Rect(cx - 8, 3, 16, 6, Ak.SteelDark, Dk, 1.1f, 1);
                p.Begin(); p.AddLines(cx, 9, cx - 16 + sw, 22, cx + 2, 34 + sw * 0.4f); p.Stroke(Dk, 6f); p.Stroke(Ak.Hazard, 3.4f);
                p.Begin(); p.AddCircle(cx, 9, 3); p.AddCircle(cx - 16 + sw, 22, 3); p.Paint(Ak.SteelDark, Dk, 1f);
                p.Rect(cx - 2.6f, 35 + sw * 0.4f, 9, 7, Col.Hex(0x8fa3b5), Line(Col.Hex(0x8fa3b5)), 1.1f, 1.6f);
                p.Begin(); p.AddCircle(cx, 38.4f + sw * 0.4f, 1); p.AddCircle(cx + 3.6f, 38.4f + sw * 0.4f, 1); p.Fill(Ak.Ink);
                Sparks(cx + 2, 46, 3.4f);
                // left: a bin of old enemies
                Crate(10, F + 2, 34, Col.Hex(0x6b7a84));
                p.Begin(); p.AddSector(20, F - 32, 8, 180, 360); p.AddSector(35, F - 32, 7, 180, 360); p.Paint(Col.Hex(0x3b444e), Col.Hex(0x0b0e12), 1.2f);
                p.Begin(); p.AddCircle(20, F - 35, 2); p.AddCircle(35, F - 35, 1.8f); p.Fill(lampsOff ? Dk : Col.Hex(0xff3b2f));
                p.Begin(); p.AddLines(28, F - 32, 30, F - 44, 36, F - 46); p.Stroke(Dk, 3.4f); p.Stroke(Ak.Steel, 1.8f);
                // blueprint
                Rect2(14, 16, 40, 30, Col.Hex(0x2f5f9a));
                p.Begin(); p.AddRect(28, 28, 12, 12, 2); p.AddRect(30, 20, 8, 7, 1.5f); p.AddLines(28, 31, 22, 36); p.AddLines(40, 31, 46, 36); p.AddLines(18, 42, 50, 42); p.Stroke(Col.White.A(0.85f), 1f);
                // right: control cabinet and a finished unit waiting to be told what it is
                Console(W - 60, 52, 38, c.wall.Light(0.18f), c.accent, 7);
                MiniBot(W - 78, F + 1, 13, true);
                if (lv >= 2) { Barrel(50, F + 1, 13, 18, Col.Hex(0x4f7ac8)); }
                if (lv >= 3)
                {
                    p.Rect(cx + 60, 3, 12, 5, Ak.SteelDark, Dk, 1.1f, 1);
                    p.Begin(); p.AddLines(cx + 66, 8, cx + 74 - sw, 20, cx + 62, 30); p.Stroke(Dk, 5f); p.Stroke(Ak.Hazard, 2.8f);
                    p.Begin(); p.AddArc(cx + 62, 33, 3.4f, 200, 340); p.Stroke(Dk, 1.8f);
                }
                if (lv >= 4) Rack(W - 20, 14, 50, c.accent, 2);
                if (lv >= 5) MiniBot(60, F + 1, 9, true, true);
            }

            void DockedDrone(float x, float y, bool charging, int i)
            {
                p.Rect(x - 16, y, 32, 3, Ak.SteelDark, Dk, 1f, 1);
                p.Begin(); p.AddPoly(x - 14, y + 3, x - 10, y + 3, x - 14, y + 9); p.AddPoly(x + 14, y + 3, x + 10, y + 3, x + 14, y + 9); p.Fill(Ak.SteelDark);
                float by = y - 6;
                p.Begin(); p.AddLines(x - 12, by - 5, x + 12, by - 5); p.Stroke(Dk, 1.2f);
                p.Ellipse(x, by, 9, 5.6f, Col.Hex(0xe8eef2), Dk, 1.2f);
                p.Circle(x, by, 2.8f, Col.Hex(0x0f1d1c)); p.Circle(x, by, 1.5f, lampsOff ? Dk : Col.Hex(0x7de8ff));
                p.Circle(x + 12, y + 1.5f, 1.4f, lampsOff ? Dk : (charging && Blink(2, i) ? Ak.Hazard : Col.Hex(0x7dffb0)));
                // name plate (they are all named after crisps)
                p.Rect(x - 8, y + 6, 16, 5, Ak.Paper, Line(Ak.Paper), 0.7f, 0.8f); p.Rect(x - 6, y + 7.8f, 8 + (i * 3) % 4, 1.4f, Col.Hex(0x4a4436));
            }

            void Hangar()
            {
                int n = lv >= 3 ? 4 : lv >= 2 ? 3 : 2;
                for (int i = 0; i < n; i++)
                {
                    float x = 30 + i * (W - 60) / Math.Max(1, n - 1 + (n == 2 ? 1 : 0)), y = i % 2 == 0 ? 46 : 30;
                    DockedDrone(x, y, i % 2 == 1, i);
                    Cable(Dk, x + 15, y + 2, x + 20, y + 12, x + 16, 62);
                }
                // the tiny runway
                p.Begin(); p.AddPoly(22, F + 12, W - 22, F + 12, W - 30, F + 4.4f, 30, F + 4.4f); p.Fill(Col.Hex(0x0b0e12, 0.6f));
                p.Begin(); for (float x = 38; x < W - 44; x += 14) p.AddRect(x, F + 7.6f, 7, 1.4f); p.Fill(Wh.A(0.8f));
                p.Begin(); p.AddCircle(27, F + 8, 1.3f); p.AddCircle(W - 27, F + 8, 1.3f); p.Fill(lampsOff ? Dk : (Blink(2) ? Col.Hex(0x7dffb0) : Ak.Red));
                // windsock
                float wx = W - 14;
                p.Begin(); p.AddLines(wx, 64, wx, 12); p.Stroke(Dk, 1.8f);
                float fl = Ak.Wave(t, 1.4f) * 2;
                p.Begin(); p.AddPoly(wx, 13, wx - 22, 16 + fl, wx - 22, 21 + fl, wx, 23); p.Paint(Col.Hex(0xff7a1a), Col.Hex(0x7a3306), 1f);
                p.Begin(); p.AddPoly(wx - 7, 14, wx - 12, 14.8f + fl * 0.4f, wx - 12, 22 + fl * 0.4f, wx - 7, 22.6f); p.AddPoly(wx - 17, 15.4f + fl * 0.8f, wx - 22, 16 + fl, wx - 22, 21 + fl, wx - 17, 21.6f + fl * 0.8f); p.Fill(Wh);
                // battery cart
                Box(10, F - 16, 26, 16, Ak.Hazard, 2); p.Begin(); p.AddBolt(23, F - 8, 6, 10); p.Fill(Ak.Ink);
                p.Begin(); p.AddCircle(15, F + 1.5f, 2.6f); p.AddCircle(31, F + 1.5f, 2.6f); p.Fill(Ak.Ink);
                // a packet of crisps
                p.Begin(); p.AddRoundPoly(1, 42, F + 2, 50, F + 2, 51, F - 9, 41, F - 9); p.Paint(Ak.Red, Col.Hex(0x5a120e), 0.9f); p.Circle(46, F - 4, 2.2f, Ak.Hazard);
                if (lv >= 4)
                {
                    // one out for a spin
                    float fx = CX + Ak.Wave(t, 5f) * 24, fy = 20 + Ak.Wave(t, 2.1f) * 3;
                    p.Ellipse(fx, fy - 6, 12, 1.6f, Col.White.A(0.4f));
                    p.Ellipse(fx, fy, 9, 5.6f, Col.Hex(0xe8eef2), Dk, 1.2f); p.Circle(fx, fy, 2.8f, Col.Hex(0x0f1d1c)); p.Circle(fx, fy, 1.5f, Col.Hex(0x7de8ff));
                }
            }

            void Defcon()
            {
                // the button, under its tea cosy
                float bx = W * 0.3f;
                Box(bx - 12, F - 26, 24, 27, Ak.SteelDark, 2);
                p.Rect(bx - 12, F - 26, 24, 5, Ak.Hazard); p.Begin(); for (int i = 0; i < 3; i++) p.AddPoly(bx - 11 + i * 8, F - 21, bx - 7 + i * 8, F - 21, bx - 4 + i * 8, F - 26, bx - 8 + i * 8, F - 26); p.Fill(Ak.HazardDark);
                p.Rect(bx - 14, F - 30, 28, 4.4f, Ak.Hazard, Ak.HazardDark, 1.1f, 1.5f);
                Glow(bx, F - 34, 16, Ak.Red, 0.18f);
                p.Begin(); p.AddSector(bx, F - 30, 12, 180, 360); p.Paint(Ak.Red, Col.Hex(0x5a120e), 1.4f);
                Col wool = Col.Hex(0xf2a8c0), wl = Col.Hex(0x8a3a5a);
                p.Begin(); p.AddBlob(0.5f, bx - 14, F - 33, bx - 13, F - 44, bx, F - 52, bx + 13, F - 44, bx + 14, F - 33, bx, F - 34.6f); p.Paint(wool, wl, 1.4f);
                p.Begin(); p.AddLines(bx - 12.6f, F - 39, bx - 8, F - 42, bx - 4, F - 39, bx, F - 42, bx + 4, F - 39, bx + 8, F - 42, bx + 12.6f, F - 39); p.AddLines(bx - 9, F - 46, bx - 4.5f, F - 48.6f, bx, F - 46, bx + 4.5f, F - 48.6f, bx + 9, F - 46); p.Stroke(Cream, 1.6f);
                p.Circle(bx, F - 54, 3.4f, Cream, wl, 1f);
                // the teapot it came off
                Desk(8, 26, 17, Ak.Wood);
                p.Begin(); p.AddCurve(27, F - 28, 31, F - 30, 31, F - 35); p.Stroke(Col.Hex(0x4a6a8a), 2.6f);
                p.Begin(); p.AddArc(15, F - 28, 4, 60, 300); p.Stroke(Col.Hex(0x4a6a8a), 1.8f);
                p.Ellipse(21, F - 27, 7.5f, 6, Col.Hex(0x7fa8c8), Col.Hex(0x2a4a6a), 1.2f); p.Circle(21, F - 33.6f, 1.5f, Col.Hex(0x2a4a6a));
                float st = (t * 0.4f) % 1f; p.Begin(); p.AddCurve(32, F - 38, 34, F - 43 - st * 3, 31, F - 48 - st * 4); p.Stroke(Col.White.A(0.4f * (1 - st)), 1.2f);
                // threat level board
                float cx = CX + 10;
                Rect2(cx - 22, 15, 44, 48, Dk);
                int level = lampsOff ? -1 : 3 - ((int)Math.Floor(t * 0.25f) % 2);
                Col[] cols = { Wh, Col.Hex(0x4fa3e0), Col.Hex(0x69c24a), Ak.Hazard, Ak.Red };
                for (int i = 0; i < 5; i++) { p.Rect(cx - 19, 18 + i * 8.8f, 38, 7, i == level ? cols[i] : cols[i].Dark(0.55f), 1.2f); p.Rect(cx - 16, 20.4f + i * 8.8f, 14 + (i * 5) % 9, 2, Col.Hex(0x0b0e12, 0.55f)); }
                if (level >= 0) { p.Begin(); p.AddPoly(cx + 26, 21.5f + level * 8.8f, cx + 32, 18 + level * 8.8f, cx + 32, 25 + level * 8.8f); p.Fill(Wh); }
                // radar and klaxon
                Console(W - 64, 56, 38, c.wall.Light(0.18f), c.accent, 2);
                p.Begin(); p.AddPoly(W - 20, 22, W - 34, 17, W - 34, 33, W - 20, 28); p.Paint(Ak.Red, Col.Hex(0x5a120e), 1.2f); p.Rect(W - 20, 21, 8, 8, Dk, Col.Hex(0x0b0e12), 1f, 1.5f);
                if (!lampsOff && Blink(1.5f)) { p.Begin(); p.AddArc(W - 36, 25, 5, 130, 230); p.AddArc(W - 36, 25, 9, 140, 220); p.Stroke(Ak.Red.A(0.7f), 1.2f); }
                if (lv >= 3) { Screen(W - 62, 36, 22, 16, c.accent, 4); Screen(W - 37, 38, 22, 14, Ak.Hazard, 7); }
                if (lv >= 4) { Sign(cx - 46, 22, 18, 13, Ak.Hazard, Ak.Ink); }
            }

            void ExpHq()
            {
                float cx = CX;
                // the wall map
                p.Rect(cx - 44, 13, 88, 50, Ak.Wood, Line(Ak.Wood), 1.4f, 1.5f);
                p.Rect(cx - 41, 16, 82, 44, Ak.Paper);
                p.Begin(); p.AddBlob(0.5f, cx - 34, 30, cx - 20, 20, cx - 6, 28, cx - 12, 44, cx - 30, 48); p.AddBlob(0.5f, cx + 6, 24, cx + 30, 20, cx + 36, 40, cx + 20, 54, cx + 4, 44); p.Fill(Ak.PaperDark);
                p.Begin(); p.AddCurve(cx - 38, 54, cx - 14, 50, cx + 2, 56, cx + 38, 50); p.Stroke(Col.Hex(0x7ab0d0), 1.6f);
                float[] pins = { cx - 26, 36, cx - 10, 26, cx + 12, 34, cx + 28, 28, cx + 22, 46, cx - 2, 46 };
                p.Begin(); p.AddLines(pins); p.Stroke(Ak.Red, 0.9f);
                p.Begin(); for (int i = 0; i < pins.Length; i += 2) p.AddCircle(pins[i], pins[i + 1], 1.9f); p.Paint(Ak.Red, Col.Hex(0x5a120e), 0.7f);
                p.Circle(cx - 26, 36, 2.2f, Ak.Hazard, Ak.HazardDark, 0.7f);
                // HERE BE PENSIONERS
                p.Begin(); p.AddRectRot(cx + 26, 52, 13, 9, 5); p.Paint(Ak.Hazard, Col.Hex(0x8a6a08), 0.8f);
                p.Begin(); p.AddCircle(cx + 23, 51, 1.6f); p.AddCircle(cx + 21.8f, 49.4f, 1); p.AddRect(cx + 26, 50, 5, 1.1f); p.AddRect(cx + 26, 52.6f, 4, 1.1f); p.Fill(Ak.Ink);
                // table of rolled maps and a lantern
                Desk(8, 56, 20, Ak.Wood);
                p.Begin(); p.AddRectRot(26, F - 26.4f, 30, 4.6f, -4, 2.3f); p.AddRectRot(34, F - 30, 26, 4.4f, 6, 2.2f); p.Paint(Ak.Paper, Line(Ak.Paper), 1f);
                p.Rect(50, F - 34, 8, 10, Col.Hex(0xfff2b0, lampsOff ? 0.3f : 0.95f), Dk, 1.1f, 1.5f); p.Rect(49, F - 36, 10, 2.6f, Dk); p.Begin(); p.AddArc(54, F - 37, 3, 180, 360); p.Stroke(Dk, 1.2f);
                Glow(54, F - 29, 9, Col.Hex(0xfff2b0), 0.2f);
                // kit: rucksacks, rope, boots
                float kx = W - 60;
                p.Begin(); p.AddBlob(0.4f, kx, F + 1, kx + 1, F - 20, kx + 12, F - 27, kx + 23, F - 20, kx + 24, F + 1); p.Paint(Col.Hex(0x6b7a44), Col.Hex(0x26301a), LW);
                p.Rect(kx + 5, F - 12, 14, 9, Col.Hex(0x5a6a3a), Col.Hex(0x26301a), 1f, 2);
                p.Rect(kx + 2, F - 32, 20, 6.4f, Col.Hex(0xb84a4a), Col.Hex(0x4a1414), 1.1f, 3.2f);
                p.Begin(); p.AddBlob(0.4f, kx + 28, F + 1, kx + 29, F - 15, kx + 38, F - 20, kx + 46, F - 14, kx + 47, F + 1); p.Paint(Col.Hex(0x8a6a44), Col.Hex(0x3a2a14), LW);
                p.Begin(); p.AddRingSeg(kx + 38, F - 28, 2.6f, 6, 0, 360); p.Paint(Col.Hex(0xd8c08a), Col.Hex(0x6a5a34), 0.9f);
                // hat and binoculars on hooks
                p.Rect(W - 50, 30, 38, 2.6f, Ak.WoodDark);
                p.Ellipse(W - 40, 35.5f, 10, 2.4f, Col.Hex(0xb3925a), Col.Hex(0x4a3a1c), 1f); p.Begin(); p.AddRoundPoly(2, W - 46, 35, W - 34, 35, W - 35.4f, 28, W - 44.6f, 28); p.Paint(Col.Hex(0xc9aa6a), Col.Hex(0x4a3a1c), 1f);
                p.Begin(); p.AddLines(W - 20, 32, W - 22, 42); p.AddLines(W - 20, 32, W - 16, 42); p.Stroke(Dk, 0.9f);
                p.Begin(); p.AddRect(W - 25, 41, 5, 7, 1.5f); p.AddRect(W - 18.6f, 41, 5, 7, 1.5f); p.Paint(Dk, Col.Hex(0x0b0e12), 0.9f);
                if (lv >= 2) { Barrel(66, F + 1, 12, 16, Col.Hex(0x5f7a3a)); }
                if (lv >= 3) { Screen(cx - 76, 18, 26, 18, c.accent, 2); }
                if (lv >= 4) { p.Begin(); p.AddLines(W - 66, F + 2, W - 62, F - 36); p.AddLines(W - 70, F + 2, W - 64, F - 34); p.Stroke(Dk, 2f); p.Stroke(Ak.Steel, 1f); }
            }

            void Garage()
            {
                // Susan
                float x0 = W - 156, x1 = W - 14, top = F - 52; Col van = Col.Hex(0xe8dcc0), band = Col.Hex(0x4f9a94), vl = Col.Hex(0x4a4434);
                p.Ellipse((x0 + x1) * 0.5f, F + 6, 72, 3, Col.Black.A(0.25f));
                // roof rack
                p.Begin(); p.AddLines(x0 + 44, top, x0 + 44, top - 5, x1 - 10, top - 5, x1 - 10, top); p.Stroke(Dk, 1.6f);
                p.Begin(); p.AddRingSeg(x0 + 70, top - 11, 3, 7, 0, 360); p.Paint(Col.Hex(0x23262c), Col.Hex(0x05060a), 1.1f);
                p.Rect(x1 - 34, top - 15, 12, 10, Col.Hex(0x5f7a3a), Col.Hex(0x232e14), 1.1f, 1.5f);
                p.Begin(); p.AddRoundPoly(6, x0, F - 6, x0 + 4, F - 28, x0 + 34, F - 32, x0 + 44, top, x1, top, x1, F - 6); p.Paint(van, vl, 2f);
                p.Begin(); p.AddPoly(x0 + 1.6f, F - 16, x1 - 1, F - 16, x1 - 1, F - 24, x0 + 3, F - 24); p.Fill(band);
                // windows
                p.Begin(); p.AddPoly(x0 + 38, F - 31, x0 + 47, top + 4, x0 + 66, top + 4, x0 + 66, F - 31); p.AddRect(x0 + 72, top + 4, 26, 15, 2); p.Paint(Col.Hex(0xbfe9ff, 0.85f), vl, 1.3f);
                p.Begin(); p.AddPoly(x0 + 48, top + 6, x0 + 54, top + 6, x0 + 46, F - 33, x0 + 42, F - 33); p.Fill(Col.White.A(0.4f));
                p.Begin(); p.AddLines(x0 + 69, top + 2, x0 + 69, F - 8); p.AddLines(x0 + 104, top + 2, x0 + 104, F - 8); p.Stroke(vl.A(0.6f), 1f); p.Rect(x0 + 60, F - 30, 5, 1.8f, vl);
                // her face: headlamp, grille, a hopeful bumper
                p.Circle(x0 + 9, F - 21, 4.6f, lampsOff ? Col.Hex(0x8a8a7a) : Col.Hex(0xfff2b0), vl, 1.2f);
                p.Rect(x0 - 2, F - 11, 20, 4.6f, Ak.SteelLight, Dk, 1.1f, 2);
                p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(x0 + 16 + i * 3.4f, F - 22, 1.6f, 6); p.Fill(vl);
                // rust and a plaster
                p.Begin(); p.AddBlob(0.5f, x1 - 40, F - 9, x1 - 34, F - 15, x1 - 26, F - 12, x1 - 28, F - 7); p.AddCircle(x0 + 86, F - 30, 2.4f); p.Fill(Col.Hex(0xa8552a, 0.85f));
                p.Begin(); p.AddRectRot(x0 + 118, F - 34, 11, 4, -20, 1.5f); p.Paint(Col.Hex(0xf1d6b8), Col.Hex(0x9a7a5a), 0.8f);
                // wheels
                p.Begin(); p.AddCircle(x0 + 30, F - 5, 10); p.AddCircle(x1 - 28, F - 5, 10); p.Paint(Col.Hex(0x23262c), Col.Hex(0x05060a), 1.6f);
                p.Begin(); p.AddCircle(x0 + 30, F - 5, 4.4f); p.AddCircle(x1 - 28, F - 5, 4.4f); p.Fill(Ak.SteelLight);
                // bonnet steam
                float f = (t * 0.4f) % 1f; p.Begin(); p.AddCircle(x0 + 14, F - 36 - f * 10, 3 + f * 3); p.AddCircle(x0 + 20, F - 40 - f * 8, 2.4f + f * 2); p.Fill(Col.White.A(0.3f * (1 - f)));
                // oil
                p.Ellipse(x0 + 44, F + 8, 11, 2.2f, Col.Hex(0x0b0d12, 0.7f));
                // left: tool chest, tyres, pegboard of spanners
                Box(10, F - 30, 36, 28, Ak.Red, 2);
                p.Begin(); for (int i = 0; i < 3; i++) { p.AddRect(13, F - 27 + i * 8.6f, 30, 6.4f, 1); } p.Stroke(Col.Hex(0x5a120e), 1f); p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(23, F - 24.6f + i * 8.6f, 10, 1.6f); p.Fill(Ak.SteelLight);
                p.Begin(); p.AddCircle(15, F + 0.4f, 2.4f); p.AddCircle(41, F + 0.4f, 2.4f); p.Fill(Ak.Ink);
                p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(52, F - 6.4f - i * 7.4f, 24, 7.4f, 3.4f); p.Paint(Col.Hex(0x23262c), Col.Hex(0x05060a), 1.2f);
                p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(60, F - 4 - i * 7.4f, 8, 2.4f, 1); p.Fill(Ak.SteelDark);
                Rect2(14, 18, 56, 30, Col.Hex(0xb89a6a));
                p.Begin(); for (int i = 0; i < 4; i++) { float sx = 22 + i * 13; p.AddRect(sx - 1.3f, 28, 2.6f, 15 - i * 2, 1); p.AddRingSeg(sx, 25, 1.6f, 4.4f - i * 0.4f, -48, 228); } p.Paint(Ak.SteelLight, Dk, 0.9f);
                // inspection lamp
                Cable(Dk, 96, 3, 98, 20, 94, 34); p.Rect(91, 34, 7, 10, lampsOff ? Dk : Col.Hex(0xfff2b0), Dk, 1f, 2);
                if (lv >= 2) Barrel(82, F + 1, 13, 20, Col.Hex(0x4f6fb8));
                if (lv >= 3) { p.Begin(); p.AddPoly(100, F + 2, 124, F + 2, 120, F - 4, 104, F - 4); p.Paint(Ak.Red, Col.Hex(0x5a120e), 1f); p.Begin(); p.AddLines(118, F - 4, 126, F - 14); p.Stroke(Dk, 2.4f); }
                if (lv >= 4) Sign(98, 52, 22, 12, Ak.Hazard, Ak.Ink);
            }

            void Ufo()
            {
                float ux = W - 92, uy = F - 36 + Ak.Wave(t, 3.4f) * 0.6f;
                Col hull = Col.Hex(0xb9c5cf), hd = Col.Hex(0x8795a2), hl = Col.Hex(0x2f3a44);
                p.Ellipse(ux, F + 6, 62, 3, Col.Black.A(0.25f));
                // legs
                p.Begin(); p.AddLines(ux - 34, uy + 6, ux - 46, F + 2); p.AddLines(ux + 34, uy + 6, ux + 46, F + 2); p.AddLines(ux, uy + 10, ux, F + 3); p.Stroke(hl, 3.4f); p.Stroke(Ak.Steel, 1.8f);
                p.Begin(); p.AddEllipse(ux - 47, F + 2.6f, 6, 2); p.AddEllipse(ux + 47, F + 2.6f, 6, 2); p.AddEllipse(ux, F + 3.4f, 6, 2); p.Paint(Ak.SteelDark, hl, 1f);
                // dome: fuzzy dice and an L-plate
                p.Begin(); p.AddSector(ux, uy - 6, 24, 180, 360); p.Paint(Col.Hex(0xbfefff, 0.6f), hl, 1.6f);
                p.Begin(); p.AddLines(ux - 4, uy - 29, ux - 6, uy - 20); p.AddLines(ux - 4, uy - 29, ux - 1, uy - 18); p.Stroke(hl, 0.8f);
                p.Begin(); p.AddRectRot(ux - 6.4f, uy - 17.6f, 5, 5, 12, 1); p.AddRectRot(ux - 0.6f, uy - 15.6f, 5, 5, -10, 1); p.Paint(Ak.Pink, Col.Hex(0x9b2f4c), 0.8f);
                p.Rect(ux + 7, uy - 20, 10, 10, Wh, hl, 0.9f, 1); p.Begin(); p.AddPoly(ux + 9.6f, uy - 18, ux + 12, uy - 18, ux + 12, uy - 14, ux + 15, uy - 14, ux + 15, uy - 11.8f, ux + 9.6f, uy - 11.8f); p.Fill(Ak.Red);
                p.Begin(); p.AddArc(ux - 10, uy - 12, 10, 200, 260); p.Stroke(Col.White.A(0.6f), 1.6f);
                // hull
                p.Ellipse(ux, uy, 64, 13, hd, hl, 2f);
                p.Ellipse(ux, uy - 3, 60, 9, hull);
                p.Begin(); p.AddSector(ux, uy + 9, 20, 0, 180); p.Paint(hd, hl, 1.5f);
                p.Begin(); for (int i = 0; i < 7; i++) p.AddCircle(ux - 42 + i * 14, uy + 2.6f - Math.Abs(i - 3) * 1.3f, 2.6f); p.Paint(lampsOff ? hd : Col.Hex(0xfff09a), hl, 0.9f);
                // the working indicator, and the other one
                bool on = Blink(2) && !lampsOff;
                if (on) p.Circle(ux - 62, uy, 7, Col.Hex(0xff8a2b, 0.35f));
                p.Circle(ux - 62, uy, 3, on ? Col.Hex(0xff8a2b) : Col.Hex(0x8a4a1c), hl, 1f); p.Circle(ux + 62, uy, 3, Col.Hex(0x5a3a24), hl, 1f);
                p.Begin(); p.AddLines(ux + 56, uy - 6, ux + 68, uy + 6); p.AddLines(ux + 68, uy - 6, ux + 56, uy + 6); p.Stroke(Ak.Steel.A(0.9f), 2.4f);
                // dent, and the previous owner's sticker
                p.Begin(); p.AddArc(ux + 30, uy - 5, 6, 200, 320); p.AddArc(ux + 33, uy - 3, 4, 210, 300); p.Stroke(hl.A(0.5f), 1.1f);
                p.Begin(); p.AddRectRot(ux - 30, uy - 5, 12, 4.6f, -6, 1); p.Paint(Ak.Hazard, Ak.HazardDark, 0.8f);
                // left: ladder, toolbox, fuel
                float lx = 66;
                p.Begin(); p.AddLines(lx - 12, F + 2, lx, F - 50, lx + 12, F + 2); p.Stroke(Dk, 3f); p.Stroke(Ak.Hazard.Dark(0.1f), 1.5f);
                p.Begin(); for (int i = 1; i < 5; i++) { float y = F + 2 - i * 10, hw = 12 - i * 2.3f; p.MoveTo(lx - hw, y); p.LineTo(lx - hw * 0.2f, y); } p.Stroke(Dk, 1.6f);
                Box(10, F - 14, 26, 14, Ak.Red, 2); p.Rect(18, F - 18, 10, 4.4f, Dk);
                Barrel(38, F + 1, 13, 19, Col.Hex(0x69c24a));
                p.Begin(); p.AddEllipse(44.5f, F - 9, 3, 3.6f); p.Fill(Ak.Ink); p.Begin(); p.AddEllipseRot(43.2f, F - 9.6f, 0.9f, 1.4f, 20); p.AddEllipseRot(45.8f, F - 9.6f, 0.9f, 1.4f, -20); p.Fill(Col.Hex(0x69c24a));
                // exploded diagram on the wall, upside down
                Rect2(14, 18, 46, 30, Col.Hex(0x2f5f9a));
                p.Begin(); p.AddEllipse(37, 30, 15, 3.6f); p.AddSector(37, 34, 7, 0, 180); p.AddLines(22, 40, 52, 40); p.AddLines(26, 43.6f, 44, 43.6f); p.Stroke(Col.White.A(0.85f), 1f);
                if (lv >= 2) { Cable(Dk, 46, F - 6, 70, F + 8, ux - 40, F + 4); }
                if (lv >= 3) { Screen(84, 18, 26, 18, c.accent, 2); }
                if (lv >= 4 && !lampsOff) { p.Begin(); p.AddPoly(ux - 10, uy + 18, ux + 10, uy + 18, ux + 16, F + 4, ux - 16, F + 4); p.Fill(Col.Hex(0xb6ff8a, 0.14f)); }
            }

            void Hacking()
            {
                float cx = CX; Col g = Col.Hex(0x7dff9a);
                Screen(cx - 38, 13, 76, 32, g, 8);
                Screen(cx - 66, 20, 25, 18, g, 0, 1); Screen(cx + 41, 20, 25, 18, Col.Hex(0x7de8ff), 7, 2);
                // left desk: two screens, a rubber duck, a tower of cans
                Desk(8, 62, 20, Dk.Light(0.12f));
                Screen(12, F - 43, 24, 18, g, 8, 3); Screen(38, F - 40, 22, 15, g, 0, 4);
                p.Rect(22, F - 25, 4, 2.4f, Dk); p.Rect(47, F - 25, 4, 2.4f, Dk);
                p.Begin(); p.AddCircle(62, F - 27, 2.6f); p.AddCircle(63.6f, F - 30.4f, 1.9f); p.Paint(Ak.Hazard, Col.Hex(0x7a5a00), 0.8f); p.Begin(); p.AddPoly(65, F - 30.6f, 67.6f, F - 30, 65, F - 29.4f); p.Fill(Col.Hex(0xff8a3d));
                p.Begin(); for (int r = 0; r < 3; r++) for (int i = 0; i < 3 - r; i++) p.AddRect(72 + i * 5 + r * 2.5f, F - 6 - r * 7, 4.4f, 7, 1); p.Paint(Col.Hex(0x4fd87a), Col.Hex(0x14442a), 0.8f);
                // right desk: the novelist
                Desk(W - 70, 62, 20, Dk.Light(0.12f));
                Screen(W - 64, F - 44, 28, 20, Col.Hex(0xfff2d8), 0, 5);
                Screen(W - 34, F - 40, 22, 16, g, 1, 6);
                p.Rect(W - 54, F - 24.4f, 8, 2, Dk); p.Rect(W - 26, F - 24.4f, 6, 2, Dk);
                Mug(W - 12, F - 23, Col.Hex(0x3a3f4a));
                // pizza box, hoodie on a hook, cables
                p.Begin(); p.AddPoly(W - 96, F + 11, W - 74, F + 11, W - 78, F + 5, W - 92, F + 5); p.Paint(Col.Hex(0xd8c08a), Col.Hex(0x6a5a34), 1f);
                p.Begin(); p.AddPoly(W - 88, F + 9.6f, W - 80, F + 9.6f, W - 84, F + 6); p.Fill(Col.Hex(0xe86a3a));
                Cable(Dk, cx - 30, 3, cx - 34, 9, cx - 28, 13); Cable(Dk, cx + 24, 3, cx + 30, 8, cx + 26, 13);
                Cable(Ak.Blue, 60, F - 4, 84, F + 9, W - 100, F + 2);
                p.Circle(cx - 52, 50, 1.6f, Ak.Steel);
                p.Begin(); p.AddBlob(0.4f, cx - 58, 52, cx - 52, 49, cx - 46, 52, cx - 44, 70, cx - 60, 70); p.Paint(Col.Hex(0x33364a), Col.Hex(0x0b0d12), 1.1f);
                if (lv >= 2) { p.Begin(); p.AddBlob(0.5f, cx + 44, 60, cx + 56, 56, cx + 66, 62, cx + 62, 72, cx + 48, 72); p.Fill(Col.Hex(0x0b0d12, 0.0f)); Sign(cx + 44, 46, 20, 12, Dk, g); }
                if (lv >= 3) { Rack(W - 96, 14, 40, g, 1); }
                if (lv >= 4) { p.Begin(); p.AddBlob(0.4f, 84, F + 2, 86, F - 12, 98, F - 15, 108, F - 9, 108, F + 2); p.Paint(Col.Hex(0x8a4ab8), Col.Hex(0x38144a), 1.2f); }
            }

            void Checkpoint()
            {
                float cx = CX;
                // reinforced door
                Rect2(cx - 22, F - 70, 44, 71, Ak.Hazard);
                p.Begin(); for (float y = F - 70; y < F - 6; y += 12) { p.AddPoly(cx - 22, y + 2, cx - 17, y + 2, cx - 17, y + 8, cx - 22, y + 8); p.AddPoly(cx + 17, y + 2, cx + 22, y + 2, cx + 22, y + 8, cx + 17, y + 8); } p.Fill(Ak.HazardDark);
                Box(cx - 17, F - 65, 34, 66, Col.Hex(0x4a545e), 1);
                p.Rect(cx - 9, F - 56, 18, 5, Col.Hex(0x0b0e12), Dk, 1f, 1);
                p.Begin(); for (int j = 0; j < 4; j++) { p.AddCircle(cx - 13, F - 60 + j * 17, 1.3f); p.AddCircle(cx + 13, F - 60 + j * 17, 1.3f); } p.Fill(Dk);
                p.Rect(cx - 17, F - 32, 34, 5, Ak.Steel, Dk, 1.1f, 1); p.Rect(cx + 6, F - 34.4f, 8, 9.6f, Ak.Gold, Col.Hex(0x7a5310), 1f, 1.5f);
                // barrier arm
                float px = W - 13; float up = -52 + Ak.Wave(t, 4f) * 6;
                Box(px - 4, F - 26, 8, 27, Ak.SteelDark, 1.5f);
                p.Save(); p.Translate(px, F - 24); p.Rotate(up);
                p.Rect(-58, -2.4f, 66, 4.8f, Wh, Dk, 1.1f, 1.5f);
                p.Begin(); for (int i = 0; i < 5; i++) p.AddRect(-54 + i * 12, -2.4f, 6, 4.8f); p.Fill(Ak.Red);
                p.Rect(4, -4, 8, 8, Dk);
                p.Restore();
                // please sign in
                float sx = 16;
                p.Begin(); p.AddLines(sx, F + 2, sx, F - 30); p.AddLines(sx - 5, F + 2, sx + 5, F + 2); p.Stroke(Dk, 2f);
                p.Begin(); p.AddRectRot(sx, F - 36, 13, 17, -8, 1.5f); p.Paint(Ak.Wood, Line(Ak.Wood), 1.1f);
                p.Begin(); p.AddRectRot(sx + 0.3f, F - 35, 10.4f, 13, -8); p.Fill(Wh);
                p.Begin(); for (int i = 0; i < 3; i++) p.AddRectRot(sx - 0.6f + i * 0.4f, F - 38.6f + i * 3.4f, 7, 1.1f, -8); p.Fill(Col.Hex(0x59636e));
                Cable(Dk, sx + 5, F - 42, sx + 10, F - 34, sx + 7, F - 26);
                // stop
                p.Begin(); p.AddNgon(sx + 2, 26, 9, 8, 22.5f); p.Paint(Ak.Red, Wh, 1.4f); p.Rect(sx - 3, 24.4f, 10, 3.2f, Wh);
                if (lv >= 3) { p.Begin(); p.AddRectRot(W - 20, 16, 13, 7, -18 + Ak.Wave(t, 5f) * 8, 1.5f); p.Paint(Ak.SteelLight, Dk, 1.1f); p.Circle(W - 25.6f, 17.6f, 1.5f, lampsOff ? Dk : Ak.Red); }
                if (lv >= 4) { p.Begin(); for (int i = 0; i < 9; i++) p.AddPoly(22 + i * 7, F + 11, 25.5f + i * 7, F + 5, 29 + i * 7, F + 11); p.Paint(Ak.Steel, Dk, 0.8f); }
            }

            void Turret()
            {
                float cx = CX;
                // floor marking
                p.Begin(); p.AddEllipse(cx, F + 7.4f, 26, 3.6f); p.Stroke(Ak.Hazard.A(0.8f), 1.6f);
                // ceiling mount
                p.Rect(cx - 12, 3, 24, 6, Ak.SteelDark, Dk, 1.2f, 1);
                p.Rect(cx - 4, 9, 8, 10, Ak.Steel, Dk, 1.1f);
                // ammo belt to a wall box
                Rect2(W - 24, 14, 16, 16, Col.Hex(0x5f6f3a));
                p.Begin(); p.AddCurve(W - 24, 24, W - 36, 34, cx + 14, 28); p.Stroke(Dk, 4.4f); p.Stroke(Ak.Gold, 2.4f);
                // the gun, tracking
                float aim = (lampsOff ? 20 : Ak.Wave(t, 5f) * 26);
                p.Save(); p.Translate(cx, 26); p.Rotate(aim);
                p.Begin(); p.AddRect(-34, -5, 26, 3.4f, 1); p.AddRect(-34, 1.6f, 26, 3.4f, 1); p.Paint(Col.Hex(0x39424b), Col.Hex(0x0b0e12), 1f);
                p.Begin(); p.AddRect(-36, -6, 4, 5.4f, 1); p.AddRect(-36, 0.6f, 4, 5.4f, 1); p.Fill(Col.Hex(0x0b0e12));
                p.Rect(-12, -9, 28, 18, Col.Hex(0x6b7a54), Col.Hex(0x1c2414), LW, 4);
                p.Begin(); p.AddRect(-8, -6, 12, 2.4f, 1); p.Fill(Ak.Hazard);
                p.Circle(6, 1, 4.6f, Col.Hex(0x0f1d1c), Col.Hex(0x1c2414), 1f); p.Circle(6, 1, 2.6f, lampsOff ? Dk : Col.Hex(0x7dffb0));
                p.Restore();
                p.Circle(cx, 21, 4.4f, Ak.SteelDark, Dk, 1.1f);
                // a formal request
                float sx = 10;
                p.Rect(sx, 44, 28, 24, Wh, Line(Wh), 1.2f, 1.5f);
                p.Rect(sx + 7, 54, 14, 6, Ak.Steel, Dk, 0.9f, 1); p.Begin(); p.AddCircle(sx + 10, 62, 1.6f); p.AddCircle(sx + 18, 62, 1.6f); p.Fill(Ak.Ink);
                p.Begin(); p.AddLines(sx + 21, 54, sx + 24, 49); p.Stroke(Dk, 1.1f);
                p.Ellipse(sx + 13, 51.4f, 3.4f, 2.6f, Col.Hex(0x7fa8c8), Col.Hex(0x2a4a6a), 0.8f);
                p.Begin(); p.AddCircle(sx + 14, 56, 11); p.MoveTo(sx + 6.2f, 48.2f); p.LineTo(sx + 21.8f, 63.8f); p.Stroke(Ak.Red, 1.8f);
                // spent brass
                p.Begin(); p.AddRectRot(W - 30, F + 8, 4, 1.6f, 20); p.AddRectRot(W - 22, F + 10, 4, 1.6f, -30); p.AddRectRot(W - 36, F + 11, 4, 1.6f, 70); p.AddRectRot(20, F + 9, 4, 1.6f, -10); p.Fill(Ak.Gold);
                if (lv >= 2) Sign(W - 30, 44, 20, 14, Ak.Hazard, Ak.Ink, 2);
                if (lv >= 3) Screen(W - 34, 62, 26, 16, c.accent, 2);
                if (lv >= 4 && !lampsOff) { p.Save(); p.Translate(cx, 26); p.Rotate(aim); p.Begin(); p.MoveTo(-36, -1.6f); p.LineTo(-70, -1.6f); p.Stroke(Ak.Red.A(0.6f), 0.9f); p.Restore(); }
            }

            void Laser()
            {
                Col red = Col.Hex(0xff4a3a);
                int n = lv >= 3 ? 5 : 4;
                float[] ly = new float[n];
                for (int i = 0; i < n; i++) ly[i] = 20 + i * (66f / (n - 1));
                // beams first, pylons on top
                if (!lampsOff)
                {
                    float fl = 0.75f + 0.25f * Ak.Wave(t, 0.23f);
                    p.Begin(); for (int i = 0; i < n; i++) { p.MoveTo(12, ly[i]); p.LineTo(W - 12, ly[(i + 1) % n]); p.MoveTo(12, ly[i]); p.LineTo(W - 12, ly[(i + n - 1) % n]); }
                    p.Stroke(red.A(0.22f * fl), 4f, false); p.Stroke(red.A(0.9f), 1.2f, false); p.Stroke(Col.White.A(0.6f * fl), 0.4f, false);
                }
                for (int s = 0; s < 2; s++)
                {
                    float x = s == 0 ? 3 : W - 13;
                    Box(x, 10, 10, F - 9, Col.Hex(0x39424b), 2);
                    p.Begin(); for (int i = 0; i < n; i++) p.AddCircle(x + 5, ly[i], 3.4f); p.Paint(lampsOff ? Dk : red.Light(0.2f), Col.Hex(0x0b0e12), 1f);
                    p.Rect(x, F - 9, 10, 4, Ak.Hazard);
                }
                // warning
                p.Begin(); p.AddRoundPoly(1.5f, CX - 9, 16, CX + 9, 16, CX, 3.6f); p.Paint(Ak.Hazard, Ak.HazardDark, 1.2f);
                p.Begin(); p.AddRect(CX - 1, 7.6f, 2, 4.4f); p.AddRect(CX - 1, 13, 2, 1.6f); p.Fill(Ak.Ink);
                // the cleaners' objection: half a mop, and the other half
                float mx = W - 28;
                p.Begin(); p.AddRoundPoly(1.5f, mx - 7, F - 9, mx + 7, F - 9, mx + 5.6f, F + 2, mx - 5.6f, F + 2); p.Paint(Ak.Hazard, Col.Hex(0x7a5a00), 1.2f);
                p.Begin(); p.AddArc(mx, F - 9, 6.4f, 190, 350); p.Stroke(Dk, 1.1f);
                p.Begin(); p.AddLines(mx + 2, F - 6, mx + 6, F - 26); p.Stroke(Dk, 2.6f); p.Stroke(Ak.Wood, 1.3f);
                p.Circle(mx + 6, F - 26, 1.6f, Col.Hex(0x0b0d12));
                p.Begin(); p.AddLines(mx - 28, F + 9, mx - 12, F + 6); p.Stroke(Dk, 2.6f); p.Stroke(Ak.Wood, 1.3f);
                p.Begin(); p.AddBlob(0.5f, mx - 36, F + 6, mx - 28, F + 5, mx - 27, F + 11, mx - 37, F + 12); p.Paint(Col.Hex(0xcfd8dd), Dk, 0.9f);
                if (lv >= 2) { p.Begin(); p.AddRectRot(22, 80, 12, 14, -6); p.Paint(Ak.Paper, Line(Ak.Paper), 0.8f); p.Begin(); p.AddRect(18, 76, 8, 1.1f); p.AddRect(18, 79, 6, 1.1f); p.AddRect(18, 82, 8, 1.1f); p.Fill(Col.Hex(0x7a705a)); }
                if (lv >= 4) { p.Begin(); p.AddRect(18, F + 5, W - 36, 2); p.Fill(Ak.Hazard.A(0.6f)); }
            }

            void ShieldGen()
            {
                Col ali = Col.Hex(0x6a5a9a), al = Col.Hex(0x221a3a), cy = Col.Hex(0x7df0ff);
                float gx = 58, gy = 46;
                // field arcs
                if (!lampsOff)
                {
                    float ph = (t * 0.35f) % 1f;
                    p.Begin(); for (int i = 0; i < 3; i++) { float ar = 34 + (i + ph) * 34, top = (float)(Math.Asin(Math.Min(1, (gy - 5) / ar)) * 180 / Math.PI); if (gx + ar < W - 4) p.AddArc(gx, gy, ar, -Math.Min(62, top), 18); } p.Stroke(cy.A(0.28f), 1.8f);
                    p.Begin(); p.AddArc(gx, gy, 34 + ph * 34, 190, 250); p.Stroke(cy.A(0.2f), 1.6f);
                    Glow(gx, gy, 26, cy, 0.2f);
                }
                // alien cradle
                p.Ellipse(gx, F - 3, 26, 6, ali, al, LW);
                p.Begin(); p.AddTaper(9, 2.6f, 1, gx - 20, F - 4, gx - 30, gy + 10, gx - 15, gy - 12); p.AddTaper(9, 2.6f, 1, gx + 20, F - 4, gx + 30, gy + 10, gx + 15, gy - 12); p.AddTaper(8, 3, 1, gx, F - 6, gx, F - 20, gx, gy + 14); p.Paint(ali, al, LW);
                p.Begin(); p.AddCircle(gx - 26, gy + 16, 1.6f); p.AddCircle(gx + 26, gy + 16, 1.6f); p.AddCircle(gx - 23, gy + 4, 1.3f); p.AddCircle(gx + 23, gy + 4, 1.3f); p.AddCircle(gx - 9, F - 4, 1.6f); p.AddCircle(gx + 9, F - 4, 1.6f); p.Fill(lampsOff ? al : cy);
                float pu = lampsOff ? 0.85f : Pulse(1.1f, 0.88f);
                p.Circle(gx, gy, 14 * pu, lampsOff ? Col.Hex(0x3a4a5a) : cy, al, 1.4f);
                p.Circle(gx - 3, gy - 3, 6.4f * pu, Col.White.A(lampsOff ? 0.15f : 0.75f));
                // the human end: one box, much tape, one switch
                float bx = W - 60;
                Box(bx, F - 38, 46, 39, Cream, 2.5f);
                p.Begin(); p.AddRectRot(bx + 12, F - 26, 20, 4.4f, -28); p.AddRectRot(bx + 12, F - 26, 20, 4.4f, 30); p.AddRectRot(bx + 38, F - 8, 14, 4.4f, 12); p.Fill(Ak.Steel.A(0.95f));
                Gauge(bx + 34, F - 26, 6.4f);
                p.Rect(bx + 8, F - 12, 10, 8, Dk, Col.Hex(0x0b0e12), 1f, 1); p.Begin(); p.AddLines(bx + 13, F - 8, bx + 13, F - 15); p.Stroke(Ak.Steel, 2.2f); p.Circle(bx + 13, F - 15.6f, 2.2f, Ak.Red);
                // jump leads
                Cable(Ak.Red, bx + 4, F - 38, bx - 16, F - 56, gx + 30, F - 30, gx + 22, F - 14);
                Cable(Dk, bx + 10, F - 38, bx - 20, F - 46, gx + 40, F - 18, gx + 24, F - 6);
                // the manual: one page, one question
                p.Begin(); p.AddPoly(bx + 18, F - 39, bx + 40, F - 39, bx + 38, F - 49, bx + 29, F - 47.6f, bx + 20, F - 49); p.Paint(Wh, Line(Wh), 1f);
                p.D("M" + N(bx + 31.4f) + " " + N(F - 46) + " q2.4 -1.6 4 0 q1 2 -1.6 3 "); p.Stroke(Ak.Ink, 1f); p.Circle(bx + 33.6f, F - 41.4f, 0.6f, Ak.Ink);
                p.Begin(); p.AddRect(bx + 21.6f, F - 46, 5, 1); p.AddRect(bx + 21.4f, F - 43.6f, 5, 1); p.Fill(Col.Hex(0x7a705a));
                Sign(CX + 14, 22, 18, 18, Ak.Hazard, Ak.Ink, 2);
                if (lv >= 2) { p.Begin(); p.AddRoundPoly(1.5f, bx - 16, F - 10, bx - 4, F - 10, bx - 5.4f, F + 2, bx - 14.6f, F + 2); p.Paint(Ak.Red, Col.Hex(0x5a120e), 1.1f); p.Begin(); p.AddArc(bx - 10, F - 10, 5.6f, 190, 350); p.Stroke(Dk, 1f); }
                if (lv >= 3) Screen(W - 58, 22, 30, 20, cy, 1);
                if (lv >= 4) { p.Begin(); p.AddTaper(6, 2, 0.6f, gx - 34, F - 2, gx - 44, F - 26, gx - 36, F - 44); p.Paint(ali, al, 1.3f); p.Circle(gx - 36, F - 46, 3, lampsOff ? al : cy); }
            }

            static string N(float v) { return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }

            void Traps()
            {
                float cx = CX;
                // trapdoor, not quite shut
                p.Begin(); p.AddPoly(cx - 22, F + 12, cx + 22, F + 12, cx + 17, F + 4, cx - 17, F + 4); p.Paint(Col.Hex(0x0b0d12), Ak.Hazard, 1.6f);
                p.Begin(); p.AddPoly(cx - 18, F + 5, cx + 10, F + 5, cx + 13, F + 10.6f, cx - 21, F + 10.6f); p.Paint(c.floor.Light(0.22f), Dk, 1f);
                p.Begin(); for (int i = 0; i < 3; i++) p.AddPoly(cx + 12 + i * 3, F + 11, cx + 13.5f + i * 3, F + 6.6f, cx + 15 + i * 3, F + 11); p.Fill(Ak.SteelLight);
                // tripwire and its bell
                p.Begin(); p.AddLines(3, F - 5, W - 3, F - 5); p.Stroke(Wh.A(0.7f), 0.7f);
                p.Begin(); p.AddSector(cx + 26, F - 1.6f, 3.4f, 180, 360); p.Paint(Ak.Gold, Col.Hex(0x7a5310), 0.8f); p.Begin(); p.AddLines(cx + 26, F - 5, cx + 26, F - 4.6f); p.Stroke(Dk, 0.8f);
                // boxing glove on a spring
                float ext = 10 + Math.Abs(Ak.Wave(t, 2.8f)) * 16, gy = 50;
                Box(3, gy - 8, 8, 16, Dk, 1.5f);
                p.Begin(); p.MoveTo(11, gy); for (int i = 1; i <= 8; i++) p.LineTo(11 + ext * i / 8f, gy + ((i & 1) == 0 ? -4 : 4)); p.Stroke(Dk, 2.4f); p.Stroke(Ak.Steel, 1.1f);
                p.Begin(); p.AddBlob(0.5f, 11 + ext, gy - 6, 21 + ext, gy - 8, 27 + ext, gy, 21 + ext, gy + 8, 11 + ext, gy + 6); p.Paint(Ak.Red, Col.Hex(0x5a120e), 1.3f);
                p.Rect(9 + ext, gy - 5, 4, 10, Wh, Dk, 0.8f, 1);
                // dart holes
                p.Begin(); for (int i = 0; i < 3; i++) p.AddCircle(W - 7, 24 + i * 9, 2.2f); p.Fill(Col.Hex(0x0b0d12));
                p.Begin(); p.AddLines(W - 7, 33, W - 20, 33); p.Stroke(Ak.Steel, 1.1f); p.Begin(); p.AddPoly(W - 20, 31, W - 25, 33, W - 20, 35); p.Fill(Ak.Red);
                // the rake. Highest kill count in the facility.
                float rx = W - 20;
                p.Begin(); p.AddLines(rx - 12, F + 7, rx + 8, 44); p.Stroke(Dk, 2.8f); p.Stroke(Ak.Wood, 1.4f);
                p.Begin(); p.AddLines(rx - 20, F + 5, rx - 4, F + 9); p.Stroke(Dk, 3f); p.Stroke(Ak.Steel, 1.5f);
                p.Begin(); for (int i = 0; i < 5; i++) { float u = i / 4f, x = Ak.Lerp(rx - 20, rx - 4, u), y = Ak.Lerp(F + 5, F + 9, u); p.MoveTo(x, y); p.LineTo(x + 1, y - 4.6f); } p.Stroke(Ak.Steel, 1.1f);
                // tally board with a crown on
                Rect2(cx - 14, 60, 28, 20, Dk);
                p.Begin(); for (int g = 0; g < 2; g++) { for (int i = 0; i < 4; i++) { p.MoveTo(cx - 10 + g * 11 + i * 2, 68); p.LineTo(cx - 10 + g * 11 + i * 2, 76); } p.MoveTo(cx - 11 + g * 11, 75); p.LineTo(cx - 3 + g * 11, 69); } p.Stroke(Wh.A(0.9f), 0.9f);
                p.Begin(); p.AddPoly(cx - 5, 66, cx - 6, 61.6f, cx - 2.6f, 64, cx, 61, cx + 2.6f, 64, cx + 6, 61.6f, cx + 5, 66); p.Fill(Ak.Gold);
                if (lv >= 3) { p.Begin(); p.AddLines(cx - 10, 3, cx - 10, 14); p.Stroke(Dk, 1.4f); p.Rect(cx - 24, 14, 28, 9, Ak.Wood, Ak.WoodDark.Dark(0.4f), 1.2f, 4); p.Begin(); p.AddCircle(cx - 20, 18.5f, 2.6f); p.Stroke(Ak.WoodDark, 0.9f); }
                if (lv >= 4) Sign(cx + 12, 24, 16, 14, Ak.Hazard, Ak.Ink, 3);
            }

            // =============================================================== quality of life

            void Canteen()
            {
                // servery
                Box(8, F - 23, 66, 24, Ak.SteelLight, 2);
                p.Rect(8, F - 14, 66, 2, Ak.Steel);
                p.Begin(); p.AddPoly(10, F - 24, 72, F - 24, 68, F - 40, 14, F - 40); p.Paint(Col.White.A(0.12f), Col.White.A(0.5f), 1f);
                Col[] slop = { Col.Hex(0xd9c49a), Col.Hex(0x9a9a8a), Col.Hex(0x8ab86a) };
                for (int i = 0; i < 3; i++) p.Rect(13 + i * 15, F - 27, 12, 4, slop[i], Dk, 0.9f, 1);
                // heat lamps
                for (int i = 0; i < 2; i++) { float x = 26 + i * 26; p.Begin(); p.AddLines(x, 3, x, 42); p.Stroke(Dk, 1.2f); p.Begin(); p.AddPoly(x - 3, 42, x + 3, 42, x + 7, 49, x - 7, 49); p.Paint(Col.Hex(0xb84a2a), Dk, 1f); if (!lampsOff) { p.Begin(); p.AddPoly(x - 6, 49, x + 6, 49, x + 10, F - 27, x - 10, F - 27); p.Fill(Col.Hex(0xff8a3d, 0.16f)); } }
                // the pot
                p.Rect(58, F - 34, 13, 10, Ak.SteelDark, Dk, 1.1f, 1.5f); p.Begin(); p.AddLines(68, F - 32, 75, F - 44); p.Stroke(Dk, 2.2f); p.Stroke(Ak.Steel, 1f);
                float st = (t * 0.4f) % 1f; p.Begin(); p.AddCurve(62, F - 36, 64, F - 41 - st * 3, 61, F - 46 - st * 4); p.Stroke(Col.White.A(0.4f * (1 - st)), 1.2f);
                // menu: today's special, as ever
                float cx = CX + 4;
                Rect2(cx - 19, 16, 38, 32, Col.Hex(0x23302a));
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(cx - 15, 28 + i * 4.6f, 20 + (i * 7) % 9, 1.6f); p.Fill(Wh.A(0.85f));
                p.Begin(); p.AddStar(cx + 10, 23, 6, 3.6f, 10); p.Fill(Ak.Hazard); p.Begin(); p.AddRect(cx - 15, 20, 14, 2.6f); p.Fill(Wh);
                // table, benches, condiments
                float tx = W - 74;
                Desk(tx, 52, 17, Ak.Wood);
                p.Begin(); p.AddRect(tx - 6, F - 9, 22, 3, 1); p.AddRect(tx + 36, F - 9, 22, 3, 1); p.Paint(Ak.WoodDark, Ak.WoodDark.Dark(0.5f), 1f);
                p.Begin(); p.AddRect(tx - 3, F - 6, 2, 7); p.AddRect(tx + 11, F - 6, 2, 7); p.AddRect(tx + 39, F - 6, 2, 7); p.AddRect(tx + 53, F - 6, 2, 7); p.Fill(Ak.WoodDark.Dark(0.5f));
                p.Rect(tx + 8, F - 22.4f, 16, 2, Col.Hex(0x8a6a4a), Dk, 0.8f, 1); p.Ellipse(tx + 16, F - 23.4f, 5, 1.6f, Wh, Dk, 0.7f); p.Ellipse(tx + 16, F - 24, 3, 1.4f, slop[0]);
                p.Rect(tx + 34, F - 28, 3.4f, 8, Ak.Red, Col.Hex(0x5a120e), 0.8f, 1.2f); p.Rect(tx + 39.6f, F - 25, 2.6f, 5, Wh, Dk, 0.7f, 1); p.Rect(tx + 43.6f, F - 25, 2.6f, 5, Dk);
                if (lv >= 2) { p.Circle(cx + 34, 24, 6, Wh, Dk, 1.2f); p.Begin(); p.AddLines(cx + 34, 24, cx + 34, 20); p.AddLines(cx + 34, 24, cx + 37, 25); p.Stroke(Ak.Ink, 1f); }
                if (lv >= 3) { Box(W - 20, F - 44, 13, 45, Ak.Steel, 1.5f); p.Begin(); for (int i = 0; i < 6; i++) p.AddRect(W - 18, F - 40 + i * 7, 9, 1.6f); p.Fill(Col.Hex(0x8a6a4a)); }
                if (lv >= 4) { Box(80, F - 30, 16, 31, Col.Hex(0x4f7ac8), 2); p.Rect(82, F - 27, 12, 12, Col.Hex(0xbfe9ff, 0.7f)); p.Begin(); p.AddRect(84, F - 11, 8, 3, 1); p.Fill(Dk); }
            }

            void Pub()
            {
                // back bar
                p.Rect(10, 22, 64, 30, Col.Hex(0x23302a), Ak.WoodDark.Dark(0.3f), 1.4f, 1.5f);
                p.Begin(); p.AddPoly(14, 24, 24, 24, 14, 40); p.Fill(Col.White.A(0.1f));
                Shelves(12, 36, 60, 2, 3, 14);
                // the bar
                Box(8, F - 25, 70, 26, Ak.Wood, 2);
                p.Rect(6, F - 28, 74, 4.4f, Ak.WoodDark, Ak.WoodDark.Dark(0.5f), 1.2f, 1.5f);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(14 + i * 16, F - 20, 11, 16, 1.5f); p.Stroke(Ak.WoodDark.A(0.7f), 1f);
                Col[] pumps = { Ak.Red, Ak.Gold, Col.Hex(0x4f9a4a) };
                for (int i = 0; i < 3; i++) { float x = 20 + i * 11; p.Rect(x - 1.6f, F - 39, 3.2f, 11, Dk, Col.Hex(0x0b0e12), 0.8f, 1); p.Rect(x - 2.6f, F - 45, 5.2f, 7, pumps[i], Line(pumps[i]), 0.9f, 1.5f); }
                // pints
                p.Begin(); p.AddRect(56, F - 36, 5.4f, 8, 1); p.AddRect(65, F - 36, 5.4f, 8, 1); p.Paint(Col.Hex(0xe0a030), Col.Hex(0x6a4410), 0.9f);
                p.Begin(); p.AddRect(55.6f, F - 38, 6.2f, 2.6f, 1.2f); p.AddRect(64.6f, F - 38, 6.2f, 2.6f, 1.2f); p.Fill(Wh);
                // dartboard, one dart in the wall
                float cx = CX + 4;
                p.Circle(cx, 36, 13, Col.Hex(0x1a1e24), Col.Hex(0x0b0e12), 1.4f);
                p.Begin(); for (int i = 0; i < 10; i++) p.AddSector(cx, 36, 11, i * 36, i * 36 + 18); p.Fill(Cream);
                p.Begin(); p.AddRingSeg(cx, 36, 6, 7.4f, 0, 360); p.Fill(Ak.Red); p.Circle(cx, 36, 2.4f, Col.Hex(0x4f9a4a)); p.Circle(cx, 36, 1.1f, Ak.Red);
                p.Begin(); p.AddLines(cx + 18, 30, cx + 24, 26); p.Stroke(Ak.Steel, 1.1f); p.Begin(); p.AddPoly(cx + 24, 26, cx + 28, 25, cx + 26, 22); p.Fill(Ak.Red);
                // The Blast Radius
                float sx = W - 46;
                p.Begin(); p.AddLines(sx - 8, 3, sx - 8, 12); p.AddLines(sx + 8, 3, sx + 8, 12); p.Stroke(Dk, 1.2f);
                Rect2(sx - 15, 12, 30, 24, Col.Hex(0x2a4a3a));
                p.Begin(); p.AddRect(sx - 2, 24, 4, 8); p.AddCircle(sx, 22, 5.4f); p.AddCircle(sx - 5, 23.4f, 3.4f); p.AddCircle(sx + 5, 23.4f, 3.4f); p.AddEllipse(sx, 32.4f, 7, 1.6f); p.Fill(Col.Hex(0xff8a3d));
                p.Begin(); p.AddCircle(sx, 21, 2.6f); p.Fill(Ak.Hazard);
                p.Rect(sx - 15, 12, 30, 24, Ak.Gold.A(0), Ak.Gold, 1.2f, 1.5f);
                // table and stools
                float tx = W - 48;
                p.Begin(); p.AddLines(tx, F - 18, tx, F + 1); p.AddLines(tx - 6, F + 2, tx + 6, F + 2); p.Stroke(Dk, 2.6f);
                p.Ellipse(tx, F - 19, 15, 3, Ak.Wood, Ak.WoodDark.Dark(0.5f), 1.2f);
                p.Rect(tx - 3, F - 28, 5.4f, 8, Col.Hex(0xe0a030), Col.Hex(0x6a4410), 0.9f, 1); p.Rect(tx - 3.4f, F - 30, 6.2f, 2.6f, Wh, 1.2f);
                for (int s = -1; s <= 1; s += 2) { float x = tx + s * 24; p.Begin(); p.AddLines(x - 3, F + 2, x - 2, F - 11); p.AddLines(x + 3, F + 2, x + 2, F - 11); p.Stroke(Dk, 1.6f); p.Rect(x - 5.6f, F - 14, 11.2f, 3.6f, Col.Hex(0x9a3434), Col.Hex(0x4a1414), 1f, 1.6f); }
                // fairy lights
                p.Begin(); p.AddCurve(4, 8, CX * 0.5f, 17, CX, 9, CX * 1.5f, 17, W - 4, 8); p.Stroke(Dk, 0.8f);
                Col[] fl = { Ak.Red, Ak.Hazard, Col.Hex(0x7dff9a), Col.Hex(0x7de8ff) };
                for (int k = 0; k < 4; k++)
                {
                    p.Begin();
                    for (int i = k; i < 16; i += 4) { float u = (i + 0.5f) / 16f, x = 4 + (W - 8) * u, y = 12.4f + 4.4f * (float)-Math.Cos(u * Math.PI * 4) * 0.9f; p.AddCircle(x, y, 1.5f); }
                    p.Fill(lampsOff ? Dk : fl[k].A(Blink(1.2f, k) ? 1f : 0.55f));
                }
                if (lv >= 3)
                {
                    // quiz night
                    float qx = W - 14;
                    p.Begin(); p.AddPoly(qx - 8, F + 2, qx + 8, F + 2, qx + 6, F - 24, qx - 6, F - 24); p.Paint(Col.Hex(0x23302a), Ak.Wood, 1.6f);
                    p.D("M" + N(qx - 2.6f) + " " + N(F - 17) + " q2.6 -3.4 5 0 q1 2.6 -2.4 4.4 l0 2"); p.Stroke(Wh, 1.2f); p.Circle(qx, F - 6.4f, 0.9f, Wh);
                }
                if (lv >= 4) { Box(82, F - 40, 14, 41, Col.Hex(0x8a3a2a), 3); p.Rect(84, F - 37, 10, 12, Col.Hex(0xfff2b0, lampsOff ? 0.2f : 0.85f), 2); p.Begin(); for (int i = 0; i < 3; i++) p.AddRect(84.6f, F - 22 + i * 4, 8.8f, 2.4f); p.Fill(Ak.Gold); }
            }

            void Gym()
            {
                // treadmill
                p.Begin(); p.AddPoly(10, F + 2, 62, F + 2, 62, F - 4, 10, F - 8); p.Paint(Dk, Col.Hex(0x0b0e12), LW);
                p.Begin(); float sp = lampsOff ? 0 : (t * 14) % 8; for (float x = 14 + sp; x < 58; x += 8) { p.MoveTo(x, F - 7 + (x - 10) * 0.07f); p.LineTo(x - 3, F - 2); } p.Stroke(Ak.SteelDark, 1f);
                p.Begin(); p.AddLines(56, F - 4, 62, F - 44); p.AddLines(60, F - 36, 40, F - 34); p.Stroke(Col.Hex(0x0b0e12), 4f); p.Stroke(Ak.Steel, 2f);
                p.Begin(); p.AddRectRot(63, F - 47, 15, 9, -12, 2); p.Paint(Dk, Col.Hex(0x0b0e12), 1.1f); p.Begin(); p.AddRectRot(63, F - 47, 10, 4.4f, -12, 1); p.Fill(lampsOff ? Ak.SteelDark : Ak.Red);
                // the poster: hang in there
                float cx = CX + 2;
                Rect2(cx - 16, 14, 32, 42, Col.Hex(0x8fc8e8));
                p.Begin(); p.AddLines(cx - 16, 22, cx + 16, 20); p.Stroke(Col.Hex(0x6a4a2a), 3f);
                p.Begin(); p.AddLines(cx - 4, 22, cx - 4, 28); p.AddLines(cx + 4, 21.4f, cx + 4, 28); p.Stroke(Col.Hex(0x7a3a0a), 3.6f); p.Stroke(Col.Hex(0xe8943a), 2f);
                p.Begin(); p.AddPoly(cx - 6, 28, cx - 7, 24, cx - 3, 27); p.AddPoly(cx + 6, 28, cx + 7, 24, cx + 3, 27); p.AddEllipse(cx, 31, 6.4f, 5); p.AddEllipse(cx, 40, 4.6f, 6.4f); p.Paint(Col.Hex(0xe8943a), Col.Hex(0x7a3a0a), 1f);
                p.Begin(); p.AddCurve(cx + 3, 45, cx + 8, 48, cx + 6, 52); p.Stroke(Col.Hex(0x7a3a0a), 2.8f); p.Stroke(Col.Hex(0xe8943a), 1.4f);
                p.Begin(); p.MoveTo(cx - 4, 30); p.LineTo(cx - 1.6f, 32); p.MoveTo(cx - 1.6f, 30); p.LineTo(cx - 4, 32); p.MoveTo(cx + 1.6f, 30); p.LineTo(cx + 4, 32); p.MoveTo(cx + 4, 30); p.LineTo(cx + 1.6f, 32); p.Stroke(Ak.Ink, 0.8f);
                p.Begin(); p.AddEllipse(cx, 16.6f, 4.4f, 1.3f); p.Stroke(Ak.Hazard, 1f);
                p.Begin(); p.AddRect(cx - 10, 50.6f, 20, 1.8f); p.Fill(Wh);
                // weights
                float rx = W - 66;
                p.Begin(); p.AddLines(rx, F + 2, rx, F - 30); p.AddLines(rx + 44, F + 2, rx + 44, F - 30); p.Stroke(Col.Hex(0x0b0e12), 3.4f); p.Stroke(Ak.Steel, 1.6f);
                p.Begin(); p.AddRect(rx - 8, F - 32, 60, 2.6f, 1.2f); p.Fill(Ak.SteelLight);
                p.Begin(); p.AddRect(rx - 10, F - 41, 5, 20, 2); p.AddRect(rx - 4, F - 38, 4, 14, 1.6f); p.AddRect(rx + 49, F - 41, 5, 20, 2); p.AddRect(rx + 44, F - 38, 4, 14, 1.6f); p.Paint(Dk, Col.Hex(0x0b0e12), 1f);
                p.Begin(); p.AddRect(rx + 6, F - 12, 32, 2.6f, 1); p.Fill(Ak.Steel);
                p.Begin(); for (int i = 0; i < 3; i++) { float x = rx + 10 + i * 10; p.AddRect(x, F - 17, 7, 1.8f); p.AddRect(x - 1.6f, F - 19, 3, 6, 1); p.AddRect(x + 5.6f, F - 19, 3, 6, 1); } p.Fill(Col.Hex(0x4f7ac8));
                // exercise ball, kettlebell
                p.Circle(W - 16, F - 8, 9.4f, Col.Hex(0xe86fa8), Col.Hex(0x6a1c44), LW); p.Begin(); p.AddArc(W - 18, F - 10, 5.4f, 190, 260); p.Stroke(Col.White.A(0.6f), 1.4f);
                p.Begin(); p.AddArc(78, F - 8, 3.4f, 180, 360); p.Stroke(Dk, 2f); p.Circle(78, F - 4, 5, Dk, Col.Hex(0x0b0e12), 1f);
                if (lv >= 2) { p.Begin(); p.AddRect(cx - 44, 24, 12, 22, 1.5f); p.Paint(Col.Hex(0xbfe9ff, 0.5f), Ak.Steel, 1.4f); p.Begin(); p.AddPoly(cx - 42, 26, cx - 38, 26, cx - 42, 36); p.Fill(Col.White.A(0.4f)); }
                if (lv >= 3) { Box(W - 92, F - 26, 10, 27, Wh, 1.5f); p.Begin(); p.AddRoundPoly(2.4f, W - 91.4f, F - 26, W - 82.6f, F - 26, W - 82.6f, F - 38, W - 91.4f, F - 38); p.Paint(Col.Hex(0x3fa8e0, 0.75f), Line(Ak.Blue), 1f); }
                if (lv >= 4) { p.Begin(); p.AddStar(cx + 30, 26, 6, 2.6f, 5); p.Fill(Ak.Gold); p.Begin(); p.AddPoly(cx + 27, 31, cx + 29.6f, 40, cx + 30, 36, cx + 30.4f, 40, cx + 33, 31); p.Fill(Ak.Red); }
            }

            void Cinema()
            {
                float sx = 20, sw = W - 84;
                // projector beam
                float px = W - 22, py = 24;
                if (!lampsOff) { p.Begin(); p.AddPoly(px - 8, py, sx + sw, 12, sx + sw, 60); p.Fill(Col.White.A(0.07f + 0.02f * Ak.Wave(t, 0.17f))); }
                // the screen: fire-safety video, part one of one
                p.Rect(sx, 11, sw, 50, lampsOff ? Col.Hex(0x4a525c) : Col.Hex(0xe8eef2), Dk, 1.6f, 1.5f);
                if (!lampsOff)
                {
                    float fx = sx + sw * 0.3f, fl = 1f + 0.12f * Ak.Wave(t, 0.3f);
                    p.Begin(); p.AddDrop(fx, 52, 11, 28 * fl); p.Fill(Col.Hex(0xff7a1a)); p.Begin(); p.AddDrop(fx + 1, 52, 6, 15 * fl); p.Fill(Ak.Hazard);
                    // a man pointing at it
                    float mx = sx + sw * 0.68f;
                    p.Circle(mx, 28, 4.4f, Col.Hex(0x3a4856)); p.Begin(); p.AddLines(mx, 33, mx, 46); p.AddLines(mx, 46, mx - 4, 56); p.AddLines(mx, 46, mx + 4, 56); p.AddLines(mx, 37, mx - 12, 33 + Ak.Wave(t, 0.8f)); p.AddLines(mx, 37, mx + 6, 43); p.Stroke(Col.Hex(0x3a4856), 2.2f);
                    p.Begin(); p.AddRect(sx + 4, 15, 16, 2); p.AddRect(sx + 4, 19, 10, 2); p.Fill(Col.Hex(0x3a4856, 0.7f));
                }
                // curtains and pelmet
                Col vel = Col.Hex(0x9a2a34), vl = Col.Hex(0x4a0f18);
                p.Begin(); p.AddPoly(sx - 10, 8, sx + 4, 8, sx, 30, sx + 3, 66, sx - 10, 66); p.AddPoly(sx + sw + 10, 8, sx + sw - 4, 8, sx + sw, 30, sx + sw - 3, 66, sx + sw + 10, 66); p.Paint(vel, vl, 1.3f);
                p.Rect(sx - 12, 5, sw + 24, 5, vel.Dark(0.15f), vl, 1.2f, 1.5f);
                // projector
                p.Rect(px - 14, py + 8, 28, 2.6f, Ak.WoodDark);
                Box(px - 9, py - 4, 18, 12, Dk, 2); p.Rect(px - 14, py - 1, 6, 5, Ak.SteelDark, Col.Hex(0x0b0e12), 0.9f, 1);
                for (int i = 0; i < 2; i++)
                {
                    float rx = px - 4 + i * 10, ry = py - 9 - i * 2;
                    p.Circle(rx, ry, 5.4f, Ak.SteelDark, Col.Hex(0x0b0e12), 1f);
                    p.Begin(); for (int k = 0; k < 3; k++) { float a = (lampsOff ? 0 : t * 200) + k * 120 + i * 40; p.MoveTo(rx, ry); p.LineTo(rx + 4.6f * Ak.Cos(a), ry + 4.6f * Ak.Sin(a)); } p.Stroke(Ak.SteelLight, 1f);
                }
                // seats at the sides, popcorn
                for (int i = 0; i < 2; i++) { float x = 8 + i * 17; p.Rect(x, F - 18, 15, 16, vel, vl, 1.3f, 3.4f); p.Rect(x - 1, F - 7, 17, 8, vel.Dark(0.15f), vl, 1.1f, 2); }
                for (int i = 0; i < 2; i++) { float x = W - 78 + i * 17; p.Rect(x, F - 18, 15, 16, vel, vl, 1.3f, 3.4f); p.Rect(x - 1, F - 7, 17, 8, vel.Dark(0.15f), vl, 1.1f, 2); }
                float bx = W - 36;
                Box(bx, F - 18, 26, 19, Ak.Red, 2);
                p.Rect(bx + 2, F - 44, 22, 26, Col.Hex(0xfff2b0, 0.25f), Dk, 1.1f, 1);
                p.Begin(); for (int i = 0; i < 9; i++) p.AddCircle(bx + 5 + (i * 7) % 17, F - 21 - (i * 5) % 12, 2.2f); p.Paint(Col.Hex(0xfff2b0), Col.Hex(0xb89a3a), 0.6f);
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(bx + 1 + i * 6.6f, F - 49, 3.3f, 5); p.Fill(Wh); p.Rect(bx + 1, F - 49, 24, 5, Ak.Red.A(0), Dk, 1f);
                if (lv >= 3) { Sign(W - 52, 60, 14, 9, Col.Hex(0x4f9a4a), Wh, 4); }
                if (lv >= 4) { p.Begin(); for (int i = 0; i < 6; i++) p.AddCircle(sx + 6 + i * (sw - 12) / 5f, 64, 1.3f); p.Fill(lampsOff ? Dk : Ak.Hazard); }
            }

            void Cabinet(float x, Col k, int kind, int phase)
            {
                p.Begin(); p.AddRoundPoly(2, x, F + 1, x + 22, F + 1, x + 22, F - 54, x + 3, F - 54, x, F - 44); p.Paint(k, Line(k), LW);
                p.Rect(x + 3, F - 52, 17, 5.4f, lampsOff ? Dk : Ak.Hazard.Light(0.2f), Line(k), 0.9f, 1);
                Screen(x + 3, F - 45, 17, 15, kind == 6 ? Col.Hex(0x7dff9a) : Col.Hsl(phase * 70 + 180, 0.9f, 0.7f), kind, phase);
                p.Begin(); p.AddPoly(x + 1, F - 28, x + 22, F - 28, x + 22, F - 22, x - 1.6f, F - 22); p.Paint(k.Dark(0.25f), Line(k), 1f);
                p.Begin(); p.AddLines(x + 7, F - 26, x + 6, F - 31); p.Stroke(Dk, 1.4f); p.Circle(x + 6, F - 31.6f, 1.8f, Ak.Red);
                p.Begin(); p.AddCircle(x + 14, F - 25.6f, 1.4f); p.AddCircle(x + 18, F - 25.6f, 1.4f); p.Fill(Ak.Hazard);
                p.Rect(x + 8, F - 14, 6, 8, Dk, Col.Hex(0x0b0e12), 0.8f, 1); p.Rect(x + 10.2f, F - 12, 1.6f, 3.4f, Ak.Gold);
            }

            void Arcade()
            {
                Cabinet(8, Col.Hex(0xc8473d), 9, 0); Cabinet(33, Col.Hex(0x4f7ac8), 7, 1);
                Cabinet(W - 55, Col.Hex(0x8a5fc0), 6, 2); Cabinet(W - 30, Col.Hex(0x4f9a4a), 1, 3);
                if (!lampsOff)
                {
                    // the one with somebody in it: it only wants to play Pong
                    float x = W - 55, bx = x + 6 + ((t * 9) % 11);
                    p.Begin(); p.AddRect(x + 4.6f, F - 41, 1.2f, 5); p.AddRect(x + 17.4f, F - 39 + Ak.Wave(t, 1.3f) * 2, 1.2f, 5); p.AddRect(bx, F - 34, 1.4f, 1.4f); p.Fill(Col.White);
                    p.Begin(); p.MoveTo(x + 8, F - 43.6f); p.LineTo(x + 15, F - 42.4f); p.Stroke(Col.Hex(0x7dff9a), 0.9f);
                }
                // neon
                float cx = CX;
                Glow(cx, 34, 18, Col.Hex(0xff6be0), 0.14f);
                p.Begin(); p.AddStar(cx, 34, 14, 6.4f, 5); p.Stroke(lampsOff ? Dk : Col.Hex(0xff6be0), 2f);
                p.Begin(); p.AddEllipseRot(cx, 34, 21, 5.4f, -18); p.Stroke(lampsOff ? Dk : Col.Hex(0x7de8ff), 1.6f);
                p.Begin(); p.AddRect(cx - 16, 56, 9, 2.6f); p.AddRect(cx - 5, 56, 9, 2.6f); p.AddRect(cx + 6, 56, 10, 2.6f); p.Fill(lampsOff ? Dk : (Blink(1.5f) ? Ak.Hazard : Ak.Hazard.Dark(0.5f)));
                // carpet of a certain era
                p.Begin(); for (int i = 0; i < 9; i++) { float x = 14 + i * (W - 28) / 8f, y = F + 5 + (i % 3) * 2.6f; p.AddPoly(x, y, x + 4, y + 1, x + 1.6f, y + 3.6f); } p.Fill(Col.Hex(0xff6be0, 0.55f));
                p.Begin(); for (int i = 0; i < 8; i++) { float x = 26 + i * (W - 40) / 8f, y = F + 6 + ((i + 1) % 3) * 2.2f; p.AddRect(x, y, 3.4f, 1.4f); } p.Fill(Col.Hex(0x7de8ff, 0.55f));
                if (lv >= 2) { Box(58, F - 30, 12, 31, Ak.Hazard, 2); p.Rect(60, F - 27, 8, 6, Dk); p.Circle(64, F - 12, 2.6f, Ak.Steel, Dk, 0.9f); }
                if (lv >= 3)
                {
                    // claw machine: it has never paid out
                    float kx = W - 84;
                    Box(kx, F - 20, 24, 21, Col.Hex(0xe86fa8), 2);
                    p.Rect(kx + 1.5f, F - 52, 21, 32, Col.Hex(0xbfe9ff, 0.25f), Dk, 1.2f, 1);
                    p.Begin(); p.AddLines(kx + 12, F - 52, kx + 12, F - 40); p.AddLines(kx + 12, F - 40, kx + 9, F - 35); p.AddLines(kx + 12, F - 40, kx + 15, F - 35); p.Stroke(Dk, 1.2f);
                    Alien(kx + 8, F - 21, 3.6f, 120); Alien(kx + 16, F - 21, 3.6f, 300, 1);
                }
                if (lv >= 4) Sign(cx - 14, 64, 28, 12, Dk, Ak.Hazard);
            }

            void Nightclub()
            {
                float cx = CX; Col pk = Col.Hex(0xff6be0), cy = Col.Hex(0x5af0ff);
                p.Rect(2, 3, W - 4, 93, Col.Hex(0x1a0a2e, lampsOff ? 0 : 0.34f));
                // beams from the mirror ball
                if (!lampsOff)
                {
                    Col[] bc = { pk, cy, Ak.Hazard, Col.Hex(0x7dff9a) };
                    for (int i = 0; i < 4; i++) { float a = 50 + i * 27 + Ak.Wave(t, 3f + i) * 10, bl = Math.Min(110, (F - 20) / Math.Max(0.3f, Ak.Sin(a))), ex = cx + bl * Ak.Cos(a), ey = 18 + bl * Ak.Sin(a); p.Begin(); p.AddPoly(cx, 18, ex - 9, ey, ex + 9, ey); p.Fill(bc[i].A(0.13f)); }
                }
                p.Begin(); p.AddLines(cx, 3, cx, 10); p.Stroke(Dk, 1.2f);
                p.Circle(cx, 18, 8.6f, Ak.SteelLight, Dk, 1.3f);
                p.Begin(); p.AddEllipse(cx, 18, 8.6f, 3); p.AddEllipse(cx, 18, 3.4f, 8.6f); p.AddEllipse(cx, 18, 6.6f, 8.6f); p.AddLines(cx - 8, 14, cx + 8, 14); p.AddLines(cx - 8, 22, cx + 8, 22); p.Stroke(Ak.SteelDark.A(0.7f), 0.7f);
                if (!lampsOff) { p.Begin(); p.AddSparkle(cx - 4 + Ak.Wave(t, 0.7f) * 3, 15, 2.6f); p.AddSparkle(cx + 12, 12 + Ak.Wave(t, 0.9f) * 2, 1.8f); p.Fill(Col.White); }
                // Club Tentacle, in neon
                float nx = cx, ny = 48;
                Glow(nx, ny, 22, pk, 0.14f);
                p.Begin(); p.AddCurve(nx - 20, ny + 12, nx - 10, ny + 6, nx - 12, ny - 8, nx, ny - 10, nx + 12, ny - 8, nx + 8, ny + 4, nx + 18, ny + 4, nx + 22, ny - 4); p.Stroke(lampsOff ? Dk : pk, 3f);
                p.Begin(); p.AddCircle(nx - 9, ny + 2, 1.4f); p.AddCircle(nx - 8, ny - 5, 1.4f); p.AddCircle(nx + 2, ny - 6.6f, 1.4f); p.AddCircle(nx + 8, ny - 2, 1.4f); p.Fill(lampsOff ? Dk : Col.White);
                // DJ booth, speakers, the DJ
                float thump = lampsOff ? 0 : Math.Abs(Ak.Wave(t, 0.5f)) * 1.2f;
                for (int i = 0; i < 2; i++) { float y = F - 30 - i * 31; Box(8, y, 24, 30, Dk, 2); p.Begin(); p.AddCircle(20, y + 9, 5 + thump * 0.5f); p.AddCircle(20, y + 22, 7 + thump); p.Paint(Col.Hex(0x3a424c), Col.Hex(0x0b0e12), 1f); p.Begin(); p.AddCircle(20, y + 9, 1.8f); p.AddCircle(20, y + 22, 2.6f); p.Fill(Ak.SteelLight); }
                Alien(64, F - 26, 10, 265, 2);
                p.Begin(); p.AddArc(64, F - 36, 9.4f, 190, 350); p.Stroke(Dk, 2f); p.Begin(); p.AddRect(53, F - 39, 4, 7, 1.6f); p.AddRect(71, F - 39, 4, 7, 1.6f); p.Fill(Dk);
                Box(36, F - 27, 58, 28, Col.Hex(0x2a1a4a), 2);
                p.Rect(36, F - 27, 58, 3, lampsOff ? Dk : cy);
                p.Begin(); p.AddEllipse(51, F - 29, 9, 2.6f); p.AddEllipse(79, F - 29, 9, 2.6f); p.Paint(Col.Hex(0x0b0e12), Ak.Steel, 0.8f); p.Begin(); p.AddEllipse(51, F - 29, 2.4f, 0.8f); p.AddEllipse(79, F - 29, 2.4f, 0.8f); p.Fill(Ak.Red);
                p.Begin(); for (int i = 0; i < 6; i++) { float h = lampsOff ? 2 : 3 + ((int)Math.Floor(t * 8) * (i + 3) * 7 % 11); p.AddRect(44 + i * 7.4f, F - 6 - h, 5, h); } p.Fill(lampsOff ? Dk : Col.Hex(0x7dff9a));
                // bar with luminous cocktails
                float bx = W - 96;
                Shelves(bx + 6, 34, 58, 2, 3, 13);
                Box(bx, F - 25, 70, 26, Col.Hex(0x3a1a5a), 2); p.Rect(bx - 2, F - 28, 74, 4, lampsOff ? Dk : pk, Col.Hex(0x4a1438), 1f, 1.5f);
                Col[] ck = { cy, Col.Hex(0x7dff9a), Ak.Hazard };
                for (int i = 0; i < 3; i++) { float x = bx + 14 + i * 18; p.Begin(); p.AddPoly(x - 5, F - 41, x + 5, F - 41, x, F - 35); p.Paint(ck[i].A(lampsOff ? 0.4f : 0.95f), Wh.A(0.7f), 0.8f); p.Begin(); p.AddLines(x, F - 35, x, F - 29.4f); p.AddLines(x - 3, F - 29, x + 3, F - 29); p.Stroke(Wh.A(0.8f), 0.9f); Glow(x, F - 39, 5, ck[i], 0.3f); }
                // dance floor
                int step = (int)Math.Floor(t * 3);
                Col[] tiles = { pk, cy, Ak.Hazard, Col.Hex(0x7dff9a) };
                for (int i = 0; i < 8; i++) { float x0 = cx - 60 + i * 15; p.Begin(); p.AddPoly(x0 - 2, F + 12, x0 + 12, F + 12, x0 + 13, F + 4, x0 + 1, F + 4); p.Fill(tiles[(i + step) % 4].A(lampsOff ? 0.12f : ((i + step) % 3 == 0 ? 0.85f : 0.4f))); }
                // velvet rope
                p.Begin(); p.AddLines(W - 22, F + 2, W - 22, F - 22); p.AddLines(W - 8, F + 2, W - 8, F - 22); p.Stroke(Col.Hex(0x7a5310), 2.6f); p.Stroke(Ak.Gold, 1.3f);
                p.Begin(); p.AddCircle(W - 22, F - 23, 2); p.AddCircle(W - 8, F - 23, 2); p.Fill(Ak.Gold);
                p.Begin(); p.AddCurve(W - 22, F - 20, W - 15, F - 13, W - 8, F - 20); p.Stroke(Col.Hex(0x9a2a34), 2.2f);
                if (lv >= 3) { Alien(cx - 40, F - 2, 7, 40, 1); Alien(cx + 44, F - 2, 7, 150, 2); }
                if (lv >= 4) { p.Begin(); p.AddRect(102, 22, 16, 22, 2); p.Paint(Dk, Col.Hex(0x0b0e12), 1.2f); p.Begin(); p.AddCircle(110, 28, 3); p.AddCircle(110, 37, 4.4f + thump * 0.5f); p.Fill(Col.Hex(0x3a424c)); }
            }

            void Edu()
            {
                float cx = CX;
                // blackboard: Buttons, Which Ones Not To Press
                p.Rect(cx - 38, 13, 76, 42, Ak.Wood, Ak.WoodDark.Dark(0.4f), 1.4f, 1.5f);
                p.Rect(cx - 35, 16, 70, 36, Col.Hex(0x2a4a3a));
                p.Begin(); p.AddCircle(cx - 20, 32, 7.5f); p.AddCircle(cx - 20, 32, 4); p.Stroke(Col.Hex(0xff9a8a), 1.2f);
                p.Begin(); p.MoveTo(cx - 29, 23); p.LineTo(cx - 11, 41); p.MoveTo(cx - 11, 23); p.LineTo(cx - 29, 41); p.Stroke(Wh.A(0.9f), 1.4f);
                // Keith: An Introduction
                p.Begin(); p.AddCircle(cx + 14, 26, 4); p.AddLines(cx + 14, 30, cx + 14, 41); p.AddLines(cx + 14, 41, cx + 10, 48); p.AddLines(cx + 14, 41, cx + 18, 48); p.AddLines(cx + 8, 34, cx + 20, 34); p.AddLines(cx + 11.6f, 27.6f, cx + 16.4f, 27.6f); p.AddLines(cx + 30, 24, cx + 20, 26); p.AddLines(cx + 22.4f, 24, cx + 20, 26, cx + 22.6f, 27.6f); p.Stroke(Wh.A(0.9f), 1f);
                p.Begin(); p.AddRect(cx - 4, 20, 12, 1.4f); p.AddRect(cx - 30, 46, 18, 1.4f); p.AddRect(cx + 22, 44, 10, 1.4f); p.Fill(Wh.A(0.7f));
                p.Rect(cx - 12, 55, 24, 2.4f, Ak.WoodDark); p.Rect(cx - 6, 53.6f, 5, 1.6f, Wh);
                // teacher's desk: apple, globe, books
                Desk(8, 52, 20, Ak.Wood);
                p.Circle(16, F - 26.6f, 3.2f, Ak.Red, Col.Hex(0x5a120e), 0.9f); p.Begin(); p.AddEllipseRot(17.6f, F - 30.6f, 1.2f, 2.2f, 40); p.Fill(Col.Hex(0x4f9a4a));
                p.Begin(); p.AddLines(34, F - 23.6f, 34, F - 27); p.AddLines(30, F - 23.4f, 38, F - 23.4f); p.Stroke(Dk, 1.4f);
                p.Circle(34, F - 33, 6.4f, Col.Hex(0x4fa3e0), Dk, 1.1f); p.Begin(); p.AddBlob(0.5f, 30, F - 35, 33, F - 37.6f, 35, F - 33, 32, F - 30.6f); p.AddBlob(0.5f, 36, F - 36, 39, F - 34, 37.6f, F - 31); p.Fill(Col.Hex(0x69c24a));
                p.Begin(); p.AddRect(44, F - 26.6f, 13, 3.2f); p.AddRect(45, F - 29.8f, 11, 3.2f); p.AddRect(44, F - 33, 12, 3.2f); p.Paint(Ak.Red, Dk, 0.8f); p.Rect(45, F - 29.8f, 11, 3.2f, Col.Hex(0x4f7ac8), Dk, 0.8f);
                // pupils' desks
                for (int i = 0; i < 2; i++) { float x = W - 68 + i * 32; Desk(x, 22, 13, Col.Hex(0xc8a86a)); Chair(x + 11, Col.Hex(0x4f7ac8), false); p.Begin(); p.AddRectRot(x + 9, F - 17.6f, 9, 1.6f, -4); p.Fill(Wh); }
                Shelves(W - 66, 40, 56, lv >= 2 ? 2 : 1, 4, 14);
                // the pointy hat of learning
                if (lv >= 2) { float dx = 72; p.Begin(); p.AddLines(dx - 4, F + 2, dx - 3, F - 10); p.AddLines(dx + 4, F + 2, dx + 3, F - 10); p.Stroke(Dk, 1.6f); p.Rect(dx - 6, F - 13, 12, 3.4f, Ak.Wood, Ak.WoodDark.Dark(0.4f), 1f, 1.2f); p.Begin(); p.AddPoly(dx - 5, F - 13, dx + 5, F - 13, dx, F - 29); p.Paint(Wh, Line(Wh), 1.1f); p.Begin(); p.AddRect(dx - 3.4f, F - 18.6f, 6.8f, 1.6f); p.Fill(Ak.Red); }
                if (lv >= 3)
                {
                    // solar system, some assembly required
                    p.Begin(); p.AddLines(cx - 54, 3, cx - 54, 22); p.AddLines(cx - 62, 12, cx - 46, 12); p.AddLines(cx - 62, 12, cx - 62, 30); p.AddLines(cx - 46, 12, cx - 46, 18); p.Stroke(Dk, 0.9f);
                    p.Circle(cx - 54, 25, 4.4f, Ak.Hazard, Col.Hex(0x7a5a00), 0.8f); p.Circle(cx - 62, 32, 2.6f, Col.Hex(0x4fa3e0), Dk, 0.7f); p.Circle(cx - 46, 20, 2, Ak.Red, Dk, 0.7f);
                }
                if (lv >= 4) { p.Circle(cx + 52, 22, 6, Wh, Dk, 1.2f); p.Begin(); p.AddLines(cx + 52, 22, cx + 52, 18); p.AddLines(cx + 52, 22, cx + 55, 23); p.Stroke(Ak.Ink, 1f); }
            }

            void Toilet()
            {
                // tiles
                p.Rect(2, 66, W - 4, 30, Col.Hex(0xe8eef2));
                p.Begin(); for (float x = 11; x < W - 4; x += 9) { p.MoveTo(x, 66); p.LineTo(x, F); } p.MoveTo(2, 76); p.LineTo(W - 2, 76); p.MoveTo(2, 86); p.LineTo(W - 2, 86); p.Stroke(Col.Hex(0x9aa7b0, 0.6f), 0.8f, false);
                p.Rect(2, 64, W - 4, 3, Ak.Gold);
                // plush mat
                p.Begin(); p.AddPoly(CX - 22, F + 12, CX + 20, F + 12, CX + 16, F + 5, CX - 18, F + 5); p.Paint(Col.Hex(0x9a2a34), Col.Hex(0x4a0f18), 1f);
                // basin with gold taps, gilt mirror
                float sx = 26;
                p.Ellipse(sx, 36, 12, 15, Col.Hex(0xbfe9ff, lampsOff ? 0.4f : 0.9f), Ak.Gold, 2.4f); p.Begin(); p.AddArc(sx - 3, 33, 7, 190, 250); p.Stroke(Col.White.A(0.7f), 1.4f);
                p.Rect(sx - 4, F - 22, 8, 23, Wh, Line(Wh), 1.2f, 1.5f);
                p.Begin(); p.AddSector(sx, F - 30, 15, 0, 180); p.Paint(Wh, Line(Wh), LW); p.Rect(sx - 16, F - 32, 32, 3.4f, Wh, Line(Wh), 1.1f, 1.5f);
                p.Begin(); p.AddRect(sx - 9, F - 38, 2.4f, 6); p.AddRect(sx + 6.6f, F - 38, 2.4f, 6); p.AddRect(sx - 11, F - 39.6f, 6.4f, 2.2f, 1); p.AddRect(sx + 4.6f, F - 39.6f, 6.4f, 2.2f, 1); p.AddRect(sx - 1.2f, F - 39, 2.4f, 7); p.AddRect(sx - 1.2f, F - 40, 6, 2.2f, 1); p.Paint(Ak.Gold, Col.Hex(0x7a5310), 0.8f);
                // the throne
                float tx = W - 30;
                Box(tx - 11, F - 48, 22, 22, Wh, 2.5f); p.Rect(tx + 4, F - 44, 6, 2.6f, Ak.Gold, Col.Hex(0x7a5310), 0.8f, 1.2f);
                p.Begin(); p.AddRoundPoly(3, tx - 9, F - 20, tx + 9, F - 20, tx + 6, F + 1, tx - 6, F + 1); p.Paint(Wh, Line(Wh), LW);
                p.Ellipse(tx, F - 22, 13, 4.4f, Ak.Gold, Col.Hex(0x7a5310), 1.3f); p.Ellipse(tx, F - 22.4f, 8, 2.2f, Wh);
                // heated
                if (!lampsOff) { p.Begin(); for (int i = -1; i <= 1; i++) { float w = Ak.Wave(t, 1.4f, i * 0.3f) * 1.2f; p.AddCurve(tx + i * 6, F - 28, tx + i * 6 + 2 + w, F - 33, tx + i * 6 - 2 - w, F - 38); } p.Stroke(Col.Hex(0xff8a3d, 0.6f), 1.2f); }
                // three-ply, in quantity
                p.Begin(); for (int r = 0; r < 3; r++) for (int i = 0; i < 3 - r; i++) p.AddCircle(W - 60 + i * 9 + r * 4.5f, F - 4 - r * 8, 4.4f); p.Paint(Wh, Line(Wh), 1f);
                p.Begin(); for (int r = 0; r < 3; r++) for (int i = 0; i < 3 - r; i++) p.AddCircle(W - 60 + i * 9 + r * 4.5f, F - 4 - r * 8, 1.4f); p.Fill(Col.Hex(0xb8a074));
                // keycard reader, air freshener
                p.Rect(5, 44, 8, 13, Dk, Col.Hex(0x0b0e12), 1f, 1.5f); p.Rect(6.6f, 46, 4.8f, 2.4f, lampsOff ? Dk : (Blink(1) ? Ak.Red : Col.Hex(0x7dff9a))); p.Rect(6.6f, 51, 4.8f, 1.2f, Ak.Steel);
                p.Begin(); p.AddLines(CX + 4, 3, CX + 4, 16); p.Stroke(Dk, 0.8f);
                p.Begin(); p.AddPoly(CX + 4, 15, CX + 9, 23, CX + 6.4f, 23, CX + 10, 30, CX - 2, 30, CX + 1.6f, 23, CX - 1, 23); p.Paint(Col.Hex(0x4f9a4a), Col.Hex(0x1f4a1c), 0.9f);
                if (lv >= 2) { p.Rect(W - 14, F - 34, 9, 3, Ak.Gold); p.Begin(); p.AddRect(W - 13, F - 31, 7, 9 + Ak.Wave(t, 3f)); p.Paint(Wh, Line(Wh), 0.8f); }
                if (lv >= 3) { Rect2(CX - 2, 38, 16, 20, Ak.Gold); p.Rect(CX, 40, 12, 16, Col.Hex(0x8fc8e8)); p.Begin(); p.AddEllipse(CX + 6, 50, 4, 3); p.AddCircle(CX + 6, 45.6f, 2.2f); p.Fill(Wh); }
                if (lv >= 4) { Plant(W - 72, 0.7f); }
            }

            void Complaints()
            {
                float cx = CX;
                // now serving
                Screen(cx - 11, 8, 22, 11, Ak.Red, 7, 2);
                // the hatch, shutter half down
                Rect2(cx - 26, 22, 52, 34, Col.Hex(0x10151a));
                p.Begin(); for (int i = 0; i < 4; i++) p.AddRect(cx - 24, 24 + i * 4.4f, 48, 3.6f, 0.8f); p.Paint(Ak.Steel, Dk, 0.8f);
                // somebody is in, technically
                p.Begin(); p.AddCircle(cx - 6, 48, 1.4f); p.AddCircle(cx + 2, 48, 1.4f); p.Fill(lampsOff ? Dk : Wh);
                p.Rect(cx - 30, 55, 60, 4.4f, Ak.Wood, Ak.WoodDark.Dark(0.4f), 1.2f, 1.5f);
                // the bell
                float bx = cx + 16; bool ring = !lampsOff && t > 0 && (t % 2.6f) < 0.4f;
                p.Begin(); p.AddSector(bx, 55, 5.4f, 180, 360); p.Paint(Ak.Gold, Col.Hex(0x7a5310), 1f); p.Circle(bx, 49, 1.3f, Col.Hex(0x7a5310)); p.Rect(bx - 6.4f, 54, 12.8f, 1.6f, Col.Hex(0x7a5310));
                if (ring) { p.Begin(); p.AddArc(bx, 52, 8.6f, 200, 250); p.AddArc(bx, 52, 8.6f, 290, 340); p.Stroke(Ak.Gold, 1f); }
                // a complaint, going in
                float f = lampsOff ? 0.3f : (t * 0.35f) % 1f;
                p.Begin(); p.AddRectRot(cx - 10, 52 - (1 - f) * 5, 9, 11, -6); p.Paint(Wh, Line(Wh), 0.8f);
                p.Begin(); p.AddPoly(cx - 16, 59.4f, cx - 4, 59.4f, cx - 6, 68, cx - 14, 68); p.Paint(Ak.SteelDark, Dk, 1f);
                // the shredder, directly connected
                Box(cx - 16, 68, 32, 15, Col.Hex(0x59636e), 2);
                p.Rect(cx - 12, 70.4f, 24, 2.4f, Col.Hex(0x0b0e12)); p.Circle(cx + 11, 77, 1.5f, lampsOff ? Dk : Col.Hex(0x7dff9a));
                p.Begin(); for (int i = 0; i < 7; i++) { float x = cx - 10.5f + i * 3.5f, w = Ak.Wave(t, 0.5f, i * 0.2f) * 0.8f; p.AddCurve(x, 83, x + w, 88, x - w, 93 + (i % 3) * 2); } p.Stroke(Wh, 1.5f);
                // basket of outcomes
                p.Begin(); p.AddRoundPoly(1.5f, cx - 17, F - 3, cx + 17, F - 3, cx + 14, F + 8, cx - 14, F + 8); p.Paint(Ak.Wood, Ak.WoodDark.Dark(0.4f), 1.2f);
                p.Begin(); p.AddCurve(cx - 14, F - 3, cx - 8, F - 7, cx - 2, F - 3, cx + 5, F - 7, cx + 13, F - 3); p.Stroke(Wh, 1.8f);
                // take a number
                float tx = 14;
                p.Begin(); p.AddLines(tx, F + 2, tx, F - 34); p.AddLines(tx - 5, F + 2, tx + 5, F + 2); p.Stroke(Dk, 2f);
                p.Circle(tx, F - 40, 7.4f, Ak.Red, Col.Hex(0x5a120e), 1.3f); p.Circle(tx, F - 40, 3, Col.Hex(0x5a120e));
                p.Begin(); p.AddPoly(tx + 5, F - 38, tx + 12, F - 34, tx + 10, F - 30, tx + 4, F - 34); p.Paint(Wh, Line(Wh), 0.8f);
                // suggestions box, with web
                float qx = W - 22;
                Rect2(qx - 8, 60, 16, 14, Ak.Wood); p.Rect(qx - 5, 63, 10, 1.6f, Col.Hex(0x0b0e12));
                p.Begin(); p.AddLines(qx + 8, 60, W - 3, 50); p.AddLines(qx + 8, 60, W - 3, 62); p.AddLines(qx + 8, 60, qx + 13, 48); p.AddArc(qx + 8, 60, 5, 270, 380); p.AddArc(qx + 8, 60, 9, 275, 370); p.Stroke(Wh.A(0.5f), 0.6f);
                if (lv >= 2) { Sign(6, 24, 18, 20, Ak.Paper, Col.Hex(0x4a4436)); }
                if (lv >= 3) { p.Begin(); p.AddLines(W - 26, F + 2, W - 26, F - 20); p.AddLines(W - 8, F + 2, W - 8, F - 20); p.Stroke(Col.Hex(0x7a5310), 2.4f); p.Stroke(Ak.Gold, 1.2f); p.Begin(); p.AddCurve(W - 26, F - 18, W - 17, F - 11, W - 8, F - 18); p.Stroke(Col.Hex(0x9a2a34), 2f); }
                if (lv >= 4) { Sign(W - 28, 24, 20, 12, Ak.Hazard, Ak.Ink); }
            }

            void TShirt(float x, float y, Col k, int glyph)
            {
                p.Begin(); p.AddArc(x, y - 3, 2, 180, 360); p.Stroke(Dk, 0.9f);
                p.Begin(); p.AddPoly(x - 4, y, x + 4, y, x + 10, y + 4, x + 7.6f, y + 8.6f, x + 5.6f, y + 7, x + 5.6f, y + 21, x - 5.6f, y + 21, x - 5.6f, y + 7, x - 7.6f, y + 8.6f, x - 10, y + 4); p.Paint(k, Line(k), 1.1f);
                if (glyph == 0) Trefoil(x, y + 12, 3.6f, Ak.Ink);
                else if (glyph == 1) { p.Begin(); p.AddCircle(x, y + 10.6f, 3.2f); p.AddRect(x - 1.8f, y + 12.4f, 3.6f, 3); p.Fill(Wh); p.Begin(); p.AddCircle(x - 1.2f, y + 10.6f, 0.9f); p.AddCircle(x + 1.2f, y + 10.6f, 0.9f); p.Fill(Ak.Ink); }
                else { p.Begin(); p.AddHeart(x, y + 12, 3.6f); p.Fill(Ak.Red); }
            }

            void GiftShop()
            {
                // the mugs
                Shelves(8, 30, 62, lv >= 2 ? 3 : 2, 2, 15);
                // counter and till
                Box(8, F - 22, 50, 23, Ak.Wood, 2); p.Rect(6, F - 25, 54, 4, Ak.WoodDark, Ak.WoodDark.Dark(0.5f), 1.1f, 1.5f);
                Box(14, F - 36, 18, 11, Col.Hex(0x59636e), 2); p.Rect(16, F - 41, 12, 5.4f, Dk, Col.Hex(0x0b0e12), 0.9f, 1); p.Rect(17.6f, F - 39.6f, 8.8f, 2.6f, lampsOff ? Dk : Col.Hex(0x7dff9a));
                p.Begin(); for (int j = 0; j < 2; j++) for (int i = 0; i < 4; i++) p.AddRect(16 + i * 3.6f, F - 33.6f + j * 3.4f, 2.4f, 2.2f, 0.5f); p.Fill(Wh);
                p.Rect(13, F - 27, 22, 3, Col.Hex(0x3a424c), Dk, 0.8f); p.Begin(); p.AddCircle(18, F - 28, 1.2f); p.AddCircle(22, F - 28, 1.2f); p.AddCircle(26, F - 28, 1.2f); p.Fill(Ak.Gold);
                // snow globe: the bunker, with fallout
                float gx = 46;
                p.Circle(gx, F - 32, 6, Col.Hex(0xbfe9ff, 0.5f), Dk, 1f); p.Rect(gx - 5, F - 27.4f, 10, 3, Ak.Red, Col.Hex(0x5a120e), 0.8f, 1);
                p.Begin(); p.AddRect(gx - 0.8f, F - 32, 1.6f, 4); p.AddCircle(gx, F - 33.4f, 2.2f); p.Fill(Col.Hex(0xff8a3d));
                p.Begin(); for (int i = 0; i < 4; i++) p.AddCircle(gx - 3.4f + i * 2.2f, F - 35.6f + ((i * 3 + (int)Math.Floor(t * 2)) % 4) * 1.6f, 0.5f); p.Fill(Wh);
                // T-shirts
                float rx = W - 72;
                p.Begin(); p.AddLines(rx, 33, W - 10, 33); p.AddLines(rx + 3, 33, rx + 3, F + 2); p.AddLines(W - 13, 33, W - 13, F + 2); p.Stroke(Dk, 2.2f); p.Stroke(Ak.Steel, 1f);
                TShirt(rx + 15, 38, Wh, 0); TShirt(rx + 33, 38, Col.Hex(0x2a2f38), 1); TShirt(rx + 51, 38, Col.Hex(0x9be564), 2);
                // basket of plush specimens
                float px = rx + 14;
                Alien(px + 5, F - 6, 5.6f, 130); Alien(px + 16, F - 7, 6, 300, 1); Alien(px + 27, F - 6, 5.6f, 40);
                p.Begin(); p.AddRoundPoly(2, px - 3, F - 8, px + 35, F - 8, px + 32, F + 2, px, F + 2); p.Paint(Col.Hex(0xb8925a), Col.Hex(0x4a3418), 1.2f);
                p.Begin(); for (int i = 1; i < 6; i++) { p.MoveTo(px - 2 + i * 6, F - 7); p.LineTo(px - 1 + i * 5.6f, F + 1); } p.Stroke(Col.Hex(0x4a3418, 0.5f), 0.8f);
                // exit through here, legally
                float cx = CX + 6;
                Glow(cx, 16, 12, Col.Hex(0x7dff9a), 0.14f);
                Sign(cx - 13, 10, 26, 12, lampsOff ? Col.Hex(0x1f4a2a) : Col.Hex(0x3fae5a), Wh, 4);
                // postcards
                float sx = cx - 4;
                p.Begin(); p.AddLines(sx, F + 2, sx, F - 46); p.AddLines(sx - 6, F + 2, sx + 6, F + 2); p.Stroke(Dk, 2f);
                Col[] pc = { Col.Hex(0x4fa3e0), Ak.Hazard, Ak.Pink, Col.Hex(0x9be564), Col.Hex(0xff8a3d), Wh };
                for (int j = 0; j < 3; j++) for (int s = 0; s < 2; s++) p.Rect(sx - 8.4f + s * 9.4f, F - 44 + j * 13, 7.4f, 10, pc[j * 2 + s], Dk, 0.8f, 0.6f);
                if (lv >= 3) { p.Begin(); p.AddStar(W - 22, 18, 9, 5.4f, 10); p.Paint(Ak.Hazard, Ak.HazardDark, 1f); p.Begin(); p.AddRect(W - 26, 16.4f, 8, 1.6f); p.AddRect(W - 25, 19, 6, 1.4f); p.Fill(Ak.Ink); }
                if (lv >= 4) { Mug(64, F - 26, Ak.Gold); p.Begin(); p.AddSparkle(68, F - 33, 2.4f * Pulse(0.8f, 0.6f)); p.Fill(Wh); }
            }

            void Corridor()
            {
                float cx = CX;
                // the three directors
                for (int i = 0; i < 3; i++)
                {
                    float x = cx - 30 + i * 22;
                    p.Rect(x, 26, 17, 21, Ak.Gold, Col.Hex(0x7a5310), 1.2f, 1); p.Rect(x + 2, 28, 13, 17, Col.Hex(0x3a4856));
                    p.Begin(); p.AddCircle(x + 8.5f, 34.4f, 3.4f); p.AddSector(x + 8.5f, 45, 6, 180, 360); p.Fill(Col.Hex(0x8fa3b5));
                    p.Rect(x + 4, 48.4f, 9, 2, Ak.Gold);
                    if (i < 2) { p.Begin(); p.AddLines(x + 15, 28, x + 2, 45); p.Stroke(Ak.Stamp, 1.4f); }
                }
                // the pot plant that outlived them
                Plant(W - 20, 1.55f);
                // extinguisher
                p.Rect(7, F - 38, 11, 20, Ak.Red.Dark(0.3f), Col.Hex(0x3a0a08), 1f, 1.5f);
                p.Rect(9.4f, F - 34, 6.2f, 14, Ak.Red, Col.Hex(0x5a120e), 1f, 2.4f); p.Rect(11, F - 36.4f, 3, 3, Dk);
                // this way
                Sign(8, 54, 26, 10, c.wallD.Light(0.1f), c.trim, 4);
                // wet floor
                float wx = 30;
                p.Begin(); p.AddPoly(wx - 7, F + 11, wx + 7, F + 11, wx + 2, F - 8, wx - 2, F - 8); p.Paint(Ak.Hazard, Col.Hex(0x7a5a00), 1.2f);
                p.Begin(); p.AddDrop(wx, F + 6, 2.2f, 7); p.Fill(Ak.Ink);
                // scuffs
                p.Begin(); p.AddLines(cx - 10, F + 9, cx + 6, F + 8); p.AddLines(cx + 14, F + 11, cx + 24, F + 10); p.Stroke(Col.Black.A(0.25f), 1.2f);
                if (lv >= 2) { p.Rect(cx - 9, 62, 18, 9, Wh, Line(Wh), 0.9f, 1); p.Begin(); p.AddPoly(cx - 6, 66.5f, cx + 2, 66.5f, cx + 2, 64, cx + 6.4f, 66.5f, cx + 2, 69, cx + 2, 66.5f); p.Fill(Col.Hex(0x3fae5a)); }
                if (lv >= 3) { Pipe(14, 6, W - 6, c.wallD.Light(0.2f), 3); Valve(cx + 30, 15.5f, 4.6f, Ak.Red); }
                if (lv >= 4) { p.Begin(); p.AddRoundPoly(2, cx - 22, F + 12, cx + 22, F + 12, cx + 18, F + 4, cx - 18, F + 4); p.Fill(Col.Hex(0x9a2a34, 0.75f)); }
            }

            void Unknown()
            {
                float cx = CX;
                Crate(12, F + 2, 22, Col.Hex(0xb08a52)); Crate(36, F + 2, 16, Col.Hex(0x9a7a44)); Crate(16, F - 20, 15, Col.Hex(0xc09a5a));
                p.Rect(cx - 13, 24, 26, 26, Ak.Hazard, Ak.HazardDark, 1.3f, 2);
                p.D("M" + N(cx - 5) + " 33 q5 -6.4 10 0 q2 5 -5 8 l0 3"); p.Stroke(Ak.Ink, 2.4f); p.Circle(cx, 47, 1.5f, Ak.Ink);
                // cobweb
                p.Begin(); p.AddLines(W - 3, 4, W - 22, 4); p.AddLines(W - 3, 4, W - 3, 24); p.AddLines(W - 3, 4, W - 18, 20); p.AddArc(W - 3, 4, 9, 90, 180); p.AddArc(W - 3, 4, 15, 90, 180); p.Stroke(Wh.A(0.4f), 0.7f);
                Plant(W - 22, 0.9f, false);
            }
        }
    }

    internal static class ColX
    {
        public static Col Lerp2(this Col a, Col b) { return Col.Lerp(a, b, 0.5f); }
    }
}
