using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using Area69.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Area69.EditorTools
{
    /// <summary>
    /// One-click (and first-open) project configuration, so nothing has to be set by hand in
    /// Project Settings. Runs automatically once per setup version when the project is opened, and
    /// on demand from "AREA 69/Setup Project". Idempotent: running it again changes nothing.
    ///
    /// It never overwrites an application id the owner has already chosen, never touches signing,
    /// and only uses settings that are valid on the free Unity Personal licence.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Area69/Scenes/Main.unity";
        public const string IconPath = "Assets/Area69/Branding/icon-512.png";
        /// <summary>Loaded at runtime as Resources/UI/Area69Panel (Area69Boot.PanelResource).</summary>
        public const string PanelPath = "Assets/Area69/Resources/UI/Area69Panel.asset";
        public const string ThemePath = "Assets/Area69/Resources/UI/Area69Theme.tss";
        public const string IconRoundPath = "Assets/Area69/Branding/icon-round-192.png";
        public const string IconBackPath = "Assets/Area69/Branding/icon-adaptive-back-432.png";
        public const string IconForePath = "Assets/Area69/Branding/icon-adaptive-fore-432.png";
        public const string SplashLogoPath = "Assets/Area69/Branding/splash-logo-1280x600.png";
        public const string SplashBackPath = "Assets/Area69/Branding/splash-back-1920x1080.png";
        /// <summary>PLACEHOLDER - the owner must confirm the final application id before the first store upload (it can never change afterwards).</summary>
        public const string PlaceholderAppId = "com.area69studios.area69";
        public const string PlaceholderCompany = "Area 69 Studios";
        public const string ProductName = "AREA 69";
        public const string Armv7Pref = "Area69.IncludeArmv7";

        const int SetupVersion = 3;         // 3: UI panel settings asset, branded splash and adaptive launcher icons
        const string MarkerPath = "ProjectSettings/Area69Setup.txt";

        [InitializeOnLoadMethod]
        static void AutoRun()
        {
            if (Application.isBatchMode) return;                // command-line builds call Apply themselves
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (ReadMarker() >= SetupVersion) return;
                Apply(false);
            };
        }

        [MenuItem("AREA 69/Setup Project", false, 0)]
        static void Menu()
        {
            List<string> log = Apply(true);
            EditorUtility.DisplayDialog("AREA 69 - Setup Project", string.Join("\n", log.ToArray()), "OK");
        }

        /// <summary>Applies every setting. Returns a human-readable list of what was done or found wrong.</summary>
        public static List<string> Apply(bool fromMenu)
        {
            var log = new List<string>();
            Step(log, "Main scene", EnsureScene);
            Step(log, "Build settings", EnsureBuildScene);
            Step(log, "UI panel settings", EnsurePanel);
            Step(log, "Identity", () => Identity(fromMenu));
            Step(log, "Orientation", Orientation);
            Step(log, "Android player", AndroidPlayer);
            Step(log, "Rendering and runtime", Runtime);
            Step(log, "Splash screen", Splash);
            Step(log, "Icon", Icon);
            Step(log, "Quality levels", Quality);
            try
            {
                AssetDatabase.SaveAssets();
                File.WriteAllText(MarkerPath, SetupVersion.ToString());
            }
            catch (Exception e) { log.Add("Could not save: " + e.Message); }
            Debug.Log("[AREA69] Project setup:\n  " + string.Join("\n  ", log.ToArray()));
            return log;
        }

        static void Step(List<string> log, string name, Func<string> run)
        {
            try
            {
                string note = run();
                log.Add(name + ": " + (string.IsNullOrEmpty(note) ? "ok" : note));
            }
            catch (Exception e)
            {
                log.Add(name + ": FAILED - " + e.Message);
                Debug.LogException(e);
            }
        }

        static int ReadMarker()
        {
            try
            {
                int v;
                return File.Exists(MarkerPath) && int.TryParse(File.ReadAllText(MarkerPath).Trim(), out v) ? v : 0;
            }
            catch (Exception) { return 0; }
        }

        // ------------------------------------------------------------------ scene

        /// <summary>
        /// The game builds itself at runtime (Area69Boot), so the scene only has to exist: an empty
        /// scene with one camera that clears the screen to black behind the UI.
        /// </summary>
        static string EnsureScene()
        {
            if (File.Exists(ScenePath)) return "exists";
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            Scene active = SceneManager.GetActiveScene();
            bool pristine = string.IsNullOrEmpty(active.path) && !active.isDirty;
            // Replacing an untouched, never-saved scene loses nothing; otherwise work beside the open scene.
            Scene scene;
            try { scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, pristine ? NewSceneMode.Single : NewSceneMode.Additive); }
            catch (Exception e)
            {
                // Unity will not add a scene next to an unsaved, untitled one.
                throw new Exception("could not create " + ScenePath + " (" + e.Message + "). Save or discard the open scene, then run AREA 69/Setup Project again.");
            }

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
            cam.orthographic = true;
            cam.allowHDR = false;
            cam.useOcclusionCulling = false;
            SceneManager.MoveGameObjectToScene(camGo, scene);

            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!pristine) EditorSceneManager.CloseScene(scene, true);
            if (!saved) throw new Exception("Unity refused to save " + ScenePath + ". Save your open scene and run AREA 69/Setup Project again.");
            return "created " + ScenePath;
        }

        static string EnsureBuildScene()
        {
            if (!File.Exists(ScenePath)) return "skipped (no scene yet)";
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path != ScenePath) continue;
                if (scenes[i].enabled && i == 0) return "already first";
                scenes.RemoveAt(i);
                break;
            }
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            return "Main.unity is scene 0";
        }

        /// <summary>
        /// The PanelSettings asset Area69Boot copies at runtime (Resources/UI/Area69Panel). It has to exist as an
        /// asset: the serialized references a PanelSettings asset holds to UI Toolkit's runtime shaders are what
        /// put those shaders into a player build. Without it the game falls back to a PanelSettings made in code,
        /// which can leave a device with no UI at all.
        /// </summary>
        static string EnsurePanel()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            string note;
            if (panel == null)
            {
                if (File.Exists(PanelPath)) throw new Exception(PanelPath + " exists but is not a PanelSettings asset. Delete it and run AREA 69/Setup Project again.");
                Directory.CreateDirectory(Path.GetDirectoryName(PanelPath));
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.themeStyleSheet = theme;
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(Area69Boot.MinCanvasWidth, Area69Boot.CanvasHeight);
                panel.screenMatchMode = PanelScreenMatchMode.Expand;
                panel.clearColor = false;
                AssetDatabase.CreateAsset(panel, PanelPath);
                note = "created " + PanelPath;
            }
            else
            {
                note = "exists";
                if (theme != null && panel.themeStyleSheet != theme)
                {
                    panel.themeStyleSheet = theme;
                    EditorUtility.SetDirty(panel);
                    note = "theme re-assigned";
                }
            }
            if (theme == null) note += "; WARNING: no ThemeStyleSheet at " + ThemePath;

            // diagnostic only: an asset without these references would not carry the UI shaders into a build
            try
            {
                var so = new SerializedObject(panel);
                SerializedProperty shader = so.FindProperty("m_RuntimeShader");
                if (shader != null && shader.objectReferenceValue == null)
                    note += "; WARNING: the asset has no reference to UI Toolkit's runtime shader (check the UI renders in a device build)";
            }
            catch (Exception) { }
            return note;
        }

        // ------------------------------------------------------------------ player settings

        static string Identity(bool fromMenu)
        {
            string note = "";
            string company = PlayerSettings.companyName;
            if (string.IsNullOrEmpty(company) || company == "DefaultCompany") PlayerSettings.companyName = PlaceholderCompany;
            if (PlayerSettings.productName != ProductName) PlayerSettings.productName = ProductName;

            string id = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            bool isDefault = string.IsNullOrEmpty(id) || id.StartsWith("com.DefaultCompany", StringComparison.OrdinalIgnoreCase)
                || id.StartsWith("com.Company.", StringComparison.OrdinalIgnoreCase) || id.StartsWith("com.unity3d.", StringComparison.OrdinalIgnoreCase);
            if (isDefault) PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PlaceholderAppId);
            id = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (id == PlaceholderAppId) note = "application id is the PLACEHOLDER " + PlaceholderAppId + " - confirm it before the first store upload";
            else note = "application id " + id + " kept";
            return note;
        }

        static string Orientation()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.useAnimatedAutorotation = true;
            PlayerSettings.statusBarHidden = true;
            return "landscape left/right only";
        }

        static string AndroidPlayer()
        {
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            AndroidArchitecture arch = AndroidArchitecture.ARM64;
            if (EditorPrefs.GetBool(Armv7Pref, false)) arch |= AndroidArchitecture.ARMv7;
            PlayerSettings.Android.targetArchitectures = arch;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;      // highest installed
            PlayerSettings.Android.forceInternetPermission = false;                                // offline game: no INTERNET permission unless an SDK needs it
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.renderOutsideSafeArea = true;                                   // the UI pads itself with the safe-area insets
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.androidIsGame = true;

            // The JSON save code reflects over fields: keep stripping at the gentlest level IL2CPP allows (and see link.xml).
            ManagedStrippingLevel level;
            if (!Enum.TryParse("Minimal", out level)) level = ManagedStrippingLevel.Low;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, level);
            PlayerSettings.stripEngineCode = false;
            return "IL2CPP, " + arch + ", min API 24, target API auto, managed stripping " + level;
        }

        static string Runtime()
        {
            PlayerSettings.colorSpace = ColorSpace.Gamma;          // UI colours are authored in sRGB: what you see is what you get
            PlayerSettings.gcIncremental = true;
            PlayerSettings.accelerometerFrequency = 0;             // unused sensor off (battery)
            PlayerSettings.muteOtherAudioSources = false;
            return "Gamma colour space, incremental GC, accelerometer off";
        }

        static string Splash()
        {
            // The Unity splash screen cannot be disabled on the Personal licence, so it is branded instead: the boot
            // card's night sky behind the sign, "Made with Unity" underneath. The game's own boot card (UiApp.BootCard)
            // draws the same picture, so the hand-over does not jump.
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0x05, 0x11, 0x1a, 0xff);
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
            PlayerSettings.SplashScreen.showUnityLogo = true;
            Sprite logo = SpriteAt(SplashLogoPath), back = SpriteAt(SplashBackPath);
            if (back != null) PlayerSettings.SplashScreen.background = back;
            if (logo == null)
            {
                PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
                return "night background, light Unity logo (no " + SplashLogoPath + " yet: run the ArtDump with --icons)";
            }
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2.4f, logo) };
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow;
            return "AREA 69 sign over the boot card's sky" + (back != null ? " (background image)" : "") + ", Made with Unity below";
        }

        /// <summary>Loads a texture as a single sprite, switching its importer over if it was imported as a plain texture.</summary>
        static Sprite SpriteAt(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static string Icon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) return "no " + IconPath + " yet (Unity's default icon is used)";
            string note;
            Texture2D[] current = PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Unknown);
            if (current != null && current.Length > 0 && current[0] == icon) note = "default icon already set";
            else { PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon }); note = "default icon = " + IconPath; }
#if UNITY_ANDROID
            note += "; " + AndroidIcons(icon);
#endif
            return note;
        }

#if UNITY_ANDROID
        /// <summary>Android launcher icons: adaptive (separate night and mark layers, Android 8+), round and legacy.</summary>
        static string AndroidIcons(Texture2D legacy)
        {
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBackPath);
            var fore = AssetDatabase.LoadAssetAtPath<Texture2D>(IconForePath);
            var round = AssetDatabase.LoadAssetAtPath<Texture2D>(IconRoundPath);
            var done = new List<string>();
            if (back != null && fore != null && SetIcons(UnityEditor.Android.AndroidPlatformIconKind.Adaptive, back, fore)) done.Add("adaptive");
            if (SetIcons(UnityEditor.Android.AndroidPlatformIconKind.Round, round != null ? round : legacy)) done.Add("round");
            if (SetIcons(UnityEditor.Android.AndroidPlatformIconKind.Legacy, legacy)) done.Add("legacy");
            return "android launcher icons: " + (done.Count > 0 ? string.Join(", ", done.ToArray()) : "none set");
        }

        /// <summary>Fills every density of one launcher icon kind with the same layers (Unity scales them down).</summary>
        static bool SetIcons(PlatformIconKind kind, params Texture2D[] layers)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, kind);
            if (icons == null || icons.Length == 0) return false;
            for (int i = 0; i < icons.Length; i++) icons[i].SetTextures(layers);
            PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, kind, icons);
            return true;
        }
#endif

        static string Quality()
        {
            // Flat vector art benefits from 4x MSAA (cheap on mobile tile-based GPUs); the frame rate is capped in code.
            int current = QualitySettings.GetQualityLevel();
            int count = QualitySettings.names.Length;
            for (int i = 0; i < count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.antiAliasing = 4;
                QualitySettings.vSyncCount = 0;
            }
            QualitySettings.SetQualityLevel(current, false);
            return count + " level(s): 4x MSAA, vSync off";
        }

        // ------------------------------------------------------------------ ARMv7 toggle

        [MenuItem("AREA 69/Build/Include ARMv7 (32-bit)", false, 40)]
        static void ToggleArmv7()
        {
            EditorPrefs.SetBool(Armv7Pref, !EditorPrefs.GetBool(Armv7Pref, false));
            AndroidPlayer();
        }

        [MenuItem("AREA 69/Build/Include ARMv7 (32-bit)", true)]
        static bool ToggleArmv7Validate()
        {
            UnityEditor.Menu.SetChecked("AREA 69/Build/Include ARMv7 (32-bit)", EditorPrefs.GetBool(Armv7Pref, false));
            return true;
        }
    }
}
