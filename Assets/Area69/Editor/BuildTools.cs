using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Area69.EditorTools
{
    /// <summary>
    /// Android builds from the menu or the command line. Output goes to Builds/Android/ (git-ignored).
    ///
    ///   Unity -batchmode -projectPath . -buildTarget Android -executeMethod Area69.EditorTools.BuildTools.BuildDebugApk
    ///   Unity -batchmode -projectPath . -buildTarget Android -executeMethod Area69.EditorTools.BuildTools.BuildReleaseAab
    /// (the methods exit the Editor themselves with code 0 on success and 1 on failure)
    ///
    /// Release builds refuse to run without a keystore. Credentials are never stored in the project:
    /// they come from environment variables (or from what was typed into Player Settings > Publishing
    /// Settings in this Editor session):
    ///   A69_KEYSTORE        path to the .keystore / .jks file
    ///   A69_KEYSTORE_PASS   keystore password
    ///   A69_KEY_ALIAS       key alias
    ///   A69_KEY_PASS        key password
    /// Nothing here uploads anything anywhere.
    /// </summary>
    public static class BuildTools
    {
        public const string OutputDir = "Builds/Android";

        [MenuItem("AREA 69/Build/Debug APK", false, 20)]
        public static void BuildDebugApk() { Run(true, false, "area69-debug.apk"); }

        [MenuItem("AREA 69/Build/Release AAB (needs keystore)", false, 21)]
        public static void BuildReleaseAab() { Run(false, true, "area69-release.aab"); }

        [MenuItem("AREA 69/Build/Release APK (needs keystore)", false, 22)]
        public static void BuildReleaseApk() { Run(false, false, "area69-release.apk"); }

        [MenuItem("AREA 69/Build/Open Output Folder", false, 60)]
        static void OpenOutput()
        {
            Directory.CreateDirectory(OutputDir);
            EditorUtility.RevealInFinder(OutputDir);
        }

        static void Run(bool development, bool appBundle, string fileName)
        {
            bool ok = false;
            string message;
            // remember signing state so a debug build never leaves the project changed
            bool hadCustom = PlayerSettings.Android.useCustomKeystore;
            string hadStore = PlayerSettings.Android.keystoreName, hadAlias = PlayerSettings.Android.keyaliasName;
            bool envSigning = false;
            try
            {
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new Exception("Android Build Support is not installed. Add it in Unity Hub (with the Android SDK & NDK Tools and OpenJDK).");

                ProjectSetup.Apply(false);
                if (!File.Exists(ProjectSetup.ScenePath)) throw new Exception("Missing " + ProjectSetup.ScenePath + ". Run AREA 69/Setup Project.");

                if (development) PlayerSettings.Android.useCustomKeystore = false;      // Unity's debug keystore
                else envSigning = ConfigureReleaseSigning();

                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                    !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new Exception("Could not switch the build target to Android.");

                EditorUserBuildSettings.buildAppBundle = appBundle;
                Directory.CreateDirectory(OutputDir);
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = OutputDir + "/" + fileName,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = development ? BuildOptions.Development : BuildOptions.None
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                ok = summary.result == BuildResult.Succeeded;
                message = ok
                    ? "Built " + options.locationPathName + " (" + (summary.totalSize / (1024.0 * 1024.0)).ToString("0.0") + " MB, " + summary.totalTime.TotalMinutes.ToString("0.0") + " min)"
                    : "Build " + summary.result + " with " + summary.totalErrors + " error(s). See the Console.";
            }
            catch (Exception e)
            {
                message = e.Message;
            }
            finally
            {
                if (development) PlayerSettings.Android.useCustomKeystore = hadCustom;
                if (envSigning)
                {
                    // do not leave secrets from the environment sitting in the Editor's memory or settings
                    PlayerSettings.Android.keystorePass = "";
                    PlayerSettings.Android.keyaliasPass = "";
                    PlayerSettings.Android.keystoreName = hadStore;
                    PlayerSettings.Android.keyaliasName = hadAlias;
                    PlayerSettings.Android.useCustomKeystore = hadCustom;
                }
            }

            if (ok) Debug.Log("[AREA69] " + message); else Debug.LogError("[AREA69] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
            else EditorUtility.DisplayDialog("AREA 69 - Build", message, "OK");
        }

        /// <summary>Returns true when the keystore came from environment variables. Throws when none is configured.</summary>
        static bool ConfigureReleaseSigning()
        {
            string path = Environment.GetEnvironmentVariable("A69_KEYSTORE");
            string storePass = Environment.GetEnvironmentVariable("A69_KEYSTORE_PASS");
            string alias = Environment.GetEnvironmentVariable("A69_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("A69_KEY_PASS");

            if (!string.IsNullOrEmpty(path) || !string.IsNullOrEmpty(alias))
            {
                if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(storePass) || string.IsNullOrEmpty(alias) || string.IsNullOrEmpty(keyPass))
                    throw new Exception("Release signing: set all of A69_KEYSTORE, A69_KEYSTORE_PASS, A69_KEY_ALIAS and A69_KEY_PASS.");
                if (!File.Exists(path)) throw new Exception("Release signing: keystore not found at " + path);
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = path;
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPass;
                return true;
            }

            // otherwise accept a keystore entered by hand in Player Settings > Publishing Settings
            bool manual = PlayerSettings.Android.useCustomKeystore
                && !string.IsNullOrEmpty(PlayerSettings.Android.keystoreName) && File.Exists(PlayerSettings.Android.keystoreName)
                && !string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)
                && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName)
                && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass);
            if (!manual)
                throw new Exception("Release builds need a signing keystore. Either set the environment variables A69_KEYSTORE, A69_KEYSTORE_PASS, " +
                                    "A69_KEY_ALIAS and A69_KEY_PASS before starting Unity, or enter a custom keystore and its passwords in " +
                                    "Project Settings > Player > Publishing Settings. Keep the keystore and passwords out of the repository.");
            return false;
        }
    }
}
