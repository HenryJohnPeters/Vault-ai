using System;
using Area69.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// Creates the whole game at start-up; there are no hand-authored scenes or prefabs to wire.
    /// After the first scene has loaded it builds one persistent GameObject carrying a UIDocument,
    /// an AudioListener and the <see cref="AppDriver"/>.
    ///
    /// The UIDocument's PanelSettings is a runtime copy of Resources/UI/Area69Panel.asset (created
    /// by the Editor's "AREA 69/Setup Project"). The asset matters in player builds: a PanelSettings
    /// asset carries serialized references to UI Toolkit's shaders, which is what gets those shaders
    /// into the build. A PanelSettings made purely in code works in the Editor but can leave a built
    /// player with nothing to draw the UI with, so that path is only the fallback.
    /// </summary>
    public static class Area69Boot
    {
        public const string ThemeResource = "UI/Area69Theme";
        public const string PanelResource = "UI/Area69Panel";
        /// <summary>The canvas is always 720 units tall and between these widths (16:9 to 21:9); other aspect ratios are letterboxed.</summary>
        public const int MinCanvasWidth = 1280, MaxCanvasWidth = 1680, CanvasHeight = 720;
        static bool booted;

        /// <summary>A fresh runtime PanelSettings (never the asset itself, so Play mode cannot dirty it).</summary>
        internal static PanelSettings NewPanel(string name, ThemeStyleSheet theme)
        {
            PanelSettings panel = null;
            try
            {
                var template = Resources.Load<PanelSettings>(PanelResource);
                if (template != null) panel = UnityEngine.Object.Instantiate(template);
            }
            catch (Exception e) { Debug.LogException(e); }
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                Debug.LogWarning("[AREA69] Resources/" + PanelResource + ".asset not found: using a PanelSettings made in code. " +
                                 "That is fine in the Editor, but a built player may show no UI. Run 'AREA 69/Setup Project' in the Editor.");
            }
            panel.name = name;
            panel.hideFlags = HideFlags.DontSave;
            if (theme != null) panel.themeStyleSheet = theme;
            panel.targetTexture = null;
            return panel;
        }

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

            ThemeStyleSheet theme = null;
            try { theme = Resources.Load<ThemeStyleSheet>(ThemeResource); } catch (Exception e) { Debug.LogException(e); }

            // ---- panel: "Expand" never gives less than 1280 x 720 logical units, whatever the aspect ratio:
            //      16:9 and wider -> 720 tall and wider than 1280; narrower (tablets) -> 1280 wide and taller than 720.
            //      AppDriver then centres a 720-tall canvas of 1280..1680 units in it.
            PanelSettings panel = NewPanel("AREA69 panel (runtime)", theme);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(MinCanvasWidth, CanvasHeight);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.scale = 1f;
            panel.sortingOrder = 0f;
            panel.targetDisplay = 0;
            panel.clearColor = false;
            if (theme == null) theme = panel.themeStyleSheet;
            if (theme == null)
                Debug.LogError("[AREA69] Theme not found at Resources/" + ThemeResource + ".tss. Text fields and scroll views will look wrong. Run 'AREA 69/Validate' in the Editor.");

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
        const float CanvasHeight = Area69Boot.CanvasHeight;
        const float BackAgainSeconds = 2.5f;

        UIDocument doc;
        PanelSettings panel;
        ThemeStyleSheet theme;
        VisualElement root, mount;

        UiApp app;
        AndroidPlatform platform;
        UiRenderer ui;
        AudioHost audio;

        bool started, forceRender, metricsDirty = true, warnedHeight, backKeyBroken;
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

                // the canvas: placed and sized by UpdateCanvasMetrics (centred, 720 tall, 1280..1680 wide)
                mount = new VisualElement { name = "area69-canvas" };
                mount.style.position = Position.Absolute;
                mount.style.left = 0f; mount.style.top = 0f;
                mount.style.width = Area69Boot.MinCanvasWidth; mount.style.height = CanvasHeight;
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

            try { UpdateCanvasMetrics(); } catch (Exception e) { Report(e); }
            if (BackPressed()) Back();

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

        /// <summary>Android back arrives as Escape through the legacy Input Manager.</summary>
        bool BackPressed()
        {
            if (backKeyBroken) return false;
            try { return Input.GetKeyDown(KeyCode.Escape); }
            catch (Exception e)
            {
                // UnityEngine.Input throws on every call when Player Settings > Active Input Handling is "Input System Package (New)" only
                backKeyBroken = true;
                Debug.LogError("[AREA69] The back button is disabled: " + e.Message + " Set Project Settings > Player > Active Input Handling to 'Input Manager (Old)' or 'Both'.");
                return false;
            }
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

        /// <summary>
        /// Places the canvas and reports its width and the safe-area insets in logical units.
        /// The canvas is always 720 units tall and 1280..1680 wide - the range the screens are designed and tested
        /// for (the preview host clamps to the same range). On a narrower screen (4:3 / 16:10 tablets) the panel is
        /// taller than 720 units and the canvas is centred vertically; on a wider one than 21:9 it is centred
        /// horizontally. The bars are simply the black camera clear behind the UI.
        /// </summary>
        void UpdateCanvasMetrics()
        {
            int sw = Screen.width, sh = Screen.height;
            Rect safe = Screen.safeArea;
            if (!metricsDirty && sw == lastScreenW && sh == lastScreenH && safe == lastSafe) return;
            if (sw <= 0 || sh <= 0) return;
            metricsDirty = false;
            lastScreenW = sw; lastScreenH = sh; lastSafe = safe;

            // what the panel settings ask for (pixels per unit, panel size in units)...
            float pxPerUnit = Mathf.Min(sw / (float)Area69Boot.MinCanvasWidth, sh / CanvasHeight);
            float panelW = sw / pxPerUnit, panelH = sh / pxPerUnit;
            // ...and what the panel actually resolved to, once it has been laid out
            Rect layout = root.layout;
            if (!float.IsNaN(layout.width) && !float.IsNaN(layout.height) && layout.width > 50f && layout.height > 50f)
            {
                panelW = layout.width; panelH = layout.height;
                pxPerUnit = sw / panelW;
                if (!warnedHeight && (panelH < CanvasHeight - 1.5f || panelW < Area69Boot.MinCanvasWidth - 1.5f))
                {
                    warnedHeight = true;
                    Debug.LogWarning("[AREA69] The panel is " + panelW.ToString("0.#") + " x " + panelH.ToString("0.#") + " units, expected at least 1280 x 720. Check the PanelSettings scale mode (Scale With Screen Size, 1280 x 720, Expand).");
                }
            }

            float width = Mathf.Clamp(Mathf.Floor(panelW * 2f) / 2f, Area69Boot.MinCanvasWidth, Area69Boot.MaxCanvasWidth);
            float left = Mathf.Max(0f, (panelW - width) * 0.5f);
            float top = Mathf.Max(0f, (panelH - CanvasHeight) * 0.5f);
            left = Mathf.Round(left * pxPerUnit) / pxPerUnit;           // keep the canvas on whole device pixels
            top = Mathf.Round(top * pxPerUnit) / pxPerUnit;
            mount.style.left = left; mount.style.top = top;
            mount.style.width = width; mount.style.height = CanvasHeight;

            // safe-area insets, less whatever the letterbox bars already keep clear
            app.CanvasWidth = width;
            app.SafeLeft = Inset(safe.xMin / pxPerUnit - left);
            app.SafeRight = Inset((sw - safe.xMax) / pxPerUnit - (panelW - left - width));
            app.SafeBottom = Inset(safe.yMin / pxPerUnit - (panelH - top - CanvasHeight));     // Screen.safeArea has its origin at the bottom left
            app.SafeTop = Inset((sh - safe.yMax) / pxPerUnit - top);
            forceRender = true;
        }

        static float Inset(float units)
        {
            if (!(units > 0.01f)) return 0f;
            return Mathf.Ceil(units);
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
