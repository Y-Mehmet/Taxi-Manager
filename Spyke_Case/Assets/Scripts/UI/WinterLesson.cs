using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using static YuleUI;

public sealed class WinterLesson : MonoBehaviour
{
    static readonly string[] Names={"Extra Bay","Flying Sleigh","Lasso","Shuffle"};
    static readonly string[] Keys={"AddPark","Flasher","Tow","Shuffle"};
    static readonly string[] Before={
        "Tap Extra Bay to open another space for a sleigh.",
        "Tap Flying Sleigh, then tap a blocked sleigh to fly it to a free bay!",
        "Park a sleigh. Tap Lasso, then tap the glowing sleigh to pull it back.",
        "Tap Shuffle to mix the colors of the gifts on the belt."
    };
    static readonly string[] After={
        "One more sleigh can load gifts now!",
        "Your sleigh landed in a free bay!",
        "A new sleigh can use the empty bay!",
        "The colors have changed. Check the belt again!"
    };
    int id;
    Image cover;
    RectTransform[] flakes;
    bool paused;
    float prior;
    public static void ShowSnow(Canvas canvas){
        var area=ScreenArt((RectTransform)canvas.transform,"Snow lesson");
        var lesson=area.gameObject.AddComponent<WinterLesson>();
        lesson.prior=Time.timeScale;
        lesson.paused=true;
        Time.timeScale=0;
        lesson.Build(4,()=>{
            PlayerPrefs.SetInt("Rush.SnowLesson",1);
            lesson.Resume();
            Destroy(area.parent.gameObject);
        });
    }
    void Resume(){if(paused){paused=false;Time.timeScale=prior;}}
    void OnDestroy()=>Resume();
    void SnowBoard(){
        Label(board,"Snowy Sleigh",0,187,52,565);
        Pic(board,"Night",0,5,562,185);
        HolidayArt.Icon(board,9,-132,5,224);
        cover=HolidayArt.Icon(board,10,-132,5,227);
        sled=HolidayArt.Icon(board,11,111,5,224).rectTransform;
        flakes=new RectTransform[16];
        for(int k=0;k<flakes.Length;k++){
            flakes[k]=Pic(board,"Pearl",0,0,16+k%4*4,16+k%4*4).rectTransform;
            flakes[k].localScale=Vector3.zero;
        }
        hint=Label(board,"Move the red sleigh to reveal the color under the snow!",0,-157,31,529,140);
        Tap(sled.GetComponent<Image>(),()=>{if(demo.interactable)StartCoroutine(Demonstrate());});
    }
    void SnowMove(float t){
        float move=Mathf.SmoothStep(0,1,Mathf.Clamp01(t*1.8f));
        sled.anchoredPosition=new Vector2(111+188*move,5+53*Mathf.Sin(move*Mathf.PI));
        sled.localScale=Vector3.one*(1-move*move);
        float melt=Mathf.Clamp01((t-.36f)*2.4f);
        cover.color=new Color(1,1,1,1-melt);
        float puff=Mathf.Clamp01((t-.33f)*1.55f);
        for(int j=0;j<flakes.Length;j++){
            float a=j*Mathf.PI/8;
            flakes[j].anchoredPosition=new Vector2(-159+Mathf.Cos(a)*120*puff,5+Mathf.Sin(a)*90*puff+57*Mathf.Sin(puff*Mathf.PI));
            flakes[j].localScale=Vector3.one*Mathf.Sin(puff*Mathf.PI);
        }
    }
    RectTransform board,sled,extra;
    Image[] gifts;
    Text hint,action;
    Button demo;
    public void Build(int index,UnityEngine.Events.UnityAction next)
    {
        id=index;
        HolidayArt.Cheer(transform,3,0,420,198);
        var banner=Pic(transform,"Berry",0,298,547,126);
        bool gift=id<4 && NorthPole.Data!=null && (NorthPole.Data.rushUnlockRewards & (1<<id))!=0 &&
            NorthPole.Stock((AbilityType)id)>0;
        Label(banner.transform,id==4?"New Challenge!":gift?"1 Free Boost!":"New Boost!",0,6,id==4?43:gift?48:57,480);
        Pic(banner.transform,"Star",-242,2,70,70);
        Pic(banner.transform,"Star",242,2,70,70);
        var card=HolidayArt.Panel(transform,-24,630,542);
        board=card.rectTransform;
        if(id==4)SnowBoard();else{
        var icon=Pic(board,null,-167,188,109,109);
        icon.sprite=WinterIcons.Get(Keys[id]);icon.preserveAspect=true;
        Label(board,Names[id],61,186,id==1?46:59,352);
        hint=Label(board,Before[id],0,-155,33,545,150);
        if(id==3){
            Pic(board,"Ice",0,9,547,137);
            gifts=new Image[4];
            for(int i=0;i<4;i++){
                gifts[i]=Pic(board,i==0?"Present":"Gift"+i,i*124-186,14,101,99);
            }
        }else{
            for(int i=-1;i<=1;i++){
                var bay=Pic(board,"Ice",i*175,49,158,130);
                if(i==1 && id==0){extra=bay.rectTransform;extra.localScale=Vector3.zero;continue;}
                if(i==1 && id==1)continue;
                var s=Pic(board,"Sled",i*175,61,134,100);
                if(i==1)sled=s.rectTransform;
            }
            if(id==1){
                sled=Pic(board,"FlyingSleigh",-175,-49,120,120).rectTransform;
                Pic(board,"Sled",0,-49,122,91);
            }
        }
        }
        demo=Tap(Pic(transform,"Ice",0,-369,300,105),()=>StartCoroutine(Demonstrate()));
        action=Label(demo.transform,"Try it",0,5,40,260);
        var play=Pic(transform,"Leaf",0,-493,390,117);
        continueTarget=play.rectTransform;Tap(play,next);Label(play.transform,"Continue",0,5,48,346);
    }
    RectTransform hand,continueTarget;
    void Update(){
        if(!demo || id==4)return;
        if(!hand){
            hand=Pic(transform,"GuideHand",0,0,108,108).rectTransform;
            hand.GetComponent<Image>().preserveAspect=true;
        }
        var target=demo.interactable?(action.text=="Replay"?continueTarget:demo.transform):sled;
        hand.gameObject.SetActive(target!=null);
        if(!target)return;
        float f=.5f+.5f*Mathf.Cos(Time.unscaledTime*6);
        hand.anchoredPosition=(Vector2)transform.InverseTransformPoint(target.position)+new Vector2((demo.interactable?-134:-75)-f*12,39+12*f);
    }
    IEnumerator Demonstrate()
    {
        demo.interactable=false;
        if(id==4)hint.text="Watch the snow fall away!";
        if(id==1 && SoundManager.instance)SoundManager.instance.PlaySfx(SoundType.Siren,0f,true);
        for(float t=0;t<1.001f;t+=Time.unscaledDeltaTime*(id==4?.63f:id==1?.94f:1.7f)){
            Animate(t);yield return null;
        }
        Animate(1);hint.text=id==4?"It’s blue! Now match it with blue gifts.":After[id];action.text="Replay";demo.interactable=true;
    }
    void Animate(float time)
    {
        if(id==4){SnowMove(time);return;}
        float t=Mathf.SmoothStep(0,1,time),arc=Mathf.Sin(t*Mathf.PI);
        if(id==0)extra.localScale=Vector3.one*(t+.3f*arc);
        if(id==1){
            sled.SetAsLastSibling();
            sled.anchoredPosition=new Vector2(-175+350*t,-49+110*t+65*arc);
            sled.localScale=Vector3.one*(1+.18f*arc);
        }
        if(id==2)sled.anchoredPosition=new Vector2(175-175*t,61-120*t);
        if(id==3)for(int i=0;i<4;i++)
            gifts[i].rectTransform.anchoredPosition=new Vector2((i*124-186)*(1-2*t),14+(i-1.5f)*52*arc);
    }
}