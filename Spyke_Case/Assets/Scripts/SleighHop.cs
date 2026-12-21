using UnityEngine;

// Only the art moves. The grid and the stop manager keep their original clock.
[DefaultExecutionOrder(-80)]
internal sealed class SleighHop : MonoBehaviour
{
    Transform contact;
    Vector3 homeScale,home, footprint, size, start, destination;
    Quaternion approach,alignment,rest, facing, shadowRest;
    float elapsed, duration, exitSide;

    // For a U-turn, choose the outgoing lane before the root starts to rotate.
    public static void ReadLane(Transform model,System.Collections.Generic.List<Vector3> path){
        var body=model?model.Find("Gift sleigh"):null;
        if(!body || !body.TryGetComponent<SleighHop>(out var hop) || !hop.enabled || hop.docking)return;
        foreach(var point in path){
            float dx=point.x-hop.destination.x;
            if(Mathf.Abs(dx)<.05f)continue;
            hop.exitSide=Mathf.Sign(dx);break;
        }
    }
    bool docking;
    public bool Docking => docking;
    public float Progress => Mathf.Clamp01(elapsed/duration);
    public float Lift {get;private set;}

    public static void Begin(Transform model,bool dock,Vector3 goal,float seconds)
    {
        var sled=model?model.Find("Gift sleigh"):null;
        if(!sled)return;
        if(!sled.TryGetComponent<SleighHop>(out var hop)){
            hop=sled.gameObject.AddComponent<SleighHop>();
            hop.home=sled.localPosition;
            hop.homeScale=sled.localScale;
            hop.rest=sled.localRotation;
            hop.contact=sled.Find("Contact");
            if(hop.contact){
                hop.footprint=hop.contact.localPosition;
                hop.size=hop.contact.localScale;
                hop.shadowRest=hop.contact.localRotation;
            }
        }
        hop.start=sled.position;
        hop.destination=goal;
        hop.docking=dock;
        hop.duration=seconds;
        hop.elapsed=hop.exitSide=0;
        Vector3 flat=Vector3.ProjectOnPlane(sled.forward,Vector3.up);
        hop.facing=dock && flat.sqrMagnitude>.001f?Quaternion.LookRotation(flat):Quaternion.identity;
        Vector3 plan=Vector3.ProjectOnPlane(goal-sled.position,Vector3.up);
        hop.approach=plan.sqrMagnitude>.001f?Quaternion.LookRotation(plan):hop.facing;
        hop.alignment=Quaternion.identity;
        hop.enabled=true;
    }
    void LateUpdate()
    {
        if(Time.deltaTime<=0)return;
        elapsed+=Time.deltaTime;
        float t=Progress;
        var parent=transform.parent;
        var target=parent.TransformPoint(home);
        float flight=Mathf.Clamp01(t/.86f);
        float arc=Mathf.Sin(Mathf.PI*flight);
        float smooth=Mathf.SmoothStep(0,1,flight);
        Quaternion yaw;
        Vector3 ground;
        if(docking){
            // Let the runners float through the existing parking turn.
            ground=Vector3.Lerp(start,destination+parent.TransformVector(home),1-Mathf.Pow(1-flight,2));
            var steer=Quaternion.Slerp(facing,approach,Mathf.SmoothStep(0,1,t/.35f));
            yaw=Quaternion.Slerp(steer,Quaternion.LookRotation(Vector3.right),Mathf.SmoothStep(0,1,(t-.34f)/.51f));
        }else{
            // Come off the moving belt nose first. No roll or lateral turn on touchdown.
            ground=Vector3.Lerp(start,destination,smooth)+(target-destination)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,1.32f,elapsed/duration));
            if(elapsed>duration){
                var route=parent.rotation;
                if(exitSide!=0 && parent.forward.z<-.5f && elapsed<duration+.25f)
                    route=Quaternion.Euler(0,exitSide*111,0);
                alignment=Quaternion.RotateTowards(alignment,route,510*Time.deltaTime);
            }
            yaw=alignment;
        }
        float settle=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.86f)/.14f));
        Lift=(docking?.71f:.59f)*arc*(1+.058f*Mathf.Sin(4*Mathf.PI*flight));
        transform.localScale=homeScale*(1+arc*.102f);
        float pitch=-12f*Mathf.Sin(2*Mathf.PI*flight)*arc;
        transform.SetPositionAndRotation(ground+Vector3.up*(Lift-.027f*settle),yaw*rest*Quaternion.Euler(pitch,0,0));
        if(contact){
            contact.SetPositionAndRotation(ground+yaw*Vector3.Scale(footprint,Vector3.Scale(homeScale,parent.lossyScale)),yaw*shadowRest);
            contact.localScale=size*((1-.37f*arc)/(1+.102f*arc));
        }
        if(t<1)return;
        if(!docking && (elapsed<duration*1.32f || Quaternion.Angle(alignment,parent.rotation)>.1f))return;
        enabled=false;
    }
    void OnDisable(){
        transform.localScale=homeScale;transform.localPosition=home;transform.localRotation=rest;
        Lift=0;
        if(contact){contact.localPosition=footprint;contact.localRotation=shadowRest;contact.localScale=size;}
    }
}