using System;
using System.Collections.Generic;
using static Area69.Synth.Dsp;

namespace Area69.Synth
{
    /// <summary>Per-render working state handed to an SFX recipe.</summary>
    internal sealed class Sx
    {
        public float[] B;       // output buffer (mono)
        public Rng R;           // local RNG, seeded from id + variant
        public int V;           // variant index
        public float P = 1f;    // pitch factor for this variant
        public float[] Tmp;     // optional scratch layer (same length as B)

        /// <summary>A cleared scratch layer for effects that must only touch some of the sound.</summary>
        public float[] Layer()
        {
            if (Tmp == null) Tmp = new float[B.Length];
            else Array.Clear(Tmp, 0, Tmp.Length);
            return Tmp;
        }

        public void Mix(float[] layer, float gain = 1f)
        {
            float[] b = B;
            for (int i = 0; i < b.Length; i++) b[i] += layer[i] * gain;
        }

        /// <summary>Play one note of a music instrument at time t.</summary>
        public void Note(I inst, float t, float d, float midi, float v = 0.8f)
        {
            float f = Hz(midi) * P;
            Ins.Play(inst, B, t, d, f, f, v, ref R);
        }
    }

    /// <summary>
    /// All one-shot sound effects, synthesised on demand. Every recipe is deterministic for a given (id, variant).
    /// Clips are mono, 32 kHz, peak at most 0.9, with short fades so they never click.
    /// </summary>
    public static partial class SfxBank
    {
        private sealed class Def
        {
            public float Secs;
            public int Variants;
            public float Gain;
            public Action<Sx> Fn;
            public float FadeOut = 0.012f;
            public float FadeIn = 0.0015f;
            public float RmsCap = 0.30f;
        }

        private static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>(128);
        private static readonly float[] VariantPitch = { 1f, 1.06f, 0.94f, 1.12f };

        /// <summary>Every available SFX id.</summary>
        public static readonly string[] Ids;

        private static Def Add(string id, float secs, int variants, float gain, Action<Sx> fn)
        {
            Def d = new Def { Secs = secs, Variants = variants, Gain = gain, Fn = fn };
            Defs[id] = d;
            return d;
        }

        static SfxBank()
        {
            // ---- UI (classified paperwork: taps, stamps, typewriter, paper)
            Add("ui_tap", 0.075f, 4, 0.50f, UiTap);
            Add("ui_back", 0.14f, 2, 0.50f, UiBack);
            Add("ui_open", 0.26f, 1, 0.50f, UiOpen);
            Add("ui_close", 0.22f, 1, 0.50f, UiClose);
            Add("ui_tab", 0.09f, 2, 0.45f, UiTab);
            Add("ui_toggle", 0.13f, 2, 0.50f, UiToggle);
            Add("ui_error", 0.32f, 1, 0.60f, UiError);
            Add("ui_confirm", 0.36f, 1, 0.60f, UiConfirm);
            Add("ui_stamp", 0.32f, 3, 0.85f, UiStamp);
            Add("typewriter", 0.10f, 4, 0.45f, Typewriter);
            Add("paper", 0.30f, 3, 0.45f, Paper);
            Add("notify", 0.60f, 1, 0.65f, Notify);

            // ---- Economy / progress
            Add("collect", 0.18f, 4, 0.65f, Collect);
            Add("collect_big", 0.80f, 1, 0.80f, CollectBig);
            Add("coin", 0.50f, 2, 0.65f, Coin);
            Add("reward", 1.00f, 1, 0.80f, Reward);
            Add("levelup", 1.20f, 1, 0.90f, LevelUp);
            Add("daily", 1.30f, 1, 0.80f, Daily);
            Add("purchase", 0.58f, 1, 0.70f, Purchase);
            Add("achievement", 1.55f, 1, 0.90f, Achievement);

            // ---- Facility
            Add("build_start", 0.58f, 2, 0.70f, BuildStart);
            Add("build_done", 0.85f, 2, 0.85f, BuildDone);
            Add("upgrade_done", 1.00f, 1, 0.85f, UpgradeDone);
            Add("dig", 0.34f, 4, 0.80f, Dig);
            Add("door", 0.95f, 2, 0.70f, Door);
            Add("machine", 0.66f, 2, 0.50f, Machine);
            Add("footstep", 0.15f, 4, 0.35f, Footstep);
            Add("repair", 0.68f, 1, 0.65f, Repair);
            Add("craft_done", 0.70f, 1, 0.75f, CraftDone);
            Add("research_done", 1.30f, 1, 0.85f, ResearchDone);
            Add("alarm", 1.20f, 1, 0.80f, Alarm).FadeOut = 0.03f;
            Add("warning", 0.50f, 1, 0.70f, Warning);
            Add("power_down", 1.05f, 1, 0.75f, PowerDown);
            Add("power_up", 1.10f, 1, 0.75f, PowerUp);

            // ---- Genetics lab
            Add("mutate_start", 1.40f, 1, 0.80f, MutateStart).FadeOut = 0.06f;
            Add("bubble", 0.13f, 4, 0.50f, Bubble);
            Def inc = Add("incubate", 1.50f, 1, 0.40f, Incubate);
            inc.FadeIn = 0.12f;
            inc.FadeOut = 0.25f;
            Add("mutate_reveal", 1.40f, 2, 0.95f, MutateReveal).FadeOut = 0.12f;
            Add("rare_reveal", 2.25f, 1, 1.00f, RareReveal).FadeOut = 0.25f;
            Add("hatch", 0.56f, 3, 0.75f, Hatch);
            Add("stabilise_hit", 0.24f, 3, 0.70f, StabiliseHit);
            Add("stabilise_miss", 0.30f, 2, 0.65f, StabiliseMiss);
            Add("capture_ok", 0.80f, 1, 0.80f, CaptureOk);
            Add("capture_fail", 0.68f, 1, 0.75f, CaptureFail);
            Add("breach", 1.45f, 1, 1.00f, Breach).FadeOut = 0.08f;

            // ---- Expeditions
            Add("expedition_send", 1.55f, 1, 0.80f, ExpeditionSend).FadeOut = 0.2f;
            Add("expedition_return", 1.30f, 1, 0.80f, ExpeditionReturn).FadeOut = 0.08f;
            Add("radio", 0.52f, 3, 0.55f, Radio);
            Add("loot", 0.90f, 1, 0.80f, Loot).FadeOut = 0.06f;

            // ---- Combat (ability table ids)
            Add("hit", 0.20f, 4, 0.85f, Hit);
            Add("crit", 0.55f, 2, 0.95f, Crit);
            Add("miss", 0.26f, 3, 0.55f, Miss);
            Add("shot", 0.28f, 4, 0.80f, Shot);
            Add("laser", 0.32f, 3, 0.90f, Laser);
            Add("zap", 0.34f, 3, 0.85f, Zap);
            Add("boom", 0.95f, 2, 0.95f, Boom).FadeOut = 0.1f;
            Add("scream", 0.62f, 3, 0.75f, Scream);
            Add("honk", 0.34f, 3, 0.75f, Honk);
            Add("sneeze", 0.55f, 2, 0.90f, Sneeze);
            Add("squelch", 0.28f, 4, 0.75f, Squelch);
            Add("stamp", 0.40f, 2, 1.00f, Stamp);
            Add("clank", 0.34f, 3, 0.85f, Clank);
            Add("beep", 0.16f, 2, 0.60f, Beep);
            Add("whoosh", 0.42f, 3, 0.65f, Whoosh);
            Add("pop", 0.10f, 4, 0.75f, Pop);
            Add("gulp", 0.32f, 2, 0.70f, Gulp);
            Add("psi", 0.85f, 2, 0.75f, Psi).FadeOut = 0.1f;
            Add("bass", 0.55f, 2, 0.85f, BassDrop);
            Add("puff", 0.32f, 3, 0.70f, Puff);
            Add("engine", 0.95f, 2, 0.75f, EngineRev).FadeOut = 0.08f;
            Add("drone", 1.00f, 2, 0.80f, DroneBuzz).FadeOut = 0.1f;
            Add("fanfare", 0.95f, 1, 0.85f, Fanfare);
            Add("heal", 0.85f, 2, 0.75f, Heal).FadeOut = 0.1f;
            Add("shield", 0.65f, 2, 0.75f, Shield).FadeOut = 0.06f;
            Add("victory_hit", 0.95f, 1, 1.00f, VictoryHit).FadeOut = 0.1f;
            Add("defeat_thud", 0.85f, 1, 0.90f, DefeatThud).FadeOut = 0.08f;
            Add("turn", 0.11f, 2, 0.40f, Turn);

            // ---- DAVE terminal
            Add("dave_on", 0.36f, 1, 0.55f, DaveOn);
            Add("dave_off", 0.32f, 1, 0.55f, DaveOff);

            string[] ids = new string[Defs.Count];
            Defs.Keys.CopyTo(ids, 0);
            Ids = ids;
        }

        private static Def Find(string id)
        {
            Def d;
            if (id != null && Defs.TryGetValue(id, out d)) return d;
            return null;
        }

        /// <summary>Number of subtle variations available for an id (1..4). Unknown ids report ui_tap's.</summary>
        public static int Variants(string id)
        {
            Def d = Find(id) ?? Defs["ui_tap"];
            return d.Variants;
        }

        /// <summary>Suggested mix gain (0..1) so categories sit sensibly against each other and the music.</summary>
        public static float Gain(string id)
        {
            Def d = Find(id) ?? Defs["ui_tap"];
            return d.Gain;
        }

        /// <summary>Render an effect. Unknown ids render "ui_tap"; out-of-range variants wrap. Never throws.</summary>
        public static PcmClip Render(string id, int variant = 0)
        {
            Def d = Find(id);
            if (d == null)
            {
                id = "ui_tap";
                d = Defs[id];
            }
            int v = variant % d.Variants;
            if (v < 0) v += d.Variants;
            Sx c = new Sx
            {
                B = new float[(int)(d.Secs * SR)],
                R = new Rng(Rng.Hash(id) + (uint)v * 7919u),
                V = v,
                P = VariantPitch[v & 3]
            };
            d.Fn(c);
            Finish(c.B, d.FadeIn, d.FadeOut, 0.9f, d.RmsCap);
            return new PcmClip { Id = id, Samples = c.B, SampleRate = SR, Channels = 1, Loop = false };
        }

        /// <summary>
        /// Low impact body that still reads on a phone speaker: a pitch-dropping sine plus partials an octave and a
        /// twelfth above it (those carry the "weight" when the fundamental is below the speaker's range).
        /// </summary>
        private static void Thump(Sx c, float t, float fHi, float fLo, float amp, float tau)
        {
            float[] b = c.B;
            Osc(b, t, tau * 4f, SINE, fHi, fLo, amp: 0.30f * amp, att: 0.0008f, tau: tau, glide: tau * 1.2f, curve: 0.6f);
            Osc(b, t, tau * 4f, TRI, fHi * 2f, fLo * 2f, amp: 0.62f * amp, att: 0.0008f, tau: tau * 0.9f, glide: tau * 1.2f,
                curve: 0.6f);
            Osc(b, t, tau * 3f, SQR, fHi * 3f, fLo * 3f, amp: 0.22f * amp, att: 0.0008f, tau: tau * 0.6f, glide: tau,
                curve: 0.6f, lp0: 2800f);
        }

        // ================================================================== UI

        // A soft, rubbery "tok": the most-heard sound in the game, so short, round and not at all clicky-harsh.
        private static void UiTap(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            // a small wooden "tok": pitched body, an octave of warmth under it, and a 2-3 kHz contact click on top
            Osc(b, 0f, 0.06f, SINE, 1180f * p, 840f * p, amp: 0.8f, att: 0.0008f, tau: 0.012f, glide: 0.02f);
            Osc(b, 0f, 0.05f, SINE, 590f * p, 500f * p, amp: 0.32f, att: 0.001f, tau: 0.015f, glide: 0.03f);
            Osc(b, 0f, 0.03f, TRI, 2360f * p, 1900f * p, amp: 0.42f, att: 0.0004f, tau: 0.007f, glide: 0.02f);
            Noise(b, 0f, 0.012f, ref c.R, BP, 3000f, 0f, 1.6f, 0.7f, 0.0003f, 0.003f, 0.002f);
        }

        private static void UiBack(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Osc(b, 0f, 0.05f, SINE, 900f * p, 690f * p, amp: 0.8f, att: 0.001f, tau: 0.016f);
            Osc(b, 0.05f, 0.08f, SINE, 620f * p, 440f * p, amp: 0.65f, att: 0.001f, tau: 0.024f);
            Noise(b, 0f, 0.006f, ref c.R, BP, 2800f, 0f, 2f, 0.25f, 0.0003f, 0.002f, 0.002f);
        }

        // Folder sliding out: rising tone, papery swish, tiny ping.
        private static void UiOpen(Sx c)
        {
            float[] b = c.B;
            Osc(b, 0f, 0.17f, TRI, 430f, 1040f, amp: 0.5f, att: 0.004f, tau: 0.07f, curve: 0.7f);
            Noise(b, 0f, 0.15f, ref c.R, BP, 1400f, 4200f, 1.4f, 0.5f, 0.03f, 0.05f, 0.02f);
            Fm(b, 0.10f, 0.15f, 1568f, 2f, 1.0f, 0.04f, 0.32f, 0.001f, 0.05f);
        }

        private static void UiClose(Sx c)
        {
            float[] b = c.B;
            Osc(b, 0f, 0.14f, TRI, 940f, 390f, amp: 0.5f, att: 0.003f, tau: 0.06f, curve: 0.8f);
            Noise(b, 0f, 0.12f, ref c.R, BP, 3600f, 1200f, 1.4f, 0.45f, 0.01f, 0.045f, 0.02f);
            Thump(c, 0.10f, 320f, 170f, 0.7f, 0.026f);
            Noise(b, 0.10f, 0.03f, ref c.R, LP, 1200f, 0f, 0.7f, 0.35f, 0.0005f, 0.01f, 0.01f);
        }

        // Index-tab flick: two quick ticks.
        private static void UiTab(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Osc(b, 0f, 0.03f, SQR, 1400f * p, amp: 0.5f, att: 0.0005f, tau: 0.006f, lp0: 3200f);
            Osc(b, 0.03f, 0.05f, SQR, 1760f * p, amp: 0.55f, att: 0.0005f, tau: 0.010f, lp0: 3600f);
            Osc(b, 0.03f, 0.05f, SINE, 880f * p, amp: 0.3f, att: 0.0005f, tau: 0.014f);
            Noise(b, 0f, 0.006f, ref c.R, BP, 3800f, 0f, 2f, 0.25f, 0.0003f, 0.002f, 0.002f);
        }

        // Chunky lab switch: "ka-chik". Variant 1 runs the pitches the other way (off).
        private static void UiToggle(Sx c)
        {
            float[] b = c.B;
            float f1 = c.V == 0 ? 520f : 780f, f2 = c.V == 0 ? 780f : 520f;
            Noise(b, 0f, 0.01f, ref c.R, BP, 2500f, 0f, 1.5f, 0.5f, 0.0003f, 0.003f, 0.003f);
            Osc(b, 0f, 0.04f, SINE, f1, amp: 0.6f, att: 0.0005f, tau: 0.010f);
            Noise(b, 0.05f, 0.012f, ref c.R, BP, 3400f, 0f, 1.5f, 0.6f, 0.0003f, 0.003f, 0.003f);
            Osc(b, 0.05f, 0.07f, SINE, f2, amp: 0.7f, att: 0.0005f, tau: 0.020f);
            Osc(b, 0.05f, 0.05f, SINE, 210f, 150f, amp: 0.4f, att: 0.0005f, tau: 0.015f);
        }

        // Deadpan "uh-uh" buzzer.
        private static void UiError(Sx c)
        {
            float[] b = c.B;
            Osc(b, 0f, 0.11f, SQR, 196f, 185f, amp: 0.6f, att: 0.003f, rel: 0.015f, pw: 0.3f, lp0: 1700f, q: 1.5f);
            Osc(b, 0f, 0.11f, SQR, 392f, 370f, amp: 0.3f, att: 0.003f, rel: 0.015f, pw: 0.4f, lp0: 2200f);
            Osc(b, 0.145f, 0.16f, SQR, 156f, 147f, amp: 0.65f, att: 0.003f, rel: 0.03f, pw: 0.3f, lp0: 1600f, q: 1.5f);
            Osc(b, 0.145f, 0.16f, SQR, 312f, 294f, amp: 0.3f, att: 0.003f, rel: 0.03f, pw: 0.4f, lp0: 2000f);
        }

        private static void UiConfirm(Sx c)
        {
            float[] b = c.B;
            Fm(b, 0f, 0.13f, 659.3f, 2f, 1.2f, 0.05f, 0.6f, 0.002f, 0.05f);
            Fm(b, 0.085f, 0.26f, 987.8f, 2f, 1.4f, 0.08f, 0.7f, 0.002f, 0.09f);
            Osc(b, 0.085f, 0.2f, SINE, 1975.5f, amp: 0.10f, att: 0.002f, tau: 0.05f);
        }

        // APPROVED. Rubber stamp: dull thunk, inky squish, desk rattle.
        private static void UiStamp(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Thump(c, 0f, 300f * p, 115f * p, 1f, 0.038f);
            Noise(b, 0f, 0.07f, ref c.R, LP, 1500f, 400f, 0.7f, 0.8f, 0.0005f, 0.022f, 0.01f);
            Noise(b, 0.012f, 0.06f, ref c.R, BP, 1900f, 1200f, 1.5f, 0.5f, 0.004f, 0.018f, 0.01f);   // inky squish
            Noise(b, 0.05f, 0.22f, ref c.R, BP, 750f, 520f, 2f, 0.14f, 0.01f, 0.05f, 0.03f);         // desk rattle
        }

        private static void Typewriter(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.02f, ref c.R, BP, 2600f * p, 0f, 2.5f, 0.9f, 0.0003f, 0.005f, 0.004f);
            Osc(b, 0f, 0.025f, SQR, 1250f * p, 700f * p, amp: 0.3f, att: 0.0005f, tau: 0.006f, lp0: 4000f);
            Osc(b, 0f, 0.05f, SINE, 300f * p, 180f * p, amp: 0.45f, att: 0.0005f, tau: 0.012f);
            Noise(b, 0.022f + 0.004f * c.V, 0.014f, ref c.R, BP, 4200f, 0f, 2f, 0.35f, 0.0003f, 0.003f, 0.003f);
            Noise(b, 0.03f, 0.06f, ref c.R, BP, 900f, 0f, 3f, 0.12f, 0.002f, 0.02f, 0.01f);
        }

        private static void Paper(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.24f, ref c.R, BP, 2200f * p, 5200f * p, 0.9f, 0.7f, 0.06f, 0.07f, 0.04f);
            Noise(b, 0f, 0.2f, ref c.R, BP, 900f, 1500f, 1.2f, 0.3f, 0.05f, 0.06f, 0.03f);
            Trem(b, 0f, 0.24f, 46f + 6f * c.V, 0.55f);
            Noise(b, 0.2f, 0.05f, ref c.R, HP, 3500f, 0f, 0.7f, 0.35f, 0.001f, 0.01f, 0.01f);
        }

        // Polite two-note internal-memo chime.
        private static void Notify(Sx c)
        {
            float[] b = c.B;
            Fm(b, 0f, 0.32f, 784f, 3f, 1.3f, 0.08f, 0.55f, 0.002f, 0.12f);
            Fm(b, 0.13f, 0.42f, 1046.5f, 3f, 1.5f, 0.10f, 0.65f, 0.002f, 0.15f);
            Osc(b, 0.13f, 0.3f, SINE, 523.3f, amp: 0.15f, att: 0.004f, tau: 0.1f);
            Echo(b, 0.11f, 0.25f, 0.2f);
        }

        // ================================================================== ECONOMY

        // Resource pop: a plump upward "bloop" with a bright ping on top.
        private static void Collect(Sx c)
        {
            float[] b = c.B;
            // variants step up a major pentatonic (do re mi so), so a burst of pickups plays a little tune
            float p = c.V == 0 ? 1f : c.V == 1 ? 1.1225f : c.V == 2 ? 1.2599f : 1.4983f;
            Osc(b, 0f, 0.10f, SINE, 440f * p, 1175f * p, amp: 0.7f, att: 0.003f, tau: 0.04f, curve: 0.6f);
            Osc(b, 0f, 0.07f, TRI, 220f * p, 587f * p, amp: 0.28f, att: 0.003f, tau: 0.03f, curve: 0.6f);
            Fm(b, 0.05f, 0.125f, 1174.7f * p, 2f, 1.0f, 0.03f, 0.5f, 0.001f, 0.04f);
            Osc(b, 0.05f, 0.125f, SINE, 587.3f * p, amp: 0.16f, att: 0.002f, tau: 0.045f);
            Osc(b, 0.05f, 0.1f, SINE, 2349.3f * p, amp: 0.10f, att: 0.001f, tau: 0.02f);
            Noise(b, 0.045f, 0.006f, ref c.R, BP, 2800f, 0f, 2f, 0.2f, 0.0003f, 0.002f, 0.002f);
        }

        private static void CollectBig(Sx c)
        {
            float[] b = c.B;
            Noise(b, 0f, 0.09f, ref c.R, LP, 2400f, 500f, 0.7f, 0.9f, 0.0005f, 0.025f, 0.01f);
            Thump(c, 0f, 300f, 140f, 0.7f, 0.03f);
            Noise(b, 0.01f, 0.1f, ref c.R, BP, 750f, 0f, 2f, 0.6f, 0.001f, 0.03f, 0.01f);
            float[] notes = { 72f, 76f, 79f, 84f, 88f };
            for (int i = 0; i < notes.Length; i++)
            {
                float t = 0.08f + i * 0.055f;
                float f = Hz(notes[i]);
                Fm(b, t, 0.32f, f, 2f, 1.4f, 0.06f, 0.5f, 0.001f, 0.10f);
                Osc(b, t, 0.2f, SINE, f * 2f, amp: 0.08f, att: 0.001f, tau: 0.05f);
            }
            Noise(b, 0.3f, 0.4f, ref c.R, BP, 6000f, 7500f, 3f, 0.10f, 0.05f, 0.12f, 0.05f);
            Echo(b, 0.11f, 0.25f, 0.22f);
        }

        // Ration-voucher "cha-ching".
        private static void Coin(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.04f, ref c.R, BP, 4800f, 0f, 1.5f, 0.35f, 0.001f, 0.012f, 0.01f);
            Fm(b, 0.03f, 0.15f, 987.8f * p, 3.01f, 1.4f, 0.05f, 0.55f, 0.001f, 0.05f);
            float[] ring = c.Layer();
            Fm(ring, 0.115f, 0.38f, 1318.5f * p, 3.01f, 1.6f, 0.10f, 0.7f, 0.001f, 0.13f);
            Osc(ring, 0.115f, 0.3f, SINE, 2637f * p, amp: 0.12f, att: 0.001f, tau: 0.08f);
            Trem(ring, 0.115f, 0.38f, 23f, 0.3f);
            c.Mix(ring);
        }

        private static void Reward(Sx c)
        {
            float[] b = c.B;
            float[] notes = { 74f, 76f, 78f, 81f, 83f, 86f, 90f };
            for (int i = 0; i < notes.Length; i++)
            {
                float t = i * 0.045f;
                Fm(b, t, 0.22f, Hz(notes[i]), 2f, 1.1f, 0.04f, 0.35f + 0.03f * i, 0.001f, 0.06f);
            }
            Noise(b, 0.05f, 0.55f, ref c.R, BP, 4500f, 7500f, 2f, 0.14f, 0.2f, 0.15f, 0.05f);
            float tc = 0.36f;
            Fm(b, tc, 0.55f, Hz(81f), 2f, 1.5f, 0.12f, 0.45f, 0.002f, 0.2f);
            Fm(b, tc, 0.55f, Hz(86f), 2f, 1.5f, 0.12f, 0.45f, 0.002f, 0.2f);
            Fm(b, tc + 0.03f, 0.55f, Hz(90f), 2f, 1.2f, 0.12f, 0.35f, 0.002f, 0.2f);
            Osc(b, tc, 0.5f, SINE, Hz(62f), amp: 0.25f, att: 0.01f, tau: 0.18f);
            Verb(b, 0.25f, 0.7f, 0.74f);
        }

        // Promotion! Four-note rising arpeggio, square lead doubled by bells, octave on top.
        private static void LevelUp(Sx c)
        {
            float[] b = c.B;
            float[] notes = { 72f, 76f, 79f, 84f };
            for (int i = 0; i < 4; i++)
            {
                float t = i * 0.11f;
                float d = i == 3 ? 0.5f : 0.10f;
                float f = Hz(notes[i]);
                Osc(b, t, d, SQR, f, amp: 0.42f, att: 0.004f, rel: i == 3 ? 0.25f : 0.03f, pw: 0.3f, lp0: 3600f, q: 0.9f,
                    vibHz: 6f, vib: i == 3 ? 0.2f : 0f, vibDelay: 0.15f);
                Fm(b, t, d + 0.2f, f * 2f, 2f, 1.2f, 0.06f, 0.25f, 0.001f, 0.12f);
            }
            Fm(b, 0.33f, 0.7f, Hz(88f), 2f, 1.3f, 0.1f, 0.3f, 0.002f, 0.25f);
            Osc(b, 0.33f, 0.5f, SQR, Hz(60f), amp: 0.3f, att: 0.004f, rel: 0.25f, pw: 0.4f, lp0: 1500f);
            Echo(b, 0.165f, 0.3f, 0.25f);
        }

        // Daily ration jingle: page flip, then a chirpy plucked tune ending on a glock chord.
        private static void Daily(Sx c)
        {
            float[] b = c.B;
            Noise(b, 0f, 0.09f, ref c.R, BP, 2500f, 5000f, 1f, 0.4f, 0.03f, 0.03f, 0.02f);
            float[] notes = { 79f, 76f, 79f, 81f, 84f };
            float[] times = { 0.08f, 0.20f, 0.32f, 0.44f, 0.68f };
            for (int i = 0; i < notes.Length; i++)
            {
                c.Note(I.Pizz, times[i], 0.12f, notes[i], 0.9f);
                c.Note(I.Glock, times[i], 0.10f, notes[i] + 12f, 0.5f);
            }
            c.Note(I.Glock, 0.68f, 0.3f, 88f, 0.6f);
            c.Note(I.Tuba, 0.08f, 0.1f, 48f, 0.45f);
            c.Note(I.Tuba, 0.32f, 0.1f, 55f, 0.45f);
            c.Note(I.Tuba, 0.68f, 0.25f, 48f, 0.5f);
            Verb(b, 0.18f, 0.6f, 0.7f);
        }

        private static void Purchase(Sx c)
        {
            float[] b = c.B;
            Noise(b, 0f, 0.05f, ref c.R, BP, 3000f, 0f, 1.5f, 0.5f, 0.001f, 0.012f, 0.01f);
            Thump(c, 0f, 280f, 140f, 0.8f, 0.03f);
            Fm(b, 0.07f, 0.2f, 1760f, 3.01f, 1.5f, 0.06f, 0.5f, 0.001f, 0.07f);
            Fm(b, 0.15f, 0.40f, 2217.5f, 3.01f, 1.5f, 0.08f, 0.6f, 0.001f, 0.12f);
            Osc(b, 0.15f, 0.3f, SINE, 1108.7f, amp: 0.2f, att: 0.001f, tau: 0.09f);
        }

        // Commendation: the first five notes of the main-theme hook, landing on a bright D chord.
        private static void Achievement(Sx c)
        {
            float[] b = c.B;
            float[] hook = { 74f, 77f, 81f, 80f, 81f };
            for (int i = 0; i < hook.Length; i++)
            {
                float t = i * 0.09f;
                c.Note(I.LeadPulse, t, 0.065f, hook[i], 0.8f);
                c.Note(I.Glock, t, 0.06f, hook[i] + 12f, 0.55f);
            }
            float tc = 0.47f;
            c.Note(I.LeadPulse, tc, 0.5f, 86f, 0.8f);
            c.Note(I.Brass, tc, 0.5f, 66f, 0.5f);
            c.Note(I.Brass, tc, 0.5f, 69f, 0.5f);
            c.Note(I.Brass, tc, 0.5f, 74f, 0.5f);
            c.Note(I.Glock, tc, 0.3f, 90f, 0.6f);
            c.Note(I.Glock, tc + 0.07f, 0.3f, 93f, 0.5f);
            c.Note(I.Glock, tc + 0.14f, 0.3f, 98f, 0.45f);
            c.Note(I.Tuba, tc, 0.4f, 50f, 0.8f);
            Noise(b, tc, 0.6f, ref c.R, BP, 5500f, 7000f, 2f, 0.07f, 0.02f, 0.2f, 0.1f);
            Verb(b, 0.22f, 0.8f, 0.76f);
        }

        // ================================================================== FACILITY

        private static void Knock(Sx c, float t, float f, float amp)
        {
            float[] b = c.B;
            Osc(b, t, 0.08f, SINE, f, f * 0.45f, amp: 0.9f * amp, att: 0.0005f, tau: 0.02f, glide: 0.03f);
            Osc(b, t, 0.03f, TRI, f * 2.1f, amp: 0.2f * amp, att: 0.0005f, tau: 0.008f);
            Noise(b, t, 0.02f, ref c.R, LP, 2500f, 0f, 0.7f, 0.5f * amp, 0.0003f, 0.006f, 0.005f);
        }

        // Two hammer knocks, then a drill whirrs up.
        private static void BuildStart(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Knock(c, 0f, 430f * p, 1f);
            Knock(c, 0.13f, 470f * p, 0.85f);
            float[] l = c.Layer();
            Osc(l, 0.24f, 0.32f, SAW, 95f * p, 270f * p, amp: 0.6f, att: 0.03f, rel: 0.06f, lp0: 1600f, q: 1.5f, curve: 0.7f);
            Noise(l, 0.24f, 0.32f, ref c.R, BP, 2400f, 3600f, 2f, 0.2f, 0.03f, 0f, 0.06f);
            Trem(l, 0.24f, 0.32f, 34f, 0.4f, 52f);
            c.Mix(l);
        }

        // Construction complete: a satisfying low thunk, then a clean major-sixth "ding".
        private static void BuildDone(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Thump(c, 0f, 300f, 105f, 0.95f, 0.05f);
            Noise(b, 0f, 0.08f, ref c.R, LP, 1100f, 320f, 0.7f, 0.7f, 0.0005f, 0.03f, 0.01f);
            Noise(b, 0.004f, 0.02f, ref c.R, BP, 2600f, 0f, 1.5f, 0.3f, 0.0005f, 0.006f, 0.004f);
            float t = 0.115f;
            Fm(b, t, 0.62f, 783.99f * p, 3.5f, 1.6f, 0.12f, 0.46f, 0.0015f, 0.24f, 0.1f);
            Osc(b, t, 0.35f, SINE, 392f * p, amp: 0.18f, att: 0.003f, tau: 0.10f);
            Osc(b, t, 0.3f, TRI, 523.25f * p, amp: 0.10f, att: 0.004f, tau: 0.09f);
            float t2 = t + 0.085f;
            Fm(b, t2, 0.6f, 1318.5f * p, 3.5f, 1.3f, 0.10f, 0.40f, 0.0015f, 0.22f, 0.1f);
            Osc(b, t2, 0.45f, SINE, 2637f * p, amp: 0.06f, att: 0.002f, tau: 0.10f);
            Verb(b, 0.16f, 0.6f, 0.70f);
        }

        private static void UpgradeDone(Sx c)
        {
            float[] b = c.B;
            Osc(b, 0f, 0.32f, SAW, 110f, 660f, amp: 0.4f, att: 0.02f, rel: 0.04f, lp0: 500f, lp1: 4200f, lpTau: 0.25f, q: 1.5f,
                curve: 1.4f);
            Noise(b, 0f, 0.32f, ref c.R, BP, 500f, 4000f, 1.5f, 0.35f, 0.2f, 0f, 0.05f, 1.5f);
            float[] notes = { 72f, 79f, 84f, 88f };
            for (int i = 0; i < 4; i++) c.Note(I.Glock, 0.29f + i * 0.07f, 0.2f, notes[i], 0.8f);
            c.Note(I.Brass, 0.29f, 0.4f, 60f, 0.55f);
            c.Note(I.Brass, 0.29f, 0.4f, 67f, 0.5f);
            c.Note(I.Brass, 0.29f, 0.4f, 76f, 0.5f);
            Verb(b, 0.2f, 0.7f, 0.74f);
        }

        // Shovel bite + gravel.
        private static void Dig(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.16f, ref c.R, BP, 1000f * p, 520f * p, 1.0f, 0.9f, 0.03f, 0.045f, 0.03f);
            Thump(c, 0.02f, 240f, 120f, 0.35f, 0.03f);
            Noise(b, 0f, 0.06f, ref c.R, BP, 3000f, 1800f, 1.5f, 0.35f, 0.01f, 0.02f, 0.01f);
            for (int i = 0; i < 7; i++)
            {
                float t = 0.06f + 0.2f * c.R.Float();
                Noise(b, t, 0.012f, ref c.R, BP, 1800f + 2400f * c.R.Float(), 0f, 2.5f, 0.3f + 0.25f * c.R.Float(), 0.0005f,
                    0.004f, 0.003f);
            }
        }

        // Bunker door: pneumatic hiss, then a heavy clunk with a metallic ring.
        private static void Door(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.42f, ref c.R, BP, 3400f, 2200f, 0.8f, 0.5f, 0.04f, 0.16f, 0.1f);
            Osc(b, 0.05f, 0.38f, SAW, 124f * p, 190f * p, amp: 0.22f, att: 0.05f, rel: 0.05f, lp0: 1100f, q: 1.2f);
            float t = 0.44f;
            Thump(c, t, 240f * p, 85f, 1f, 0.065f);
            Osc(b, t, 0.15f, SQR, 180f * p, 150f, amp: 0.3f, att: 0.001f, tau: 0.04f, lp0: 900f);
            Noise(b, t, 0.08f, ref c.R, LP, 1800f, 500f, 0.7f, 0.6f, 0.0005f, 0.025f, 0.01f);
            Fm(b, t, 0.4f, 310f * p, 2.76f, 2.0f, 0.1f, 0.45f, 0.001f, 0.14f, 0.05f);
            Echo(b, 0.09f, 0.3f, 0.18f, 0.6f);
        }

        private static void Machine(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            for (int i = 0; i < 4; i++)
            {
                float t = i * 0.125f;
                Noise(b, t, 0.09f, ref c.R, BP, 850f, 380f, 0.8f, 0.9f, 0.002f, 0.03f, 0.01f);
                Osc(b, t, 0.1f, SAW, 78f * p, 62f * p, amp: 0.5f, att: 0.003f, tau: 0.035f, lp0: 1300f, q: 1.2f);
                Osc(b, t + 0.06f, 0.04f, SQR, 310f * p, 220f * p, amp: 0.3f, att: 0.002f, tau: 0.012f, lp0: 1600f);
            }
            Osc(b, 0f, 0.6f, SAW, 98f * p, amp: 0.2f, att: 0.03f, rel: 0.1f, lp0: 1400f);
            Svf(b, 0f, 0.66f, HP, 150f, 150f, 0.7f);
            Noise(b, 0.5f, 0.15f, ref c.R, HP, 3500f, 0f, 0.7f, 0.2f, 0.01f, 0.04f, 0.03f);
        }

        private static void Footstep(Sx c)
        {
            float[] b = c.B;
            float p = c.P;
            Noise(b, 0f, 0.09f, ref c.R, BP, 700f * p, 320f, 0.8f, 1f, 0.002f, 0.025f, 0.01f);
            Thump(c, 0f, 230f * p, 120f, 0.5f, 0.02f);
            Noise(b, 0.014f, 0.04f, ref c.R, BP, 2100f * p, 0f, 1.5f, 0.2f, 0.002f, 0.008f, 0.005f);
        }

        // Ratchet, ratchet, ratchet... ting.
        private static void Repair(Sx c)
        {
            float[] b = c.B;
            float[] times = { 0f, 0.09f, 0.17f, 0.24f, 0.30f };
            for (int i = 0; i < times.Length; i++)
            {
                float t = times[i];
                Noise(b, t, 0.02f, ref c.R, BP, 2800f + 150f * i, 0f, 2.5f, 0.7f, 0.0003f, 0.005f, 0.003f);
                Osc(b, t, 0.03f, SQR, 850f + 60f * i, 600f, amp: 0.3f, att: 0.0005f, tau: 0.007f, lp0: 3000f);
            }
            Fm(b, 0.40f, 0.27f, 1318.5f, 2.76f, 1.2f, 0.08f, 0.5f, 0.001f, 0.10f);
            Osc(b, 0.40f, 0.2f, SINE, 2637f, amp: 0.1f, att: 0.001f, tau: 0.05f);
        }

        private static void CraftDone(Sx c)
        {
            float[] b = c.B;
            for (int i = 0; i < 2; i++)
            {
                float t = i * 0.13f;
                Fm(b, t, 0.13f, 880f, 2.76f, 2.5f, 0.04f, 0.55f, 0.001f, 0.045f);
                Noise(b, t, 0.01f, ref c.R, BP, 3000f, 0f, 1.5f, 0.3f, 0.0003f, 0.003f, 0.003f);
                Osc(b, t, 0.06f, SINE, 220f, 150f, amp: 0.3f, att: 0.001f, tau: 0.02f);
            }
            c.Note(I.Glock, 0.29f, 0.3f, 81f, 0.9f);
            c.Note(I.Glock, 0.30f, 0.3f, 85f, 0.7f);
            c.Note(I.Glock, 0.31f, 0.3f, 88f, 0.6f);
            Verb(b, 0.12f, 0.55f, 0.66f);
        }

        // Eureka: a quick lydian run up the glockenspiel into a held, glowing chord.
        private static void ResearchDone(Sx c)
        {
            float[] b = c.B;
            float[] notes = { 72f, 76f, 78f, 79f, 83f, 88f };
            for (int i = 0; i < notes.Length; i++) c.Note(I.Glock, i * 0.06f, 0.12f, notes[i], 0.7f + 0.04f * i);
            float t = 0.40f;
            Osc(b, t, 0.75f, SAW, Hz(72f), amp: 0.16f, att: 0.12f, rel: 0.35f, lp0: 900f, lp1: 2000f, lpTau: 0.3f, det: 10f);
            Osc(b, t, 0.75f, SAW, Hz(79f), amp: 0.14f, att: 0.12f, rel: 0.35f, lp0: 900f, lp1: 2000f, lpTau: 0.3f, det: 10f);
            Osc(b, t, 0.75f, SAW, Hz(76f), amp: 0.12f, att: 0.12f, rel: 0.35f, lp0: 900f, lp1: 2000f, lpTau: 0.3f, det: 10f);
            c.Note(I.Bell, t, 0.3f, 88f, 0.7f);
            c.Note(I.Glock, t + 0.1f, 0.2f, 90f, 0.5f);
            c.Note(I.Glock, t + 0.2f, 0.2f, 95f, 0.45f);
            Noise(b, t, 0.6f, ref c.R, BP, 5500f, 7500f, 2.5f, 0.06f, 0.05f, 0.2f, 0.1f);
            Verb(b, 0.25f, 0.8f, 0.76f);
        }

        // Two-tone siren burst: 6 alternating honks, band-limited so it is urgent rather than painful.
        private static void Alarm(Sx c)
        {
            float[] b = c.B;
            for (int i = 0; i < 6; i++)
            {
                float f = (i & 1) == 0 ? 740f : 587.3f;
                float t = i * 0.2f;
                Osc(b, t, 0.2f, SQR, f * 0.96f, f, amp: 0.6f, att: 0.01f, rel: 0.02f, pw: 0.4f, lp0: 2200f, q: 1.2f, glide: 0.04f);
                Osc(b, t, 0.2f, SAW, f * 0.48f, f * 0.5f, amp: 0.22f, att: 0.01f, rel: 0.02f, lp0: 1200f, glide: 0.04f);
            }
            Trem(b, 0f, 1.2f, 17f, 0.18f);
        }

        private static void Warning(Sx c)
        {
            float[] b = c.B;
            for (int i = 0; i < 3; i++)
            {
                float t = i * 0.15f;
                Osc(b, t, 0.095f, SQR, 880f, amp: 0.6f, att: 0.003f, rel: 0.012f, pw: 0.25f, lp0: 3000f, q: 1f);
                Osc(b, t, 0.095f, SINE, 440f, amp: 0.25f, att: 0.003f, rel: 0.012f);
            }
        }

        private static void PowerDown(Sx c)
        {
            float[] b = c.B;
            float[] l = c.Layer();
            Osc(l, 0f, 0.92f, SAW, 430f, 48f, amp: 0.7f, att: 0.01f, rel: 0.2f, lp0: 3200f, lp1: 220f, lpTau: 0.35f, q: 2f,
                curve: 1.4f);
            Osc(l, 0f, 0.92f, SQR, 645f, 72f, amp: 0.2f, att: 0.01f, rel: 0.3f, lp0: 2000f, lp1: 300f, lpTau: 0.3f, curve: 1.4f);
            Trem(l, 0f, 0.92f, 30f, 0.4f, 4f);
            c.Mix(l);
            Noise(b, 0.9f, 0.02f, ref c.R, BP, 2500f, 0f, 1.5f, 0.5f, 0.0003f, 0.005f, 0.004f);
            Osc(b, 0.9f, 0.1f, SINE, 170f, 90f, amp: 0.6f, att: 0.001f, tau: 0.025f);
        }

        private static void PowerUp(Sx c)
        {
            float[] b = c.B;
            float[] l = c.Layer();
            Osc(l, 0f, 0.72f, SAW, 55f, 523f, amp: 0.6f, att: 0.05f, rel: 0.12f, lp0: 300f, lp1: 3600f, lpTau: 0.45f, q: 2f,
                curve: 1.6f);
            Osc(l, 0f, 0.72f, SQR, 82f, 784f, amp: 0.15f, att: 0.05f, rel: 0.12f, lp0: 400f, lp1: 3000f, lpTau: 0.45f,
                curve: 1.6f);
            Trem(l, 0f, 0.72f, 6f, 0.35f, 30f);
            c.Mix(l);
            Osc(b, 0.62f, 0.45f, SINE, 523f, amp: 0.3f, att: 0.06f, rel: 0.3f);
            Osc(b, 0.62f, 0.45f, SINE, 784f, amp: 0.15f, att: 0.06f, rel: 0.3f);
            Fm(b, 0.70f, 0.38f, 1568f, 2f, 1.3f, 0.08f, 0.4f, 0.001f, 0.12f);
        }
    }
}
