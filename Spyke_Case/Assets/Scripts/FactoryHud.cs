using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using static FactoryMesh;

// Reskin the existing controls, keeping the original callbacks, text bindings and
// availability state. The only new label is the current level number.
public sealed class FactoryHud : MonoBehaviour
{
    static Sprite steel,gold,title,coin,beam;
    static Sprite Art(bool medallion)
    {
        int w=medallion?160:720,h=medallion?160:80;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float t=y/(float)h;
            Color c;
            if(medallion){
                float u=x-79.5f,v=y-79.5f;
                float r=Mathf.Sqrt(u*u+v*v);
                c=Color.Lerp(Hex(0x873608),Hex(0xfff4a3),t);
                if(r<74)c=Color.Lerp(Hex(0xf38802),Hex(0xffed7c),t);
                if(r<63)c=Color.Lerp(Hex(0xffc621),Hex(0xdc6a04),t);
                if(r<59)c=Color.Lerp(Hex(0xee8000),Hex(0xffbf0e),t);
                float a=Mathf.Repeat(Mathf.Atan2(u,v)+.628319f,1.256637f)-.628319f;
                float d=25.2f/(.51f*Mathf.Cos(a)+.86f*Mathf.Abs(Mathf.Sin(a)))-r;
                if(d>0)c=d<3?Hex(0xc36804):Color.Lerp(Hex(0xffbc17),Hex(0xfff8ac),t);
                if(d>3 && d<6 && v>0)c=Color.white;
                c.a=Mathf.Clamp01(79-r);
            }else{
                c=Color.Lerp(Hex(0x132239),Hex(0x405878),t);
                int seam=(x+36)%72;
                if(seam<2)c=Hex(0x172237);
                if(seam==2)c=Hex(0x637998);
                if(y>=33 && y<=44)c=Color.Lerp(Hex(0x0e1b31),Hex(0x354e70),(y-33)/11f);
                if(y==32 || y==45)c=Hex(0x5a7395);
                if(seam<=5 && y>=31 && y<=47)c=Hex(seam==0?0x0c182b:0x435b7b);
                if(y<8)c=Color.Lerp(Hex(0x192a43),Hex(0x8ba7c9),y/8f);
                if(y==8 || y==9)c=Hex(0x101d32);
                if(y>10 && y<29)c*=.71f+.29f*(y-10)/19f;
                if((seam-10)*(seam-10)+(y-16)*(y-16)<8)c=y>=16?Hex(0x8ba5c9):Hex(0x0a1527);
                c.a=1;
            }
            pixels[y*w+x]=c;
        }
        tex.SetPixels32(pixels);tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    void RemainingBadge(Transform caption,Transform amount)
    {
        if(!caption || !amount || !Camera.main)return;
        var canvas=caption.parent;
        if(!canvas || amount.parent!=canvas || !canvas.parent)return;
        var tunnel=canvas.parent.Find("underpasslowpoly");
        if(tunnel)foreach(var r in tunnel.GetComponentsInChildren<Renderer>())r.enabled=false;
        var camera=Camera.main.transform;
        var card=NewPlate(canvas,"Winter tickets",title);
        var panel=Fit(card.transform,.5f,.5f,0,0,96,112);
        panel.localScale=Vector3.one*.01f;
        panel.rotation=camera.rotation;
        panel.position=amount.position-camera.up*.155f-camera.forward*.48f;
        var framing=GetComponent<WinterFraming>();
        if(framing)framing.Counter=panel;
        card.pixelsPerUnitMultiplier=1.65f;
        void Line(Transform item,float y,float size,Color color){
            item.SetParent(panel,false);
            Fit(item,.5f,.5f,0,y,83,size+10);
            item.localRotation=Quaternion.identity;
            var tx=item.GetComponent<TMP_Text>();
            if(!tx)return;
            Type(item,size);
            tx.color=color;
            tx.raycastTarget=false;
        }
        Line(amount,17,52,Hex(0xffdd5c));
        Line(caption,-24,20,Color.white);
    }
    internal static Image BayBadge(TMPro.TMP_Text value){
        if(!steel)steel=Plate(false);
        var badge=NewPlate(value.transform.parent,"Cargo remaining",steel);
        badge.pixelsPerUnitMultiplier=2.7f;
        Fit(badge.transform,.5f,.5f,0,0,56,43);
        badge.transform.SetAsFirstSibling();
        Fit(value.transform,.5f,.5f,0,1,49,40);
        value.transform.localRotation=Quaternion.identity;
        Type(value.transform,31);
        value.raycastTarget=false;
        return badge;
    }

    static Sprite Plate(bool amber,bool goldRim=false)
    {
        const int size=144;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        texture.name="Stamped metal";
        texture.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[size*size];
        var top=Hex(amber?0xffed89:0x354968);
        var low=Hex(amber?0xed7300:0x0b1224);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float X=Mathf.Abs(x-71.5f),Y=Mathf.Abs(y-71.5f);
            float d=43f-new Vector2(Mathf.Max(X-28,0),Mathf.Max(Y-28,0)).magnitude;
            float face=43f-new Vector2(Mathf.Max(X-23,0),Mathf.Max(Mathf.Abs(y-76)-23,0)).magnitude;
            float t=y/143f;
            Color c=Hex(0x0a1425);
            if(d>2) c=Color.Lerp(Hex(amber?0xb24d00:0x17233d),Hex(amber||goldRim?0xffda65:0xc3d6f0),t);
            if(face>0) c=goldRim?Hex(0xffac1e):Hex(amber?0xffc02a:0x7895b7);
            if(face>4)c=Color.Lerp(low,top,t*t);
            if(face>4 && amber)c=Color.Lerp(c,Hex(0xffbb20),.27f);
            if(face>4 && face<11)c=Color.Lerp(c,y<65?Hex(0x472512):Color.white,.19f);
            if(face>11 && t>.78f)c=Color.Lerp(c,Color.white,(t-.78f)*.64f);
            if(face>4 && face<7 && t>.55f)c=Color.Lerp(c,Color.white,.48f);
            c.a=Mathf.Clamp01(d);
            pixels[y*size+x]=c;
        }
        texture.SetPixels32(pixels);texture.Apply(false,true);
        return Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(62,62,62,62));
    }

    static RectTransform Fit(Transform t,float ax,float ay,float x,float y,float w,float h)
    {
        if(!t)return null;
        var rt=(RectTransform)t;
        rt.anchorMin=rt.anchorMax=new Vector2(ax,ay);
        rt.pivot=Vector2.one*.5f;
        rt.anchoredPosition=new Vector2(x,y);
        rt.sizeDelta=new Vector2(w,h);
        rt.localScale=Vector3.one;
        return rt;
    }

    static Image Skin(Transform t,Sprite sprite)
    {
        if(!t || !t.TryGetComponent<Image>(out var img))return null;
        img.sprite=sprite;img.type=Image.Type.Sliced;img.preserveAspect=false;
        img.color=Color.white;
        img.pixelsPerUnitMultiplier=1.12f;
        return img;
    }

    static Image NewPlate(Transform parent,string label,Sprite sprite)
    {
        var obj=new GameObject(label,typeof(RectTransform),typeof(Image));
        obj.transform.SetParent(parent,false);
        var img=Skin(obj.transform,sprite);
        img.raycastTarget=false;
        return img;
    }

    static void Type(Transform t,float max,bool white=true)
    {
        if(!t || !t.TryGetComponent<TMP_Text>(out var tx))return;
        tx.enableAutoSizing=true;
        tx.fontSizeMin=18;
        tx.fontSizeMax=max;
        tx.alignment=TextAlignmentOptions.Center;
        tx.fontStyle=FontStyles.Bold;
        tx.textWrappingMode=TextWrappingModes.NoWrap;
        tx.margin=Vector4.zero;
        if(white)tx.color=Color.white;
    }

    TMP_Text rescue;
    int displayed = -1;
    void LateUpdate()
    {
        if (!rescue || !UberManager.Instance) return;
        var team=UberManager.Instance;
        int state=team.ShieldUsed ? 100 : team.RescueStreak;
        if (team.RescueTarget==0 || state==displayed) return;
        displayed=state;
        rescue.color=Hex(team.ShieldReady ? 0x78ffcb : 0xffda76);
        rescue.text=team.ShieldUsed ? "Gift saved!" : team.ShieldReady ? "Shield ready!" :
            "Streak "+state+"/"+team.RescueTarget+"  -  Shield";
    }

    IEnumerator Start()
    {
        yield return null;
        var remaining=GameObject.Find("uberText");
        if(remaining && remaining.TryGetComponent<TMP_Text>(out var counter)){
            counter.text="LIVES";
            counter.textWrappingMode=TextWrappingModes.NoWrap;
            counter.enableAutoSizing=false;
            counter.color=Color.white;
        }
        var pause=GameObject.Find("PauseBtn");
        if(!pause)yield break;
        var bar=pause.transform.parent;
        var canvas=bar.GetComponentInParent<Canvas>();
        if(!canvas || bar.name!="StatusBar_Group")yield break;
        if(!gold){if(!steel)steel=Plate(false);gold=Plate(true);title=Plate(false,true);beam=Art(false);coin=Art(true);}
        var amount=GameObject.Find("uberCount");
        if(remaining && amount)RemainingBadge(remaining.transform,amount.transform);
        var root=(RectTransform)canvas.transform;
        if(!root.GetComponent<SleighGuide>())root.gameObject.AddComponent<SleighGuide>();
        float width=root.rect.width;
        float u=width/1440f;
        if(u<=0)yield break;
        float upper=0,lower=0;
        if(Screen.height>Screen.width && Screen.height>0){
            upper=(Screen.height-Screen.safeArea.yMax)*root.rect.height/Screen.height;
            lower=Screen.safeArea.yMin*root.rect.height/Screen.height;
        }
        var holder=Fit(bar,.5f,1,0,-80*u-upper,1440,170);
        holder.localScale=Vector3.one*u;
        var rail=NewPlate(bar,"Steel beam",beam);
        rail.type=Image.Type.Simple;
        Fit(rail.transform,.5f,.5f,0,0,1440,160);
        rail.transform.SetAsFirstSibling();
        var speed=bar.Find("SpeedButton");
        var money=bar.Find("Stats_Gold");
        Fit(pause.transform,0,.5f,89,0,140,130);
        Skin(pause.transform,steel);
        Fit(pause.transform.Find("Image"),.5f,.5f,0,4,78,78);
        Fit(speed,0,.5f,235,0,114,104);Skin(speed,steel);
        if(speed){
            var value=speed.GetComponentInChildren<TMP_Text>();
            if(value){Fit(value.transform,.5f,.5f,0,4,115,76);Type(value.transform,55);}
        }
        var plate=NewPlate(bar,"Factory level",title);
        plate.pixelsPerUnitMultiplier=.87f;
        Fit(plate.transform,.5f,.5f,0,0,478,117);
        var label=new GameObject("Level",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(plate.transform,false);
        Fit(label.transform,.5f,.5f,0,5,419,100);
        label.raycastTarget=false;
        int number=ResourceManager.Instance ? ResourceManager.Instance.CurrentLevel+1 : 1;
        string difficulty=WinterStages.Title(number);
        label.text=difficulty+" "+number;
        var copy=speed ? speed.GetComponentInChildren<TMP_Text>() : null;
        if(copy){label.font=copy.font;label.fontSharedMaterial=copy.fontSharedMaterial;}
        bool mission=UberManager.TargetFor(number)>0;
        Type(label.transform,mission?46:difficulty=="Level"?66:49);
        if (mission){
            Fit(label.transform,.5f,.5f,0,25,424,57);
            label.text=difficulty+" "+number;
            rescue=new GameObject("Shield progress",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            rescue.transform.SetParent(plate.transform,false);
            Fit(rescue.transform,.5f,.5f,0,-22,426,48);
            rescue.font=label.font;
            rescue.fontSharedMaterial=label.fontSharedMaterial;
            rescue.raycastTarget=false;
            Type(rescue.transform,35,false);
        }
        label.characterSpacing=-2;
        label.faceColor=Color.white;
        var shadow=label.gameObject.AddComponent<UnityEngine.UI.Shadow>();
        shadow.effectColor=new Color(.01f,.02f,.06f,.82f);
        shadow.effectDistance=new Vector2(0,-3);
        if(money){
            if(money.TryGetComponent<HorizontalLayoutGroup>(out var layout))layout.enabled=false;
            if(money.TryGetComponent<ContentSizeFitter>(out var fit))fit.enabled=false;
            Fit(money,1,.5f,-202,0,358,106);Skin(money,steel);
            Fit(money.Find("Button_Add"),1,.5f,-49,4,65,65);
            var token=money.Find("Energe");
            Fit(token,0,.5f,31,3,106,106);
            if(token && token.TryGetComponent<Image>(out var icon)){
                icon.sprite=coin;icon.type=Image.Type.Simple;icon.color=Color.white;
            }
            Fit(money.Find("Text_Value"),.5f,.5f,3,5,180,82);
            Type(money.Find("Text_Value"),57);
        }
        var bag=bar.Find("CoinBagImage");
        if(bag){
            var inset=NewPlate(bar,"Reward pocket",steel);
            Fit(inset.transform,0,.5f,372,0,98,94);
            inset.transform.SetSiblingIndex(bag.GetSiblingIndex());
            Fit(bag,0,.5f,372,2,72,72);
        }
        var bottom=root.Find("AbilityPanel");
        if(!bottom)yield break;
        var row=bottom.Find("Panel");
        if(!row)yield break;
        Fit(bottom,.5f,0,0,142*u+lower,1440,284).localScale=Vector3.one*u;
        Fit(row,.5f,.5f,0,0,1250,280);

        foreach(var t in new[]{bottom,row}){
            if(t.TryGetComponent<LayoutGroup>(out var l))l.enabled=false;
            if(t.TryGetComponent<Image>(out var bg))bg.color=Color.clear;
        }
        string[] keys={"AddPark","Flasher","Tow","Shuffle"};
        for(int i=0;i<keys.Length;i++){
            var btn=row.Find(keys[i]);
            if(!btn)continue;
            Fit(btn,.5f,.5f,(i-1.5f)*300,18,242,191);
            Skin(btn,steel);
            if(btn.TryGetComponent<Button>(out var button)){
                var palette=button.colors;
                palette.disabledColor=new Color(.62f,.68f,.78f,1);
                button.colors=palette;
            }
            var icon=btn.Find("abilityicon");
            if(icon){
                var symbol=NewPlate(btn,"Tool symbol",WinterIcons.Get(keys[i]));
                symbol.type=Image.Type.Simple;
                symbol.preserveAspect=true;
                Fit(symbol.transform,.5f,.5f,0,21,150,150);
                symbol.transform.SetAsFirstSibling();
                // Keep the live lock graphic and its native unlock state.
                if(icon.TryGetComponent<Image>(out var image)){
                    bool locked=AbilityUnlockManager.Instance && image.sprite &&
                        image.sprite==AbilityUnlockManager.Instance.GetLockedIconSprite();
                    if(locked){
                        Fit(icon,.5f,.5f,-77,55,58,64);
                        image.preserveAspect=true;
                        symbol.color=new Color(.97f,.97f,.97f,.94f);
                    }else image.enabled=false;
                }
            }
            var badge=btn.Find("countImage");
            Fit(badge,1,1,-18,-19,61,61);
            Skin(badge,steel);
            if(badge){
                var caption=badge.Find("countText");
                Fit(caption,.5f,.5f,0,1,50,44);
                Type(caption,31);
            }
            var nameLabel=btn.Find("abilityNameText");
            Fit(nameLabel,.5f,.5f,0,-59,219,46);Type(nameLabel,i==1?27:34);
            if(nameLabel && nameLabel.TryGetComponent<TMP_Text>(out var captionText))
                captionText.text=new[]{"Extra Bay","Flying Sleigh","Lasso","Shuffle"}[i];
            var cost=btn.Find("costText");
            if(cost){
                var foot=NewPlate(btn,"Cost plate",steel);
                Fit(foot.transform,.5f,.5f,0,-120,207,54);
                foot.transform.SetAsFirstSibling();
                Fit(cost,.5f,.5f,0,-118,181,50);
                Type(cost,36,false);
            }
        }
    }
}
