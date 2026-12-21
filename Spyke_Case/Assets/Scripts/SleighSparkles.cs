using UnityEngine;
using System.Collections.Generic;

// One dynamic mesh per active sled. Trail samples stay in world space through corners.
[DefaultExecutionOrder(220)]
internal sealed class SleighSparkles : MonoBehaviour
{
    static Material shared;
    Mesh mesh;
    MeshRenderer view;
    Transform rider,cam;
    bool snow,aurora,midnight,royal;
    readonly List<Vector3> points=new(1400);
    readonly List<Color> colors=new(1400);
    readonly List<int> indices=new(3500);
    readonly Vector3[] history=new Vector3[25];
    Vector3 last,right,up;
    float clock,idle;
    int count;
    static readonly Color ice=new(.18f,.95f,1),violet=new(.48f,.17f,1),gold=new(1,.58f,.035f),mint=new(.06f,1,.63f);
    public static void Track(Transform model,Transform driver=null){
        var sled=model?model.Find("Gift sleigh"):null;
        if(!sled || NorthPole.Data==null || (NorthPole.Data.worn&30)==0)return;
        if(!sled.TryGetComponent<SleighSparkles>(out var fx)){
            if(!shared){
                var shader=Resources.Load<Shader>("SleighSparkles");
                if(!shader||!shader.isSupported)return;
                shared=new Material(shader);
            }
            fx=sled.gameObject.AddComponent<SleighSparkles>();
            var go=new GameObject("Winter ribbons"){layer=sled.gameObject.layer};
            go.transform.SetParent(sled,false);
            fx.mesh=new Mesh{name="Sleigh dust"};
            fx.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=fx.mesh;
            fx.view=go.AddComponent<MeshRenderer>();
            fx.view.sharedMaterial=shared;
            fx.view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            fx.view.receiveShadows=false;
            fx.snow=NorthPole.Equipped(1);fx.aurora=NorthPole.Equipped(2);
            fx.midnight=NorthPole.Equipped(3);fx.royal=NorthPole.Equipped(4);
        }
        if(driver)fx.rider=driver;
        fx.enabled=true;
    }
    void OnEnable(){last=transform.position;count=0;idle=0;}
    void OnDisable(){if(view)view.enabled=false;}
    void OnDestroy(){if(mesh)Destroy(mesh);}
    int V(Vector3 p,Color color,float a){
        color.a=a;
        points.Add(transform.InverseTransformPoint(p));colors.Add(color);return points.Count-1;
    }
    void Tri(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
    void Star(Vector3 p,float size,Color tint,float angle,float a,int tips=4){
        int center=V(p,Color.white,a);
        for(int i=0;i<tips*2;i++){
            float t=angle+Mathf.PI*i/tips;
            Vector3 d=right*Mathf.Cos(t)+up*Mathf.Sin(t);
            int edge=V(p+d*size*(i%2==0?1:.24f),tint,a);
            if(i>0)Tri(center,edge-1,edge);
        }
        Tri(center,center+2*tips,center+1);
    }
    void Ribbon(int side,Color low,Color high,float fade){
        int prev=0;
        for(int i=0;i<count;i++){
            float t=i/(float)(count-1);
            var p=history[i]+right*(side*.13f+Mathf.Sin(t*7-clock*5+side)*.077f)+up*(.16f*t);
            var line=history[Mathf.Max(i-1,0)]-history[Mathf.Min(i+1,count-1)];
            var across=Vector3.Cross(cam.forward,line).normalized;
            float width=(1-t)*(side==0?.176f:.153f);
            int j=V(p-across*width,low,0);
            V(p,Color.Lerp(low,high,t),fade*(1-t)*.94f);
            V(p+across*width,high,0);
            if(i>0)for(int k=0;k<2;k++){
                Tri(prev+k,j+k,prev+k+1);Tri(j+k,j+k+1,prev+k+1);
            }
            prev=j;
        }
    }
    void LateUpdate(){
        if(!view||Time.deltaTime<=0)return;
        if(!cam){var c=Camera.main;if(!c)return;cam=c.transform;}
        right=cam.right;up=cam.up;clock+=Time.deltaTime;
        Vector3 center=transform.position;
        float step=(center-last).magnitude;
        idle=step>.0005f?0:idle+Time.deltaTime;
        last=center;
        if(idle>.48f && !rider){enabled=false;return;}
        if(transform.lossyScale.x<.12f){view.enabled=false;return;}
        Vector3 tail=transform.TransformPoint(new Vector3(0,.18f,-.37f));
        if(step>2.6f)count=0;
        if(count==0)history[count++]=tail;
        float dist=Vector3.Distance(history[0],tail);
        if(dist>.075f){
            int samples=Mathf.Min(12,Mathf.CeilToInt(dist/.11f));
            Vector3 from=history[0];
            for(int i=1;i<=samples;i++){
                count=Mathf.Min(count+1,history.Length);
                System.Array.Copy(history,0,history,1,count-1);
                history[0]=Vector3.Lerp(from,tail,i/(float)samples);
            }
        }
        points.Clear();colors.Clear();indices.Clear();
        float fade=1-Mathf.SmoothStep(0,1,idle/.39f);
        if(count>1 && fade>0){
            if(aurora){Ribbon(-1,mint,ice,fade);Ribbon(1,ice,violet,fade);Ribbon(0,ice,mint,fade);}
            if(midnight){
                Ribbon(0,violet,new Color(.93f,.33f,1),fade);
                Ribbon(2,new Color(.13f,.06f,.63f),violet,.77f*fade);
            }
            if(royal)Ribbon(0,gold,new Color(1,.28f,.02f),fade*.8f);
            if(midnight||royal)for(int j=0;j<17;j++){
                float t=Mathf.Repeat(j*.38197f+clock*.91f,1);
                Vector3 p=history[(int)(t*(count-1))];
                float a=j*2.4f+clock*4;
                p+=(right*Mathf.Cos(a)+up*Mathf.Sin(a))*(.1f+.27f*t);
                Star(p,j%3==0?.165f:.085f,royal?gold:j%2==0?violet:ice,a,fade*(1-t*t),royal?4:5);
            }
            if(snow)for(int j=0;j<9;j++){
                float t=Mathf.Repeat(clock*1.9f+j*.618f,1);
                Vector3 p=transform.TransformPoint(new Vector3((j%2==0?1:-1)*(.14f+.38f*t),.09f+.27f*Mathf.Sin(t*Mathf.PI),.39f-.86f*t));
                Star(p,.137f,ice,clock+j,(1-t*t)*fade,6);
            }
        }
        if(rider && rider.lossyScale.x>.12f && (royal||midnight)){
            for(int i=0;i<5;i++){
                float a=i*1.2566f+clock*2.6f;
                Vector3 p=rider.TransformPoint(new Vector3(.12f,.66f+.07f*Mathf.Sin(a),.26f*Mathf.Cos(a)));
                Star(p,.044f+.072f*Mathf.Pow(.5f+.5f*Mathf.Cos(a*2),4),royal?gold:ice,a,.94f);
            }
        }
        view.enabled=points.Count>0;
        if(!view.enabled)return;
        mesh.Clear();mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
    }
}