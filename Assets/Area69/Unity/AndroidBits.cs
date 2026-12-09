using System;
using UnityEngine;
using UnityEngine.Android;

namespace Area69.Unity
{
    /// <summary>
    /// The few things that need Java: vibration, toasts, the share sheet and the notification
    /// permission. Plain AndroidJavaObject calls (no plugin, no custom manifest). Every method is a
    /// safe no-op off Android and swallows Java exceptions, returning false so callers can fall back.
    /// </summary>
    internal static class AndroidBits
    {
        public const string PostNotifications = "android.permission.POST_NOTIFICATIONS";

        static int sdk = -1;
        static AndroidJavaObject vibrator;
        static bool vibratorChecked, vibratorBroken;

        public static bool IsAndroid { get { return Application.platform == RuntimePlatform.Android; } }

        public static void ResetStatics() { sdk = -1; vibrator = null; vibratorChecked = false; vibratorBroken = false; }

        /// <summary>Android API level; 0 off Android or when it cannot be read.</summary>
        public static int SdkInt
        {
            get
            {
                if (sdk >= 0) return sdk;
                sdk = 0;
                if (!IsAndroid) return sdk;
                try
                {
                    using (var v = new AndroidJavaClass("android.os.Build$VERSION")) sdk = v.GetStatic<int>("SDK_INT");
                }
                catch (Exception) { sdk = 0; }
                return sdk;
            }
        }

        static AndroidJavaObject Activity()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        // ------------------------------------------------------------------ haptics

        /// <summary>One-shot vibration. amplitude 1..255 (ignored by devices without amplitude control). False = not delivered.</summary>
        public static bool Vibrate(long milliseconds, int amplitude)
        {
            if (!IsAndroid || vibratorBroken) return false;
            try
            {
                if (!EnsureVibrator()) return false;
                if (SdkInt >= 26)
                {
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, Mathf.Clamp(amplitude, 1, 255)))
                        vibrator.Call("vibrate", effect);
                }
                else vibrator.Call("vibrate", milliseconds);
                return true;
            }
            catch (Exception e) { VibratorFailed(e); return false; }
        }

        /// <summary>Pattern: timings in ms alternating wait/buzz from a leading wait; amplitudes 0..255 per segment.</summary>
        public static bool VibratePattern(long[] timings, int[] amplitudes)
        {
            if (!IsAndroid || vibratorBroken) return false;
            try
            {
                if (!EnsureVibrator()) return false;
                if (SdkInt >= 26)
                {
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1))
                        vibrator.Call("vibrate", effect);
                }
                else vibrator.Call("vibrate", timings, -1);
                return true;
            }
            catch (Exception e) { VibratorFailed(e); return false; }
        }

        static bool EnsureVibrator()
        {
            if (vibratorChecked) return vibrator != null;
            vibratorChecked = true;
            using (var activity = Activity())
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator != null && !vibrator.Call<bool>("hasVibrator")) { vibrator.Dispose(); vibrator = null; }
            return vibrator != null;
        }

        static void VibratorFailed(Exception e)
        {
            // typically a SecurityException when the VIBRATE permission did not make it into the manifest
            vibratorBroken = true;
            Debug.LogWarning("[AREA69] Vibration disabled for this session: " + e.Message);
        }

        // ------------------------------------------------------------------ toast

        public static bool Toast(string message)
        {
            if (!IsAndroid) return false;
            try
            {
                AndroidJavaObject activity = Activity();
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        using (var toastClass = new AndroidJavaClass("android.widget.Toast"))
                        using (var toast = toastClass.CallStatic<AndroidJavaObject>("makeText", activity, message, 0))
                            toast.Call("show");
                    }
                    catch (Exception) { }
                    finally { activity.Dispose(); }
                }));
                return true;
            }
            catch (Exception) { return false; }
        }

        // ------------------------------------------------------------------ share

        /// <summary>
        /// Puts the PNG into the shared Pictures/AREA69 collection through MediaStore (needs no storage
        /// permission on Android 10 / API 29 and later) and opens the system share sheet with that
        /// content:// URI plus the text. False on older Android or any failure (callers fall back to text).
        /// </summary>
        public static bool ShareImage(byte[] png, string displayName, string title, string text)
        {
            if (!IsAndroid || png == null || png.Length == 0 || SdkInt < 29) return false;
            try
            {
                using (var activity = Activity())
                using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (var values = new AndroidJavaObject("android.content.ContentValues"))
                using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                using (var collection = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
                {
                    values.Call("put", "_display_name", displayName);
                    values.Call("put", "mime_type", "image/png");
                    values.Call("put", "relative_path", "Pictures/AREA69");
                    using (var uri = resolver.Call<AndroidJavaObject>("insert", collection, values))
                    {
                        if (uri == null) return false;
                        using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                        {
                            if (stream == null) return false;
                            stream.Call("write", png);
                            stream.Call("flush");
                            stream.Call("close");
                        }
                        using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                        {
                            Chain(intent.Call<AndroidJavaObject>("setType", "image/png"));
                            Chain(intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri));
                            if (!string.IsNullOrEmpty(text)) Chain(intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text));
                            if (!string.IsNullOrEmpty(title)) Chain(intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.SUBJECT", title));
                            Chain(intent.Call<AndroidJavaObject>("addFlags", 1));      // FLAG_GRANT_READ_URI_PERMISSION
                            return StartChooser(activity, intent, title);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AREA69] Image share failed: " + e.Message);
                return false;
            }
        }

        public static bool ShareText(string title, string text)
        {
            if (!IsAndroid || string.IsNullOrEmpty(text)) return false;
            try
            {
                using (var activity = Activity())
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                {
                    Chain(intent.Call<AndroidJavaObject>("setType", "text/plain"));
                    Chain(intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text));
                    if (!string.IsNullOrEmpty(title)) Chain(intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.SUBJECT", title));
                    return StartChooser(activity, intent, title);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AREA69] Text share failed: " + e.Message);
                return false;
            }
        }

        static bool StartChooser(AndroidJavaObject activity, AndroidJavaObject intent, string title)
        {
            using (var intentClass = new AndroidJavaClass("android.content.Intent"))
            using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, string.IsNullOrEmpty(title) ? "Share" : title))
            {
                if (chooser == null) return false;
                activity.Call("startActivity", chooser);
                return true;
            }
        }

        /// <summary>Intent setters return the intent itself; release the extra local reference.</summary>
        static void Chain(AndroidJavaObject returned) { if (returned != null) returned.Dispose(); }

        // ------------------------------------------------------------------ notification permission

        /// <summary>True when the OS would currently show this app's notifications.</summary>
        public static bool NotificationsEnabled()
        {
            if (!IsAndroid) return false;
            try
            {
                if (SdkInt >= 33 && !Permission.HasUserAuthorizedPermission(PostNotifications)) return false;
                if (SdkInt >= 24)
                {
                    using (var activity = Activity())
                    using (var manager = activity.Call<AndroidJavaObject>("getSystemService", "notification"))
                        if (manager != null) return manager.Call<bool>("areNotificationsEnabled");
                }
                return true;
            }
            catch (Exception) { return false; }
        }

        /// <summary>
        /// Android 13+ (API 33): shows the POST_NOTIFICATIONS prompt. Older versions need no prompt.
        /// The callback is marshalled to the main thread and fires at most once.
        /// </summary>
        public static void RequestNotifications(Action<bool> done)
        {
            if (!IsAndroid) { done(false); return; }
            try
            {
                if (SdkInt < 33 || Permission.HasUserAuthorizedPermission(PostNotifications)) { done(NotificationsEnabled()); return; }
                bool answered = false;
                Action<bool> once = ok => MainThread.Post(() => { if (answered) return; answered = true; done(ok); });
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += name => once(true);
                callbacks.PermissionDenied += name => once(false);
                callbacks.PermissionDeniedAndDontAskAgain += name => once(false);
                Permission.RequestUserPermission(PostNotifications, callbacks);
            }
            catch (Exception) { done(false); }
        }
    }
}
