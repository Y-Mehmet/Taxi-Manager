using UnityEngine;
using static FactoryMesh;

[DefaultExecutionOrder(250)]
public sealed class WinterPortals : MonoBehaviour
{
    static Mesh cabin;
    UnderpassController[] tunnels;
    Camera view;

    void Start()
    {
        view=Camera.main;
        tunnels=GetComponent<LevelSpawner>().underpassManager.GetComponentsInChildren<UnderpassController>();
        if(!cabin)cabin=BuildCabin();
        foreach(var tunnel in tunnels){
            if(!tunnel.objectToRotate)continue;
            foreach(var r in tunnel.objectToRotate.GetComponentsInChildren<MeshRenderer>(true))
                if(!r.GetComponentInParent<PassengerGroup>())r.enabled=false;
            var t=FactoryArt.Place(tunnel.transform,cabin,FactoryArt.FinishMaterial()).transform;
            var d=tunnel.startCellOffset;
            t.rotation=Quaternion.LookRotation(new Vector3(d.x,0,d.y));
            foreach(var group in tunnel.GetQueue())
                if(!group.gameObject.activeSelf)group.gameObject.AddComponent<WinterLaunch>();
            var label=tunnel.queueCounterText;
            if(!label)continue;
            label.fontSize=34;
            label.color=Color.white;
            label.alignment=TMPro.TextAlignmentOptions.Center;
            label.raycastTarget=false;
        }
    }

    // Keep the original live count and face it toward the play camera.
    void LateUpdate()
    {
        if(!view || tunnels==null)return;
        foreach(var tunnel in tunnels){
            if(!tunnel || !tunnel.queueCounterText)continue;
            var d=tunnel.startCellOffset;
            var center=tunnel.transform.position+Vector3.up*.538f-new Vector3(d.x,0,d.y)*.05f;
            tunnel.queueCounterText.transform.SetPositionAndRotation(center-view.transform.forward*.29f,view.transform.rotation);
        }
    }

    static Mesh BuildCabin()
    {
        var m=new FactoryMesh();
        Color red=Hex(0xd41d39), ruby=Hex(0x861430), gold=Hex(0xffbb43),
              snow=Hex(0xf7fcff), ink=Hex(0x112342), pine=Hex(0x00845b);
        m.Box(0,.055f,0,.94f,.10f,.91f,ink,.03f);
        m.Box(0,.21f,-.062f,.83f,.34f,.665f,ruby,.04f);
        m.Box(0,.198f,.27f,.67f,.305f,.03f,Hex(0x071024));
        m.Box(0,.34f,0,.89f,.105f,.83f,gold,.024f);
        m.Box(0,.405f,0,.92f,.12f,.85f,red,.036f);
        for(int side=-1;side<=1;side+=2){
            float x=side*.376f;
            m.Box(x,.20f,0,.122f,.31f,.83f,red,.024f);
            for(int j=0;j<5;j++)
                m.Box(x,.09f+j*.054f,.409f,.122f,.054f,.062f,j%2==0?snow:red,.007f);
            m.Box(x,.468f,0,.126f,.066f,.84f,snow,.028f);
            m.Box(side*.069f,.475f,.312f,.184f,.025f,.061f,snow,.008f,side*34);
            m.Box(side*.44f,.203f,-.04f,.018f,.16f,.34f,ink);
            for(int i=-1;i<=1;i++)
                m.Box(side*.452f,.203f,-.04f+i*.105f,.012f,.113f,.074f,gold);
        }
        // Windows and a scalloped snow ledge on the closed end.
        m.Box(0,.198f,-.399f,.63f,.204f,.035f,ink,.01f);
        for(int i=-2;i<=2;i++){
            m.Box(i*.117f,.20f,-.423f,.09f,.123f,.021f,gold,.009f);
            m.Box(i*.117f,.22f,-.435f,.062f,.065f,.008f,Hex(0xffefac));
        }
        for(int i=-4;i<=4;i++)
            m.Soft(new(i*.094f,.47f,-.399f),new(.078f,.05f,.064f),snow,8);
        m.Box(0,.47f,-.374f,.86f,.069f,.108f,snow,.027f);
        m.Disc(new(0,.471f,-.05f),.282f,.04f,gold);
        m.Disc(new(0,.491f,-.05f),.245f,.026f,ink);
        for(int i=-5;i<=5;i++){
            float x=i*.075f;
            m.Soft(new(x,.326f,.429f),new(.065f,.05f,.04f),pine,7);
            if(i%2==0)m.Soft(new(x,.325f,.47f),new(.031f,.033f,.027f),gold,7);
        }
        for(int side=-1;side<=1;side+=2){
            for(int j=-1;j<=1;j++)
                m.Soft(new(side*.351f+j*.041f,.514f,-.285f+j*.033f),new(.054f,.035f,.058f),pine,8);
            m.Soft(new(side*.353f,.548f,-.284f),new(.049f,.044f,.049f),red,8);
        }
        return m.Finish("North Pole tunnel");
    }
}