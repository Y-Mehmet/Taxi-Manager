using System.Collections.Generic;
using UnityEngine;

// Flat faces and narrow, straight chamfers. All parts are batched into one mesh.
internal sealed class FactoryMesh
{
    readonly List<Vector3> points = new();
    readonly List<Color> colors = new();
    readonly List<Vector2> uv = new();
    readonly List<int> tris = new();

    public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,255);
    public static Color Paint => new Color(1,1,1,0);

    // UV offsets select dedicated finishes without splitting the shared mesh.
    public bool CoachPaint { get; set; }
    public void Tile(Vector3 p,float size,Color color)
    {
        float h=(size-.009f)*.5f;
        var center=new Vector3(p.x,-.004f,p.z);
        int start=points.Count;
        Face(color,center+new Vector3(-h,0,-h),center+new Vector3(-h,0,h),
                   center+new Vector3(h,0,h),center+new Vector3(h,0,-h));
        for(int j=start;j<points.Count;j++)uv[j]+=Vector2.right*4;
    }

    public void Bay(int state)
    {
        int start=points.Count;
        Face(Color.white,new(-.842f,0,-.676f),new(-.842f,0,.676f),
             new(.842f,0,.676f),new(.842f,0,-.676f));
        for(int i=start;i<points.Count;i++)uv[i]+=new Vector2(8,2*state);
    }

    void Face(Color color, params Vector3[] corners)
    {
        int start=points.Count;
        Color c=QualitySettings.activeColorSpace==ColorSpace.Linear ? color.linear : color;
        for(int i=0;i<corners.Length;i++){
            uv.Add(corners.Length==4 ? new Vector2(i==1 || i==2 ? 1:0,i>=2 ? 1:0) : Vector2.one*.5f);
            if(CoachPaint && color.a==0)uv[uv.Count-1]+=Vector2.up*4;
            points.Add(corners[i]); colors.Add(c);
            if(i<2) continue;
            tris.Add(start); tris.Add(start+i-1); tris.Add(start+i);
        }
    }

    public void Box(float x,float y,float z,float width,float height,float depth,Color c,
                    float bevel=0,float yaw=0,float pitch=0)
    {
        Vector3 center=new(x,y,z);
        Quaternion rotation=Quaternion.Euler(pitch,yaw,0);
        float a=width*.5f,b=height*.5f,d=depth*.5f;
        float k=Mathf.Min(bevel,Mathf.Min(a,Mathf.Min(b,d))*.85f);
        Vector3 P(float i,float j,float l)=>center+rotation*new Vector3(i,j,l);
        var bottom=new[]{P(-a,-b,-d),P(-a,-b,d),P(a,-b,d),P(a,-b,-d)};
        var shoulder=new[]{P(-a,b-k,-d),P(-a,b-k,d),P(a,b-k,d),P(a,b-k,-d)};
        var top=new[]{P(-a+k,b,-d+k),P(-a+k,b,d-k),P(a-k,b,d-k),P(a-k,b,-d+k)};
        for(int i=0;i<4;i++){
            int j=(i+1)%4;
            Face(c,bottom[i],bottom[j],shoulder[j],shoulder[i]);
            if(k>0) Face(c,shoulder[i],shoulder[j],top[j],top[i]);
        }
        Face(c,top);
        Face(c,bottom[3],bottom[2],bottom[1],bottom[0]);
    }

    public void Disc(Vector3 center,float radius,float length,Color c,bool axle=false)
    {
        Vector3 axis=axle?Vector3.right:Vector3.up;
        var u=Vector3.forward;
        var v=Vector3.Cross(axis,u);
        var h=axis*length*.5f;
        Vector3 At(float a)=>center+radius*(Mathf.Cos(a)*u+Mathf.Sin(a)*v);
        for(int i=0;i<16;i++){
            var a=At(i*Mathf.PI/8);var b=At((i+1)*Mathf.PI/8);
            Face(c,a-h,b-h,b+h,a+h);
            Face(c,center+h,a+h,b+h); Face(c,center-h,b-h,a-h);
        }
    }

    // Faceted ellipsoid for the deer, antlers and driver accessories.
    public void Gem(float x,float y,float z,float a,float b,float c,Color color)
    {
        Vector3 P(int j,int k){
            float r=(j-2)*Mathf.PI/4;
            float t=k*Mathf.PI/4;
            return new Vector3(x+a*Mathf.Cos(r)*Mathf.Cos(t),y+b*Mathf.Sin(r),z+c*Mathf.Cos(r)*Mathf.Sin(t));
        }
        for(int j=0;j<4;j++)
        for(int k=0;k<8;k++){
            var u=P(j,k);var v=P(j+1,k);var w=P(j+1,k+1);var h=P(j,k+1);
            if(j==0) Face(color,u,v,w);
            else if(j==3)Face(color,u,v,h);
            else Face(color,u,v,w,h);
        }
    }

    public void Rod(Vector3 start,Vector3 end,float radius,Color c)
    {
        var dir=(end-start).normalized;
        var u=Vector3.Cross(dir,Mathf.Abs(dir.y)>.9f?Vector3.right:Vector3.up).normalized*radius;
        var v=Vector3.Cross(dir,u);
        Vector3 At(int i)=>Mathf.Cos(i*Mathf.PI/3)*u+Mathf.Sin(i*Mathf.PI/3)*v;
        for(int i=0;i<6;i++){
            var a=At(i);var b=At(i+1);
            Face(c,start+a,start+b,end+b,end+a);
            Face(c,end,end+a,end+b);
            Face(c,start,start+b,start+a);
        }
    }
    public void Arrow(float y,float z,Color c)
    {
        Box(0,y,z-.065f,.108f,.018f,.25f,c);
        Face(c,new(-.183f,y+.01f,z+.045f),new(0,y+.01f,z+.221f),new(.183f,y+.01f,z+.045f));
    }

    // A double-sided strip swept around two loops, with a pinched middle.
    public void Bow()
    {
        Color lining=Hex(0xa9520e), silk=Hex(0xffbd41);
        foreach (int side in new[]{-1,1}){
            Vector3 At(float t, float edge){
                float a=Mathf.PI*t;
                float reach=Mathf.Sin(a);
                return new Vector3(side*(.024f+.265f*reach), .544f+.095f*reach+.065f*Mathf.Sin(2*a),
                                   side*.085f*reach+edge*(.035f+.058f*reach));
            }
            for(int i=0;i<12;i++){
                float u=i/12f,v=(i+1)/12f;
                var a=At(u,-1);var b=At(u,1);var c=At(v,1);var d=At(v,-1);
                if(side<0) (a,b,c,d)=(b,a,d,c);
                Face(silk,a,b,c,d);
                Face(lining,d,c,b,a);
            }
            Box(side*.101f,.531f,-.166f,.079f,.018f,.274f,silk,0,-side*30);
        }
        Box(0,.605f,0,.133f,.127f,.164f,Hex(0xff9624),.024f);
    }
    // Indexed rings keep the surface smooth without splitting vertices per face.
    readonly List<(int index,Vector3 normal)> smooth = new();
    void Vertex(Vector3 point,Vector3 normal,Color color)
    {
        smooth.Add((points.Count,normal.normalized));
        points.Add(point); colors.Add(color); uv.Add(new Vector2(-2,-2));
    }

    void Strip(int start,int sides)
    {
        for(int k=0;k<sides;k++){
            int u=start+k,v=start+(k+1)%sides;
            tris.Add(u);tris.Add(u+sides);tris.Add(v+sides);
            tris.Add(u);tris.Add(v+sides);tris.Add(v);
        }
    }

    public void Soft(Vector3 center, Vector3 radius,Color color,int sides=10, float tilt=0)
    {
        var rot=Quaternion.Euler(0,0,tilt);
        Color c=QualitySettings.activeColorSpace==ColorSpace.Linear ? color.linear : color;
        int rings=sides/2;
        for(int j=0;j<=rings;j++){
            float a=Mathf.PI*(j/(float)rings-.5f);
            for(int k=0;k<sides;k++){
                float t=2*Mathf.PI*k/sides;
                var p=new Vector3(Mathf.Cos(t)*Mathf.Cos(a),Mathf.Sin(a),Mathf.Sin(t)*Mathf.Cos(a));
                Vertex(center+rot*Vector3.Scale(p,radius),rot*new Vector3(p.x/radius.x,p.y/radius.y,p.z/radius.z),c);
            }
            if(j>0)Strip(points.Count-2*sides,sides);
        }
    }

    public void Tube(Color color, float start,float end,params Vector3[] path)
    {
        Color c=QualitySettings.activeColorSpace==ColorSpace.Linear ? color.linear : color;
        var side=Vector3.right;
        for(int j=0;j<path.Length;j++){
            var axis=(path[Mathf.Min(path.Length-1,j+1)]-path[Mathf.Max(j-1,0)]).normalized;
            if(Mathf.Abs(Vector3.Dot(axis,side))>.98f)side=Vector3.up;
            var up=Vector3.Cross(side,axis).normalized;
            side=Vector3.Cross(axis,up).normalized;
            float r=Mathf.Lerp(start,end,j/(float)(path.Length-1));
            for(int k=0;k<8;k++){
                var normal=side*Mathf.Cos(k*Mathf.PI/4)+up*Mathf.Sin(k*Mathf.PI/4);
                Vertex(path[j]+normal*r,normal,c);
            }
            if(j>0)Strip(points.Count-16,8);
        }
    }

    public void Spark(float x,float y,float z,float r,Color c)
    {
        Vector3 p=new(x,y,z);
        var up=new Vector3(-.65f,.76f,0);
        for(int i=0;i<8;i++){
            Vector3 Corner(int n)=>p+(Vector3.forward*Mathf.Sin(n*Mathf.PI/4)+up*Mathf.Cos(n*Mathf.PI/4))*r*(n%2==0?1:.27f);
            Face(c,p,Corner(i),Corner(i+1));
            Face(c,p,Corner(i+1),Corner(i));
        }
    }
    public Mesh Finish(string name)
    {
        var mesh=new Mesh{name=name};
        if(points.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(points); mesh.SetUVs(0,uv); mesh.SetColors(colors); mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals();
        if(smooth.Count>0){
            var normals=mesh.normals;
            foreach(var p in smooth)normals[p.index]=p.normal;
            mesh.normals=normals;
        }
        mesh.UploadMeshData(true);
        return mesh;
    }
}
