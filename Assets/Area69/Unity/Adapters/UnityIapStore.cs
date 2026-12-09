// OPTIONAL real store. Compiled only when com.unity.purchasing 4.x is installed (A69_UNITY_IAP, see
// Area69.Unity.asmdef). Written against the documented Unity IAP 4.8-4.12 API.
// NOTE: never compiled or run in the environment this was written in - expect to review it when
// the package and the owner's Play Console products exist. Unity IAP 5 has a different API and
// deliberately does not enable this file.
#if A69_UNITY_IAP
using System;
using System.Collections.Generic;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace Area69.Unity
{
    /// <summary>Google Play billing through Unity IAP. Every catalogue product is a non-consumable.</summary>
    public sealed class UnityIapStore : IStoreAdapter, IDetailedStoreListener
    {
        readonly HostConfig config;
        readonly Dictionary<string, string> productBySku = new Dictionary<string, string>();
        IStoreController controller;
        IExtensionProvider extensions;
        Action<bool, string> pending;
        string pendingSku;

        public UnityIapStore(HostConfig config)
        {
            this.config = config;
            Init();
        }

        async void Init()
        {
            try
            {
                await UnityServices.InitializeAsync();
                var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
                foreach (ProductDef p in MetaData.Products)
                {
                    string sku = config.StoreIdFor(p.id);
                    productBySku[sku] = p.id;
                    builder.AddProduct(sku, ProductType.NonConsumable);
                }
                UnityPurchasing.Initialize(this, builder);
            }
            catch (Exception e) { Debug.LogWarning("[AREA69] Store initialisation failed: " + e.Message); }
        }

        Product Find(string productId)
        {
            return controller == null ? null : controller.products.WithID(config.StoreIdFor(productId));
        }

        public bool Available { get { return controller != null; } }

        public string PriceOf(string productId)
        {
            Product p = Find(productId);
            return p != null && p.availableToPurchase ? p.metadata.localizedPriceString : null;
        }

        public void Purchase(string productId, Action<bool, string> done)
        {
            Product p = Find(productId);
            if (p == null || !p.availableToPurchase) { done(false, "This item is not available right now."); return; }
            if (pending != null) { done(false, "Another purchase is already in progress."); return; }
            pending = done;
            pendingSku = p.definition.id;
            controller.InitiatePurchase(p);
        }

        public void Restore(Action<List<string>, string> done)
        {
            if (controller == null) { done(new List<string>(), "The store is not ready yet."); return; }
            extensions.GetExtension<IGooglePlayStoreExtensions>().RestoreTransactions((ok, error) =>
                MainThread.Post(() => done(Owned(), ok ? null : (error ?? "Restore failed."))));
        }

        List<string> Owned()
        {
            var list = new List<string>();
            foreach (Product p in controller.products.all)
            {
                string id;
                if (p.hasReceipt && productBySku.TryGetValue(p.definition.id, out id)) list.Add(id);
            }
            return list;
        }

        void Finish(bool ok, string error)
        {
            Action<bool, string> cb = pending;
            pending = null; pendingSku = null;
            if (cb != null) MainThread.Post(() => cb(ok, error));
        }

        // ---- IDetailedStoreListener
        public void OnInitialized(IStoreController c, IExtensionProvider e) { controller = c; extensions = e; }
        public void OnInitializeFailed(InitializationFailureReason error) { Debug.LogWarning("[AREA69] Store unavailable: " + error); }
        public void OnInitializeFailed(InitializationFailureReason error, string message) { Debug.LogWarning("[AREA69] Store unavailable: " + error + " " + message); }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            // The game grants the product (idempotently) when the UI receives done(true).
            if (pending != null && args.purchasedProduct.definition.id == pendingSku) Finish(true, null);
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason) { Finish(false, reason.ToString()); }
        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description) { Finish(false, description.message); }
    }
}
#endif
