using System;
using System.Collections;
using System.Collections.Concurrent;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

[Serializable]
public class SantaSettings
{
    public bool enabled = true, testAds = true;
    public string iosBundleId, iosRewarded, iosInterstitial, androidRewarded, androidInterstitial;
    public const string TestIosRewarded = "ca-app-pub-3940256099942544/1712485313";
    public const string TestIosBreak = "ca-app-pub-3940256099942544/4411468910";
    public const string TestAndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
    public const string TestAndroidBreak = "ca-app-pub-3940256099942544/1033173712";

    public bool Select(bool ios, bool test, out string video, out string pause)
    {
        video = ios ? iosRewarded : androidRewarded;
        pause = ios ? iosInterstitial : androidInterstitial;
        if(test || testAds) {
            video = ios ? TestIosRewarded : TestAndroidRewarded;
            pause = ios ? TestIosBreak : TestAndroidBreak;
            return enabled;
        }
        return enabled && Valid(video) && Valid(pause) && video != pause;
    }
    static bool Valid(string value) => value != null &&
        System.Text.RegularExpressions.Regex.IsMatch(value, @"^ca-app-pub-\d{16}/\d{10}$") &&
        !value.StartsWith("ca-app-pub-3940256099942544/", StringComparison.Ordinal);
}

public sealed class SantaCommerce : MonoBehaviour, ISantaAds
{
    readonly ConcurrentQueue<Action> events = new ConcurrentQueue<Action>();
    string videoId, breakId;
    bool started, showing, testing, privacyOpen, earned;
    RewardedAd video;
    InterstitialAd pause;
    Action<bool> reward;
    Action closed;
    float videoExpires, breakExpires, nextConsent;
    static SantaCommerce current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(current || (!Application.isEditor && Application.platform != RuntimePlatform.IPhonePlayer &&
            Application.platform != RuntimePlatform.Android)) return;
        var file = Resources.Load<TextAsset>("SantaCommerce");
        if(!file) return;
        var config = JsonUtility.FromJson<SantaSettings>(file.text);
        bool ios = Application.platform != RuntimePlatform.Android;
        if(config == null || !config.enabled) return;
        if(ios && !Application.isEditor && config.iosBundleId != Application.identifier) return;
        bool test = config.testAds || Debug.isDebugBuild || Application.isEditor;
        if(!config.Select(ios,test,out var v,out var b)){
            Debug.LogError("AdMob: missing or invalid unit IDs. No requests sent.");return;
        }
        var host = new GameObject("Santa Rush AdMob");
        DontDestroyOnLoad(host);
        current = host.AddComponent<SantaCommerce>();
        current.videoId=v;current.breakId=b;current.testing=test;
        SnowShop.Provider=current;
    }

    void Update()
    {
        while(events.TryDequeue(out var callback)){
            try{callback();}catch(Exception e){Debug.LogException(e);}
        }
        if(!started && Time.unscaledTime >= nextConsent && nextConsent > 0) Consent();
        if(!started || showing || privacyOpen) return;
        if(video!=null && Time.unscaledTime>=videoExpires) LoadVideo();
        if(pause!=null && Time.unscaledTime>=breakExpires) LoadBreak();
    }
    void Start()
    {
        MobileAds.SetiOSAppPauseOnBackground(true);
        if(Application.isEditor) Initialize();
        else Consent();
    }
    void Consent()
    {
        nextConsent=0;
        ConsentInformation.Update(new ConsentRequestParameters(),error=>events.Enqueue(()=>{
            if(error!=null){ConsentResult(error);return;}
            ConsentForm.LoadAndShowConsentFormIfRequired(e=>events.Enqueue(()=>ConsentResult(e)));
        }));
    }
    static bool Allowed => Application.isEditor || ConsentInformation.CanRequestAds();
    void ConsentResult(FormError error)
    {
        privacyOpen=false;
        if(error!=null) Debug.LogWarning("AdMob privacy: "+error.Message);
        if(Allowed) Initialize();
        else if(!started && error!=null) nextConsent=Time.unscaledTime+60;
    }
    public static bool PrivacyRequired => current && !Application.isEditor &&
        ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
    public static void Privacy()
    {
        var instance=current;
        if(!instance || instance.privacyOpen || instance.showing)return;
        instance.privacyOpen=true;
        ConsentForm.ShowPrivacyOptionsForm(e=>instance.events.Enqueue(()=>instance.ConsentResult(e)));
    }
    void Initialize()
    {
        if(started || !Allowed)return;
        started=true;
        MobileAds.Initialize(status=>events.Enqueue(()=>{
            if(status==null){started=false;nextConsent=Time.unscaledTime+60;return;}
            Debug.Log("AdMob initialized: "+(testing?"TEST":"LIVE"));
            LoadVideo();LoadBreak();
        }));
    }
    IEnumerator Retry(Action load)
    {
        yield return new WaitForSecondsRealtime(30);
        while(!Allowed || privacyOpen)yield return new WaitForSecondsRealtime(5);
        load();
    }
    void LoadVideo()
    {
        video?.Destroy();video=null;
        if(!Allowed){StartCoroutine(Retry(LoadVideo));return;}
        RewardedAd.Load(videoId,new AdRequest(),(ad,error)=>events.Enqueue(()=>{
            if(error!=null || ad==null){
                ad?.Destroy();Debug.LogWarning("AdMob rewarded: "+error);
                StartCoroutine(Retry(LoadVideo));return;
            }
            video=ad;videoExpires=Time.unscaledTime+3300;
            ad.OnAdFullScreenContentFailed+=e=>events.Enqueue(()=>FinishVideo(ad,false));
            ad.OnAdFullScreenContentClosed+=()=>events.Enqueue(()=>{
                if(video==ad && reward!=null) StartCoroutine(WaitForEarned(ad));
            });
            if(testing)Debug.Log("AdMob rewarded ready");
        }));
    }
    IEnumerator WaitForEarned(RewardedAd ad)
    {
        // Do not infer a reward from dismissal. Some adapters report completion later.
        float limit=Time.realtimeSinceStartup+2;
        while(video==ad && !earned && Time.realtimeSinceStartup<limit)yield return null;
        FinishVideo(ad,earned);
    }
    void FinishVideo(RewardedAd ad,bool ok)
    {
        if(video!=ad || reward==null)return;
        var cb=reward;reward=null;showing=false;video=null;
        try{ad.Destroy();}finally{StartCoroutine(Refill(LoadVideo));cb(ok);}
    }
    IEnumerator Refill(Action load){yield return null;load();}
    public bool HasVideo(string slot)=>!showing && !privacyOpen && video!=null &&
        Time.unscaledTime<videoExpires && Allowed && video.CanShowAd();
    public void ShowRewarded(string slot,Action<bool> done)
    {
        if(!HasVideo(slot)){done(false);return;}
        var ad=video;reward=done;showing=true;earned=false;
        try{ad.Show(r=>events.Enqueue(()=>{if(video==ad && reward!=null)earned=true;}));}
        catch(Exception ex){Debug.LogWarning(ex.Message);FinishVideo(ad,false);}
    }
    void LoadBreak()
    {
        pause?.Destroy();pause=null;
        if(NorthPole.Data!=null && NorthPole.Data.noAds)return;
        if(!Allowed){StartCoroutine(Retry(LoadBreak));return;}
        InterstitialAd.Load(breakId,new AdRequest(),(ad,error)=>events.Enqueue(()=>{
            if(error!=null || ad==null){
                ad?.Destroy();Debug.LogWarning("AdMob interstitial: "+error);
                StartCoroutine(Retry(LoadBreak));return;
            }
            pause=ad;breakExpires=Time.unscaledTime+3300;
            ad.OnAdFullScreenContentClosed+=()=>events.Enqueue(()=>FinishBreak(ad));
            ad.OnAdFullScreenContentFailed+=e=>events.Enqueue(()=>FinishBreak(ad));
            if(testing)Debug.Log("AdMob interstitial ready");
        }));
    }
    void FinishBreak(InterstitialAd ad)
    {
        if(pause!=ad || closed==null)return;
        var cb=closed;closed=null;showing=false;pause=null;
        try{ad.Destroy();}finally{StartCoroutine(Refill(LoadBreak));cb();}
    }
    public void Interstitial(Action done)
    {
        if(showing || privacyOpen || NorthPole.Data==null || NorthPole.Data.noAds ||
            pause==null || Time.unscaledTime>=breakExpires || !Allowed || !pause.CanShowAd()){
            done();return;
        }
        var ad=pause;closed=done;showing=true;
        try{ad.Show();}catch(Exception ex){Debug.LogWarning(ex.Message);FinishBreak(ad);}
    }
    bool editorQuitting;
    void OnApplicationQuit() { editorQuitting = true; }
    void OnDestroy()
    {
        if(current==this) current=null;
        if(ReferenceEquals(SnowShop.Provider,this))SnowShop.Provider=null;
        if (!(Application.isEditor && editorQuitting)) { video?.Destroy(); pause?.Destroy(); }
    }
}