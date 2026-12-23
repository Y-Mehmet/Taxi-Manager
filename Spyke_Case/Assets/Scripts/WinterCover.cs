using UnityEngine;
using GridSystem;
using DG.Tweening;

public sealed class WinterCover : MonoBehaviour {
    static Mesh snow;
    PassengerGroup sled, neighbor;
    Transform shell;
    Vector2Int key;
    bool revealed;
    public static bool Hidden(PassengerGroup g)=>g.TryGetComponent<WinterCover>(out var c)&&!c.revealed;
    public static void Attach(PassengerGroup g){
        if(!ResourceManager.Instance || g.gameObject.scene.name!="AllLevel" || g.onConveyorBelt || g.OriginUnderpass || !g.modelTransform)return;
        var plan=WinterStages.Get(ResourceManager.Instance.CurrentLevel+1);
        for(int i=1;i<plan.Length;i+=2){
            if(g.gridPos.y*10+g.gridPos.x!=Mathf.Abs(plan[i]))continue;
            var cover=g.gameObject.AddComponent<WinterCover>();
            cover.sled=g;
            cover.key=new Vector2Int(plan[i+1]%10,plan[i+1]/10);
            cover.Show();
            return;
        }
    }
    void Show(){
        var visual=sled.modelTransform.Find("Gift sleigh");
        if(!visual)return;
        if(!snow){
            var m=new FactoryMesh();
            Color white=FactoryMesh.Hex(0xf1fbff);
            m.Box(0,.24f,-.16f,.73f,.36f,.63f,white,.05f);
            m.Soft(new Vector3(0,.414f,-.16f),new Vector3(.38f,.15f,.34f),white);
            for(int j=-1;j<=1;j++)m.Soft(new Vector3(.21f*j,.37f,-.41f),new Vector3(.16f,.13f,.12f),white);
            snow=m.Finish("Snow drift");

        }
        shell=FactoryArt.Place(visual,snow,FactoryArt.FinishMaterial()).transform;
        visual.GetComponent<MeshRenderer>().enabled=false;
    }
    void LateUpdate(){
        if(revealed || !PassengerGrid.Instance)return;
        if(!neighbor){
            neighbor=PassengerGrid.Instance.GetOccupant(key);
        }
        if(neighbor && (neighbor.gridPos==key || neighbor.Moving)){
            var stops=StopManager.Instance;
            if(!stops)return;
            var parked=stops.GetOccupiedStops();
            if(!parked.ContainsValue(neighbor) && !parked.ContainsValue(sled))return;
        }
        revealed=true;
        if(shell){
            shell.parent.GetComponent<MeshRenderer>().enabled=true;
            var obj=shell.gameObject;
            shell.DOScale(0,.28f).SetEase(Ease.InBack).SetLink(obj).OnComplete(()=>Destroy(obj));
        }
        Destroy(this);
    }
}