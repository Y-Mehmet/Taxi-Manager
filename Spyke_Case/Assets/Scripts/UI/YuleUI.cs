using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Coordinates in a 720-wide portrait layout. Keep visual art separate from save data.
public static class YuleUI
{
    static readonly Dictionary<string, Sprite> art = new();
    static Font face;
    public static Sprite SpriteFor(string key)
    {
        if (art.TryGetValue(key, out var sprite) && sprite) return sprite;
        var tex = Resources.Load<Texture2D>("Yule/" + key);
        bool pill = key=="Leaf" || key=="Berry" || key=="Night" || key=="Ice";
        return art[key] = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), Vector2.one*.5f,
            100,0,SpriteMeshType.FullRect,pill ? new Vector4(110,108,110,108) : Vector4.zero);
    }
    public static RectTransform Rect(Transform p,string name,float x,float y,float w,float h,float anchor=.5f)
    {
        var t = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        t.SetParent(p,false);
        t.anchorMin=t.anchorMax=new Vector2(.5f,anchor);
        t.sizeDelta=new Vector2(w,h);
        t.anchoredPosition=new Vector2(x,y);
        return t;
    }
    public static void Stretch(RectTransform t)
    {
        t.anchorMin=Vector2.zero; t.anchorMax=Vector2.one;
        t.offsetMin=t.offsetMax=Vector2.zero;
    }
    public static Image Pic(Transform p,string key,float x,float y,float w,float h,float anchor=.5f)
    {
        var i=Rect(p,key??"Backdrop",x,y,w,h,anchor).gameObject.AddComponent<Image>();
        i.raycastTarget=false;
        if(key!=null) {
            i.sprite=SpriteFor(key);
            if(i.sprite.border!=Vector4.zero){i.type=Image.Type.Sliced;i.pixelsPerUnitMultiplier=2.2f;}
        }
        return i;
    }
    public static Text Label(Transform p,string words,float x,float y,int size,float w,float h=90)
    {
        var a=Rect(p,words,x,y,w,h).gameObject.AddComponent<Text>();
        if(!face)face=Resources.Load<Font>("Yule/Title");
        a.rectTransform.sizeDelta*=2;
        a.rectTransform.localScale=Vector3.one*.5f;
        a.font=face;a.fontSize=size*2;a.alignment=TextAnchor.MiddleCenter;
        a.raycastTarget=false;a.text=words;a.verticalOverflow=VerticalWrapMode.Overflow;
        var outline=a.gameObject.AddComponent<Outline>();
        outline.effectColor=new Color32(23,38,94,255);
        float d=Mathf.Max(3f,size*.094f);outline.effectDistance=new Vector2(d,-d);
        return a;
    }
    public static Button Tap(Image image,UnityAction click)
    {
        image.raycastTarget=true;
        var b=image.gameObject.AddComponent<Button>();
        RushTouch.Attach(b);b.targetGraphic=image;b.onClick.AddListener(click);
        return b;
    }
    public static RectTransform ScreenArt(RectTransform host,string name, bool map=false)
    {
        var view=Rect(host,name,0,0,0,0);Stretch(view);
        var bg=Pic(view,"Valley",0,0,0,0);
        Stretch(bg.rectTransform);bg.raycastTarget=true;
        var area=Rect(view,"Safe area",0,0,720,1280);
        var layout=view.gameObject.AddComponent<WinterLayout>();
        layout.Init(area,map);
        return area;
    }
    public static RectTransform Brand(Transform root)
    {
        var art=Rect(root,"Christmas Express",0,80,720,660);
        Pic(art,"Santa",0,163,340,340);
        Pic(art,"Berry",0,-69,622,171);
        var logo=Label(art,"Santa Rush",0,-62,87,620);
        logo.color=new Color32(255,242,163,255);
        Pic(art,"Night",0,-175,500,93);
        Label(art,"COLOR JAM",0,-170,35,450);
        Pic(art,"Star",-250,-172,65,65);
        Pic(art,"Star",250,-172,65,65);
        return art;
    }
    public static GameObject Splash(RectTransform canvas)
    {
        var root=ScreenArt(canvas,"Cargo Factory");
        Brand(root);
        return root.parent.gameObject;
    }
}
