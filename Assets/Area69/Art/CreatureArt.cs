using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  Creatures. One parametric rig: the expressed gene of each of the ten slots picks a
    //  part drawer, the genome's hues / size / pattern / lookSeed tune it, and the species
    //  signature adds a flourish to any slot that still carries the species' default gene.
    //  A mutant or hybrid is therefore drawn purely from its genome.
    //
    //  Rig space: x = 0 is the body axis, y = 0 the ground, up is negative; the body is
    //  roughly 50 units wide. Ak.FitDraw measures the still pose and fits it to the box.
    // =====================================================================================

    public static partial class CreatureArt
    {
        internal const int Idle = 0, Happy = 1, Angry = 2, Sleepy = 3, Hurt = 4, Loose = 5;

        internal static int MoodId(string mood)
        {
            switch (mood)
            {
                case "happy": return Happy;
                case "angry": return Angry;
                case "sleepy": return Sleepy;
                case "hurt": return Hurt;
                case "loose": return Loose;
                default: return Idle;
            }
        }

        /// <summary>The genome a species has before anything has been done to it (codex portraits, previews).</summary>
        public static Genome DefaultGenome(string speciesId)
        {
            var sp = SpeciesData.Get(speciesId);
            var g = new Genome();
            if (sp == null) { g.hue = 130; g.hue2 = 300; g.lookSeed = 69; return g; }
            for (int i = 0; i < GeneData.Slots.Length; i++)
            {
                string id = sp.genes != null && i < sp.genes.Length ? sp.genes[i] : "";
                g.slots[GeneData.Slots[i]] = new GenePair { a = id, b = id };
            }
            g.hue = sp.hue; g.hue2 = sp.hue2; g.size = sp.size; g.lookSeed = Rng.Hash(sp.id);
            return g;
        }

        internal static void DrawImpl(Painter p, float w, float h, Genome genome, string speciesId, float t, string mood)
        {
            if (p == null) return;
            var rig = new Rig(genome, speciesId);
            float k = 0.80f + 0.20f * Ak.Clamp01((rig.size - 0.6f) / 0.8f);
            int m = MoodId(mood);
            float time = Ak.Safe(t, 0);
            Ak.FitDraw(p, w, h, q => rig.Paint(q, 0f, Idle), q => rig.Paint(q, time, m), k, 0.05f, 0.6f);
        }

        internal static void SilhouetteImpl(Painter p, float w, float h, string speciesId)
        {
            if (p == null) return;
            var rig = new Rig(null, speciesId);
            var ink = Col.Hex(0x3a4856);
            Ak.FitDraw(p, w, h, q => rig.Paint(q, 0f, Idle),
                q => rig.Paint(q.Fork(new MonoBackend(q.Backend, ink)), 0f, Idle), 0.92f, 0.06f, 0.6f);
            // The question mark of an unfiled dossier.
            float s = Math.Min(w, h);
            p.Save();
            p.Translate(w * 0.5f, h * 0.5f);
            p.Scale(s / 100f);
            var qc = Col.Hex(0xb9c7d4);
            p.D("M-9 -12 C-9 -24 9 -24 9 -12 C9 -4 0 -4 0 4");
            p.Stroke(Col.Hex(0x1b2430), 10f);
            p.Stroke(qc, 5f);
            p.Circle(0, 14, 5.4f, Col.Hex(0x1b2430));
            p.Circle(0, 14, 3f, qc);
            p.Restore();
        }

        internal static void EggImpl(Painter p, float w, float h, int hue, int hue2, float t)
        {
            if (p == null) return;
            float time = Ak.Safe(t, 0);
            Ak.FitDraw(p, w, h, q => Egg(q, hue, hue2, 0f), q => Egg(q, hue, hue2, time), 1f, 0.05f, 1f);
        }

        static void Egg(Painter p, int hue, int hue2, float t)
        {
            Col shell = Col.Hsl(hue, 0.5f, 0.7f), shade = Col.Hsl(hue + 14, 0.48f, 0.54f), line = Col.Hsl(hue + 15, 0.55f, 0.2f);
            Col spot = Col.Hsl(hue2, 0.62f, 0.52f);
            Col metal = Ak.Steel, metalD = Ak.SteelDark, mline = Col.Hex(0x2c343b);
            // incubation cradle
            p.Ellipse(0, 0, 30, 4, Col.Black.A(0.18f));
            p.Begin(); p.AddRoundPoly(3, -27, -3, 27, -3, 22, -15, -22, -15); p.Paint(metalD, mline, 2.4f);
            p.Rect(-24, -19, 48, 6, metal, mline, 2.4f, 3);
            p.Begin(); p.AddRect(-18, -11, 8, 4, 1); p.AddRect(10, -11, 8, 4, 1); p.Fill(Ak.Hazard);
            float pulse = 0.5f + 0.5f * Ak.Wave(t, 1.6f) * 0.5f;
            p.Circle(0, -9, 2.4f, Col.Hsl(hue2, 0.9f, 0.6f + 0.15f * pulse));
            // warm glow behind the egg
            p.Ellipse(0, -46, 33, 37, Col.Hsl(hue2, 0.9f, 0.7f, 0.16f + 0.06f * pulse));
            // the egg wobbles on its base
            p.Save();
            p.Translate(0, -18);
            p.Rotate(Ak.Wave(t, 0.9f) * 3.5f);
            p.Begin();
            p.MoveTo(0, -58);
            p.CubicTo(15, -58, 24, -34, 24, -20); p.CubicTo(24, -5, 13, 2, 0, 2);
            p.CubicTo(-13, 2, -24, -5, -24, -20); p.CubicTo(-24, -34, -15, -58, 0, -58);
            p.Close();
            p.Paint(shade, line, 2.8f);
            p.Begin();
            p.MoveTo(-2, -55);
            p.CubicTo(11, -55, 19, -34, 19, -22); p.CubicTo(19, -9, 9, -3, -3, -3);
            p.CubicTo(-14, -3, -21, -9, -21, -21); p.CubicTo(-21, -34, -14, -55, -2, -55);
            p.Close();
            p.Fill(shell);
            p.Begin();
            p.AddEllipse(-9, -15, 5, 4); p.AddEllipse(8, -30, 4, 5); p.AddEllipse(-12, -34, 3, 3.6f); p.AddEllipse(4, -9, 3, 2.4f); p.AddEllipse(1, -46, 2.6f, 3f);
            p.Fill(spot);
            p.Begin(); p.AddEllipseRot(-9, -40, 3, 7, 22); p.Fill(Col.White.A(0.55f));
            p.Restore();
        }

        /// <summary>Wraps a backend so that everything opaque is painted in one colour (silhouettes).</summary>
        sealed class MonoBackend : IPainterBackend
        {
            readonly IPainterBackend b; readonly Col c;
            public MonoBackend(IPainterBackend inner, Col colour) { b = inner; c = colour; }
            public void BeginPath() { b.BeginPath(); }
            public void MoveTo(float x, float y) { b.MoveTo(x, y); }
            public void LineTo(float x, float y) { b.LineTo(x, y); }
            public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y) { b.CubicTo(c1x, c1y, c2x, c2y, x, y); }
            public void ClosePath() { b.ClosePath(); }
            public void Fill(Col colour) { if (colour.a >= 0.6f) b.Fill(c); }
            public void Stroke(Col colour, float width, bool roundCaps) { if (colour.a >= 0.6f) b.Stroke(c, width, roundCaps); }
        }

        // =================================================================================

        internal sealed partial class Rig
        {
            public const float LW = 2.6f;

            public readonly Genome g;
            public readonly SpeciesDef sp;
            public readonly string sig;
            public readonly uint seed;
            public readonly float size;
            public string body, skin, eyes, mouth, arms, legs, back, head, brain, core;
            readonly bool[] isDefault = new bool[10];

            // palette
            public Col skinC, skinD, skinL, line, acc, accD, accL, belly;

            // geometry (rig space)
            float[] pts, poly;
            int shape;                       // 0 smooth blob, 1 rounded polygon
            float tension = 0.5f, corner = 6f;
            public float W, H, lift;
            public bool slug, twin;
            readonly List<float[]> faces = new List<float[]>();   // x, y, scale
            readonly List<float[]> tops = new List<float[]>();    // x, y
            float shY, shLx, shRx, hipX, chestX, chestY, chestS, backX, backY, cx, cy;
            float brainLift;                 // how far the brain feature raises the headgear

            // per-paint state
            Painter p; float t; int mood;
            float smile, blink;

            public Rig(Genome genome, string speciesId)
            {
                sp = SpeciesData.Get(speciesId);
                g = genome ?? DefaultGenome(speciesId);
                sig = sp != null && sp.sig != null ? sp.sig : "";
                seed = g.lookSeed;
                size = Ak.Clamp(Ak.Safe(g.size, 1f), 0.6f, 1.8f);
                body = Resolve(0); skin = Resolve(1); eyes = Resolve(2); mouth = Resolve(3); arms = Resolve(4);
                legs = Resolve(5); back = Resolve(6); head = Resolve(7); brain = Resolve(8); core = Resolve(9);
                BuildPalette();
                BuildBody();
            }

            string Resolve(int i)
            {
                string slot = GeneData.Slots[i];
                string id = "";
                GenePair pair;
                if (g.slots != null && g.slots.TryGetValue(slot, out pair) && pair != null) id = Game.Expressed(g, slot) ?? "";
                string dflt = sp != null && sp.genes != null && i < sp.genes.Length ? sp.genes[i] : "";
                var def = GeneData.Get(id);
                if (def == null || def.slot != slot)
                {
                    var d2 = GeneData.Get(dflt);
                    if (d2 != null && d2.slot == slot) id = dflt;
                    else { var l = GeneData.InSlot(slot); id = l.Count > 0 ? l[0].id : ""; }
                }
                isDefault[i] = sig.Length > 0 && id == dflt;
                return id;
            }

            /// <summary>True when the slot still carries the species' own gene, so its signature flourish applies.</summary>
            bool Own(string slot) { int i = Array.IndexOf(GeneData.Slots, slot); return i >= 0 && isDefault[i]; }
            bool Own(string slot, string speciesSig) { return sig == speciesSig && Own(slot); }

            Rng R(string salt) { return new Rng(Rng.Mix(seed, Rng.Hash(salt))); }

            void BuildPalette()
            {
                var r = R("palette");
                float h = g.hue, h2 = g.hue2;
                float s = 0.58f, l = 0.56f;
                switch (skin)
                {
                    case "scaly": s = 0.52f; l = 0.49f; break;
                    case "furry": s = 0.48f; l = 0.57f; break;
                    case "slimy": s = 0.70f; l = 0.60f; break;
                    case "armoured": s = 0.30f; l = 0.47f; break;
                    case "radioactive": s = 0.88f; l = 0.58f; break;
                    case "metallic": s = 0.22f; l = 0.70f; break;
                    case "camo": s = 0.38f; l = 0.43f; break;
                    case "crystal": s = 0.66f; l = 0.75f; break;
                }
                float hh = ((h % 360) + 360) % 360;
                if (hh > 205 && hh < 295) l += 0.05f;        // blues and violets read dark: lift them
                l += r.Range(-0.02f, 0.02f);
                skinC = Col.Hsl(h, s, l);
                skinD = Col.Hsl(h + 14, s * 0.95f, l * 0.76f);
                skinL = Col.Hsl(h - 8, s, Math.Min(0.92f, l + 0.17f));
                line = Col.Hsl(h + 18, Math.Min(1f, s * 0.8f + 0.12f), Math.Max(0.1f, l * 0.27f));
                acc = Col.Hsl(h2, 0.68f, 0.55f);
                accD = Col.Hsl(h2 + 12, 0.62f, 0.27f);
                accL = Col.Hsl(h2, 0.75f, 0.78f);
                belly = Col.Lerp(skinL, Col.Hsl(h2, 0.55f, 0.84f), 0.45f);
            }

            // ------------------------------------------------------------------ body silhouette

            static float LegLift(string legs)
            {
                switch (legs)
                {
                    case "hoppers": return 15f;
                    case "slugfoot": return 4f;
                    case "tentaclewalk": return 9f;
                    case "spider": return 11f;
                    case "wheels": return 8f;
                    case "cyberlegs": return 15f;
                    case "hover": return 14f;
                    default: return 7f;
                }
            }

            void Profile(float w, float h, Rng r, params float[] k)
            {
                W = w; H = h;
                int n = k.Length / 2;
                var l = new List<float>(n * 4 + 2);
                l.Add(r.Range(-1.2f, 1.2f)); l.Add(-h);
                for (int i = 0; i < n; i++) { l.Add(k[i * 2] * w * (1 + r.Range(-0.05f, 0.05f))); l.Add(-h * (1 - k[i * 2 + 1])); }
                for (int i = n - 1; i >= 0; i--) { l.Add(-k[i * 2] * w * (1 + r.Range(-0.05f, 0.05f))); l.Add(-h * (1 - k[i * 2 + 1])); }
                pts = l.ToArray();
            }

            void BuildBody()
            {
                var r = R("body");
                lift = LegLift(legs);
                float faceV = 0.62f, faceS = 1f, shV = 0.42f, chestV = 0.22f;
                switch (body)
                {
                    case "pear":
                        if (Own("body", "goose"))
                        {
                            // long-necked variant: the Goose keeps its neck only while it is still a pear
                            Profile(25, 70, r, 0.36f, 0.02f, 0.42f, 0.14f, 0.30f, 0.30f, 0.34f, 0.46f, 0.80f, 0.64f, 1.0f, 0.82f, 0.66f, 1.0f);
                            faceV = 0.86f; faceS = 0.74f; shV = 0.30f; chestV = 0.16f;
                        }
                        else
                        {
                            Profile(27, 53, r, 0.34f, 0.02f, 0.52f, 0.18f, 0.66f, 0.42f, 0.96f, 0.68f, 1.0f, 0.86f, 0.64f, 1.0f);
                            faceV = 0.71f; faceS = 0.88f; shV = 0.40f; chestV = 0.2f;
                        }
                        break;
                    case "lanky":
                        Profile(16.5f, 68, r, 0.62f, 0.015f, 0.98f, 0.13f, 0.9f, 0.3f, 0.68f, 0.47f, 0.8f, 0.72f, 0.9f, 0.92f, 0.55f, 1.0f);
                        faceV = 0.81f; faceS = 0.82f; shV = 0.5f; chestV = 0.2f;
                        break;
                    case "chonk":
                        Profile(36, 57, r, 0.3f, 0.015f, 0.52f, 0.1f, 0.82f, 0.32f, 1.0f, 0.6f, 0.97f, 0.84f, 0.62f, 1.0f);
                        faceV = 0.74f; faceS = 0.95f; shV = 0.46f; chestV = 0.22f;
                        break;
                    case "orb":
                    {
                        W = 26; H = 52;
                        var l = new List<float>();
                        for (int i = 0; i < 8; i++)
                        {
                            float a = -90 + i * 45f, rr = 26f * (1 + r.Range(-0.012f, 0.012f));
                            l.Add(rr * Ak.Cos(a)); l.Add(-26 + rr * Ak.Sin(a));
                        }
                        pts = l.ToArray();
                        tension = 0.83f;      // Catmull-Rom tension that makes eight points a true circle
                        faceV = 0.58f; faceS = 1.05f; shV = 0.44f; chestV = 0.2f;
                        break;
                    }
                    case "cube":
                    {
                        shape = 1; corner = 5f;
                        float w = 24, h = 47;
                        if (Own("body", "vending")) { w = 23; h = 62; corner = 3.5f; }
                        else if (Own("body", "monitor")) { w = 28; h = 44; corner = 7f; }
                        W = w; H = h;
                        float j1 = r.Range(-1.6f, 1.6f), j2 = r.Range(-1.6f, 1.6f);
                        pts = new[] { -w + j1, -h + r.Range(-1f, 1f), w + j2, -h + r.Range(-1f, 1f), w - j2 * 0.6f + 1, 0f, -w - j1 * 0.6f - 1, 0f };
                        faceV = Own("body", "vending") ? 0.74f : 0.62f; faceS = 1f; shV = 0.42f; chestV = 0.2f;
                        break;
                    }
                    case "twin":
                        twin = true; W = 26; H = 55;
                        pts = new[] { 0f, -37, 3.5f, -47, 12.5f, -55, 22, -47, 24.5f, -31, 26, -15, 19, -1, -19, -1, -26, -15, -24.5f, -31, -22, -47, -12.5f, -55, -3.5f, -47 };
                        for (int i = 2; i < pts.Length; i++) pts[i] += r.Range(-0.8f, 0.8f);
                        shV = 0.38f; chestV = 0.2f;
                        break;
                    case "slug":
                        slug = true; W = 32; H = 47;
                        pts = new[] { -14f, -47, -3.5f, -42, 1, -30, 9, -23, 22, -18, 31, -10, 37, -3f, 27, 0, 0, 0, -18, 0, -27.5f, -5, -28.5f, -21, -26.5f, -37 };
                        for (int i = 0; i < pts.Length; i++) pts[i] += r.Range(-0.7f, 0.7f) * (pts[i | 1] > -1.5f ? 0f : 1f);
                        break;
                    default: // blob
                        Profile(25.5f, 47, r, 0.44f, 0.02f, 0.8f, 0.2f, 1.0f, 0.6f, 0.96f, 0.88f, 0.6f, 1.0f);
                        faceV = 0.63f; faceS = 1f; shV = 0.42f; chestV = 0.22f;
                        break;
                }
                for (int i = 1; i < pts.Length; i += 2) pts[i] -= lift;
                poly = shape == 1 ? (float[])pts.Clone() : Spline.Sample(pts, true, 6, tension);

                float topY = -lift - H;
                if (slug)
                {
                    faces.Add(new[] { -13.5f, -lift - 31.5f, 0.84f });
                    tops.Add(new[] { -13.5f, -lift - 47f });
                    shY = -lift - 11; shLx = -27.5f; shRx = -1;
                    hipX = 18; chestX = 12; chestY = -lift - 10; chestS = 0.78f;
                    backX = 13; backY = -lift - 19; cx = 3; cy = -lift - 15;
                }
                else if (twin)
                {
                    faces.Add(new[] { -12.5f, -lift - 41f, 0.62f });
                    faces.Add(new[] { 12.5f, -lift - 40f, 0.62f });
                    tops.Add(new[] { -12.5f, topY }); tops.Add(new[] { 12.5f, topY });
                    shY = -lift - H * shV; Shoulders();
                    hipX = 12; chestX = 0; chestY = -lift - 13; chestS = 0.95f;
                    backX = 0; backY = -lift - 28; cx = 0; cy = -lift - 26;
                }
                else
                {
                    faces.Add(new[] { r.Range(-0.8f, 0.8f), -lift - H * faceV, faceS });
                    tops.Add(new[] { pts[0], topY });
                    shY = -lift - H * shV; Shoulders();
                    hipX = Math.Max(7f, HalfAt(-lift - 3) * 0.55f);
                    chestX = 0; chestY = -lift - H * chestV; chestS = Ak.Clamp(W / 25f, 0.7f, 1.15f);
                    backX = 0; backY = -lift - H * 0.52f; cx = 0; cy = -lift - H * 0.5f;
                }
            }

            void Shoulders()
            {
                float l, rr;
                if (Spline.Span(poly, shY, out l, out rr)) { shLx = l; shRx = rr; }
                else { shLx = -W; shRx = W; }
            }

            float HalfAt(float y)
            {
                float l, rr;
                return Spline.Span(poly, y, out l, out rr) ? (rr - l) * 0.5f : W * 0.5f;
            }

            bool Inside(float x, float y) { return Spline.Inside(poly, x, y); }
            bool InsideR(float x, float y, float m) { return Inside(x - m, y) && Inside(x + m, y) && Inside(x, y - m) && Inside(x, y + m); }

            /// <summary>A random point at least m inside the body outline (falls back to the centre).</summary>
            void RandIn(Rng r, float m, out float x, out float y)
            {
                float x0 = slug ? -29 : -W, x1 = slug ? 37 : W, y1 = -lift, y0 = -lift - H;
                for (int i = 0; i < 24; i++)
                {
                    x = r.Range(x0, x1); y = r.Range(y0, y1);
                    if (InsideR(x, y, m)) return;
                }
                x = cx; y = cy;
            }

            void TraceBody()
            {
                if (skin == "furry") { TraceFur(); return; }
                if (skin == "crystal")
                {
                    if (shape == 1) p.PolyPath(true, pts);
                    else p.PolyPath(true, Spline.Sample(pts, true, 2, tension));
                    return;
                }
                TraceSmooth();
            }

            void TraceSmooth()
            {
                if (shape == 1) p.RoundPolyPath(corner, pts); else p.BlobPath(tension, pts);
            }

            void TraceFur()
            {
                // Resample the outline evenly and push every other point outwards: a fluffy zig-zag silhouette.
                int n = poly.Length / 2;
                float per = 0;
                var seg = new float[n];
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    seg[i] = (float)Math.Sqrt(Sq(poly[j * 2] - poly[i * 2]) + Sq(poly[j * 2 + 1] - poly[i * 2 + 1]));
                    per += seg[i];
                }
                int m = Math.Max(16, (int)(per / 4.6f)) & ~1;
                float step = per / m, acc2 = 0; int si = 0;
                p.Begin();
                for (int k = 0; k < m; k++)
                {
                    float target = k * step;
                    while (si < n - 1 && acc2 + seg[si] < target) { acc2 += seg[si]; si++; }
                    int j = (si + 1) % n;
                    float u = seg[si] > 1e-4f ? (target - acc2) / seg[si] : 0;
                    float x = poly[si * 2] + (poly[j * 2] - poly[si * 2]) * u, y = poly[si * 2 + 1] + (poly[j * 2 + 1] - poly[si * 2 + 1]) * u;
                    float dx = poly[j * 2] - poly[si * 2], dy = poly[j * 2 + 1] - poly[si * 2 + 1];
                    float len = Math.Max(1e-4f, (float)Math.Sqrt(dx * dx + dy * dy));
                    float nx = dy / len, ny = -dx / len;
                    if (nx * (x - cx) + ny * (y - cy) < 0) { nx = -nx; ny = -ny; }
                    float amp = (k & 1) == 0 ? 2.5f : -0.6f;
                    if (y > -lift - 2.5f) amp *= 0.25f;         // keep the underside flat so it sits on its legs
                    x += nx * amp; y += ny * amp;
                    if (k == 0) p.MoveTo(x, y); else p.LineTo(x, y);
                }
                p.Close();
            }

            static float Sq(float v) { return v * v; }

            // ------------------------------------------------------------------ paint

            public void Paint(Painter painter, float time, int moodId)
            {
                p = painter; t = time; mood = moodId;
                var rb = R("blink");
                float period = 3.6f + rb.Float() * 1.6f, phase = rb.Float() * 0.8f;
                float cyc = (t / period + phase) % 1f;
                blink = cyc > 0.955f ? 1f : 0f;
                smile = mood == Happy ? 1f : mood == Angry ? -0.85f : mood == Sleepy ? 0.15f : mood == Hurt ? -0.6f : mood == Loose ? 0.9f : 0.6f;

                bool hover = legs == "hover";
                float shadowK = hover ? 0.72f : 1f;
                float sw = (slug ? 33f : Math.Max(15f, HalfAt(-lift - 4) + 7f)) * shadowK;
                // soft contact shadow: dense under the feet, feathering out
                p.Glow(slug ? 3 : 0, 0, sw * 1.15f, 4.6f, Col.Black.A(hover ? 0.2f : 0.34f), 3, 1.1f);

                p.Save();
                // posture
                float breathe = 1f + 0.014f * Ak.Wave(t, 3.1f, 0.1f);
                float lean = 0, hop = 0, sx = 1f;
                switch (mood)
                {
                    case Happy: hop = -Math.Abs((float)Math.Sin(t * Math.PI / 0.55)) * 2.6f; break;
                    case Angry: lean = -3.5f; sx = 1.03f; p.Translate(Ak.Wave(t, 0.09f) * 0.35f, 0); break;
                    case Sleepy: lean = 3.5f; breathe = 0.965f + 0.02f * Ak.Wave(t, 4.4f); break;
                    case Hurt: lean = 6f; p.Translate(Ak.Wave(t, 0.12f) * 0.3f, 0); break;
                    case Loose: lean = -7f; hop = -Math.Abs((float)Math.Sin(t * Math.PI / 0.4)) * 3.2f; break;
                }
                if (hover) hop += Ak.Wave(t, 2.3f) * 1.4f;
                p.Translate(0, hop);
                p.Rotate(lean);
                p.Scale(sx, breathe);

                SigBehind();
                BackBehind();
                if (legs != "wheels") Legs();
                if (!slug) Arms();
                Body();
                SigBody();
                Core();
                BackFront();
                if (legs == "wheels") Legs();
                if (slug) Arms();
                brainLift = Brain();
                SigPreFace();
                for (int i = 0; i < faces.Count; i++) Mouth(i);
                for (int i = 0; i < faces.Count; i++) Eyes(i);
                SigFace();
                Head();
                SigTop();
                MoodFx();
                p.Restore();
            }

            // ------------------------------------------------------------------ body + skin

            void Body()
            {
                // two-tone: the whole shape in the shade colour, then a slightly smaller copy pushed up and
                // left in the base colour, which leaves a crescent of shadow along the bottom right
                TraceBody();
                p.Paint(skinD, line, LW);
                p.Save();
                p.Translate(cx - 1.8f, cy - 2.6f); p.Scale(0.885f); p.Translate(-cx, -cy);
                TraceSmooth();
                p.Fill(skinC);
                p.Restore();
                // top light: a third, paler tone high on the body, so the shape turns towards the light
                bool fur = skin == "furry";
                p.Save();
                float hx = cx - (slug ? 6f : W * 0.16f), hy = cy - H * 0.14f;
                p.Translate(hx, hy); p.Scale(slug ? 0.5f : 0.6f); p.Translate(-cx, -cy);
                TraceSmooth();
                p.Fill(skinL.A(fur ? 0.32f : 0.46f));
                p.Restore();

                Belly();
                Pattern();
                Skin();
                Gloss();
            }

            /// <summary>Specular highlight: wet and hard skins shine, fur barely does.</summary>
            void Gloss()
            {
                float k;
                switch (skin)
                {
                    case "slimy": case "crystal": case "metallic": k = 0.7f; break;
                    case "armoured": case "radioactive": k = 0.5f; break;
                    case "furry": return;
                    default: k = 0.38f; break;
                }
                float gx = slug ? -20f : cx - W * 0.5f, gy = slug ? -lift - 37f : -lift - H * 0.8f;
                if (!InsideR(gx, gy, 3.5f)) { gx = cx - W * 0.3f; gy = cy - H * 0.22f; }
                p.Begin(); p.AddEllipseRot(gx, gy, slug ? 3.2f : Math.Max(2.4f, W * 0.13f), slug ? 1.8f : Math.Max(1.5f, W * 0.075f), -38);
                p.AddCircle(gx + W * 0.17f, gy - H * 0.03f, Math.Max(0.9f, W * 0.035f));
                p.Fill(Col.White.A(k));
            }

            void Belly()
            {
                if (skin == "armoured" || skin == "metallic" || skin == "crystal") return;
                float bw = Math.Min(HalfAt(chestY) * 0.62f, 16f), bh = slug ? 6f : Math.Min(H * 0.24f, 13f);
                float bx = chestX, by = chestY + (slug ? 3 : 1);
                p.Begin(); p.AddEllipse(bx, by, bw, bh); p.Fill(belly.A(0.85f));
            }

            void Pattern()
            {
                int pat = ((g.pattern % 5) + 5) % 5;
                if (pat == 0) return;
                var r = R("pattern");
                Col c = accD.A(0.55f);
                Col c2 = acc.A(0.8f);
                float x, y;
                p.Begin();
                switch (pat)
                {
                    case 1: // spots
                        for (int i = 0; i < 8; i++)
                        {
                            float rad = r.Range(1.7f, 4.2f);
                            RandIn(r, rad + 2.2f, out x, out y);
                            if (NearMouth(x, y, 8)) continue;
                            p.AddEllipse(x, y, rad, rad * r.Range(0.8f, 1.1f));
                        }
                        p.Fill(c2);
                        break;
                    case 2: // tiger stripes coming in from both flanks
                    {
                        int rows = slug ? 3 : (H > 60 ? 5 : 4);
                        for (int i = 0; i < rows; i++)
                        {
                            float yy = -lift - H * (0.16f + 0.7f * (i + 0.5f) / rows) + r.Range(-1.5f, 1.5f);
                            if (slug) yy = -lift - 6 - i * 5;
                            float l1, r1, l2, r2;
                            if (!Spline.Span(poly, yy - 2.2f, out l1, out r1) || !Spline.Span(poly, yy + 2.4f, out l2, out r2)) continue;
                            float len = (r1 - l1) * r.Range(0.2f, 0.32f);
                            p.AddPoly(l1 + 1.6f, yy - 2.2f, l1 + len, yy + r.Range(-1f, 1.4f), l2 + 1.6f, yy + 2.4f);
                            p.AddPoly(r1 - 1.6f, yy - 2.2f, r1 - len, yy + r.Range(-1f, 1.4f), r2 - 1.6f, yy + 2.4f);
                        }
                        p.Fill(c);
                        break;
                    }
                    case 3: // big patches
                        for (int i = 0; i < 3; i++)
                        {
                            float rad = r.Range(5f, 8.5f);
                            RandIn(r, 5f, out x, out y);
                            var b = new float[12];
                            for (int k = 0; k < 6; k++)
                            {
                                float a = k * 60f + r.Range(-14f, 14f), rr = rad * r.Range(0.7f, 1.15f);
                                float px = x + rr * Ak.Cos(a), py = y + rr * Ak.Sin(a);
                                for (int tries = 0; tries < 6 && !InsideR(px, py, 1.8f); tries++) { px = x + (px - x) * 0.72f; py = y + (py - y) * 0.72f; }
                                b[k * 2] = px; b[k * 2 + 1] = py;
                            }
                            p.AddBlob(0.5f, b);
                        }
                        p.Fill(c2.A(0.7f));
                        break;
                    default: // freckles
                        for (int i = 0; i < 16; i++)
                        {
                            RandIn(r, 2.6f, out x, out y);
                            if (NearMouth(x, y, 6)) continue;
                            p.AddCircle(x, y, r.Range(0.7f, 1.3f));
                        }
                        p.Fill(c);
                        break;
                }
            }

            bool NearMouth(float x, float y, float rad)
            {
                for (int i = 0; i < faces.Count; i++)
                {
                    float mx = faces[i][0], my = faces[i][1] + 11 * faces[i][2];
                    if (Sq(x - mx) + Sq(y - my) < rad * rad) return true;
                }
                return false;
            }

            void Skin()
            {
                var r = R("skin");
                float x, y;
                switch (skin)
                {
                    case "scaly":
                    {
                        // rows of little U-shaped scale marks, one stroked path
                        p.Begin();
                        int rows = slug ? 3 : 5;
                        for (int row = 0; row < rows; row++)
                        {
                            float yy = slug ? -lift - 5 - row * 5.5f : -lift - H * (0.12f + 0.62f * row / (rows - 1f));
                            float l, rr;
                            if (!Spline.Span(poly, yy, out l, out rr)) continue;
                            float inset = 4.5f, stepX = 6.4f;
                            for (float xx = l + inset + (row & 1) * 3.2f; xx < rr - inset - 4; xx += stepX)
                            {
                                if (NearMouth(xx + 2, yy, 9) || NearEyes(xx + 2, yy)) continue;
                                p.MoveTo(xx, yy - 1.2f); p.CubicTo(xx + 0.4f, yy + 1.8f, xx + 3.8f, yy + 1.8f, xx + 4.2f, yy - 1.2f);
                            }
                        }
                        p.Stroke(line.A(0.5f), 1.1f);
                        Highlight(0.3f);
                        break;
                    }
                    case "furry":
                    {
                        p.Begin();
                        for (int i = 0; i < 7; i++)
                        {
                            RandIn(r, 5f, out x, out y);
                            if (NearMouth(x, y, 9) || NearEyes(x, y)) continue;
                            p.AddLines(x - 2.2f, y - 1.6f, x - 0.6f, y + 1.4f, x + 0.6f, y - 1.2f, x + 2f, y + 1.6f);
                        }
                        p.Stroke(skinD.Dark(0.2f).A(0.7f), 1.1f);
                        // chest fluff
                        p.Begin();
                        float fy = chestY - 2;
                        p.AddPoly(chestX - 6, fy - 3, chestX - 3, fy + 1, chestX - 1.5f, fy - 2, chestX, fy + 2.4f, chestX + 1.5f, fy - 2, chestX + 3, fy + 1, chestX + 6, fy - 3, chestX, fy - 5);
                        p.Fill(skinL.A(0.9f));
                        break;
                    }
                    case "slimy":
                    {
                        // drips off the lower edge, a puddle, and wet highlights
                        p.Begin();
                        int n = slug ? 3 : 4;
                        for (int i = 0; i < n; i++)
                        {
                            float yy = -lift - H * r.Range(0.12f, 0.4f);
                            if (slug) yy = -lift - r.Range(3f, 8f);
                            float l, rr;
                            if (!Spline.Span(poly, yy, out l, out rr)) continue;
                            bool left = (i & 1) == 0;
                            float xx = left ? l + 0.6f : rr - 0.6f;
                            float dl = r.Range(4.5f, 8.5f) + 1.2f * Ak.Wave(t, 1.9f, i * 0.23f);
                            p.AddDrop(xx, yy + dl, 1.9f, dl + 2f);
                        }
                        p.Paint(skinC, line, LW * 0.6f);
                        p.Begin();
                        p.AddEllipseRot(cx - W * 0.42f, cy - H * 0.2f, 2.4f, 6.5f, 24);
                        p.AddCircle(cx - W * 0.3f, cy - H * 0.36f, 1.6f);
                        p.AddEllipseRot(cx + W * 0.5f, cy + H * 0.12f, 1.4f, 3.6f, -18);
                        p.Fill(Col.White.A(0.75f));
                        break;
                    }
                    case "armoured":
                    {
                        // riveted plates: seams across the body with a lip of highlight, rivets along them
                        Col plate = skinL.A(0.55f);
                        int rows = slug ? 2 : 3;
                        p.Begin();
                        var rivets = new List<float>();
                        for (int row = 0; row < rows; row++)
                        {
                            float yy = slug ? -lift - 7 - row * 8 : -lift - H * (0.2f + 0.26f * row);
                            float l, rr;
                            if (!Spline.Span(poly, yy, out l, out rr)) continue;
                            float sag = 2.2f;
                            p.MoveTo(l + 1.5f, yy); p.CubicTo(l + (rr - l) * 0.3f, yy + sag, l + (rr - l) * 0.7f, yy + sag, rr - 1.5f, yy);
                            rivets.Add(l + 4.5f); rivets.Add(yy + 3.4f); rivets.Add(rr - 4.5f); rivets.Add(yy + 3.4f);
                            if (rr - l > 30) { rivets.Add((l + rr) * 0.5f); rivets.Add(yy + 5f); }
                        }
                        p.Stroke(line, 1.9f);
                        p.Begin();
                        for (int i = 0; i + 1 < rivets.Count; i += 2) if (!NearMouth(rivets[i], rivets[i + 1], 7)) p.AddCircle(rivets[i], rivets[i + 1], 1.25f);
                        p.Fill(plate);
                        // pauldron highlight
                        p.Begin(); p.AddEllipseRot(cx - W * 0.45f, cy - H * 0.3f, 2f, 5.5f, 28); p.Fill(Col.White.A(0.35f));
                        break;
                    }
                    case "radioactive":
                    {
                        // glowing blotches with hot centres; the halo is drawn behind in BackBehind
                        Col hot = Col.Hsl(g.hue - 20, 1f, 0.8f);
                        p.Begin();
                        var cs = new List<float>();
                        for (int i = 0; i < 5; i++)
                        {
                            float rad = r.Range(2.4f, 4.6f);
                            RandIn(r, rad + 2.5f, out x, out y);
                            if (NearMouth(x, y, 9) || NearEyes(x, y)) continue;
                            p.AddCircle(x, y, rad);
                            cs.Add(x); cs.Add(y); cs.Add(rad);
                        }
                        float pulse = 0.75f + 0.25f * Ak.Wave(t, 1.4f) * 0.5f;
                        p.Fill(hot.A(0.75f * pulse));
                        p.Begin();
                        for (int i = 0; i + 2 < cs.Count; i += 3) p.AddCircle(cs[i] - 0.4f, cs[i + 1] - 0.4f, cs[i + 2] * 0.45f);
                        p.Fill(Col.White.A(0.85f));
                        break;
                    }
                    case "metallic":
                    {
                        // chrome: a hard reflection band, a panel seam and a few bolts
                        float yy = cy - H * 0.12f, l, rr;
                        p.Begin();
                        if (Spline.Span(poly, yy, out l, out rr) && !slug)
                        {
                            float l2, r2;
                            Spline.Span(poly, yy + 7, out l2, out r2);
                            p.AddPoly(l + 3, yy, l + (rr - l) * 0.42f, yy - 6, l + (rr - l) * 0.5f, yy - 4, l2 + 3.5f, yy + 5);
                        }
                        p.AddEllipseRot(cx - W * 0.38f, cy - H * 0.3f, 2.2f, 6.5f, 26);
                        p.Fill(Col.White.A(0.6f));
                        p.Begin();
                        float sy = slug ? -lift - 9 : chestY - H * 0.1f;
                        if (Spline.Span(poly, sy, out l, out rr)) { p.MoveTo(l + 2, sy); p.LineTo(rr - 2, sy); }
                        p.Stroke(line.A(0.55f), 1.2f);
                        p.Begin();
                        if (Spline.Span(poly, sy + 3.2f, out l, out rr)) { p.AddCircle(l + 4.5f, sy + 3.2f, 1.1f); p.AddCircle(rr - 4.5f, sy + 3.2f, 1.1f); }
                        if (Spline.Span(poly, sy - 3.2f, out l, out rr)) { p.AddCircle(l + 4.5f, sy - 3.2f, 1.1f); p.AddCircle(rr - 4.5f, sy - 3.2f, 1.1f); }
                        p.Fill(line.A(0.7f));
                        break;
                    }
                    case "camo":
                    {
                        Col a1 = Col.Hsl(g.hue + 40, 0.34f, 0.3f, 0.75f), a2 = Col.Hsl(g.hue - 30, 0.4f, 0.6f, 0.75f);
                        for (int pass = 0; pass < 2; pass++)
                        {
                            p.Begin();
                            for (int i = 0; i < 4; i++)
                            {
                                float rad = r.Range(4f, 7.5f);
                                RandIn(r, 4.5f, out x, out y);
                                var b = new float[10];
                                for (int k = 0; k < 5; k++)
                                {
                                    float a = k * 72f + r.Range(-20f, 20f), rr = rad * r.Range(0.6f, 1.25f);
                                    float px = x + rr * Ak.Cos(a) * 1.3f, py = y + rr * Ak.Sin(a) * 0.8f;
                                    for (int tries = 0; tries < 6 && !InsideR(px, py, 1.8f); tries++) { px = x + (px - x) * 0.72f; py = y + (py - y) * 0.72f; }
                                    b[k * 2] = px; b[k * 2 + 1] = py;
                                }
                                p.AddBlob(0.6f, b);
                            }
                            p.Fill(pass == 0 ? a1 : a2);
                        }
                        break;
                    }
                    case "crystal":
                    {
                        // facets: light and dark triangles fanning from an off-centre point, plus glints
                        float fx = cx - W * 0.15f, fy = cy - H * 0.1f;
                        float[] o = shape == 1 ? pts : Spline.Sample(pts, true, 2, tension);
                        int n = o.Length / 2;
                        p.Begin();
                        for (int i = 0; i < n; i += 2)
                        {
                            int j = (i + 1) % n;
                            p.AddPoly(fx, fy, Ak.Lerp(fx, o[i * 2], 0.9f), Ak.Lerp(fy, o[i * 2 + 1], 0.9f), Ak.Lerp(fx, o[j * 2], 0.9f), Ak.Lerp(fy, o[j * 2 + 1], 0.9f));
                        }
                        p.Fill(Col.White.A(0.38f));
                        p.Begin();
                        for (int i = 0; i < n; i++) { p.MoveTo(fx, fy); p.LineTo(Ak.Lerp(fx, o[i * 2], 0.93f), Ak.Lerp(fy, o[i * 2 + 1], 0.93f)); }
                        p.Stroke(line.A(0.3f), 0.9f);
                        p.Begin();
                        float tw = 0.8f + 0.2f * Ak.Wave(t, 1.1f);
                        p.AddSparkle(cx + W * 0.42f, cy - H * 0.3f, 4.2f * tw);
                        p.AddSparkle(cx - W * 0.5f, cy + H * 0.16f, 2.8f);
                        p.Fill(Col.White);
                        break;
                    }
                    default:
                        Highlight(0.45f);
                        break;
                }
            }

            void Highlight(float alpha)
            {
                p.Begin();
                if (slug) p.AddEllipseRot(-21, -lift - 40, 1.8f, 4.2f, 25);
                else if (twin) { p.AddEllipseRot(-19, -lift - 47, 1.6f, 3.8f, 30); p.AddEllipseRot(6, -lift - 47, 1.6f, 3.8f, 30); }
                else
                {
                    float yy = -lift - H * 0.86f, l, rr;
                    if (!Spline.Span(poly, yy, out l, out rr)) return;
                    p.AddEllipseRot(l + (rr - l) * 0.24f, yy + 1.5f, 1.9f, 4.6f, 32);
                }
                p.Fill(Col.White.A(alpha));
            }

            bool NearEyes(float x, float y)
            {
                for (int i = 0; i < faces.Count; i++)
                {
                    float s = faces[i][2];
                    if (Math.Abs(x - faces[i][0]) < 16 * s && Math.Abs(y - faces[i][1]) < 10 * s) return true;
                }
                return false;
            }

            // ------------------------------------------------------------------ mood effects

            void MoodFx()
            {
                float tx = tops[0][0], ty = tops[0][1] - brainLift;
                switch (mood)
                {
                    case Happy:
                        p.Begin();
                        p.AddSparkle(tx + W * 0.9f + 4, ty + 6, 4f + Ak.Wave(t, 0.8f));
                        p.AddSparkle(tx - W * 0.9f - 5, ty + 16, 2.8f);
                        p.Fill(Col.Hex(0xfff3a0));
                        break;
                    case Angry:
                        // steam puffs
                        p.Begin();
                        float up = 2f * Ak.Wave(t, 0.7f);
                        p.AddCircle(tx - W * 0.7f - 4, ty + 4 - up, 2.8f); p.AddCircle(tx - W * 0.7f - 8, ty - 1 - up, 2f);
                        p.AddCircle(tx + W * 0.7f + 4, ty + 4 - up, 2.8f); p.AddCircle(tx + W * 0.7f + 8, ty - 1 - up, 2f);
                        p.Fill(Col.White.A(0.8f));
                        break;
                    case Sleepy:
                    {
                        float dz = 2f * Ak.Wave(t, 2.6f);
                        p.Begin();
                        Zed(tx + W * 0.7f + 3, ty + 2 - dz, 3.4f); Zed(tx + W * 0.7f + 9, ty - 7 - dz, 2.4f);
                        p.Stroke(Col.White.A(0.9f), 1.5f);
                        break;
                    }
                    case Hurt:
                        // a sticking plaster and a couple of stars
                        p.Begin(); p.AddRectRot(faces[0][0] + 9 * faces[0][2], faces[0][1] - 10 * faces[0][2], 9, 3.6f, -28, 1.6f);
                        p.Paint(Col.Hex(0xf3d2a8), Col.Hex(0x8a6a48), 1f);
                        p.Begin();
                        p.AddStar(tx - W * 0.6f - 2, ty + 2, 3.4f, 1.5f, 5, -90 + t * 120);
                        p.AddStar(tx + W * 0.4f + 5, ty - 4, 2.6f, 1.2f, 5, -60 - t * 120);
                        p.Fill(Col.Hex(0xffe066));
                        break;
                    case Loose:
                        // speed lines: it has somewhere to be
                        p.Begin();
                        float sx0 = (slug ? 40 : W + 8);
                        for (int i = 0; i < 3; i++) { float yy = cy - 12 + i * 11; p.MoveTo(sx0 + i * 2, yy); p.LineTo(sx0 + 10 - i * 2, yy + 1.5f); }
                        p.Stroke(Col.White.A(0.75f), 1.6f);
                        break;
                }
            }

            void Zed(float x, float y, float s) { p.AddLines(x - s, y - s, x + s, y - s, x - s, y + s, x + s, y + s); }
        }
    }
}
