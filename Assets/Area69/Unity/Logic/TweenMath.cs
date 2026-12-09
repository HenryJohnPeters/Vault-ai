using System;

namespace Area69.Unity
{
    /// <summary>What a host animation adds on top of a node's own style. Identity = (0, 0, 0, 1, 1).</summary>
    public struct TweenPose
    {
        public float dx, dy, rot, scale, opacity;
        public static TweenPose Identity { get { return new TweenPose { scale = 1f, opacity = 1f }; } }

        public TweenPose Then(TweenPose o)
        {
            return new TweenPose { dx = dx + o.dx, dy = dy + o.dy, rot = rot + o.rot, scale = scale * o.scale, opacity = opacity * o.opacity };
        }
    }

    /// <summary>
    /// Pure maths for VNode.anim (loops) and VNode.enter (one-shots). Everything is transform/opacity
    /// only, so the host never triggers layout. Engine-free: exercised by the dotnet probe.
    /// </summary>
    public static class TweenMath
    {
        public const int None = 0;
        // loops
        public const int Bob = 1, Pulse = 2, Spin = 3, Wobble = 4, Blink = 5, Shake = 6, Float = 7;
        // one-shots
        public const int Pop = 1, Fade = 2, SlideUp = 3, SlideDown = 4, SlideLeft = 5, Stamp = 6;

        const float Tau = 6.2831853f;

        public static int LoopKind(string anim)
        {
            if (string.IsNullOrEmpty(anim)) return None;
            switch (anim)
            {
                case "bob": return Bob;
                case "pulse": return Pulse;
                case "spin": return Spin;
                case "wobble": return Wobble;
                case "blink": return Blink;
                case "shake": return Shake;
                case "float": return Float;
                default: return None;
            }
        }

        public static int EnterKind(string enter)
        {
            if (string.IsNullOrEmpty(enter)) return None;
            switch (enter)
            {
                case "pop": return Pop;
                case "fade": return Fade;
                case "slideup": return SlideUp;
                case "slidedown": return SlideDown;
                case "slideleft": return SlideLeft;
                case "stamp": return Stamp;
                default: return None;
            }
        }

        /// <summary>Looping pose at time t (seconds; add a per-element phase so neighbours do not move in step).</summary>
        public static TweenPose Loop(int kind, float t)
        {
            TweenPose p = TweenPose.Identity;
            switch (kind)
            {
                case Bob: p.dy = -4f * Sin(t / 1.6f); break;
                case Float: p.dy = -6f * Sin(t / 3.2f); p.dx = 2.5f * Sin(t / 4.7f); break;
                case Pulse: p.scale = 1f + 0.06f * (0.5f + 0.5f * Sin(t / 1.1f)); break;
                case Spin: p.rot = 360f * Frac(t / 2.4f); break;
                case Wobble: p.rot = 4f * Sin(t / 0.9f); break;
                case Blink: p.opacity = 0.35f + 0.65f * (0.5f + 0.5f * (float)Math.Cos(Tau * t / 1.0f)); break;
                case Shake: p.dx = 3f * Sin(t / 0.09f); p.dy = 2f * Sin(t / 0.077f + 0.25f); break;
            }
            return p;
        }

        /// <summary>Seconds an entrance takes; 0 for unknown kinds.</summary>
        public static float EnterDuration(int kind)
        {
            switch (kind)
            {
                case Pop: return 0.28f;
                case Fade: return 0.25f;
                case SlideUp:
                case SlideDown:
                case SlideLeft: return 0.30f;
                case Stamp: return 0.24f;
                default: return 0f;
            }
        }

        /// <summary>Entrance pose at progress u (0 = just appeared, 1 = settled). Always identity at u &gt;= 1.</summary>
        public static TweenPose Enter(int kind, float u)
        {
            TweenPose p = TweenPose.Identity;
            if (kind == None || !(u < 1f)) return p;
            if (u < 0f) u = 0f;
            float fadeIn = Clamp01(u / 0.45f);
            switch (kind)
            {
                case Pop: p.scale = 0.6f + 0.4f * OutBack(u); p.opacity = fadeIn; break;
                case Fade: p.opacity = u; break;
                case SlideUp: p.dy = 26f * (1f - OutCubic(u)); p.opacity = fadeIn; break;
                case SlideDown: p.dy = -26f * (1f - OutCubic(u)); p.opacity = fadeIn; break;
                case SlideLeft: p.dx = 44f * (1f - OutCubic(u)); p.opacity = fadeIn; break;
                case Stamp:
                    {
                        // slams down from large, then a small rebound
                        float hit = Clamp01(u / 0.6f);
                        float big = 2.2f - 1.28f * hit * hit * hit;              // 2.2 -> 0.92
                        float settle = Clamp01((u - 0.6f) / 0.4f);
                        p.scale = u < 0.6f ? big : 0.92f + 0.08f * OutCubic(settle);
                        p.rot = -7f * (1f - hit);
                        p.opacity = Clamp01(u / 0.25f);
                        break;
                    }
            }
            return p;
        }

        /// <summary>Moves a 0..1 value toward its target at a fixed rate (press feedback).</summary>
        public static float Approach(float value, float target, float dt, float seconds)
        {
            if (!(seconds > 0f)) return target;
            float step = dt / seconds;
            if (value < target) { value += step; if (value > target) value = target; }
            else if (value > target) { value -= step; if (value < target) value = target; }
            return value;
        }

        /// <summary>Stable per-element phase (seconds) from its key so loops are de-synchronised but deterministic.</summary>
        public static float PhaseOf(string key, int salt)
        {
            unchecked
            {
                uint h = 2166136261u ^ (uint)salt;
                if (key != null) for (int i = 0; i < key.Length; i++) { h ^= key[i]; h *= 16777619u; }
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (h % 1000u) / 1000f * 3f;
            }
        }

        public static float OutCubic(float u) { float k = 1f - Clamp01(u); return 1f - k * k * k; }
        public static float OutBack(float u)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float k = Clamp01(u) - 1f;
            return 1f + c3 * k * k * k + c1 * k * k;
        }
        public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        static float Sin(float cycles) { return (float)Math.Sin(Tau * cycles); }
        static float Frac(float v) { return v - (float)Math.Floor(v); }
    }
}
