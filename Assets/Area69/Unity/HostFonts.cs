using System;
using System.Collections.Generic;
using Area69.UI;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// FontId -> UI Toolkit font definition. The .ttf files live in Resources/Fonts and are imported
    /// with Unity's default (dynamic) font settings; a dynamic SDF FontAsset is created for each at
    /// first use, with the body font as fallback so glyphs a display face lacks still render.
    /// If creating the FontAsset fails the plain Font is used instead (UI Toolkit converts it itself).
    ///
    /// Two things are done to the runtime FontAssets so text lays out as in the HTML preview host
    /// (which every screen was tuned against):
    ///   * Line height. The preview uses CSS "line-height: 1.22" for every face, so one line of text
    ///     is always 1.22 x font-size tall with the glyphs centred in it. The faces' own metrics are
    ///     very different (Chakra Petch 1.30, Bangers 1.06, Special Elite and VT323 1.00), so each
    ///     asset's ascent/descent/line-height are rewritten to that 1.22 box (<see cref="LineHeight"/>).
    ///     Set <see cref="NormaliseLineHeight"/> to false to get the raw font metrics back.
    ///   * Bold. "&lt;b&gt;" in body text uses the real Chakra Petch Bold face (as CSS does), not a
    ///     synthesised bold.
    /// </summary>
    public static class HostFonts
    {
        /// <summary>Line height as a multiple of the font size; must equal the preview's CSS line-height.</summary>
        public const float LineHeight = 1.22f;
        /// <summary>False = keep each font's own vertical metrics (text boxes then differ from the preview by up to 18%).</summary>
        public static bool NormaliseLineHeight = true;

        static readonly string[] Files = { "ChakraPetch-Regular", "ChakraPetch-Bold", "Bangers-Regular", "SpecialElite-Regular", "VT323-Regular" };
        static readonly StyleFontDefinition[] defs = new StyleFontDefinition[Files.Length];
        static readonly bool[] loaded = new bool[Files.Length];
        static readonly FontAsset[] assets = new FontAsset[Files.Length];

        public static string ResourcePath(FontId id) { return "Fonts/" + Files[Index(id)]; }

        static int Index(FontId id)
        {
            int i = (int)id;
            return i < 0 || i >= Files.Length ? 0 : i;
        }

        public static void Reset()
        {
            for (int i = 0; i < Files.Length; i++)
            {
                // runtime assets of a previous play session (domain reload disabled) must not pile up
                try { if (assets[i] != null) UnityEngine.Object.Destroy(assets[i]); } catch (Exception) { }
                loaded[i] = false; assets[i] = null; defs[i] = default(StyleFontDefinition);
            }
        }

        public static StyleFontDefinition Definition(FontId id)
        {
            int i = Index(id);
            if (!loaded[i]) Load(i);
            return defs[i];
        }

        /// <summary>The runtime FontAsset behind a FontId, or null when the plain-font fallback is in use.</summary>
        public static FontAsset Asset(FontId id)
        {
            int i = Index(id);
            if (!loaded[i]) Load(i);
            return assets[i];
        }

        static void Load(int i)
        {
            loaded[i] = true;
            defs[i] = new StyleFontDefinition(StyleKeyword.Null);
            Font font = null;
            try { font = Resources.Load<Font>("Fonts/" + Files[i]); }
            catch (Exception e) { Debug.LogException(e); }
            if (font == null)
            {
                Debug.LogError("[AREA69] Font missing: Assets/Area69/Resources/Fonts/" + Files[i] + ".ttf (text falls back to the default font).");
                if (i != 0) defs[i] = Definition(FontId.Body);
                return;
            }
            try
            {
                FontAsset fa = FontAsset.CreateFontAsset(font);
                if (fa != null)
                {
                    fa.name = Files[i] + " (runtime SDF)";
                    fa.hideFlags = HideFlags.DontSave;
                    assets[i] = fa;
                    Normalise(fa);
                    if (i != 0)
                    {
                        Definition(FontId.Body);
                        if (assets[0] != null) fa.fallbackFontAssetTable = new List<FontAsset> { assets[0] };
                    }
                    else Definition(FontId.Bold);       // so <b> in body text finds its real bold face from the first label on
                    LinkBold();
                    defs[i] = new StyleFontDefinition(FontDefinition.FromSDFFont(fa));
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AREA69] Could not create a FontAsset for " + Files[i] + " (" + e.Message + "); using the plain font.");
            }
            assets[i] = null;
            defs[i] = new StyleFontDefinition(FontDefinition.FromFont(font));
        }

        /// <summary>
        /// Rewrites the face metrics to a line box of LineHeight x font-size with the glyph box centred in it
        /// (CSS half-leading): TextCore sizes a line from ascentLine - descentLine and advances by lineHeight.
        /// The baseline-relative metrics (cap height, underline...) are untouched, so glyphs are not distorted.
        /// </summary>
        static void Normalise(FontAsset fa)
        {
            if (!NormaliseLineHeight) return;
            try
            {
                FaceInfo info = fa.faceInfo;
                float em = info.pointSize;
                float glyphBox = info.ascentLine - info.descentLine;
                if (!(em > 0f) || !(glyphBox > 0f)) return;
                float target = LineHeight * em;
                float halfLeading = (target - glyphBox) * 0.5f;
                info.ascentLine += halfLeading;
                info.descentLine -= halfLeading;
                info.lineHeight = target;
                fa.faceInfo = info;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AREA69] Could not normalise the line height of " + fa.name + ": " + e.Message);
            }
        }

        /// <summary>Body text marked &lt;b&gt; uses the real bold face once both assets exist.</summary>
        static void LinkBold()
        {
            try
            {
                FontAsset regular = assets[(int)FontId.Body], bold = assets[(int)FontId.Bold];
                if (regular == null || bold == null) return;
                FontWeightPair[] table = regular.fontWeightTable;
                if (table == null || table.Length <= 7 || table[7].regularTypeface == bold) return;
                table[7].regularTypeface = bold;        // index 7 = TextFontWeight.Bold
            }
            catch (Exception) { }
        }
    }
}
