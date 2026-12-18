using UnityEngine;
using UnityEngine.UI;
using static YuleUI;

public sealed class WinterMap : MonoBehaviour
{
    LevelSelectManager levels;
    RectTransform route,view,marker;
    ScrollRect scroll;
    Image[] nodes;
    Text play,coins,message,stars;
    int selected=-1,latest;
    const float Gap=146;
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
            int id=i;
            var node=nodes[i]=Pic(route,i>latest?"Closed":"Open",v.x,v.y,132,123,0);
            Tap(node,()=>Choose(id));
            Label(node.transform,(i+1).ToString(),0,i>latest?-7:5,49,123);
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
        marker=Pic(route,"Santa",0,0,102,102,0).rectTransform;
        var top=Rect(transform,"Workshop",0,-70,720,100,1);
        Pic(top,"Night",-213,0,217,78);Pic(top,"Star",-298,3,76,76);
        int total=0;
        if(data.LevelStars!=null)foreach(int count in data.LevelStars)total+=count;
        if(JokerSystem.Instance)total=JokerSystem.Instance.GetTotalStars();
        stars=Label(top,total.ToString(),-189,4,37,150);
        JokerSystem.OnTotalStarsChanged+=UpdateStars;
        Pic(top,"Night",41,0,253,78);Pic(top,"Coin",-62,2,74,74);
        coins=Label(top,"",60,4,37,200);
        UpdateCoins(data.CurrentCoins);ResourceManager.OnCoinsChanged+=UpdateCoins;
        var gear=Pic(top,"Ice",291,0,96,93);
        Pic(gear.transform,"Gear",0,4,54,54);
        Tap(gear,()=>PanelManager.Instance.ShowPanel(PanelID.Settings));
        var header=Pic(transform,"Berry",0,-167,479,99,1);
        Label(header.transform,"North Pole Trail",0,5,46,455);
        Pic(header.transform,"Star",-228,3,58,58);
        Pic(header.transform,"Star",228,3,58,58);
        var footer=Rect(transform,"Actions",0,82,720,156,0);
        var perks=Pic(footer,"Ice",-258,0,163,130);
        Pic(perks.transform,"Present",0,23,65,65);
        Label(perks.transform,"Perks",0,-28,29,130);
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
        Choose(latest);Center();
        yield return null;
        Center();
    }
    void Center()
    {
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
            nodes[selected].sprite=SpriteFor("Open");
            nodes[selected].transform.localScale=Vector3.one;
        }
        selected=i;
        nodes[i].sprite=SpriteFor("Current");
        marker.anchoredPosition=At(i)+new Vector2(At(i).x>0?-117:117,8);
        play.text="Play Level "+(i+1);
        levels.SelectLevel(i);
    }
    void Clear()=>message.text="";
    void UpdateCoins(int n)=>coins.text=n.ToString();
    void UpdateStars(int n)=>stars.text=n.ToString();
    void OnDestroy()
    {
        ResourceManager.OnCoinsChanged-=UpdateCoins;
        JokerSystem.OnTotalStarsChanged-=UpdateStars;
    }
    void OpenPerks()
    {
        PanelManager.Instance.ShowPanel(PanelID.PerksPanel);
        var panel=transform.root.Find("ObjectPool/PerksPanel/Popup");
        if(!panel)return;
        var bg=panel.GetComponent<Image>();
        if(bg){
            bg.sprite=SpriteFor("Night");bg.color=Color.white;
            bg.type=Image.Type.Sliced;
        }
        foreach(var label in panel.GetComponentsInChildren<TMPro.TMP_Text>(true)){
            if(label.text.Trim()=="Management")label.text="Workshop";
            if(label.name=="Text_Info")label.text="Choose one tax perk and one repair perk.\nA new perk replaces the previous one of its kind.";
        }
    }
    void Update()
    {
        if(selected<0)return;
        float t=Mathf.Sin(Time.unscaledTime*3);
        nodes[selected].transform.localScale=Vector3.one*(1.11f+t*.025f);
        marker.localRotation=Quaternion.Euler(0,0,t*6);
    }
}