using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Small deterministic PRNG (xorshift32 with a splitmix-style seed scrambler).
    /// The whole simulation uses this so that saves, tests and async resolution are reproducible.
    /// </summary>
    public sealed class Rng
    {
        public uint State;

        /// <summary>
        /// Optional mirror, told the new state after every draw. The game hooks its "live" generator to the
        /// saved state with this, so a save taken at any moment (not only straight after a Tick) resumes the
        /// same random sequence instead of replaying numbers that were already used.
        /// </summary>
        public Action<uint> OnAdvance;

        public Rng(uint seed) { State = Scramble(seed); if (State == 0) State = 0x9E3779B9u; }

        /// <summary>Restores a generator from a raw saved state (no scrambling).</summary>
        public static Rng FromState(uint state) { var r = new Rng(1); r.State = state == 0 ? 0x9E3779B9u : state; return r; }

        public static uint Scramble(uint x)
        {
            unchecked
            {
                x += 0x9E3779B9u;
                x ^= x >> 16; x *= 0x85EBCA6Bu;
                x ^= x >> 13; x *= 0xC2B2AE35u;
                x ^= x >> 16;
                return x;
            }
        }

        /// <summary>Stable 32-bit hash of a string (FNV-1a) – used to derive sub-seeds.</summary>
        public static uint Hash(string s)
        {
            unchecked
            {
                uint h = 2166136261u;
                if (s != null) for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619u; }
                return h;
            }
        }

        public static uint Mix(uint a, uint b) { unchecked { return Scramble(a ^ (b * 0x9E3779B1u + 0x7F4A7C15u)); } }

        public uint NextU()
        {
            unchecked
            {
                uint x = State;
                x ^= x << 13; x ^= x >> 17; x ^= x << 5;
                State = x;
                if (OnAdvance != null) OnAdvance(x);
                return x;
            }
        }

        /// <summary>Uniform float in [0,1).</summary>
        public float Float() { return (NextU() >> 8) * (1f / 16777216f); }

        /// <summary>Uniform int in [min, maxExclusive).</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min) return min;
            return min + (int)(NextU() % (uint)(maxExclusive - min));
        }

        public float Range(float min, float max) { return min + (max - min) * Float(); }

        public bool Chance(float p) { return Float() < p; }

        public T Pick<T>(IList<T> list)
        {
            if (list == null || list.Count == 0) return default(T);
            return list[Range(0, list.Count)];
        }

        public T Pick<T>(params T[] list) { return list[Range(0, list.Length)]; }

        /// <summary>Returns an index chosen proportionally to the weights (all negative/zero ⇒ 0).</summary>
        public int Weighted(IList<float> weights)
        {
            float total = 0;
            for (int i = 0; i < weights.Count; i++) if (weights[i] > 0) total += weights[i];
            if (total <= 0) return 0;
            float r = Float() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0) continue;
                r -= weights[i];
                if (r < 0) return i;
            }
            return weights.Count - 1;
        }

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        /// <summary>Roughly normal-ish value in [-1,1] (sum of three uniforms).</summary>
        public float Bell() { return (Float() + Float() + Float()) * (2f / 3f) - 1f; }

        /// <summary>Derives an independent generator without disturbing this one's sequence much.</summary>
        public Rng Fork(uint salt) { return new Rng(Mix(NextU(), salt)); }
    }
}
