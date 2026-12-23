using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;
using static YuleUI;

// Layout is independent of save data, billing and level state.
public static partial class SnowShop
{
    static readonly Color Gold = new Color32(255,220,107,255);
    static readonly Color Mint = new Color32(135,255,210,255);
    static readonly Color Sky = new Color32(182,224,255,255);
    static Text Words(Transform p,string text,float x,float y,int size,float w,Color? color=null){
        var label=Label(p,text,x,y,size,w,76);
        label.resizeTextForBestFit=true;label.resizeTextMinSize=28;label.resizeTextMaxSize=size*2;
        label.color=color??Color.white;return label;
    }
    static Image Button(Transform p,string title,string key,float x,float y,float w,float h,UnityAction run,int size=33){
        var image=Pic(p,key,x,y,w,h);
        image.gameObject.name=title;
        Words(image.transform,title,0,4,size,w-24);
        if(run!=null)Tap(image,run);else image.color=new Color(.65f,.73f,.85f);
        return image;
    }
    static RectTransform Window(Component owner,string title,UnityAction close,bool compact=false){
        var canvas=owner.GetComponentInParent<Canvas>().rootCanvas;
        var host=Rect(canvas.transform,"Winter • "+title,0,0,0,0);Stretch(host);
        var shade=Pic(host,null,0,0,0,0);Stretch(shade.rectTransform);
        shade.raycastTarget=true;shade.color=new Color(.008f,.045f,.155f,.79f);
        var area=Rect(host,"Safe area",0,0,720,1140);host.gameObject.AddComponent<WinterLayout>().Init(area,false);
        var card=Rect(area,title,0,compact?-50:-27,676,compact?850:956);
        float top=card.sizeDelta.y/2;
        HolidayArt.Panel(card,0,664,top*2+8);
        Pic(card,"Tree",-214,top-2,109,144);
        Pic(card,"Tree",214,top-2,109,144);
        if(!compact)HolidayArt.Icon(card,5,0,top+37,158);
        var cap=Pic(card,"Berry",0,top-33,614,119);
        Words(cap.transform,title,0,5,50,507);
        Pic(card,"Star",-276,top-27,65,65);
        var x=Pic(card,"Ruby",293,top+6,90,85);
        for(int i=-1;i<=1;i+=2)Pic(x.transform,null,0,4,11,43).transform.localRotation=Quaternion.Euler(0,0,45*i);
        Tap(x,()=>{host.gameObject.SetActive(false);Object.Destroy(host.gameObject);close?.Invoke();});
        card.DOScale(.88f,.24f).From().SetEase(Ease.OutBack).SetUpdate(true).SetLink(card.gameObject);
        return card;
    }
    static void Hide(Transform card){
        if(!card)return;
        var root=card.parent.parent.gameObject;root.SetActive(false);Object.Destroy(root);
    }
    static void Row(Transform root,float y,string icon,string name,string body,string cta,UnityAction click,string skin="Leaf"){
        var line=Pic(root,"Ice",0,y,610,114);
        line.color=click!=null?new Color32(125,181,255,255):new Color32(96,151,208,255);
        Pic(line.transform,"Night",-239,3,104,97);
        int frame=System.Array.IndexOf(Names,name);
        int item=System.Array.IndexOf(Packs,name);
        if(frame>=0)HolidayArt.Icon(line.transform,new[]{15,16,13,17,6}[frame],-239,5,89);
        else if(item>=0)HolidayArt.Icon(line.transform,new[]{16,12,13,14,5,17}[item],-239,5,89);
        else Pic(line.transform,icon,-239,4,83,83);
        var caption=Words(line.transform,name,-28,23,31,293);
        caption.alignment=TextAnchor.MiddleLeft;
        var detail=Words(line.transform,body,-28,-15,23,294,Color.white);
        detail.alignment=TextAnchor.MiddleLeft;
        Button(line.transform,cta,skin,213,3,158,83,click,26);
    }
    static Image Symbol(Transform p,string kind,float x,float y){
        var baseIcon=Pic(p,"Azure",x,y,94,89);
        var t=baseIcon.transform;
        void Bar(float a,float b,float w,float h,float z=0){
            Pic(t,null,a,b+4,w,h).transform.localRotation=Quaternion.Euler(0,0,z);
        }
        if(kind=="Music"){
            Bar(-9,3,6,34);Bar(15,7,6,34);Bar(3,21,30,8,10);
            Pic(t,"Pearl",-16,-10,19,15);Pic(t,"Pearl",8,-6,19,15);
        }else if(kind=="Vibration"){
            Bar(0,0,25,45);Pic(t,null,0,7,16,29).color=new Color(.12f,.35f,.74f);
            for(int i=-1;i<=1;i+=2){Bar(i*21,0,4,25);Bar(i*29,0,4,14);}
        }else{
            Bar(-17,0,12,17);for(int i=0;i<6;i++)Bar(-10+i*2,0,3,20+i*4);
            Bar(10,0,5,16);Bar(21,0,5,31);
        }
        return baseIcon;
    }
    static void Sound(Transform card,int y,string name,float value,UnityAction<float> change){
        Symbol(card,name,-243,y);
        Words(card,name,-103,y,31,170);
        var r=Rect(card,name,129,y,284,80);
        var bg=Pic(r,"Night",0,0,284,45);bg.raycastTarget=true;
        bg.pixelsPerUnitMultiplier=6;
        var range=Rect(r,"Track",0,0,236,19);
        var fill=Pic(range,null,0,0,0,0);fill.color=Gold;Stretch(fill.rectTransform);
        var slide=r.gameObject.AddComponent<Slider>();
        var handle=Pic(range,"Pearl",0,0,52,34);handle.raycastTarget=true;
        slide.handleRect=handle.rectTransform;slide.targetGraphic=handle;slide.fillRect=fill.rectTransform;
        slide.SetValueWithoutNotify(value);slide.onValueChanged.AddListener(change);
    }
    static RectTransform SettingsView(Component owner,UnityAction close,UnityAction restart,UnityAction home,
        float music,float fx,bool haptic,bool notifications,UnityAction<float> sound,UnityAction<float> tune,UnityAction<bool> vibration,UnityAction<bool> push){
        var c=Window(owner,"Settings",close,true);
        Sound(c,243,"Sound",fx,sound);Sound(c,123,"Music",music,tune);
        void Switch(string name,int y,bool active,UnityAction<bool> on){
            if(y>0)Symbol(c,"Vibration",-243,y);else Pic(c,"Present",-243,y,88,85);
            Words(c,name,-52,y,31,282).alignment=TextAnchor.MiddleLeft;
            var pill=Pic(c,"Leaf",192,y,166,84);
            var handle=Pic(pill.transform,"Pearl",0,3,66,66);
            var state=Words(pill.transform,"",0,4,25,85);
            void Paint(){
                pill.sprite=SpriteFor(active?"Leaf":"Ice");
                handle.rectTransform.anchoredPosition=new Vector2(active?43:-43,3);
                state.rectTransform.anchoredPosition=new Vector2(active?-26:26,4);state.text=active?"ON":"OFF";
            }
            Paint();Tap(pill,()=>{active=!active;Paint();on(active);});
        }
        Switch("Vibration",5,haptic,vibration);Switch("Notifications",-111,notifications,push);
        Button(c,"Continue","Leaf",0,-241,551,115,()=>{Hide(c);close?.Invoke();},42);
        if(restart!=null) {
            var again=Button(c,"Restart","Berry",-140,-354,265,98,restart);
            again.color=new Color(1,.79f,.36f);
            Button(c,"Home","Ice",140,-354,265,98,home);
        }else Words(c,"North Pole Express",0,-350,30,505,Sky);
        return c;
    }
    static readonly string[] Names={"Reindeer Stable","Gift Factory","Magic Workshop","Snow Guardian","Santa's House"};
    static readonly string[] Details={"Flying Sleigh costs 10% less","Earn 10% more level gold","Lasso every 20 wins","Shield every 20 wins","Unlock the royal outfit"};
    static readonly string[] Icons={"Rudy","Present","Gift2","Star","House"};
    internal static readonly int[] Costs={10,20,35,50,75};
    static readonly string[] Packs={"Starter Pack","Small Pack","Santa Pack","Sleigh Pack","North Pole Pack","Ad-free Trails"};
    static readonly string[] Offers={"500 gold + 3 boosts","1,000 gold","3,000 gold + 5 boosts","7,000 gold + Aurora sled","16,000 gold + Santa suit","No forced ads • videos stay"};
    static readonly string[] Prices={"$0.99","$1.99","$4.99","$9.99","$19.99","$3.99"};
    internal static readonly int[] Amounts={500,1000,3000,7000,16000,0};
    internal static readonly int[] DailyGold={50,65,80,100,120,150,200};
}
