using System;
using Area69.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// Renders a VNode card to PNG bytes with an off-screen UI Toolkit panel: a second runtime
    /// PanelSettings whose targetTexture is a RenderTexture, a second UIDocument and a second
    /// UiRenderer (the very same code that draws the game). Begin() builds it, the caller waits a
    /// few frames for layout + repaint, Finish() reads the pixels back and destroys everything.
    /// </summary>
    internal sealed class ShareCard
    {
        GameObject go;
        PanelSettings panel;
        RenderTexture rt;
        UiRenderer renderer;
        int pxW, pxH;

        public bool Begin(VNode card, int width, int height, ThemeStyleSheet theme, float artTime)
        {
            try
            {
                if (card == null || width <= 0 || height <= 0) return false;
                // small cards are rendered at 2x so they stay crisp when shared
                int scale = (width <= 1024 && height <= 1024) ? 2 : 1;
                pxW = width * scale; pxH = height * scale;
                if (pxW > SystemInfo.maxTextureSize || pxH > SystemInfo.maxTextureSize) return false;

                rt = new RenderTexture(pxW, pxH, 24, RenderTextureFormat.ARGB32);
                rt.name = "AREA69 share card";
                if (!rt.Create()) { Cleanup(); return false; }

                panel = Area69Boot.NewPanel("AREA69 share panel", theme);       // same shader-carrying asset as the main panel
                panel.scaleMode = PanelScaleMode.ConstantPixelSize;
                panel.scale = scale;
                panel.targetDisplay = 0;
                panel.targetTexture = rt;
                panel.clearColor = true;
                panel.colorClearValue = new Color(0f, 0f, 0f, 0f);
                panel.sortingOrder = -100f;

                go = new GameObject("AREA69 share card");
                go.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(go);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                go.SetActive(true);

                VisualElement root = doc.rootVisualElement;
                if (root == null) { Cleanup(); return false; }
                root.pickingMode = PickingMode.Ignore;
                root.style.position = Position.Absolute;
                root.style.left = 0f; root.style.top = 0f;
                root.style.width = width; root.style.height = height;

                var mount = new VisualElement { name = "area69-share" };
                mount.style.width = width; mount.style.height = height;
                mount.style.overflow = Overflow.Hidden;
                root.Add(mount);

                renderer = new UiRenderer(mount, null) { ReducedMotion = true, ArtTime = artTime };
                // the same wrapper the preview host renders cards in: a fixed-size "root" box
                renderer.Show(V.Box("root", card).St(new Style().Size(width, height)));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AREA69] Share card could not be set up: " + e.Message);
                Cleanup();
                return false;
            }
        }

        /// <summary>PNG bytes, or null. Always releases the off-screen panel.</summary>
        public byte[] Finish()
        {
            Texture2D tex = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                if (rt == null) return null;
                RenderTexture.active = rt;
                tex = new Texture2D(pxW, pxH, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, pxW, pxH), 0, 0, false);
                tex.Apply(false, false);
                return ImageConversion.EncodeToPNG(tex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AREA69] Share card capture failed: " + e.Message);
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                if (tex != null) UnityEngine.Object.Destroy(tex);
                Cleanup();
            }
        }

        void Cleanup()
        {
            try
            {
                if (renderer != null) { renderer.Clear(); renderer = null; }
                if (go != null) { UnityEngine.Object.Destroy(go); go = null; }
                if (panel != null) { panel.targetTexture = null; UnityEngine.Object.Destroy(panel); panel = null; }
                if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); rt = null; }
            }
            catch (Exception) { }
        }
    }
}
