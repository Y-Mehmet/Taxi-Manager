using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;
using static YuleUI;

public static class WinterResult
{
    public static RectTransform Show(Component owner,int index,int stars,int coins,LevelInvoiceData invoice,
        UnityAction retry,UnityAction next=null)
    {
        bool win=next!=null;
        var canvas=(RectTransform)owner.GetComponentInParent<Canvas>().rootCanvas.transform;
        var area=ScreenArt(canvas,"Delivery result");
        var shade=Pic(area.parent,null,0,0,0,0);
        shade.color=new Color(.04f,.05f,.25f,.32f);
        Stretch(shade.rectTransform);shade.transform.SetSiblingIndex(1);
        var sheet=Rect(area,"Delivery report",0,0,720,1080);
        var plate=Pic(sheet,"Night",0,-42,616,win?680:571);
        var mascot=WinterMap.SantaSled(sheet,!win);
        mascot.anchorMin=mascot.anchorMax=Vector2.one*.5f;
        mascot.anchoredPosition=new Vector2(0,win?431:384);
        mascot.localScale=Vector3.one*1.53f;
        if(!win){
            mascot.DOLocalRotate(new Vector3(0,0,-9),.64f).SetEase(Ease.OutSine).SetUpdate(true).SetLink(mascot.gameObject);
            mascot.DOAnchorPosY(358,.72f).SetUpdate(true).SetLink(mascot.gameObject);
        }
        var title=Pic(sheet,win?"Berry":"Ice",0,win?265:218,665,135);
        Label(title.transform,win?"Level Complete!":"Out of Lives",0,6,60,628);
        Label(sheet,WinterStages.Title(index+1)+" "+(index+1),0,win?156:106,44,500);
        if(win){
            for(int i=0;i<3;i++){
                float size=i==1?152:117;
                var icon=Pic(sheet,"Star",(i-1)*143,i==1?49:22,size,size);
                if(i>=stars)icon.color=new Color(.28f,.42f,.69f,.78f);
                else icon.transform.DOScale(0,.39f).From().SetDelay(.25f+i*.13f).SetUpdate(true).SetEase(Ease.OutBack).SetLink(icon.gameObject);
            }
            int net=invoice!=null?invoice.CalculateNetEarnings():coins;
            var reward=Pic(sheet,"Ice",0,-276,435,105);
            Pic(reward.transform,"Coin",-154,5,80,80);
            var total=Label(reward.transform,(net>0?"+":"")+net,31,6,49,295);
            WinterPrize.Animate(sheet,stars,invoice!=null?net:0);
            if(invoice!=null){
                string pay="Delivery +"+invoice.reward;
                if(invoice.perfect>0)pay+="   Perfect +"+invoice.perfect;
                if(invoice.factoryBonus>0)pay+="   Factory +"+invoice.factoryBonus;
                Label(sheet,pay,0,-73,24,575);
                Label(sheet,invoice.prize??"",0,-115,26,575).color=new Color32(255,221,106,255);
                SnowShop.DoubleOffer(sheet,invoice,total);
            }else Label(sheet,"Coins",0,-134,37,460);
        }else{
            Pic(sheet,"Present",0,-4,117,112);
            Label(sheet,"Match the next gifts before\nthe rival sleighs take them!",0,-146,36,559,130);
        }
        bool busy=false;
        void ActionButton(string title,string key,float x,float width,UnityAction run){
            var bg=Pic(sheet,key,x,win?-450:-340,width,122);
            Label(bg.transform,title,0,6,41,width-14);
            Tap(bg,()=>{if(busy)return;busy=true;run();});
        }
        if(win){
            if(stars<3)ActionButton("Replay","Ice",-188,229,retry);
            ActionButton("Continue","Leaf",stars<3?126:0,stars<3?367:450,()=>{WinterMap.Depart(index);next();});
        }else{
            ActionButton("Map","Ice",-188,229,()=>SceneManager.Instance.LoadMainMenu());
            ActionButton("Try Again","Leaf",126,367,retry);
        }
        sheet.DOScale(.68f,.36f).From().SetUpdate(true).SetEase(Ease.OutBack).SetLink(sheet.gameObject);
        return (RectTransform)area.parent;
    }
}