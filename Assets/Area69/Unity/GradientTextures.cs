using System.Collections.Generic;
using Area69.Art;
using UnityEngine;

namespace Area69.Unity
{
    /// <summary>
    /// Style.bg -> Style.bg2 vertical gradients as tiny 1 x 32 textures, stretched over the element as its background
    /// image (UI Toolkit rounds the corners and draws the borders over it as for a colour). One texture per colour pair,
    /// made on first use and kept: the theme uses a few dozen pairs, so the cache is bounded in practice, and it is
    /// cleared outright if something ever asks for far more than that.
    /// </summary>
    internal static class GradientTextures
    {
        const int Steps = 32, MaxCached = 512;
        static readonly Dictionary<ulong, Texture2D> cache = new Dictionary<ulong, Texture2D>();

        public static Texture2D Get(Col top, Col bottom)
        {
            ulong key = (ulong)Pack(top) << 32 | Pack(bottom);
            Texture2D t;
            if (cache.TryGetValue(key, out t) && t != null) return t;
            if (cache.Count >= MaxCached) Clear();
            t = new Texture2D(1, Steps, TextureFormat.RGBA32, false)
            {
                name = "a69-gradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var px = new Color32[Steps];
            // texture row 0 is the bottom of the image
            for (int i = 0; i < Steps; i++) px[i] = UnityPainterBackend.ToColor(Col.Lerp(bottom, top, i / (Steps - 1f)));
            t.SetPixels32(px);
            t.Apply(false, true);
            cache[key] = t;
            return t;
        }

        public static void Clear()
        {
            foreach (var kv in cache) if (kv.Value != null) Object.Destroy(kv.Value);
            cache.Clear();
        }

        static uint Pack(Col c)
        {
            return (uint)B(c.r) << 24 | (uint)B(c.g) << 16 | (uint)B(c.b) << 8 | B(c.a);
        }

        static byte B(float v) { return (byte)(Mathf.Clamp01(v) * 255f + 0.5f); }
    }
}
