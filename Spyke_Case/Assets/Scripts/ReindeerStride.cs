using UnityEngine;

// The passenger root continues to own the route, hit box and slot assignment.
internal sealed class ReindeerStride : MonoBehaviour
{
    Transform head,front,back,contact;
    Vector3 previous,shadowScale;
    float phase,offset,run;
    bool airborne, snowy;
    float steering,turn;
    public void Steer(float angle) => steering = Mathf.Clamp(angle * .55f, -24, 24);

    public void Bind(Transform face,Transform a,Transform b)
    {
        snowy=NorthPole.Equipped(1) && transform.name=="Gift sleigh";
        head=face;front=a;back=b;
        previous=transform.position;
        offset=previous.x*1.8f+previous.z*2.4f;
    }

    public void Lift()
    {
        contact=transform.Find("Contact");
        if(contact)shadowScale=contact.localScale;
        airborne=true;
    }

    void LateUpdate()
    {
        if(!head || Time.deltaTime<=0)return;
        var pos=transform.position;
        float step=Mathf.Min(.3f,Vector3.Distance(previous,pos));
        previous=pos;
        run=Mathf.MoveTowards(run,airborne || step>.001f?1:0,Time.deltaTime*10);
        phase+=Mathf.Min(step*6.3f,Time.deltaTime*19)+Time.deltaTime*run*2;
        float stride=run*Mathf.Sin(phase);
        float breathe=Mathf.Sin(Time.time*2.1f+offset);
        turn = Mathf.MoveTowards(turn, steering, 320f * Time.deltaTime);
        head.parent.localRotation = Quaternion.Euler(0,turn,-turn*.12f);
        float yaw=turn*.42f+Mathf.Sin(Time.time*1.45f+offset)*5*(1-run);
        head.localRotation=Quaternion.Euler(-10+breathe*2+5*stride,yaw,1.8f*breathe);
        head.localPosition=new Vector3(0,.319f+.005f*breathe+.014f*run*Mathf.Cos(phase*2),.324f);
        float lift=TryGetComponent<SleighHop>(out var hop) && hop.enabled ? Mathf.Clamp01(hop.Lift*2) : 0;
        if(snowy && !airborne){var h=head.parent.localPosition;h.y=.023f*run*(1+Mathf.Cos(phase*2));head.parent.localPosition=h;}
        float swing=(snowy?40:33)*stride*(1-.68f*lift);
        front.localRotation=Quaternion.Euler(swing-22*lift,0,0);
        back.localRotation=Quaternion.Euler(-swing-18*lift,180,0);
        if(airborne && contact){
            float h=transform.localPosition.y;
            contact.position=new Vector3(pos.x+.08f,.167f,pos.z-.06f);
            contact.rotation=Quaternion.Euler(0,transform.eulerAngles.y,0);
            contact.localScale=shadowScale*Mathf.Clamp01(1-h*.78f);
        }
    }
}
