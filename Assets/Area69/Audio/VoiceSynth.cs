using System;
using System.Collections.Generic;
using static Area69.Synth.Dsp;

namespace Area69.Synth
{
    /// <summary>
    /// Synthetic "voices". None of them is intelligible speech: they are speech-SHAPED babble, driven by the text or
    /// by a seed, so every character has a consistent, recognisable voice with no recorded audio at all.
    /// </summary>
    public static class VoiceSynth
    {
        // ================================================================== DAVE

        private struct Seg
        {
            public bool Pause;
            public float Dur;
            public int Vowel, Vowel2;   // formant set; Vowel2 >= 0 => diphthong glide
            public int Onset;           // 0 none, 1 plosive, 2 fricative, 3 nasal/liquid
            public float Semi;          // pitch offset in semitones
            public float Glide;         // pitch movement across the syllable, semitones
            public float Amp;
            public int Sentence;
            public bool WordStart;
        }

        // F1, F2, F3 for a, e, i, o, u, schwa, nasal
        private static readonly float[] Formants =
        {
            730f, 1090f, 2440f,
            530f, 1840f, 2480f,
            290f, 2250f, 2890f,
            500f, 880f, 2400f,
            330f, 870f, 2240f,
            500f, 1500f, 2500f,
            250f, 1100f, 2300f
        };

        private static readonly float[] VowelDur = { 0.068f, 0.060f, 0.056f, 0.070f, 0.064f, 0.058f };

        private static int VowelIndex(char c)
        {
            switch (c)
            {
                case 'a': return 0;
                case 'e': return 1;
                case 'i': return 2;
                case 'y': return 2;
                case 'o': return 3;
                case 'u': return 4;
                default: return -1;
            }
        }

        private static int OnsetClass(char c)
        {
            switch (c)
            {
                case 'p': case 't': case 'k': case 'b': case 'd': case 'g': case 'c': case 'q':
                    return 1;
                case 's': case 'z': case 'f': case 'v': case 'h': case 'x': case 'j':
                    return 2;
                case 'm': case 'n': case 'l': case 'r': case 'w':
                    return 3;
                default:
                    return 0;
            }
        }

        private static void AddWord(List<Seg> segs, string w, int sentence)
        {
            int n = w.Length;
            if (n == 0) return;
            int first = segs.Count;
            if (w[0] >= '0' && w[0] <= '9')
            {
                for (int i = 0; i < n && i < 6; i++)
                {
                    int dgt = w[i] - '0';
                    segs.Add(new Seg
                    {
                        Dur = VowelDur[dgt % 5], Vowel = dgt % 5, Vowel2 = -1, Onset = (dgt % 3) + 1, Amp = 1f,
                        Sentence = sentence, WordStart = i == 0
                    });
                }
                return;
            }
            int k = 0;
            char lastCons = '\0';
            while (k < n)
            {
                char c = w[k];
                int v = VowelIndex(c);
                if (c == 'y' && k == 0) v = -1;
                if (v < 0)
                {
                    lastCons = c;
                    k++;
                    continue;
                }
                int v2 = -1;
                int k2 = k + 1;
                while (k2 < n && VowelIndex(w[k2]) >= 0)
                {
                    if (v2 < 0) v2 = VowelIndex(w[k2]);
                    k2++;
                }
                // silent final 'e' ("cake", "fire")
                bool silentE = c == 'e' && k == n - 1 && segs.Count > first && k > 0 && VowelIndex(w[k - 1]) < 0 && n > 2;
                if (!silentE)
                {
                    if (v2 == v) v2 = -1;
                    segs.Add(new Seg
                    {
                        Dur = VowelDur[v] + (v2 >= 0 ? 0.008f : 0f), Vowel = v, Vowel2 = v2, Onset = OnsetClass(lastCons),
                        Amp = 1f, Sentence = sentence, WordStart = segs.Count == first
                    });
                }
                lastCons = '\0';
                k = k2;
            }
            if (segs.Count == first)
            {
                // no vowels at all ("hmm", "DNA" spelled "dn"): one neutral syllable
                segs.Add(new Seg
                {
                    Dur = 0.062f, Vowel = 5, Vowel2 = -1, Onset = OnsetClass(w[0]), Amp = 1f, Sentence = sentence,
                    WordStart = true
                });
            }
            else if (segs.Count - first >= 2)
            {
                Seg s0 = segs[first];
                s0.Semi += 1f;
                s0.Amp = 1.12f;
                segs[first] = s0;
            }
        }

        /// <summary>
        /// DAVE, the facility AI: a calm, dry, slightly ring-modulated baritone babble. One formant-filtered syllable
        /// per syllable-ish chunk of the text; pitch falls on '.', rises on '?', jumps on '!'; commas and full stops
        /// pause. Deterministic for a given text.
        /// </summary>
        public static PcmClip Dave(string text, float maxSeconds = 4f)
        {
            if (text == null) text = "";
            if (!(maxSeconds > 0.15f)) maxSeconds = 0.15f;
            if (maxSeconds > 20f) maxSeconds = 20f;
            Rng rng = new Rng(Rng.Hash(text) ^ 0xDA7E0069u);

            // ---- 1. text -> segments
            List<Seg> segs = new List<Seg>(64);
            List<char> ends = new List<char>(8);     // terminal punctuation per sentence
            int sentence = 0;
            System.Text.StringBuilder word = new System.Text.StringBuilder(16);
            int sylInSentence = 0;
            for (int i = 0; i <= text.Length; i++)
            {
                char c = i < text.Length ? char.ToLowerInvariant(text[i]) : '\n';
                bool letter = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
                if (letter)
                {
                    word.Append(c);
                    continue;
                }
                if (c == '\'' && word.Length > 0) continue;   // don't -> dont
                if (word.Length > 0)
                {
                    int before = segs.Count;
                    AddWord(segs, word.ToString(), sentence);
                    sylInSentence += segs.Count - before;
                    word.Length = 0;
                    segs.Add(new Seg { Pause = true, Dur = 0.028f, Sentence = sentence });
                }
                if (c == ',' || c == ';' || c == ':')
                    segs.Add(new Seg { Pause = true, Dur = 0.09f, Sentence = sentence });
                else if (c == '-' || c == '(' || c == ')')
                    segs.Add(new Seg { Pause = true, Dur = 0.05f, Sentence = sentence });
                else if (c == '.' || c == '!' || c == '?' || (c == '\n' && i < text.Length))
                {
                    if (sylInSentence > 0)
                    {
                        ends.Add(c == '\n' ? '.' : c);
                        sentence++;
                        sylInSentence = 0;
                        segs.Add(new Seg { Pause = true, Dur = 0.17f, Sentence = sentence });
                    }
                    else if (ends.Count > 0 && c != '.' && c != '\n')
                    {
                        ends[ends.Count - 1] = c;   // "?!" / "..." -> last mark wins
                    }
                }
            }
            if (sylInSentence > 0) ends.Add('.');
            bool any = false;
            for (int i = 0; i < segs.Count; i++) if (!segs[i].Pause) { any = true; break; }
            if (!any)
            {
                segs.Clear();
                ends.Clear();
                segs.Add(new Seg { Dur = 0.07f, Vowel = 5, Vowel2 = -1, Onset = 3, Amp = 1f, Sentence = 0, WordStart = true });
                ends.Add('.');
            }
            // trim trailing pauses
            while (segs.Count > 0 && segs[segs.Count - 1].Pause) segs.RemoveAt(segs.Count - 1);

            // ---- 2. prosody: declination + punctuation contours
            int sCount = ends.Count;
            int[] total = new int[sCount + 1];
            for (int i = 0; i < segs.Count; i++) if (!segs[i].Pause && segs[i].Sentence <= sCount) total[segs[i].Sentence]++;
            int[] seen = new int[sCount + 1];
            for (int i = 0; i < segs.Count; i++)
            {
                Seg s = segs[i];
                if (s.Pause) continue;
                int sn = Math.Min(s.Sentence, sCount - 1);
                if (sn < 0) sn = 0;
                int n = Math.Max(1, total[s.Sentence]);
                int idx = seen[s.Sentence]++;
                int fromEnd = n - 1 - idx;
                float u = n > 1 ? (float)idx / (n - 1) : 1f;
                char end = sn < ends.Count ? ends[sn] : '.';
                float semi = s.Semi + 2f - 2f * u;                 // gentle declination
                if (fromEnd > 1 && idx > 0) semi += rng.Int(3) - 1; // robotic semitone jitter mid-sentence
                float glide = 0f;
                float dur = s.Dur;
                if (end == '?')
                {
                    if (fromEnd == 0) { semi += 4f; glide = 3f; dur += 0.012f; }
                    else if (fromEnd == 1) semi += 1f;
                }
                else if (end == '!')
                {
                    semi += 2f;
                    if (fromEnd == 0) { semi += 4f; glide = -4f; dur += 0.012f; s.Amp *= 1.15f; }
                }
                else
                {
                    if (fromEnd == 0) { semi -= 3f; glide = -1.5f; dur += 0.010f; }
                    else if (fromEnd == 1) semi -= 1f;
                }
                if (dur < 0.055f) dur = 0.055f;
                if (dur > 0.080f) dur = 0.080f;
                s.Semi = semi;
                s.Glide = glide;
                s.Dur = dur;
                segs[i] = s;
            }

            // ---- 3. render
            float totalSec = 0.05f;
            for (int i = 0; i < segs.Count; i++) totalSec += segs[i].Dur;
            if (totalSec > maxSeconds) totalSec = maxSeconds;
            int len = Math.Max(64, (int)(totalSec * SR));
            float[] b = new float[len];

            const float baseHz = 104f;
            const float ringHz = 58f;
            float ph = 0f, rph = 0f;
            float f1 = 500f, f2 = 1500f, f3 = 2500f;
            float amp = 0f, nAmp = 0f;
            float s1a = 0f, s1b = 0f, s2a = 0f, s2b = 0f, s3a = 0f, s3b = 0f;
            float aAmp = 1f - MathF.Exp(-1f / (0.003f * SR));
            const float k1 = 1f / 5f, k2 = 1f / 7f, k3 = 1f / 8f;
            int pos = 0;
            for (int si = 0; si < segs.Count && pos < len; si++)
            {
                Seg s = segs[si];
                int n = (int)(s.Dur * SR);
                float t1 = Formants[s.Vowel * 3], t2 = Formants[s.Vowel * 3 + 1], t3 = Formants[s.Vowel * 3 + 2];
                float d1 = t1, d2 = t2, d3 = t3;
                if (!s.Pause && s.Vowel2 >= 0)
                {
                    d1 = Formants[s.Vowel2 * 3];
                    d2 = Formants[s.Vowel2 * 3 + 1];
                    d3 = Formants[s.Vowel2 * 3 + 2];
                }
                int i = 0;
                while (i < n && pos < len)
                {
                    int end = Math.Min(n, i + 16);
                    float ts = i * Inv;
                    float u = (float)i / n;
                    float tgtAmp = 0f, tgtNoise = 0f;
                    float c1 = f1, c2 = f2, c3 = f3;
                    float inc = baseHz * Inv;
                    if (!s.Pause)
                    {
                        c1 = t1 + (d1 - t1) * u;
                        c2 = t2 + (d2 - t2) * u;
                        c3 = t3 + (d3 - t3) * u;
                        tgtAmp = s.Amp;
                        if (s.Onset == 1)
                        {
                            if (ts < 0.011f) tgtAmp = 0f;
                            else if (ts < 0.017f) tgtNoise = 0.55f;
                        }
                        else if (s.Onset == 2)
                        {
                            if (ts < 0.022f) { tgtAmp = 0.12f; tgtNoise = 0.40f; }
                        }
                        else if (s.Onset == 3)
                        {
                            if (ts < 0.020f) { c1 = Formants[18]; c2 = Formants[19]; c3 = Formants[20]; tgtAmp *= 0.55f; }
                        }
                        if (ts > s.Dur - 0.011f) tgtAmp *= 0.35f;
                        inc = baseHz * Semis(MathF.Round(s.Semi) + s.Glide * u) * Inv;
                    }
                    f1 += (c1 - f1) * 0.09f;
                    f2 += (c2 - f2) * 0.09f;
                    f3 += (c3 - f3) * 0.09f;
                    float g1 = MathF.Tan(Pi * f1 * Inv), g2 = MathF.Tan(Pi * f2 * Inv), g3 = MathF.Tan(Pi * f3 * Inv);
                    float a11 = 1f / (1f + g1 * (g1 + k1)), a12 = g1 * a11, a13 = g1 * a12;
                    float a21 = 1f / (1f + g2 * (g2 + k2)), a22 = g2 * a21, a23 = g2 * a22;
                    float a31 = 1f / (1f + g3 * (g3 + k3)), a32 = g3 * a31, a33 = g3 * a32;
                    for (; i < end && pos < len; i++)
                    {
                        amp += (tgtAmp - amp) * aAmp;
                        nAmp += (tgtNoise - nAmp) * aAmp * 2f;
                        float src = 0.6f * Wv(SQR, ph, inc, 0.18f) + 0.45f * Wv(SAW, ph, inc, 0.5f);
                        ph += inc;
                        if (ph >= 1f) ph -= 1f;
                        rph += ringHz * Inv;
                        if (rph >= 1f) rph -= 1f;
                        src *= 0.68f + 0.32f * Sin(rph);
                        float x = src * amp + rng.Bi() * nAmp;

                        float v3 = x - s1b;
                        float v1 = a11 * s1a + a12 * v3;
                        float v2 = s1b + a12 * s1a + a13 * v3;
                        s1a = 2f * v1 - s1a;
                        s1b = 2f * v2 - s1b;
                        float y = v1 * k1 * 2.2f;

                        v3 = x - s2b;
                        v1 = a21 * s2a + a22 * v3;
                        v2 = s2b + a22 * s2a + a23 * v3;
                        s2a = 2f * v1 - s2a;
                        s2b = 2f * v2 - s2b;
                        y += v1 * k2 * 2.2f;

                        v3 = x - s3b;
                        v1 = a31 * s3a + a32 * v3;
                        v2 = s3b + a32 * s3a + a33 * v3;
                        s3a = 2f * v1 - s3a;
                        s3b = 2f * v2 - s3b;
                        y += v1 * k3 * 1.2f;

                        b[pos++] = y + x * 0.06f;
                    }
                }
            }
            Hp1(b, 110f);
            Lp1(b, 5200f);
            // gentle saturation: evens out syllable loudness and adds a little vocoder grit
            float pk = 1e-6f;
            for (int i = 0; i < b.Length; i++)
            {
                float a = Math.Abs(b[i]);
                if (a > pk) pk = a;
            }
            float pre = 1.7f / pk;
            for (int i = 0; i < b.Length; i++) b[i] = Tanh(b[i] * pre);
            Finish(b, 0.003f, 0.02f, 0.9f, 0.26f);
            return new PcmClip { Id = "dave", Samples = b, SampleRate = SR, Channels = 1, Loop = false };
        }

        // ================================================================== ALIENS

        private static readonly string[] Timbres = { "squeak", "growl", "gurgle", "honk", "chirp", "drone", "scream", "buzz" };
        private static readonly float[] TimbreHz = { 950f, 95f, 240f, 290f, 1500f, 150f, 780f, 175f };
        private static readonly float[] TimbreDurLo = { 0.07f, 0.20f, 0.14f, 0.13f, 0.06f, 0.32f, 0.30f, 0.12f };
        private static readonly float[] TimbreDurHi = { 0.13f, 0.34f, 0.24f, 0.24f, 0.11f, 0.50f, 0.55f, 0.22f };
        private static readonly float[] TimbreGap = { 0.03f, 0.05f, 0.04f, 0.05f, 0.035f, -0.06f, 0.06f, 0.04f };

        /// <summary>
        /// Alien creature gibberish. seed picks the individual voice; pitch 0.5 (huge) .. 2.0 (tiny); timbre is one of
        /// squeak, growl, gurgle, honk, chirp, drone, scream, buzz (unknown names pick one from the seed);
        /// mood -1 (angry: falling, harsher) .. +1 (happy: rising, bouncier).
        /// </summary>
        public static PcmClip Alien(uint seed, int syllables, float pitch, string timbre, float mood = 0f)
        {
            if (syllables < 1) syllables = 1;
            if (syllables > 24) syllables = 24;
            if (!(pitch >= 0.5f)) pitch = 0.5f;
            if (pitch > 2f) pitch = 2f;
            if (!(mood >= -1f)) mood = -1f;
            if (mood > 1f) mood = 1f;
            int tk = -1;
            for (int i = 0; i < Timbres.Length; i++) if (Timbres[i] == timbre) { tk = i; break; }
            if (tk < 0) tk = (int)((seed ^ Rng.Hash(timbre)) % (uint)Timbres.Length);

            Rng r = new Rng(seed * 2654435761u + (uint)tk * 977u + 13u);
            float anger = mood < 0f ? -mood : 0f;
            float joy = mood > 0f ? mood : 0f;

            // the individual's character
            float voiceShift = r.Range(-2.5f, 2.5f);
            float speed = r.Range(0.88f, 1.14f) * MathF.Pow(pitch, -0.45f) * (1f + 0.12f * anger - 0.14f * joy);
            float vibHz = r.Range(0.85f, 1.2f);
            float formShift = r.Range(0.85f, 1.2f) * MathF.Pow(pitch, 0.5f);
            float baseHz = TimbreHz[tk] * pitch * Semis(voiceShift) * (1f - 0.08f * anger + 0.06f * joy);

            // plan
            float[] st = new float[syllables], sd = new float[syllables], n0 = new float[syllables], n1 = new float[syllables];
            float t = 0.005f;
            float note = r.Range(-1f, 2f);
            for (int i = 0; i < syllables; i++)
            {
                float u = syllables > 1 ? (float)i / (syllables - 1) : 0.5f;
                float d = r.Range(TimbreDurLo[tk], TimbreDurHi[tk]) * speed;
                if (i == syllables - 1) d *= 1.25f;
                note += r.Range(-2.5f, 2.5f);
                if (note > 5f) note -= 3f;
                if (note < -4f) note += 3f;
                float arc = mood * 3f * (u - 0.5f);
                float bend = r.Range(-2f, 2f) + joy * r.Range(2f, 5f) - anger * r.Range(2f, 6f);
                st[i] = t;
                sd[i] = d;
                n0[i] = note + arc;
                n1[i] = note + arc + bend;
                t += d + TimbreGap[tk] * speed;
                if (TimbreGap[tk] > 0f && r.Float() < 0.18f && i < syllables - 1) t += 0.07f * speed;   // breath
            }
            float total = st[syllables - 1] + sd[syllables - 1] + 0.06f;
            if (total > 10f) total = 10f;
            float[] b = new float[(int)(total * SR)];
            float[] lay = tk == 1 ? new float[b.Length] : null;

            for (int i = 0; i < syllables; i++)
            {
                float f0 = baseHz * Semis(n0[i]);
                float f1 = baseHz * Semis(n1[i]);
                // keep tiny squeakers out of the piercing range
                if (f0 > 1700f) f0 = 1700f + (f0 - 1700f) * 0.25f;
                if (f1 > 1700f) f1 = 1700f + (f1 - 1700f) * 0.25f;
                float ts = st[i], d = sd[i];
                float a = 0.8f + 0.2f * r.Float();
                switch (tk)
                {
                    case 0: // squeak
                    {
                        Osc(b, ts, d, SINE, f0, f1 * 1.35f, amp: 0.8f * a, att: 0.008f, rel: 0.025f, curve: 0.6f,
                            vibHz: 22f * vibHz, vib: 0.35f, vibDelay: d * 0.4f);
                        Osc(b, ts, d, TRI, f0 * 2f, f1 * 2.7f, amp: 0.10f * a, att: 0.008f, rel: 0.025f, curve: 0.6f);
                        if (anger > 0f)
                            Osc(b, ts, d, SQR, f0, f1 * 1.35f, amp: 0.25f * anger * a, att: 0.006f, rel: 0.02f, pw: 0.3f,
                                curve: 0.6f, lp0: 4500f);
                        break;
                    }
                    case 1: // growl
                    {
                        // low rumble (kept modest: phone speakers cannot play it) ...
                        Osc(b, ts, d, SAW, f0, f1, amp: 0.32f * a, att: 0.03f, rel: 0.07f, lp0: 500f * formShift,
                            lp1: 1100f * formShift, lpTau: d * 0.5f, q: 1.2f, det: 19f);
                        // ... plus a throat formant that carries the character
                        Osc(lay, ts, d, SAW, f0, f1, amp: 0.8f * a, att: 0.03f, rel: 0.07f, det: 23f,
                            drive: 0.4f + 0.5f * anger);
                        Osc(lay, ts, d, SQR, f0 * 2f, f1 * 2f, amp: 0.3f * a, att: 0.03f, rel: 0.07f, pw: 0.3f);
                        Noise(lay, ts, d, ref r, WHITE, 1000f, 0f, 1f, 0.25f * a, 0.03f, 0f, 0.07f);
                        Svf(lay, ts, d, BP, 620f * formShift, 980f * formShift, 1.6f);
                        Trem(lay, ts, d, r.Range(26f, 38f), 0.6f + 0.25f * anger);
                        MixRegion(lay, b, ts, d, 1.5f);
                        break;
                    }
                    case 2: // gurgle
                    {
                        float vh = r.Range(17f, 26f) * vibHz, vd = r.Range(2.5f, 4f);
                        float hm = 280f / Math.Max(f0, 60f);          // lower voices get more harmonics
                        if (hm < 0.25f) hm = 0.25f; else if (hm > 1.2f) hm = 1.2f;
                        float fund = f0 < 260f ? Math.Max(0.35f, f0 / 260f) : 1f;
                        Osc(b, ts, d, SINE, f0, f1, amp: 0.6f * fund * a, att: 0.012f, rel: 0.04f, vibHz: vh, vib: vd);
                        Osc(b, ts, d, SINE, f0 * 2f, f1 * 2f, amp: 0.40f * hm * a, att: 0.012f, rel: 0.04f, vibHz: vh, vib: vd);
                        Osc(b, ts, d, TRI, f0 * 3f, f1 * 3f, amp: 0.25f * hm * a, att: 0.012f, rel: 0.04f, vibHz: vh, vib: vd);
                        Noise(b, ts, d, ref r, BP, 700f * formShift, 0f, 1.2f, 0.2f * a, 0.02f, 0f, 0.04f);
                        int nb = 2 + r.Int(3);
                        for (int k = 0; k < nb; k++)
                        {
                            float fb = Math.Max(f0 * r.Range(1.6f, 3.2f), 330f);
                            Osc(b, ts + d * r.Float() * 0.8f, 0.06f, SINE, fb, fb * 2f, amp: 0.3f * a, att: 0.005f, tau: 0.025f,
                                curve: 1.5f);
                        }
                        break;
                    }
                    case 3: // honk
                    {
                        Osc(b, ts, d, SQR, f0, f1 * 0.94f, amp: 0.6f * a, att: 0.012f, rel: 0.04f, pw: 0.28f, curve: 2.5f);
                        Osc(b, ts, d, SQR, f0 * 1.26f, f1 * 1.18f, amp: 0.35f * a, att: 0.012f, rel: 0.04f, pw: 0.3f, curve: 2.5f);
                        Osc(b, ts, d, SAW, f0 * 2f, f1 * 1.88f, amp: 0.2f * a, att: 0.012f, rel: 0.04f, curve: 2.5f);
                        Svf(b, ts, d, BP, 1000f * formShift, 880f * formShift, 2.0f);
                        if (joy > 0.3f) Trem(b, ts, d, 2f / d, 0.9f);   // happy double-toot
                        break;
                    }
                    case 4: // chirp
                    {
                        float h = d * 0.5f;
                        float up = anger > 0.3f ? 0.6f : 1.6f;
                        Osc(b, ts, h, SINE, f0, f0 * up, amp: 0.7f * a, att: 0.004f, tau: h * 0.6f, rel: 0.01f, curve: 0.5f);
                        Osc(b, ts + h, h, SINE, f1 * 1.12f, f1 * 1.12f * up, amp: 0.8f * a, att: 0.004f, tau: h * 0.7f,
                            rel: 0.01f, curve: 0.5f);
                        Osc(b, ts, d, TRI, f0 * 0.5f, f1 * 0.5f * up, amp: 0.10f * a + 0.2f * anger, att: 0.004f, rel: 0.01f);
                        break;
                    }
                    case 5: // drone
                    {
                        Wob(b, ts, d, f0 * 2f, f1 * 2f, 0.45f * a, 0.07f, 0.12f, r.Range(4f, 7f) * vibHz, 0.6f,
                            (i & 1) == 0 ? 1.5f : 0.5f, 0.5f);
                        Osc(b, ts, d, SAW, f0, f1, amp: 0.35f * a, att: 0.08f, rel: 0.12f, lp0: 700f * formShift,
                            lp1: 1400f * formShift, lpTau: d * 0.5f, q: 1.8f, det: 12f, drive: 0.3f * anger);
                        Osc(b, ts, d, SINE, f0 * 4.02f, f1 * 4.02f, amp: 0.10f * a, att: 0.08f, rel: 0.12f, vibHz: 5f, vib: 0.4f);
                        break;
                    }
                    case 6: // scream
                    {
                        float h = d * (0.3f + 0.2f * r.Float());
                        float top = Math.Max(f0, f1) * (1.35f + 0.2f * anger);
                        Osc(b, ts, h, SAW, f0, top, amp: 0.6f * a, att: 0.012f, rel: 0.004f, curve: 0.6f, vibHz: 13f * vibHz,
                            vib: 0.5f);
                        Osc(b, ts + h - 0.004f, d - h + 0.004f, SAW, top, f1 * 0.8f, amp: 0.6f * a, att: 0.004f, rel: d * 0.3f,
                            curve: 1.8f, vibHz: 15f * vibHz, vib: 0.9f + 0.6f * anger);
                        Osc(b, ts, d, SQR, f0 * 1.5f, f1 * 1.2f, amp: 0.18f * a, att: 0.02f, rel: d * 0.3f, pw: 0.3f, vibHz: 14f,
                            vib: 0.9f);
                        Noise(b, ts, d, ref r, BP, 2200f, 2700f, 1f, 0.22f * a, 0.03f, 0f, d * 0.3f);
                        Svf(b, ts, d, BP, 1500f * formShift, 2200f * formShift, 1.3f);
                        break;
                    }
                    default: // buzz
                    {
                        Osc(b, ts, d, SQR, f0, f1, amp: 0.55f * a, att: 0.008f, rel: 0.03f, pw: 0.12f);
                        Osc(b, ts, d, SAW, f0 * 1.012f, f1 * 1.012f, amp: 0.4f * a, att: 0.008f, rel: 0.03f);
                        Svf(b, ts, d, BP, 1500f * formShift, 1900f * formShift, 1.0f);
                        Trem(b, ts, d, r.Range(52f, 88f) * (1f - 0.25f * anger), 0.8f);
                        break;
                    }
                }
            }
            if (tk == 3 || tk == 6 || tk == 7)
            {
                // band-passed voices lose level: bring them back up before the shared output stage
                for (int i = 0; i < b.Length; i++) b[i] *= 2.5f;
            }
            // big voices: trade inaudible sub for the harmonics the drive stage makes from it
            if (baseHz < 150f) Hp1(b, 150f);
            if (anger > 0f) Drive(b, 1f + 1.4f * anger);
            if (baseHz < 150f) Hp1(b, 170f);
            Lp1(b, 7000f);
            Finish(b, 0.003f, 0.03f, 0.9f, 0.28f);
            return new PcmClip { Id = "alien_" + Timbres[tk], Samples = b, SampleRate = SR, Channels = 1, Loop = false };
        }

        /// <summary>Add a region of a scratch layer into the output and clear it.</summary>
        private static void MixRegion(float[] src, float[] dst, float t, float d, float gain)
        {
            int a = Math.Max(0, (int)(t * SR) - 2);
            int e = Math.Min(src.Length, (int)((t + d) * SR) + 4);
            for (int i = a; i < e; i++)
            {
                dst[i] += src[i] * gain;
                src[i] = 0f;
            }
        }

        // ================================================================== ROBOT

        private static readonly int[] RobotScale = { 0, 2, 4, 7, 9, 12, 14, 16 };
        private static readonly float[] RobotVowel = { 700f, 1150f, 1800f, 2400f, 950f };

        /// <summary>Robot babble: clipped pentatonic beeps with a moving formant, bit-crushed to 8 kHz / 5 bits.</summary>
        public static PcmClip Robot(uint seed, int syllables, float pitch = 1f)
        {
            if (syllables < 1) syllables = 1;
            if (syllables > 32) syllables = 32;
            if (!(pitch >= 0.5f)) pitch = 0.5f;
            if (pitch > 2f) pitch = 2f;
            Rng r = new Rng(seed * 2246822519u + 0x0B07u);
            float baseHz = 392f * pitch * Semis(r.Int(5) - 2);
            bool question = r.Float() < 0.35f;
            float speed = r.Range(0.9f, 1.15f);

            float[] st = new float[syllables], sd = new float[syllables];
            int[] deg = new int[syllables];
            float t = 0.004f;
            int dg = 2 + r.Int(3);
            int wordLeft = 2 + r.Int(4);
            for (int i = 0; i < syllables; i++)
            {
                float d = r.Range(0.05f, 0.09f) * speed;
                dg += r.Int(5) - 2;
                if (dg < 0) dg = 1;
                if (dg >= RobotScale.Length) dg = RobotScale.Length - 2;
                st[i] = t;
                sd[i] = d;
                deg[i] = dg;
                t += d + 0.012f;
                if (--wordLeft == 0 && i < syllables - 1)
                {
                    t += 0.07f * speed;
                    wordLeft = 2 + r.Int(4);
                }
            }
            float total = st[syllables - 1] + sd[syllables - 1] + 0.04f;
            float[] b = new float[(int)(total * SR)];
            float prevVowel = RobotVowel[r.Int(RobotVowel.Length)];
            for (int i = 0; i < syllables; i++)
            {
                float f = baseHz * Semis(RobotScale[deg[i]]);
                float ts = st[i], d = sd[i];
                bool last = i == syllables - 1;
                float fEnd = f;
                if (last) { fEnd = question ? f * 1.5f : f * 0.75f; d *= 1.3f; }
                float pw = (i % 3 == 0) ? 0.25f : 0.5f;
                if (!last && r.Float() < 0.25f)
                {
                    // double blip
                    float h = d * 0.5f;
                    float f2 = baseHz * Semis(RobotScale[Math.Min(RobotScale.Length - 1, deg[i] + 2)]);
                    Osc(b, ts, h - 0.004f, SQR, f, amp: 0.6f, att: 0.002f, rel: 0.006f, pw: pw);
                    Osc(b, ts + h, h, SQR, f2, amp: 0.6f, att: 0.002f, rel: 0.008f, pw: pw);
                }
                else
                {
                    Osc(b, ts, d, SQR, f, fEnd, amp: 0.6f, att: 0.002f, rel: 0.01f, pw: pw, curve: 1.5f);
                }
                Osc(b, ts, d, SINE, f * 0.5f, fEnd * 0.5f, amp: 0.25f, att: 0.002f, rel: 0.01f, curve: 1.5f);
                float vowel = RobotVowel[r.Int(RobotVowel.Length)];
                // moving formant: one swept band-pass per syllable, from the previous "vowel" to a new one
                Svf(b, ts, d, BP, prevVowel, vowel, 0.9f);
                prevVowel = vowel;
            }
            for (int i = 0; i < b.Length; i++) b[i] *= 1.8f;
            Crush(b, 5f, 4);
            Lp1(b, 6000f);
            Finish(b, 0.002f, 0.015f, 0.9f, 0.26f);
            return new PcmClip { Id = "robot", Samples = b, SampleRate = SR, Channels = 1, Loop = false };
        }
    }
}
