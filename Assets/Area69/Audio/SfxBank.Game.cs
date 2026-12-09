using System;
using static Area69.Synth.Dsp;

namespace Area69.Synth
{
    public static partial class SfxBank
    {
        // ================================================================== GENETICS LAB

        private static void Blub(Sx c, float t, float f, float amp, float d = 0.075f)
        {
            Osc(c.B, t, d, SINE, f, f * 2.1f, amp: amp, att: 0.005f, tau: d * 0.45f, rel: 0.01f, curve: 1.5f);
        }

        // Liquid pours in, then bubbles rise faster and higher.
        private static void MutateStart(Sx c)
        {
            float[] b = c.B;
            float[] l = c.Layer();
            Noise(l, 0f, 0.62f, ref c.R, BP, 700f, 1900f, 2.5f, 1.0f, 0.06f, 0f, 0.2f, 1.3f);
            Noise(l, 0f, 0.5f, ref c.R, LP, 500f, 300f, 0.7f, 0.3f, 0.05f, 0f, 0.2f);
            Trem(l, 0f, 0.62f, 19f, 0.55f);
            c.Mix(l);
            Osc(b, 0.2f, 1.15f, SINE, 180f, 430f, amp: 0.22f, att: 0.3f, rel: 0.2f, vibHz: 9f, vib: 0.5f, curve: 1.4f);
            const int n = 13;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / (n - 1);
                float t = 0.28f + 1.0f * MathF.Pow(u, 0.72f);
                float f = 300f + 75f * i + 60f * c.R.Float();
                Blub(c, t, f, 0.45f + 0.03f * i);
            }
        }

        // Single lab bubble; the four variants are spread over nearly an octave.
        private static void Bubble(Sx c)
        {
            float[] b = c.B;
            float p = c.P * c.P * c.P;
            Osc(b, 0f, 0.09f, SINE, 380f * p, 960f * p, amp: 0.8f, att: 0.006f, tau: 0.04f, rel: 0.012f, curve: 1.6f);
            Osc(b, 0f, 0.06f, TRI, 190f * p, 480f * p, amp: 0.2f, att: 0.006f, tau: 0.03f, curve: 1.6f);
            Noise(b, 0.072f, 0.008f, ref c.R, BP, 2500f, 0f, 2f, 0.2f, 0.0003f, 0.003f, 0.003f);
        }

        // Incubator: soft pulsing hum (harmonics well above the phone-speaker roll-off) with faint bubbling.
        private static void Incubate(Sx c)
        {
            float[] b = c.B;
            Osc(b, 0f, 1.5f, SINE, 220f, amp: 0.40f, att: 0.2f, rel: 0.3f);
            Osc(b, 0f, 1.5f, SINE, 330.6f, amp: 0.18f, att: 0.25f, rel: 0.3f);
            Osc(b, 0f, 1.5f, TRI, 110.2f, amp: 0.25f, att: 0.2f, rel: 0.3f);
            Osc(b, 0f, 1.5f, SINE, 441f, amp: 0.08f, att: 0.3f, rel: 0.3f);
            Trem(b, 0f, 1.5f, 4f, 0.55f);
            for (int i = 0; i < 5; i++)
                Blub(c, 0.2f + 0.24f * i + 0.08f * c.R.Float(), 500f + 400f * c.R.Float(), 0.07f, 0.06f);
        }

        // Mutation reveal: rising whoosh -> wet splat -> slightly-wrong-but-pleased chord (D major with a #4 on top).
        private static void MutateReveal(Sx c)
        {
            float[] b = c.B;
            float p = c.V == 0 ? 1f : 1.122f;   // variant 1: a whole tone up
            // whoosh
            Noise(b, 0f, 0.47f, ref c.R, BP, 380f, 3600f, 1.6f, 0.55f, 0.40f, 0f, 0.03f, 1.5f);
            Osc(b, 0f, 0.46f, SAW, 110f, 700f, amp: 0.25f, att: 0.36f, rel: 0.02f, lp0: 400f, lp1: 3500f, lpTau: 0.3f, q: 2f,
                curve: 1.7f);
            Wob(b, 0.05f, 0.41f, 220f, 880f, 0.16f, 0.3f, 0.02f, 14f, 0.8f, 1.5f, 0.4f);
            // splat
            float ts = 0.46f;
            Noise(b, ts, 0.14f, ref c.R, LP, 2600f, 380f, 0.8f, 1.0f, 0.0005f, 0.04f, 0.02f);
            Thump(c, ts, 330f, 110f, 0.9f, 0.05f);
            Noise(b, ts + 0.03f, 0.12f, ref c.R, BP, 650f, 1800f, 4.5f, 0.9f, 0.008f, 0.04f, 0.02f, 0.7f);
            Blub(c, ts + 0.09f, 420f, 0.3f, 0.06f);
            Blub(c, ts + 0.15f, 610f, 0.22f, 0.05f);
            // chord
            float tc = 0.56f;
            float[] ch = { 62f, 69f, 74f, 78f, 81f };
            for (int i = 0; i < ch.Length; i++)
            {
                float f = Hz(ch[i]) * p;
                float t = tc + i * 0.022f;
                Fm(b, t, 0.78f, f, 2f, 1.7f, 0.16f, 0.26f, 0.002f, 0.30f, 0.12f);
                Osc(b, t, 0.7f, SQR, f, amp: 0.07f, att: 0.03f, rel: 0.3f, pw: 0.3f, pwmHz: 3f, pwm: 0.15f, lp0: 2400f,
                    vibHz: 5.5f, vib: 0.12f);
            }
            Fm(b, tc + 0.16f, 0.6f, Hz(92f) * p, 3.5f, 1.0f, 0.08f, 0.20f, 0.001f, 0.2f, 0.1f);   // the #4 glint
            Fm(b, tc + 0.30f, 0.5f, Hz(93f) * p, 3.5f, 0.8f, 0.08f, 0.13f, 0.001f, 0.18f, 0.1f);   // ... resolving up to the 5th
            Noise(b, tc, 0.5f, ref c.R, BP, 5200f, 6800f, 2f, 0.10f, 0.02f, 0.16f, 0.1f);          // sparkle
            Verb(b, 0.22f, 0.75f, 0.76f);
        }

        // "A significant event": rumble and swell, a boom, then the hook's first notes in bells cascading into a
        // shimmering Dmaj9 with slow tremolo sparkle.
        private static void RareReveal(Sx c)
        {
            float[] b = c.B;
            // swell 0 .. 0.7
            Noise(b, 0f, 0.72f, ref c.R, BP, 250f, 4200f, 1.4f, 0.5f, 0.62f, 0f, 0.03f, 1.8f);
            Osc(b, 0f, 0.72f, SAW, 110f, 220f, amp: 0.30f, att: 0.55f, rel: 0.03f, lp0: 300f, lp1: 2600f, lpTau: 0.5f,
                q: 1.6f, det: 12f, curve: 2f);
            for (int i = 0; i < 9; i++)
            {
                float t = 0.72f * MathF.Pow(i / 9f, 0.6f);
                float a = 0.2f + 0.05f * i;
                Osc(b, t, 0.16f, TRI, 500f, 340f, amp: 0.62f * a, att: 0.0008f, tau: 0.036f, glide: 0.048f, curve: 0.6f);
                Osc(b, t, 0.12f, SINE, 250f, 170f, amp: 0.34f * a, att: 0.0008f, tau: 0.04f, glide: 0.048f, curve: 0.6f);
            }
            Noise(b, 0.3f, 0.42f, ref c.R, BP, 5200f, 6000f, 0.8f, 0.25f, 0.38f, 0f, 0.03f);
            // impact
            float ti = 0.72f;
            Thump(c, ti, 300f, 75f, 1f, 0.11f);
            Noise(b, ti, 0.4f, ref c.R, LP, 3000f, 300f, 0.7f, 0.8f, 0.0005f, 0.09f, 0.05f);
            Noise(b, ti, 1.2f, ref c.R, BP, 5500f, 3800f, 0.6f, 0.22f, 0.002f, 0.35f, 0.2f);
            Noise(b, ti + 0.02f, 0.12f, ref c.R, BP, 700f, 1900f, 4f, 0.6f, 0.008f, 0.04f, 0.02f, 0.7f);
            // hook quote (D F# A) then cascade up Dmaj9
            float[] seq = { 74f, 78f, 81f, 86f, 88f, 90f, 93f, 97f, 98f };
            float[] tms = { 0.76f, 0.86f, 0.96f, 1.10f, 1.18f, 1.26f, 1.34f, 1.42f, 1.50f };
            for (int i = 0; i < seq.Length; i++)
            {
                float f = Hz(seq[i]);
                float a = i < 4 ? 0.36f : 0.22f;
                Fm(b, tms[i], 0.9f, f, 3.5f, 1.5f, 0.12f, a, 0.0015f, 0.32f, 0.2f);
                if (i < 5) Fm(b, tms[i], 0.4f, f * 2f, 2f, 0.6f, 0.05f, a * 0.25f, 0.001f, 0.12f, 0.1f);
            }
            // glowing pad chord with slow shimmer
            float[] l = c.Layer();
            float[] ch = { 50f, 62f, 66f, 69f, 73f, 76f };
            for (int i = 0; i < ch.Length; i++)
                Osc(l, 0.78f, 1.45f, SAW, Hz(ch[i]), amp: 0.11f, att: 0.25f, rel: 0.7f, det: (i & 1) == 0 ? 11f : 0f);
            Svf(l, 0.78f, 1.47f, LP, 800f, 2600f, 0.7f);    // one filter for the whole chord
            Noise(l, 1.0f, 1.2f, ref c.R, BP, 6000f, 7500f, 2.5f, 0.05f, 0.3f, 0f, 0.6f);
            Trem(l, 0.78f, 1.45f, 7.5f, 0.35f);
            c.Mix(l);
            Verb(b, 0.30f, 0.95f, 0.82f, 0.3f);
        }

        private static void Hatch(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            float[] ct = { 0f, 0.045f, 0.10f };
            for (int i = 0; i < 3; i++)
            {
                Noise(b, ct[i], 0.015f, ref c.R, HP, 2000f, 0f, 0.8f, 0.7f, 0.0003f, 0.004f, 0.004f);
                Noise(b, ct[i], 0.04f, ref c.R, BP, 1300f + 300f * i, 0f, 2.5f, 0.5f, 0.0005f, 0.012f, 0.01f);
            }
            Noise(b, 0.1f, 0.09f, ref c.R, BP, 1600f, 900f, 1.2f, 0.4f, 0.005f, 0.03f, 0.02f);
            Osc(b, 0.22f, 0.09f, SINE, 1150f * p, 1900f * p, amp: 0.6f, att: 0.008f, tau: 0.05f, rel: 0.02f, curve: 0.6f);
            Osc(b, 0.22f, 0.09f, TRI, 575f * p, 950f * p, amp: 0.15f, att: 0.008f, tau: 0.04f, curve: 0.6f);
            Osc(b, 0.34f, 0.13f, SINE, 1300f * p, 2200f * p, amp: 0.7f, att: 0.008f, tau: 0.07f, rel: 0.03f, curve: 0.5f,
                vibHz: 28f, vib: 0.6f, vibDelay: 0.05f);
            Osc(b, 0.34f, 0.13f, TRI, 650f * p, 1100f * p, amp: 0.18f, att: 0.008f, tau: 0.06f, curve: 0.5f);
        }

        private static void StabiliseHit(Sx c)
        {
            float[] b = c.B;
            float p = c.V == 0 ? 1f : c.V == 1 ? 1.1225f : 1.2599f;   // 0, +2, +4 semitones: streaks climb
            Fm(b, 0f, 0.2f, 880f * p, 2f, 1.5f, 0.05f, 0.6f, 0.001f, 0.06f);
            Osc(b, 0f, 0.15f, SINE, 1760f * p, amp: 0.2f, att: 0.001f, tau: 0.04f);
            Osc(b, 0f, 0.05f, SINE, 440f * p, 520f * p, amp: 0.3f, att: 0.001f, tau: 0.02f);
            Noise(b, 0f, 0.008f, ref c.R, BP, 3500f, 0f, 2f, 0.25f, 0.0003f, 0.002f, 0.002f);
        }

        private static void StabiliseMiss(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Osc(b, 0f, 0.22f, SQR, 277f * p, 220f * p, amp: 0.6f, att: 0.002f, tau: 0.07f, pw: 0.4f, lp0: 1400f, q: 1.4f);
            Osc(b, 0f, 0.22f, SINE, 349f * p, 294f * p, amp: 0.35f, att: 0.002f, tau: 0.07f);
            Osc(b, 0f, 0.1f, SINE, 555f * p, 440f * p, amp: 0.2f, att: 0.002f, tau: 0.03f);
            Noise(b, 0f, 0.05f, ref c.R, LP, 900f, 0f, 0.7f, 0.4f, 0.0005f, 0.015f, 0.01f);
        }

        // Net whoosh, latch "clink", three-note all-clear.
        private static void CaptureOk(Sx c)
        {
            float[] b = c.B;
            Noise(b, 0f, 0.2f, ref c.R, BP, 600f, 3200f, 1.8f, 0.6f, 0.12f, 0.03f, 0.03f, 1.3f);
            Fm(b, 0.2f, 0.12f, 1100f, 2.76f, 2.2f, 0.03f, 0.5f, 0.001f, 0.04f);
            Noise(b, 0.2f, 0.012f, ref c.R, BP, 3200f, 0f, 1.5f, 0.4f, 0.0003f, 0.004f, 0.003f);
            Thump(c, 0.2f, 280f, 160f, 0.5f, 0.02f);
            float[] notes = { 76f, 79f, 84f };
            for (int i = 0; i < 3; i++) c.Note(I.Glock, 0.32f + i * 0.085f, 0.15f, notes[i], 0.8f);
            c.Note(I.SoftSine, 0.49f, 0.2f, 60f, 0.6f);
        }

        // Whoosh, then it slips away with a descending spring "boioioing".
        private static void CaptureFail(Sx c)
        {
            float[] b = c.B;
            Noise(b, 0f, 0.2f, ref c.R, BP, 600f, 3200f, 1.8f, 0.6f, 0.12f, 0.03f, 0.03f, 1.3f);
            Osc(b, 0.2f, 0.42f, SINE, 620f, 170f, amp: 0.7f, att: 0.003f, tau: 0.2f, rel: 0.05f, vibHz: 17f, vib: 2.2f,
                curve: 0.8f);
            Osc(b, 0.2f, 0.42f, TRI, 1240f, 340f, amp: 0.12f, att: 0.003f, tau: 0.12f, vibHz: 17f, vib: 2.2f, curve: 0.8f);
            Osc(b, 0.2f, 0.05f, SINE, 300f, 200f, amp: 0.4f, att: 0.001f, tau: 0.015f);
        }

        // Containment breach: two rude klaxon honks with glass smashing over the top.
        private static void Breach(Sx c)
        {
            float[] b = c.B;
            float[] l = c.Layer();
            for (int i = 0; i < 2; i++)
            {
                float t = i * 0.5f;
                Osc(l, t, 0.42f, SAW, 290f, 415f, amp: 0.6f, att: 0.03f, rel: 0.06f, lp0: 1900f, q: 1.4f, glide: 0.3f, det: 14f);
                Osc(l, t, 0.42f, SQR, 145f, 207f, amp: 0.3f, att: 0.03f, rel: 0.06f, pw: 0.35f, lp0: 1100f, glide: 0.3f);
            }
            Trem(l, 0f, 1f, 31f, 0.35f);
            c.Mix(l);
            float tg = 0.36f;
            Noise(b, tg, 0.5f, ref c.R, HP, 2600f, 0f, 0.8f, 0.75f, 0.0005f, 0.11f, 0.05f);
            Noise(b, tg, 0.1f, ref c.R, BP, 1400f, 0f, 1f, 0.6f, 0.0005f, 0.03f, 0.02f);
            for (int i = 0; i < 11; i++)
            {
                float t = tg + 0.03f + 0.85f * MathF.Pow(c.R.Float(), 1.5f);
                float f = 1900f + 3200f * c.R.Float();
                Fm(b, t, 0.16f, f, 2.31f, 1.2f, 0.02f, 0.18f + 0.15f * c.R.Float(), 0.0005f, 0.03f + 0.03f * c.R.Float(), 0.02f);
            }
            Echo(b, 0.07f, 0.25f, 0.12f, 0.5f);
        }

        // ================================================================== EXPEDITIONS

        /// <summary>Clattery combustion engine between two pitches (into the given buffer).</summary>
        private static void Motor(float[] l, ref Rng r, float t, float d, float f0, float f1, float amp, float curve = 1f)
        {
            Osc(l, t, d, SAW, f0, f1, amp: 0.55f * amp, att: 0.02f, rel: 0.05f, lp0: 1300f, lp1: 2200f, lpTau: d, q: 1.3f,
                curve: curve, drive: 0.3f);
            Osc(l, t, d, SQR, f0 * 0.5f, f1 * 0.5f, amp: 0.12f * amp, att: 0.02f, rel: 0.05f, pw: 0.3f, lp0: 700f, curve: curve);
            Osc(l, t, d, SQR, f0 * 2f, f1 * 2f, amp: 0.24f * amp, att: 0.02f, rel: 0.05f, pw: 0.3f, lp0: 1800f, curve: curve);
            Osc(l, t, d, SQR, f0 * 3.03f, f1 * 3.03f, amp: 0.16f * amp, att: 0.02f, rel: 0.05f, pw: 0.2f, lp0: 2600f,
                curve: curve);
            Noise(l, t, d, ref r, BP, 1200f, 1800f, 1f, 0.14f * amp, 0.03f, 0f, 0.05f);
        }

        // Starter motor churns, engine catches, truck pulls away into the distance.
        private static void ExpeditionSend(Sx c)
        {
            float[] b = c.B;
            float[] l = c.Layer();
            Motor(l, ref c.R, 0f, 0.4f, 85f, 92f, 0.8f);
            Svf(l, 0f, 0.42f, HP, 170f, 170f, 0.7f);
            Trem(l, 0f, 0.4f, 13f, 0.85f);
            c.Mix(l);
            l = c.Layer();
            Motor(l, ref c.R, 0.38f, 0.3f, 70f, 150f, 1f, 0.6f);
            Motor(l, ref c.R, 0.66f, 0.89f, 120f, 210f, 1f, 0.7f);
            Trem(l, 0.38f, 1.17f, 27f, 0.45f, 44f);
            // drive away: fade and darken
            int s0 = (int)(0.8f * SR), s1 = l.Length;
            for (int i = s0; i < s1; i++)
            {
                float u = (float)(i - s0) / (s1 - s0);
                l[i] *= (1f - u) * (1f - u);
            }
            Svf(l, 0.8f, 0.75f, LP, 3000f, 500f, 0.7f);
            Svf(l, 0.36f, 1.19f, HP, 170f, 170f, 0.7f);   // thin the sub: it is only mud on a phone
            c.Mix(l);
            Noise(b, 0.36f, 0.05f, ref c.R, LP, 1500f, 0f, 0.7f, 0.5f, 0.001f, 0.015f, 0.01f);
        }

        // Two cheerful toots on a two-tone horn, squealing brakes, handbrake clunk and a tired hiss.
        private static void ExpeditionReturn(Sx c)
        {
            float[] b = c.B;
            float[] l = c.Layer();
            float[] ht = { 0f, 0.21f };
            float[] hd = { 0.14f, 0.26f };
            for (int i = 0; i < 2; i++)
            {
                Osc(l, ht[i], hd[i], SQR, 370f, amp: 0.5f, att: 0.008f, rel: 0.03f, pw: 0.32f);
                Osc(l, ht[i], hd[i], SQR, 466.2f, amp: 0.45f, att: 0.008f, rel: 0.03f, pw: 0.32f);
            }
            Svf(l, 0f, 0.5f, BP, 1050f, 1050f, 1.6f);
            c.Mix(l, 2.2f);
            Osc(b, 0.52f, 0.45f, SINE, 2150f, 1650f, amp: 0.22f, att: 0.05f, rel: 0.2f, vibHz: 31f, vib: 0.35f, curve: 1.5f);
            Osc(b, 0.52f, 0.45f, TRI, 1433f, 1100f, amp: 0.10f, att: 0.05f, rel: 0.2f, vibHz: 31f, vib: 0.35f, curve: 1.5f);
            Noise(b, 0.5f, 0.45f, ref c.R, BP, 900f, 500f, 1f, 0.25f, 0.05f, 0f, 0.2f);
            Thump(c, 0.97f, 260f, 110f, 0.8f, 0.035f);
            Noise(b, 0.97f, 0.05f, ref c.R, LP, 1200f, 0f, 0.7f, 0.5f, 0.0005f, 0.015f, 0.01f);
            Noise(b, 1.02f, 0.26f, ref c.R, HP, 3200f, 0f, 0.7f, 0.22f, 0.02f, 0.07f, 0.05f);
        }

        private static void Radio(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            float[] l = c.Layer();
            Noise(l, 0f, 0.46f, ref c.R, BP, 1900f * p, 1500f * p, 0.8f, 0.8f, 0.004f, 0f, 0.03f);
            // crackle: random amplitude steps
            int pos = 0;
            while (pos < l.Length)
            {
                int run = 80 + c.R.Int(900);
                float g = 0.25f + 0.75f * c.R.Float();
                if (c.R.Float() < 0.15f) g = 0.05f;
                int end = Math.Min(l.Length, pos + run);
                for (int i = pos; i < end; i++) l[i] *= g;
                pos = end;
            }
            c.Mix(l);
            Osc(b, 0.03f, 0.2f, SINE, 900f * p, 2500f * p, amp: 0.25f, att: 0.01f, rel: 0.02f, curve: 0.5f);
            Osc(b, 0.23f, 0.18f, SINE, 2500f * p, 1250f * p, amp: 0.20f, att: 0.01f, rel: 0.04f, curve: 2f, vibHz: 40f, vib: 0.5f);
            Noise(b, 0.46f, 0.02f, ref c.R, BP, 2600f, 0f, 1.5f, 0.6f, 0.0003f, 0.005f, 0.004f);
        }

        // Crate lid creaks open, pops, and something inside twinkles.
        private static void Loot(Sx c)
        {
            float[] b = c.B;
            float[] l = c.Layer();
            Osc(l, 0f, 0.36f, SAW, 150f, 290f, amp: 0.8f, att: 0.03f, rel: 0.04f, vibHz: 23f, vib: 1.6f, curve: 0.7f);
            Svf(l, 0f, 0.36f, BP, 800f, 1700f, 5f);
            Trem(l, 0f, 0.36f, 37f, 0.6f);
            c.Mix(l, 1.6f);
            Thump(c, 0.36f, 320f, 150f, 0.8f, 0.03f);
            Noise(b, 0.36f, 0.05f, ref c.R, LP, 1800f, 500f, 0.7f, 0.6f, 0.0005f, 0.015f, 0.01f);
            float[] notes = { 86f, 90f, 93f, 88f, 98f, 95f };
            for (int i = 0; i < notes.Length; i++)
                c.Note(I.Glock, 0.42f + i * 0.055f, 0.1f, notes[i], 0.55f + 0.05f * (i % 3));
            Noise(b, 0.42f, 0.4f, ref c.R, BP, 6200f, 7400f, 3f, 0.07f, 0.03f, 0.15f, 0.1f);
            Verb(b, 0.15f, 0.6f, 0.7f);
        }

        // ================================================================== COMBAT

        private static void Thwack(Sx c, float t, float p, float amp)
        {
            float[] b = c.B;
            Noise(b, t, 0.09f, ref c.R, LP, 3400f, 600f, 0.8f, 0.9f * amp, 0.0004f, 0.022f, 0.01f);
            Thump(c, t, 400f * p, 150f * p, 0.85f * amp, 0.036f);
            Noise(b, t, 0.035f, ref c.R, BP, 1500f * p, 0f, 1.2f, 0.65f * amp, 0.0004f, 0.009f, 0.005f);
            Noise(b, t, 0.05f, ref c.R, BP, 3200f * p, 2100f * p, 0.8f, 1.5f * amp, 0.0003f, 0.012f, 0.008f);
        }

        // The bread-and-butter melee hit: fast, dry, punchy "thwack" with body in the 200-1500 Hz band.
        private static void Hit(Sx c)
        {
            Thwack(c, 0f, c.P, 1f);
            Drive(c.B, 1.6f);
        }

        // Critical: bigger thwack, a metallic zing and a two-note "ta-daa" sting.
        private static void Crit(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Thwack(c, 0f, 0.85f * p, 1.2f);
            Drive(b, 1.8f);
            Osc(b, 0.01f, 0.22f, SAW, 1900f * p, 620f * p, amp: 0.25f, att: 0.002f, tau: 0.07f, lp0: 4200f, curve: 0.6f);
            Fm(b, 0.01f, 0.4f, 1244.5f * p, 2.76f, 2.5f, 0.1f, 0.3f, 0.001f, 0.14f, 0.05f);
            Fm(b, 0.10f, 0.14f, 1174.7f, 2f, 1.3f, 0.04f, 0.3f, 0.001f, 0.05f);
            Fm(b, 0.19f, 0.34f, 1568f, 2f, 1.5f, 0.08f, 0.4f, 0.001f, 0.12f);
            Echo(b, 0.08f, 0.25f, 0.18f);
        }

        private static void Miss(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.22f, ref c.R, BP, 1100f * p, 3400f * p, 2.2f, 0.9f, 0.07f, 0.05f, 0.05f, 0.8f);
            Noise(b, 0f, 0.2f, ref c.R, HP, 4000f, 0f, 0.7f, 0.10f, 0.08f, 0.05f, 0.05f);
            Osc(b, 0.08f, 0.14f, SINE, 720f * p, 400f * p, amp: 0.14f, att: 0.02f, tau: 0.05f);
        }

        private static void Shot(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.1f, ref c.R, LP, 6000f, 800f, 0.8f, 1f, 0.0003f, 0.026f, 0.01f);
            Osc(b, 0f, 0.12f, SQR, 900f * p, 210f * p, amp: 0.5f, att: 0.0005f, tau: 0.035f, lp0: 3000f, glide: 0.05f, curve: 0.5f);
            Thump(c, 0f, 460f * p, 200f, 0.3f, 0.026f);
            Noise(b, 0.02f, 0.24f, ref c.R, BP, 1500f * p, 900f, 0.9f, 0.35f, 0.002f, 0.07f, 0.03f);
            Drive(b, 1.5f);
        }

        private static void Laser(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Osc(b, 0f, 0.28f, SQR, 2400f * p, 300f * p, amp: 0.5f, att: 0.001f, tau: 0.09f, pw: 0.25f, lp0: 5000f, curve: 0.5f);
            Osc(b, 0f, 0.28f, SINE, 1200f * p, 150f * p, amp: 0.4f, att: 0.001f, tau: 0.1f, curve: 0.5f);
            Ring(b, 0f, 0.28f, 90f, 30f, 0.35f);
            Noise(b, 0f, 0.02f, ref c.R, HP, 3000f, 0f, 0.7f, 0.25f, 0.0003f, 0.006f, 0.004f);
        }

        // Electric arc: buzzing mains tone chopped by random crackle.
        private static void Zap(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            float[] l = c.Layer();
            Osc(l, 0f, 0.3f, SAW, 220f * p, 185f * p, amp: 0.5f, att: 0.001f, tau: 0.2f, lp0: 3500f, q: 1.5f, drive: 0.5f);
            Noise(l, 0f, 0.3f, ref c.R, BP, 3200f * p, 2200f, 3f, 1.4f, 0.001f, 0.15f, 0.03f);
            Osc(l, 0f, 0.3f, SQR, 1650f * p, 700f * p, amp: 0.2f, att: 0.001f, tau: 0.1f, pw: 0.2f, vibHz: 55f, vib: 3f);
            int pos = 0;
            while (pos < l.Length)
            {
                int run = 40 + c.R.Int(420);
                float g = c.R.Float() < 0.35f ? 0.08f : 0.5f + 0.5f * c.R.Float();
                int end = Math.Min(l.Length, pos + run);
                for (int i = pos; i < end; i++) l[i] *= g;
                pos = end;
            }
            c.Mix(l);
            Noise(b, 0f, 0.012f, ref c.R, HP, 2500f, 0f, 0.7f, 0.6f, 0.0003f, 0.004f, 0.003f);
        }

        // Explosion with mid-range body (so it still goes "boom" on a phone) and falling debris.
        private static void Boom(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.8f, ref c.R, LP, 3200f * p, 320f, 0.8f, 1f, 0.0005f, 0.2f, 0.1f);
            Thump(c, 0f, 280f * p, 70f, 1f, 0.14f);
            Noise(b, 0f, 0.3f, ref c.R, BP, 850f * p, 320f, 1f, 0.9f, 0.0005f, 0.08f, 0.03f);
            Drive(b, 1.7f);
            for (int i = 0; i < 9; i++)
            {
                float t = 0.15f + 0.6f * c.R.Float();
                Noise(b, t, 0.03f, ref c.R, BP, 800f + 2200f * c.R.Float(), 0f, 2f, 0.18f * (1f - (t - 0.15f)), 0.0005f, 0.008f,
                    0.005f);
            }
            Verb(b, 0.18f, 0.9f, 0.74f, 0.5f);
        }

        // Cartoon creature shriek: rises, wobbles, falls.
        private static void Scream(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            float[] l = c.Layer();
            Osc(l, 0f, 0.2f, SAW, 620f * p, 1350f * p, amp: 0.7f, att: 0.015f, rel: 0.01f, curve: 0.6f, vibHz: 13f, vib: 0.5f);
            Osc(l, 0.19f, 0.4f, SAW, 1350f * p, 800f * p, amp: 0.7f, att: 0.01f, rel: 0.15f, curve: 1.8f, vibHz: 15f, vib: 1.1f);
            Osc(l, 0f, 0.59f, SQR, 930f * p, 1200f * p, amp: 0.2f, att: 0.02f, rel: 0.15f, pw: 0.3f, vibHz: 14f, vib: 0.9f);
            Noise(l, 0f, 0.59f, ref c.R, BP, 2200f, 2600f, 1f, 0.25f, 0.03f, 0f, 0.2f);
            Svf(l, 0f, 0.6f, BP, 1500f * p, 2300f * p, 1.4f);
            c.Mix(l, 1.4f);
            Drive(b, 1.4f);
        }

        // Clown-car horn.
        private static void Honk(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            float[] l = c.Layer();
            Osc(l, 0f, 0.3f, SQR, 233.1f * p, 220f * p, amp: 0.6f, att: 0.012f, rel: 0.05f, pw: 0.3f, glide: 0.3f, curve: 3f);
            Osc(l, 0f, 0.3f, SQR, 311.1f * p, 293.7f * p, amp: 0.5f, att: 0.012f, rel: 0.05f, pw: 0.3f, glide: 0.3f, curve: 3f);
            Osc(l, 0f, 0.3f, SAW, 466.2f * p, 440f * p, amp: 0.2f, att: 0.012f, rel: 0.05f, glide: 0.3f, curve: 3f);
            Svf(l, 0f, 0.3f, BP, 950f, 900f, 1.8f);
            c.Mix(l, 2.4f);
        }

        // "ah... ah... CHOO"
        private static void Sneeze(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            float[] l = c.Layer();
            Osc(l, 0f, 0.2f, SAW, 260f * p, 420f * p, amp: 0.5f, att: 0.08f, rel: 0.03f, curve: 1.5f);
            Svf(l, 0f, 0.2f, BP, 850f, 1250f, 3f);
            c.Mix(l, 1.4f);
            Noise(b, 0f, 0.2f, ref c.R, BP, 900f, 2600f, 1.5f, 0.3f, 0.14f, 0f, 0.02f, 1.5f);
            float t = 0.25f;
            Noise(b, t, 0.28f, ref c.R, BP, 3200f, 1300f, 1.2f, 1f, 0.003f, 0.075f, 0.05f, 0.6f);
            l = c.Layer();
            Osc(l, t, 0.26f, SAW, 540f * p, 210f * p, amp: 0.8f, att: 0.004f, tau: 0.09f, rel: 0.05f, curve: 0.6f);
            Svf(l, t, 0.26f, BP, 1500f, 600f, 2.5f);
            c.Mix(l, 1.4f);
        }

        private static void Squelch(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.13f, ref c.R, BP, 480f * p, 2100f * p, 5f, 1.3f, 0.008f, 0.045f, 0.02f, 0.7f);
            Osc(b, 0f, 0.12f, SINE, 270f * p, 130f * p, amp: 0.5f, att: 0.002f, tau: 0.04f, vibHz: 41f, vib: 1.6f);
            Noise(b, 0.085f, 0.14f, ref c.R, BP, 1500f * p, 420f * p, 4.5f, 0.9f, 0.006f, 0.04f, 0.03f, 0.8f);
            Blub(c, 0.1f, 300f * p, 0.3f, 0.07f);
        }

        // Giant foot comes down.
        private static void Stamp(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Thump(c, 0f, 260f * p, 92f, 1f, 0.075f);
            Noise(b, 0f, 0.14f, ref c.R, LP, 1400f, 400f, 0.8f, 0.9f, 0.0005f, 0.05f, 0.02f);
            Noise(b, 0f, 0.04f, ref c.R, BP, 1800f, 0f, 1f, 0.5f, 0.0004f, 0.01f, 0.005f);
            Drive(b, 1.6f);
            Hp1(b, 150f);
            for (int i = 0; i < 6; i++)
            {
                float t = 0.1f + 0.22f * c.R.Float();
                Noise(b, t, 0.02f, ref c.R, BP, 900f + 1800f * c.R.Float(), 0f, 2f, 0.18f, 0.0005f, 0.006f, 0.004f);
            }
        }

        private static void Clank(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Fm(b, 0f, 0.3f, 520f * p, 2.76f, 3.5f, 0.08f, 0.6f, 0.0008f, 0.10f, 0.03f);
            Fm(b, 0f, 0.2f, 1310f * p, 1.41f, 2.0f, 0.05f, 0.35f, 0.0008f, 0.06f, 0.03f);
            Osc(b, 0f, 0.08f, SINE, 210f * p, 140f, amp: 0.5f, att: 0.0008f, tau: 0.02f);
            Noise(b, 0f, 0.012f, ref c.R, BP, 3000f, 0f, 1.2f, 0.5f, 0.0003f, 0.004f, 0.003f);
        }

        private static void Beep(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Osc(b, 0f, 0.10f, SQR, 1318.5f * p, amp: 0.5f, att: 0.002f, rel: 0.012f, pw: 0.5f, lp0: 4000f);
            Osc(b, 0f, 0.10f, SINE, 659.3f * p, amp: 0.3f, att: 0.002f, rel: 0.012f);
            Osc(b, 0.1f, 0.05f, SQR, 1760f * p, amp: 0.3f, att: 0.002f, rel: 0.02f, pw: 0.5f, lp0: 4000f);
        }

        private static void Whoosh(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.22f, ref c.R, BP, 450f * p, 2900f * p, 1.8f, 0.9f, 0.16f, 0f, 0.02f, 1.3f);
            Noise(b, 0.2f, 0.2f, ref c.R, BP, 2900f * p, 700f * p, 1.8f, 0.9f, 0.02f, 0.07f, 0.08f, 0.8f);
            Osc(b, 0.05f, 0.33f, SINE, 180f * p, 320f * p, amp: 0.12f, att: 0.12f, rel: 0.15f);
        }

        private static void Pop(Sx c)
        {
            float[] b = c.B;
            float p = c.P * c.P;
            Osc(b, 0f, 0.07f, SINE, 950f * p, 300f * p, amp: 0.9f, att: 0.0008f, tau: 0.018f, glide: 0.03f, curve: 0.5f);
            Osc(b, 0f, 0.03f, TRI, 1900f * p, 600f * p, amp: 0.2f, att: 0.0005f, tau: 0.008f);
            Noise(b, 0f, 0.008f, ref c.R, BP, 1600f, 0f, 1.2f, 0.4f, 0.0003f, 0.003f, 0.002f);
        }

        private static void Gulp(Sx c)
        {
            float[] b = c.B;
            float p = c.P * 1.35f;
            float[] l = c.Layer();
            Osc(l, 0f, 0.11f, SINE, 310f * p, 170f * p, amp: 0.8f, att: 0.01f, rel: 0.02f, curve: 0.7f);
            Osc(l, 0f, 0.11f, SAW, 310f * p, 170f * p, amp: 0.2f, att: 0.01f, rel: 0.02f, curve: 0.7f, lp0: 1200f);
            Osc(l, 0.13f, 0.14f, SINE, 190f * p, 540f * p, amp: 0.9f, att: 0.008f, tau: 0.07f, rel: 0.02f, curve: 1.8f);
            Osc(l, 0.13f, 0.14f, SAW, 190f * p, 540f * p, amp: 0.2f, att: 0.008f, tau: 0.06f, curve: 1.8f, lp0: 1500f);
            c.Mix(l);
            Noise(b, 0.12f, 0.02f, ref c.R, LP, 1100f, 0f, 0.7f, 0.25f, 0.002f, 0.006f, 0.005f);
        }

        // Psychic attack: eerie beating tones, ring-mod sweep.
        private static void Psi(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Wob(b, 0f, 0.8f, 660f * p, 740f * p, 0.5f, 0.06f, 0.3f, 9f, 0.9f, 1.5f, 0.5f);
            Wob(b, 0f, 0.8f, 990f * p, 932f * p, 0.3f, 0.1f, 0.3f, 11f, 0.7f, 0.5f, 0.5f);
            Osc(b, 0f, 0.8f, SINE, 330f * p, 370f * p, amp: 0.2f, att: 0.1f, rel: 0.3f, vibHz: 6f, vib: 0.4f);
            Noise(b, 0f, 0.8f, ref c.R, BP, 2500f, 5000f, 6f, 0.3f, 0.2f, 0f, 0.4f);
            Ring(b, 0f, 0.8f, 6f, 22f, 0.4f);
            Echo(b, 0.09f, 0.35f, 0.25f);
        }

        // "wub": a bass drop whose harmonics do the talking.
        private static void BassDrop(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Osc(b, 0f, 0.5f, SQR, 330f * p, 104f * p, amp: 0.50f, att: 0.004f, rel: 0.12f, pw: 0.4f, lp0: 2800f, lp1: 650f,
                lpTau: 0.14f, q: 3.4f, glide: 0.32f, curve: 0.7f, drive: 0.5f);
            Osc(b, 0f, 0.5f, SAW, 660f * p, 208f * p, amp: 0.40f, att: 0.004f, rel: 0.12f, lp0: 2600f, lp1: 900f, lpTau: 0.15f,
                glide: 0.32f, curve: 0.7f);
            Hp1(b, 190f);
            Trem(b, 0.15f, 0.35f, 11f, 0.45f);
            Noise(b, 0f, 0.02f, ref c.R, LP, 2000f, 0f, 0.7f, 0.3f, 0.0005f, 0.006f, 0.004f);
        }

        private static void Puff(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.28f, ref c.R, LP, 1900f * p, 380f, 0.8f, 0.8f, 0.02f, 0.085f, 0.05f, 0.6f);
            Noise(b, 0f, 0.1f, ref c.R, BP, 3400f * p, 0f, 1f, 0.22f, 0.01f, 0.03f, 0.02f);
            Osc(b, 0f, 0.1f, SINE, 190f * p, 120f, amp: 0.25f, att: 0.01f, tau: 0.03f);
        }

        private static void EngineRev(Sx c)
        {
            float[] l = c.Layer();
            float p = c.P;
            Motor(l, ref c.R, 0f, 0.5f, 65f * p, 175f * p, 1f, 0.7f);
            Motor(l, ref c.R, 0.48f, 0.45f, 175f * p, 105f * p, 1f, 1.3f);
            Svf(l, 0f, 0.95f, HP, 170f, 170f, 0.7f);
            Trem(l, 0f, 0.93f, 26f, 0.5f, 40f);
            c.Mix(l);
        }

        // Hovering quad-rotor.
        private static void DroneBuzz(Sx c)
        {
            float[] l = c.Layer();
            float p = c.P;
            Osc(l, 0f, 0.98f, SQR, 190f * p, 205f * p, amp: 0.5f, att: 0.1f, rel: 0.25f, pw: 0.35f, vibHz: 2.2f, vib: 0.4f);
            Osc(l, 0f, 0.98f, SQR, 193f * p, 201f * p, amp: 0.5f, att: 0.1f, rel: 0.25f, pw: 0.3f, vibHz: 1.7f, vib: 0.5f);
            Osc(l, 0f, 0.98f, SAW, 381f * p, 412f * p, amp: 0.25f, att: 0.1f, rel: 0.25f);
            Noise(l, 0f, 0.98f, ref c.R, BP, 2400f, 0f, 1f, 0.2f, 0.1f, 0f, 0.25f);
            Svf(l, 0f, 0.98f, BP, 1100f, 1300f, 1.1f);
            Trem(l, 0f, 0.98f, 29f, 0.45f);
            c.Mix(l, 1.6f);
        }

        // Pompous little "ta-ta-ta-TAAA".
        private static void Fanfare(Sx c)
        {
            float[] b = c.B;
            float[] tm = { 0f, 0.10f, 0.20f, 0.32f };
            float[] dr = { 0.07f, 0.07f, 0.09f, 0.42f };
            float[] n1 = { 67f, 67f, 67f, 72f };
            float[] n2 = { 64f, 64f, 64f, 67f };
            for (int i = 0; i < 4; i++)
            {
                c.Note(I.Brass, tm[i], dr[i], n1[i], 0.9f);
                c.Note(I.Brass, tm[i], dr[i], n2[i], 0.7f);
            }
            c.Note(I.Brass, 0.32f, 0.42f, 76f, 0.6f);
            c.Note(I.Tuba, 0.32f, 0.4f, 48f, 0.8f);
            c.Note(I.Snare, 0f, 0.1f, 60f, 0.5f);
            c.Note(I.Snare, 0.10f, 0.1f, 60f, 0.5f);
            c.Note(I.Snare, 0.20f, 0.1f, 60f, 0.6f);
            c.Note(I.Crash, 0.32f, 0.5f, 60f, 0.35f);
            Verb(b, 0.15f, 0.7f, 0.72f);
        }

        private static void Heal(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            float[] notes = { 72f, 76f, 79f, 83f, 86f };
            for (int i = 0; i < notes.Length; i++)
            {
                float f = Hz(notes[i]) * p;
                Fm(b, i * 0.07f, 0.45f, f, 1f, 1.0f, 0.1f, 0.4f, 0.004f, 0.16f, 0.1f);
                Osc(b, i * 0.07f, 0.3f, SINE, f * 2f, amp: 0.06f, att: 0.002f, tau: 0.07f);
            }
            Osc(b, 0f, 0.8f, SINE, 261.6f * p, 392f * p, amp: 0.18f, att: 0.2f, rel: 0.4f, curve: 0.8f);
            Noise(b, 0.1f, 0.7f, ref c.R, BP, 5000f, 7000f, 3f, 0.07f, 0.2f, 0f, 0.4f);
            Verb(b, 0.25f, 0.8f, 0.76f);
        }

        // Energy shield snaps on: glassy ping, resonant sweep, settling hum.
        private static void Shield(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Fm(b, 0f, 0.35f, 1244.5f * p, 2f, 1.5f, 0.05f, 0.4f, 0.001f, 0.1f, 0.05f);
            Noise(b, 0f, 0.3f, ref c.R, BP, 700f * p, 2600f * p, 7f, 1.6f, 0.02f, 0.12f, 0.05f, 0.7f);
            float[] l = c.Layer();
            Osc(l, 0f, 0.6f, SINE, 290f * p, 622f * p, amp: 0.5f, att: 0.01f, rel: 0.25f, glide: 0.2f, curve: 0.6f);
            Osc(l, 0f, 0.6f, TRI, 580f * p, 1244f * p, amp: 0.2f, att: 0.01f, rel: 0.25f, glide: 0.2f, curve: 0.6f);
            Trem(l, 0.15f, 0.45f, 21f, 0.5f);
            c.Mix(l);
        }

        // The final blow: a huge hit that rings out into a rising major triad.
        private static void VictoryHit(Sx c)
        {
            float[] b = c.B;
            Thwack(c, 0f, 0.8f, 1.2f);
            Noise(b, 0f, 0.5f, ref c.R, LP, 2400f, 200f, 0.8f, 0.6f, 0.0005f, 0.12f, 0.05f, 0.6f);
            Drive(b, 1.8f);
            Noise(b, 0f, 0.8f, ref c.R, BP, 5200f, 4000f, 0.7f, 0.2f, 0.002f, 0.25f, 0.1f);
            float[] notes = { 74f, 81f, 86f, 90f };
            for (int i = 0; i < notes.Length; i++)
                Fm(b, 0.08f + i * 0.07f, 0.6f, Hz(notes[i]), 3.5f, 1.5f, 0.1f, 0.3f, 0.001f, 0.2f, 0.1f);
            c.Note(I.Brass, 0.08f, 0.45f, 62f, 0.5f);
            c.Note(I.Brass, 0.08f, 0.45f, 69f, 0.45f);
            Verb(b, 0.25f, 0.9f, 0.78f);
        }

        // Your team goes down: heavy body-fall, a sagging groan, settling dust.
        private static void DefeatThud(Sx c)
        {
            float[] b = c.B;
            Thump(c, 0f, 240f, 82f, 1f, 0.11f);
            Noise(b, 0f, 0.2f, ref c.R, LP, 1200f, 320f, 0.8f, 0.9f, 0.0005f, 0.06f, 0.03f);
            Drive(b, 1.5f);
            Hp1(b, 140f);
            Osc(b, 0.1f, 0.6f, SAW, 196f, 138.6f, amp: 0.5f, att: 0.04f, tau: 0.3f, rel: 0.2f, lp0: 700f, lp1: 1400f, lpTau: 0.1f,
                q: 2f, curve: 1.5f, vibHz: 4.5f, vib: 0.4f);
            Noise(b, 0.15f, 0.6f, ref c.R, BP, 1800f, 900f, 0.8f, 0.12f, 0.1f, 0.2f, 0.2f);
        }

        // "Your turn": a soft two-partial wooden tick.
        private static void Turn(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Osc(b, 0f, 0.09f, SINE, 990f * p, amp: 0.7f, att: 0.001f, tau: 0.02f);
            Osc(b, 0f, 0.05f, SINE, 1485f * p, amp: 0.25f, att: 0.001f, tau: 0.009f);
            Osc(b, 0f, 0.06f, SINE, 495f * p, amp: 0.2f, att: 0.002f, tau: 0.02f);
        }

        // ================================================================== DAVE TERMINAL

        // Terminal wakes: a little rising "bwip" and two status pips.
        private static void DaveOn(Sx c)
        {
            float[] b = c.B;
            Osc(b, 0f, 0.1f, SQR, 330f, 660f, amp: 0.5f, att: 0.004f, rel: 0.02f, pw: 0.5f, lp0: 2600f, glide: 0.07f, curve: 0.7f);
            Osc(b, 0f, 0.1f, SINE, 165f, 330f, amp: 0.3f, att: 0.004f, rel: 0.02f, glide: 0.07f);
            Osc(b, 0.13f, 0.06f, SQR, 880f, amp: 0.4f, att: 0.002f, rel: 0.012f, pw: 0.5f, lp0: 3200f);
            Osc(b, 0.21f, 0.13f, SQR, 1318.5f, amp: 0.4f, att: 0.002f, tau: 0.06f, rel: 0.02f, pw: 0.5f, lp0: 3600f);
            Osc(b, 0.21f, 0.13f, SINE, 659.3f, amp: 0.25f, att: 0.002f, tau: 0.06f);
            Ring(b, 0f, 0.36f, 62f, 62f, 0.15f);
        }

        private static void DaveOff(Sx c)
        {
            float[] b = c.B;
            Osc(b, 0f, 0.06f, SQR, 880f, amp: 0.4f, att: 0.002f, rel: 0.012f, pw: 0.5f, lp0: 3200f);
            Osc(b, 0.08f, 0.16f, SQR, 660f, 220f, amp: 0.5f, att: 0.004f, rel: 0.05f, pw: 0.5f, lp0: 2400f, curve: 0.8f);
            Osc(b, 0.08f, 0.16f, SINE, 330f, 110f, amp: 0.3f, att: 0.004f, rel: 0.05f, curve: 0.8f);
            Ring(b, 0f, 0.3f, 62f, 62f, 0.15f);
            Noise(b, 0.25f, 0.015f, ref c.R, BP, 2400f, 0f, 1.5f, 0.4f, 0.0003f, 0.004f, 0.003f);
            Osc(b, 0.25f, 0.05f, SINE, 180f, 110f, amp: 0.4f, att: 0.001f, tau: 0.015f);
        }
    }
}
