using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using static YuleUI;
using static NorthPole;

// The provider owns store verification, transaction deduplication and restoring non-consumables.
// Completion callbacks must run on the Unity thread. Nothing is granted on cancel or failure.
public interface IWinterCommerce
{
    string LocalPrice(string product);
    bool HasVideo(string placement);
    void ShowRewarded(string placement,Action<bool> completed);
    void BuyVerified(string product,Action<bool> completed);
    void Interstitial(Action closed);
}
public static partial class SnowShop
{
    public static IWinterCommerce Provider;
    public static readonly string[] Products={"starter","small","santa","sleigh","north_pole","remove_ads"};
    static bool busy;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetMarket(){busy=false;Provider=null;}
    public static bool Available(string slot){
#if UNITY_EDITOR
        if(Provider==null)return true;
#endif
        return Provider!=null && Provider.HasVideo(slot);
    }
    static string Price(int i){
        if(i==5 && Data.noAds || i==0 && Data.starterClaimed)return "Owned";
#if UNITY_EDITOR
        if(Provider==null)return Prices[i];
#endif
        return Provider?.LocalPrice(Products[i])??"Offline";
    }
    static void Offer(Component parent,string slot,string details,UnityAction completed,int product=-1){
        if(busy || !parent)return;
        bool buy=product>=0;
        if(!buy && !Available(slot))return;
        var panel=Window(parent,buy?"Confirm pack":"Bonus",null,true);
        Pic(panel,buy?"Gift2":"Present",0,174,210,192);
        Words(panel,details,0,13,34,570,Gold);
        bool sandbox=false;
#if UNITY_EDITOR
        sandbox=Provider==null;
#endif
        Words(panel,sandbox?"Editor test only • No charge":buy?"Confirm in your device store":"Complete the video to claim",0,-68,27,560,Sky);
        Button(panel,sandbox?buy?"Test purchase":"Test reward":buy?"Buy  "+Price(product):"Watch video","Leaf",0,-183,534,123,()=>{
            if(busy)return;
            busy=true;
            bool called=false;
            void Finish(bool success){
                if(called)return;
                called=true;busy=false;
                if(success && (buy||parent))completed();
                else if(!success && parent)Note(parent.transform,buy?"Purchase not completed":"No video reward");
            }
            Hide(panel);
#if UNITY_EDITOR
            if(sandbox){Finish(true);return;}
#endif
            try{
                if(buy)Provider.BuyVerified(Products[product],Finish);
                else Provider.ShowRewarded(slot,Finish);
            }catch(Exception e){Debug.LogWarning(e.Message);Finish(false);}
        });
        Button(panel,"Cancel","Ice",0,-323,335,104,()=>Hide(panel));
    }
    public static void AfterWin(int level,UnityAction next){
        if(level<=10||Data==null||Data.noAds||Data.stageWins==0||Data.stageWins%5!=0||
            Data.lastAdWin==Data.stageWins||GameManager.Instance.CurrentInvoice.doubled){next();return;}
        Data.lastAdWin=Data.stageWins;Save();
        if(Provider==null){next();return;}
        bool ran=false;
        void End(){if(ran)return;ran=true;next();}
        try{Provider.Interstitial(End);}catch(Exception e){Debug.LogWarning(e.Message);End();}
    }
    public static void Options(Component owner,bool inGame){
        var d=Data;
        void Resume(){if(inGame && PauseManager.Instance)PauseManager.Instance.ResumeGame();}
        void Leave(bool map){
            if(GameManager.Instance && GameManager.Instance.CurrentState==GameManager.GameState.Playing){d.streak=0;Save();}
            Resume();Time.timeScale=1;
            if(map)SceneManager.Instance.LoadMainMenu();else SceneManager.Instance.LoadCurrentScene();
        }
        SettingsView(owner,Resume,inGame?()=>Leave(false):null,()=>Leave(true),ResourceManager.Instance.musicVolume,ResourceManager.Instance.soundFxVolume,!d.muteVibration,d.isPushNotificationEnabled,
            x=>{ResourceManager.Instance.soundFxVolume=x;if(SoundManager.instance)SoundManager.instance.SetSfxVolume(x);Save();},
            x=>{ResourceManager.Instance.musicVolume=x;if(SoundManager.instance)SoundManager.instance.SetBgmVolume(x);Save();},
            x=>{d.muteVibration=!x;Save();if(x && Application.isMobilePlatform)Handheld.Vibrate();},
            x=>{d.isPushNotificationEnabled=x;Save();});
    }
    static void Celebrate(Component owner,string title,string art,string name,string detail,UnityAction back){
        var c=Window(owner,title,back,true);
        HolidayArt.Sparkle(c,92);
        int perk=System.Array.IndexOf(Icons,art);
        var artBox=art=="Wardrobe0"?HolidayArt.Cheer(c,0,0,84,310):
            art=="House"?HolidayArt.Cheer(c,6,0,90,284):
            perk>=0?HolidayArt.Icon(c,new[]{15,16,13,17,6}[perk],0,88,268):
            Pic(c,art,0,95,299,299);

        artBox.preserveAspect=true;
        artBox.transform.DOScale(.12f,.52f).From().SetEase(Ease.OutBack).SetUpdate(true).SetLink(c.gameObject);
        for(int j=0;j<14;j++){
            float a=j*2*Mathf.PI/14;
            var star=Pic(c,"Star",0,105,39,39).rectTransform;
            star.SetSiblingIndex(artBox.transform.GetSiblingIndex());
            var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            star.anchoredPosition+=ray*145;
            var end=star.anchoredPosition+ray*90;
            star.DOAnchorPos(end,.55f).SetDelay(.12f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(c.gameObject);
            star.DOLocalRotate(new Vector3(0,0,160),.65f).SetUpdate(true).SetLink(c.gameObject);
            star.DOScale(0,.44f).SetDelay(.57f).SetUpdate(true).SetLink(c.gameObject);
        }
        Words(c,name,0,-102,42,580,Gold);
        Words(c,detail,0,-181,28,570,Sky);
        Button(c,"Continue","Leaf",0,-310,380,112,()=>{Hide(c);back();});
    }
    public static void Workshop(Component owner){
        if(Data==null)return;
        var c=Window(owner,"Workshop",null);
        WorkshopView(c,Data.totalStarsEarned,Data.workshop,i=>{
            if(!Upgrade(i)){Note(c,"Earn more stars by improving your score");return;}
            Hide(c);
            Celebrate(owner,"Perk Unlocked",Icons[i],Names[i],Details[i],()=>{
                if(i==4)Celebrate(owner,"New Santa","Wardrobe4",Styles[4],"Available in your wardrobe",()=>ShowStyle(owner,4));
                else Workshop(owner);
            });},()=>{Hide(c);Daily(owner);},()=>{Hide(c);Store(owner);},()=>{Hide(c);Style(owner);});
    }
    static void Note(Transform c,string msg){
        var note=Pic(c,"Night",0,0,618,131);note.raycastTarget=true;
        Words(note.transform,msg,0,5,28,552,Gold);
        UnityEngine.Object.Destroy(note.gameObject,1.8f);
    }
    public static void Daily(Component owner){
        var c=Window(owner,"Rewards",null);
        void Redraw(){if(!c)return;Hide(c);Daily(owner);}
        DailyView(c,Data.giftDay==0?0:Day,Data.streak,Data.giftDay>=Today,Data.chestDay>=Today,
            ()=>{Claim();Redraw();},Available("chest")?()=>Offer(c,"chest","Extra chest   +1 Shuffle",()=>{
                if(Data.chestDay>=Today)return;
                Data.chestDay=Today;Grant(AbilityType.ShuffleWagonColors);Save();Redraw();
            }):null);
    }
    public static void Store(Component owner){
        var c=Window(owner,"Gold Shop",null);
        void Redraw(){if(!c)return;Hide(c);Store(owner);}
        StoreView(c,GoldBalance(),Price,i=>Offer(c,"pack",Offers[i],()=>{
            if(!(Provider is SantaCommerce)) GivePack(i);
            Redraw();
        },i),Data.goldDay<Today && Available("gold")?()=>Offer(c,"gold","Daily video   +100 gold",()=>{
            if(Data.goldDay>=Today)return;
            Data.goldDay=Today;Give(100);Save();Redraw();
        }):null);
#if UNITY_EDITOR
        if(Provider==null)Words(c,"TEST STORE",0,-450,20,500,Gold);
#endif
        if(Provider is SantaCommerce service)
            Button(c,"Restore Purchases","Ice",0,-446,360,74,()=> {
                if(busy)return;
                if(!service.StoreReady){Note(c,"Store unavailable");return;}
                busy=true;
                service.Restore(ok=>{
                    busy=false;
                    if(!c)return;
                    if(ok)Redraw();
                    else Note(c,"No purchases restored");
                });
            },26);
    }
    static int GoldBalance()=>NorthPole.Gold;
    public static void Style(Component owner) => ShowStyle(owner,0);
    static readonly string[] Styles={"Pine Santa","Snowy Reindeer","Aurora Sleigh","Midnight Santa","Royal Santa"};
    static readonly string[] StyleDetails={"Evergreen hat • Golden star","Frosted coat • Snowy cheeks","Glacier rails • Blue lights","Moon tip • Star embroidery","Gold crown • Ruby gems"};
    static void ShowStyle(Component owner,int id){
        var c=Window(owner,"Wardrobe",null);
        var d=Data;
        int balance=GoldBalance(),cost=StylePrices[id];
        bool own=(d.outfits&(1<<id))!=0, worn=Equipped(id);
        bool gift=id==0 && !own;
        bool locked=!own && (id==4 || gift && !PineReady);
        void Select(int choice){Hide(c);ShowStyle(owner,choice);}
        Pic(c,"Coin",-103,330,54,54);
        Words(c,balance.ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+" gold",37,330,35,226,Gold);
        for(int i=0;i<6;i++){
            var star=Pic(c,"Star",(i%2==0?-1:1)*(i/2==1?226:166),249-i/2*98,i/2==1?30:48,i/2==1?30:48);
            star.transform.localRotation=Quaternion.Euler(0,0,i%2==0?18:-18);
        }
        var shade=Pic(c,"Pearl",0,22,239,25);shade.color=new Color(.018f,.066f,.21f,.64f);
        var model=id==0?HolidayArt.Cheer(c,0,0,149,239):Pic(c,"Wardrobe"+id,0,157,298,298);
        model.preserveAspect=true;
        Words(c,Styles[id],0,-15,43,540);
        Words(c,id==1 && !own && Available("snowy")?"3 stamps unlock Snowy • 1 video per day":StyleDetails[id],0,-66,27,575,Sky);
        for(int k=0;k<5;k++){
            int choice=k;
            var tab=Pic(c,k==id?"Leaf":"Ice",(k-2)*119,-165,111,114);
            if(k==0)HolidayArt.Icon(tab.transform,0,0,4,95);else Pic(tab.transform,"Wardrobe"+k,0,4,95,95).raycastTarget=false;
            if(Equipped(k))Pic(tab.transform,"Star",39,40,39,39).raycastTarget=false;
            Tap(tab,()=>Select(choice));
        }
        string note=own?worn?"Currently equipped":"Already in your collection":gift?
            PineReady?"Your free gift is ready":"Free after 10 level wins   "+d.stageWins+" / 10":
            locked?"Unlock Santa's House in Workshop":balance<cost?(cost-balance).ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+" more gold needed":
            "After purchase   "+(balance-cost).ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+" gold";
        Words(c,note,0,-265,28,582,Gold);
        string action=own?worn?"Remove":"Equip":gift?PineReady?"Claim & equip":"Free at 10 wins":locked?"Santa's House":"Buy   •   "+cost.ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+" gold";
        Button(c,action,"Leaf",0,-340,509,107,locked||!own && balance<cost?null:()=>{
            if(!Dress(id))return;
            if(worn){Select(id);return;}
            Hide(c);
            Celebrate(owner,id==0||id>=3?"New Santa":"New Look","Wardrobe"+id,Styles[id],StyleDetails[id],()=>ShowStyle(owner,id));
        });
        bool snowy=id==1 && !own && (Available("snowy") || d.snowyStamps>0);
        if(snowy){
            bool today=d.snowyVideoDay>=Today;
            string label=today?"Stamp collected   ":Available("snowy")?"Video   •   ":"Stamps   ";
            Button(c,label+d.snowyStamps+"/3","Ice",-118,-432,339,76,today||!Available("snowy")?null:
                ()=>Offer(c,"snowy","1 stamp per day • 3 unlock Snowy",()=>{
                    if(AddSnowyStamp() && c && c.gameObject.activeInHierarchy)Select(1);
                }),27);
        }else Button(c,"Workshop","Ice",-132,-432,240,76,()=>{Hide(c);Workshop(owner);},27);
        Button(c,"Gold Shop","Ice",snowy?185:132,-432,snowy?197:240,76,()=>{Hide(c);Store(owner);},27);
    }
    public static void FreeBoost(Component owner,AbilityType type,UnityAction update){
        var bill=GameManager.Instance.CurrentInvoice;
        if(bill==null || bill.usedVideo || !Available("boost"))return;
        string[] names={"Extra Bay","Flying Sleigh","Lasso","Shuffle"};
        Offer(owner,"boost","+1 "+names[(int)type],()=>{
            if(bill.usedVideo)return;
            bill.usedVideo=true;Grant(type);Save();update();
        });
    }
    public static void DoubleOffer(RectTransform sheet,LevelInvoiceData bill,Text total){
        if(!Available("double")||bill==null||bill.doubled)return;
        Image btn=null;
        btn=Button(sheet,"     2x","Leaf",0,-270,315,110,()=>Offer(sheet,"double","Extra gold   +"+bill.CalculateNetEarnings(),()=>{
            NorthPole.Double(bill);
            foreach(var label in sheet.GetComponentsInChildren<Text>())if(label.name=="AwardBalance")label.text=GoldBalance().ToString();
            total.text="+"+(2*bill.CalculateNetEarnings());
            btn.gameObject.SetActive(false);
        }),50);
        HolidayArt.Icon(btn.transform,8,-67,6,80);
    }
    public static void ContinueOffer(Component parent,Action<bool> result){
        bool done=false;
        RectTransform c=null;
        void Finish(bool ok){if(done)return;done=true;Hide(c);result(ok);}
        c=Window(parent,"One more run?",()=>Finish(false),true);
        Pic(c,"FlyingSleigh",0,199,247,183);
        Words(c,"Keep playing with 3 more lives",0,44,36,563,Gold);
        Words(c,"Balance   "+GoldBalance()+" gold",0,-20,29,482,Sky);
        Button(c,"Continue   •   400 gold","Leaf",0,-132,551,114,GoldBalance()>=400?()=>{if(Spend(400)){Save();Finish(true);}}:null);
        if(Available("continue"))Button(c,"Video   •   +3 lives","Ice",0,-255,551,109,()=>Offer(c,"continue","Continue with 3 lives",()=>Finish(true)));
        Button(c,"End run","Berry",0,-364,306,90,()=>Finish(false),29);
    }
}