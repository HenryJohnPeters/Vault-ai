using System;
using System.Collections.Generic;
using Area69.UI;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// FontId -> UI Toolkit font definition. The .ttf files live in Resources/Fonts and are imported
    /// with Unity's default (dynamic) font settings; a dynamic SDF FontAsset is created for each at
    /// first use, with the body font as fallback so glyphs a display face lacks still render.
    /// If creating the FontAsset fails the plain Font is used instead (UI Toolkit converts it itself).
    /// </summary>
    public static class HostFonts
    {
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
            for (int i = 0; i < Files.Length; i++) { loaded[i] = false; assets[i] = null; defs[i] = default(StyleFontDefinition); }
        }

        public static StyleFontDefinition Definition(FontId id)
        {
            int i = Index(id);
            if (!loaded[i]) Load(i);
            return defs[i];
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
                    if (i != 0)
                    {
                        Definition(FontId.Body);
                        if (assets[0] != null) fa.fallbackFontAssetTable = new List<FontAsset> { assets[0] };
                    }
                    defs[i] = new StyleFontDefinition(FontDefinition.FromSDFFont(fa));
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AREA69] Could not create a FontAsset for " + Files[i] + " (" + e.Message + "); using the plain font.");
            }
            defs[i] = new StyleFontDefinition(FontDefinition.FromFont(font));
        }
    }
}
