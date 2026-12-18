using UnityEngine;

// One shared plate mesh per visual state. A stop is still owned by StopManager.
internal sealed class WinterBay : MonoBehaviour
{
    static readonly Mesh[] panels=new Mesh[3];
    Stop dock;
    MeshFilter plate;
    int state=-1;
    RectTransform label;
    TMPro.TMP_Text amount;
    UnityEngine.UI.Image badge;
    Camera view;
    static readonly int Layout=Shader.PropertyToID("_WinterLayout");

    internal static Mesh Panel(int style)
    {
        if(!panels[style]){
            var m=new FactoryMesh();
            m.Bay(style);
            panels[style]=m.Finish("Loading bay "+style);
        }
        return panels[style];
    }
    public void Bind(Stop stop){
        dock=stop;
        plate=GetComponent<MeshFilter>();
        var updater=dock.GetComponentInChildren<StopSlotTextUpdater>(true);
        if(updater && updater.slotText){
            amount=updater.slotText;
            label=amount.transform.parent as RectTransform;
            if(label)badge=FactoryHud.BayBadge(amount);
        }
        GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void LateUpdate(){
        var manager=StopManager.Instance;
        int index=manager && dock && dock.isActiveAndEnabled?manager.AllStops.IndexOf(dock):-1;
        int next=index<0?0:manager.IsStopReserved(index)||manager.IsStopOccupied(index)?2:1;
        if(badge && amount){
            badge.enabled=!string.IsNullOrEmpty(amount.text);
            if(!view)view=Camera.main;
            if(badge.enabled && view){
                // Apply the same lane compression as WinterPosition to the world-space UI.
                var layout=Shader.GetGlobalVector(Layout);
                float scale=1-layout.z;
                var p=transform.position;
                p.x*=scale;
                p.z-=(p.z-layout.w)*layout.y;
                p.y*=scale;
                var cameraTransform=view.transform;
                label.rotation=cameraTransform.rotation;
                label.localScale=Vector3.one*(.0085f*scale);
                label.position=p+Vector3.right*(p.x>1?-.55f:.55f)*scale
                    +cameraTransform.up*.68f*scale-cameraTransform.forward*1.48f;
            }
        }
        if(next==state)return;
        state=next;
        plate.sharedMesh=Panel(state);
    }
}