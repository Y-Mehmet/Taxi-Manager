using UnityEngine;
using UnityEngine.UI;
using static YuleUI;

public sealed class WinterMap : MonoBehaviour
{
    LevelSelectManager levels;
    RectTransform route,view,marker,deer,sleigh,harness,footprint;
    Image runner;
    Sprite resting;
    static readonly Sprite[] cycle=new Sprite[16];
    float facing=1, stride, steps;
    float panFrom,panTo,panTime;
    ScrollRect scroll;
    Image[] nodes;
    Text play,coins,message,stars,trailTitle;
    int selected=-1,latest;
    const float Gap=154;
    static int departure=-1;
    internal static void Depart(int level)=>departure=level;
    Vector2 from,to;
    float elapsed,duration;
    RunnerSnow snow;
    AudioSource bell;
    int beat;
    RectTransform[] pines=new RectTransform[4];
    RectTransform[] flakes=new RectTransform[25];
    static Vector2 Dock(int i)=>At(i)+new Vector2(At(i).x>1?-209:209,7);
    static string Portrait()=>NorthPole.Equipped(0)?"Wardrobe0":NorthPole.Equipped(3)?"Wardrobe3":NorthPole.Equipped(4)?"Wardrobe4":"Santa";
    static void DressDriver(Image driver){
        var key=Portrait();driver.sprite=SpriteFor(key);
        driver.rectTransform.sizeDelta=Vector2.one*(key=="Santa"?99:144);
        driver.rectTransform.anchoredPosition=new Vector2(-21,key=="Santa"?39:50);
    }
    int wornMask=-1;
    Image driverImage;
    internal static RectTransform SantaSled(Transform parent,bool sad=false)
    {
        var body=Rect(parent,"Santa express",0,0,174,146,0);
        var shadow=Pic(body,"Pearl",0,-56,151,23);
        shadow.color=new Color(.06f,.12f,.32f,.35f);
        Pic(body,"Gift1",40,14,64,64);
        var driver=Pic(body,sad?"SadSanta":"Santa",-21,39,99,99);
        if(!sad) DressDriver(driver);
        driver.name="Driver";
        Pic(body,"Express",0,-13,175,114);
        return body;
    }
    static Vector2 At(float index)=>new Vector2(143*Mathf.Sin(index*Mathf.PI/3),130+index*Gap);
    public static void Create(LevelSelectManager owner)
    {
        var canvas=(RectTransform)owner.GetComponentInParent<Canvas>().rootCanvas.transform;
        var root=ScreenArt(canvas,"Trail interface",true);
        if(owner.TryGetComponent<RawImage>(out var background))background.enabled=false;
        var pool=canvas.Find("ObjectPool");
        if(pool)pool.SetAsLastSibling();
        var map=root.gameObject.AddComponent<WinterMap>();
        map.levels=owner;
        foreach(string name in new[]{"HomePanel","ButtonBar","grownpanel"}){
            var old=canvas.Find(name);
            if(old)old.gameObject.SetActive(false);
        }
    }
    System.Collections.IEnumerator Start()
    {
        yield return null; // ResourceManager loads the save from Start.
        var data=ResourceManager.Instance;
        latest=Mathf.Clamp(data.MaxOpenedLevel,0,levels.totalLevels-1);
        levels.maxOpenedLevel=latest;
        levels.currentLevel=data.CurrentLevel;
        for(int j=0;j<pines.Length;j++){
            float size=j<2?122:172;
            pines[j]=Pic(transform,"Tree",0,0,size,size*1.5f).rectTransform;
        }
        view=Rect(transform,"Trail",0,0,720,0);
        view.anchorMin=new Vector2(.5f,0);view.anchorMax=new Vector2(.5f,1);
        view.offsetMin=new Vector2(-360,168);view.offsetMax=new Vector2(360,-220);
        view.gameObject.AddComponent<RectMask2D>();
        var hit=view.gameObject.AddComponent<Image>();hit.color=Color.clear;
        scroll=view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
        scroll.viewport=view;scroll.scrollSensitivity=65;
        route=Rect(view,"Levels",0,0,720,260+Gap*(levels.totalLevels-1),0);
        route.pivot=new Vector2(.5f,0);scroll.content=route;
        nodes=new Image[levels.totalLevels];
        for(int i=0;i<nodes.Length;i++){
            var v=At(i);
            if(i>0)for(int k=1;k<10;k++){
                Vector2 d=At(i-k/10f);
                if((d-At(i)).sqrMagnitude<3700 || (d-At(i-1)).sqrMagnitude<3700)continue;
                var dot=Pic(route,i>latest?"Pearl":"Coin",d.x,d.y,15,15,0);
                dot.transform.SetAsFirstSibling();

            }
            var shadow=Pic(route,"Pearl",v.x+3,v.y-29,152,94,0);
            shadow.color=new Color(.035f,.10f,.29f,.36f);
            var rim=Pic(route,"Pearl",v.x,v.y-18,144,100,0);
            rim.color=new Color(.14f,.25f,.47f,.55f);
            int id=i;
            var node=nodes[i]=Pic(route,i>latest?"Frost":"Azure",v.x,v.y,148,134,0);
            Tap(node,()=>Choose(id));
            if(UberManager.TargetFor(i+1)>0){
                var badge=Pic(node.transform,"Present",-58,37,54,54);
                badge.raycastTarget=false;
            }
            Label(node.transform,(i+1).ToString(),0,i>latest?-1:9,49,123);
            if(i>latest)Pic(node.transform,"Lock",0,44,37,37);
            else if(data.LevelStars!=null && i<data.LevelStars.Count)
                {
                int count=Mathf.Clamp(data.LevelStars[i],0,3);
                for(int j=0;j<count;j++){
                    float dx=j-(count-1)*.5f;
                    Pic(node.transform,"Star",dx*35,-49+Mathf.Abs(dx)*7,41,41);
                }
            }
        }
        snow=new RunnerSnow(route);
        bell=gameObject.AddComponent<AudioSource>();
        bell.playOnAwake=false;
        bell.clip=Resources.Load<AudioClip>("Yule/HarnessBell");
        marker=Rect(route,"Sleigh team",0,0,0,0,0);
        var strap=Pic(marker,null,0,0,80,5);
        strap.color=new Color32(139,41,20,255);
        harness=strap.rectTransform;
        var trim=Pic(harness,null,0,0,0,0);
        Stretch(trim.rectTransform);
        trim.rectTransform.offsetMin=new Vector2(0,2);
        trim.color=new Color32(255,209,52,255);
        sleigh=SantaSled(marker);
        driverImage=sleigh.Find("Driver").GetComponent<Image>();
        Tap(driverImage,()=>SnowShop.Style(this));
        var shade=Pic(marker,"Pearl",95,-54,92,18);
        shade.color=new Color(.06f,.12f,.32f,.27f);
        footprint=shade.rectTransform;
        runner=Pic(marker,"Rudy",93,3,124,132);
        resting=runner.sprite;
        deer=runner.rectTransform;
        if(!cycle[0]){
            var atlas=Resources.Load<Texture2D>("Yule/RudyRun");
            int tile=atlas.width/4;
            for(int k=0;k<16;k++)
                cycle[k]=Sprite.Create(atlas,new Rect((k%4)*tile,(3-k/4)*tile,tile,tile),
                    Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
        for(int i=0;i<flakes.Length;i++){
            float size=5+i%4*2;
            flakes[i]=Pic(transform,"Pearl",0,0,size,size).rectTransform;
        }
        var top=Rect(transform,"Workshop",0,-70,720,100,1);
        Pic(top,"Night",-213,0,217,78);Pic(top,"Star",-298,3,76,76);
        int total=0;
        if(data.LevelStars!=null)foreach(int count in data.LevelStars)total+=count;
        if(JokerSystem.Instance)total=JokerSystem.Instance.GetTotalStars();
        stars=Label(top,total.ToString(),-189,4,37,150);
        JokerSystem.OnTotalStarsChanged+=UpdateStars;
        Tap(Pic(top,"Night",41,0,253,78),()=>SnowShop.Store(this));Pic(top,"Coin",-62,2,74,74);
        var add=Pic(top,"Leaf",151,0,65,68);Label(add.transform,"+",0,3,42,60);Tap(add,()=>SnowShop.Store(this));
        coins=Label(top,"",60,4,37,200);
        UpdateCoins(data.CurrentCoins);ResourceManager.OnCoinsChanged+=UpdateCoins;
        var gear=Pic(top,"Ice",291,0,96,93);
        Pic(gear.transform,"Gear",0,4,54,54);
        Tap(gear,()=>SnowShop.Options(this,false));
        var header=Pic(transform,"Berry",0,-167,479,99,1);
        trailTitle=Label(header.transform,"North Pole Trail",0,5,46,455);
        Pic(header.transform,"Star",-228,3,58,58);
        Pic(header.transform,"Star",228,3,58,58);
        var footer=Rect(transform,"Actions",0,82,720,156,0);
        var perks=Pic(footer,"Ice",-258,0,163,130);
        Pic(perks.transform,"Present",0,23,65,65);
        Label(perks.transform,"Workshop",0,-28,23,155);
        Tap(perks,OpenPerks);
        var go=Pic(footer,"Leaf",0,0,338,129);
        play=Label(go.transform,"",0,6,43,320);
        Tap(go,()=>levels.PlaySelectedLevel());
        var home=Pic(footer,"Ice",258,0,163,130);
        Pic(home.transform,"House",0,24,73,73);
        Label(home.transform,"Latest",0,-28,29,130);
        Tap(home,()=>{Choose(latest);Center();});
        message=Label(header.transform,"",0,-74,25,680);
        Canvas.ForceUpdateCanvases();
        int start=departure>=0 && departure<latest ? departure : Mathf.Max(0,latest-1);
        departure=-1;
        marker.anchoredPosition=Dock(start);
        Choose(latest);Center();
        yield return null;
        Center();
    }
    void Center()
    {
        panTime=1;
        scroll.StopMovement();
        route.anchoredPosition=new Vector2(0,-Mathf.Clamp(At(selected).y-view.rect.height*.43f,0,Mathf.Max(0,route.rect.height-view.rect.height)));
    }
    void Choose(int i)
    {
        if(i>latest){
            message.text="Finish Level "+i+" to unlock Level "+(i+1);
            CancelInvoke(nameof(Clear));Invoke(nameof(Clear),2);
            return;
        }
        Clear();
        if(selected>=0){
            nodes[selected].sprite=SpriteFor("Azure");
            nodes[selected].transform.localScale=Vector3.one;
        }
        selected=i;
        nodes[i].sprite=SpriteFor("Ruby");
        from=marker.anchoredPosition;to=Dock(i);
        // Bring a partially visible destination clear of the header and footer.
        scroll.StopMovement();
        panFrom=route.anchoredPosition.y;
        float y=to.y+panFrom;
        panTo=Mathf.Clamp(panFrom+Mathf.Clamp(y,130,view.rect.height-130)-y,
            Mathf.Min(0,view.rect.height-route.rect.height),0);
        panTime=Mathf.Abs(panTo-panFrom)>1 ? 0 : 1;
        float distance=Vector2.Distance(from,to);
        if(Mathf.Abs(to.x-from.x)>2)facing=Mathf.Sign(to.x-from.x);
        steps=distance<5?0:Mathf.Clamp(distance/97f,2.4f,5.2f);
        duration=steps==0?.01f:steps*.305f;
        elapsed=0;
        beat=-1;
        CancelInvoke(nameof(Clear));
        Clear();
        play.text=(WinterStages.Get(i+1)[0]>0?WinterStages.Title(i+1):"Play Level")+" "+(i+1);
        levels.SelectLevel(i);
    }
    void Clear()
    {
        int target=UberManager.TargetFor(selected+1);
        message.text="";
        trailTitle.fontSize=target==0 ? 92 : 65;
        trailTitle.text=target==0 ? "North Pole Trail" : target+" in a row = 1 shield";
    }
    void UpdateCoins(int n)=>coins.text=n.ToString();
    void UpdateStars(int n)=>stars.text=n.ToString();
    void OnDestroy()
    {
        ResourceManager.OnCoinsChanged-=UpdateCoins;
        JokerSystem.OnTotalStarsChanged-=UpdateStars;
    }
    void OpenPerks()=>SnowShop.Workshop(this);
    void Update()
    {
        if(driverImage && NorthPole.Data!=null && wornMask!=NorthPole.Data.worn){
            wornMask=NorthPole.Data.worn;
            DressDriver(driverImage);
        }
        if(selected<0)return;
        float t=Mathf.Sin(Time.unscaledTime*3);
        nodes[selected].transform.localScale=Vector3.one*(1.11f+t*.025f);
        if(panTime<1){
            if(scroll.velocity.sqrMagnitude>1)panTime=1;
            else{
                panTime=Mathf.Min(1,panTime+Time.unscaledDeltaTime*3.8f);
                route.anchoredPosition=new Vector2(0,Mathf.SmoothStep(panFrom,panTo,panTime));
            }
        }
        elapsed+=Time.unscaledDeltaTime;
        float u=Mathf.Clamp01(elapsed/duration);
        float arc=Mathf.Sin(u*Mathf.PI);
        if(steps==0)arc=0;
        Vector2 pos=Flight(u);
        pos.x=Mathf.Clamp(pos.x,-209,209);
        marker.anchoredPosition=pos+Vector2.up*t*2;
        marker.localRotation=Quaternion.Euler(0,0,arc*12*Mathf.Sign(to.y-from.y)*facing);
        marker.localScale=new Vector3(facing,1,1)*(.82f+.04f*arc);
        // Lead the runners with the animal, keeping the trace attached at both ends.
        stride=steps*Mathf.Lerp(u,Mathf.SmoothStep(0,1,u),.48f);
        float gaitPhase=stride*2*Mathf.PI;
        float lift=arc*(6+7*Mathf.Sin(gaitPhase));
        runner.sprite=u<1 && steps>0?cycle[(int)(stride*16)%16]:resting;
        deer.sizeDelta=u<1 && steps>0?new Vector2(141,141):new Vector2(124,132);
        deer.anchoredPosition=new Vector2(92+arc*7,4+lift+t*1.6f);
        deer.localRotation=Quaternion.Euler(0,0,arc*5*Mathf.Sin(gaitPhase-.7f)+t*1.5f);
        footprint.localScale=Vector3.one*(1-lift*.018f);
        sleigh.anchoredPosition=new Vector2(-62+arc*2*Mathf.Sin(gaitPhase-.9f),arc*2.5f*Mathf.Sin(gaitPhase-1.2f));
        sleigh.localRotation=Quaternion.Euler(0,0,arc*2*Mathf.Sin(gaitPhase-.7f));
        Vector2 hitch=sleigh.anchoredPosition+new Vector2(59,-28);
        Vector2 collar=deer.anchoredPosition+new Vector2(1,-12);
        Vector2 trace=collar-hitch;
        harness.anchoredPosition=(hitch+collar)*.5f;
        harness.sizeDelta=new Vector2(trace.magnitude,6);
        harness.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(trace.y,trace.x)*Mathf.Rad2Deg);
        bool running=u<1 && steps>0;
        int step=Mathf.FloorToInt(stride-.21f);
        if(running && step>beat){
            beat=step;
            bell.pitch=(step%2==0)?1f:1.065f;
            if(SoundManager.instance)SoundManager.instance.PlayHarnessBell(bell);
        }
        Vector2 tail=route.InverseTransformPoint(sleigh.TransformPoint(new Vector3(-62,-48,0)));
        snow.Tick(tail,facing,running?arc:0,Time.unscaledDeltaTime);
        float h=((RectTransform)transform).rect.height;
        float drift=Mathf.Sin(route.anchoredPosition.y*.003f);
        for(int j=0;j<pines.Length;j++){
            int side=j%2==0?-1:1;
            pines[j].anchoredPosition=new Vector2(side*(332+8*drift),h*(j<2?-.02f:-.27f)+side*28+drift*(j<2?20:49));
        }
        for(int k=0;k<flakes.Length;k++){
            float x=(k*233)%680-340;
            if(Mathf.Abs(x)<138)x+=Mathf.Sign(x)*180;
            flakes[k].anchoredPosition=new Vector2(x+12*Mathf.Sin(k+Time.unscaledTime),h*.5f-Mathf.Repeat(k*109+Time.unscaledTime*(21+k),h));
        }
    }
    Vector2 Flight(float u)
    {
        var bend=Mathf.Abs(from.x-to.x)<95 ? new Vector2(steps>0?30*facing:0,0) : new Vector2(0,32);
        return Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,u))+bend*Mathf.Sin(u*Mathf.PI);
    }
}
