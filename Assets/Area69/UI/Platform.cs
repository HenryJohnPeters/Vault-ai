using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>A local notification the game would like the device to show while it is closed.</summary>
    public sealed class LocalNote
    {
        public string id;          // stable per purpose so re-scheduling replaces it (e.g. "expedition.14")
        public string channel;     // expeditions | lab | build | training | extinction | daily
        public string title, body;
        public long fireUtcMs;
    }

    /// <summary>
    /// Everything the game needs from the device. The UI layer talks only to this interface; the
    /// Unity host implements it for Android, the preview host implements it with in-memory fakes.
    /// Every callback must be invoked on the main thread. Nothing here may block.
    /// </summary>
    public interface IPlatform
    {
        // --- time & storage
        long WallUtcMs();
        DateTime LocalNow();
        ISaveStore Store { get; }
        string AppVersion { get; }

        // --- sound & feel (ids are SIMULATION ids; the host maps them to its sound bank)
        void Sfx(string id);
        /// <summary>base | battle | boss | menu | lab | wasteland | extinction | "" (silence). Cross-fades.</summary>
        void Music(string context);
        /// <summary>Spoken-style blip voice for a line of text. kind: dave | alien | robot. seed varies the timbre.</summary>
        void Voice(string kind, string text, uint seed);
        /// <summary>light | medium | heavy | success | fail.</summary>
        void Haptic(string kind);
        /// <summary>Volumes, haptics, quality/frame-rate and notification preferences changed.</summary>
        void ApplySettings(Settings settings);

        // --- sharing
        /// <summary>Renders the card (an ordinary VNode tree laid out at width x height logical pixels, art and
        /// text included) to a PNG and opens the system share sheet with it and the text.
        /// done(false) when sharing is unavailable; the UI then offers "copy text" instead.</summary>
        void Share(string title, string text, VNode card, int width, int height, Action<bool> done);
        void CopyText(string text);

        // --- store (sandbox until real products are configured; never charges on its own)
        bool StoreAvailable { get; }
        /// <summary>Localised price string from the store, or null when unknown (UI shows the hint price as "about").</summary>
        string PriceOf(string productId);
        /// <summary>done(true, null) only after the store confirms the purchase; the UI then calls Game.GrantProduct.</summary>
        void Purchase(string productId, Action<bool, string> done);
        /// <summary>Returns product ids the store says this account owns.</summary>
        void RestorePurchases(Action<List<string>, string> done);

        // --- ads (all optional; the game is fully playable when these return false)
        bool RewardedReady { get; }
        /// <summary>done(true) only when the reward was earned.</summary>
        void ShowRewarded(Action<bool> done);
        bool InterstitialReady { get; }
        void ShowInterstitial(Action done);
        /// <summary>Opens the consent / privacy options form where the ad SDK requires one. No-op otherwise.</summary>
        void ShowPrivacyOptions();

        // --- notifications
        bool NotificationsAllowed { get; }
        void RequestNotifications(Action<bool> done);
        /// <summary>Replaces everything previously scheduled with this list (empty list = cancel all).</summary>
        void ScheduleNotifications(List<LocalNote> notes);

        // --- misc
        void OpenUrl(string url);
        void Quit();
        /// <summary>Opt-in, anonymous, local-first analytics event (no personal data). May be a no-op.</summary>
        void Track(string name, Dictionary<string, string> props);
    }
}
