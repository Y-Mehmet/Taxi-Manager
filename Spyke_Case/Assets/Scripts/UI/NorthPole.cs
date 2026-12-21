using System;
using UnityEngine;
using static YuleUI;

public static class NorthPole
{
    public static SaveGameData Data => GameDataManager.Instance ? GameDataManager.Instance.GetSaveData() : null;
    public static int Gold => ResourceManager.Instance ? ResourceManager.Instance.CurrentCoins : 0;
    public static bool Built(int i) => Data!=null && (Data.workshop & (1<<i))!=0;
    public static void Save() { if(GameDataManager.Instance) GameDataManager.Instance.SaveGame(); }
    public static bool Spend(int value) {
        if(value<=0 || Gold<value)return false;
        return GameEconomy.Instance ? GameEconomy.Instance.SpendMainCoins(value) : ResourceManager.Instance.SpendCoins(value);
    }
    public static void Give(int value) {
        if(value<=0)return;
        if(GameEconomy.Instance)GameEconomy.Instance.AddMainCoins(value);
        else ResourceManager.Instance.AddCoins(value);
    }
    public static int Cost(AbilityType a) => a switch {
        AbilityType.AddNewStop=>300, AbilityType.UniversalPathfinding=>Built(0)?225:250,
        AbilityType.RemoveWagons=>150, AbilityType.ShuffleWagonColors=>200,
        _=>throw new ArgumentOutOfRangeException(nameof(a))};
    public static int Stock(AbilityType a) {
        var d=Data;if(d==null)return 0;
        if(d.winterBoosts==null || d.winterBoosts.Length!=4)d.winterBoosts=new int[4];
        return d.winterBoosts[(int)a];
    }
    public static void Grant(AbilityType a,int quantity=1){ Stock(a); Data.winterBoosts[(int)a]+=quantity; }
    public static bool Use(AbilityType a){
        if(Stock(a)>0)Grant(a,-1);
        else if(!Spend(Cost(a)))return false;
        Save();return true;
    }
    public static int Today => (int)(DateTime.UtcNow.Date-new DateTime(1970,1,1)).TotalDays;
    public static int Day => Data.giftDay>=Today ? Data.giftIndex : (Data.giftIndex+1)%7;
    public static bool Claim(){
        var d=Data;
        if(d==null || d.giftDay>=Today)return false;
        d.giftIndex=d.giftDay==0?0:Day;d.giftDay=Today;
        Give(SnowShop.DailyGold[d.giftIndex]);Save();return true;
    }
    public static int Base(int level){
        if(level%10==0)return 150;
        if(level==85||level==95)return 120;
        return level==25 || level>=35 && level%10==5 || level>=39 && level%10==9 ? 80:50;
    }
    public static void Start(LevelInvoiceData bill,int level){
        bill.level=level;
        var d=Data;
        if(d==null)return;
        if(d.snowShield){bill.startShield=true;d.snowShield=false;Save();}
    }
    public static void Win(LevelInvoiceData bill){
        var d=Data;
        if(bill==null || bill.paid || d==null)return;
        bill.paid=true;
        bill.reward=Base(bill.level);
        if(Built(1))bill.factoryBonus=bill.reward/10;
        if(bill.crashCount==0 && (!UberManager.Instance || UberManager.Instance.MissedGifts==0))bill.perfect=20;
        // Only new stage completions advance the streak. Replays keep the standard reward.
        if(bill.level>ResourceManager.Instance.MaxOpenedLevel){
            d.stageWins++;
            bool unlock=d.stageWins==10 && (d.outfits&1)==0;
            if(unlock)d.outfits|=1;
            d.streak=d.streak%5+1;
            switch(d.streak){
                case 1: bill.extra=25;bill.prize="Streak 1   +25 gold";break;
                case 2: Grant(AbilityType.ShuffleWagonColors);bill.prize="Streak 2   +1 Shuffle";break;
                case 3: Grant(AbilityType.RemoveWagons);bill.prize="Streak 3   +1 Lasso";break;
                case 4: Grant(AbilityType.UniversalPathfinding);bill.prize="Streak 4   +1 Flight";break;
                case 5: bill.extra=25;Grant(AbilityType.AddNewStop);bill.prize="Chest   +25 gold & Extra Bay";break;
            }
            if(unlock)bill.prize+=" • Pine Santa unlocked";
            if(d.stageWins%5==0){
                if(Built(2))Grant(AbilityType.RemoveWagons);
                if(Built(3))d.snowShield=true;
            }
        }
        Give(bill.CalculateNetEarnings());
        if(!d.muteVibration && Application.isMobilePlatform) Handheld.Vibrate();
    }
    public static void Double(LevelInvoiceData bill){
        if(bill==null||!bill.paid||bill.doubled)return;
        bill.doubled=true;Give(bill.CalculateNetEarnings());Save();
    }
    public static bool Upgrade(int id){
        if(Data==null||id<0||id>=5||Built(id)||Data.totalStarsEarned<SnowShop.Costs[id])return false;
        Data.totalStarsEarned-=SnowShop.Costs[id];Data.workshop|=1<<id;
        if(id==4)Data.outfits|=1<<4;
        if(JokerSystem.Instance)JokerSystem.Instance.NotifyStarsChanged(Data.totalStarsEarned);
        Save();return true;
    }
    public static bool Equipped(int id)=>Data!=null && (Data.worn&(1<<id))!=0;
    public static bool AddSnowyStamp(){
        var d=Data;
        if(d==null || d.snowyVideoDay>=Today || (d.outfits&2)!=0)return false;
        d.snowyVideoDay=Today;
        d.snowyStamps=Mathf.Clamp(d.snowyStamps+1,1,3);
        if(d.snowyStamps==3)d.outfits|=2;
        Save();
        return true;
    }
    public static bool PineReady => Data!=null && (Data.stageWins>=10 || ResourceManager.Instance && ResourceManager.Instance.MaxOpenedLevel>=10);
    public static readonly int[] StylePrices={0,1200,5500,3800,0};
    public static bool Dress(int id){
        int[] costs=StylePrices;
        if(id<0||id>=costs.Length || Data==null)return false;
        int bit=1<<id;
        if((Data.outfits&bit)==0){
            if(id==4 || (id==0 ? !PineReady : !Spend(costs[id])))return false;
            Data.outfits|=bit;
        }
        bool remove=Equipped(id);
        if(id==0||id==3||id==4)Data.worn&=~25;
        if(!remove)Data.worn|=bit;else Data.worn&=~bit;
        Save();return true;
    }
    public static void GivePack(int id, bool persist = true){
        var d=Data;
        if(d==null||id<0||id>=6||id==0&&d.starterClaimed||id==5&&d.noAds)return;
        Give(SnowShop.Amounts[id]);
        if(id==0)d.starterClaimed=true;
        if(id==0||id==2)for(int i=0;i<(id==0?3:5);i++)Grant((AbilityType)(i%4));
        if(id==3)d.outfits|=4;
        if(id==4)d.outfits|=8;
        if(id==5)d.noAds=true;
        if(persist)Save();
    }
}