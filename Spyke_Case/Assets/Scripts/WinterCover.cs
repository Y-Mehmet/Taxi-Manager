using UnityEngine;
using GridSystem;
using DG.Tweening;

public sealed class WinterCover : MonoBehaviour {
    static Mesh ice, snow, crystal;
    PassengerGroup sled, neighbor;
    Transform shell, marker;
    Vector2Int key;
    bool frozen, revealed;
    public static bool Locked(PassengerGroup g)=>g.TryGetComponent<WinterCover>(out var c)&&c.frozen&&!c.revealed;
    public static bool Hidden(PassengerGroup g)=>g.TryGetComponent<WinterCover>(out var c)&&!c.frozen&&!c.revealed;
    public static void Attach(PassengerGroup g){
        if(!ResourceManager.Instance || g.gameObject.scene.name!="AllLevel" || g.onConveyorBelt || g.OriginUnderpass || !g.modelTransform)return;
        var plan=WinterStages.Get(ResourceManager.Instance.CurrentLevel+1);
        for(int i=1;i<plan.Length;i+=2){
            if(g.gridPos.y*10+g.gridPos.x!=Mathf.Abs(plan[i]))continue;
            var cover=g.gameObject.AddComponent<WinterCover>();
            cover.sled=g;
            cover.frozen=plan[i]>0;
            cover.key=new Vector2Int(plan[i+1]%10,plan[i+1]/10);
            cover.Show();
            return;
        }
    }
    void Show(){
        var visual=sled.modelTransform.Find("Gift sleigh");
        if(!visual)return;
        if(!ice){
            var m=new FactoryMesh();
            Color blue=FactoryMesh.Hex(0x55d5ff), white=FactoryMesh.Hex(0xf1fbff);
            foreach(int side in new[]{-1,1}){
                m.Box(side*.32f,.25f,-.15f,.11f,.39f,.69f,blue,.035f);
                m.Box(0,.23f,-.15f+side*.30f,.69f,.34f,.09f,blue,.025f);
                m.Gem(side*.29f,.43f,-.36f,.1f,.16f,.11f,white);
            }
            m.Box(0,.37f,-.16f,.61f,.07f,.52f,blue,.026f);
            for(int j=0;j<6;j++){
                var dir=Quaternion.Euler(0,j*60,0)*Vector3.forward;
                var center=new Vector3(0,.42f,-.16f);
                m.Rod(center,center+dir*.21f,.018f,white);
                for(int k=-1;k<=1;k+=2)m.Rod(center+dir*.11f,center+dir*.11f+Quaternion.Euler(0,k*45,0)*dir*.09f,.014f,white);
            }
            ice=m.Finish("Frozen sleigh");
            m=new FactoryMesh();
            m.Box(0,.24f,-.16f,.73f,.36f,.63f,white,.05f);
            m.Soft(new Vector3(0,.414f,-.16f),new Vector3(.38f,.15f,.34f),white);
            for(int j=-1;j<=1;j++)m.Soft(new Vector3(.21f*j,.37f,-.41f),new Vector3(.16f,.13f,.12f),white);
            snow=m.Finish("Snow drift");
            m=new FactoryMesh();m.Gem(0,.68f,-.16f,.10f,.16f,.10f,blue);
            m.Gem(0,.73f,-.16f,.055f,.09f,.055f,white);
            crystal=m.Finish("Thaw key");
        }
        shell=FactoryArt.Place(visual,frozen?ice:snow,FactoryArt.FinishMaterial()).transform;
        if(!frozen)visual.GetComponent<MeshRenderer>().enabled=false;
    }
    void LateUpdate(){
        if(revealed || !PassengerGrid.Instance)return;
        if(!neighbor){
            neighbor=PassengerGrid.Instance.GetOccupant(key);
            if(neighbor && frozen && neighbor.modelTransform)
                marker=FactoryArt.Place(neighbor.modelTransform,crystal,FactoryArt.FinishMaterial()).transform;
        }
        if(!sled.Moving && neighbor && neighbor.gridPos==key && !StopManager.Instance.GetOccupiedStops().ContainsValue(neighbor))return;
        if(!sled.Moving && neighbor && neighbor.Moving && !StopManager.Instance.GetOccupiedStops().ContainsValue(neighbor))return;
        revealed=true;
        if(marker)Destroy(marker.gameObject);
        if(shell){
            shell.parent.GetComponent<MeshRenderer>().enabled=true;
            var obj=shell.gameObject;
            shell.DOScale(0,.28f).SetEase(Ease.InBack).SetLink(obj).OnComplete(()=>Destroy(obj));
        }
        Destroy(this);
    }
    void OnDestroy(){if(marker)Destroy(marker.gameObject);}
}