using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class RushTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    Button button;
    Vector3 original;
    bool held, animating;
    float press, released;
    static float last=-1;
    public static void Attach(Button b){
        if(b && !b.GetComponent<RushTouch>()) b.gameObject.AddComponent<RushTouch>().button=b;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin(){
        last=-1;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded-=Bind;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded+=Bind;
    }
    static void Bind(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode){
        foreach(var root in scene.GetRootGameObjects())
            foreach(var b in root.GetComponentsInChildren<Button>(true))Attach(b);
    }
    public void OnPointerDown(PointerEventData e){
        if(!button || !button.IsInteractable() || e.button!=PointerEventData.InputButton.Left)return;
        if(!animating)original=transform.localScale;
        held=animating=true;
        // Give boosters a deeper press than standard buttons.
        press=button.GetComponent<AbilityButton>() ? .88f : .94f;
        transform.localScale=original*press;
        Pulse(0);
    }
    public void OnPointerUp(PointerEventData e)=>Release();
    public void OnPointerExit(PointerEventData e)=>Release();
    void Release(){if(held){held=false;released=Time.unscaledTime;}}
    void OnDisable(){if(animating)transform.localScale=original;animating=held=false;}
    void Update(){
        if(!animating || held)return;
        float t=Mathf.Clamp01((Time.unscaledTime-released)/.19f);
        transform.localScale=original*(Mathf.Lerp(press,1,t)+.105f*Mathf.Sin(t*Mathf.PI));
        if(t>=1)animating=false;
    }
    public static void Gift()=>Pulse(1);
    public static void Sleigh()=>Pulse(2);
    public static void Bump()=>Pulse(3);
#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void RushImpact(int kind);
#endif
    static void Pulse(int kind){
        if(!Application.isMobilePlatform || NorthPole.Data==null || NorthPole.Data.muteVibration)return;
        float now=Time.realtimeSinceStartup;
        if(kind!=3 && now-last<(kind==1 ? .115f : .055f))return;
        last=now;
#if UNITY_IOS && !UNITY_EDITOR
        RushImpact(kind);
#elif UNITY_ANDROID && !UNITY_EDITOR
        try{
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity")){
                activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>{
                    using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using(var host=unity.GetStatic<AndroidJavaObject>("currentActivity"))
                    using(var window=host.Call<AndroidJavaObject>("getWindow"))
                    using(var view=window.Call<AndroidJavaObject>("getDecorView")){
                        view.Call<bool>("performHapticFeedback",kind==3?0:kind==2?1:3);
                    }
                }));
            }
        }catch(AndroidJavaException e){Debug.LogWarning(e.Message);}
#endif
    }
}