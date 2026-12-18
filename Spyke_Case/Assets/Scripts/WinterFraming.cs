using UnityEngine;
using DG.Tweening;
using static FactoryMesh;

public sealed class WinterFraming : MonoBehaviour
{
    Camera view;
    public RectTransform Counter { private get; set; }
    static readonly int Layout=Shader.PropertyToID("_WinterLayout");
    int width,height;
    bool lowerBelt;
    float span,lowest,elapsed,originalSize;
    Vector3 originalPosition;
    Quaternion originalRotation;
    const float Join=1.68f;

    void Start()
    {
        view=Camera.main;
        if(!view || !view.orthographic){enabled=false;return;}
        originalPosition=view.transform.position;
        originalRotation=view.transform.rotation;
        originalSize=view.orthographicSize;

        // The same underlying grid is used for both sparse and full levels.
        var level=GetComponent<LevelSpawner>().levelToSpawn;
        var grid=level.gridData;
        float extent=0;
        lowest=0;
        void Include(Vector2Int cell){
            var p=grid.worldOffset+new Vector3(cell.x,0,cell.y)*grid.cellSize;
            extent=Mathf.Max(extent,Mathf.Abs(p.x)+.56f*grid.cellSize);
            lowest=Mathf.Min(lowest,p.z-.72f*grid.cellSize);
        }
        foreach(var item in level.initialPassengerGroups)Include(item.position);
        foreach(var tunnel in level.underpasses){
            Include(tunnel.position);
            Include(tunnel.position+tunnel.direction);
        }
        // Reserve the complete board even when a sparse level starts in the centre.
        float edge=Mathf.Max(Mathf.Abs(grid.worldOffset.x),Mathf.Abs(grid.worldOffset.x+(grid.width-1)*grid.cellSize))+.5f*grid.cellSize;
        span=Mathf.Max(edge+.55f,extent+.39f);
        lowerBelt=level.conveyorPassengers?.Count>0;
        if(lowerBelt){
            // LevelSpawner creates the conveyor before this Start runs.
            var belt=ConveyorBelt.Instance;
            lowest=Mathf.Min(lowest,(belt && belt.startPoint?belt.startPoint.position.z:-9.1f)-.74f);
            if(belt){
                foreach(var strip in belt.GetComponentsInChildren<SpriteRenderer>(true))
                    if(strip.name.StartsWith("Square") && !strip.GetComponentInParent<PassengerGroup>())strip.enabled=false;
                var deck=belt.transform.Find("Plane");
                if(deck && deck.TryGetComponent<MeshRenderer>(out var surface))surface.enabled=false;
            }
        }
        Resize();
    }
    void LateUpdate(){
        if(!view)return;
        bool changed=width!=view.pixelWidth || height!=view.pixelHeight;
        if(changed || elapsed<1 || Counter && Counter.hasChanged){
            elapsed=Mathf.Min(1,elapsed+Time.deltaTime*1.65f);
            Resize();
        }
    }
    void Resize(){
        width=view.pixelWidth;height=view.pixelHeight;
        if(width<1 || height<1)return;
        float aspect=(float)width/height;
        float pitch=Mathf.Lerp(66,51,Mathf.InverseLerp(.44f,.65f,aspect));
        if(lowerBelt)pitch=Mathf.Lerp(60,45,Mathf.InverseLerp(.44f,.625f,aspect));
        var tr=view.transform;
        tr.rotation=Quaternion.Euler(pitch,0,0);
        float slope=tr.up.z;
        float top=lowerBelt ? .272f : .305f,bottom=.855f;
        if(Screen.height>Screen.width && Screen.height>0){
            top+=(Screen.height-Screen.safeArea.yMax)/Screen.height;
            bottom-=Screen.safeArea.yMin/Screen.height;
        }
        float halfWidth=Mathf.Max(span,aspect*(Join-lowest)*slope/(2*Mathf.Max(.35f,bottom-top)));
        halfWidth*=1+.065f*(1-Mathf.SmoothStep(0,1,elapsed));
        float size=halfWidth/aspect;
        view.orthographicSize=size;
        float focus=Join-(.5f-top)*2*size/slope;
        tr.position=new Vector3(0,0,focus)-tr.forward*((view.nearClipPlane+view.farClipPlane)*.5f);
        // Keep the playable cells at native scale. Fit fixed-size factory scenery
        // around them without moving physics, checkpoints or delivery targets.
        float belt=Mathf.Min(1,((lowerBelt ? .207f : .235f)*2*size)/(6.5f*slope+.58f*tr.up.y));
        float side=Mathf.Clamp01((halfWidth-3.62f)/(4.65f-3.62f));
        Shader.SetGlobalVector(Layout,new Vector4(1-side,1-belt,1-Mathf.Min(1,halfWidth/4.65f),Join));
        float h=Mathf.Max(12,size+4);
        view.cullingMatrix=Matrix4x4.Ortho(-8,8,-h,h,view.nearClipPlane,view.farClipPlane)*view.worldToCameraMatrix;
        if(Counter){
            float scale=Mathf.Min(1,halfWidth/4.65f);
            Counter.localScale=Vector3.one*(.01f*scale);
            Counter.rotation=tr.rotation;
            Counter.position=new Vector3(-halfWidth+.55f*scale,0,Join)+tr.up*.34f*scale-tr.forward*1.6f;
            Counter.hasChanged=false;
        }
    }

    void OnDestroy(){
        Shader.SetGlobalVector(Layout,Vector4.zero);
        if(!view || originalSize<=0)return;
        view.ResetCullingMatrix();
        view.orthographicSize=originalSize;
        view.transform.SetPositionAndRotation(originalPosition,originalRotation);
    }
}

internal sealed class RejectGate
{
    readonly Transform left,right,root;
    readonly Mesh parcel;
    readonly Vector3 center;

    public RejectGate(Transform lane)
    {
        center=new Vector3(lane.position.x,.36f,6.61f);
        var m=new FactoryMesh();
        var steel=Hex(0x536984);var ink=Hex(0x101627);var gold=Hex(0xffa714);
        m.Box(0,0,0,1.04f,.1f,1.52f,ink,.025f);
        m.Box(0,.06f,0,.85f,.06f,1.26f,Hex(0x040611));
        foreach(int sign in new[]{-1,1}){
            m.Box(.50f*sign,.16f,0,.103f,.23f,1.49f,steel,.025f);
            m.Box(.447f*sign,.15f,0,.045f,.075f,1.11f,Hex(0xff3518));
            for(int i=-2;i<=2;i++)m.Box(.50f*sign,.29f,.248f*i,.098f,.022f,.119f,gold,0,22);
            m.Box(0,.105f,.71f*sign,.964f,.13f,.102f,steel,.014f);
        }
        m.Box(0,.28f,.661f,.97f,.26f,.221f,ink,.02f);
        for(int i=-1;i<=1;i++)m.Box(i*.27f,.431f,.637f,.155f,.062f,.123f,Hex(0xff301b),.018f);
        root=FactoryArt.Place(UberManager.Instance.transform,m.Finish("Reject gate"),FactoryArt.FinishMaterial()).transform;
        root.SetPositionAndRotation(center,Quaternion.identity);
        var baseScale=root.lossyScale;
        root.localScale=new Vector3(1/baseScale.x,1/baseScale.y,1/baseScale.z);
        root.gameObject.AddComponent<FactoryFloorLifetime>();
        Transform Panel(int sign){
            var panel=new FactoryMesh();
            panel.Box(0,0,0,.407f,.08f,1.18f,steel,.018f);
            for(int i=-3;i<=3;i++)panel.Box(0,.048f,i*.16f,.389f,.021f,.021f,ink);
            panel.Box(-sign*.18f,.06f,0,.04f,.021f,1.13f,gold);
            // Each half carries half of the disposal bin stencil.
            panel.Box(-sign*.124f,.078f,-.035f,.136f,.015f,.315f,Hex(0xe1e8f1));
            panel.Box(-sign*.107f,.08f,.173f,.202f,.02f,.051f,gold);
            panel.Box(-sign*.177f,.079f,.218f,.059f,.014f,.038f,gold);
            panel.Box(-sign*.122f,.089f,-.036f,.032f,.012f,.221f,ink);
            var t=FactoryArt.Place(root,panel.Finish("Sliding shutter"),FactoryArt.FinishMaterial()).transform;
            t.gameObject.AddComponent<FactoryFloorLifetime>();
            t.localPosition=new Vector3(sign*.211f,.167f,0);
            return t;
        }
        left=Panel(-1);right=Panel(1);
        var gift=new FactoryMesh();
        gift.Box(0,0,0,.40f,.39f,.40f,Paint,.018f);
        gift.Box(0,0,0,.084f,.412f,.409f,Hex(0xffde85));
        gift.Box(0,0,0,.409f,.413f,.078f,Hex(0xffde85));
        parcel=gift.Finish("Rejected present");
        root.gameObject.AddComponent<FactoryGateAsset>().owned=parcel;
    }

    public void Dispatch(Transform rival, HyperCasualColor color,Sequence mission)
    {
        var sled=rival.Find("Rival sled");
        if(!sled || !root)return;
        var t=FactoryArt.Place(sled,parcel,FactoryArt.Livery(color)).transform;
        t.localPosition=new Vector3(0,.55f,-.14f);
        var drop=DOTween.Sequence().SetLink(root.gameObject);
        drop.Append(left.DOLocalMoveX(-.542f,.23f)).Join(right.DOLocalMoveX(.542f,.23f));
        bool released=false;
        void Release(){
            if(released || !t || !root)return;
            released=true;
            t.SetParent(root,true);
            var fall=DOTween.Sequence().SetLink(root.gameObject);
            fall.Append(t.DOJump(center+Vector3.up*.13f,.47f,1,.36f).SetEase(Ease.InQuad));
            fall.Join(t.DORotate(new Vector3(0,120,0),.36f));
            fall.Insert(.19f,t.DOScale(0,.17f));
            fall.AppendCallback(()=>{if(t)Object.Destroy(t.gameObject);});
            fall.Append(left.DOLocalMoveX(-.211f,.21f)).Join(right.DOLocalMoveX(.211f,.21f));
        }
        mission.OnUpdate(()=>{if(rival && rival.position.z>=center.z-.95f)Release();});
        mission.OnComplete(Release);
    }
}