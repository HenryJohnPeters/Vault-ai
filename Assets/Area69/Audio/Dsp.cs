using System;

namespace Area69.Synth
{
    /// <summary>Small deterministic PRNG (xorshift32). A value type: pass by ref, never share between threads.</summary>
    internal struct Rng
    {
        private uint _s;

        public Rng(uint seed)
        {
            // Scramble so that neighbouring seeds give unrelated streams.
            uint z = seed + 0x9E3779B9u;
            z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
            z = (z ^ (z >> 13)) * 0xC2B2AE35u;
            z ^= z >> 16;
            _s = z == 0u ? 0xA3C59AC3u : z;
        }

        public uint Next()
        {
            uint x = _s;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _s = x;
            return x;
        }

        /// <summary>[0, 1)</summary>
        public float Float() { return (Next() >> 8) * (1f / 16777216f); }

        /// <summary>[-1, 1)</summary>
        public float Bi() { return (Next() >> 8) * (1f / 8388608f) - 1f; }

        public float Range(float a, float b) { return a + (b - a) * Float(); }

        public int Int(int n) { return n <= 1 ? 0 : (int)(Next() % (uint)n); }

        /// <summary>FNV-1a string hash: stable across platforms and runs (unlike string.GetHashCode).</summary>
        public static uint Hash(string s)
        {
            uint h = 2166136261u;
            if (s != null)
            {
                for (int i = 0; i < s.Length; i++)
                {
                    h ^= s[i];
                    h *= 16777619u;
                }
            }
            return h;
        }
    }

    /// <summary>
    /// Synthesis primitives. Everything is a static method that ADDS into a caller-supplied mono buffer at a time
    /// offset given in seconds, so sounds are built by layering calls. No shared mutable state.
    /// </summary>
    internal static class Dsp
    {
        public const int SR = 32000;
        public const float Inv = 1f / SR;
        public const float Pi = 3.14159265358979f;

        // Oscillator shapes
        public const int SINE = 0, TRI = 1, SAW = 2, SQR = 3;
        // Noise filter modes
        public const int WHITE = 0, LP = 1, BP = 2, HP = 3;

        private const int SinN = 2048;
        private const int SinMask = SinN - 1;
        private static readonly float[] SinT;

        static Dsp()
        {
            SinT = new float[SinN + 1];
            for (int i = 0; i <= SinN; i++) SinT[i] = (float)Math.Sin(2.0 * Math.PI * i / SinN);
        }

        /// <summary>Sine of a phase measured in cycles (any real value).</summary>
        public static float Sin(float cycles)
        {
            float x = cycles * SinN;
            int i = (int)x;
            float f = x - i;
            i &= SinMask;
            return SinT[i] + (SinT[i + 1] - SinT[i]) * f;
        }

        public static float Frac(float x) { return x - (float)Math.Floor(x); }

        public static float Hz(float midi) { return 440f * MathF.Pow(2f, (midi - 69f) / 12f); }

        public static float Semis(float n) { return MathF.Pow(2f, n / 12f); }

        /// <summary>Cheap tanh-like saturator, exactly +-1 beyond |x| = 3.</summary>
        public static float Tanh(float x)
        {
            if (x >= 3f) return 1f;
            if (x <= -3f) return -1f;
            float x2 = x * x;
            return x * (27f + x2) / (27f + 9f * x2);
        }

        private static float Blep(float ph, float dt)
        {
            if (ph < dt)
            {
                float x = ph / dt;
                return x + x - x * x - 1f;
            }
            if (ph > 1f - dt)
            {
                float x = (ph - 1f) / dt;
                return x * x + x + x + 1f;
            }
            return 0f;
        }

        public static float Wv(int wave, float ph, float dt, float pw)
        {
            switch (wave)
            {
                case SINE:
                    return Sin(ph);
                case TRI:
                {
                    // starts at 0 and rises, like a sine
                    float p = ph + 0.25f;
                    if (p >= 1f) p -= 1f;
                    return p < 0.5f ? 4f * p - 1f : 3f - 4f * p;
                }
                case SAW:
                    return 2f * ph - 1f - Blep(ph, dt);
                default:
                {
                    float x = (ph < pw ? 1f : -1f) + Blep(ph, dt);
                    float p2 = ph - pw;
                    if (p2 < 0f) p2 += 1f;
                    x -= Blep(p2, dt);
                    return x - (2f * pw - 1f);
                }
            }
        }

        private static bool Region(float[] b, float t, float d, out int start, out int len)
        {
            start = (int)(t * SR + 0.5f);
            len = (int)(d * SR + 0.5f);
            if (start < 0) { len += start; start = 0; }
            if (start + len > b.Length) len = b.Length - start;
            return len >= 4;
        }

        // ------------------------------------------------------------------ oscillator voice

        /// <summary>
        /// General subtractive voice. Envelope = linear attack, optional exponential decay (tau, seconds; 0 = sustain),
        /// linear release over the last <paramref name="rel"/> seconds of <paramref name="d"/>.
        /// Pitch glides f0 -> f1 over <paramref name="glide"/> seconds (0 = whole duration), shaped by curve.
        /// lp0 > 0 enables a resonant low-pass whose cutoff moves lp0 -> lp1 with time constant lpTau.
        /// det > 0 (cents) adds two detuned unison voices.
        /// </summary>
        public static void Osc(float[] b, float t, float d, int wave, float f0, float f1 = 0f, float amp = 1f,
            float att = 0.003f, float tau = 0f, float rel = 0.012f, float pw = 0.5f,
            float vibHz = 0f, float vib = 0f, float vibDelay = 0f,
            float lp0 = 0f, float lp1 = 0f, float lpTau = 0.08f, float q = 0.8f,
            float det = 0f, float glide = 0f, float curve = 1f, float pwmHz = 0f, float pwm = 0f, float drive = 0f)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            if (f1 <= 0f) f1 = f0;
            int nAtt = Math.Max(1, (int)(att * SR));
            int nRel = Math.Max(1, (int)(rel * SR));
            if (nAtt > len / 3 + 1) nAtt = len / 3 + 1;
            if (nRel > len / 2) nRel = len / 2;
            float decMul = tau > 0f ? MathF.Exp(-1f / (tau * SR)) : 1f;
            bool sweep = f1 != f0;
            float lnRatio = sweep ? MathF.Log(f1 / f0) : 0f;
            int nGlide = glide > 0f ? Math.Max(1, (int)(glide * SR)) : len;
            bool filt = lp0 > 0f;
            if (filt && lp1 <= 0f) lp1 = lp0;
            bool uni = det > 0f;
            float dUp = uni ? MathF.Pow(2f, det / 1200f) : 1f;
            float dDn = 1f / dUp;
            float ph0 = 0f, ph1 = 0.37f, ph2 = 0.71f;
            float ic1 = 0f, ic2 = 0f, a1 = 0f, a2 = 0f, a3 = 0f;
            float k = 1f / q;
            float env = 1f;
            float gain = amp * (uni ? 0.55f : 1f);
            float dg = 1f + drive * 3f;
            bool drv = drive > 0f;
            float invAtt = 1f / nAtt, invRel = 1f / nRel;
            int relStart = len - nRel;
            int i = 0;
            while (i < len)
            {
                int end = i + 16;
                if (end > len) end = len;
                float ts = i * Inv;
                float f = f0;
                if (sweep)
                {
                    float g = i >= nGlide ? 1f : (float)i / nGlide;
                    if (curve != 1f) g = MathF.Pow(g, curve);
                    f = f0 * MathF.Exp(lnRatio * g);
                }
                if (vib > 0f && ts >= vibDelay)
                {
                    float vr = (ts - vibDelay) * 8f;
                    if (vr > 1f) vr = 1f;
                    f *= 1f + vib * 0.05946f * vr * Sin(Frac(vibHz * (ts - vibDelay)));
                }
                float inc = f * Inv;
                if (inc > 0.45f) inc = 0.45f;
                float pwn = pw;
                if (pwm > 0f)
                {
                    pwn += pwm * Sin(Frac(pwmHz * ts));
                    if (pwn < 0.06f) pwn = 0.06f; else if (pwn > 0.94f) pwn = 0.94f;
                }
                if (filt)
                {
                    float fc = lp1 + (lp0 - lp1) * MathF.Exp(-ts / lpTau);
                    if (fc > 13500f) fc = 13500f; else if (fc < 30f) fc = 30f;
                    float g = MathF.Tan(Pi * fc * Inv);
                    a1 = 1f / (1f + g * (g + k));
                    a2 = g * a1;
                    a3 = g * a2;
                }
                float incUp = inc * dUp, incDn = inc * dDn;
                for (; i < end; i++)
                {
                    float x = Wv(wave, ph0, inc, pwn);
                    ph0 += inc;
                    if (ph0 >= 1f) ph0 -= 1f;
                    if (uni)
                    {
                        x += Wv(wave, ph1, incUp, pwn) + Wv(wave, ph2, incDn, pwn);
                        ph1 += incUp;
                        if (ph1 >= 1f) ph1 -= 1f;
                        ph2 += incDn;
                        if (ph2 >= 1f) ph2 -= 1f;
                    }
                    if (filt)
                    {
                        float v3 = x - ic2;
                        float v1 = a1 * ic1 + a2 * v3;
                        float v2 = ic2 + a2 * ic1 + a3 * v3;
                        ic1 = 2f * v1 - ic1;
                        ic2 = 2f * v2 - ic2;
                        x = v2;
                    }
                    float e;
                    if (i < nAtt) e = i * invAtt;
                    else { e = env; env *= decMul; }
                    if (i >= relStart) e *= (len - 1 - i) * invRel;
                    if (drv) x = Tanh(x * e * dg) * gain;
                    else x *= e * gain;
                    b[start + i] += x;
                }
            }
        }

        // ------------------------------------------------------------------ filtered noise

        /// <summary>White noise through a swept state-variable filter (type WHITE/LP/BP/HP), same envelope model as Osc.</summary>
        public static void Noise(float[] b, float t, float d, ref Rng rng, int type, float fc0 = 1000f, float fc1 = 0f,
            float q = 0.8f, float amp = 1f, float att = 0.002f, float tau = 0f, float rel = 0.01f, float curve = 1f)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            if (fc1 <= 0f) fc1 = fc0;
            int nAtt = Math.Max(1, (int)(att * SR));
            int nRel = Math.Max(1, (int)(rel * SR));
            if (nAtt > len / 2) nAtt = Math.Max(1, len / 2);
            if (nRel > len / 2) nRel = Math.Max(1, len / 2);
            float decMul = tau > 0f ? MathF.Exp(-1f / (tau * SR)) : 1f;
            bool sweep = fc1 != fc0;
            float lnRatio = sweep ? MathF.Log(fc1 / fc0) : 0f;
            float k = 1f / q;
            float ic1 = 0f, ic2 = 0f, a1 = 0f, a2 = 0f, a3 = 0f;
            float env = 1f;
            float invAtt = 1f / nAtt, invRel = 1f / nRel, invLen = 1f / len;
            int relStart = len - nRel;
            Rng r = rng;
            int i = 0;
            while (i < len)
            {
                int end = i + 16;
                if (end > len) end = len;
                if (type != WHITE && (i == 0 || sweep))
                {
                    float g0 = i * invLen;
                    if (curve != 1f) g0 = MathF.Pow(g0, curve);
                    float fc = fc0 * MathF.Exp(lnRatio * g0);
                    if (fc > 13500f) fc = 13500f; else if (fc < 30f) fc = 30f;
                    float g = MathF.Tan(Pi * fc * Inv);
                    a1 = 1f / (1f + g * (g + k));
                    a2 = g * a1;
                    a3 = g * a2;
                }
                for (; i < end; i++)
                {
                    float x = r.Bi();
                    if (type != WHITE)
                    {
                        float v3 = x - ic2;
                        float v1 = a1 * ic1 + a2 * v3;
                        float v2 = ic2 + a2 * ic1 + a3 * v3;
                        ic1 = 2f * v1 - ic1;
                        ic2 = 2f * v2 - ic2;
                        if (type == LP) x = v2;
                        else if (type == BP) x = v1 * k;
                        else x = x - k * v1 - v2;
                    }
                    float e;
                    if (i < nAtt) e = i * invAtt;
                    else { e = env; env *= decMul; }
                    if (i >= relStart) e *= (len - 1 - i) * invRel;
                    b[start + i] += x * e * amp;
                }
            }
            rng = r;
        }

        // ------------------------------------------------------------------ 2-operator FM

        /// <summary>
        /// Two-operator FM voice (bells, glock, metal, e-piano). index is in radians and decays from index to idxSus
        /// with time constant idxTau.
        /// </summary>
        public static void Fm(float[] b, float t, float d, float fc, float ratio, float index, float idxTau = 0.1f,
            float amp = 1f, float att = 0.002f, float tau = 0f, float rel = 0.02f, float fcEnd = 0f, float idxSus = 0f,
            float vibHz = 0f, float vib = 0f)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            if (fcEnd <= 0f) fcEnd = fc;
            int nAtt = Math.Max(1, (int)(att * SR));
            int nRel = Math.Max(1, (int)(rel * SR));
            if (nAtt > len / 3 + 1) nAtt = len / 3 + 1;
            if (nRel > len / 2) nRel = len / 2;
            float decMul = tau > 0f ? MathF.Exp(-1f / (tau * SR)) : 1f;
            bool sweep = fcEnd != fc;
            float lnRatio = sweep ? MathF.Log(fcEnd / fc) : 0f;
            float pc = 0f, pm = 0f, env = 1f;
            float invAtt = 1f / nAtt, invRel = 1f / nRel, invLen = 1f / len;
            int relStart = len - nRel;
            const float toCycles = 1f / (2f * Pi);
            int i = 0;
            while (i < len)
            {
                int end = i + 16;
                if (end > len) end = len;
                float ts = i * Inv;
                float f = sweep ? fc * MathF.Exp(lnRatio * i * invLen) : fc;
                if (vib > 0f) f *= 1f + vib * 0.05946f * Sin(Frac(vibHz * ts));
                float incC = f * Inv;
                float incM = incC * ratio;
                if (incC > 0.45f) incC = 0.45f;
                if (incM > 0.45f) incM = 0.45f;
                float idx = (idxSus + (index - idxSus) * MathF.Exp(-ts / idxTau)) * toCycles;
                for (; i < end; i++)
                {
                    float x = Sin(pc + idx * Sin(pm));
                    pc += incC;
                    if (pc >= 1f) pc -= 1f;
                    pm += incM;
                    if (pm >= 1f) pm -= 1f;
                    float e;
                    if (i < nAtt) e = i * invAtt;
                    else { e = env; env *= decMul; }
                    if (i >= relStart) e *= (len - 1 - i) * invRel;
                    b[start + i] += x * e * amp;
                }
            }
        }

        // ------------------------------------------------------------------ plucked string

        /// <summary>Karplus-Strong plucked string with fractional-delay tuning. bright 0 (dull) .. 1 (twangy).</summary>
        public static void Pluck(float[] b, float t, float d, ref Rng rng, float f, float amp = 1f, float bright = 0.5f,
            float sustain = 0.995f)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            if (f < 40f) f = 40f;
            if (f > 5000f) f = 5000f;
            float s = 0.5f - 0.4f * bright;                // loop low-pass blend: delay of s samples
            float period = SR / f - s;
            int n = (int)(period - 0.1f);
            float frac = period - n;                       // 0.1 .. 1.1 handled by the all-pass
            float apC = (1f - frac) / (1f + frac);
            if (n < 2) n = 2;
            Span<float> dl = stackalloc float[n];
            Rng r = rng;
            float lp = 0f;
            float pickLp = 0.25f + 0.75f * bright;
            float mean = 0f;
            for (int i = 0; i < n; i++)
            {
                lp += (r.Bi() - lp) * pickLp;
                dl[i] = lp;
                mean += lp;
            }
            mean /= n;
            float pk = 1e-6f;
            for (int i = 0; i < n; i++)
            {
                dl[i] -= mean;
                float a = Math.Abs(dl[i]);
                if (a > pk) pk = a;
            }
            float norm = 1f / pk;
            for (int i = 0; i < n; i++) dl[i] *= norm;
            rng = r;
            int nRel = Math.Max(1, Math.Min(len / 2, (int)(0.02f * SR)));
            int relStart = len - nRel;
            float invRel = 1f / nRel;
            int nAtt = Math.Max(1, Math.Min(len / 4, 20));
            float invAtt = 1f / nAtt;
            int idx = 0;
            float prev = 0f, apX = 0f, apY = 0f;
            for (int i = 0; i < len; i++)
            {
                float y = dl[idx];
                float e = i >= relStart ? (len - 1 - i) * invRel : 1f;
                if (i < nAtt) e *= i * invAtt;      // ~0.6 ms ramp: a pick, not a click
                b[start + i] += y * amp * e;
                float lpv = ((1f - s) * y + s * prev) * sustain;
                prev = y;
                float ap = apC * lpv + apX - apC * apY;
                apX = lpv;
                apY = ap;
                dl[idx] = ap;
                idx++;
                if (idx == n) idx = 0;
            }
        }

        // ------------------------------------------------------------------ wobbly alien voice

        /// <summary>
        /// Sine carrier with a pitch wobble LFO, ring-modulated by a sine at ringRatio * f. Used for the "alien"
        /// theremin-ish instruments.
        /// </summary>
        public static void Wob(float[] b, float t, float d, float f0, float f1, float amp, float att, float rel,
            float wobHz, float wobSemi, float ringRatio, float ringMix, float glide = 0f, float tau = 0f)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            if (f1 <= 0f) f1 = f0;
            int nAtt = Math.Max(1, Math.Min(len / 3 + 1, (int)(att * SR)));
            int nRel = Math.Max(1, Math.Min(len / 2, (int)(rel * SR)));
            int nGlide = glide > 0f ? Math.Max(1, (int)(glide * SR)) : len;
            float lnRatio = MathF.Log(f1 / f0);
            float decMul = tau > 0f ? MathF.Exp(-1f / (tau * SR)) : 1f;
            float pc = 0f, pr = 0f, env = 1f;
            float invAtt = 1f / nAtt, invRel = 1f / nRel;
            int relStart = len - nRel;
            int i = 0;
            while (i < len)
            {
                int end = i + 16;
                if (end > len) end = len;
                float ts = i * Inv;
                float g = i >= nGlide ? 1f : (float)i / nGlide;
                float f = f0 * MathF.Exp(lnRatio * g);
                float wr = ts * 5f;
                if (wr > 1f) wr = 1f;
                f *= 1f + wobSemi * 0.05946f * wr * Sin(Frac(wobHz * ts));
                float incC = f * Inv;
                float incR = incC * ringRatio;
                if (incC > 0.45f) incC = 0.45f;
                if (incR > 0.45f) incR = 0.45f;
                for (; i < end; i++)
                {
                    float c = Sin(pc);
                    float x = c * (1f - ringMix + ringMix * Sin(pr));
                    pc += incC;
                    if (pc >= 1f) pc -= 1f;
                    pr += incR;
                    if (pr >= 1f) pr -= 1f;
                    float e;
                    if (i < nAtt) e = i * invAtt;
                    else { e = env; env *= decMul; }
                    if (i >= relStart) e *= (len - 1 - i) * invRel;
                    b[start + i] += x * e * amp;
                }
            }
        }

        // ------------------------------------------------------------------ in-place effects

        public static void Lp1(float[] b, float fc)
        {
            float a = 1f - MathF.Exp(-2f * Pi * fc * Inv);
            float y = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                y += (b[i] - y) * a;
                b[i] = y;
            }
        }

        public static void Hp1(float[] b, float fc)
        {
            float a = 1f - MathF.Exp(-2f * Pi * fc * Inv);
            float y = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                y += (b[i] - y) * a;
                b[i] -= y;
            }
        }

        /// <summary>Swept state-variable filter over a region of the buffer (in place).</summary>
        public static void Svf(float[] b, float t, float d, int type, float fc0, float fc1 = 0f, float q = 0.8f)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            if (fc1 <= 0f) fc1 = fc0;
            float lnRatio = MathF.Log(fc1 / fc0);
            float k = 1f / q, invLen = 1f / len;
            float ic1 = 0f, ic2 = 0f, a1 = 0f, a2 = 0f, a3 = 0f;
            int i = 0;
            while (i < len)
            {
                int end = i + 16;
                if (end > len) end = len;
                float fc = fc0 * MathF.Exp(lnRatio * i * invLen);
                if (fc > 13500f) fc = 13500f; else if (fc < 30f) fc = 30f;
                float g = MathF.Tan(Pi * fc * Inv);
                a1 = 1f / (1f + g * (g + k));
                a2 = g * a1;
                a3 = g * a2;
                for (; i < end; i++)
                {
                    float x = b[start + i];
                    float v3 = x - ic2;
                    float v1 = a1 * ic1 + a2 * v3;
                    float v2 = ic2 + a2 * ic1 + a3 * v3;
                    ic1 = 2f * v1 - ic1;
                    ic2 = 2f * v2 - ic2;
                    if (type == LP) x = v2;
                    else if (type == BP) x = v1 * k;
                    else if (type == HP) x = x - k * v1 - v2;
                    b[start + i] = x;
                }
            }
        }

        /// <summary>"Wah" filter: band-pass + a little dry, cutoff swung by a sine LFO between fLo and fHi.</summary>
        public static void Wah(float[] b, float t, float d, float hz, float fLo, float fHi, float q, float dry = 0.25f,
            float phase = 0.75f)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            float k = 1f / q;
            float lnLo = MathF.Log(fLo), lnHi = MathF.Log(fHi);
            float ic1 = 0f, ic2 = 0f, a1 = 0f, a2 = 0f, a3 = 0f;
            int i = 0;
            while (i < len)
            {
                int end = i + 16;
                if (end > len) end = len;
                float l = 0.5f + 0.5f * Sin(Frac(hz * i * Inv + phase));
                float fc = MathF.Exp(lnLo + (lnHi - lnLo) * l);
                float g = MathF.Tan(Pi * fc * Inv);
                a1 = 1f / (1f + g * (g + k));
                a2 = g * a1;
                a3 = g * a2;
                for (; i < end; i++)
                {
                    float x = b[start + i];
                    float v3 = x - ic2;
                    float v1 = a1 * ic1 + a2 * v3;
                    float v2 = ic2 + a2 * ic1 + a3 * v3;
                    ic1 = 2f * v1 - ic1;
                    ic2 = 2f * v2 - ic2;
                    b[start + i] = v1 + v2 * 0.5f + x * dry;
                }
            }
        }

        public static void Drive(float[] b, float gain)
        {
            for (int i = 0; i < b.Length; i++) b[i] = Tanh(b[i] * gain);
        }

        /// <summary>Bit-crush: quantise to 'bits' and hold each value for 'hold' samples.</summary>
        public static void Crush(float[] b, float bits, int hold)
        {
            float levels = MathF.Pow(2f, bits - 1f);
            float inv = 1f / levels;
            float held = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                if (hold <= 1 || i % hold == 0) held = MathF.Round(b[i] * levels) * inv;
                b[i] = held;
            }
        }

        /// <summary>Ring-modulate a region by a (sweepable) sine. mix 0 = dry, 1 = fully modulated.</summary>
        public static void Ring(float[] b, float t, float d, float f0, float f1, float mix)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            if (f1 <= 0f) f1 = f0;
            float ph = 0f;
            float lnRatio = MathF.Log(f1 / f0), invLen = 1f / len;
            for (int i = 0; i < len; i++)
            {
                float f = f0 * MathF.Exp(lnRatio * i * invLen);
                ph += f * Inv;
                if (ph >= 1f) ph -= 1f;
                b[start + i] *= 1f - mix + mix * Sin(ph);
            }
        }

        /// <summary>Amplitude tremolo on a region. depth 0..1.</summary>
        public static void Trem(float[] b, float t, float d, float hz, float depth, float hzEnd = 0f)
        {
            int start, len;
            if (!Region(b, t, d, out start, out len)) return;
            if (hzEnd <= 0f) hzEnd = hz;
            float ph = 0f, invLen = 1f / len;
            for (int i = 0; i < len; i++)
            {
                float f = hz + (hzEnd - hz) * i * invLen;
                ph += f * Inv;
                if (ph >= 1f) ph -= 1f;
                b[start + i] *= 1f - depth * (0.5f - 0.5f * Sin(ph + 0.25f));
            }
        }

        /// <summary>Mono feedback echo with a damped feedback path (in place).</summary>
        public static void Echo(float[] b, float delay, float fb, float mix, float damp = 0.45f)
        {
            int n = Math.Max(1, (int)(delay * SR));
            float[] line = new float[n];
            int w = 0;
            float lp = 0f;
            float a = 1f - damp;
            for (int i = 0; i < b.Length; i++)
            {
                float y = line[w];
                lp += (y - lp) * a;
                line[w] = b[i] + lp * fb;
                b[i] += y * mix;
                w++;
                if (w == n) w = 0;
            }
        }

        /// <summary>Small mono room reverb (in place). Leave tail room in the buffer.</summary>
        public static void Verb(float[] b, float mix, float size = 0.7f, float feedback = 0.72f, float damp = 0.35f)
        {
            Reverb r = new Reverb(size, feedback, damp);
            r.RunMono(b, mix);
        }

        /// <summary>
        /// Finalise a one-shot: remove DC, fade the ends, then normalise so the peak is at most 'peak' and the loudest
        /// 100 ms window has RMS at most 'rmsCap' (keeps sustained sounds from being far louder than clicks).
        /// </summary>
        public static void Finish(float[] b, float fadeIn = 0.002f, float fadeOut = 0.012f, float peak = 0.9f,
            float rmsCap = 0.3f)
        {
            int n = b.Length;
            if (n == 0) return;
            Hp1(b, 30f);
            double mean = 0.0;
            for (int i = 0; i < n; i++)
            {
                float x = b[i];
                if (float.IsNaN(x) || x > 1e6f || x < -1e6f) { x = 0f; b[i] = 0f; }
                mean += x;
            }
            float m = (float)(mean / n);
            for (int i = 0; i < n; i++) b[i] -= m;
            int fi = Math.Min(n / 2, Math.Max(1, (int)(fadeIn * SR)));
            int fo = Math.Min(n / 2, Math.Max(1, (int)(fadeOut * SR)));
            for (int i = 0; i < fi; i++) b[i] *= (float)i / fi;
            for (int i = 0; i < fo; i++)
            {
                float g = (float)i / fo;
                b[n - 1 - i] *= g * g;
            }
            float pk = 0f;
            for (int i = 0; i < n; i++)
            {
                float a = Math.Abs(b[i]);
                if (a > pk) pk = a;
            }
            if (pk < 1e-9f) return;
            // loudest 100 ms window (50 ms hop)
            int win = Math.Min(n, SR / 10);
            int hop = Math.Max(1, win / 2);
            double maxSq = 0.0;
            for (int s0 = 0; s0 + win <= n; s0 += hop)
            {
                double sq = 0.0;
                for (int i = s0; i < s0 + win; i++) sq += b[i] * b[i];
                if (sq > maxSq) maxSq = sq;
            }
            float wr = (float)Math.Sqrt(maxSq / win);
            float g1 = peak / pk;
            if (wr > 1e-9f && rmsCap / wr < g1) g1 = rmsCap / wr;
            for (int i = 0; i < n; i++) b[i] *= g1;
        }
    }

    /// <summary>Schroeder-style reverb: 4 damped combs into 2 all-passes per output channel. Mono in, stereo out.</summary>
    internal sealed class Reverb
    {
        private readonly float[] _c0, _c1, _c2, _c3, _aL0, _aL1, _aR0, _aR1;
        private int _i0, _i1, _i2, _i3, _jL0, _jL1, _jR0, _jR1;
        private float _l0, _l1, _l2, _l3;
        private readonly float _fb, _damp;

        public Reverb(float size, float feedback, float damp)
        {
            _c0 = new float[Math.Max(8, (int)(1117 * size))];
            _c1 = new float[Math.Max(8, (int)(1277 * size))];
            _c2 = new float[Math.Max(8, (int)(1423 * size))];
            _c3 = new float[Math.Max(8, (int)(1559 * size))];
            _aL0 = new float[353];
            _aL1 = new float[113];
            _aR0 = new float[379];
            _aR1 = new float[127];
            _fb = feedback;
            _damp = damp;
        }

        private void Step(float x, out float l, out float r)
        {
            float d = _damp, fb = _fb;
            float y0 = _c0[_i0];
            _l0 = y0 + (_l0 - y0) * d;
            _c0[_i0] = x + _l0 * fb;
            if (++_i0 == _c0.Length) _i0 = 0;
            float y1 = _c1[_i1];
            _l1 = y1 + (_l1 - y1) * d;
            _c1[_i1] = x + _l1 * fb;
            if (++_i1 == _c1.Length) _i1 = 0;
            float y2 = _c2[_i2];
            _l2 = y2 + (_l2 - y2) * d;
            _c2[_i2] = x + _l2 * fb;
            if (++_i2 == _c2.Length) _i2 = 0;
            float y3 = _c3[_i3];
            _l3 = y3 + (_l3 - y3) * d;
            _c3[_i3] = x + _l3 * fb;
            if (++_i3 == _c3.Length) _i3 = 0;

            float sl = (y0 + y1 + y2 + y3) * 0.25f;
            float sr = (y0 - y1 + y2 - y3) * 0.25f;
            const float g = 0.5f;

            float bd = _aL0[_jL0];
            float o = bd - g * sl;
            _aL0[_jL0] = sl + g * o;
            if (++_jL0 == _aL0.Length) _jL0 = 0;
            bd = _aL1[_jL1];
            l = bd - g * o;
            _aL1[_jL1] = o + g * l;
            if (++_jL1 == _aL1.Length) _jL1 = 0;

            bd = _aR0[_jR0];
            o = bd - g * sr;
            _aR0[_jR0] = sr + g * o;
            if (++_jR0 == _aR0.Length) _jR0 = 0;
            bd = _aR1[_jR1];
            r = bd - g * o;
            _aR1[_jR1] = o + g * r;
            if (++_jR1 == _aR1.Length) _jR1 = 0;
        }

        /// <summary>Feed send[from .. from+count) through the reverb; if outLR is non-null add the wet signal to it.</summary>
        public void Run(float[] send, int from, int count, float[] outLR, float wet)
        {
            float l, r;
            if (outLR == null)
            {
                for (int i = 0; i < count; i++) Step(send[from + i], out l, out r);
                return;
            }
            for (int i = 0; i < count; i++)
            {
                Step(send[from + i], out l, out r);
                int o = (from + i) * 2;
                outLR[o] += l * wet;
                outLR[o + 1] += r * wet;
            }
        }

        public void RunMono(float[] b, float wet)
        {
            float l, r;
            for (int i = 0; i < b.Length; i++)
            {
                Step(b[i], out l, out r);
                b[i] += (l + r * 0.6f) * wet;
            }
        }
    }

    /// <summary>Stereo ping-pong delay with damped feedback. Mono in, stereo out.</summary>
    internal sealed class PingPong
    {
        private readonly float[] _dl, _dr;
        private int _w;
        private float _lpL, _lpR;
        private readonly float _fb, _a;

        public PingPong(int delaySamples, float feedback, float damp)
        {
            if (delaySamples < 8) delaySamples = 8;
            _dl = new float[delaySamples];
            _dr = new float[delaySamples];
            _fb = feedback;
            _a = 1f - damp;
        }

        public void Run(float[] send, int from, int count, float[] outLR, float wet)
        {
            int n = _dl.Length;
            for (int i = 0; i < count; i++)
            {
                float l = _dl[_w];
                float r = _dr[_w];
                _lpL += (l - _lpL) * _a;
                _lpR += (r - _lpR) * _a;
                _dl[_w] = send[from + i] + _lpR * _fb;
                _dr[_w] = _lpL;
                if (++_w == n) _w = 0;
                if (outLR != null)
                {
                    int o = (from + i) * 2;
                    outLR[o] += l * wet;
                    outLR[o + 1] += r * wet;
                }
            }
        }
    }
}
