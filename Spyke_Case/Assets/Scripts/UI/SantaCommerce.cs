using System;
using System.Collections;
using UnityEngine;
using Unity.Services.LevelPlay;

[Serializable]
public class SantaSettings
{
    public string iosBundleId, levelPlayAppKey, rewardedAdUnitId, interstitialAdUnitId, adMode;
    public bool Matches(string bundle) => !string.IsNullOrWhiteSpace(iosBundleId) &&
        iosBundleId == bundle && !bundle.Contains("unity.template");
}

public sealed class SantaCommerce : MonoBehaviour, IWinterCommerce
{
    SantaSettings config;
    bool adsReady, showing;
    Action closed;
    LevelPlayRewardedAd rewarded;
    LevelPlayInterstitialAd interstitial;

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

    public string LocalPrice(string id) => null;
    public void BuyVerified(string id, Action<bool> done) => done?.Invoke(false);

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
