using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using System.IO;

// Render orthographic solids to the four UI textures once, outside play mode.
public static class BakeWinterTools
{
    const int N=384;
    const int Blue=0x1461ee, White=0xf4fbff, Ink=0x162a50, Red=0xed1626, Chrome=0xb0cce5;
    struct Surface {
        public float z;
        public int paint;
        public void Solid(float d,float height,float bevel,int color){
            if(d>0)return;
            float t=Max(0,bevel+d);
            float depth=height-bevel+Sqrt(Max(0,bevel*bevel-t*t));
            if(depth>z){z=depth;paint=color;}
        }
    }
    static float Box(float x,float y,float w,float h,float r){
        x=Abs(x)-w+r;y=Abs(y)-h+r;
        return Min(0,Max(x,y))+Length(Max(0,x),Max(0,y))-r;
    }
    static float Length(float x,float y)=>Sqrt(x*x+y*y);
    static float Bar(float x,float y,float a,float b,float u,float v,float r){
        x-=a;y-=b;u-=a;v-=b;
        float t=Clamp01((x*u+y*v)/(u*u+v*v));
        return Length(x-u*t,y-v*t)-r;
    }
    static Surface Model(int kind,float x,float y){
        Surface s=default;
        if(kind==0){
            float w=42-(y+31)*.39f;
            s.Solid(Box(x,y+33,w,12,4),6,3,Chrome);
            s.Solid(Box(x,y+30,w,12,4),9,2,White);
            s.Solid(Box(x,y+30,w-6,8,2),10,1,Ink);
            s.Solid(Box(x,y+30,2,9,1),11,1,White);
            x+=3;y-=9;
            s.Solid(Box(x,y+5,30,30,9),15,4,0x12317c);
            s.Solid(Box(x,y,30,30,9),20,5,Blue);
            float p=Min(Box(x+9,y,4.7f,18,2),Box(x-1,y-6,14,12,10));
            p=Max(p,-Box(x-1,y-6,5.4f,4.6f,4));
            s.Solid(p,24,1.9f,White);
        }else if(kind==1){
            float a=Abs(x)+.12f*(y+8);
            s.Solid(Box(a,y-8,36,32,14),20-.004f*x*x,9,x<0?Blue:Red);
            s.Solid(Box(x,y-7,2,31,1),21,1,Ink);
            s.Solid(Box(x,y+29,44,10,6),24,4,Ink);
            s.Solid(Box(x,y+26,42,5,4),27,3,Chrome);
            s.Solid(Bar(x,y,-21,9,-19,24,3.7f),22,2,White);
            s.Solid(Bar(x,y,14,16,14,24,3),22,2,0xffcc98);
            s.Solid(Bar(Abs(x),y,38,23,48,30,3),10,2,White);
            s.Solid(Bar(x,y,0,46,0,53,3),10,2,White);
        }else if(kind==2){
            float a=.82f*x-.572f*y,b=.572f*x+.82f*y;
            float d=Abs(Length(a,Min(b+6,0))-25)-10;
            s.Solid(Max(d,b-28),18,7,Red);
            s.Solid(Box(Abs(a)-25,b-33,10,8,3),19,3,White);
            float bolt=Min(Bar(a,b,1,41,-5,23,3),Min(Bar(a,b,-5,23,6,23,3),Bar(a,b,6,23,0,7,3)));
            s.Solid(bolt,14,2,0xffe33b);
        }else{
            for(int i=-1;i<=1;i+=2){
                float v=i*y;
                float d=Min(Bar(x,v,-40,-25,-24,-25,8),Bar(x,v,-24,-25,17,25,8));
                d=Min(d,Bar(x,v,17,25,35,25,8));
                d=Min(d,Min(Bar(x,v,26,11,41,25,6),Bar(x,v,26,39,41,25,6)));
                s.Solid(d,16+i*5,5,i==1?Blue:0x104ecc);
            }
        }
        return s;
    }
    static Color Shade(int k,float x,float y){
        var s=Model(k,x,y);
        if(s.z<=0){
            float alpha=0;
            for(int j=1;j<=6;j++)if(Model(k,x-j*.43f,y+j*1.56f).z>0)alpha+=.085f;
            return new Color(.09f,.04f,.01f,alpha);
        }
        var dx=Model(k,x+.4f,y);var dy=Model(k,x,y+.4f);
        var n=new Vector3(s.z-dx.z,s.z-dy.z,.4f).normalized;
        float light=Clamp01(Vector3.Dot(n,new Vector3(-.43f,.71f,.56f)));
        float gloss=Pow(Clamp01(Vector3.Dot(n,new Vector3(-.22f,.38f,.898f))),18);
        float ao=1;
        for(int j=1;j<=6;j++)if(Model(k,x-j*.56f,y+j).z>s.z+j*.72f)ao-=.08f;
        Color c=new Color32((byte)(s.paint>>16),(byte)(s.paint>>8),(byte)s.paint,255);
        c=c*(.57f+.78f*light+y*.0035f)+new Color(.84f,.94f,1)*(.61f*gloss+.14f*Max(0,n.y));
        c*=ao;c.a=1;return c;
    }
    [MenuItem("Cargo Factory/Bake winter tools")]
    public static void Bake(){
        string[] keys={"AddPark","Flasher","Tow","Shuffle"};
        for(int k=0;k<4;k++){
            var pixels=new Color32[N*N];
            System.Threading.Tasks.Parallel.For(0,N,y=>{
                for(int x=0;x<N;x++)pixels[y*N+x]=Shade(k,(x-N*.5f)*116/N,(y-N*.5f)*116/N);
            });
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,false);
            tex.SetPixels32(pixels);tex.Apply();
            string path="Assets/Resources/SnowTool"+keys[k]+".png";
            File.WriteAllBytes(path,tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency=true;imp.npotScale=TextureImporterNPOTScale.None;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
    }
}