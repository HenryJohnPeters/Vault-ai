using System;
using static Area69.Synth.Dsp;

namespace Area69.Synth
{
    /// <summary>Instrument ids used by the music sequencer (and reused by a few SFX).</summary>
    internal enum I
    {
        // melodic
        LeadPulse, LeadSaw, Whistle, Wobble, Pad, DarkPad, Organ, EPiano, Bell, Glock, Bass, SlideBass, Tuba, Pizz, Twang,
        Blip, Bubble, Brass, Trombone, TromFall, Siren, Drone, Wind, Chip, SoftSine,
        // percussion
        Kick, SoftKick, Snare, Brush, HatC, HatO, Clap, Tom, Rim, Wood, Shaker, Metal, Timp, Crash, Click, Squelch,
        Geiger, Ding
    }

    /// <summary>
    /// Instrument voices. Each renders ONE note into buffer s starting at time t (seconds) and returns the time at
    /// which the note has completely finished (so the sequencer knows how much of its scratch buffer to mix).
    /// d = gate length in seconds, f = pitch in Hz, fFrom = pitch to slide from (== f for no slide), v = velocity 0..1.
    /// </summary>
    internal static class Ins
    {
        public static float Play(I inst, float[] s, float t, float d, float f, float fFrom, float v, ref Rng r)
        {
            switch (inst)
            {
                // ------------------------------------------------------------ melodic
                case I.LeadPulse:
                {
                    // PWM lead with delayed vibrato: the "hook" voice.
                    float e = d + 0.07f;
                    Osc(s, t, e, SQR, fFrom, f, amp: 0.50f * v, att: 0.008f, rel: 0.07f, pw: 0.30f, pwmHz: 0.9f, pwm: 0.11f,
                        vibHz: 5.6f, vib: 0.22f, vibDelay: 0.16f, lp0: 5200f, lp1: 2500f, lpTau: 0.12f, q: 0.9f, glide: 0.05f);
                    Osc(s, t, e, TRI, fFrom * 0.5f, f * 0.5f, amp: 0.16f * v, att: 0.008f, rel: 0.07f, glide: 0.05f);
                    return t + e;
                }
                case I.LeadSaw:
                {
                    float e = d + 0.06f;
                    Osc(s, t, e, SAW, fFrom, f, amp: 0.55f * v, att: 0.005f, rel: 0.06f, vibHz: 6.2f, vib: 0.18f,
                        vibDelay: 0.12f, lp0: 6000f, lp1: 2300f, lpTau: 0.10f, q: 1.3f, det: 9f, glide: 0.035f);
                    Osc(s, t, e, SQR, fFrom * 0.5f, f * 0.5f, amp: 0.14f * v, att: 0.005f, rel: 0.06f, pw: 0.5f, lp0: 1800f,
                        glide: 0.035f);
                    return t + e;
                }
                case I.Whistle:
                {
                    // Lonely theremin/whistle: sine with a little 2nd/3rd harmonic and breath noise.
                    float e = d + 0.16f;
                    Osc(s, t, e, SINE, fFrom, f, amp: 0.52f * v, att: 0.06f, rel: 0.16f, vibHz: 5.1f, vib: 0.33f,
                        vibDelay: 0.10f, glide: 0.09f);
                    Osc(s, t, e, TRI, fFrom * 2f, f * 2f, amp: 0.10f * v, att: 0.08f, rel: 0.16f, vibHz: 5.1f, vib: 0.33f,
                        vibDelay: 0.10f, glide: 0.09f);
                    Osc(s, t, e, SINE, fFrom * 3f, f * 3f, amp: 0.045f * v, att: 0.09f, rel: 0.16f, vibHz: 5.1f, vib: 0.33f,
                        vibDelay: 0.10f, glide: 0.09f);
                    Noise(s, t, e, ref r, BP, f * 2f, f * 2f, 5f, 0.16f * v, 0.05f, 0f, 0.15f);
                    return t + e;
                }
                case I.Wobble:
                {
                    // Alien wobble: ring-modulated sine with a pitch wobble, plus a thin nasal pulse for edge.
                    float e = d + 0.09f;
                    Wob(s, t, e, fFrom, f, 0.48f * v, 0.012f, 0.09f, 6.5f, 0.45f, 1.5f, 0.42f, 0.07f);
                    Osc(s, t, e, TRI, fFrom, f, amp: 0.12f * v, att: 0.012f, rel: 0.09f, glide: 0.07f, vibHz: 6.5f, vib: 0.45f);
                    Osc(s, t, e, SQR, fFrom, f, amp: 0.09f * v, att: 0.012f, rel: 0.09f, pw: 0.16f, glide: 0.07f, vibHz: 6.5f,
                        vib: 0.45f, lp0: 4200f, lp1: 2600f, lpTau: 0.1f, q: 1.5f);
                    return t + e;
                }
                case I.Pad:
                {
                    float a = Math.Min(0.35f, d * 0.4f);
                    float e = d + 0.55f;
                    Osc(s, t, e, SAW, f, amp: 0.30f * v, att: a, rel: 0.55f, lp0: 700f, lp1: 2000f, lpTau: 0.5f, q: 0.6f,
                        det: 13f);
                    return t + e;
                }
                case I.DarkPad:
                {
                    float a = Math.Min(0.5f, d * 0.4f);
                    float e = d + 0.7f;
                    Osc(s, t, e, SAW, f, amp: 0.30f * v, att: a, rel: 0.7f, lp0: 420f, lp1: 950f, lpTau: 0.9f, q: 0.9f,
                        det: 17f);
                    Osc(s, t, e, SQR, f * 2f, amp: 0.05f * v, att: a, rel: 0.7f, pw: 0.5f, pwmHz: 0.4f, pwm: 0.3f,
                        lp0: 1400f, q: 0.6f);
                    return t + e;
                }
                case I.Organ:
                {
                    // Cheesy combo organ (drawbar-ish sines + key click).
                    float e = d + 0.03f;
                    Osc(s, t, e, SINE, f, amp: 0.32f * v, att: 0.004f, rel: 0.03f, vibHz: 6.3f, vib: 0.07f);
                    Osc(s, t, e, SINE, f * 2f, amp: 0.20f * v, att: 0.004f, rel: 0.03f, vibHz: 6.3f, vib: 0.07f);
                    Osc(s, t, e, SINE, f * 3f, amp: 0.11f * v, att: 0.004f, rel: 0.03f, vibHz: 6.3f, vib: 0.07f);
                    Osc(s, t, e, SINE, f * 4f, amp: 0.09f * v, att: 0.004f, rel: 0.03f);
                    Osc(s, t, e, SINE, f * 6f, amp: 0.05f * v, att: 0.004f, rel: 0.03f);
                    Noise(s, t, 0.006f, ref r, BP, 2500f, 0f, 1.2f, 0.14f * v, 0.0005f, 0.002f, 0.002f);
                    return t + e;
                }
                case I.EPiano:
                {
                    float e = Math.Max(d, 0.18f) + 0.12f;
                    Fm(s, t, e, f, 1f, 1.7f * v + 0.4f, 0.24f, 0.48f * v, 0.002f, 0.7f, 0.12f, 0f, 0.3f);
                    Fm(s, t, Math.Min(e, 0.3f), f, 4f, 0.9f, 0.05f, 0.17f * v, 0.001f, 0.07f, 0.03f);
                    return t + e;
                }
                case I.Bell:
                {
                    // Tubular-ish FM bell; rings on past the gate.
                    float e = Math.Max(d, 0.35f) + 0.55f;
                    Fm(s, t, e, f, 3.5f, 2.2f * v + 0.4f, 0.20f, 0.42f * v, 0.0015f, 0.32f, 0.08f);
                    Fm(s, t, e * 0.6f, f * 2f, 1.41f, 0.8f, 0.08f, 0.09f * v, 0.0015f, 0.14f, 0.05f);
                    return t + e;
                }
                case I.Glock:
                {
                    // Glockenspiel: bright, short, clean.
                    float e = Math.Max(d, 0.2f) + 0.35f;
                    Fm(s, t, e, f, 4f, 1.1f * v + 0.2f, 0.07f, 0.46f * v, 0.001f, 0.17f, 0.06f);
                    Osc(s, t, Math.Min(e, 0.30f), SINE, f * 2.76f, amp: 0.07f * v, att: 0.001f, tau: 0.045f);
                    return t + e;
                }
                case I.Bass:
                {
                    // Rubber bass: resonant and plucky. The octave partial is deliberately strong so the line still
                    // reads on a phone speaker that cannot reproduce the fundamental.
                    float e = d + 0.05f;
                    float top = Math.Min(f * 16f, 3000f);
                    Osc(s, t, e, SQR, fFrom, f, amp: 0.36f * v, att: 0.004f, rel: 0.05f, pw: 0.40f, lp0: top,
                        lp1: f * 4f + 200f, lpTau: 0.08f, q: 2.0f, glide: 0.05f, drive: 0.25f);
                    Osc(s, t, e, SQR, fFrom * 2f, f * 2f, amp: 0.26f * v, att: 0.004f, rel: 0.05f, pw: 0.30f,
                        lp0: Math.Min(f * 18f, 3400f), lp1: f * 5f + 250f, lpTau: 0.07f, q: 1.4f, glide: 0.05f);
                    Osc(s, t, e, TRI, fFrom * 3f, f * 3f, amp: 0.09f * v, att: 0.004f, tau: 0.18f, rel: 0.05f, glide: 0.05f);
                    return t + e;
                }
                case I.SlideBass:
                {
                    // Gloopy pitch-bending bass: long glide, resonant filter riding high above the note.
                    float e = d + 0.06f;
                    float g = Math.Min(0.14f, d * 0.6f);
                    Osc(s, t, e, SAW, fFrom, f, amp: 0.40f * v, att: 0.006f, rel: 0.06f, lp0: f * 2.5f + 120f,
                        lp1: f * 8f + 350f, lpTau: 0.09f, q: 3.4f, glide: g, drive: 0.3f, vibHz: 5.5f, vib: 0.25f,
                        vibDelay: 0.12f);
                    Osc(s, t, e, SQR, fFrom * 2f, f * 2f, amp: 0.20f * v, att: 0.006f, rel: 0.06f, pw: 0.35f,
                        lp0: f * 6f + 300f, lp1: f * 12f + 400f, lpTau: 0.1f, q: 1.2f, glide: g);
                    return t + e;
                }
                case I.Tuba:
                {
                    // Oompah bass: soft brassy saw with an octave partial for small speakers.
                    float e = d + 0.07f;
                    Osc(s, t, e, SAW, f, amp: 0.46f * v, att: 0.018f, rel: 0.07f, lp0: f * 3f + 200f, lp1: f * 8f + 450f,
                        lpTau: 0.05f, q: 1.1f);
                    Osc(s, t, e, SAW, f * 2f, amp: 0.20f * v, att: 0.02f, rel: 0.07f, lp0: f * 5f + 300f, lp1: 1700f,
                        lpTau: 0.05f, q: 0.8f);
                    return t + e;
                }
                case I.Pizz:
                {
                    float e = Math.Min(Math.Max(d, 0.16f) + 0.12f, 0.42f);
                    Pluck(s, t, e, ref r, f, 0.60f * v, 0.42f, 0.985f);
                    Osc(s, t, 0.03f, SINE, f, amp: 0.2f * v, att: 0.001f, tau: 0.012f);
                    return t + e;
                }
                case I.Twang:
                {
                    // Lonely twangy guitar-ish pluck.
                    float e = Math.Max(d, 0.5f) + 0.9f;
                    Pluck(s, t, e, ref r, f, 0.55f * v, 0.72f, 0.9975f);
                    return t + e;
                }
                case I.Blip:
                {
                    Osc(s, t, 0.08f, SINE, f * 1.04f, f, amp: 0.5f * v, att: 0.002f, tau: 0.03f, glide: 0.02f);
                    Osc(s, t, 0.05f, SQR, f, amp: 0.10f * v, att: 0.002f, tau: 0.015f, lp0: 3500f);
                    return t + 0.08f;
                }
                case I.Bubble:
                {
                    float e = 0.10f;
                    Osc(s, t, e, SINE, f * 0.55f, f * 1.5f, amp: 0.55f * v, att: 0.006f, tau: 0.05f, rel: 0.02f, curve: 1.6f);
                    return t + e;
                }
                case I.Brass:
                {
                    float e = d + 0.09f;
                    Osc(s, t, e, SAW, fFrom, f, amp: 0.50f * v, att: 0.028f, rel: 0.09f, lp0: 450f, lp1: 2700f, lpTau: 0.06f,
                        q: 1.0f, det: 8f, glide: 0.04f, vibHz: 5.4f, vib: 0.14f, vibDelay: 0.2f);
                    return t + e;
                }
                case I.Trombone:
                {
                    // "wah" on every note: filter opens then half-closes; slides between notes.
                    float e = d + 0.08f;
                    Osc(s, t, e, SAW, fFrom, f, amp: 0.55f * v, att: 0.03f, rel: 0.08f, lp0: 380f, lp1: 1700f, lpTau: 0.07f,
                        q: 2.2f, glide: Math.Min(0.16f, d * 0.5f), vibHz: 5.2f, vib: 0.2f, vibDelay: 0.18f);
                    Osc(s, t, e, SQR, fFrom, f, amp: 0.14f * v, att: 0.03f, rel: 0.08f, pw: 0.38f, lp0: 900f,
                        glide: Math.Min(0.16f, d * 0.5f));
                    return t + e;
                }
                case I.TromFall:
                {
                    // Long deflating note: pitch sags a fifth, muted wah-wah.
                    float e = d + 0.15f;
                    int a0 = (int)(t * SR), a1 = Math.Min(s.Length, (int)((t + e) * SR) + 1);
                    // render into the same buffer region; the sequencer hands us a clean scratch so the wah only
                    // touches this note.
                    Osc(s, t, e, SAW, fFrom, f * 0.62f, amp: 0.6f * v, att: 0.03f, rel: 0.35f, glide: e, curve: 2.2f,
                        vibHz: 4.6f, vib: 0.5f, vibDelay: 0.25f, lp0: 2400f, q: 0.7f);
                    Osc(s, t, e, SQR, fFrom, f * 0.62f, amp: 0.15f * v, att: 0.03f, rel: 0.35f, pw: 0.36f, glide: e,
                        curve: 2.2f, lp0: 1200f);
                    if (a1 > a0) Wah(s, t, e, 3.4f, 450f, 1500f, 2.4f, 0.15f);
                    return t + e;
                }
                case I.Siren:
                {
                    // Air-raid-ish siren used as an instrument: slides from the previous note across the whole gate.
                    float e = d + 0.12f;
                    Osc(s, t, e, SQR, fFrom, f, amp: 0.34f * v, att: 0.08f, rel: 0.12f, pw: 0.5f, lp0: 1900f, q: 1.1f,
                        glide: d * 0.9f, curve: 1.3f, vibHz: 7f, vib: 0.12f);
                    Osc(s, t, e, SAW, fFrom * 1.005f, f * 1.005f, amp: 0.16f * v, att: 0.08f, rel: 0.12f, lp0: 1500f,
                        glide: d * 0.9f, curve: 1.3f);
                    return t + e;
                }
                case I.Drone:
                {
                    float a = Math.Min(1.4f, d * 0.45f);
                    float e = d + 1.8f;
                    Osc(s, t, e, SAW, f, amp: 0.26f * v, att: a, rel: 1.8f, lp0: 300f, lp1: 800f, lpTau: 1.6f, q: 1.2f,
                        det: 15f);
                    Osc(s, t, e, SAW, f * 1.498f, amp: 0.14f * v, att: a, rel: 1.8f, lp0: 500f, lp1: 1000f, lpTau: 2f, q: 0.8f,
                        det: 9f);
                    Osc(s, t, e, SAW, f * 2f, amp: 0.10f * v, att: a, rel: 1.8f, lp0: 600f, lp1: 1200f, lpTau: 2.5f, q: 0.8f,
                        det: 11f);
                    Osc(s, t, e, SINE, f * 3f, amp: 0.04f * v, att: a, rel: 1.8f, vibHz: 0.31f, vib: 0.2f);
                    return t + e;
                }
                case I.Wind:
                {
                    float e = d + 0.6f;
                    float up = 1.3f + 0.5f * r.Float();
                    Noise(s, t, e, ref r, BP, f, f * up, 2.2f, 0.9f * v, e * 0.42f, 0f, e * 0.48f, 1.4f);
                    Noise(s, t, e, ref r, BP, f * 2.7f, f * 2.2f, 5f, 0.35f * v, e * 0.5f, 0f, e * 0.45f);
                    return t + e;
                }
                case I.Chip:
                {
                    // Chiptune arpeggio blip.
                    float e = Math.Min(d, 0.12f) + 0.02f;
                    Osc(s, t, e, SQR, f, amp: 0.34f * v, att: 0.002f, tau: 0.09f, rel: 0.02f, pw: 0.25f, lp0: 4500f, q: 0.7f);
                    return t + e;
                }
                case I.SoftSine:
                {
                    // Round bass/keys tone; upper partials keep it audible on small speakers.
                    float e = d + 0.08f;
                    Osc(s, t, e, SINE, f, amp: 0.30f * v, att: 0.01f, rel: 0.08f);
                    Osc(s, t, e, TRI, f * 2f, amp: 0.22f * v, att: 0.012f, tau: 0.6f, rel: 0.08f);
                    Osc(s, t, e, SINE, f * 3f, amp: 0.12f * v, att: 0.012f, tau: 0.4f, rel: 0.08f);
                    Osc(s, t, e, SINE, f * 4f, amp: 0.06f * v, att: 0.012f, tau: 0.25f, rel: 0.08f);
                    return t + e;
                }

                // ------------------------------------------------------------ percussion
                case I.Kick:
                {
                    // Body sweep + a mid "knock" + beater click, so the kick survives a phone speaker.
                    Osc(s, t, 0.22f, SINE, 170f, 55f, amp: 0.54f * v, att: 0.001f, tau: 0.065f, glide: 0.07f, curve: 0.6f);
                    Osc(s, t, 0.13f, TRI, 420f, 150f, amp: 0.64f * v, att: 0.001f, tau: 0.040f, glide: 0.05f);
                    Osc(s, t, 0.05f, SQR, 700f, 250f, amp: 0.16f * v, att: 0.0005f, tau: 0.012f, glide: 0.03f, lp0: 2500f);
                    Noise(s, t, 0.016f, ref r, BP, 2600f, 0f, 1.0f, 0.42f * v, 0.0005f, 0.005f, 0.003f);
                    return t + 0.22f;
                }
                case I.SoftKick:
                {
                    Osc(s, t, 0.18f, SINE, 150f, 70f, amp: 0.65f * v, att: 0.002f, tau: 0.06f, glide: 0.06f, curve: 0.7f);
                    Osc(s, t, 0.08f, TRI, 280f, 140f, amp: 0.35f * v, att: 0.002f, tau: 0.028f, glide: 0.05f);
                    return t + 0.18f;
                }
                case I.Snare:
                {
                    Osc(s, t, 0.12f, TRI, 260f, 185f, amp: 0.55f * v, att: 0.001f, tau: 0.045f, glide: 0.04f);
                    Noise(s, t, 0.19f, ref r, BP, 2600f, 1900f, 0.7f, 1.1f * v, 0.001f, 0.055f, 0.02f);
                    Noise(s, t, 0.05f, ref r, HP, 4500f, 0f, 0.7f, 0.25f * v, 0.0005f, 0.012f, 0.01f);
                    return t + 0.19f;
                }
                case I.Brush:
                {
                    Noise(s, t, 0.13f, ref r, BP, 1900f, 2600f, 0.9f, 0.85f * v, 0.012f, 0.04f, 0.03f);
                    Osc(s, t, 0.05f, TRI, 210f, 170f, amp: 0.22f * v, att: 0.002f, tau: 0.02f);
                    return t + 0.13f;
                }
                case I.HatC:
                {
                    Noise(s, t, 0.05f, ref r, BP, 6000f, 0f, 1.0f, 1.0f * v, 0.0005f, 0.014f, 0.008f);
                    Osc(s, t, 0.03f, SQR, 4310f, amp: 0.06f * v, att: 0.0005f, tau: 0.008f, pw: 0.3f);
                    return t + 0.05f;
                }
                case I.HatO:
                {
                    Noise(s, t, 0.26f, ref r, BP, 5800f, 0f, 0.9f, 0.9f * v, 0.001f, 0.085f, 0.03f);
                    return t + 0.26f;
                }
                case I.Clap:
                {
                    Noise(s, t, 0.014f, ref r, BP, 1500f, 0f, 1.3f, 0.7f * v, 0.0005f, 0.006f, 0.003f);
                    Noise(s, t + 0.011f, 0.014f, ref r, BP, 1450f, 0f, 1.3f, 0.7f * v, 0.0005f, 0.006f, 0.003f);
                    Noise(s, t + 0.023f, 0.15f, ref r, BP, 1550f, 0f, 1.1f, 0.9f * v, 0.0005f, 0.045f, 0.02f);
                    return t + 0.18f;
                }
                case I.Tom:
                {
                    Osc(s, t, 0.30f, SINE, f * 1.5f, f, amp: 0.75f * v, att: 0.001f, tau: 0.11f, glide: 0.06f, curve: 0.6f);
                    Osc(s, t, 0.14f, TRI, f * 3f, f * 2f, amp: 0.34f * v, att: 0.001f, tau: 0.04f, glide: 0.04f);
                    Noise(s, t, 0.03f, ref r, LP, 2400f, 0f, 0.7f, 0.30f * v, 0.0005f, 0.008f, 0.005f);
                    return t + 0.30f;
                }
                case I.Rim:
                {
                    Osc(s, t, 0.035f, TRI, 1750f, amp: 0.45f * v, att: 0.0005f, tau: 0.007f);
                    Osc(s, t, 0.045f, SINE, 480f, amp: 0.40f * v, att: 0.0005f, tau: 0.012f);
                    Noise(s, t, 0.01f, ref r, BP, 3200f, 0f, 1.5f, 0.3f * v, 0.0005f, 0.003f, 0.002f);
                    return t + 0.045f;
                }
                case I.Wood:
                {
                    Osc(s, t, 0.09f, SINE, f, amp: 0.6f * v, att: 0.0005f, tau: 0.028f);
                    Osc(s, t, 0.04f, SINE, f * 2.42f, amp: 0.2f * v, att: 0.0005f, tau: 0.010f);
                    return t + 0.09f;
                }
                case I.Shaker:
                {
                    Noise(s, t, 0.075f, ref r, BP, 5000f, 4400f, 1.5f, 0.9f * v, 0.014f, 0.022f, 0.015f);
                    return t + 0.075f;
                }
                case I.Metal:
                {
                    // Distant clang: inharmonic FM.
                    Fm(s, t, 1.3f, f, 1.414f, 3.2f, 0.25f, 0.45f * v, 0.002f, 0.38f, 0.2f);
                    Fm(s, t, 0.5f, f * 2.76f, 2.31f, 1.5f, 0.08f, 0.14f * v, 0.002f, 0.12f, 0.05f);
                    return t + 1.3f;
                }
                case I.Timp:
                {
                    Osc(s, t, 0.75f, SINE, f * 1.12f, f, amp: 0.62f * v, att: 0.002f, tau: 0.24f, rel: 0.08f, glide: 0.05f);
                    Osc(s, t, 0.45f, TRI, f * 2f, amp: 0.36f * v, att: 0.002f, tau: 0.13f);
                    Osc(s, t, 0.30f, SINE, f * 3.01f, amp: 0.18f * v, att: 0.002f, tau: 0.08f);
                    Osc(s, t, 0.20f, SINE, f * 4.1f, amp: 0.08f * v, att: 0.002f, tau: 0.05f);
                    Noise(s, t, 0.06f, ref r, LP, 1800f, 500f, 0.7f, 0.5f * v, 0.001f, 0.016f, 0.01f);
                    return t + 0.75f;
                }
                case I.Crash:
                {
                    Noise(s, t, 1.5f, ref r, BP, 5200f, 3800f, 0.6f, 0.55f * v, 0.002f, 0.42f, 0.2f);
                    Noise(s, t, 0.5f, ref r, BP, 2900f, 0f, 1.5f, 0.25f * v, 0.002f, 0.14f, 0.05f);
                    return t + 1.5f;
                }
                case I.Click:
                {
                    // Typewriter-key percussion.
                    Noise(s, t, 0.018f, ref r, BP, 2700f, 0f, 2.2f, 0.75f * v, 0.0005f, 0.005f, 0.004f);
                    Osc(s, t, 0.02f, SQR, 1250f, 720f, amp: 0.22f * v, att: 0.0005f, tau: 0.006f, lp0: 4000f);
                    Noise(s, t + 0.021f, 0.012f, ref r, BP, 4100f, 0f, 2f, 0.28f * v, 0.0005f, 0.003f, 0.003f);
                    return t + 0.04f;
                }
                case I.Squelch:
                {
                    // Gloopy "snare".
                    Noise(s, t, 0.15f, ref r, BP, 420f, 2100f, 4.5f, 2.0f * v, 0.004f, 0.05f, 0.03f, 0.7f);
                    Noise(s, t, 0.05f, ref r, BP, 2400f, 0f, 1.2f, 0.35f * v, 0.0005f, 0.012f, 0.01f);
                    Osc(s, t, 0.10f, SINE, 260f, 150f, amp: 0.45f * v, att: 0.002f, tau: 0.03f, vibHz: 38f, vib: 1.5f);
                    return t + 0.15f;
                }
                case I.Geiger:
                {
                    Noise(s, t, 0.006f, ref r, HP, 2800f, 0f, 0.7f, 0.5f * v, 0.0003f, 0.0015f, 0.002f);
                    return t + 0.008f;
                }
                case I.Ding:
                {
                    // Typewriter carriage bell.
                    Fm(s, t, 1.1f, f, 2.76f, 1.4f, 0.12f, 0.5f * v, 0.001f, 0.33f, 0.1f);
                    Osc(s, t, 0.6f, SINE, f * 2.01f, amp: 0.12f * v, att: 0.001f, tau: 0.16f);
                    return t + 1.1f;
                }
            }
            return t;
        }
    }
}
