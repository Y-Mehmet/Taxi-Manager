using UnityEngine;
using DG.Tweening;
using static FactoryMesh;

internal static class WinterModels
{
    static readonly Color gold=Hex(0xffbd31), dark=Hex(0x121932), cream=Hex(0xffe8b7),
        red=Hex(0xee172b), snow=Hex(0xfffbf0), brown=Hex(0xb85b24), oak=Hex(0x693419),
        fur=Hex(0xe69049), coal=Hex(0x140f1c),claret=Hex(0x950e28);
    static Mesh frostyHead,frostyBody;
    static Mesh[] outfits=new Mesh[4],gloves=new Mesh[4];
    static Mesh arrow, present, rival, head, darkHead, feet, mitt, trail, torso, darkTorso, lines;
    public static Mesh Sled(bool black,bool aurora=false)
    {
        var m=new FactoryMesh{CoachPaint=true};
        var enamel=black?Hex(0x101729):Paint;
        var trim=black?Hex(0xc5dcff):aurora?Hex(0x46fffe):gold;
        // A rigid coach box, recessed deck and brass runner hardware.
        m.Box(0,.103f,-.164f,.63f,.105f,.534f,dark);
        m.Box(0,.185f,-.164f,.674f,.163f,.578f,enamel,.013f);
        m.Box(0,.264f,-.164f,.685f,.036f,.582f,trim,.006f);
        m.Box(0,.293f,-.164f,.681f,.054f,.578f,enamel,.012f);
        m.Box(0,.325f,-.164f,.611f,.016f,.50f,black?dark:new Color(.69f,.69f,.69f,0));
        m.Box(0,.334f,-.164f,.586f,.014f,.477f,enamel,.005f);
        m.Box(0,.166f,-.459f,.648f,.029f,.021f,trim);
        m.Box(0,.33f,-.448f,.672f,.04f,.035f,trim,.009f);
        foreach(int s in new[]{-1,1}){
            float x=.30f*s;
            m.Tube(trim,.032f,.026f,new Vector3(x,.046f,-.483f),new(x,.046f,.184f),new(x,.052f,.243f),
                new(x,.077f,.304f),new(x,.123f,.331f),new(x,.168f,.318f),new(x,.197f,.279f),new(x,.18f,.242f));
            m.Soft(new(x,.18f,.242f),new(.034f,.037f,.034f),trim,8);
            m.Box(x,.104f,-.33f,.046f,.124f,.056f,trim);
            m.Box(s*.34f,.196f,-.167f,.018f,.019f,.585f,trim,.004f);
            m.Box(s*.314f,.345f,-.163f,.035f,.051f,.567f,trim,.008f);
            m.Box(s*.31f,.355f,-.413f,.073f,.105f,.078f,enamel,.008f);
            m.Soft(new(.31f*s,.42f,-.413f),new(.035f,.034f,.035f),trim);
            m.Box(s*.32f,.196f,-.411f,.05f,.179f,.076f,trim,.008f);
            m.Box(s*.32f,.196f,.065f,.052f,.165f,.058f,trim,.008f);
            m.Tube(trim,.012f,.01f,new Vector3(x,.288f,.09f),new(.241f*s,.25f,.173f),new(.146f*s,.255f,.299f));
            m.Soft(new(.233f*s,.198f,-.46f),new(.052f,.033f,.019f),red,8);
        }
        if(black){
            m.Box(0,.355f,-.173f,.534f,.036f,.40f,Hex(0x0b0c12));
            for(int s=-1;s<=1;s+=2)m.Box(0,.382f,-.173f,.402f,.02f,.077f,red,0,s*45);
        }
        return m.Finish(black?"Rival sled":"Gift sleigh");
    }

    static Mesh Body(bool black,bool winter=false){
        var m=new FactoryMesh();
        Color coat=black?Hex(0x38354a):winter?Hex(0xfff4dd):brown;
        m.Soft(new(0,.202f,.259f),new(.119f,.115f,.174f),coat,12);
        m.Soft(new(0,.254f,.352f),new(.108f,.124f,.095f),cream,12);
        m.Soft(new(0,.286f,.319f),new(.138f,.048f,.131f),black?claret:Hex(0x007c62),12);
        m.Soft(new(0,.266f,.432f),new(.041f,.046f,.04f),gold);
        m.Soft(new(0,.278f,.126f),new(.041f,.04f,.057f),cream,8);

        return m.Finish("Harnessed deer");
    }

    static Mesh Reins(){
        var m=new FactoryMesh();
        foreach(int side in new[]{1,-1}){
            float x=.116f*side;
            m.Tube(gold,.012f,.012f,new Vector3(x,.235f,0),new(x,.211f,.37f),new(x,.218f,.65f),new(x,.25f,1));
            m.Tube(oak,.012f,.012f,new Vector3(x,.21f,0),new(x,.176f,.5f),new(x,.215f,1));
        }
        return m.Finish("Leather reins");
    }

    static Mesh DeerFace(bool black,bool winter=false)
    {
        var m=new FactoryMesh();
        Color coat=black?Hex(0x47465e):brown;
        Color caramel=black?Hex(0x777689):winter?Hex(0xbde6ff):fur;
        Color horn=black?Hex(0xd3e4ff):Hex(0x69341d);
        m.Soft(new(0,.058f,0),new(.161f,.145f,.142f),coat,16);
        m.Soft(new(0,.071f,.051f),new(.156f,.125f,.111f),caramel,14);
        m.Soft(new(0,.033f,.126f),new(.112f,.082f,.074f),cream,12);
        m.Soft(new(0,.064f,.195f),new(.061f,.052f,.046f),red,14);
        m.Soft(new(-.015f,.091f,.224f),new(.018f,.013f,.012f),snow,8);
        for(int s=-1;s<=1;s+=2){
            m.Soft(new(s*.089f,.105f,.129f),new(.043f,.047f,.031f),cream,10);
            m.Soft(new(s*.09f,.109f,.147f),new(.031f,.039f,.021f),coal,12);
            m.Soft(new(s*.089f-.008f,.129f,.164f),new(.011f,.012f,.007f),snow,8);
            m.Soft(new(s*.159f,.103f,-.005f),new(.077f,.046f,.041f),coat,10,s*25);
            m.Soft(new(s*.17f,.116f,.018f),new(.047f,.024f,.026f),Hex(0xf9a284),8,s*25);
            m.Soft(new(s*.115f,.064f,.125f),new(.029f,.015f,.013f),Hex(0xf5795f),8);
            m.Tube(horn,.025f,.011f,new Vector3(s*.088f,.148f,-.052f),new(s*.127f,.203f,-.09f),
                new(s*.209f,.229f,-.114f),new(s*.263f,.274f,-.11f),new(s*.285f,.348f,-.074f));
            m.Tube(horn,.021f,.01f,new Vector3(s*.148f,.21f,-.095f),new(s*.142f,.276f,-.123f),new(s*.154f,.331f,-.067f));
            m.Tube(horn,.02f,.01f,new Vector3(s*.217f,.243f,-.125f),new(s*.21f,.29f,-.148f),new(s*.201f,.342f,-.076f));
            m.Soft(new(s*.092f,.159f,-.042f),new(.036f,.027f,.036f),gold,8);
        }
        return m.Finish("Reindeer head");
    }

    static Mesh Legs(){
        var m=new FactoryMesh();
        foreach(int s in new[]{-1,1}){
            m.Tube(oak,.036f,.024f,new Vector3(.07f*s,0,.076f*s),new(.075f*s,-.071f,.076f*s+.017f),new(.08f*s,-.127f,.082f*s));
            m.Soft(new(.08f*s,-.141f,.082f*s+.012f),new(.035f,.033f,.049f),coal,8);
        }
        return m.Finish("Diagonal hooves");
    }

    static void HatStar(FactoryMesh m,Vector3 center,float size){
        m.Soft(center,Vector3.one*(size*.52f),gold,10);
        for(int k=0;k<5;k++){
            float a=k*Mathf.PI*.4f;
            m.Tube(gold,size*.34f,.004f,center,center+new Vector3(0,Mathf.Cos(a),Mathf.Sin(a))*size);
        }
    }
    static Mesh Santa(Color red,int style)
    {
        var m=new FactoryMesh();
        var skin=Hex(0xffb082);
        m.Soft(new(0,.139f,0),new(.182f,.177f,.166f),red,16);
        m.Soft(new(.012f,.106f,0),new(.188f,.046f,.168f),coal,14);
        m.Box(.202f,.107f,0,.021f,.066f,.083f,gold,.008f);
        m.Box(.214f,.107f,0,.012f,.033f,.045f,coal);
        m.Soft(new(0,.345f,0),new(.176f,.176f,.171f),skin,16);
        m.Soft(new(.107f,.256f,0),new(.122f,.12f,.168f),snow,16);
        for(int k=-3;k<=3;k++){
            float f=Mathf.Abs(k)/3f;
            m.Soft(new(.178f-.061f*f,.198f+.096f*f,k*.047f),new(.056f,.066f,.053f),snow,10);
        }
        m.Soft(new(.184f,.27f,0),new(.046f,.04f,.06f),claret);
        foreach(int s in new[]{-1,1}){
            m.Soft(new(.115f,.336f,s*.103f),new(.053f,.05f,.049f),Hex(0xff766b),12);
            m.Soft(new(.159f,.365f,s*.063f),new(.022f,.029f,.023f),dark,12);
            m.Soft(new(.175f,.378f,s*.06f),new(.008f,.009f,.008f),snow,8);
            m.Soft(new(.153f,.403f,s*.066f),new(.023f,.015f,.045f),snow,10);
            m.Soft(new(.194f,.302f,s*.06f),new(.047f,.04f,.073f),snow,14,-10);
            m.Soft(new(.12f,.035f,s*.114f),new(.105f,.061f,.068f),dark);
            m.Soft(new(0,.37f,s*.164f),new(.05f,.074f,.05f),snow,10);
        }
        m.Soft(new(.209f,.333f,0),new(.048f,.043f,.052f),Hex(0xff9276),12);
        if(style==0){
            m.Soft(new(0,.493f,0),new(.177f,.129f,.178f),red,16);
            m.Tube(red,.107f,.027f,new Vector3(-.056f,.548f,0),new(-.088f,.601f,.081f),new(-.11f,.611f,.161f),new(-.124f,.549f,.257f));
            m.Soft(new(-.123f,.517f,.26f),new(.071f,.071f,.071f),snow,12);
        }else if(style==1){
            // Stacked pine boughs, cranberry ornaments and a golden tree topper.
            for(int i=0;i<3;i++){
                float radius=.217f-i*.046f, y=.49f+i*.079f;
                m.Tube(i==1?Hex(0x03905a):Hex(0x0db779),radius,.026f,new Vector3(0,y,0),new(0,y+.156f,0));
                for(int k=0;k<10;k++){
                    float a=k*.628319f+i*.32f;
                    var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    m.Soft(Vector3.up*y+dir*(radius-.041f),new(.062f,.032f,.063f),Hex(0x087548),8);
                    if(k%2==0)m.Soft(Vector3.up*(y+.012f)+dir*radius,Vector3.one*.029f,k%4==0?Hex(0xff2845):gold,9);
                }
            }
            HatStar(m,new(0,.823f,0),.093f);
        }else if(style==2){
            m.Tube(Hex(0x182171),.203f,.025f,new Vector3(0,.472f,0),new(-.02f,.607f,.02f),new(-.04f,.736f,.104f),new(-.021f,.745f,.254f));
            m.Soft(new(0,.494f,0),new(.212f,.04f,.21f),gold,16);
            HatStar(m,new(.149f,.588f,.038f),.062f);
            HatStar(m,new(.099f,.663f,.088f),.032f);
            for(int k=0;k<10;k++){
                float a=k*.47f-.53f;
                m.Soft(new(-.02f,.677f+.081f*Mathf.Cos(a),.259f-.076f*Mathf.Sin(a)),Vector3.one*(.009f+.035f*Mathf.Sin(k*.349f)),gold,9);
            }
        }else{
            m.Soft(new(0,.553f,0),new(.19f,.149f,.19f),red,18);
            m.Soft(new(0,.514f,0),new(.225f,.055f,.225f),gold,20);
            for(int i=0;i<8;i++){
                float a=i*.785398f;
                Vector3 d=new(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 tip=Vector3.up*(i%2==0?.733f:.666f)+d*.216f;
                m.Tube(gold,.068f,.014f,Vector3.up*.525f+d*.17f,tip);
                m.Soft(tip,Vector3.one*.032f,cream,10);
                m.Gem(.22f*d.x,.542f,.22f*d.z,.035f,.047f,.035f,i%2==0?Hex(0x14f6fc):Hex(0xff2465));
            }
        }
        m.Soft(new(0,.445f,0),new(.206f,.059f,.199f),snow,18);
        m.Tube(red,.071f,.049f,new Vector3(.005f,.196f,.134f),new(.053f,.146f,.205f),new(.173f,.198f,.21f));
        m.Soft(new(.16f,.195f,.208f),new(.04f,.063f,.061f),snow);
        m.Soft(new(.207f,.209f,.209f),new(.064f,.054f,.058f),Hex(0x095448));
        return m.Finish("Noel Baba");
    }

    static Mesh Mitten(Color red){
        var m=new FactoryMesh();
        m.Tube(red,.074f,.053f,Vector3.zero,new(.017f,.088f,-.06f),new(.042f,.191f,-.078f));
        m.Soft(new(.044f,.188f,-.079f),new(.068f,.034f,.07f),snow,12);
        m.Soft(new(.045f,.25f,-.081f),new(.057f,.074f,.058f),Hex(0x066958),12);
        m.Soft(new(.075f,.242f,-.032f),new(.029f,.042f,.026f),Hex(0x066958));
        return m.Finish("Wave");
    }

    static Mesh MiniGift()
    {
        var m=new FactoryMesh();
        m.Box(0,0,0,.20f,.182f,.20f,Paint,.01f);
        m.Box(0,0,0,.04f,.19f,.207f,cream);
        m.Box(0,0,0,.207f,.196f,.04f,gold);
        return m.Finish("Loaded gift");
    }

    static void Harness(Transform sled,bool black)
    {
        if(!head)head=DeerFace(false);
        if(black && !darkHead)darkHead=DeerFace(true);
        if(!feet)feet=Legs();
        var mat=FactoryArt.FinishMaterial();
        if(!torso)torso=Body(false);
        if(black && !darkTorso)darkTorso=Body(true);
        bool frosty=!black && NorthPole.Equipped(1);
        if(frosty && !frostyHead)frostyHead=DeerFace(false,true);
        if(frosty && !frostyBody)frostyBody=Body(false,true);
        var animal=FactoryArt.Place(sled,black?darkTorso:frosty?frostyBody:torso,mat).transform;
        var face=FactoryArt.Place(animal,black?darkHead:frosty?frostyHead:head,mat).transform;
        face.localPosition=new Vector3(0,.319f,.324f);
        var a=FactoryArt.Place(animal,feet,mat).transform;
        var b=FactoryArt.Place(animal,feet,mat).transform;
        a.localPosition=b.localPosition=new Vector3(0,.179f,.261f);
        b.localRotation=Quaternion.Euler(0,180,0);
        sled.gameObject.AddComponent<ReindeerStride>().Bind(face,a,b);
    }

    static Mesh StarWake()
    {
        var m=new FactoryMesh();
        for(int i=0;i<15;i++){
            float f=i/15f;
            m.Spark(.12f*Mathf.Sin(i*3.72f),.42f-.17f*f+.17f*Mathf.Cos(i*2.54f),
                   -.59f-f*1.34f,(.082f-.046f*f)*(i%3==0?1:.62f),i%2==0?snow:gold);
        }
        return m.Finish("Star wake");
    }
    static Mesh inkArrow;
    internal static void ArrowContrast(Transform sled,HyperCasualColor color)
    {
        var sign=sled.Find("Direction");
        if(!sign)return;
        if(!inkArrow){
            var m=new FactoryMesh();
            m.Arrow(.35f,-.188f,snow);m.Arrow(.364f,-.17f,dark);
            inkArrow=m.Finish("Direction");
        }
        sign.GetComponent<MeshFilter>().sharedMesh=color==HyperCasualColor.White?inkArrow:arrow;
    }

    public static void Equip(Transform sled)
    {
        if(!arrow){
            var m=new FactoryMesh();
            m.Arrow(.35f,-.188f,dark);m.Arrow(.364f,-.17f,snow);
            arrow=m.Finish("Direction");
        }
        FactoryArt.Place(sled,arrow,FactoryArt.FinishMaterial());
        Harness(sled,false);
    }

    public static void Load(PassengerGroup group, Sequence pickup)
    {
        var sled=group.modelTransform?group.modelTransform.Find("Gift sleigh"):null;
        if(!sled)return;
        int slot=group.AvailableSlots-1;
        pickup.InsertCallback(.405f,()=>{
            if(!sled)return;
            var sign=sled.Find("Direction");
            if(sign)sign.gameObject.SetActive(false);
            var t=Gift(sled,group.groupColor);
            t.localPosition=new Vector3(slot%2==0?-.149f:.149f,.441f,-.31f+.228f*(slot/2));
            t.localScale=Vector3.zero;
            t.DOScale(1,.09f).SetEase(Ease.OutBack).SetLink(t.gameObject);
        });
    }

    static Transform Gift(Transform carrier,HyperCasualColor color)
    {
        if(!present)present=MiniGift();
        return FactoryArt.Place(carrier,present,FactoryArt.Livery(color)).transform;
    }

    public static void TakeOff(PassengerGroup group,Sequence departure)
    {
        var sled=group.modelTransform?group.modelTransform.Find("Gift sleigh"):null;
        if(!sled)return;
        int style=NorthPole.Equipped(0)?1:NorthPole.Equipped(3)?2:NorthPole.Equipped(4)?3:0;
        Color coat=style==1?Hex(0x069452):style==2?Hex(0x3863ec):style==3?Hex(0x971bdd):red;
        if(!outfits[style])outfits[style]=Santa(coat,style);
        var santa=outfits[style];
        var driver=FactoryArt.Place(sled,santa,FactoryArt.FinishMaterial()).transform;
        SleighSparkles.Track(sled.parent,driver);
        driver.localRotation=Quaternion.Euler(0,-15,29);
        driver.localPosition=new Vector3(0,.34f,-.038f);
        driver.localScale=Vector3.zero;
        if(!gloves[style])gloves[style]=Mitten(coat);
        var mitt=gloves[style];
        var arm=FactoryArt.Place(driver,mitt,FactoryArt.FinishMaterial()).transform;
        arm.localPosition=new Vector3(.012f,.195f,-.149f);
        arm.localRotation=Quaternion.Euler(-47,0,0);
        if(!trail)trail=StarWake();
        var wake=FactoryArt.Place(sled,trail,FactoryArt.FinishMaterial()).transform;
        wake.localScale=Vector3.zero;
        if(!lines)lines=Reins();
        var straps=FactoryArt.Place(sled,lines,FactoryArt.FinishMaterial()).transform;
        straps.localPosition=new Vector3(0,0,.305f);
        straps.localScale=new Vector3(1,1,.001f);
        var deer=sled.Find("Harnessed deer");
        departure.Insert(.26f,deer.DOLocalMoveZ(.46f,.59f).SetEase(Ease.InOutSine));
        departure.Insert(.26f,straps.DOScaleZ(.46f,.59f).SetEase(Ease.InOutSine));
        departure.Insert(.21f,driver.DOScale(1.25f,.315f).SetEase(Ease.OutBack,1.05f));
        departure.Insert(.38f,arm.DOLocalRotate(new(-11,0,0),.25f).SetEase(Ease.OutSine));
        departure.Insert(.63f,arm.DOLocalRotate(new(-49,0,0),.21f).SetLoops(6,LoopType.Yoyo).SetEase(Ease.InOutSine));
        departure.InsertCallback(.46f,()=>{if(sled)sled.GetComponent<ReindeerStride>().Lift();});
        departure.Insert(.40f,sled.DOLocalMoveY(-.035f,.10f).SetEase(Ease.InQuad));
        departure.Insert(.50f,sled.DOLocalRotate(new(-15,0,0),.42f).SetEase(Ease.OutSine));
        departure.Insert(.92f,sled.DOLocalRotate(new(-3,0,0),.76f).SetEase(Ease.InOutSine));
        departure.Insert(.56f,wake.DOScale(1,.49f).SetEase(Ease.OutSine));
        // The passenger still follows its original route and owns the departure timer.
        // Guide only the render hierarchy to the roof, then let the rider jump free.
        Vector3 origin=default, leap=default, riderScale=default;
        var rim=FactoryArt.Chimney;
        var landing=rim+new Vector3(-1.23f,.12f,-.22f);
        departure.InsertCallback(.5f,()=>origin=sled.position);
        departure.Insert(.5f,DOVirtual.Float(0,1,1.8f,u=>{
            float t=Mathf.SmoothStep(0,1,u/.64f);
            sled.position=Vector3.Lerp(origin,landing,t)+Vector3.up*(.34f*4*t*(1-t));
        }).SetEase(Ease.Linear));
        departure.InsertCallback(1.62f,()=>{
            leap=driver.position;
            driver.SetParent(group.transform,true);
            riderScale=driver.localScale;
            var parcel=sled.Find("Loaded gift");
            if(parcel){
                parcel.SetParent(driver,true);
                parcel.localPosition=new Vector3(.246f,.22f,.242f);
                parcel.localRotation=Quaternion.Euler(0,12,0);
                parcel.localScale=Vector3.one*.86f;
            }
        });
        departure.Insert(1.62f,DOVirtual.Float(0,1,.64f,t=>{
            var end=rim-Vector3.up*.36f;
            driver.position=Vector3.Lerp(leap,end,Mathf.SmoothStep(0,1,t*1.26f))
                +Vector3.up*(.78f*4*t*(1-t));
            driver.localScale=riderScale*(1-.57f*Mathf.SmoothStep(0,1,(t-.26f)/.5f)-.43f*Mathf.SmoothStep(0,1,(t-.88f)/.12f));
        }).SetEase(Ease.Linear));
        var weather=Object.FindFirstObjectByType<WinterWeather>();
        if(weather)departure.InsertCallback(2.065f,()=>{if(weather)weather.Celebrate();});
        departure.Insert(1.74f,sled.DOScale(0,.49f).SetEase(Ease.InQuad));
        departure.Insert(1.05f,wake.DOScale(.83f,.19f).SetLoops(6,LoopType.Yoyo).SetEase(Ease.InOutSine));
    }

    public static void Rival(GameObject vehicle)
    {
        if(vehicle.scene.name!="AllLevel" || !FactoryArt.FinishMaterial())return;
        foreach(var r in vehicle.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        if(!rival)rival=Sled(true);
        var sled=FactoryArt.Place(vehicle.transform,rival,FactoryArt.FinishMaterial()).transform;
        var scale=sled.lossyScale;
        sled.localScale=new Vector3(.95f/scale.x,.94f/scale.y,.96f/scale.z);
        sled.rotation=Quaternion.identity;
        Harness(sled,true);
        FactoryContact.Add(sled,new Vector3(.02f,.016f,0),1.25f,1.5f);
    }
}
