using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using static YuleUI;
public static partial class SnowShop
{
    static void WorkshopView(RectTransform c,int stars,int mask,UnityAction<int> buy,UnityAction daily,UnityAction store,UnityAction style){
        Pic(c,"Star",-85,338,65,65);
        Words(c,stars+" stars",43,338,33,209,Gold);
        for(int i=0;i<5;i++){
            int id=i;bool owned=(mask&(1<<id))!=0;
            Row(c,225-i*121,Icons[i],Names[i],Details[i],owned?"Built":Costs[i]+" stars",owned?null:()=>buy(id));
        }
        Button(c,"Rewards","Leaf",-204,-377,198,98,daily,31);
        Button(c,"Style","Ice",0,-377,187,98,style,31);
        Button(c,"Shop","Berry",204,-377,198,98,store,31);
    }
    static void DailyView(RectTransform c,int day,int streak,bool claimed,bool opened,UnityAction claim,UnityAction video){
        Words(c,"Daily gifts",0,331,37,530,Gold);
        for(int i=0;i<7;i++){
            float x=i<4?(i-1.5f)*145:(i-5)*149;
            float y=i<4?196:23;
            var card=Pic(c,i==day&&!claimed?"Leaf":i<day||i==day&&claimed?"Night":"Ice",x,y,140,161);
            Words(card.transform,"DAY "+(i+1),0,51,21,118);
            Pic(card.transform,i==6?"Present":"Coin",0,3,64,64);
            Words(card.transform,i<day||i==day&&claimed?"Done":"+"+DailyGold[i],0,-47,26,115,Gold);
        }
        Button(c,claimed?opened?"Opened":"Video  •  Extra chest":"Claim today's gift","Leaf",0,-138,558,105,claimed?(opened?null:video):claim,33);
        Words(c,"Win streak   "+streak+" / 5",0,-249,33,505,Gold);
        string[] names={"1","2","3","4","+25"};
        for(int i=0;i<5;i++){
            float x=(i-2)*116;
            var gem=Pic(c,i<streak?"Leaf":"Ice",x,-356,112,129);
            Pic(gem.transform,i==4?"Coin":"Star",0,19,70,69);
            Words(gem.transform,names[i],0,-33,22,110);
        }
    }
    static void StoreView(RectTransform c,int balance,UnityAction video){
        Pic(c,"Coin",0,220,120,120);
        Words(c,balance.ToString("N0")+" gold",0,115,44,420,Gold);
        if(video!=null){
            var bonus=Button(c,"     +100 gold","Leaf",0,-25,400,110,video,34);
            HolidayArt.Icon(bonus.transform,8,-128,6,64);
            Words(c,"Watch a daily video or earn gold by playing levels",0,-150,28,560,Sky);
        }else{
            Words(c,"Earn gold by completing levels\nand claiming daily rewards!",0,-45,32,560,Sky);
        }
    }
}