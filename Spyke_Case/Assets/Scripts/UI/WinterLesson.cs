using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using static YuleUI;

public sealed class WinterLesson : MonoBehaviour
{
    static readonly string[] Names={"Extra Bay","Flying Sleigh","Lasso","Shuffle"};
    static readonly string[] Keys={"AddPark","Flasher","Tow","Shuffle"};
    static readonly string[] Before={
        "All bays full? Open one more loading bay for a sleigh.",
        "Pick a sleigh and watch it fly to a free loading bay!",
        "Throw a lasso at a parked sleigh to pull it back and free its bay.",
        "Mix the gift colors on the belt to find a better match."
    };
    static readonly string[] After={
        "One more sleigh can load gifts now!",
        "Your sleigh landed in a free bay!",
        "A new sleigh can use the empty bay!",
        "The colors have changed. Check the belt again!"
    };
    int id;
    RectTransform board,sled,extra;
    Image[] gifts;
    Text hint,action;
    Button demo;
    public void Build(int index,UnityEngine.Events.UnityAction next)
    {
        id=index;
        Pic(transform,"Santa",0,432,200,200);
        var banner=Pic(transform,"Berry",0,298,547,126);
        Label(banner.transform,"New Boost!",0,6,57,500);
        Pic(banner.transform,"Star",-242,2,70,70);
        Pic(banner.transform,"Star",242,2,70,70);
        var card=Pic(transform,"Night",0,-24,630,542);
        board=card.rectTransform;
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
        demo=Tap(Pic(transform,"Ice",0,-369,300,105),()=>StartCoroutine(Demonstrate()));
        action=Label(demo.transform,"Try it",0,5,40,260);
        var play=Pic(transform,"Leaf",0,-493,390,117);
        Tap(play,next);Label(play.transform,"Continue",0,5,48,346);
    }
    IEnumerator Demonstrate()
    {
        demo.interactable=false;
        if(id==1 && SoundManager.instance)SoundManager.instance.PlaySfx(SoundType.Siren,0f,true);
        for(float t=0;t<1.001f;t+=Time.unscaledDeltaTime*(id==1?.94f:1.7f)){
            Animate(t);yield return null;
        }
        Animate(1);hint.text=After[id];action.text="Replay";demo.interactable=true;
    }
    void Animate(float time)
    {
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