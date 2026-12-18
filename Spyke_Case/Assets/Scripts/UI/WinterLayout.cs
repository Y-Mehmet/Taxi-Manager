using UnityEngine;

public sealed class WinterLayout : MonoBehaviour
{
    RectTransform area;
    bool map;
    Rect safe;
    Vector2 size;
    public void Init(RectTransform t,bool isMap)
    {
        area=t;map=isMap;Resize();
    }
    void LateUpdate()
    {
        if(safe!=Screen.safeArea || size!=((RectTransform)transform).rect.size)Resize();
    }
    void Resize()
    {
        safe=Screen.safeArea;
        size=((RectTransform)transform).rect.size;
        if(size.x<=0||size.y<=0)return;
        var fraction=new Vector2(safe.width/Screen.width,safe.height/Screen.height);
        var available=size*fraction;
        float scale=Mathf.Min(available.x/720,available.y/(map?990:1140));
        if(scale<=0)return;
        area.localScale=Vector3.one*scale;
        area.sizeDelta=new Vector2(720,available.y/scale);
        area.anchoredPosition=size*(safe.center/new Vector2(Screen.width,Screen.height)-Vector2.one*.5f);
    }
}