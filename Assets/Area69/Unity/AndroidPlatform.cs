// The notifications package only has an Android/Editor assembly: same condition as MobileNotifications.cs.
#if A69_NOTIFICATIONS && (UNITY_ANDROID || UNITY_EDITOR)
#define A69_NOTIFICATIONS_ON
#endif
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Area69.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// IPlatform for Android. It also runs in the Editor and in desktop players, where the
    /// device-only features (vibration, share sheet, notifications) fall back to harmless no-ops.
    ///
    /// Store and adverts are sandbox adapters by default: in release builds the store is simply
    /// unavailable and no advert is ever ready; in the Editor and in development builds a simulated
    /// store / rewarded advert "succeed" so flows can be tested. Nothing here can charge money or
    /// talk to the network. Real SDK adapters only exist when their packages are installed.
    /// </summary>
    public sealed class AndroidPlatform : IPlatform
    {
        struct Timer { public float at; public Action run; }

        readonly AppDriver driver;
        readonly AudioHost audio;
        readonly UiRenderer ui;
        readonly HostConfig config;
        readonly FileSaveStore store;
        readonly RingLog analytics;
        readonly IStoreAdapter storeAdapter;
        readonly IAdsAdapter ads;
        readonly INotificationsAdapter notifications;
        readonly List<Timer> timers = new List<Timer>();
        readonly bool devBuild;

        Settings settings;
        float clock;
        float lastHaptic = -1f;
        bool hapticsOn = true, analyticsOn;
        int appliedQuality = -1;
        bool notifAllowedCache; float notifCheckedAt = -100f;
        bool simulatedNotifGrant;
        Action<bool> pendingNotifRequest; float pendingNotifSince;
        bool sharing;

        public AndroidPlatform(AppDriver driver, AudioHost audio, UiRenderer ui, HostConfig config)
        {
            this.driver = driver;
            this.audio = audio;
            this.ui = ui;
            this.config = config ?? new HostConfig();
            devBuild = Application.isEditor || Debug.isDebugBuild;

            string root = Application.persistentDataPath;
            store = new FileSaveStore(Path.Combine(root, "saves"), msg => Debug.LogWarning("[AREA69] " + msg));
            analytics = new RingLog(Path.Combine(root, "analytics.log"), 400);

            // ---- store
#if A69_UNITY_IAP
            storeAdapter = new UnityIapStore(this.config);
#else
            if (devBuild && this.config.simulateStoreInDevBuilds) storeAdapter = new SimulatedStore(new FileSaveStore(Path.Combine(root, "sandbox")), After);
            else storeAdapter = new NoStore();
#endif
            // ---- adverts
#if A69_ADMOB
            ads = new AdMobAds(this.config);
#else
            if (devBuild && this.config.simulateAdsInDevBuilds) ads = new SimulatedAds(After);
            else ads = new NoAds();
#endif
            // ---- notifications
#if A69_NOTIFICATIONS_ON
            notifications = new MobileNotifications();
#else
            notifications = new NoNotifications();
#endif
        }

        // ================================================================== host plumbing (not part of IPlatform)

        /// <summary>Runs an action on the main thread after a delay (unscaled seconds).</summary>
        public void After(float seconds, Action run)
        {
            if (run == null) return;
            timers.Add(new Timer { at = clock + Mathf.Max(0f, seconds), run = run });
        }

        /// <summary>Called every frame by the driver.</summary>
        public void Tick(float dt)
        {
            clock += dt;
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                if (timers[i].at > clock) continue;
                Action run = timers[i].run;
                timers.RemoveAt(i);
                try { run(); } catch (Exception e) { Debug.LogException(e); }
            }
            if (audio != null) audio.Tick(dt);
            if (analytics.Pending >= 40) analytics.Flush();
        }

        /// <summary>App went to the background or is quitting: make sure nothing is only in memory.</summary>
        public void Flush()
        {
            if (analyticsOn) analytics.Flush();
        }

        /// <summary>App came back to the foreground.</summary>
        public void OnResume()
        {
            notifCheckedAt = -100f;
            // a permission prompt that never called back is settled by looking at the result
            if (pendingNotifRequest != null && clock - pendingNotifSince > 0.5f) After(1.0f, SettleNotificationRequest);
        }

        public void ShowToast(string message)
        {
            if (!AndroidBits.Toast(message)) Debug.Log("[AREA69] " + message);
        }

        // ================================================================== time & storage

        public long WallUtcMs() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }
        public DateTime LocalNow() { return DateTime.Now; }
        public ISaveStore Store { get { return store; } }
        public string AppVersion { get { return Application.version; } }

        // ================================================================== sound & feel

        public void Sfx(string id) { if (audio != null) audio.Sfx(id); }
        public void Music(string context) { if (audio != null) audio.Music(context); }
        public void Voice(string kind, string text, uint seed) { if (audio != null) audio.Voice(kind, text, seed); }

        public void Haptic(string kind)
        {
            if (!hapticsOn || !AndroidBits.IsAndroid) return;
            if (clock - lastHaptic < 0.04f) return;
            lastHaptic = clock;
            bool ok;
            bool strong = false;
            switch (kind)
            {
                case "medium": ok = AndroidBits.Vibrate(22, 140); break;
                case "heavy": ok = AndroidBits.Vibrate(45, 255); strong = true; break;
                case "success": ok = AndroidBits.VibratePattern(new long[] { 0, 14, 70, 26 }, new[] { 0, 110, 0, 200 }); strong = true; break;
                case "fail": ok = AndroidBits.VibratePattern(new long[] { 0, 40, 60, 40 }, new[] { 0, 180, 0, 180 }); strong = true; break;
                default: ok = AndroidBits.Vibrate(12, 70); break;     // light
            }
            if (!ok && strong) FallbackVibrate();
        }

        static void FallbackVibrate()
        {
            // Referencing Handheld.Vibrate is also what makes Unity add android.permission.VIBRATE to the
            // generated manifest, so no hand-written AndroidManifest.xml is needed for haptics.
#if UNITY_ANDROID || UNITY_IOS
            try { Handheld.Vibrate(); } catch (Exception) { }
#endif
        }

        public void ApplySettings(Settings s)
        {
            settings = s;
            if (s == null) return;
            if (audio != null) audio.SetVolumes(s.music, s.sfx, s.voice);
            hapticsOn = s.haptics;
            if (ui != null) ui.ReducedMotion = s.reducedMotion;

            if (s.quality != appliedQuality)
            {
                appliedQuality = s.quality;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = s.quality <= 0 ? 30 : 60;       // battery saver / balanced / fancy
            }

            if (analyticsOn && !s.analytics) analytics.Erase();               // opting out forgets what was kept
            analyticsOn = s.analytics;
            if (driver != null) driver.RequestRender();
        }

        // ================================================================== sharing

        public void Share(string title, string text, VNode card, int width, int height, Action<bool> done)
        {
            if (sharing || driver == null) { if (done != null) done(false); return; }
            sharing = true;
            driver.StartCoroutine(ShareRoutine(title ?? "", text ?? "", card, width, height, done));
        }

        IEnumerator ShareRoutine(string title, string text, VNode card, int width, int height, Action<bool> done)
        {
            byte[] png = null;
            var capture = new ShareCard();
            if (capture.Begin(card, width, height, driver.Theme, ui != null ? ui.ArtTime : 0f))
            {
                // layout happens on the first panel update and the repaint into the texture on the next
                yield return null;
                yield return null;
                yield return null;
                yield return new WaitForEndOfFrame();       // off-screen panels are repainted late in the frame: read after that
                png = capture.Finish();
            }

            bool ok = false;
            try
            {
                if (png != null)
                {
                    string name = "area69-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png";
                    string dir = Path.Combine(Application.temporaryCachePath, "share");
                    Directory.CreateDirectory(dir);
                    string file = Path.Combine(dir, "card.png");            // one file, overwritten each time
                    File.WriteAllBytes(file, png);
                    ok = AndroidBits.ShareImage(png, name, title, text);
                    if (!ok && !AndroidBits.IsAndroid) Debug.Log("[AREA69] Share card written to " + file + " (no share sheet on this platform).");
                }
                if (!ok) ok = AndroidBits.ShareText(title, text);
            }
            catch (Exception e) { Debug.LogWarning("[AREA69] Share failed: " + e.Message); ok = false; }

            sharing = false;
            if (done != null)
            {
                try { done(ok); } catch (Exception e) { Debug.LogException(e); }
            }
        }

        public void CopyText(string text)
        {
            try { GUIUtility.systemCopyBuffer = text ?? ""; } catch (Exception) { }
        }

        // ================================================================== store

        public bool StoreAvailable { get { return storeAdapter.Available; } }
        public string PriceOf(string productId) { try { return storeAdapter.PriceOf(productId); } catch (Exception) { return null; } }

        public void Purchase(string productId, Action<bool, string> done)
        {
            try { storeAdapter.Purchase(productId, done); }
            catch (Exception e) { Debug.LogException(e); if (done != null) done(false, "The purchase could not be started."); }
        }

        public void RestorePurchases(Action<List<string>, string> done)
        {
            try { storeAdapter.Restore(done); }
            catch (Exception e) { Debug.LogException(e); if (done != null) done(new List<string>(), "Restore failed."); }
        }

        // ================================================================== adverts

        public bool RewardedReady { get { try { return ads.RewardedReady; } catch (Exception) { return false; } } }
        public void ShowRewarded(Action<bool> done)
        {
            try { ads.ShowRewarded(done); }
            catch (Exception e) { Debug.LogException(e); if (done != null) done(false); }
        }
        public bool InterstitialReady { get { try { return ads.InterstitialReady; } catch (Exception) { return false; } } }
        public void ShowInterstitial(Action done)
        {
            try { ads.ShowInterstitial(done); }
            catch (Exception e) { Debug.LogException(e); if (done != null) done(); }
        }
        public void ShowPrivacyOptions() { try { ads.ShowPrivacyOptions(); } catch (Exception e) { Debug.LogException(e); } }

        // ================================================================== notifications

        public bool NotificationsAllowed
        {
            get
            {
                if (!notifications.Supported) return false;
                if (!AndroidBits.IsAndroid) return simulatedNotifGrant;           // Editor: pretend, so the UI flow can be tested
                if (clock - notifCheckedAt > 2f)                                  // JNI is too slow to ask on every render
                {
                    notifCheckedAt = clock;
                    notifAllowedCache = AndroidBits.NotificationsEnabled();
                }
                return notifAllowedCache;
            }
        }

        public void RequestNotifications(Action<bool> done)
        {
            if (done == null) done = ok => { };
            if (!notifications.Supported) { done(false); return; }
            if (!AndroidBits.IsAndroid) { simulatedNotifGrant = true; After(0.3f, () => done(true)); return; }
            if (pendingNotifRequest != null) { done(false); return; }
            pendingNotifRequest = done;
            pendingNotifSince = clock;
            AndroidBits.RequestNotifications(ok =>
            {
                if (pendingNotifRequest == null) return;
                Action<bool> cb = pendingNotifRequest;
                pendingNotifRequest = null;
                notifCheckedAt = -100f;
                cb(ok);
            });
        }

        void SettleNotificationRequest()
        {
            if (pendingNotifRequest == null) return;
            Action<bool> cb = pendingNotifRequest;
            pendingNotifRequest = null;
            notifCheckedAt = -100f;
            cb(AndroidBits.NotificationsEnabled());
        }

        public void ScheduleNotifications(List<LocalNote> notes)
        {
            if (!notifications.Supported) return;
            try
            {
                var list = new List<LocalNote>();
                long now = WallUtcMs();
                if (notes != null)
                    foreach (LocalNote n in notes)
                    {
                        if (n == null || n.fireUtcMs <= now + 5000 || string.IsNullOrEmpty(n.title)) continue;
                        list.Add(n);
                        if (list.Count >= 48) break;
                    }
                notifications.Replace(list);
            }
            catch (Exception e) { Debug.LogWarning("[AREA69] Scheduling notifications failed: " + e.Message); }
        }

        // ================================================================== misc

        public void OpenUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            bool allowed = url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) || url.StartsWith("market://", StringComparison.OrdinalIgnoreCase);
            if (!allowed) { Debug.LogWarning("[AREA69] Refused to open URL: " + url); return; }
            try { Application.OpenURL(url); } catch (Exception e) { Debug.LogWarning("[AREA69] OpenURL failed: " + e.Message); }
        }

        public void Quit()
        {
            Flush();
            if (Application.isEditor) { Debug.Log("[AREA69] Quit requested (ignored in the Editor: stop Play mode instead)."); return; }
            Application.Quit();
        }

        public void Track(string name, Dictionary<string, string> props)
        {
            if (!analyticsOn || string.IsNullOrEmpty(name)) return;     // strictly opt-in, strictly local
            analytics.Add(WallUtcMs(), name, props);
        }
    }
}
