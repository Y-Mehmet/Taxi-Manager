using UnityEngine;
using static FactoryMesh;

// Only the art emerges from the tunnel. The original queue tween owns the root.
[DefaultExecutionOrder(180)]
public sealed class WinterLaunch : MonoBehaviour
{
    static Mesh sparks;
    Transform sled,glint;
    Vector3 rest,scale;
    Quaternion facing;
    float elapsed;
    void Start()
    {
        var group=GetComponent<PassengerGroup>();
        sled=group.modelTransform?group.modelTransform.Find("Gift sleigh"):null;
        if(!sled){enabled=false;return;}
        rest=sled.localPosition;
        scale=sled.localScale;
        facing=sled.localRotation;
        if(!sparks){
            var m=new FactoryMesh();
            foreach(int s in new[]{-1,1}){
                m.Spark(s*.31f,.2f,-.24f,.088f,Hex(0xffdf72));
                m.Spark(s*.22f,.33f,-.35f,.059f,Hex(0xf2ffff));
                m.Spark(s*.19f,.15f,-.18f,.035f,Hex(0xffdf72));
            }
            sparks=m.Finish("Tunnel star dust");
        }
        glint=FactoryArt.Place(group.modelTransform,sparks,FactoryArt.FinishMaterial()).transform;
    }

    void LateUpdate()
    {
        if(!sled){enabled=false;return;}
        elapsed+=Time.deltaTime;
        float u=Mathf.Clamp01(elapsed/.25f);
        float reveal=1-(1-u)*(1-u);
        float hop=4*u*(1-u);
        sled.localPosition=rest+new Vector3(0,.109f*hop,-.52f*(1-reveal));
        sled.localRotation=facing*Quaternion.Euler(-12*hop*(1-1.5f*u),0,0);
        sled.localScale=scale*(.48f+.52f*reveal+.052f*hop);
        float t=Mathf.Clamp01(elapsed/.43f);
        glint.localPosition=new Vector3(0,.19f*t,-.5f);
        glint.localScale=Vector3.one*Mathf.Sin(Mathf.PI*t);
        if(t<1)return;
        Destroy(glint.gameObject);
        enabled=false;
    }
}