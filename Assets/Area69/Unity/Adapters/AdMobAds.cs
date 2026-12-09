// OPTIONAL real adverts. Compiled only when the Google Mobile Ads Unity plugin (com.google.ads.mobile,
// 8.5 or newer) is installed (A69_ADMOB, see Area69.Unity.asmdef). Written against the documented
// GoogleMobileAds.Api / GoogleMobileAds.Ump.Api surface.
// If the plugin was imported as a .unitypackage instead of through the Package Manager, the define is
// not set automatically: add A69_ADMOB to Player Settings > Scripting Define Symbols.
// NOTE: never compiled or run in the environment this was written in - expect to review it when
// the plugin and the owner's AdMob app id exist. Ad unit ids come from Resources/Config/area69_config.json,
// which ships with Google's public TEST units only.
#if A69_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Area69.Unity
{
    public sealed class AdMobAds : IAdsAdapter
    {
        readonly string rewardedId, interstitialId;
        RewardedAd rewarded;
        InterstitialAd interstitial;
        bool initialised, loadingRewarded, loadingInterstitial;

        public AdMobAds(HostConfig config)
        {
            rewardedId = config.rewardedUnitId;
            interstitialId = config.interstitialUnitId;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            // Consent (UMP) first; adverts are only requested once the SDK says they may be.
            ConsentInformation.Update(new ConsentRequestParameters(), (FormError updateError) =>
            {
                ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
                {
                    if (ConsentInformation.CanRequestAds()) MainThread.Post(Initialise);
                });
                if (ConsentInformation.CanRequestAds()) MainThread.Post(Initialise);
            });
        }

        void Initialise()
        {
            if (initialised) return;
            initialised = true;
            MobileAds.Initialize(status => MainThread.Post(() => { LoadRewarded(); LoadInterstitial(); }));
        }

        void LoadRewarded()
        {
            if (loadingRewarded || rewarded != null) return;
            loadingRewarded = true;
            RewardedAd.Load(rewardedId, new AdRequest(), (RewardedAd ad, LoadAdError error) =>
            {
                loadingRewarded = false;
                if (error == null && ad != null) rewarded = ad;
            });
        }

        void LoadInterstitial()
        {
            if (loadingInterstitial || interstitial != null) return;
            loadingInterstitial = true;
            InterstitialAd.Load(interstitialId, new AdRequest(), (InterstitialAd ad, LoadAdError error) =>
            {
                loadingInterstitial = false;
                if (error == null && ad != null) interstitial = ad;
            });
        }

        public bool RewardedReady { get { return rewarded != null && rewarded.CanShowAd(); } }

        public void ShowRewarded(Action<bool> done)
        {
            if (!RewardedReady) { done(false); return; }
            RewardedAd ad = rewarded;
            rewarded = null;
            bool earned = false, finished = false;
            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                LoadRewarded();
                MainThread.Post(() => done(earned));
            };
            ad.OnAdFullScreenContentClosed += finish;
            ad.OnAdFullScreenContentFailed += (AdError error) => finish();
            ad.Show((Reward reward) => { earned = true; });
        }

        public bool InterstitialReady { get { return interstitial != null && interstitial.CanShowAd(); } }

        public void ShowInterstitial(Action done)
        {
            if (!InterstitialReady) { done(); return; }
            InterstitialAd ad = interstitial;
            interstitial = null;
            bool finished = false;
            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                LoadInterstitial();
                MainThread.Post(done);
            };
            ad.OnAdFullScreenContentClosed += finish;
            ad.OnAdFullScreenContentFailed += (AdError error) => finish();
            ad.Show();
        }

        public void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm((FormError error) =>
            {
                if (error != null) Debug.LogWarning("[AREA69] Privacy options: " + error.Message);
            });
        }
    }
}
#endif
