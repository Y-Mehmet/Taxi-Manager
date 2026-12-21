using UnityEngine;
using DG.Tweening;
using static YuleUI;

// The payout was credited before the result panel opened.
internal static class WinterPrize
{
    public static void Animate(RectTransform sheet,int stars,int net)
    {
        for(int i=0;i<Mathf.Min(3,stars);i++){
            var start=new Vector2((i-1)*143,i==1?49:22);
            for(int j=0;j<10;j++){
                float angle=(j*.2f+i*.07f)*Mathf.PI;
                Vector2 delta=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(j%2==0?96:76);
                var star=Pic(sheet,"Star",start.x,start.y,27,27).rectTransform;
                star.localScale=Vector3.zero;
                var seq=DOTween.Sequence().SetUpdate(true).SetLink(star.gameObject);
                seq.AppendInterval(.44f+i*.13f);
                seq.Append(star.DOAnchorPos(start+delta,.57f).SetEase(Ease.OutCubic));
                seq.Join(star.DOLocalRotate(new Vector3(0,0,165),.57f));
                seq.Join(star.DOScale(1,.13f));
                seq.Insert(.68f+i*.13f,star.DOScale(0,.33f));
            }
        }
        if(net<=0 || !ResourceManager.Instance)return;
        int balance=Mathf.Max(0,ResourceManager.Instance.CurrentCoins-net);
        var target=new Vector2(228,449);
        var badge=Pic(sheet,"Night",target.x,target.y,215,90);
        Pic(badge.transform,"Coin",-75,4,61,61);
        var counter=Label(badge.transform,balance.ToString(),21,6,35,142);
        counter.resizeTextForBestFit=true;counter.resizeTextMaxSize=70;counter.resizeTextMinSize=24;
        counter.gameObject.name="AwardBalance";
        Label(badge.transform,"Balance",0,-55,22,220);
        int count=Mathf.Min(net,12);
        for(int i=0;i<count;i++){
            int step=i+1;
            var token=Pic(sheet,"Coin",-154,-271,56,56).rectTransform;
            token.localScale=Vector3.zero;
            var tween=DOTween.Sequence().SetUpdate(true).SetLink(token.gameObject);
            tween.AppendInterval(.92f+i*.055f);
            
            float bend=(i%3-1)*46;
            tween.Append(DOVirtual.Float(0,1,.81f,t=>{
                token.anchoredPosition=Vector2.Lerp(new Vector2(-154,-271),target+new Vector2(-75,4),t)
                    +new Vector2(244+bend,-90)*Mathf.Sin(t*Mathf.PI);
                token.localScale=new Vector3(.55f+.45f*Mathf.Abs(Mathf.Cos(10*t)),1,1)*Mathf.Clamp01(t*14);
            }).SetEase(Ease.InOutSine));
            tween.AppendCallback(()=>{
                token.gameObject.SetActive(false);
                if(ResourceManager.Instance.CurrentCoins==balance+net)counter.text=(balance+(int)((long)net*step/count)).ToString();
                if(step==count)badge.transform.DOPunchScale(Vector3.one*.14f,.26f,3).SetUpdate(true).SetLink(badge.gameObject);
            });
        }
    }
}