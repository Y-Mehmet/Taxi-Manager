using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using Unity.Services.LevelPlay;
using Unity.Services.Core;

[Serializable]
public class SantaSettings
{
    public bool enablePurchases;
    public string iosBundleId, productPrefix, levelPlayAppKey, rewardedAdUnitId, interstitialAdUnitId, adMode;
    public bool Matches(string bundle) => !string.IsNullOrWhiteSpace(iosBundleId) &&
        iosBundleId == bundle && !bundle.Contains("unity.template");
}

public sealed class SantaCommerce : MonoBehaviour, IWinterCommerce
{
    SantaSettings config;
    StoreController store;
    bool ready, connecting, adsReady, showing;
    Action<bool> purchase, restore;
    string requested;
    Action closed;
    LevelPlayRewardedAd rewarded;
    LevelPlayInterstitialAd interstitial;
    public bool StoreReady => ready;
    public static ProductType Kind(int index) => index == 5 ? ProductType.NonConsumable : ProductType.Consumable;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(Application.isEditor || Application.platform != RuntimePlatform.IPhonePlayer) return;
        var file = Resources.Load<TextAsset>("SantaCommerce");
        if(!file) return;
        var settings = JsonUtility.FromJson<SantaSettings>(file.text);
        if(settings == null || !settings.Matches(Application.identifier)) return;
        var host = new GameObject("Santa Rush Commerce");
        DontDestroyOnLoad(host);
        var service = host.AddComponent<SantaCommerce>();
        service.config = settings;
        SnowShop.Provider = service;
    }

    IEnumerator Start()
    {
        while(NorthPole.Data == null || !ResourceManager.Instance) yield return null;
        if(NoelDeneme.TestData != null) yield break;
        if(config.enablePurchases) Connect();
        if(string.IsNullOrWhiteSpace(config.levelPlayAppKey)) yield break;
        bool test = config.adMode == "TestSuite" && Debug.isDebugBuild;
        if(!test && config.adMode != "Live") yield break;
        LevelPlayPrivacySettings.SetGDPRConsent(false);
        LevelPlayPrivacySettings.SetCCPA(true);
        if(test) LevelPlay.SetMetaData("is_test_suite","enable");
        LevelPlay.OnInitSuccess += OnAdsReady;
        LevelPlay.OnInitFailed += OnAdsFailed;
        InitAds();
    }

    async void Connect()
    {
        if(connecting || ready || !this) return;
        connecting = true;
        try
        {
            if(UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();
            if(!this) return;
            if(store == null)
            {
                store = UnityIAPServices.StoreController();
                store.OnStoreDisconnected += _ => Offline();
                store.OnProductsFetchFailed += _ => Offline();
                store.OnProductsFetched += _ => store.FetchPurchases();
                store.OnPurchasesFetched += Fetched;
                store.OnPurchasesFetchFailed += _ => Offline();
                store.OnPurchasePending += Pending;
                store.OnPurchaseFailed += _ => Finish(false);
                store.OnPurchaseDeferred += _ => Finish(false);
            }
            await store.Connect();
            var products = new List<ProductDefinition>();
            for(int i = 0; i < SnowShop.Products.Length; i++)
            {
                string id = SnowShop.Products[i];
                products.Add(new ProductDefinition(id, config.productPrefix + id, Kind(i)));
            }
            store.FetchProducts(products);
        }
        catch(Exception e) { Debug.LogWarning(e.Message); Offline(); }
        finally { connecting = false; }
    }

    void Offline()
    {
        ready = false;
        Finish(false);
        Restored(false);
        if(this && !IsInvoking(nameof(Connect))) Invoke(nameof(Connect), 30);
    }
    public string LocalPrice(string id)
    {
        var p = ready ? store.GetProductById(id) : null;
        return p != null && p.availableToPurchase ? p.metadata.localizedPriceString : null;
    }
    public void BuyVerified(string id, Action<bool> done)
    {
        if(purchase != null || restore != null || string.IsNullOrEmpty(LocalPrice(id)) ||
           (id == "starter" && NorthPole.Data.starterClaimed) || (id == "remove_ads" && NorthPole.Data.noAds))
        { done(false); return; }
        purchase = done;
        requested = id;
        try { store.PurchaseProduct(store.GetProductById(id)); }
        catch { Finish(false); }
    }
    void Finish(bool success)
    {
        var cb = purchase;
        purchase = null;
        requested = null;
        cb?.Invoke(success);
    }
    // StoreKit 2 delivers verified transactions. Keep the transaction pending until its grant is on disk.
    static int Index(Order order)
    {
        var items = order.CartOrdered?.Items();
        if(items == null || items.Count != 1 || items[0].Quantity != 1) return -1;
        return Array.IndexOf(SnowShop.Products, items[0].Product.definition.id);
    }
    internal static bool Deliver(int index, string transaction)
    {
        var data = NorthPole.Data;
        if(data == null || !ResourceManager.Instance || index < 0 || index >= SnowShop.Products.Length ||
           string.IsNullOrWhiteSpace(transaction)) return false;
        data.santaOrders ??= new List<string>();
        if(!data.santaOrders.Contains(transaction))
        {
            data.santaOrders.Add(transaction);
            NorthPole.GivePack(index, false);
        }
        ResourceManager.Instance.SaveData(data);
        return SaveSystem.TrySave(data);
    }
    void Pending(PendingOrder order)
    {
        int index = Index(order);
        if(index < 0 || string.IsNullOrWhiteSpace(order.Info.Apple?.jwsRepresentation) ||
           !Deliver(index, order.Info.TransactionID))
        {
            Finish(false);
            return;
        }
        store.ConfirmPurchase(order);
        if(requested == SnowShop.Products[index]) Finish(true);
    }
    void Fetched(Orders orders)
    {
        ready = true;
        foreach(var order in orders.ConfirmedOrders)
            if(Index(order) == 5 && !NorthPole.Data.noAds) NorthPole.GivePack(5);
        Restored(NorthPole.Data.noAds);
    }
    public void Restore(Action<bool> done)
    {
        if(!ready || purchase != null || restore != null) { done(false); return; }
        restore = done;
        try { store.RestoreTransactions((ok, _) => { if(ok) store.FetchPurchases(); else Restored(false); }); }
        catch { Restored(false); }
    }
    void Restored(bool ok)
    {
        var cb = restore;
        restore = null;
        cb?.Invoke(ok);
    }

    void InitAds() { if(!adsReady) LevelPlay.Init(config.levelPlayAppKey); }
    void OnAdsFailed(LevelPlayInitError _) => Invoke(nameof(InitAds), 30);
    void OnAdsReady(LevelPlayConfiguration _)
    {
        if(adsReady) return;
        adsReady = true;
        if(config.adMode == "TestSuite") { LevelPlay.LaunchTestSuite(); return; }
        if(!string.IsNullOrWhiteSpace(config.rewardedAdUnitId)) LoadReward();
        if(!string.IsNullOrWhiteSpace(config.interstitialAdUnitId)) LoadBreak();
    }
    Action<bool> reward;
    bool earned;
    void LoadReward()
    {
        rewarded?.DestroyAd();
        var ad = rewarded = new LevelPlayRewardedAd(config.rewardedAdUnitId);
        ad.OnAdLoadFailed += _ => Invoke(nameof(LoadReward), 30);
        ad.OnAdRewarded += (_, __) => { if(ad == rewarded && reward != null) earned = true; };
        ad.OnAdClosed += _ => StartCoroutine(WaitForReward(ad));
        ad.OnAdDisplayFailed += (_, __) => CompleteReward(ad, false);
        ad.LoadAd();
    }
    IEnumerator WaitForReward(LevelPlayRewardedAd ad)
    {
        // The reward callback may arrive after the close event.
        if(!earned) yield return new WaitForSecondsRealtime(2);
        CompleteReward(ad, earned);
    }
    void CompleteReward(LevelPlayRewardedAd ad, bool ok)
    {
        if(ad != rewarded || reward == null) return;
        var cb = reward;
        reward = null;
        showing = false;
        StartCoroutine(Reload(true));
        cb(ok);
    }
    IEnumerator Reload(bool video)
    {
        yield return null;
        if(video) LoadReward(); else LoadBreak();
    }
    public bool HasVideo(string placement) => !showing && reward == null && rewarded != null && rewarded.IsAdReady();
    public void ShowRewarded(string placement, Action<bool> done)
    {
        if(!HasVideo(placement)) { done(false); return; }
        showing = true;
        earned = false;
        reward = done;
        try { rewarded.ShowAd(); }
        catch { CompleteReward(rewarded, false); }
    }
    void LoadBreak()
    {
        if(NorthPole.Data == null || NorthPole.Data.noAds) return;
        interstitial?.DestroyAd();
        var ad = interstitial = new LevelPlayInterstitialAd(config.interstitialAdUnitId);
        ad.OnAdLoadFailed += _ => Invoke(nameof(LoadBreak), 30);
        ad.OnAdClosed += _ => EndBreak(ad);
        ad.OnAdDisplayFailed += (_, __) => EndBreak(ad);
        ad.LoadAd();
    }
    void EndBreak(LevelPlayInterstitialAd ad)
    {
        if(interstitial != ad || closed == null) return;
        var cb = closed;
        closed = null;
        showing = false;
        StartCoroutine(Reload(false));
        cb();
    }
    public void Interstitial(Action done)
    {
        if(showing || NorthPole.Data.noAds || interstitial == null || !interstitial.IsAdReady())
        { done(); return; }
        showing = true;
        closed = done;
        try { interstitial.ShowAd(); }
        catch { EndBreak(interstitial); }
    }
    void OnDestroy()
    {
        if(config == null) return;
        LevelPlay.OnInitSuccess -= OnAdsReady;
        LevelPlay.OnInitFailed -= OnAdsFailed;
        rewarded?.DestroyAd();
        interstitial?.DestroyAd();
    }
}
