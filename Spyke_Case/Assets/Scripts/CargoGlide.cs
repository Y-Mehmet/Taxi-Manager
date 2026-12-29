using UnityEngine;

// Use a visual child, never the checkpoint transform. Keep the bow upright
// at turns and ease the visible gift up and over the cab during collection.
public sealed class CargoGlide : MonoBehaviour
{
    Transform carrier, shadow;
    Vector3 origin, target, restScale;
    MetroWagon wagon;
    MetroCheckpointPath route;
    float lift, heading;
    bool flying;
    // The parent moves in Update; only the projected belt position is stable between frames.
    internal float BeltX { get; private set; } = float.PositiveInfinity;

    public void Setup(Transform contact)
    {
        carrier=transform.parent;
        restScale=transform.localScale;
        wagon=carrier.GetComponent<MetroWagon>();
        route=FactoryArt.Belt;
        shadow=contact;
        heading=9f;
        if(route){
            if(!route.TryGetComponent<GiftBeltView>(out var view))
                view=route.gameObject.AddComponent<GiftBeltView>();
            view.Register(this);
            Present(float.PositiveInfinity);
        }
    }

    public void Collect(Vector3 destination)
    {
        origin=transform.position;
        target=destination+Vector3.up*.46f;
        flying=true;
        if(shadow)shadow.gameObject.SetActive(false);
    }

    public void Progress(float t) => lift=t;

    void LateUpdate()
    {
        if(!carrier)return;
        if(flying){
            float u=lift*lift*(3-2*lift);
            float arc=4*lift*(1-lift);
            transform.position=Vector3.Lerp(origin,target,u)+Vector3.up*(arc*.95f);
            transform.rotation=Quaternion.Euler(-12*arc,heading+42*u,8*arc);
            return;
        }

    }

    // Map continuous distance along the existing route to the single visible run.
    // No change to the wagon, queue, color or boarding test.
    internal float Present(float limit)
    {
        BeltX=float.PositiveInfinity;
        if(flying || !wagon || !route || route.checkpoints.Count<3 || !ResourceManager.Instance)return limit;
        var path=route.checkpoints;
        int last=path.Count-1;
        int end=Mathf.Clamp(wagon.GetCurrentCheckpointIndex(),1,last);
        var a=path[end-1].position;
        var segment=path[end].position-a;
        float u=Vector3.Dot(carrier.position-a,segment)/Mathf.Max(.0001f,segment.sqrMagnitude);
        float distance=end-1+(end==1?Mathf.Min(1,u):Mathf.Clamp01(u));
        // During gap closing the logical target advances only when the tween finishes.
        // Follow the neighbouring segment too, including turns, to avoid stacking gifts.
        if(distance>=0 && carrier.position.z<=path[0].position.z){
            float nearest=float.MaxValue;
            for(int j=Mathf.Max(1,end-1);j<=Mathf.Min(last,end+2);j++){
                Vector3 start=path[j-1].position;
                Vector3 delta=path[j].position-start;
                Vector3 rel=carrier.position-start;
                float f=Mathf.Clamp01(Vector3.Dot(rel,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
                float error=(rel-delta*f).sqrMagnitude;
                if(error>=nearest)continue;
                nearest=error;
                distance=j-1+f;
            }
        }
        float entry=last-ResourceManager.Instance.boardingStartIndex;
        // The offscreen queue still follows the original checkpoints. Reveal
        // each gift at the inlet before it becomes eligible for collection.
        float pitch=6.68f/Mathf.Max(1,last-entry);
        distance=Mathf.Min(limit,distance);
        float reveal=Mathf.SmoothStep(0,1,(distance-entry+.94f)/.90f);
        float x=3.34f-pitch*Mathf.Max(-1,distance-entry);
        if(reveal>0f)BeltX=x;
        const float z=5.96f;
        transform.localScale=restScale*(Mathf.Min(.945f,pitch/.54f)*reveal);
        float bounce=Mathf.Max(0,carrier.position.y-path[end].position.y);
        transform.position=new Vector3(x,.10f+transform.lossyScale.y*.5f+bounce,z);
        heading=5;
        transform.rotation=Quaternion.Euler(0,heading,0);
        // Reserve the projected width at 5 degrees plus a small gutter.
        return distance-1f;
    }
}