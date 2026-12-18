using UnityEngine;
using UnityEngine.Rendering;

// One transparent mesh for flurries, smoke and short-lived delivery bursts.
// No physics, game RNG or timers on the passengers.
internal sealed class WinterWeather : MonoBehaviour
{
    const int Flakes=104, Puffs=10, Rays=17, Bursts=4;
    const int Count=Flakes+Puffs+Bursts*Rays;
    readonly Vector3[] positions=new Vector3[4*Count];
    readonly Vector2[] offsets=new Vector2[4*Count];
    readonly Color32[] colors=new Color32[4*Count];
    readonly Vector4[] flakes=new Vector4[Flakes];
    readonly float[] start={-10,-10,-10,-10};
    Mesh mesh;
    Material material;
    int next, index;
    float time;

    void Awake()
    {
        var shader=Resources.Load<Shader>("WinterAir");
        if(!shader || !shader.isSupported){enabled=false;return;}
        var rng=new System.Random(1729);
        float Sample()=>(float)rng.NextDouble();
        for(int i=0;i<Flakes;i++)flakes[i]=new Vector4(Sample(),Sample(),Sample(),Sample());
        material=new Material(shader);
        mesh=new Mesh{name="Winter air"};
        mesh.MarkDynamic();
        var triangles=new int[Count*6];
        var types=new Vector2[Count*4];
        for(int i=0;i<Count;i++){
            int n=i*4, k=i*6;
            triangles[k]=n;triangles[k+1]=n+1;triangles[k+2]=n+2;
            triangles[k+3]=n;triangles[k+4]=n+2;triangles[k+5]=n+3;
            for(int j=0;j<4;j++)types[n+j]=new Vector2(j==0||j==3?-1:1,j<2?-1:1)
                +Vector2.right*(i<Flakes?0:i<Flakes+Puffs?4:8);
        }
        mesh.vertices=positions;mesh.uv2=types;mesh.triangles=triangles;
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var render=gameObject.AddComponent<MeshRenderer>();
        render.sharedMaterial=material;
        render.shadowCastingMode=ShadowCastingMode.Off;
        render.receiveShadows=false;
    }

    public void Celebrate(){
        start[next]=time;
        next=(next+1)%Bursts;
    }

    void Quad(Vector3 p,float radius,float angle,Color color)
    {
        Vector2 a=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
        Vector2 b=new(-a.y,a.x);
        offsets[index]=-a-b;offsets[index+1]=a-b;
        offsets[index+2]=a+b;offsets[index+3]=b-a;
        Color32 tint=color;
        for(int j=0;j<4;j++){positions[index]=p;colors[index++]=tint;}
    }

    static float Cycle(float t)=>t-Mathf.Floor(t);
    void LateUpdate()
    {
        time+=Time.deltaTime;
        index=0;
        for(int i=0;i<Flakes;i++){
            var f=flakes[i];
            float seed=f.w;
            float t=Cycle(f.y+time*(.067f+.055f*seed));
            float x=9.6f*(f.x-.5f)+.21f*Mathf.Sin(time*1.4f+i);
            float z=8.8f-f.z*20;
            float fade=Mathf.Clamp01(Mathf.Min(t,1-t)*8);
            Quad(new Vector3(x,6*(1-t),z),.014f+.029f*seed,0,
                new Color(.84f,.95f,1,fade*(.48f+seed*.46f)));
        }
        var rim=FactoryArt.Chimney;
        float quiet=Mathf.Clamp01((time-start[(next+Bursts-1)%Bursts]-.24f)*2);
        for(int i=0;i<Puffs;i++){
            float t=Cycle(i/(float)Puffs+time*.40f);
            var drift=new Vector3(.26f*t+.095f*Mathf.Sin(t*7+time*1.55f),1.42f*t,.31f*t);
            Quad(rim+drift,.091f+.29f*t,0,new Color(.76f,.87f,1,quiet*.64f*(1-t)*Mathf.Clamp01(t*10)));
        }
        for(int j=0;j<Bursts;j++){
            float t=Mathf.Clamp01((time-start[j])/.81f);
            if(t>=1){System.Array.Clear(offsets,index,Rays*4);index+=Rays*4;continue;}
            for(int i=0;i<Rays;i++){
                float a=i*2.4f+j;
                float arc=t*(2-t);
                float r=(.40f+.57f*Cycle(i*.63f))*arc;
                var p=rim+new Vector3(Mathf.Cos(a)*r,.16f+1.52f*t-1.6f*t*t+Mathf.Sin(a)*r*.48f,Mathf.Sin(a)*r*.67f);
                var tint=i%3==0?new Color(.78f,.95f,1):new Color(1,.59f,.065f);
                tint.a=Mathf.Clamp01((1-t)*2);
                Quad(p,(i%4==0?.205f:.118f)*(1-t*t),a*.2f+t*1.65f,tint);
            }
        }
        mesh.vertices=positions;mesh.uv=offsets;mesh.colors32=colors;
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(14,16,28));
    }
    void OnDestroy(){
        if(mesh)Destroy(mesh);
        if(material)Destroy(material);
    }
}