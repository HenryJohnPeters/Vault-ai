using System;
using System.Collections.Generic;
using UnityEngine;

namespace Area69.Unity
{
    /// <summary>
    /// Build-time configuration read from Resources/Config/area69_config.json. Parsed with the
    /// tree parser (no reflection), so managed stripping cannot break it. Every value has a safe
    /// default; a missing or broken file only logs a warning.
    /// </summary>
    public sealed class HostConfig
    {
        public const string ResourcePath = "Config/area69_config";

        /// <summary>Google's public TEST ad units: they never serve real adverts or earn money.</summary>
        public const string TestRewardedUnit = "ca-app-pub-3940256099942544/5224354917";
        public const string TestInterstitialUnit = "ca-app-pub-3940256099942544/1033173712";

        public bool musicDiskCache = true;
        public bool simulateStoreInDevBuilds = true;
        public bool simulateAdsInDevBuilds = true;
        public string rewardedUnitId = TestRewardedUnit;
        public string interstitialUnitId = TestInterstitialUnit;
        /// <summary>Game product id -> store SKU override (the default SKU is ProductDef.storeId).</summary>
        public readonly Dictionary<string, string> storeIds = new Dictionary<string, string>();

        public static HostConfig Load()
        {
            var c = new HostConfig();
            try
            {
                var asset = Resources.Load<TextAsset>(ResourcePath);
                if (asset == null) { Debug.LogWarning("[AREA69] Resources/" + ResourcePath + ".json not found; using defaults."); return c; }
                var root = Json.Parse(asset.text) as Dictionary<string, object>;
                if (root == null) { Debug.LogWarning("[AREA69] area69_config.json is not a JSON object; using defaults."); return c; }

                c.musicDiskCache = Bool(root, "musicDiskCache", c.musicDiskCache);
                var dev = Obj(root, "development");
                if (dev != null)
                {
                    c.simulateStoreInDevBuilds = Bool(dev, "simulateStore", c.simulateStoreInDevBuilds);
                    c.simulateAdsInDevBuilds = Bool(dev, "simulateAds", c.simulateAdsInDevBuilds);
                }
                var ads = Obj(root, "ads");
                if (ads != null)
                {
                    c.rewardedUnitId = Str(ads, "androidRewardedUnitId", c.rewardedUnitId);
                    c.interstitialUnitId = Str(ads, "androidInterstitialUnitId", c.interstitialUnitId);
                }
                var iap = Obj(root, "iap");
                var ids = iap == null ? null : Obj(iap, "storeIds");
                if (ids != null)
                    foreach (var kv in ids)
                    {
                        string sku = kv.Value as string;
                        if (!string.IsNullOrEmpty(sku) && !IsPlaceholder(sku)) c.storeIds[kv.Key] = sku;
                    }
            }
            catch (Exception e) { Debug.LogWarning("[AREA69] Could not read area69_config.json: " + e.Message); }
            return c;
        }

        /// <summary>The SKU to ask the store for.</summary>
        public string StoreIdFor(string productId)
        {
            string sku;
            if (productId != null && storeIds.TryGetValue(productId, out sku)) return sku;
            var def = MetaData.Product(productId);
            return def != null && !string.IsNullOrEmpty(def.storeId) ? def.storeId : productId;
        }

        public static bool IsPlaceholder(string s)
        {
            return string.IsNullOrEmpty(s) || s.IndexOf("PLACEHOLDER", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("REPLACE", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static Dictionary<string, object> Obj(Dictionary<string, object> d, string k)
        {
            object v;
            return d.TryGetValue(k, out v) ? v as Dictionary<string, object> : null;
        }
        static bool Bool(Dictionary<string, object> d, string k, bool fallback)
        {
            object v;
            return d.TryGetValue(k, out v) && v is bool ? (bool)v : fallback;
        }
        static string Str(Dictionary<string, object> d, string k, string fallback)
        {
            object v;
            string s = d.TryGetValue(k, out v) ? v as string : null;
            return string.IsNullOrEmpty(s) || IsPlaceholder(s) ? fallback : s;
        }
    }
}
