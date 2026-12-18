using UnityEngine;
using System.Collections.Generic;
using static FactoryMesh;

// No rigidbodies or colliders: input and all motion stay on the original objects.
public static class FactoryArt
{
    static readonly Color Steel=Hex(0x536984), Ink=Hex(0x182638), Silver=Hex(0xb0c4da),
        Amber=Hex(0xffae18), White=Hex(0xfffdfa), Glass=Hex(0x173457);
    static Mesh sleigh;
    internal static MetroCheckpointPath Belt {get; private set;}
    static readonly Dictionary<HyperCasualColor,Material> fleet=new();
    static Material enamel;
    internal static Material FinishMaterial()
    {
        if(!enamel){
            var s=Resources.Load<Shader>("FactoryEnamel");
            if(s && s.isSupported) enamel=new Material(s){name="Factory enamel",enableInstancing=false};
        }
        return enamel;
    }
    internal static Material Livery(HyperCasualColor color)
    {
        if(fleet.TryGetValue(color,out var m) && m) return m;
        if (!FinishMaterial()) return null;
        var source=Resources.Load<Material>("Materials/"+color);
        Color paint=source && source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : color.ToColor();
        m=new Material(FinishMaterial()){name="Cargo "+color};
        switch(color){
            case HyperCasualColor.Green: paint=Hex(0x27d873);break;
            case HyperCasualColor.Yellow: paint=Hex(0xffc016);break;
            case HyperCasualColor.Blue: paint=Hex(0x1679ff);break;
            case HyperCasualColor.Red: paint=Hex(0xff313e);break;
        }
        m.SetColor("_Paint",paint);
        fleet[color]=m;
        return m;
    }

    internal static MeshRenderer Place(Transform parent,Mesh mesh,Material mat)
    {
        var t=new GameObject(mesh.name).transform;
        t.SetParent(parent,false); t.gameObject.layer=parent.gameObject.layer;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=mat;
        return r;
    }

    public static void Sleigh(PassengerGroup group)
    {
        Transform model=group.modelTransform;
        if(!model || group.gameObject.scene.name!="AllLevel" || !FinishMaterial() || model.Find("Gift sleigh"))return;
        if(!sleigh) sleigh=WinterModels.Sled(false);
        foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
            if(r.name.StartsWith("Car_Flasher")){
                var p=r.name.EndsWith("(1)") ? Vector3.left : Vector3.right;
                r.transform.localPosition=new Vector3(p.x*.18f,.54f,-.29f);
            }
            else if(r is MeshRenderer || r is SpriteRenderer)r.enabled=false;
        }
        var visual=Place(model,sleigh,Livery(group.groupColor));
        visual.transform.localScale=new Vector3(1.145f,1.065f,1.008f);
        WinterModels.Equip(visual.transform);
        WinterModels.ArrowContrast(visual.transform,group.groupColor);
        FactoryContact.Add(visual.transform,new Vector3(.04f,.017f,-.045f),1.31f,1.57f);
    }

    public static void Repaint(PassengerGroup group)
    {
        var visual=group.modelTransform ? group.modelTransform.Find("Gift sleigh") : null;
        if(!visual)return;
        visual.GetComponent<MeshRenderer>().sharedMaterial=Livery(group.groupColor);
        WinterModels.ArrowContrast(visual,group.groupColor);
    }

    // The gameplay grid and the checkpoint path own their coordinates.
    public static void Build(LevelSpawner level)
    {
        if(level.gameObject.scene.name!="AllLevel" || !FinishMaterial() || level.transform.Find("Factory floor"))return;
        var grid=level.levelToSpawn.gridData;
        level.gameObject.AddComponent<WinterFraming>();
        level.gridManager.gridVisualizer.hasFactoryFloor=true;
        var m=new FactoryMesh();
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(r.gameObject.scene!=level.gameObject.scene) continue;
            if(r.name=="StopSquareImage" || (r.name.StartsWith("Square") && r.transform.parent && (r.transform.parent.name=="stopstation" || r.transform.parent.name.StartsWith("Square"))) || r.name=="Outer Plane" || r.transform.root.name=="Simple Hole" ||
                (r.transform.parent && (r.transform.parent.name=="Simple Hole" ||
                r.transform.parent.name.StartsWith("Blocker "))))r.enabled=false;
        }
        foreach(var r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(r.gameObject.scene==level.gameObject.scene && ((r.transform.parent && r.transform.parent.name=="Road") || r.name=="StopSquareImage" || (r.name.StartsWith("Square") && r.transform.parent && (r.transform.parent.name=="stopstation" || r.transform.parent.name.StartsWith("Square"))))) r.enabled=false;
        m.Box(0,-.30f,0,28,.30f,32,Hex(0x354559));
        m.Box(0,-.13f,-3,7.34f,.11f,11.35f,Steel,.03f);
        for(int y=0;y<grid.height;y++)
        for(int x=0;x<grid.width;x++){
            var p=grid.worldOffset+new Vector3(x,0,y)*grid.cellSize;
            bool outer=x==0 || x==grid.width-1 || y==0 || y==grid.height-1;
            m.Tile(p,grid.cellSize,outer?Hex(0x99abc5):Hex(0xc2cde0));
        }
        // The road shares the factory projection so it cannot cover the bay markers.
        m.Box(0,.012f,2.025f,8.12f,.045f,1.04f,Hex(0x45556c));
        for(int i=-3;i<=3;i++)
            m.Box(i*1.12f,.042f,2.04f,.63f,.009f,.036f,Silver);
        Belt=Object.FindFirstObjectByType<MetroCheckpointPath>();
        // A single row of gifts runs between long polished guide rails.
        m.Box(0,-.042f,6.15f,7.32f,.19f,3.27f,Ink,.025f);
        for(int j=-14;j<=14;j++)
            m.Box(j*.249f,.072f,5.96f,.239f,.036f,2.03f,Hex(0x23344d),.006f);
        foreach(float z in new[]{4.83f,7.09f}){
            m.Box(0,.097f,z,7.26f,.129f,.154f,Steel,.019f);
            m.Box(0,.165f,z+.018f,7.18f,.015f,.051f,Silver);
            for(int j=-4;j<=4;j++)m.Disc(new(j*.85f,.178f,z),.03f,.012f,Ink);
        }
        for(int j=-2;j<=2;j++){
            foreach(int dir in new[]{-1,1})
                m.Box(j*1.21f,.076f,7.4f+dir*.074f,.217f,.027f,.061f,White,0,-dir*39);
        }
        m.Box(0,-.075f,3.55f,7.44f,.146f,2.28f,Hex(0x465972),.026f);
        foreach(var dock in Object.FindObjectsByType<Stop>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(dock.gameObject.scene!=level.gameObject.scene) continue;
            var p=dock.transform.position;
            var marker=Place(level.transform,WinterBay.Panel(0),enamel).transform;
            marker.SetPositionAndRotation(new Vector3(p.x,.057f,p.z+.052f),Quaternion.identity);
            var scale=marker.lossyScale;
            marker.localScale=new Vector3(1.046f/scale.x,1/scale.y,1.56f/scale.z);
            marker.gameObject.AddComponent<WinterBay>().Bind(dock);
            m.Box(p.x,.074f,p.z-.992f,1.26f,.118f,.147f,Ink,.022f);
            for(int j=-2;j<=2;j++)
                m.Box(p.x+j*.229f,.138f,p.z-.992f,.112f,.019f,.133f,j%2==0?White:Hex(0xe32740),.005f,29);
        }
        if(level.levelToSpawn.underpasses?.Count>0)level.gameObject.AddComponent<WinterPortals>();
        bool lower=level.levelToSpawn.conveyorPassengers?.Count>0;
        if(lower){
            // Deck sits below the moving groups and never intercepts taps.
            m.Box(0,-.098f,-9.10f,12,.15f,1.32f,Ink);
            level.gameObject.AddComponent<WinterTrack>();
            foreach(int side in new[]{-1,1}){
                float z=-9.10f+side*.61f;
                m.Box(0,.007f,z,12,.069f,.133f,Ink,.014f);
                m.Box(0,.046f,z+side*.058f,12,.018f,.031f,Silver);
                m.Box(0,.046f,z-side*.055f,12,.021f,.026f,Hex(0x64eaff));
                for(int i=-8;i<=8;i++){
                    float x=i*.59f;
                    m.Box(x,.054f,z,.547f,.039f,.078f,Hex(0xbc193b),.012f);
                    for(int j=-1;j<=1;j++)
                        m.Box(x+j*.156f,.075f,z,.076f,.011f,.078f,White,.003f,26);
                    if(i%2!=0)continue;
                    m.Box(x+.295f,.069f,z,.158f,.083f,.162f,Steel,.025f);
                    m.Disc(new(x+.295f,.114f,z),.058f,.025f,Amber);
                    m.Disc(new(x+.295f,.13f,z),.04f,.013f,Hex(0xfff5c2));
                }
            }
        }
        m.Box(0,-.062f,-10.75f,12,.11f,2.3f,Steel,.03f);
        for(int i=-6;i<=6;i++){
            m.Box(i*.79f,.018f,-10.24f,.769f,.12f,.83f,Ink,.023f);
            for(int j=-2;j<=2;j++)m.Box(i*.79f+j*.123f,.087f,-10.24f,.072f,.05f,.66f,Steel,.013f);
        }
        m.Box(0,.05f,-10.82f,11,.14f,.13f,Silver,.022f);
        m.Box(0,.01f,8.12f,10,.078f,.117f,Silver,.02f);
        foreach(int s in new[]{-1,1}){
            float x=3.69f*s;
            for(int k=0;k<9;k++){
                m.Box(x,.285f,4.19f+k*.45f,.092f,.039f,.075f,Ink,.009f);
                m.Box(x,.31f,4.19f+k*.45f,.057f,.018f,.046f,Silver);
            }
            m.Box(x,.09f,6,.24f,.34f,4.2f,Steel,.04f);
            m.Box(x,.268f,6,.15f,.023f,4.1f,Silver);
            m.Box(x,.06f,-3.48f,.12f,.18f,10.00f,Silver,.018f);
            for(int i=0;i<11;i++){
                float z=i-8;
                m.Box(s*4.44f,-.043f,z,1.34f,.2f,.984f,Steel,.035f);
                m.Box(s*3.94f,.08f,z,.117f,.072f,.134f,Ink);
                m.Box(s*3.94f,.127f,z,.068f,.024f,.076f,Silver);
            }
            for(int i=0;i<3;i++){
                float z=-6.9f+i*3.55f;
                CandyRail(m,s*4.19f,z);
            }
            for(int i=0;i<5;i++){
                m.Box(s*4.29f,.031f,4.39f+i*.791f,.94f,.15f,.78f,Steel,.043f);
                m.Box(s*4.29f,.13f,4.39f+i*.791f,.51f,.092f,.121f,i%2==0?White:Hex(0xd62a40),.014f,30*s);
            }
            if(!lower)Hazard(m,2.87f*s,-8.63f);
        }
        // Stacked cartons, strapped pallets and the delivery cottage outside the playable area.
        for(int i=0;i<3;i++){
            float x=i==1?4.74f:-4.76f,z=i==0?2.87f:i==1?-4.95f:-6.8f;
            m.Box(x,.066f,z,1.02f,.131f,1.38f,Amber);
            for(int j=0;j<2;j++){
                m.Box(x,.366f,z+j*.594f-.30f,.80f,.49f,.562f,Hex(0xc58a54),.015f);
                m.Box(x,.617f,z+j*.594f-.30f,.136f,.015f,.555f,Hex(0xffd694));
            }
        }
        var air=new GameObject("Christmas snowfall");
        air.layer=level.gameObject.layer;
        air.transform.SetParent(level.transform,false);
        air.AddComponent<WinterWeather>();
        Cottage(m);
        Trim(m,lower);
        var floor=Place(level.transform,m.Finish("Factory floor"),enamel);
        floor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        // Keep the light scoped to the generated level, including retries.
        var key=new GameObject("Factory skylight").AddComponent<Light>();
        key.transform.SetParent(floor.transform,false);
        key.transform.rotation=Quaternion.LookRotation(new Vector3(.46f,-1,-.32f));
        key.type=LightType.Directional;
        key.color=new Color(1,.953f,.87f);
        key.intensity=1.25f;
        key.shadows=LightShadows.Soft;
        key.shadowBias=.45f;
        key.shadowNormalBias=.28f;
        floor.gameObject.AddComponent<FactoryFloorLifetime>();
        level.gameObject.AddComponent<FactoryHud>();
    }

    static void Trim(FactoryMesh m,bool lower)
    {
        Color pine=Hex(0x11553f),leaf=Hex(0x23815b),red=Hex(0xd82628);
        foreach(int side in new[]{-1,1}){
            // Ribbed belt housings, recessed fasteners and illuminated work lamps.
            for(int i=0;i<5;i++){
                float z=4.39f+.791f*i;
                foreach(int s in new[]{-1,1}){
                    m.Box(side*4.02f,.138f,z+.27f*s,.058f,.038f,.06f,Silver,.01f);
                    m.Box(side*4.58f,.138f,z+.27f*s,.058f,.038f,.06f,Silver,.01f);
                }
            }
            // Two short evergreen swags on the side rails, away from input.
            for(int k=0;k<2;k++){
                float z0=k==0?-7.8f:-2.0f;
                for(int i=0;i<13;i++){
                    float t=i/12f;
                    float x=side*(3.855f+.044f*Mathf.Sin(t*Mathf.PI));
                    float z=z0+t*1.85f;
                    m.Box(x,.55f,z,.17f,.117f,.235f,pine,.021f);
                    foreach(int sign in new[]{1,-1})
                        m.Box(x+sign*.087f,.621f,z,.083f,.052f,.239f,i%2==0?leaf:pine,.018f,sign*41);
                    if(i%2==0){
                        m.Disc(new Vector3(x,.68f,z),.068f,.07f,i%4==0?red:Hex(0xffc644));
                        m.Disc(new Vector3(x-.013f,.722f,z+.013f),.022f,.016f,White);
                    }
                }
            }
            if(lower)continue;
            // Exposed rollers and service panels at the lower edge.
            for(int k=0;k<3;k++){
                float x=side*(.48f+k*1.10f);
                m.Box(x,.003f,-9.06f,1.06f,.064f,.514f,Ink,.017f);
                for(int i=-3;i<=3;i++)
                    m.Box(x+.122f*i,.05f,-9.06f,.078f,.045f,.328f,Steel,.019f);
            }
        }
    }

    static void CandyRail(FactoryMesh m,float x,float z)
    {
        var ruby=Hex(0xe41b3c);
        for(int j=-6;j<=6;j++)
            m.Box(x,.28f,z+j*.17f,.123f,.128f,.172f,j%2==0?ruby:White,.009f);
        foreach(int s in new[]{-1,1}){
            m.Disc(new(x,.18f,z+s*1.06f),.116f,.32f,Ink);
            m.Soft(new(x,.35f,z+s*1.06f),new(.12f,.08f,.12f),White,8);
        }
        // Layered fir sprigs and a red bow on each snow-covered post.
        m.Disc(new(x,.36f,z),.22f,.14f,Hex(0x095847));
        for(int i=0;i<10;i++){
            float a=i*Mathf.PI*.2f;
            m.Soft(new(x+.153f*Mathf.Cos(a),.46f,z+.153f*Mathf.Sin(a)),new(.09f,.087f,.091f),
                Hex(i%2==0?0x087750:0x18ae6d),8);
        }
        foreach(int s in new[]{-1,1})
            m.Soft(new(x+s*.091f,.54f,z-.13f),new(.096f,.064f,.098f),ruby,8);
        m.Soft(new(x,.584f,z-.13f),Vector3.one*.065f,Amber,8);
    }

    internal static readonly Vector3 Chimney=new(3.89f,1.46f,3.12f);
    static void Cottage(FactoryMesh m)
    {
        const float x=3.96f,z=3.09f;
        var berry=Hex(0xca183b);var ice=Hex(0xd4e8ff);
        var cedar=Hex(0x803345);var light=Hex(0xffe097);
        m.Box(x,.12f,z,1.27f,.22f,1.32f,ice,.07f);
        m.Box(x,.49f,z,1.07f,.68f,1.09f,Hex(0x168579),.02f);
        m.Box(x,.41f,z-.561f,.27f,.48f,.065f,cedar,.02f);
        m.Soft(new(x+.073f,.42f,z-.607f),Vector3.one*.033f,Amber);
        m.Box(x,.19f,z-.66f,.45f,.092f,.174f,White,.019f);
        for(int j=0;j<5;j++)m.Box(x,.85f+j*.071f,z,1.02f-j*.18f,.073f,1.075f,cedar);
        foreach(int s in new[]{-1,1}){
            float wx=x+s*.335f;
            m.Box(wx,.51f,z-.558f,.257f,.29f,.05f,Ink);
            m.Box(wx,.51f,z-.589f,.201f,.222f,.018f,light);
            m.Box(wx,.51f,z-.602f,.022f,.232f,.012f,cedar);
            m.Box(wx,.51f,z-.602f,.204f,.023f,.012f,cedar);
            m.Box(wx,.352f,z-.593f,.30f,.055f,.109f,White,.012f);
            // Ridge runs front to back. Rotate the local roof slope around Y.
            m.Box(x+s*.303f,.976f,z,1.33f,.102f,.785f,berry,.022f,90,s*32);
            m.Box(x+s*.303f,1.037f,z+.029f,1.24f,.066f,.74f,White,.027f,90,s*32);
            for(int i=0;i<6;i++)m.Soft(new(x+s*.61f,.841f,z-.49f+.192f*i),new(.072f,.063f,.121f),ice,8);
        }
        m.Soft(new(x,.921f,z-.567f),new(.096f,.096f,.038f),light);
        for(int i=-4;i<=4;i++){
            float y=1.149f-.081f*Mathf.Abs(i);
            m.Soft(new(x+i*.13f,y,z-.677f),Vector3.one*.037f,
                i%2==0?Hex(0xffbf32):Hex(0x2ec47d),8);
        }
        var c=Chimney;
        m.Box(c.x,1.249f,c.z,.31f,.33f,.34f,berry,.013f);
        m.Box(c.x,1.403f,c.z,.407f,.093f,.407f,cedar,.016f);
        m.Box(c.x,1.451f,c.z,.29f,.012f,.29f,Ink);
        foreach(int s in new[]{-1,1}){
            m.Box(c.x+s*.179f,c.y,c.z,.075f,.067f,.414f,White,.021f);
            m.Box(c.x,c.y,c.z+s*.179f,.30f,.067f,.076f,White,.016f);
        }
    }
    static void Hazard(FactoryMesh m,float x,float z)
    {
        m.Box(x,.084f,z,1.28f,.161f,.153f,Ink,.021f);
        for(int i=-2;i<=2;i++)m.Box(x+.245f*i,.168f,z,.125f,.015f,.164f,z>0?(i%2==0?White:Hex(0xf12940)):Amber,0,32);
    }
}
