using UnityEngine;

// The logical passenger still follows the reserved path. Only its mesh takes the shortcut.
internal sealed class SleighFlight
{
    Transform sled,shadow;
    Vector3 origin,end,local,scale,offset,shadowScale;
    Quaternion rotation,shadowRotation,heading;
    float split;
    readonly Transform[] sparks=new Transform[8];
    public static SleighFlight Begin(Transform model,Vector3 stop,Vector3 corner,float duration,float speed)
    {
        var body=model?model.Find("Gift sleigh"):null;
        if(!body)return null;
        var f=new SleighFlight{sled=body,shadow=body.Find("Contact"),origin=body.position,
            end=stop+Vector3.up*body.localPosition.y,local=body.localPosition,rotation=body.localRotation,scale=body.localScale};
        f.split=duration/Mathf.Max(.001f,duration+.5f*Vector3.Distance(corner,stop)/speed);
        Vector3 direction=Vector3.ProjectOnPlane(f.end-f.origin,Vector3.up);
        f.heading=direction.sqrMagnitude>.001f?Quaternion.LookRotation(direction):body.rotation;
        if(f.shadow){
            f.offset=f.shadow.localPosition;f.shadowScale=f.shadow.localScale;f.shadowRotation=f.shadow.localRotation;
        }
        for(int i=0;i<f.sparks.Length;i++){
            var spark=new GameObject("Flight star").AddComponent<SpriteRenderer>();
            spark.gameObject.layer=body.gameObject.layer;
            spark.sprite=YuleUI.SpriteFor("Star");
            spark.transform.SetParent(model,false);
            spark.transform.localScale=Vector3.zero;
            f.sparks[i]=spark.transform;
        }
        if (SoundManager.instance) SoundManager.instance.PlaySfx(SoundType.Siren, 0f, true);
        return f;
    }
    public void Travel(float t)=>Draw(t*split);
    public void Land(float t)=>Draw(Mathf.Lerp(split,1,t));
    Vector3 Position(float t)=>Vector3.Lerp(origin,end,Mathf.SmoothStep(0,1,t))+Vector3.up*(1.52f*Mathf.Sin(Mathf.PI*t));
    void Draw(float t)
    {
        if(!sled)return;
        float arc=Mathf.Sin(Mathf.PI*t);
        sled.position=Position(t);
        sled.rotation=Quaternion.Slerp(sled.parent.rotation*rotation,heading,Mathf.Clamp01(arc*3))
            *Quaternion.Euler(-21*Mathf.Sin(2*Mathf.PI*t),0,12*arc);
        sled.localScale=scale*(1+.20f*arc);
        if(shadow){
            shadow.position=Vector3.Lerp(origin,end,Mathf.SmoothStep(0,1,t))+Vector3.up*.025f;
            shadow.rotation=heading;
            shadow.localScale=shadowScale*(1-.36f*arc);
        }
        var cam=Camera.main;
        for(int i=0;i<sparks.Length;i++){
            float u=t-.035f*(i+1);
            var star=sparks[i];
            star.position=Position(Mathf.Max(0,u))+heading*new Vector3((i%2==0?1:-1)*(.29f+.05f*i),.24f,-.32f);
            if(cam)star.rotation=cam.transform.rotation*Quaternion.Euler(0,0,i*48+t*320);
            star.localScale=Vector3.one*(u<=0?0:arc*(.17f-.011f*i));
        }
    }
    public void Finish()
    {
        if(sled){
            sled.localPosition=local;sled.localRotation=rotation;sled.localScale=scale;
        }
        if(shadow){
            shadow.localPosition=offset;shadow.localRotation=shadowRotation;shadow.localScale=shadowScale;
        }
        foreach(var star in sparks)if(star)Object.Destroy(star.gameObject);
    }
}