using System;
using System.Collections.Generic;
using System.IO;
using Area69.Art;
using Area69.UI;

namespace Area69.Preview
{
    /// <summary>Save text as files under a folder (dotnet/out/preview by default).</summary>
    sealed class FileSaveStore : ISaveStore
    {
        readonly string dir;
        public FileSaveStore(string directory) { dir = directory; Directory.CreateDirectory(dir); }
        string PathOf(string key)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in key) sb.Append(char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_' ? c : '_');
            return Path.Combine(dir, sb + ".sav");
        }
        public string Read(string key) { string p = PathOf(key); return File.Exists(p) ? File.ReadAllText(p) : null; }
        public void Write(string key, string text) { string p = PathOf(key); string tmp = p + ".tmp"; File.WriteAllText(tmp, text); File.Move(tmp, p, true); }
        public void Delete(string key) { string p = PathOf(key); if (File.Exists(p)) File.Delete(p); }
    }

    /// <summary>
    /// Device services for the preview: a controllable clock, file saves, a sandbox store that asks the page to
    /// confirm, adverts that always complete, and a log of every sound / haptic / notification / analytics call.
    /// </summary>
    sealed class FakePlatform : IPlatform
    {
        public readonly List<string> Log = new List<string>();
        public readonly List<Action> Deferred = new List<Action>();
        public long SkipMs;
        public string MusicNow = "";
        public bool Allowed;
        public bool Quitted;
        public string PendingPurchase;
        public Action<bool, string> PendingPurchaseDone;
        public readonly List<string> Owned = new List<string>();
        public Settings LastSettings;
        public List<LocalNote> Scheduled = new List<LocalNote>();
        readonly ISaveStore store;
        readonly string outDir;
        int shareSerial;

        public FakePlatform(string dir) { outDir = dir; store = new FileSaveStore(dir); }

        void L(string s) { Log.Add(s); if (Log.Count > 600) Log.RemoveRange(0, 100); }

        /// <summary>Play-tests pin the clock (/api/reset?clock=2026-03-02T08:30:00) so a run does not depend on the time of day it is started.</summary>
        public DateTime? FixedStart;
        readonly DateTime realStart = DateTime.UtcNow;
        double RealElapsedMs { get { return (DateTime.UtcNow - realStart).TotalMilliseconds; } }
        public long WallUtcMs()
        {
            if (FixedStart.HasValue) return new DateTimeOffset(DateTime.SpecifyKind(FixedStart.Value, DateTimeKind.Utc)).ToUnixTimeMilliseconds() + (long)RealElapsedMs + SkipMs;
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + SkipMs;
        }
        public DateTime LocalNow()
        {
            if (FixedStart.HasValue) return FixedStart.Value.AddMilliseconds(RealElapsedMs + SkipMs);
            return DateTime.Now.AddMilliseconds(SkipMs);
        }
        public ISaveStore Store { get { return store; } }
        public string AppVersion { get { return "0.1.0-preview"; } }

        public void Sfx(string id) { L("sfx " + id); }
        public void Music(string context) { MusicNow = context; L("music " + context); }
        public void Voice(string kind, string text, uint seed) { L("voice " + kind + " " + text); }
        public void Haptic(string kind) { L("haptic " + kind); }
        public void ApplySettings(Settings settings) { LastSettings = settings; L("settings music=" + settings.music.ToString("0.0") + " sfx=" + settings.sfx.ToString("0.0") + " voice=" + settings.voice.ToString("0.0") + " quality=" + settings.quality + " large=" + settings.largeText + " reduced=" + settings.reducedMotion); }

        public void Share(string title, string text, VNode card, int width, int height, Action<bool> done)
        {
            string file = Path.Combine(outDir, "share-" + (++shareSerial) + ".html");
            try { File.WriteAllText(file, Html.Standalone(card, width, height, title)); } catch (Exception e) { L("share failed " + e.Message); }
            L("share \"" + title + "\" -> " + file + " | " + text);
            bool ok = !ShareFails;
            Deferred.Add(() => done(ok));
        }
        /// <summary>Play-tests set this to exercise the "nowhere to share to" path.</summary>
        public bool ShareFails;
        public void CopyText(string text) { L("copy " + text); }

        public bool StoreOff;   // preview cheat: pretend the device has no store
        public bool StoreAvailable { get { return !StoreOff; } }
        public string PriceOf(string productId) { return null; }
        public void Purchase(string productId, Action<bool, string> done)
        {
            L("purchase requested " + productId);
            if (PendingPurchaseDone != null) { var old = PendingPurchaseDone; Deferred.Add(() => old(false, "Superseded.")); }
            PendingPurchase = productId; PendingPurchaseDone = done;
        }
        public void ResolvePurchase(bool ok)
        {
            if (PendingPurchaseDone == null) return;
            var done = PendingPurchaseDone; string id = PendingPurchase;
            PendingPurchase = null; PendingPurchaseDone = null;
            if (ok && !Owned.Contains(id)) Owned.Add(id);
            L("purchase " + id + (ok ? " confirmed (sandbox)" : " cancelled"));
            Deferred.Add(() => done(ok, ok ? null : "Cancelled."));
        }
        public void RestorePurchases(Action<List<string>, string> done) { L("restore purchases"); var copy = new List<string>(Owned); Deferred.Add(() => done(copy, null)); }

        public bool RewardedReady { get { return true; } }
        public void ShowRewarded(Action<bool> done) { L("rewarded shown (always completes)"); Deferred.Add(() => done(true)); }
        public bool InterstitialOff;   // preview cheat: pretend no interstitial is loaded
        public int Interstitials;
        public bool InterstitialReady { get { return !InterstitialOff; } }
        public void ShowInterstitial(Action done) { Interstitials++; L("interstitial shown"); Deferred.Add(done); }
        public void ShowPrivacyOptions() { L("privacy options opened"); }

        public bool NotificationsAllowed { get { return Allowed; } }
        public void RequestNotifications(Action<bool> done) { Allowed = true; L("notifications permission granted"); Deferred.Add(() => done(true)); }
        public void ScheduleNotifications(List<LocalNote> notes)
        {
            Scheduled = new List<LocalNote>(notes);
            L("notifications scheduled: " + notes.Count);
            for (int i = 0; i < notes.Count; i++) L("  note " + notes[i].id + " [" + notes[i].channel + "] " + notes[i].title + " :: " + notes[i].body + " @" + notes[i].fireUtcMs);
        }

        public void OpenUrl(string url) { L("open " + url); }
        public void Quit() { Quitted = true; L("quit"); }
        public void Track(string name, Dictionary<string, string> props)
        {
            var parts = new List<string>();
            if (props != null) foreach (var kv in props) parts.Add(kv.Key + "=" + kv.Value);
            L("track " + name + " " + string.Join(",", parts));
        }

        /// <summary>Runs callbacks the platform owes the app (advert finished, purchase confirmed…) on the "main thread".</summary>
        public void RunDeferred()
        {
            if (Deferred.Count == 0) return;
            var list = new List<Action>(Deferred);
            Deferred.Clear();
            for (int i = 0; i < list.Count; i++) list[i]();
        }
    }
}
