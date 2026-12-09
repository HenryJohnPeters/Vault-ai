using System;
using Area69.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// Creates the whole game at start-up; there are no hand-authored scenes or prefabs to wire.
    /// After the first scene has loaded it builds one persistent GameObject carrying a UIDocument
    /// (with a PanelSettings made at runtime), an AudioListener and the <see cref="AppDriver"/>.
    /// </summary>
    public static class Area69Boot
    {
        public const string ThemeResource = "UI/Area69Theme";
        static bool booted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // "Enter Play Mode without domain reload" keeps statics alive: start clean every time
            booted = false;
            MainThread.Clear();
            HostFonts.Reset();
            AndroidBits.ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (booted) return;
            booted = true;
            try { Create(); }
            catch (Exception e)
            {
                Debug.LogError("[AREA69] Boot failed: " + e.Message);
                Debug.LogException(e);
            }
        }

        static void Create()
        {
            // ---- device policy
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;                       // refined by settings.quality in ApplySettings
            Screen.sleepTimeout = SleepTimeout.SystemSetting;       // an idle game should let the phone sleep
            if (Application.isMobilePlatform)
            {
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }

            var go = new GameObject("AREA 69");
            go.SetActive(false);                                    // configure everything before any OnEnable runs
            UnityEngine.Object.DontDestroyOnLoad(go);

            // ---- panel: always 720 logical units tall, width follows the aspect ratio
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.name = "AREA69 panel (runtime)";
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1280, 720);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1f;                                       // 1 = match height
            panel.sortingOrder = 0f;

            ThemeStyleSheet theme = null;
            try { theme = Resources.Load<ThemeStyleSheet>(ThemeResource); } catch (Exception e) { Debug.LogException(e); }
            if (theme == null)
                Debug.LogError("[AREA69] Theme not found at Resources/" + ThemeResource + ".tss. Text fields and scroll views will look wrong. Run 'AREA 69/Validate' in the Editor.");
            else panel.themeStyleSheet = theme;

            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = panel;

            if (UnityEngine.Object.FindObjectOfType<AudioListener>() == null) go.AddComponent<AudioListener>();

            // UI Toolkit draws over whatever the cameras rendered; without any camera nothing clears the screen
            if (Camera.allCamerasCount == 0)
            {
                var camGo = new GameObject("Clear Camera");
                camGo.transform.SetParent(go.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.cullingMask = 0;
                cam.orthographic = true;
                cam.depth = -100f;
                cam.allowHDR = false;
                cam.useOcclusionCulling = false;
            }

            var driver = go.AddComponent<AppDriver>();
            driver.Init(doc, panel, theme);
            go.SetActive(true);
        }
    }

    /// <summary>
    /// The frame loop: feeds the UiApp, re-renders when its Version changes, and forwards the
    /// application life-cycle, the back button, the canvas size and the safe area.
    /// </summary>
    public sealed class AppDriver : MonoBehaviour
    {
        const float CanvasHeight = 720f;
        const float BackAgainSeconds = 2.5f;

        UIDocument doc;
        PanelSettings panel;
        ThemeStyleSheet theme;
        VisualElement root, mount;

        UiApp app;
        AndroidPlatform platform;
        UiRenderer ui;
        AudioHost audio;

        bool started, forceRender, metricsDirty = true, warnedHeight;
        int lastVersion = int.MinValue;
        int lastScreenW, lastScreenH;
        Rect lastSafe;
        float lastBackAt = -100f;
        int errors;

        public ThemeStyleSheet Theme { get { return theme; } }
        public UiApp App { get { return app; } }
        public UiRenderer Renderer { get { return ui; } }

        internal void Init(UIDocument document, PanelSettings panelSettings, ThemeStyleSheet themeSheet)
        {
            doc = document;
            panel = panelSettings;
            theme = themeSheet;
        }

        /// <summary>Forces a re-render on the next frame even if UiApp.Version did not change.</summary>
        public void RequestRender() { forceRender = true; }

        void Start()
        {
            try
            {
                root = doc != null ? doc.rootVisualElement : null;
                if (root == null)
                {
                    Debug.LogError("[AREA69] UIDocument has no root element; the UI cannot start.");
                    enabled = false;
                    return;
                }
                // fill the panel regardless of what the theme does with the document root
                root.style.position = Position.Absolute;
                root.style.left = 0f; root.style.top = 0f; root.style.right = 0f; root.style.bottom = 0f;
                root.pickingMode = PickingMode.Ignore;

                mount = new VisualElement { name = "area69-canvas" };
                mount.style.position = Position.Absolute;
                mount.style.left = 0f; mount.style.top = 0f; mount.style.right = 0f; mount.style.bottom = 0f;
                mount.style.overflow = Overflow.Hidden;
                root.Add(mount);
                root.RegisterCallback<GeometryChangedEvent>(evt => metricsDirty = true);

                HostConfig config = HostConfig.Load();
                audio = new AudioHost(gameObject, config.musicDiskCache);
                ui = new UiRenderer(mount, id => audio.Sfx(id));
                platform = new AndroidPlatform(this, audio, ui, config);
                app = new UiApp(platform);

                UpdateCanvasMetrics();
                app.Start();
                audio.Warm();
                started = true;
            }
            catch (Exception e)
            {
                Debug.LogError("[AREA69] Start failed: " + e.Message);
                Debug.LogException(e);
                enabled = false;
            }
        }

        void Update()
        {
            if (!started) return;
            MainThread.Drain(Report);

            float dt = Time.unscaledDeltaTime;
            if (!(dt > 0f)) dt = 0f;
            if (dt > 0.5f) dt = 0.5f;           // a hitch or a resume must not fast-forward UI timers (the simulation uses the wall clock)

            UpdateCanvasMetrics();
            if (Input.GetKeyDown(KeyCode.Escape)) Back();   // Android back arrives as Escape

            try { app.Frame(dt); } catch (Exception e) { Report(e); }
            try { platform.Tick(dt); } catch (Exception e) { Report(e); }

            if (app.Version != lastVersion || forceRender)
            {
                lastVersion = app.Version;
                forceRender = false;
                try
                {
                    VNode tree = app.Render();
                    if (tree != null) ui.Show(tree);
                }
                catch (Exception e) { Report(e); }
            }

            ui.ArtTime = (float)app.Time;
            try { ui.Tick(dt); } catch (Exception e) { Report(e); }
        }

        void Back()
        {
            bool handled = false;
            try { handled = app.OnBack(); } catch (Exception e) { Report(e); handled = true; }
            if (handled) return;
            // nothing left to close: leave only on a deliberate second press
            float now = Time.unscaledTime;
            if (now - lastBackAt <= BackAgainSeconds) { platform.Quit(); return; }
            lastBackAt = now;
            platform.ShowToast("Press back again to exit");
        }

        /// <summary>Canvas width and safe-area insets in logical units (the canvas is always 720 tall).</summary>
        void UpdateCanvasMetrics()
        {
            int sw = Screen.width, sh = Screen.height;
            Rect safe = Screen.safeArea;
            if (!metricsDirty && sw == lastScreenW && sh == lastScreenH && safe == lastSafe) return;
            if (sw <= 0 || sh <= 0) return;
            metricsDirty = false;
            lastScreenW = sw; lastScreenH = sh; lastSafe = safe;

            // what the panel settings ask for...
            float width = sw * CanvasHeight / sh;
            float pxPerUnit = sh / CanvasHeight;
            // ...and what the panel actually resolved to, once it has been laid out
            Rect layout = root.layout;
            if (!float.IsNaN(layout.width) && !float.IsNaN(layout.height) && layout.width > 50f && layout.height > 50f)
            {
                width = layout.width;
                pxPerUnit = sh / layout.height;
                if (!warnedHeight && Mathf.Abs(layout.height - CanvasHeight) > 1.5f)
                {
                    warnedHeight = true;
                    Debug.LogWarning("[AREA69] The panel is " + layout.height.ToString("0.#") + " units tall, expected 720. Check the PanelSettings scale mode.");
                }
            }

            app.CanvasWidth = Mathf.Round(width * 2f) / 2f;
            app.SafeLeft = Units(safe.xMin, pxPerUnit);
            app.SafeRight = Units(sw - safe.xMax, pxPerUnit);
            app.SafeBottom = Units(safe.yMin, pxPerUnit);              // Screen.safeArea has its origin at the bottom left
            app.SafeTop = Units(sh - safe.yMax, pxPerUnit);
            forceRender = true;
        }

        static float Units(float pixels, float pxPerUnit)
        {
            if (!(pixels > 0f) || !(pxPerUnit > 0f)) return 0f;
            return Mathf.Ceil(pixels / pxPerUnit);
        }

        void OnApplicationPause(bool paused)
        {
            if (!started) return;
            try { app.OnPause(paused); } catch (Exception e) { Report(e); }
            try
            {
                audio.SetPaused(paused);
                if (paused) platform.Flush();
                else { platform.OnResume(); metricsDirty = true; forceRender = true; }
            }
            catch (Exception e) { Report(e); }
        }

        void OnApplicationFocus(bool focused)
        {
            // Focus is NOT treated as pause: on Android the soft keyboard and permission prompts take focus
            // while the game is still on screen. Regaining focus only re-checks the layout.
            if (!started || !focused) return;
            metricsDirty = true;
        }

        void OnApplicationQuit()
        {
            if (!started) return;
            try { app.OnQuit(); } catch (Exception e) { Report(e); }
            try { platform.Flush(); } catch (Exception e) { Report(e); }
            try { audio.Dispose(); } catch (Exception) { }
            started = false;
        }

        void OnDestroy()
        {
            if (panel != null) Destroy(panel);
        }

        void Report(Exception e)
        {
            // keep running, but do not bury the log if something throws every frame
            if (errors++ < 25) Debug.LogException(e);
        }
    }
}
