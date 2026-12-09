using System;
using System.Collections.Generic;
using Area69.UI;

namespace Area69.Unity
{
    // The seams between the platform and the optional SDKs. The defaults below (sandbox / null)
    // ship unless a real SDK package is installed, in which case the matching file in this folder
    // compiles (see the versionDefines in Area69.Unity.asmdef):
    //     A69_UNITY_IAP       com.unity.purchasing            -> UnityIapStore.cs
    //     A69_ADMOB           com.google.ads.mobile           -> AdMobAds.cs
    //     A69_NOTIFICATIONS   com.unity.mobile.notifications  -> MobileNotifications.cs
    // Every callback an adapter makes must arrive on the main thread (use MainThread.Post).

    public interface IStoreAdapter
    {
        bool Available { get; }
        /// <summary>Localised price, or null when unknown.</summary>
        string PriceOf(string productId);
        void Purchase(string productId, Action<bool, string> done);
        /// <summary>Game product ids (not SKUs) the store says this account owns.</summary>
        void Restore(Action<List<string>, string> done);
    }

    public interface IAdsAdapter
    {
        bool RewardedReady { get; }
        void ShowRewarded(Action<bool> done);
        bool InterstitialReady { get; }
        void ShowInterstitial(Action done);
        void ShowPrivacyOptions();
    }

    public interface INotificationsAdapter
    {
        /// <summary>False when no notification SDK is compiled in (the platform then reports NotificationsAllowed = false).</summary>
        bool Supported { get; }
        /// <summary>Cancels everything this app scheduled, then schedules the list.</summary>
        void Replace(List<LocalNote> notes);
    }

    /// <summary>Release default: there is no store. The UI hides or explains purchases; nothing can be charged.</summary>
    public sealed class NoStore : IStoreAdapter
    {
        public bool Available { get { return false; } }
        public string PriceOf(string productId) { return null; }
        public void Purchase(string productId, Action<bool, string> done) { if (done != null) done(false, "The store is not available in this build."); }
        public void Restore(Action<List<string>, string> done) { if (done != null) done(new List<string>(), "The store is not available in this build."); }
    }

    /// <summary>
    /// Editor / development builds only: a pretend store so purchase and restore flows can be tested.
    /// Every purchase "succeeds" after a short delay and is remembered in a local file. No money, no network.
    /// </summary>
    public sealed class SimulatedStore : IStoreAdapter
    {
        const string Key = "sandbox_store";
        readonly ISaveStore file;
        readonly Action<float, Action> after;
        readonly List<string> owned = new List<string>();

        public SimulatedStore(ISaveStore file, Action<float, Action> after)
        {
            this.file = file;
            this.after = after;
            string text = file.Read(Key);
            if (!string.IsNullOrEmpty(text))
                foreach (string line in text.Split('\n'))
                {
                    string id = line.Trim();
                    if (id.Length > 0 && !owned.Contains(id)) owned.Add(id);
                }
        }

        public bool Available { get { return true; } }
        public string PriceOf(string productId) { return null; }       // the UI then shows its "about ..." hint price

        public void Purchase(string productId, Action<bool, string> done)
        {
            after(0.6f, () =>
            {
                if (MetaData.Product(productId) == null) { if (done != null) done(false, "Unknown product (simulated store)."); return; }
                if (!owned.Contains(productId)) { owned.Add(productId); file.Write(Key, string.Join("\n", owned.ToArray())); }
                if (done != null) done(true, null);
            });
        }

        public void Restore(Action<List<string>, string> done)
        {
            after(0.4f, () => { if (done != null) done(new List<string>(owned), null); });
        }
    }

    /// <summary>Release default: no adverts at all.</summary>
    public sealed class NoAds : IAdsAdapter
    {
        public bool RewardedReady { get { return false; } }
        public void ShowRewarded(Action<bool> done) { if (done != null) done(false); }
        public bool InterstitialReady { get { return false; } }
        public void ShowInterstitial(Action done) { if (done != null) done(); }
        public void ShowPrivacyOptions() { }
    }

    /// <summary>Editor / development builds only: a "rewarded advert" that is just a one-second wait, so reward flows can be tested.</summary>
    public sealed class SimulatedAds : IAdsAdapter
    {
        readonly Action<float, Action> after;
        bool showing;
        public SimulatedAds(Action<float, Action> after) { this.after = after; }
        public bool RewardedReady { get { return !showing; } }
        public void ShowRewarded(Action<bool> done)
        {
            if (showing) { if (done != null) done(false); return; }
            showing = true;
            after(1.0f, () => { showing = false; if (done != null) done(true); });
        }
        public bool InterstitialReady { get { return false; } }
        public void ShowInterstitial(Action done) { if (done != null) done(); }
        public void ShowPrivacyOptions() { }
    }

    /// <summary>Default when com.unity.mobile.notifications is not installed.</summary>
    public sealed class NoNotifications : INotificationsAdapter
    {
        public bool Supported { get { return false; } }
        public void Replace(List<LocalNote> notes) { }
    }
}
