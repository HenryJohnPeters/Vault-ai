using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Area69.EditorTools
{
    /// <summary>Cheap sanity checks for the things that silently break a build or a first run.</summary>
    public static class Validate
    {
        const string FontDir = "Assets/Area69/Resources/Fonts/";
        const string ThemePath = "Assets/Area69/Resources/UI/Area69Theme.tss";
        const string ConfigPath = "Assets/Area69/Resources/Config/area69_config.json";
        const string LinkPath = "Assets/Area69/link.xml";
        const string ManifestPath = "Packages/manifest.json";

        static readonly string[] Fonts = { "ChakraPetch-Regular", "ChakraPetch-Bold", "Bangers-Regular", "SpecialElite-Regular", "VT323-Regular" };
        static readonly string[] RequiredPackages =
        {
            "com.unity.modules.uielements", "com.unity.modules.audio", "com.unity.modules.androidjni",
            "com.unity.modules.imageconversion", "com.unity.modules.textrendering"
        };

        [MenuItem("AREA 69/Validate", false, 1)]
        static void Menu()
        {
            int problems;
            List<string> lines = Run(out problems);
            EditorUtility.DisplayDialog("AREA 69 - Validate", (problems == 0 ? "All checks passed.\n\n" : problems + " problem(s).\n\n") + string.Join("\n", lines.ToArray()), "OK");
        }

        /// <summary>Batch entry point: exits with code 1 when something is wrong.</summary>
        public static void RunBatch()
        {
            int problems;
            Run(out problems);
            if (Application.isBatchMode) EditorApplication.Exit(problems == 0 ? 0 : 1);
        }

        public static List<string> Run(out int problems)
        {
            var lines = new List<string>();
            int bad = 0;
            Action<bool, string> check = (ok, what) => { lines.Add((ok ? "OK    " : "FAIL  ") + what); if (!ok) bad++; };
            Action<string> info = what => lines.Add("note  " + what);

            // ---- fonts (dynamic + font data included, or UI Toolkit cannot build glyphs at runtime)
            foreach (string f in Fonts)
            {
                string path = FontDir + f + ".ttf";
                bool exists = File.Exists(path);
                check(exists, "font " + f + ".ttf");
                if (!exists) continue;
                var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
                if (importer != null)
                    check(importer.fontTextureCase == FontTextureCase.Dynamic && importer.includeFontData, "font " + f + " is Dynamic with 'Include Font Data'");
            }

            // ---- theme
            bool themeFile = File.Exists(ThemePath);
            check(themeFile, "theme file " + ThemePath);
            if (themeFile)
            {
                var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(ThemePath);
                check(sheet != null && sheet.GetType().Name == "ThemeStyleSheet", "theme imports as a ThemeStyleSheet (default runtime theme)");
            }
            // the PanelSettings asset is what carries UI Toolkit's shaders into a player build
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(ProjectSetup.PanelPath);
            check(panel != null, "UI panel settings " + ProjectSetup.PanelPath + " (created by AREA 69/Setup Project)");
            if (panel != null) check(panel.themeStyleSheet != null, "UI panel settings has a theme");

            // ---- config
            bool configFile = File.Exists(ConfigPath);
            check(configFile, "config " + ConfigPath);
            if (configFile)
            {
                string text = File.ReadAllText(ConfigPath);
                bool parses = false;
                try { parses = Area69.Json.Parse(text) is Dictionary<string, object>; } catch (Exception) { }
                check(parses, "config is valid JSON");
                if (text.Contains("ca-app-pub-3940256099942544")) info("advert unit ids are Google's TEST units (fine until real adverts are wanted)");
                if (text.Contains("PLACEHOLDER")) info("store product ids are placeholders (the catalogue defaults are used)");
            }

            // ---- stripping rules, scene, packages
            check(File.Exists(LinkPath), "link.xml present (" + LinkPath + ")");
            bool sceneListed = false;
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.enabled && s.path == ProjectSetup.ScenePath) sceneListed = true;
            check(File.Exists(ProjectSetup.ScenePath) && sceneListed, "Main scene exists and is in Build Settings");

            string manifest = File.Exists(ManifestPath) ? File.ReadAllText(ManifestPath) : "";
            foreach (string p in RequiredPackages) check(manifest.Contains("\"" + p + "\""), "package " + p);
            if (manifest.Contains("\"com.unity.mobile.notifications\"")) info("local notifications: com.unity.mobile.notifications is installed");
            else info("local notifications are off (com.unity.mobile.notifications is not in the manifest)");
            if (manifest.Contains("\"com.unity.purchasing\"")) info("Unity IAP is installed: review Assets/Area69/Unity/Adapters/UnityIapStore.cs");
            if (manifest.Contains("\"com.google.ads.mobile\"")) info("Google Mobile Ads is installed: review Assets/Area69/Unity/Adapters/AdMobAds.cs");

            // ---- player settings
            check(PlayerSettings.colorSpace == ColorSpace.Gamma, "colour space is Gamma");
            check(PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) == ScriptingImplementation.IL2CPP, "Android scripting backend is IL2CPP");
            check((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "ARM64 is a target architecture");
            check(!PlayerSettings.allowedAutorotateToPortrait && !PlayerSettings.allowedAutorotateToPortraitUpsideDown, "portrait orientations are disabled");
            check(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android), "Android Build Support module is installed");
            string appId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (appId == ProjectSetup.PlaceholderAppId) info("application id is still the placeholder " + appId + " (confirm before the first store upload)");
            if (!File.Exists(ProjectSetup.IconPath)) info("no app icon at " + ProjectSetup.IconPath + " yet");

            problems = bad;
            string report = "[AREA69] Validate: " + (bad == 0 ? "all checks passed" : bad + " problem(s)") + "\n  " + string.Join("\n  ", lines.ToArray());
            if (bad == 0) Debug.Log(report); else Debug.LogWarning(report);
            return lines;
        }
    }
}
