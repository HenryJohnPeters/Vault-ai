using System;

namespace Area69.Art
{
    // =====================================================================================
    //  Key art: the one picture that sells the premise in a glance. A shack on a dead
    //  wasteland at dusk; under it, cut away like an ant farm, a lit bunker full of rooms and
    //  specimens. Used by the title screen, the boot splash, the store feature graphic and the
    //  store screenshot frames, so every first impression is the same scene.
    //  Everything is built from the game's own art (surface, lift, rooms, creatures), so the
    //  marketing never promises a look the game does not have.
    // =====================================================================================

    public static partial class BrandArt
    {
        sealed class Slot { public string def; public int cells; public Slot(string d, int c) { def = d; cells = c; } }

        // what the cut-away shows, nearest the shaft first ("" = solid rock, "dig" = a freshly dug cavity)
        static readonly Slot[][] leftRows =
        {
            new[] { new Slot("contain", 2), new Slot("hydro", 2), new Slot("quarters", 2), new Slot("workshop", 2) },
            new[] { new Slot("genelab", 2), new Slot("reactor", 2), new Slot("lab", 2), new Slot("", 2) },
            new[] { new Slot("quarters", 2), new Slot("dig", 1), new Slot("", 3), new Slot("", 2) },
        };
        static readonly Slot[][] rightRows =
        {
            new[] { new Slot("command", 3), new Slot("quarters", 2), new Slot("hydro", 2) },
            new[] { new Slot("medbay", 2), new Slot("water", 2), new Slot("", 2), new Slot("", 2) },
            new[] { new Slot("dig", 1), new Slot("", 3), new Slot("", 3) },
        };

        static readonly string[] titleSpecimens = { "goblin", "barry", "gary" };

        /// <summary>
        /// The title scene. focusX = where the shack and the lift shaft stand (fraction of w); surfaceH = height of the
        /// wasteland strip in pixels; cell = height of one room row in pixels (the game uses 124 on a 720 canvas).
        /// t animates the saucer lights, clouds and the specimens' idle bob.
        /// </summary>
        public static void DrawTitleScene(Painter p, float w, float h, float focusX, float surfaceH, float cell, float t)
        {
            if (Bad(p, w, h) || !(surfaceH > 0) || !(cell > 8)) return;
            t = Ak.Safe(t, 0);
            focusX = Ak.Clamp(Ak.Safe(focusX, 0.5f), 0.1f, 0.9f);
            float fx = w * focusX;
            float cw = cell * 1.04f;                       // one cell, a touch wider than tall, as in the facility
            float top = surfaceH + cell * 0.3f;            // first row of rooms, under a skin of topsoil

            Strata(p, w, h, surfaceH);
            // rooms first, so the shaft's frame overlaps their ends cleanly
            for (int row = 0; row * cell + top < h; row++)
            {
                float y = top + row * cell;
                var lr = leftRows[Math.Min(row, leftRows.Length - 1)];
                float x = fx - cw * 0.5f;
                for (int i = 0; i < lr.Length && x > 0; i++) { float rw = lr[i].cells * cw; x -= rw; RoomCut(p, lr[i].def, x, y, rw, cell, t, row, i); }
                var rr = rightRows[Math.Min(row, rightRows.Length - 1)];
                x = fx + cw * 0.5f;
                for (int i = 0; i < rr.Length && x < w; i++) { float rw = rr[i].cells * cw; RoomCut(p, rr[i].def, x, y, rw, cell, t, row, 10 + i); x += rw; }
            }
            // the shaft, from just under the shack to the bottom of the picture
            p.Save(); p.Translate(fx - cw * 0.5f, surfaceH - 2);
            float shaftH = h - surfaceH + 2;
            for (float y = 0; y < shaftH; y += cell) { p.Save(); p.Translate(0, y); RoomArt.DrawLift(p, cw, cell, null); p.Restore(); }
            p.Rect(-3, 0, 3, shaftH, Col.Hex(0x0b0e12)); p.Rect(cw, 0, 3, shaftH, Col.Hex(0x0b0e12));
            p.Restore();
            // the wasteland on top (drawn last so the topsoil lip overlaps the shaft head)
            RoomArt.DrawSurface(p, w, surfaceH, 0.745f, t, false, focusX);
            // depth: the deeper, the darker
            for (int k = 0; k < 10; k++)
            {
                float y0 = surfaceH + (h - surfaceH) * (0.35f + k * 0.065f);
                p.Rect(0, y0, w, h - y0, Col.Hex(0x05070a, 0.07f));
            }
            Vignette(p, w, h, 0.5f);
        }

        /// <summary>Rock in bands, warm near the surface and cold and dark further down, with the odd glowing crystal.</summary>
        static void Strata(Painter p, float w, float h, float surfaceH)
        {
            Col[] bands = { Col.Hex(0x4a3a2c), Col.Hex(0x3a2e27), Col.Hex(0x2f2622), Col.Hex(0x261f1d), Col.Hex(0x1c1817) };
            float depth = h - surfaceH;
            p.Rect(0, surfaceH - 4, w, depth + 4, bands[0]);
            var r = new Rng(0x57a7au);
            for (int b = 1; b < bands.Length; b++)
            {
                float y = surfaceH + depth * (b * 0.2f) - 6;
                var pts = new System.Collections.Generic.List<float> { -10, h + 10, -10, y };
                for (float x = 0; x <= w + 60; x += 60) { pts.Add(x); pts.Add(y + r.Range(-9f, 9f)); }
                pts.Add(w + 10); pts.Add(h + 10);
                p.Begin(); p.AddBlob(0.4f, pts.ToArray()); p.Fill(bands[b]);
            }
            // pebbles and flecks
            p.Begin();
            for (int i = 0; i < (int)(w * depth / 2600f); i++) p.AddEllipse(r.Range(0f, w), surfaceH + r.Range(4f, depth), r.Range(2f, 6.5f), r.Range(1.2f, 3.4f));
            p.Fill(Col.Hex(0x120e0c, 0.4f));
            p.Begin();
            for (int i = 0; i < (int)(w * depth / 5200f); i++) p.AddCircle(r.Range(0f, w), surfaceH + r.Range(4f, depth), r.Range(0.8f, 1.6f));
            p.Fill(Col.Hex(0xd9c4a0, 0.18f));
            // somebody else's crystals, still faintly radioactive
            for (int i = 0; i < Math.Max(2, (int)(w / 420f)); i++)
            {
                float cx = r.Range(20f, w - 20f), cy = surfaceH + depth * r.Range(0.45f, 0.95f), s = r.Range(5f, 9f);
                p.Circle(cx, cy, s * 2.6f, Ak.Glow.A(0.07f));
                p.Begin();
                p.AddPoly(cx - s * 0.6f, cy + s * 0.4f, cx - s * 0.2f, cy - s * 1.6f, cx + s * 0.2f, cy + s * 0.4f);
                p.AddPoly(cx, cy + s * 0.4f, cx + s * 0.7f, cy - s * 1.1f, cx + s * 0.9f, cy + s * 0.4f);
                p.AddPoly(cx - s * 1.1f, cy + s * 0.4f, cx - s * 0.9f, cy - s * 0.7f, cx - s * 0.4f, cy + s * 0.4f);
                p.Paint(Ak.Glow.Light(0.15f), Col.Hex(0x12301a), 1.2f);
            }
        }

        /// <summary>One cut-away cell block: a lit room in a steel frame, a dug cavity, or nothing (rock shows through).</summary>
        static void RoomCut(Painter p, string def, float x, float y, float rw, float rh, float t, int row, int index)
        {
            if (string.IsNullOrEmpty(def)) return;
            Col frame = Col.Hex(0x0b0e12);
            if (def == "dig")
            {
                p.Save(); p.Translate(x, y); RoomArt.DrawCavity(p, rw, rh, (uint)(row * 31 + index * 7 + 3), null); p.Restore();
                return;
            }
            // light spilling into the rock around a working room
            for (int k = 3; k >= 1; k--) p.Rect(x - k * 5, y - k * 4, rw + k * 10, rh + k * 8, Col.Hex(0xffe6a0, 0.035f));
            p.Save(); p.Translate(x, y); RoomArt.DrawRoom(p, rw, rh, def, 2 + (row + index) % 2, null, t, "ok"); p.Restore();
            if (def == "contain")
            {
                // the residents, who would like a word
                float s = rh * 0.5f;
                for (int i = 0; i < titleSpecimens.Length; i++)
                {
                    float cx = x + rw * (0.2f + i * 0.28f) - s * 0.5f, cy = y + rh - s - rh * 0.1f + (float)Math.Sin(t * 2.2f + i * 1.7f) * 1.5f;
                    var g = CreatureArt.DefaultGenome(titleSpecimens[i]);
                    p.Save(); p.Translate(cx, cy); CreatureArt.Draw(p, s, s, g, titleSpecimens[i], t + i, i == 1 ? "happy" : "idle"); p.Restore();
                }
            }
            p.Begin(); p.AddRect(x, y, rw, rh); p.Stroke(frame, 4f);
        }

        /// <summary>Stacked translucent frames: darkest at the edge, as if lit from the centre.</summary>
        static void Vignette(Painter p, float w, float h, float strength)
        {
            const int steps = 8;
            float edge = Math.Min(w, h) * 0.22f;
            for (int k = 0; k < steps; k++)
            {
                float d = edge * (k + 1) / steps;
                Col v = Col.Hex(0x04060a, strength * 0.06f * (1f - k / (float)steps));
                p.Rect(0, 0, w, d * 0.5f, v); p.Rect(0, h - d, w, d, v);
                p.Rect(0, 0, d, h, v); p.Rect(w - d, 0, d, h, v);
            }
        }

        // ------------------------------------------------------------------ splash

        /// <summary>
        /// Hero splash, the store hero and loading key art (landscape, like the game): the shack and lift shaft
        /// stand right of centre and the logo plate sits on the left over the horizon, the same composition as the
        /// store feature graphic.
        /// </summary>
        public static void DrawSplash(Painter p, float w, float h, float t)
        {
            if (Bad(p, w, h)) return;
            float surfaceH = h * 0.42f, cell = Math.Min(h * 0.2f, w * 0.12f);
            DrawTitleScene(p, w, h, 0.72f, surfaceH, cell, t);
            p.Rect(0, 0, w, h, Col.Hex(0x06090c, 0.14f));
            float lw = Math.Min(w * 0.46f, h * 1.5f), lh = lw * 300f / 640f;
            p.Save(); p.Translate(w * 0.035f, Math.Max(h * 0.02f, surfaceH - lh * 0.5f)); DrawLogo(p, lw, lh, t); p.Restore();
        }
    }
}
