using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using static YuleUI;

internal static class HolidayArt
{
    // Atlas coordinates use a top-left origin. Each pose has its own bounds.
    static readonly Rect[] regions = {
        new Rect(84,0,278,409),new Rect(486,10,274,400),new Rect(870,0,325,382),
        new Rect(60,418,308,383),new Rect(468,443,302,357),new Rect(858,404,354,367),
        new Rect(2,808,406,418),new Rect(414,808,412,418),new Rect(848,814,397,414),
        new Rect(10,63,398,280),new Rect(430,63,402,280),new Rect(856,63,398,280),
        new Rect(24,451,366,330),new Rect(424,400,381,387),new Rect(847,400,395,390),
        new Rect(13,803,383,414),new Rect(424,803,395,414),new Rect(853,803,386,414)
    };
    static readonly Sprite[] sprites=new Sprite[18];
    static Sprite Frame(int id){
        if(sprites[id])return sprites[id];
        var tex=Resources.Load<Texture2D>(id<9?"Yule/Joy":"Yule/JoyItems");
        var r=regions[id];
        float k=tex.width/1254f;
        return sprites[id]=Sprite.Create(tex,new Rect(r.x*k,(1254-r.yMax)*k,r.width*k,r.height*k),
            Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }
    internal static Image Icon(Transform root,int frame,float x,float y,float size){
        var img=Pic(root,null,x,y,size,size);
        img.sprite=Frame(frame);img.preserveAspect=true;
        return img;
    }
    internal static Image Cheer(Transform root,int pose,float x,float y,float size){
        var img=Icon(root,pose,x,y,size);
        var rt=img.rectTransform;
        var anim=DOTween.Sequence().SetUpdate(true).SetLink(img.gameObject).SetLoops(-1);
        if(pose==6){
            anim.AppendInterval(.32f).AppendCallback(()=>img.sprite=Frame(7))
                .Append(rt.DOAnchorPosY(y+12,.23f).SetEase(Ease.OutQuad))
                .Append(rt.DOAnchorPosY(y,.26f).SetEase(Ease.InQuad))
                .AppendInterval(1.6f).AppendCallback(()=>img.sprite=Frame(6)).AppendInterval(.65f);
            return img;
        }
        anim.AppendInterval(.22f).AppendCallback(()=>img.sprite=Frame(pose+1))
            .Append(rt.DOAnchorPosY(y-size*.046f,.14f).SetEase(Ease.InQuad))
            .AppendCallback(()=>img.sprite=Frame(pose+2))
            .Append(rt.DOAnchorPosY(y+size*.16f,.3f).SetEase(Ease.OutQuad))
            .Join(rt.DOLocalRotate(new Vector3(0,0,7),.26f))
            .Append(rt.DOAnchorPosY(y,.31f).SetEase(Ease.InQuad))
            .Join(rt.DOLocalRotate(Vector3.zero,.29f))
            .AppendCallback(()=>img.sprite=Frame(pose+1))
            .AppendInterval(.15f).AppendCallback(()=>img.sprite=Frame(pose)).AppendInterval(1.12f);
        return img;
    }
    internal static Image Panel(Transform root,float y,float w,float h){
        var back=Pic(root,"Night",0,y-11,w+16,h+18);
        back.color=new Color32(24,37,90,255);
        var trim=Pic(root,"Leaf",0,y,w+11,h+12);
        trim.color=new Color32(255,197,68,255);
        var body=Pic(root,"Night",0,y,w,h);
        Pic(body.transform,"Ice",0,1,w-21,h-22).color=new Color32(80,122,216,135);
        return body;
    }
    internal static void Sparkle(Transform root,float y){
        for(int j=0;j<12;j++){
            float a=j*Mathf.PI/6;
            var star=Pic(root,"Star",Mathf.Cos(a)*224,y+Mathf.Sin(a)*110,25,25).rectTransform;
            star.DOScale(.24f,.56f+j*.025f).SetLoops(-1,LoopType.Yoyo).SetUpdate(true).SetLink(star.gameObject);
            star.DOLocalRotate(new Vector3(0,0,88),1.2f).SetLoops(-1,LoopType.Yoyo).SetUpdate(true).SetLink(star.gameObject);
        }
    }
}