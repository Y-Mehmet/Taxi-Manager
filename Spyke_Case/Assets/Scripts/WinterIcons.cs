using UnityEngine;
using static FactoryMesh;
using System.Collections.Generic;

// Cached 2D enamel symbols for the four existing tools.
internal static class WinterIcons
{
    static readonly Dictionary<string,Sprite> cache=new();
    public static Sprite Get(string key)
    {
        if(cache.TryGetValue(key,out var prior) && prior)return prior;
        var sheet=Resources.Load<Texture2D>("RushTools");
        if(sheet){
            int quadrant=key=="AddPark"?0:key=="Flasher"?1:key=="Tow"?2:3;
            int w=sheet.width/2,h=sheet.height/2;
            return cache[key]=Sprite.Create(sheet,new Rect((quadrant%2)*w,(1-quadrant/2)*h,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
        if(key=="Flasher")return cache[key]=YuleUI.SpriteFor("FlyingSleigh");
        var baked=key=="Tow"?null:Resources.Load<Texture2D>("SnowTool"+key);
        if(baked)return cache[key]=Sprite.Create(baked,new Rect(0,0,baked.width,baked.height),Vector2.one*.5f);
        // Fallback for projects with only the original UI resources.
        const int n=128;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
        var data=new Color32[n*n];
        var dark=Hex(0x123568);var blue=Hex(0x116aef);var white=Hex(0xfffefe);
        var red=Hex(0xff3029);var steel=Hex(0xa8c7e6);
        void Stroke(float x,float y,float X,float Y,float width,Color c){
            Vector2 start=new(x,y),delta=new(X-x,Y-y);
            float inv=1f/Mathf.Max(.001f,delta.sqrMagnitude);
            int lo=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(x,X)-width-1));
            int hi=Mathf.Min(n-1,Mathf.CeilToInt(Mathf.Max(x,X)+width+1));
            for(int j=Mathf.Max(0,(int)(Mathf.Min(y,Y)-width-1));j<n && j<=Mathf.Max(y,Y)+width+1;j++)
            for(int i=lo;i<=hi;i++){
                var p=new Vector2(i,j)-start;
                var d=p-delta*Mathf.Clamp01(Vector2.Dot(p,delta)*inv);
                float dist=d.magnitude;
                if(dist>width+.5f)continue;
                var color=Color.Lerp(c,white,Mathf.Clamp01((d.y-.2f*width)/width)*.43f);
                if(dist>width-1.7f && data[j*n+i].a==0)color=Color.Lerp(color,dark,.41f);
                data[j*n+i]=color;
            }
        }
        void Arrow(float x,float y,float x2,float y2,Color c){
            Stroke(x,y,x2,y2,10,c);
            Stroke(x2-16,y2+16,x2,y2,9,c);Stroke(x2-16,y2-16,x2,y2,9,c);
        }
        if(key=="Tow"){
            for(int k=0;k<3;k++){
                float w=9-2*k;
                var c=k==0?dark:k==1?Hex(0xbf5516):Hex(0xffd35e);
                Stroke(60,47,39,20,w,c);Stroke(39,20,15,30,w,c);
                for(int j=0;j<48;j++){
                    float t=j*Mathf.PI/24;
                    Vector2 P(float angle)=>new Vector2(68+41*Mathf.Cos(angle)+9*Mathf.Sin(angle),76+32*Mathf.Sin(angle));
                    var p=P(t);var b=P(t+.14f);
                    Stroke(p.x,p.y,b.x,b.y,w,k==2&&j%3==0?Hex(0xf69921):c);
                }
            }
            Stroke(48,45,63,34,10,dark);Stroke(48,46,63,35,7,red);
        }else if(key=="AddPark"){
            Stroke(22,27,74,27,15,dark); Stroke(20,34,74,34,14,steel);
            Stroke(37,73,71,73,36,dark); Stroke(37,79,71,79,35,blue);
            Stroke(40,55,40,101,7,white);Stroke(40,100,62,100,7,white);
            Stroke(64,99,72,90,7,white);Stroke(72,90,66,78,7,white);Stroke(64,78,40,78,7,white);
            Stroke(95,32,95,32,30,dark);Stroke(95,35,95,35,26,Hex(0x16bb76));
            Stroke(95,20,95,50,6,white);Stroke(80,35,110,35,6,white);
        }else if(key=="Flasher"){
            Stroke(53,48,53,74,30,dark);Stroke(76,48,76,74,30,dark);
            Stroke(51,48,51,77,24,blue);Stroke(78,48,78,77,24,red);
            Stroke(39,70,43,90,5,white);Stroke(69,84,71,91,4,white);
            Stroke(19,24,109,24,13,dark);Stroke(19,30,109,30,7,steel);
            Stroke(11,81,18,76,5,white);Stroke(110,76,118,82,5,white);
            Stroke(62,110,62,121,5,white);
        }else if(key=="Shuffle"){
            Stroke(15,93,35,93,10,dark);Stroke(35,93,83,31,10,dark);Arrow(83,31,111,31,blue);
            Stroke(15,32,35,32,10,blue);Stroke(35,32,81,94,10,blue);Arrow(81,94,111,94,blue);
        }else{
            for(int i=0;i<23;i++){
                float a=i*Mathf.PI/22f;
                Stroke(64+35*Mathf.Cos(a),53-35*Mathf.Sin(a),64+35*Mathf.Cos(a),53-35*Mathf.Sin(a),16,red);
            }
            foreach(int x in new[]{29,99}){
                Stroke(x,51,x,87,17,red);
                Stroke(x,95,x,104,17,steel);
            }
            Stroke(67,117,55,88,6,white);Stroke(55,88,73,89,6,white);Stroke(73,89,60,64,6,white);
        }
        tex.SetPixels32(data);tex.Apply(true,true);
        return cache[key]=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);
    }
}
