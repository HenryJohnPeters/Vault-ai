using System;
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace Area69.EditorTools
{
    /// <summary>
    /// Keeps the Android back button reaching the game. AppDriver reads it as KeyCode.Escape, which Unity 2022.3
    /// gets from the KEYCODE_BACK key event. An app that targets API 36 (Android 16) has predictive back on by
    /// default, and then KEYCODE_BACK is no longer dispatched at all: Back would never close a dialog, and the
    /// back gesture would send the game to the background instead. ProjectSetup leaves the target API on
    /// "highest installed", so this happens as soon as SDK 36 is installed. Declaring
    /// android:enableOnBackInvokedCallback="false" keeps the classic key event; below API 36 that is already
    /// the default, and devices below API 33 ignore the attribute. It is not added when an explicit target API
    /// below 33 is set (aapt2 would not know it). An explicit value already in the manifest is kept.
    /// Any problem editing the manifest is only logged.
    /// </summary>
    public sealed class AndroidBackKey : IPostGenerateGradleAndroidProject
    {
        const string AndroidNs = "http://schemas.android.com/apk/res/android";
        const string Attribute = "enableOnBackInvokedCallback";

        public int callbackOrder { get { return 100; } }

        /// <param name="path">Root of the generated unityLibrary Gradle module.</param>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            try
            {
                // the attribute exists from API 33: Unity compiles against the target API, and aapt2 rejects unknown attributes
                int target = (int)PlayerSettings.Android.targetSdkVersion;          // 0 = highest installed
                if (target != 0 && target < 33) return;
                string manifest = Path.Combine(Path.Combine(Path.Combine(path, "src"), "main"), "AndroidManifest.xml");
                if (!File.Exists(manifest)) { Debug.LogWarning("[AREA69] Back key: no manifest at " + manifest + "; back may not work when targeting API 36+."); return; }
                var doc = new XmlDocument();
                doc.Load(manifest);
                var app = doc.SelectSingleNode("/manifest/application") as XmlElement;
                if (app == null) { Debug.LogWarning("[AREA69] Back key: no <application> in " + manifest + "; back may not work when targeting API 36+."); return; }
                if (app.HasAttribute(Attribute, AndroidNs)) return;
                XmlAttribute attr = doc.CreateAttribute("android", Attribute, AndroidNs);
                attr.Value = "false";
                app.SetAttributeNode(attr);
                doc.Save(manifest);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AREA69] Back key: could not add android:" + Attribute + "=\"false\" (" + e.Message + "); back may not work when targeting API 36+.");
            }
        }
    }
}
